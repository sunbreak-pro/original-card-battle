// One node of the exploration map (ExploreScene.js:481-502 buildMap's node, :506-521 updateMap's classes;
// explore.css:84-102, :205): the node's box (.ocbg-explore-node: 88 × 88 in the JS, smaller on a long map by its
// MapLayout), its lift wrapper (face + label: the hover lift, the resolved fade), the face with its icon and the
// standing styles (border, shadow, background, the boss outline, the beckon of a node the player can walk to or jump
// to), the label under it, and the arrival ripple (the face's ::after). Owned by EX-MAP.
//
// The JS keeps { el, face, label, kind, standing } per node and restyles it through class names; here the classes are
// the states of two CssStates (the face's and the lift's, registered in the stylesheet's cascade order) and two CSS
// animations (beckon, ripple). updateMap records its class changes (SetStanding / SetLive / SetPinned / SetJump) and
// Commit applies them at once, as the browser computes the style once after the task: the first commit after the
// node is built is instant (the JS sets the classes in the task that built the node, so nothing transitions).
//
// On a map drawn as the rock's cross-section (#1050, MapLook.Strata: layer 1) the node is a chamber instead
// (MakeChamber): the same states and the same driving, with the chamber's outline, light and frame from Exploration's
// StrataLayout / StrataPalette and no label (#1085: the sheet on the right says what each icon is). With the layer's
// pictures (MapArt) the hollow shows its kind's painted room, and the icon moves to a small disc at its edge.
using System;
using DungeonCore;
using Exploration;
using TMPro;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Explore
{
    public sealed class ExploreNodeView
    {
        // ------------------------------------------------------------------ explore.css (verbatim)

        /// <summary>explore.css:84 .ocbg-explore-node (the 88 × 88 box: pointer target, no paint).</summary>
        public const string NodeCss = "position: absolute; pointer-events: auto; cursor: default; outline: none;";

        /// <summary>explore.css:85 .ocbg-explore-node-lift.</summary>
        public const string LiftCss = "position: absolute; inset: 0; transition: transform 90ms cubic-bezier(.4,0,.2,1), opacity 300ms;";

        /// <summary>explore.css:86 .ocbg-explore-node:hover .ocbg-explore-node-lift.</summary>
        public const string LiftHoverCss = "transform: translateY(-6px) scale(1.04);";

        /// <summary>explore.css:87 .ocbg-explore-node.is-live (the cursor only: Unity draws no cursor).</summary>
        public const string LiveCss = "cursor: pointer;";

        /// <summary>explore.css:88 .ocbg-explore-node-face.</summary>
        public const string FaceCss = "position: absolute; inset: 0; display: flex; align-items: center; justify-content: center; background: var(--panel-solid); border: 2px solid var(--steel); border-radius: var(--radius-panel); box-shadow: var(--shadow-card); transition: border-color 300ms, box-shadow 300ms, background-color 300ms;";

        /// <summary>explore.css:89 .ocbg-explore-node-label.</summary>
        public const string LabelCss = "position: absolute; left: 50%; top: 96px; transform: translateX(-50%); font: 700 16px/20px var(--font-body); color: var(--ink); white-space: nowrap; text-shadow: 0 0 6px var(--ground), 0 1px 2px var(--ground);";

        /// <summary>explore.css:90 .is-current .ocbg-explore-node-face.</summary>
        public const string CurrentCss = "border: 3px solid var(--amber); box-shadow: var(--shadow-card), var(--shadow-reach);";

        /// <summary>explore.css:91 .is-reachable .ocbg-explore-node-face (the animation is BeckonAnim).</summary>
        public const string ReachableCss = "border-color: var(--amber); animation: ocbg-explore-beckon 2.4s ease-in-out infinite;";

        /// <summary>explore.css:93 .is-revisit .ocbg-explore-node-face.</summary>
        public const string RevisitCss = "border: 2px solid color-mix(in srgb, var(--ink) 60%, transparent);";

        /// <summary>explore.css:94 .is-resolved .ocbg-explore-node-lift.</summary>
        public const string ResolvedLiftCss = "opacity: .6;";

        /// <summary>explore.css:95 .is-resolved .ocbg-explore-node-face.</summary>
        public const string ResolvedCss = "border: 1px solid var(--rule);";

        /// <summary>explore.css:96 .is-far .ocbg-explore-node-face.</summary>
        public const string FarCss = "border: 2px dashed var(--steel); background: color-mix(in srgb, var(--panel-solid) 72%, transparent); box-shadow: none;";

        /// <summary>explore.css:97 .kind-boss .ocbg-explore-node-face.</summary>
        public const string BossCss = "outline: 2px solid var(--boss); outline-offset: 4px;";

        /// <summary>explore.css:98 .kind-boss.is-far .ocbg-explore-node-face.</summary>
        public const string BossFarCss = "outline-style: dashed;";

        /// <summary>explore.css:100 .ocbg-explore-node-face::after (the arrival ripple's ring).</summary>
        public const string AfterCss = "content: \"\"; position: absolute; inset: -3px; border-radius: var(--radius-panel); border: 2px solid var(--amber); opacity: 0; pointer-events: none;";

        /// <summary>explore.css:101 .is-arrived .ocbg-explore-node-face::after's animation.</summary>
        public const string RippleAnim = "ocbg-explore-ripple 820ms cubic-bezier(.22,.61,.36,1)";

        /// <summary>explore.css:205 .is-jump .ocbg-explore-node-face (trial: a 標の石 can land here; the animation is BeckonAnim).</summary>
        public const string JumpCss = "border: 2px dashed var(--amber); box-shadow: var(--shadow-reach); animation: ocbg-explore-beckon 2.4s ease-in-out infinite;";

        /// <summary>explore.css:91 / :205 animation (ocbg-explore-beckon: box-shadow card + 0 → 18px 2px amber 38 % → 0).</summary>
        public const string BeckonAnim = "ocbg-explore-beckon 2.4s ease-in-out infinite";

        // the face's states, in the stylesheet's cascade order (specificity, then place: kind-boss.is-far is the most specific)
        private const string SCurrent = ".is-current", SReachable = ".is-reachable", SRevisit = ".is-revisit", SResolved = ".is-resolved",
            SFar = ".is-far", SBoss = ".kind-boss", SJump = ".is-jump", SBossFar = ".kind-boss.is-far", SHover = ":hover";

        // ------------------------------------------------------------------ the record buildMap keeps ({ el, face, label, kind, standing })

        /// <summary>.ocbg-explore-node (role=button, data-node): the Layout.Node square pointer target.</summary>
        public RectTransform El;

        /// <summary>The map's sizes the node was built with (#1049).</summary>
        public MapLayout Layout;

        /// <summary>.ocbg-explore-node-lift (hover: translateY(−6px) scale(1.04); resolved: opacity .6).</summary>
        public RectTransform Lift;

        /// <summary>.ocbg-explore-node-face (the icon in its box).</summary>
        public RectTransform Face;

        /// <summary>.ocbg-explore-node-label (KindLabel); null on a chamber.</summary>
        public TMP_Text Label;

        public NodeKind Kind;

        /// <summary>The standing drawn last (null until updateMap drew it).</summary>
        public NodeStanding? Standing;

        /// <summary>data-node.</summary>
        public int Id;

        /// <summary>The node's row (the enter animation's delay).</summary>
        public int Row;

        /// <summary>The element's pointer listeners (mouseenter / mouseleave / click; :hover).</summary>
        public ClickArea Hit;

        /// <summary>The face's box (its border, background, shadows and the boss outline).</summary>
        public BoxGraphic FaceBox;

        /// <summary>ico(n.Kind, Layout.Icon, nodeIconColor(n)) in the face (redrawn when the standing changes).</summary>
        public PathGraphic Icon;

        /// <summary>The face's ::after (the arrival ripple's ring, inset −3).</summary>
        public BoxGraphic After;

        /// <summary>
        /// The beckon's amber glow (the second box-shadow layer of ocbg-explore-beckon), drawn by a box of its own just
        /// under the face over the same border box; made when the node first beckons, null until then.
        /// </summary>
        public BoxGraphic BeckonGlow;

        /// <summary>.is-live (map live and not busy): the cursor only.</summary>
        public bool Live;

        /// <summary>.is-pinned: no rule draws it (the selection frame marks the pinned node).</summary>
        public bool Pinned;

        /// <summary>.is-jump: a 標の石 is aimed and can land here.</summary>
        public bool Jump;

        /// <summary>The node draws the beckon (NodePanel.Beckons): a node to walk to, or the entry whose battle waits (#1104).</summary>
        public bool Beckon;

        private CssStates _face;
        private CssStates _lift;
        private CssAnimator _beckon;
        private CssAnimator _ripple;
        private bool _faceDirty, _liftDirty, _styled;

        /// <summary>The face's box and the icon's side: Layout.Node square on the plain map, the chamber's on a strata map.</summary>
        private float _w, _h, _icon;

        /// <summary>The chambers' colours on a strata map (#1050); null on the plain map.</summary>
        private StrataPalette _palette;

        /// <summary>The panel the node was drawn from: UpdateMap makes the node again when the next one is drawn otherwise.</summary>
        public NodePanel Panel;

        /// <summary>The place's landmark on a painted map (MakeLandmark), in full ink; null elsewhere.</summary>
        private MapPicture _mark;

        /// <summary>The sign over a landmark to go to, and the disc of what a walked place held.</summary>
        private MapPicture _select;
        private RectTransform _badge;

        /// <summary>The arrow toward a place not seen yet (MakeWay), with its word; null elsewhere.</summary>
        private RectTransform _way;
        private MapPicture _wayPicture;

        /// <summary>The node draws no face: a landmark, an arrow, or a place the map does not show yet.</summary>
        private bool Faceless => _mark || _way || (Panel != null && !Panel.Seen);

        /// <summary>The node is drawn as a chamber in the rock (#1050).</summary>
        public bool IsChamber => _palette != null;

        /// <summary>The node is still on screen (the map was not rebuilt since).</summary>
        public bool Alive => El;

        // js: scenes/explore/ExploreScene.js:481
        /// <summary>
        /// The node of buildMap at (x, y) (its box's top-left: the centre minus Layout.Node / 2) under the nodes layer: the
        /// box, the lift, the face (empty until the first SetStanding draws its icon), the ripple ring, the label.
        /// </summary>
        public static ExploreNodeView Make(RectTransform parent, NodePanel n, MapLayout layout, float x, float y)
        {
            if (n == null) throw new ArgumentNullException(nameof(n));
            layout = layout ?? MapLayout.Full;
            float node = layout.Node;
            var v = new ExploreNodeView { Id = n.Id, Row = n.Row, Kind = n.Kind, Layout = layout, _w = node, _h = node, _icon = layout.Icon };

            // .ocbg-explore-node kind-…: position absolute at the node's box, pointer-events: auto (under the map's none)
            v.El = Ui.Div(parent, "ocbg-explore-node kind-" + ExploreStyle.KindClass(n.Kind), x, y, node, node);
            UiNode.Of(v.El).PointerEvents = PointerEvents.Auto;
            v.Hit = ClickArea.On(v.El);

            // .ocbg-explore-node-lift: inset 0
            v.Lift = Ui.Div(v.El, "ocbg-explore-node-lift", 0f, 0f, node, node);
            v._lift = CssStates.Of(v.Lift).Base(LiftCss).State(SHover, LiftHoverCss).State(SResolved, ResolvedLiftCss);
            v._lift.Apply(instant: true);

            // .ocbg-explore-node-face: inset 0; a pointer target (the lifted face is still the node)
            v.FaceBox = BoxGraphic.Make(v.Lift, FaceCss, 0f, 0f, node, node, "ocbg-explore-node-face");
            v.FaceBox.raycastTarget = true;
            v.Face = v.FaceBox.rectTransform;
            v._face = CssStates.Of(v.FaceBox).Base(FaceCss)
                .State(SCurrent, CurrentCss)
                .State(SReachable, ReachableCss)
                .State(SRevisit, RevisitCss)
                .State(SResolved, ResolvedCss)
                .State(SFar, FarCss)
                .State(SBoss, BossCss, n.Kind == NodeKind.Boss)
                .State(SJump, JumpCss)
                .State(SBossFar, BossFarCss);
            v._face.Apply(instant: true);

            // ::after (inset −3px of the face's padding box, opacity 0): drawn after the face's content
            v.After = BoxGraphic.Make(v.Face, AfterCss, -3f, -3f, node + 6f, node + 6f, "after");
            UiNode.Of(v.After).Opacity = 0f;
            v.PlaceAfter();

            // .ocbg-explore-node-label: left 50%, top Layout.LabelTop (96 in the JS), translateX(−50%); the label is part of
            // the node (it takes the hover)
            TextStyle ls = TextStyle.FromCss(LabelCss);
            float labelTop = layout.LabelTop;
            TMP_Text label = global::Trial.Kit.Label.Make(v.Lift, n.KindLabel ?? "", ls, 0f, labelTop, null, null, "ocbg-explore-node-label");
            float w = label.rectTransform.sizeDelta.x;
            Ui.Place(label.rectTransform, node / 2f - w / 2f, labelTop);
            TextGlow.For(label);
            label.raycastTarget = true;
            v.Label = label;

            // .ocbg-explore-node:hover .ocbg-explore-node-lift
            v.Hit.HoverChanged += on => v.SetHover(on);
            return v;
        }

        // ------------------------------------------------------------------ the chamber (#1050, battle-visual-v1 §2.5)

        /// <summary>
        /// The chamber's face: a hollow in the rock with its own lopsided oval outline, the layer's light inside it. The
        /// states below lay the fill, the border and the glow over it (the plain map's cascade order).
        /// </summary>
        private static string ChamberFaceCss(string corners, string farPaint) =>
            "position: absolute; inset: 0; display: flex; align-items: center; justify-content: center; border-radius: " + corners + "; "
            + farPaint + " box-shadow: none; transition: border-color 300ms, box-shadow 300ms, background-color 300ms;";

        /// <summary>A standing's fill and border (every fill a gradient, so a state change swaps one image for another).</summary>
        private static string ChamberPaintCss(ChamberPaint p) =>
            "background: linear-gradient(180deg, " + p.Top + ", " + p.Bottom + "); border: " + Num(p.BorderWidth) + "px "
            + (p.Dashed ? "dashed" : "solid") + " " + p.Border + ";";

        /// <summary>The chamber the player stands in: the amber frame and its light.</summary>
        private static string ChamberCurrentCss(ChamberPaint p) => ChamberPaintCss(p) + " box-shadow: 0 0 26px " + StrataPalette.CurrentGlow + ";";

        /// <summary>The ripple's ring follows the chamber's outline.</summary>
        private static string ChamberAfterCss(string corners) =>
            "content: \"\"; position: absolute; inset: -3px; border-radius: " + corners + "; border: 2px solid var(--amber); opacity: 0; pointer-events: none;";

        /// <summary>The disc the icon of what a walked place held stands in.</summary>
        private const string BadgeCss = "border-radius: 50%; background: var(--panel-solid); border: 1.5px solid var(--steel);";

        /// <summary>
        /// A place on the painted map centred on (cx, cy): its landmark, pale. Where the player stands, can go or can jump the
        /// same landmark lies over it in full ink, at the same size, and a place to go to has a sign above it. One walked
        /// keeps a small mark of what it held, and one an earlier walk entered has a cairn beside it.
        /// </summary>
        public static ExploreNodeView MakeLandmark(RectTransform parent, NodePanel n, StrataPalette palette, float cx, float cy, MapPictures art)
        {
            if (n == null) throw new ArgumentNullException(nameof(n));
            float side = WildLook.Target(n.Kind), foot = side / 2f + WildLook.FootDown(n.Kind);
            ExploreNodeView v = Bare(parent, n, palette, cx, cy, side, "ocbg-explore-landmark");
            var box = art.MarkBox(n.Mark, WildLook.FootDown(n.Kind));
            MapPicture.Lay(v.Lift, art.Pale(n.Mark), side / 2f + box.X, side / 2f + box.Y, box.Side, box.Side, "ocbg-explore-pale");
            v._mark = MapPicture.Lay(v.Lift, art.Mark(n.Mark), side / 2f + box.X, side / 2f + box.Y, box.Side, box.Side, "ocbg-explore-mark");
            UiNode.Of(v._mark.rectTransform).Opacity = 0f;
            v._select = MapPicture.Lay(v.Lift, art.Select, side / 2f - WildLook.SelectW / 2f, foot - WildLook.SelectUp, WildLook.SelectW, WildLook.SelectH, "ocbg-explore-select");
            v._select.gameObject.SetActive(false);
            if (n.Remembered)
                MapPicture.Lay(v.Lift, art.Cairn, side / 2f + WildLook.CairnX, foot - WildLook.CairnUp, WildLook.CairnW, WildLook.CairnH, "ocbg-explore-cairn");
            v.LayTarget(side);
            return v;
        }

        /// <summary>
        /// The arrow toward a place not seen yet, centred on (cx, cy) beside the place the player stands on, with its word.
        /// Pressing it goes there.
        /// </summary>
        public static ExploreNodeView MakeWay(RectTransform parent, NodePanel n, StrataPalette palette, float cx, float cy, MapPictures art)
        {
            if (n == null) throw new ArgumentNullException(nameof(n));
            if (!n.Way.HasValue) throw new ArgumentException("the place is no way on", nameof(n));
            WildWay way = n.Way.Value;
            const float side = WildLook.WayTarget;
            ExploreNodeView v = Bare(parent, n, palette, cx, cy, side, "ocbg-explore-way");
            v._way = Ui.Div(v.Lift, "ocbg-explore-way-sign", 0f, 0f, side, side);
            v._wayPicture = MapPicture.Lay(v._way, art.Way(way), (side - WildLook.WaySide) / 2f, (side - WildLook.WaySide) / 2f, WildLook.WaySide, WildLook.WaySide, "ocbg-explore-arrow");
            TMP_Text word = global::Trial.Kit.Label.Make(v._way, WildText.WayName(way), TextStyle.FromCss(WayWordCss + art.Inks.Word), 0f, 0f, null, null, "ocbg-explore-way-word");
            Vector2 size = word.rectTransform.sizeDelta;
            bool upright = way == WildWay.North || way == WildWay.South;
            Ui.Place(word.rectTransform, side / 2f + (upright ? WildLook.WayWordAside : 0f) - size.x / 2f, side / 2f + (upright ? 0f : WildLook.WayWordOver) - size.y / 2f);
            TextGlow.For(word);
            v._way.gameObject.SetActive(false);
            v.LayTarget(side);
            return v;
        }

        /// <summary>A place the map does not show yet: nothing is drawn and nothing can be pressed.</summary>
        public static ExploreNodeView MakeHidden(RectTransform parent, NodePanel n, StrataPalette palette, float cx, float cy)
        {
            ExploreNodeView v = Bare(parent, n, palette, cx, cy, WildLook.Target(n.Kind), "ocbg-explore-hidden");
            v.LayTarget(WildLook.Target(n.Kind));
            v.El.gameObject.SetActive(false);
            return v;
        }

        /// <summary>The word lies on the map itself, in the picture's own ink (MapInks.Word).</summary>
        private const string WayWordCss = "font: 800 18px/22px var(--font-display); white-space: nowrap; ";

        private static ExploreNodeView Bare(RectTransform parent, NodePanel n, StrataPalette palette, float cx, float cy, float side, string name)
        {
            var v = new ExploreNodeView { Id = n.Id, Row = n.Row, Kind = n.Kind, Layout = MapLayout.Full, _w = side, _h = side, _palette = palette };
            v.El = Ui.Div(parent, "ocbg-explore-node " + name + " kind-" + ExploreStyle.KindClass(n.Kind), cx - side / 2f, cy - side / 2f, side, side);
            UiNode.Of(v.El).PointerEvents = PointerEvents.Auto;
            v.Hit = ClickArea.On(v.El);
            v.Lift = Ui.Div(v.El, "ocbg-explore-node-lift", 0f, 0f, side, side);
            v._lift = CssStates.Of(v.Lift).Base(LiftCss);
            v._lift.Apply(instant: true);
            return v;
        }

        /// <summary>The empty round face over the pictures: it only takes the pointer, and holds the arrival ripple.</summary>
        private void LayTarget(float side)
        {
            const string faceCss = "position: absolute; inset: 0; border-radius: 50%; background: none; border: none;";
            FaceBox = BoxGraphic.Make(Lift, faceCss, 0f, 0f, side, side, "ocbg-explore-node-face");
            FaceBox.raycastTarget = true;
            Face = FaceBox.rectTransform;
            _face = CssStates.Of(FaceBox).Base(faceCss);
            _face.Apply(instant: true);
            After = BoxGraphic.Make(Face, ChamberAfterCss("50%"), -3f, -3f, side + 6f, side + 6f, "after");
            UiNode.Of(After).Opacity = 0f;
            PlaceAfter();
        }

        /// <summary>The landmark of a place just found comes out of the trees.</summary>
        public void Appear()
        {
            if (Lift) CssAnimator.Play(Lift, AppearAnim);
        }

        private const string AppearAnim = "ocbg-explore-fade 500ms ease-out";

        /// <summary>The landmark's ink follows the place's state, never its size, and the sign shows only over a place to go to.</summary>
        private void DrawInk()
        {
            bool open = Beckon || Jump;
            if (_way)
            {
                if (_way.gameObject.activeSelf == open) return;
                _way.gameObject.SetActive(open);
                if (open) CssAnimator.Play(_wayPicture, SelectAnim);
                return;
            }
            if (!_mark) return;
            bool walked = Standing.HasValue && Standing != NodeStanding.Far && Standing != NodeStanding.Reachable;
            UiNode.Of(_mark.rectTransform).Opacity = open || Standing == NodeStanding.Current ? 1f : walked ? WildLook.InkWalked : 0f;
            if (_select.gameObject.activeSelf == open) return;
            _select.gameObject.SetActive(open);
            if (open) CssAnimator.Play(_select, SelectAnim);
        }

        /// <summary>The sign brightens and dims; it does not grow or move.</summary>
        private const string SelectAnim = "ocb-breathe 2.6s ease-in-out infinite";

        /// <summary>What a walked place held, or what is known before it is entered: a trace, a rest found on an earlier walk, an elite 狼の石像 showed, and an event found out from a 旅の拠点.</summary>
        private void DrawBadge(NodePanel n, Rgba iconColor)
        {
            if (_badge) Ui.Remove(_badge);
            _badge = null;
            bool walked = n.Standing != NodeStanding.Far && n.Standing != NodeStanding.Reachable;
            if (!n.Found.HasValue && (n.Kind == NodeKind.Unknown || n.Kind == NodeKind.Boss || !(walked || n.Kind == NodeKind.Trace || n.Kind == NodeKind.Rest || n.Kind == NodeKind.Elite))) return;
            const float size = WildLook.BadgeSide, icon = WildLook.BadgeIcon;
            _badge = BoxGraphic.Make(Lift, BadgeCss, _w / 2f + WildLook.BadgeX, _h / 2f + WildLook.FootDown(Kind) - WildLook.BadgeUp, size, size, "ocbg-explore-badge").rectTransform;
            Icon = n.Found.HasValue ? ExploreIcons.Ico(_badge, FoundIcon(n.Found.Value), icon, DsTokens.Amber) : ExploreIcons.Ico(_badge, n.Kind, icon, iconColor);
            Ui.Place(Icon.rectTransform, (size - icon) / 2f, (size - icon) / 2f);
        }

        private static string FoundIcon(EventKind kind) => kind switch { EventKind.HeavyChest => "chest", EventKind.Shrine => "altar", _ => nameof(NodeKind.Event) };

        /// <summary>
        /// The chamber of node n centred on (cx, cy) under the nodes layer: the box, the lift, the face (empty until the
        /// first SetStanding paints it and draws its icon) and the ripple ring.
        /// The states are the plain node's (SetStanding / SetLive / SetPinned / SetJump / Commit read the same), so the
        /// scene drives a chamber as it drives a node.
        /// </summary>
        public static ExploreNodeView MakeChamber(RectTransform parent, NodePanel n, StrataLayout s, StrataPalette palette, float cx, float cy)
        {
            if (n == null) throw new ArgumentNullException(nameof(n));
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (palette == null) throw new ArgumentNullException(nameof(palette));
            float w = s.Width(n.Kind), h = s.Height(n.Kind);
            var v = new ExploreNodeView
            {
                Id = n.Id, Row = n.Row, Kind = n.Kind, Layout = MapLayout.Full, _w = w, _h = h, _icon = s.Icon(n.Kind), _palette = palette,
            };
            ChamberCorners corners = StrataLayout.Corners(n.Id);

            v.El = Ui.Div(parent, "ocbg-explore-node ocbg-explore-chamber kind-" + ExploreStyle.KindClass(n.Kind), cx - w / 2f, cy - h / 2f, w, h);
            UiNode.Of(v.El).PointerEvents = PointerEvents.Auto;
            v.Hit = ClickArea.On(v.El);

            // a walked chamber shows by its dimmer light (no .is-resolved fade)
            v.Lift = Ui.Div(v.El, "ocbg-explore-node-lift", 0f, 0f, w, h);
            v._lift = CssStates.Of(v.Lift).Base(LiftCss).State(SHover, LiftHoverCss).State(SResolved, "");
            v._lift.Apply(instant: true);

            string Paint(NodeStanding at)
            {
                ChamberPaint p = palette.Chamber(at, n.Kind);
                return at == NodeStanding.Current ? ChamberCurrentCss(p) : ChamberPaintCss(p);
            }
            string faceCss = ChamberFaceCss(corners.Css, Paint(NodeStanding.Far));
            v.FaceBox = BoxGraphic.Make(v.Lift, faceCss, 0f, 0f, w, h, "ocbg-explore-node-face");
            v.FaceBox.raycastTarget = true;
            v.Face = v.FaceBox.rectTransform;
            v._face = CssStates.Of(v.FaceBox).Base(faceCss)
                .State(SCurrent, Paint(NodeStanding.Current))
                .State(SReachable, Paint(NodeStanding.Reachable) + " animation: ocbg-explore-beckon 2.4s ease-in-out infinite;")
                .State(SRevisit, Paint(NodeStanding.Revisit))
                .State(SResolved, Paint(NodeStanding.Resolved))
                .State(SFar, Paint(NodeStanding.Far))
                .State(SBoss, BossCss, n.Kind == NodeKind.Boss)
                .State(SJump, JumpCss)
                .State(SBossFar, BossFarCss);
            v._face.Apply(instant: true);

            string afterCss = ChamberAfterCss(corners.Css);
            v.After = BoxGraphic.Make(v.Face, afterCss, -3f, -3f, w + 6f, h + 6f, "after");
            UiNode.Of(v.After).Opacity = 0f;
            v.PlaceAfter();

            v.Hit.HoverChanged += on => v.SetHover(on);
            return v;
        }

        private static string Num(float v) => v.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

        // js: scenes/explore/ExploreScene.js:510
        /// <summary>
        /// rec.el.className = 'ocbg-explore-node kind-… ' + STANDING_CLASS[standing] and the face's icon redrawn in its
        /// colour. The class reset also drops is-arrived (a ripple stops) and is-live / is-pinned / is-jump, which the caller
        /// sets again before Commit (as updateMap toggles them right after).
        /// </summary>
        public void SetStanding(NodePanel n, Rgba iconColor)
        {
            if (n == null || !El) return;
            Standing = n.Standing;
            ClearArrived();
            NodeStanding s = n.Standing;
            _faceDirty |= _face.SetState(SCurrent, s == NodeStanding.Current, false);
            _faceDirty |= _face.SetState(SReachable, s == NodeStanding.Reachable, false);
            _faceDirty |= _face.SetState(SRevisit, s == NodeStanding.Revisit, false);
            _faceDirty |= _face.SetState(SResolved, s == NodeStanding.Resolved, false);
            _faceDirty |= _face.SetState(SFar, s == NodeStanding.Far, false);
            _faceDirty |= _face.SetState(SBossFar, Kind == NodeKind.Boss && s == NodeStanding.Far, false);
            _liftDirty |= _lift.SetState(SResolved, s == NodeStanding.Resolved, false);

            // rec.face.textContent = ''; rec.face.appendChild(ico(n.Kind, 44, nodeIconColor(n))): centred in the face (a
            // chamber's icon takes the ink that reads on its own light)
            if (Icon) Ui.Remove(Icon);
            Icon = null;
            if (Faceless)
            {
                if (_mark) DrawBadge(n, iconColor);
                return;
            }
            if (_palette != null) iconColor = CssColor.Parse(_palette.Chamber(s, Kind).Icon);
            float icon = _icon;
            Icon = ExploreIcons.Ico(Face, n.Kind, icon, iconColor);
            Ui.Place(Icon.rectTransform, (_w - icon) / 2f, (_h - icon) / 2f);
            Icon.transform.SetAsFirstSibling(); // ::after stays above the content
        }

        // js: scenes/explore/ExploreScene.js:517
        /// <summary>classList.toggle('is-live', on): the pointer cursor (no look of its own).</summary>
        public void SetLive(bool on) => Live = on;

        // js: scenes/explore/ExploreScene.js:518
        /// <summary>classList.toggle('is-pinned', on) (no rule draws it).</summary>
        public void SetPinned(bool on) => Pinned = on;

        // js: scenes/explore/ExploreScene.js:520
        /// <summary>classList.toggle('is-jump', on): trial, a 標の石 aimed that can land here.</summary>
        public void SetJump(bool on)
        {
            Jump = on;
            _faceDirty |= _face.SetState(SJump, on, false);
        }

        /// <summary>
        /// Whether the node beckons (NodePanel.Beckons). The entry stops beckoning as its battle starts with no change of
        /// standing (#1104), so a change applies the face again: its own shadow comes back.
        /// </summary>
        public void SetBeckon(bool on)
        {
            if (Beckon == on) return;
            Beckon = on;
            _faceDirty = true;
        }

        /// <summary>
        /// The recorded class changes applied at once (the browser's next style computation): the beckon stops when the
        /// node no longer beckons (its values go back first, so the new state's shadow is the one drawn), the states
        /// apply (transitions run, except on the first commit), and the beckon starts when it newly applies (the same
        /// animation name on a reachable node that became a jump target keeps running, as CSS does).
        /// </summary>
        public void Commit()
        {
            if (!El) return;
            bool instant = !_styled;
            bool beckoned = _beckon != null && _beckon.Running;
            // a landmark beckons by its ink and its sign, a way by its arrow; neither has a face to light
            bool beckons = !Faceless && (Beckon || Jump);
            if (Faceless) DrawInk();
            if (!beckons && _beckon != null)
            {
                _beckon.Stop();
                _beckon = null;
            }
            // The beckon keeps running across the change (a reachable node becomes, or stops being, a jump target): CSS
            // starts no box-shadow transition then (the before- and after-change styles both hold the animated shadow), and
            // what else differs between those states changes at once (border-style) or not at all (border-color amber).
            bool keep = beckoned && beckons;
            if (_faceDirty || instant)
            {
                _face.Apply(instant || keep);
                PlaceAfter();
                // the state machine wrote its own shadow over the running beckon: put the animated one back at once
                if (keep) Resample(_beckon);
            }
            if (_liftDirty || instant) _lift.Apply(instant);
            _faceDirty = _liftDirty = false;
            _styled = true;
            if (beckons && (_beckon == null || !_beckon.Running)) _beckon = PlayBeckon();
        }

        /// <summary>
        /// ocbg-explore-beckon on the face. Of its two box-shadow layers only the glow moves (0 0 0 0 → 0 0 18px 2px,
        /// amber 0 → 38 %); the card shadow holds still. The glow goes to BeckonGlow, so each frame meshes the glow
        /// alone and the face (background, border, card shadow, the boss outline) keeps its mesh. The two boxes give
        /// the triangles the face gave alone, in the same paint order (outer shadows, the last listed lowest, under the
        /// background), so the picture is the same.
        /// </summary>
        private CssAnimator PlayBeckon()
        {
            if (!BeckonGlow)
            {
                BeckonGlow = BoxGraphic.Make(Lift, new BoxStyle(), 0f, 0f, _w, _h, "beckon-glow");
                BeckonGlow.transform.SetSiblingIndex(Face.GetSiblingIndex());
            }
            // the glow's shape and the hole cut for the face follow the face's corners
            if (!BeckonGlow.Style.Radius.Equals(FaceBox.Style.Radius))
            {
                BeckonGlow.Style.Radius = FaceBox.Style.Radius;
                BeckonGlow.SetGeometryDirty();
            }
            AnimTarget t = AnimTarget.Of(FaceBox);
            t.UnderBox = BeckonGlow;
            t.UnderFrom = 1;
            return CssAnimator.Play(t, CssAnimation.Parse(BeckonAnim));
        }

        /// <summary>
        /// The face's ::after box. The face (position: absolute) is its containing block, so `inset: -3px` is measured from
        /// the face's padding box: the ring follows the face's border width in force (on an 88 px node, 2px: 90 × 90 at −1;
        /// is-current's 3px: 88 × 88 at 0, the node's own edge; is-resolved's 1px: 92 × 92 at −2).
        /// </summary>
        private void PlaceAfter()
        {
            if (!After || !FaceBox) return;
            const float inset = 3f;
            float bw = FaceBox.Style.Top.Used;
            float at = bw - inset;
            Ui.Place(After.rectTransform, at, at, _w - 2f * bw + 2f * inset, _h - 2f * bw + 2f * inset);
        }

        /// <summary>A running animation's value for now written again (after something else wrote the same property).</summary>
        private static void Resample(CssAnimator a)
        {
            if (a == null || !a.Running) return;
            if (a.Animation.TrySample(a.LocalTime, out AnimProps p)) a.Apply(p);
        }

        /// <summary>:hover on the node: the lift rises (transform 90ms std).</summary>
        public void SetHover(bool on)
        {
            if (_lift) _lift.SetState(SHover, on);
        }

        // js: scenes/explore/ExploreScene.js:1282
        /// <summary>classList.remove('is-arrived'); reflow; add('is-arrived'): the ripple runs again from its start.</summary>
        public void Arrive()
        {
            if (!After) return;
            ClearArrived();
            _ripple = CssAnimator.Play(After, RippleAnim);
        }

        // js: scenes/explore/ExploreScene.js:1285
        /// <summary>classList.remove('is-arrived'): the ripple stops where it is (it ended at 820 ms; the class goes at 900).</summary>
        public void ClearArrived()
        {
            if (_ripple == null) return;
            _ripple.Stop();
            _ripple = null;
        }

        /// <summary>explore.css:371 .ocbg-explore.is-interlude .ocbg-explore-node { pointer-events: none } (on = auto).</summary>
        public void SetPointerEvents(bool on)
        {
            if (El) UiNode.Of(El).PointerEvents = on ? PointerEvents.Auto : PointerEvents.None;
        }
    }
}
