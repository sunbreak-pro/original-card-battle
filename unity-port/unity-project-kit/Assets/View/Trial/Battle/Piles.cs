// The piles (PilesView; docs/BATTLE_SCENE.md §6c, battle-views §3.5): the three piles at x 32 + k·86, y 948 (sheets behind,
// the empty slot, the icon, the caption tip). A click on one opens its list (PileListOverlay). Port of
// scenes/battle/hud/piles.js, whose drawer the overlay takes the place of.
//
// Piles: draw, discard and exile, each a 64×84 card back with its 付録 A icon at 28 px, 22 px apart from x 32, y 948
// (PileLayout). Thickness is sheets laid 4 px apart behind the front one (PileLayout.SheetsBehind); an empty pile is a steel
// dashed slot. No number is written (B9: the piles read by their thickness). The CSS strings are hud.css's (and the DS's
// Ocb.*Css) verbatim.
using System;
using System.Collections.Generic;
using System.Globalization;
using Depiction;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    /// <summary>createPiles's opts: { tip, onToggle(kind), onDrawer(open) }.</summary>
    // js: scenes/battle/hud/piles.js:67
    public sealed class PilesOpts
    {
        public HudTip Tip;
        /// <summary>onToggle(kind): a pile was clicked (the hud hides the tip, plays uiClick and toggles that list).</summary>
        public Action<PileKind> OnToggle;
        /// <summary>onDrawer(open): the list opened or closed.</summary>
        public Action<bool> OnDrawer;
    }

    /// <summary>createPiles(env, opts) → { bind, setLog, toggle, close, open, covers, middle, shown, destroy } (piles.js:187).</summary>
    // js: scenes/battle/hud/piles.js:67
    public sealed class HudPiles
    {
        // js: scenes/battle/hud/piles.js:51
        private static readonly PileKind[] Kinds = { PileKind.Draw, PileKind.Discard, PileKind.Exile };

        /// <summary>
        /// CAPTION_H / CAPTION_BOTTOM: the pile's hover line names the pile only (PileList.TabLabel; no count, B9). A small
        /// caption on the hovered pile itself, under its icon, inside its 64×84 face: 16 px in ink on the opaque panel, 22 tall,
        /// 4 px over the pile's bottom edge, so the 28 px icon stays clear.
        /// </summary>
        // js: scenes/battle/hud/piles.js:64
        private const float CaptionH = 22f;
        // js: scenes/battle/hud/piles.js:65
        private const float CaptionBottom = 4f;

        // ---- hud.css:102-124 ----
        /// <summary>.ocbg-battle-pile.ocb-pile (hud.css:102).</summary>
        private const string PileHudCss = "position: absolute;";
        /// <summary>.ocbg-battle-pile .ocb-pile-sheet / .ocb-pile-face (hud.css:103).</summary>
        private const string SheetHudCss = "box-sizing: border-box;";
        /// <summary>.ocbg-battle-linetip.ocbg-battle-pilecap (hud.css:58).</summary>
        private const string PileCapCss = "height: 22px; padding: 0 6px; box-shadow: none; line-height: 20px;";

        /// <summary>One pile's host (hosts[kind]: { el, key, count }).</summary>
        private sealed class PileHost
        {
            public PileKind Kind;
            public RectTransform El;
            public ClickArea Area;
            public RectTransform Face;
            public bool Empty;
            public string Key = "";
            public int Count;
            /// <summary>The tip's owner (the JS `self`).</summary>
            public readonly object Self = new object();
        }

        private readonly BattleViewEnv _env;
        private readonly PilesOpts _opts;
        private readonly Dictionary<PileKind, PileHost> _hosts = new Dictionary<PileKind, PileHost>();
        private DepictionFrame _frame;
        private bool _shown;

        private PileListOverlay _list;
        private List<string> _logLines = new List<string>();

        // js: scenes/battle/hud/piles.js:67
        private HudPiles(BattleViewEnv env, PilesOpts opts)
        {
            _env = env;
            _opts = opts ?? new PilesOpts();
            RectTransform hud = env.Layer.Hud;
            foreach (PileKind kind in Kinds)
            {
                var p = new PileHost { Kind = kind };
                RectTransform host = Ocb.El(hud, "ocbg-battle-pile ocbg-battle-hit ocb-pile " + PileList.TabLabel(kind), Ocb.PileCss + PileHudCss);
                UiNode.Of(host).Place(PileLayout.LeftOf(kind), PileLayout.Top, PileLayout.Width, PileLayout.Height);
                p.El = host;
                p.Area = ClickArea.On(host);
                BattleHitTag.Mark(host);
                p.Area.Click += _ => _opts.OnToggle?.Invoke(kind);
                p.Area.Enter += _ =>
                {
                    if (_opts.Tip == null || !_shown) return;
                    RectTransform cap = HudUtil.LineTip(PileList.TabLabel(kind), null, PileCapCss);
                    cap.name = "ocbg-battle-linetip ocbg-battle-pilecap";
                    _opts.Tip.Show(cap, n =>
                    {
                        UiNode nn = UiNode.Of(n);
                        nn.Place(PileLayout.LeftOf(kind) + PileLayout.Width / 2f - nn.W / 2f,
                            PileLayout.Top + PileLayout.Height - CaptionBottom - CaptionH);
                    }, p.Self);
                };
                p.Area.Exit += _ => _opts.Tip?.Hide(p.Self);
                // .ocb-pile:hover .ocb-pile-face { border-color: var(--ink) }
                p.Area.HoverChanged += _ => RestyleFace(p);
                _hosts[kind] = p;
            }
        }

        /// <summary>createPiles(env, opts): the three piles in layer.hud (the list is made when it opens).</summary>
        // js: scenes/battle/hud/piles.js:67
        public static HudPiles Create(BattleViewEnv env, PilesOpts opts) => new HudPiles(env, opts);

        private void RestyleFace(PileHost p)
        {
            if (p.Face) Ocb.Restyle(p.Face, FaceCss(p));
        }

        /// <summary>The face's rule. In the painted frame the stone's hollow is the edge, except under the pointer; the draw pile keeps the drawn box under its painted back.</summary>
        private string FaceCss(PileHost p)
        {
            bool hover = p.Area && p.Area.Hovered;
            bool bare = _env.Frame != null && !HasBack(p.Kind, p.Empty) && !hover;
            return Ocb.PileFaceStyle(p.Empty, hover) + SheetHudCss + (bare ? BattleFrame.BareCss : "");
        }

        /// <summary>The painted card back lies on the draw pile, whose cards are face down.</summary>
        private bool HasBack(PileKind kind, bool empty) => _env.Frame != null && kind == PileKind.Draw && !empty;

        /// <summary>The back inside the box's 1 px border, so the hover's border still shows.</summary>
        private void LayBack(RectTransform sheet) =>
            ArtPlate.Make(sheet, _env.Frame.PileBack, 1f, 1f, PileLayout.Width - 2f, PileLayout.Height - 2f, name: "back");

        /// <summary>PilesView.Bind: the sheets behind, the empty slot, the icon.</summary>
        // js: scenes/battle/hud/piles.js:96
        private void DrawPile(PileKind kind, int count)
        {
            PileHost p = _hosts[kind];
            p.Count = count; // what the pile stands for (dataset.count, read by the dev pages' screen check)
            int behind = PileLayout.SheetsBehind(count);
            bool empty = PileLayout.IsEmpty(count);
            string key = behind.ToString(CultureInfo.InvariantCulture) + "/" + (empty ? "true" : "false");
            if (key == p.Key) return;
            p.Key = key;
            Ui.Clear(p.El);
            p.Empty = empty; // .is-empty
            for (int i = behind; i >= 1; i--)
            {
                RectTransform sheet = Ocb.El(p.El, "ocb-pile-sheet", Ocb.PileSheetCss + SheetHudCss);
                UiNode.Of(sheet).Place(0f, -PileLayout.SheetStep * i);
                // the sheets are the pile's too: a pointer over the part above the face is over the pile
                BoxGraphic g = sheet.GetComponent<BoxGraphic>();
                if (g) g.raycastTarget = true;
                if (_env.Frame != null) LayBack(sheet);
            }
            string faceCss = FaceCss(p);
            RectTransform face = Ocb.El(p.El, "ocb-pile-face", faceCss);
            UiNode.Of(face).Place(0f, 0f, PileLayout.Width, PileLayout.Height);
            if (HasBack(kind, empty)) LayBack(face);
            else Ocb.Icon(face, HudUtil.PileIcon[kind], PileLayout.IconSize, empty ? DsTokens.Steel : DsTokens.Ink);
            Ocb.Flow(face, faceCss, null, PileLayout.Width, PileLayout.Height);
            BoxGraphic fg = face.GetComponent<BoxGraphic>();
            if (fg) fg.raycastTarget = true;
            p.Face = face;
        }

        /// <summary>bind(f): the frame's piles — thickness, and the open list follows; a frame that shows none closes it.</summary>
        // js: scenes/battle/hud/piles.js:189
        public void Bind(DepictionFrame f)
        {
            _frame = f;
            PileFrame piles = f != null ? f.Piles : null;
            _shown = piles != null && piles.Shown;
            foreach (PileKind kind in Kinds)
            {
                PileHost p = _hosts[kind];
                if (p.El) UiNode.Of(p.El).Visible = _shown;
                if (_shown) DrawPile(kind, PileLayout.CountOf(piles, kind));
            }
            if (!_shown) Close();
            else _list?.Bind(piles);
        }

        /// <summary>setLog(lines): the log tab's lines (player.js); an open log tab follows.</summary>
        // js: scenes/battle/hud/piles.js:201
        public void SetLog(IReadOnlyList<string> lines)
        {
            _logLines = lines != null ? new List<string>(lines) : new List<string>();
            _list?.SetLog(_logLines);
        }

        /// <summary>toggle(kind): opens that pile's list, or closes it when it is the one that shows.</summary>
        // js: scenes/battle/hud/piles.js:206
        public void Toggle(PileKind kind)
        {
            if (_list == null)
            {
                _list = new PileListOverlay(_env, kind, _frame?.Piles, _logLines, Close);
                _opts.OnDrawer?.Invoke(true);
            }
            else if (_list.Kind == kind) Close();
            else _list.Show(kind);
        }

        // js: scenes/battle/hud/piles.js:210
        public void Close()
        {
            if (_list == null) return;
            _list.Destroy();
            _list = null;
            _opts.OnDrawer?.Invoke(false);
        }

        // js: scenes/battle/hud/piles.js:216
        public bool Open => _list != null;

        /// <summary>The list, while it is open, lies over the whole screen.</summary>
        // js: scenes/battle/hud/piles.js:220
        public bool Covers(StagePoint pt) => _list != null;

        /// <summary>middle(kind) = PilesView.MiddleOf.</summary>
        // js: scenes/battle/hud/piles.js:222
        public StagePoint Middle(PileKind kind) =>
            new StagePoint(PileLayout.LeftOf(kind) + PileLayout.Width / 2f, PileLayout.Top + PileLayout.Height / 2f);

        /// <summary>shown: the frame shows the piles.</summary>
        // js: scenes/battle/hud/piles.js:225
        public bool Shown => _shown;

        /// <summary>destroy().</summary>
        // js: scenes/battle/hud/piles.js:227
        public void Destroy()
        {
            Close();
            foreach (PileKind kind in Kinds)
            {
                PileHost p = _hosts[kind];
                if (p.El) Ui.Remove(p.El);
            }
        }

    }
}
