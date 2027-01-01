// One unit's numbers under its feet (battle-visual-v1 §4.5, §7.3, #1081), with no panel under them: the HP row (number,
// bar with the grey band that follows it down and the wick stripes of a held card's HP loss), an enemy's name, and the
// statuses, each an icon alone (its name, count and effect are in the 説明パネル a hover opens and a right click pins), which fold into
// "+n". While there is Guard the whole bar is the Guard's colour and its shield and number stand on it. An enemy's stamina
// is not drawn (2026-12-29); what it means for the player is the 崩し中 icon.
// It shows the values it is handed; the bar's width is the only thing derived here (a drawing scale, not a rule). In
// layer.panels.
//
// It began as a port of scenes/battle/hud/status.js (StatusBarView): the contract, the beats, the chips and their 説明パネル are
// still that file's; the panel, its 10 HP marks and the dashed shield of a Guard of 0 are gone, and every number and icon has
// a dark edge of its own. The rows' places are StatusRows.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Depiction;
using TMPro;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;
using UnityEngine.EventSystems;
using SPL = Depiction.StatusPanelLayout;

namespace Trial.Battle
{
    /// <summary>createStatusPanel's deps: { tip, onStamina(stamina, max), onPip(index, ms), onStaminaPop(ms) } (the player's go to the stamina tag).</summary>
    // js: scenes/battle/hud/status.js:71
    public sealed class StatusPanelDeps
    {
        public HudTip Tip;
        /// <summary>onStamina(stamina, max): the player's stamina is handed on to the stamina tag (StaminaShown).</summary>
        public Action<int, int> OnStamina;
        /// <summary>onPip(index, ms): one recovered point lights (the stamina tag's lightPip).</summary>
        public Action<int, float> OnPip;
        /// <summary>onStaminaPop(ms): a spend pops (the stamina tag's number).</summary>
        public Func<float, Promise> OnStaminaPop;
        /// <summary>The command battle's rows (CommandRows) in place of the card battle's (StatusRows).</summary>
        public bool Commands;
    }

    /// <summary>createStatusPanel(env, side, deps) → the panel's api (status.js:349). Implements hud.status(side, unit)'s contract.</summary>
    // js: scenes/battle/hud/status.js:73
    public sealed class HudStatusPanel : IStatusPanel
    {
        // ---- StatusBarView's own numbers (the prefab's, laid out again at run time) ----------------------------------------

        private const float NumberEdge = 2.5f;
        /// <summary>The chips' 説明パネル: 340 wide, its bottom 38 px over the chip's bottom, 16 px inside the screen.</summary>
        // js: scenes/battle/hud/status.js:33
        private const float TipWidth = 340f;
        // js: scenes/battle/hud/status.js:34
        private const float TipAbove = 38f;
        // js: scenes/battle/hud/status.js:35
        private const float TipEdge = 16f;
        /// <summary>The prefix a lasting stance's chip label carries (StatusChipText / StatusBarView.ChipText).</summary>
        // js: scenes/battle/hud/status.js:37
        private const string LastingPrefix = "構え・";
        /// <summary>The 説明パネル's two row heads (StatusBarView.ShowPanel). scene text</summary>
        // js: scenes/battle/hud/status.js:39
        private const string EffectHead = "効き方";
        // js: scenes/battle/hud/status.js:40
        private const string DecayHead = "減り方";
        /// <summary>The +n chip's rows join a chip and its effect with this (StatusBarView.ShowPanel). scene text</summary>
        // js: scenes/battle/hud/status.js:42
        private const string RestJoin = "：";

        // ---- the rules the parts wear (the chips' are hud.css's, verbatim; the DS rules are Ocb.*Css) --------------------

        private const string StatCss = "position: absolute; color: var(--ink);";
        private const string BarCss = "position: absolute; border-radius: 4px; background: rgba(10,12,20,.82); box-shadow: ";
        /// <summary>The bar's edge, one for every unit, and outside it the focus's amber.</summary>
        private const string BarEdge = "0 0 0 2px var(--ground)", BarEdgeFocus = ", 0 0 0 4px var(--amber), 0 0 14px 5px rgba(232,168,76,.6)";
        /// <summary>hud.css:14 .ocbg-battle-bar &gt; i</summary>
        private const string BarPartCss = "position: absolute; top: 0; bottom: 0; left: 0;";
        /// <summary>hud.css:15 .ocbg-battle-bar-fill</summary>
        private const string BarFillCss = "background: var(--crimson);";
        /// <summary>The bar while the unit has Guard (#1080).</summary>
        private const string GuardFillCss = "background: var(--guard);";
        private const string DownFillCss = "background: var(--steel);";
        private const string GuardCss = "position: absolute; display: flex; align-items: center; gap: 3px;";
        private const string NameCss = "position: absolute; display: flex; align-items: center;";
        /// <summary>hud.css:44 .ocbg-battle-chips</summary>
        private const string ChipsCss = "position: absolute; display: flex; flex-wrap: wrap; align-content: flex-start; gap: 5px;";
        /// <summary>A status with an icon stands as the icon alone, in a box for the pointer.</summary>
        private const float StatusIconPx = 26f, StatusArtPx = 28f;
        /// <summary>hud.css:45 .ocbg-battle-chip (a status with no icon, "+n"), on the opaque ground its panel used to give it</summary>
        private const string ChipCss = "background: var(--panel-solid); pointer-events: auto; box-sizing: border-box; color: var(--ink); transform-origin: 50% 50%;";
        /// <summary>hud.css:46 .ocbg-battle-chip .ocb-mono</summary>
        private const string ChipMonoCss = "font-variant-numeric: tabular-nums;";
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>One chip's view: { el, chip, rest } (status.js:233), with its node, box and :hover.</summary>
        private sealed class ChipView
        {
            public RectTransform El;
            public UiNode Node;
            public StatusChip Chip;
            /// <summary>The chips a "+n" chip stands for; null for a word's own chip.</summary>
            public List<StatusChip> Rest;
            public bool Self;
            public bool Boss;
            public bool Hover;
        }

        /// <summary>chipStamps' value: { stamp, stacks }.</summary>
        private struct ChipStamp
        {
            public int Stamp;
            public int Stacks;
        }

        private readonly BattleViewEnv _env;
        private readonly StatusPanelDeps _deps;
        private readonly bool _foe;
        private readonly bool _commands;
        private bool _who;
        private readonly HudTip _tip;

        // ---- st (status.js:78) ----
        private float _width;
        private float _left;
        private int _hpMax = 1;
        private int _hp;
        private float _fill;
        private float _trail;
        private int _loss;
        private int _guard = -1;
        private int _stamina;
        /// <summary>The shield is breaking: it stands until the crack ends though the Guard is 0.</summary>
        private bool _cracking;
        private int _crackToken;
        private bool _down;
        private List<StatusChip> _chips = new List<StatusChip>();
        private string _chipKey = "";
        private int _rows;
        private float _chipsW;
        private bool _shown = true;
        private string _name = "";
        private bool _yielded;
        private bool _placed;
        private bool _greying;
        private int _greyToken;
        private bool _focus;
        private float? _greyOpacity;
        private float _greyGray;

        // ---- parts (status.js:84-110) ----
        private readonly RectTransform _el;
        private readonly UiNode _elNode;
        private readonly TextMeshProUGUI _hpNum;
        private readonly RectTransform _trailEl;
        private readonly RectTransform _fillEl;
        private readonly HatchGraphic _wickEl;
        private readonly RectTransform _bar;
        private readonly RectTransform _barInner;
        private readonly PathGraphic _guardIcon;
        private readonly TextMeshProUGUI _guardNum;
        private readonly RectTransform _guardBadge;
        private readonly RectTransform _chipsEl;
        private readonly RectTransform _nameEl;
        private TextMeshProUGUI _nameText;
        // The bar's box and its rounded clip (overflow: hidden).
        private float _barPw;
        private float _barPh;
        private List<Vec2> _barClip = new List<Vec2>();

        // js: scenes/battle/hud/status.js:193
        private List<ChipView> _chipViews = new List<ChipView>();
        // js: scenes/battle/hud/status.js:200
        private readonly Dictionary<string, ChipStamp> _chipStamps = new Dictionary<string, ChipStamp>(StringComparer.Ordinal);
        // js: scenes/battle/hud/status.js:201
        private int _chipStampNow;

        // js: scenes/battle/hud/status.js:73
        private HudStatusPanel(BattleViewEnv env, UnitSide side, StatusPanelDeps deps)
        {
            _env = env ?? throw new ArgumentNullException(nameof(env));
            Side = side;
            _deps = deps ?? new StatusPanelDeps();
            _foe = side == UnitSide.Enemy;
            _commands = _deps.Commands;
            _tip = _deps.Tip;

            // ---- parts ----
            // js: scenes/battle/hud/status.js:84
            _el = Ocb.El(env.Layer.ByFigures, "ocbg-battle-stat" + (_foe ? " is-foe" : " is-self"), StatCss);
            _elNode = UiNode.Of(_el);
            _hpNum = Label.Make(_el, "", _commands ? CommandNumber(CommandRows.NumberPx, Rgba.White, CommandRows.BarH).WithAlign(TextAlign.Center)
                : Ocb.EdgedNumber(StatusRows.NumberPx, NumberEdge, DsTokens.Ink), 0f, 0f, 0f, StatusRows.NumberPx, "ocbg-battle-stat-hp");
            UiNode.Of(_hpNum.rectTransform);
            _bar = Ocb.El(_el, "ocbg-battle-bar", BarLook());
            _barInner = Ui.Div(_bar, "padding-box");
            UiNode.Of(_barInner);
            // js: scenes/battle/hud/status.js:575 the grey band (whiff 85 %) behind the fill: trailEl.style.background = mix('miss', 85)
            _trailEl = Ocb.El(_barInner, "ocbg-battle-bar-trail", BarPartCss + "background: " + HudUtil.Mix("miss", 85f) + ";");
            _fillEl = Ocb.El(_barInner, "ocbg-battle-bar-fill", BarPartCss + BarFillCss);
            // js: scenes/battle/hud/status.js:139 HpWickSpec: 3 px of wick, 3 px of the bar between, running ／ (the mockup's 135° gradient).
            _wickEl = HatchGraphic.Stripes(_barInner, 0f, 0f, 0f, 0f, HpWickSpec.AngleDegrees, 0f, HpWickSpec.StripeWidth, HpWickSpec.Period,
                DsTokens.Wick, 0f, "ocbg-battle-bar-wick");
            _wickEl.TrySetStripesCss("repeating-linear-gradient(" + Ocb.Num(HpWickSpec.AngleDegrees) + "deg, " + HudUtil.Tok("wick") + " 0 "
                + Ocb.Num(HpWickSpec.StripeWidth) + "px, transparent " + Ocb.Num(HpWickSpec.StripeWidth) + "px " + Ocb.Num(HpWickSpec.Period) + "px)");
            _wickEl.gameObject.SetActive(false); // .ocbg-battle-bar-wick { display: none }
            // js: scenes/battle/hud/status.js:95 The Guard badge: the shield with its number beside it, one part that pops and shakes.
            _guardBadge = Ocb.El(_el, "ocbg-battle-guard", GuardCss);
            if (_commands)
            {
                _guardIcon = PathGraphic.Make(_guardBadge, 0f, 0f, CommandRows.ShieldW, CommandRows.ShieldH, "shield");
                _guardIcon.AddFill(CommandRows.Shield, DsTokens.Guard);
                TextStyle on = StoneArt.Number(CommandRows.ShieldPx, Rgba.Hex(0x0c1d26)).WithLineHeight(CommandRows.ShieldH - 4f).WithAlign(TextAlign.Center);
                _guardNum = Label.Make(_guardBadge, "", on, 0f, 0f, CommandRows.ShieldW, CommandRows.ShieldH - 4f, "ocbg-battle-guard-num");
                _hpNum.transform.SetSiblingIndex(_bar.GetSiblingIndex() + 1);
            }
            else
            {
                _guardIcon = Ocb.EdgedIcon(_guardBadge, "shield", StatusRows.GuardIcon, DsTokens.Guard, NumberEdge);
                _guardNum = Ocb.Text(_guardBadge, "", Ocb.EdgedNumber(StatusRows.GuardNumber, NumberEdge, DsTokens.Ink), "ocbg-battle-guard-num");
            }
            UiNode.Of(_guardNum.rectTransform);
            // js: scenes/battle/hud/status.js:108
            _chipsEl = Ocb.El(_el, "ocbg-battle-chips", ChipsCss);
            _nameEl = Ocb.El(_el, "ocbg-battle-stat-name", NameCss);

            // js: scenes/battle/hud/status.js:570
            SetWidth(_foe ? SPL.EnemyWidth : SPL.PlayerWidth);
            PlaceAt(0f);
            SetGuardNow(0);
            RenderChips(true);
        }

        /// <summary>createStatusPanel(env, side, deps): the panel in layer.panels, at its default width, placed at 0, Guard 0, no chips.</summary>
        // js: scenes/battle/hud/status.js:73
        public static HudStatusPanel Create(BattleViewEnv env, UnitSide side, StatusPanelDeps deps = null) => new HudStatusPanel(env, side, deps);

        private BattleClock Clock => _env.Clock;

        // js: scenes/battle/hud/status.js:50
        /// <summary>
        /// StatusBarView.Copy: a source from before #242 marks a stance as a chip with no stacks and no family. A copy, so the
        /// frame's chips are never written to.
        /// </summary>
        private static StatusChip CopyChip(StatusChip c)
        {
            string label = c.Label ?? "";
            bool lasting = c.Kind == ChipKind.Lasting || (c.Stacks <= 0 && label.StartsWith(LastingPrefix, StringComparison.Ordinal));
            return new StatusChip
            {
                Label = label,
                Stacks = c.Stacks,
                Kind = lasting ? ChipKind.Lasting : c.Kind,
                Title = c.Title ?? "",
                Group = c.Group ?? "",
                Effect = c.Effect ?? "",
                Decay = c.Decay ?? "",
            };
        }

        /// <summary>chipText(c) = StatusBarView.ChipText: "出血 2", a stance "水の構え ∞ ×2" (no "×1"), or "+n".</summary>
        // js: scenes/battle/hud/status.js:58
        public static string ChipText(StatusChip c)
        {
            if (c == null) return "";
            string label = c.Label ?? "";
            if (c.Kind == ChipKind.Lasting)
            {
                string name = label.StartsWith(LastingPrefix, StringComparison.Ordinal) ? label.Substring(LastingPrefix.Length) : label;
                return name + " ∞" + (c.Stacks > 1 ? " ×" + c.Stacks.ToString(Inv) : "");
            }
            if (label.StartsWith("+", StringComparison.Ordinal)) return label;
            return label + " " + c.Stacks.ToString(Inv);
        }

        // ---- fixed parts of the layout ------------------------------------------------------------------------------

        /// <summary>
        /// layoutHpRow: the number and the bar at their places (StatusRows), the bar as wide as the row leaves it. The
        /// bar's parts follow in px (the browser's percentages do it by themselves).
        /// </summary>
        // js: scenes/battle/hud/status.js:116
        private void LayoutHpRow()
        {
            if (_commands)
            {
                UiNode.Of(_hpNum.rectTransform).Place(0f, 0f, _width, CommandRows.BarH);
                UiNode.Of(_bar).Place(0f, 0f, _width, CommandRows.BarH);
                SizeBarInside(_width);
                DrawBar();
                DrawWick();
                LayoutGuard();
                LayoutName();
                return;
            }
            const float mid = StatusRows.RowH / 2f, barTop = mid - StatusRows.BarH / 2f;
            UiNode.Of(_hpNum.rectTransform).Place(0f, mid - StatusRows.NumberPx / 2f, StatusRows.NumberW(_hpMax), StatusRows.NumberPx);
            float barLeft = StatusRows.BarLeft(_hpMax), barW = StatusRows.BarW(_width, _hpMax);
            UiNode.Of(_bar).Place(barLeft, barTop, barW, StatusRows.BarH);
            SizeBarInside(barW);
            DrawBar();
            DrawWick();
            LayoutGuard();
            LayoutName();
        }

        /// <summary>The bar's inside and the rounded clip its parts share (overflow: hidden).</summary>
        private void SizeBarInside(float barW)
        {
            if (Math.Abs(barW - _barPw) < 1e-4f && _barClip.Count > 0) return;
            _barPw = barW;
            _barPh = _commands ? CommandRows.BarH : StatusRows.BarH;
            UiNode.Of(_barInner).Place(0f, 0f, _barPw, _barPh);
            _barClip = Shapes.RoundRect(new RectF(0f, 0f, _barPw, _barPh), CornerSet.All(_commands ? CommandRows.Round : 4f)).Points;
            Clip(_trailEl, 0f);
            Clip(_fillEl, 0f);
        }

        private void Clip(RectTransform part, float left)
        {
            BoxGraphic g = part ? part.GetComponent<BoxGraphic>() : null;
            if (g) g.ClipConvex = Translate(_barClip, -left);
        }

        private static List<Vec2> Translate(List<Vec2> pts, float dx)
        {
            var o = new List<Vec2>(pts.Count);
            foreach (Vec2 p in pts) o.Add(new Vec2(p.X + dx, p.Y));
            return o;
        }

        // ---- drawing --------------------------------------------------------------------------------------------------

        // js: scenes/battle/hud/status.js:143
        private float WidthOf(int hp) => HudUtil.Clamp(hp / (float)_hpMax, 0f, 1f);

        // js: scenes/battle/hud/status.js:145
        private void DrawBar()
        {
            // fillEl.style.width = (st.fill * 100).toFixed(3) + '%' (of the bar's padding box)
            UiNode.Of(_fillEl).Place(0f, 0f, _barPw * Fixed(_fill * 100f, 3) / 100f, _barPh);
            UiNode.Of(_trailEl).Place(0f, 0f, _barPw * Fixed(_trail * 100f, 3) / 100f, _barPh);
        }

        /// <summary>StatusBarView.RenderWick: the stripes over the part of the bar a held card would empty.</summary>
        // js: scenes/battle/hud/status.js:151
        private void DrawWick()
        {
            float from = 0f, to = 0f;
            bool ok = _foe && HpWickSpec.Span(_hp, _hpMax, _loss, out from, out to);
            if (!ok)
            {
                _wickEl.gameObject.SetActive(false);
                return;
            }
            _wickEl.gameObject.SetActive(true);
            float left = _barPw * Fixed(from * 100f, 3) / 100f;
            float width = _barPw * Fixed((to - from) * 100f, 3) / 100f;
            Ui.Place(_wickEl.rectTransform, left, 0f, width, _barPh);
            _wickEl.ClipConvex = Translate(_barClip, -left);
        }

        /// <summary>setWidth(w): the panel's width (the HP bar follows).</summary>
        // js: scenes/battle/hud/status.js:179 (setWidth)
        public void SetWidth(float w)
        {
            float width = Math.Max(StatusRows.NumberPx, w);
            if (Math.Abs(width - _width) < 0.01f) return;
            _width = width;
            _elNode.W = width;
            LayoutHpRow();
            RenderChips(true);
        }

        // ---- chips (§4.5 / §7.3) ---------------------------------------------------------------------------------------

        /// <summary>
        /// battle_ui_ux_v2 §1.6 「並べる順は、最後にスタックが変わった順（新しいものが左）」 and §5.10 順 2 「新規は列の左端に入り」 (review 21):
        /// each word keeps the stamp of the last time its stacks changed, and the row reads newest first, so the oldest fold into
        /// 「+n」. The opening frame keeps the frame's own order. The sort is stable, as Array.prototype.sort.
        /// </summary>
        // js: scenes/battle/hud/status.js:202
        private List<StatusChip> OrderChips(List<StatusChip> list)
        {
            bool fresh = _chipStamps.Count == 0;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int k = 0; k < list.Count; k++)
            {
                StatusChip c = list[k];
                seen.Add(c.Label);
                if (!_chipStamps.TryGetValue(c.Label, out ChipStamp was))
                    _chipStamps[c.Label] = new ChipStamp { Stamp = fresh ? -k : ++_chipStampNow, Stacks = c.Stacks };
                else if (was.Stacks != c.Stacks)
                    _chipStamps[c.Label] = new ChipStamp { Stamp = ++_chipStampNow, Stacks = c.Stacks };
            }
            var gone = new List<string>();
            foreach (string label in _chipStamps.Keys) if (!seen.Contains(label)) gone.Add(label);
            foreach (string label in gone) _chipStamps.Remove(label);
            var order = new List<KeyValuePair<int, StatusChip>>(list.Count);
            for (int k = 0; k < list.Count; k++) order.Add(new KeyValuePair<int, StatusChip>(k, list[k]));
            order.Sort((a, b) =>
            {
                int d = _chipStamps[b.Value.Label].Stamp.CompareTo(_chipStamps[a.Value.Label].Stamp);
                return d != 0 ? d : a.Key.CompareTo(b.Key);
            });
            var sorted = new List<StatusChip>(list.Count);
            foreach (KeyValuePair<int, StatusChip> kv in order) sorted.Add(kv.Value);
            // 崩し中 stands first whatever came after it, so it never folds into 「+n」.
            int broken = sorted.FindIndex(c => c.Label == HudUtil.BrokenLabel);
            if (broken > 0)
            {
                StatusChip mark = sorted[broken];
                sorted.RemoveAt(broken);
                sorted.Insert(0, mark);
            }
            return sorted;
        }

        /// <summary>The chip's declarations: .ocb-chip, .is-self, .is-boss, :hover (bundle.css order), then .ocbg-battle-chip.</summary>
        private static string ChipBoxCss(bool self, bool boss, bool hover) =>
            Ocb.ChipCss + (self ? Ocb.ChipSelfCss : "") + (boss ? Ocb.ChipBossCss : "") + (hover ? Ocb.ChipHoverCss : "") + ChipCss;

        // js: scenes/battle/hud/status.js:215
        private ChipView ChipEl(StatusChip c, List<StatusChip> rest)
        {
            if (_commands && rest == null)
            {
                ChipView plain = CountedIcon(c);
                if (plain != null) return plain;
            }
            bool self = c.Kind == ChipKind.OnSelf || c.Kind == ChipKind.Lasting;
            bool boss = c.Kind == ChipKind.Boss;
            HudStatusIcon? known = HudUtil.StatusIconOf(c.Label);
            if (rest == null && c.Kind != ChipKind.Lasting && known.HasValue)
            {
                RectTransform box = Ui.Div(_chipsEl, "ocbg-battle-statusicon", 0f, 0f, StatusRows.ChipH, StatusRows.ChipH);
                Ocb.Fixed(box);
                RectTransform art = Ocb.GameIcon(box, known.Value.Id, StatusArtPx);
                const float inset = (StatusRows.ChipH - StatusIconPx) / 2f, artInset = (StatusRows.ChipH - StatusArtPx) / 2f;
                if (art) Ui.Place(art, artInset, artInset);
                else Ui.Place(Ocb.EdgedIcon(box, known.Value.Id, StatusIconPx, DsTokens.Ink, NumberEdge).rectTransform, inset, inset);
                var icon = new ChipView { El = box, Node = UiNode.Of(box), Chip = c };
                TakePointer(icon);
                return icon;
            }
            string css = ChipBoxCss(self, boss, false);
            RectTransform node = Ocb.El(_chipsEl, "ocb-chip ocbg-battle-chip" + (self ? " is-self" : "") + (boss ? " is-boss" : ""), css);
            TextStyle text = Ocb.TextOf(Ocb.ChipCss + ChipCss);
            TextStyle mono = Ocb.TextOf(Ocb.ChipCss + ChipCss + Ocb.MonoCss + Ocb.ChipMonoCss + ChipMonoCss);
            if (rest != null)
            {
                Ocb.Text(node, c.Label, mono, "ocb-mono");
            }
            else if (c.Kind == ChipKind.Lasting)
            {
                string name = c.Label.StartsWith(LastingPrefix, StringComparison.Ordinal) ? c.Label.Substring(LastingPrefix.Length) : c.Label;
                Ocb.Text(node, name, text, "span");
                Ocb.Icon(node, "infinity", 18f, DsTokens.HpText);
                if (c.Stacks > 1) Ocb.Text(node, "×" + c.Stacks.ToString(Inv), mono, "ocb-mono");
            }
            else
            {
                Ocb.Text(node, c.Label, text, "span");
                Ocb.Text(node, c.Stacks.ToString(Inv), mono, "ocb-mono");
            }
            Ocb.Flow(node, css);
            var view = new ChipView { El = node, Node = UiNode.Of(node), Chip = c, Rest = rest, Self = self, Boss = boss };
            TakePointer(view).HoverChanged += on =>
            {
                // .ocb-chip:hover { border-color: var(--ink); background: rgba(255,255,255,.1) }
                view.Hover = on;
                if (view.El) Ocb.Restyle(view.El, ChipBoxCss(view.Self, view.Boss, on));
            };
            return view;
        }

        /// <summary>The command battle's status: its picture and how much of it there is. A stance that counts something shows the count's picture after its own.</summary>
        private ChipView CountedIcon(StatusChip c)
        {
            bool stance = c.Kind == ChipKind.Lasting;
            HudStatusIcon? known = HudUtil.StatusIconOf(c.Label);
            if (!stance && !known.HasValue) return null;
            RectTransform box = Ui.Div(_chipsEl, "command-status", 0f, 0f, CommandRows.Icon, CommandRows.Icon);
            Ocb.Fixed(box);
            float x = 0f;
            void Picture(string id)
            {
                RectTransform art = null;
                Sprite mark = id == "stance" ? StoneArt.Part(BattleIcons.MarkOfStance(c.Label) ?? "") : null;
                if (mark) art = ArtPlate.Make(box, mark, 0f, 0f, CommandRows.Icon, CommandRows.Icon, name: "mark").rectTransform;
                else art = Ocb.GameIcon(box, id, CommandRows.Icon);
                if (art) Ui.Place(art, x, 0f);
                else Ui.Place(Ocb.EdgedIcon(box, id, CommandRows.Icon, DsTokens.Ink, NumberEdge).rectTransform, x, 0f);
                x += CommandRows.Icon + CommandRows.IconGap;
            }
            if (stance) Picture("stance");
            if (known.HasValue && (!stance || c.Stacks > 0)) Picture(known.Value.Id);
            string count = CommandRows.Count(c.Stacks);
            if (count.Length > 0)
            {
                TextStyle st = CommandNumber(CommandRows.CountPx, Rgba.Hex(CommandRows.CountInk(c.Kind, c.Label)), CommandRows.Icon);
                float w = Ocb.TextWidth(count, st);
                Label.Make(box, count, st, x, 0f, w + 2f, CommandRows.Icon);
                x += w + CommandRows.IconGap;
            }
            UiNode node = UiNode.Of(box);
            node.Place(0f, 0f, x - CommandRows.IconGap, CommandRows.Icon);
            var view = new ChipView { El = box, Node = node, Chip = c };
            TakePointer(view);
            return view;
        }

        private static TextStyle CommandNumber(float px, Rgba ink, float line) => StoneArt.Number(px, ink).WithLineHeight(line).WithOutline(2f, Rgba.Hex(0x0b0d12));

        /// <summary>The chip's own box takes the pointer (pointer-events: auto) and opens its 説明パネル.</summary>
        private ClickArea TakePointer(ChipView view)
        {
            ClickArea area = ClickArea.On(view.El);
            // js: scenes/battle/hud/status.js:234
            area.Enter += _ => ShowChipTip(view);
            // js: scenes/battle/hud/status.js:235
            area.Exit += _ => { if (_tip != null) _tip.Hide(view); };
            // js: scenes/battle/hud/status.js:237 §3.13: a right click pins the same panel (効き方 / 減り方) until a
            // click, Esc or another right click. contextmenu fires on the right button's release (Windows), on the chip under it.
            area.Up += e =>
            {
                if (e == null || e.button != PointerEventData.InputButton.Right || !area.Hovered) return;
                _env.MarkContextPinned(); // e.ocbgPinned = true
                ShowChipTip(view, true);
            };
            return area;
        }

        /// <summary>
        /// StatusBarView.RenderChips: the first few (StatusRows); the rest gather in one "+n" chip whose panel lists
        /// them. The row wraps 5 px apart where a line leaves an enemy too little width.
        /// </summary>
        // js: scenes/battle/hud/status.js:245
        private void RenderChips(bool force)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < _chips.Count; i++)
            {
                StatusChip c = _chips[i];
                if (i > 0) sb.Append(';');
                sb.Append((int)c.Kind).Append('|').Append(c.Label).Append('|').Append(c.Stacks.ToString(Inv));
            }
            sb.Append('@').Append(Ocb.Num(_width));
            string key = sb.ToString();
            int most = _commands ? CommandRows.Chips : _foe ? StatusRows.EnemyChips : StatusRows.PlayerChips;
            bool gather = _chips.Count > most;
            int shown = gather ? most - 1 : _chips.Count;
            if (!force && key == _chipKey)
            {
                // Review 16: the same chips, but their texts may be new — a cue's setStatus made the chip with empty Group /
                // Effect / Decay, and the event's frame brings them. The views take the frame's chips (their 説明パネル reads them).
                for (int i = 0; i < _chipViews.Count; i++)
                {
                    ChipView v = _chipViews[i];
                    if (v.Rest != null) v.Rest = _chips.GetRange(shown, _chips.Count - shown);
                    else if (i < _chips.Count) v.Chip = _chips[i];
                }
                return;
            }
            _chipKey = key;
            if (_tip != null) foreach (ChipView v in _chipViews) _tip.Hide(v);
            Ui.Clear(_chipsEl);
            _chipViews = new List<ChipView>();
            for (int i = 0; i < shown; i++) _chipViews.Add(ChipEl(_chips[i], null));
            if (gather)
            {
                List<StatusChip> rest = _chips.GetRange(shown, _chips.Count - shown);
                _chipViews.Add(ChipEl(new StatusChip { Label = "+" + rest.Count.ToString(Inv), Stacks = 0, Kind = ChipKind.OnSelf }, rest));
            }
            // The rows the wrap made (one per distinct top), for the height (StatusRows.Height).
            var tops = new HashSet<int>();
            if (_chipViews.Count > 0)
            {
                FlexResult r = Ocb.Flow(_chipsEl, _commands ? ChipsCss + "justify-content: center;" : ChipsCss, null, ChipsW);
                if (r.Line != null) foreach (int line in r.Line) tops.Add(line);
            }
            _rows = _chipViews.Count > 0 ? Math.Max(1, tops.Count) : 0;
            LayoutRows();
            // How far from the panel's left edge its chips reach (the hover line keeps off them when it must cover the panel).
            float chipsW = 0f;
            foreach (ChipView v in _chipViews) chipsW = Math.Max(chipsW, v.Node.X + v.Node.W);
            _chipsW = chipsW;
        }

        // js: scenes/battle/hud/status.js:280
        private ChipView ChipOf(string label)
        {
            foreach (ChipView v in _chipViews) if (v.Rest == null && v.Chip.Label == label) return v;
            return null;
        }

        /// <summary>StatusBarView.ShowPanel: the word's 説明パネル above the chip, kept inside the screen.</summary>
        // js: scenes/battle/hud/status.js:285
        private void ShowChipTip(ChipView view, bool pin = false)
        {
            if (_tip == null || !_shown || view == null || !view.El) return;
            RectTransform node = BuildChipTip(view);
            Action<RectTransform> place = n =>
            {
                if (!n || !view.El) return;
                UiNode nn = UiNode.Of(n);
                float chipLeft = _left + ChipsX + view.Node.X;
                float chipBottom = Top + ChipTop + view.Node.Y + (_commands ? CommandRows.Icon : StatusRows.ChipH);
                nn.Place(HudUtil.Clamp(chipLeft, TipEdge, L.W - TipEdge - TipWidth), chipBottom - TipAbove - nn.H);
            };
            if (pin) _tip.Pin(node, place, view);
            else _tip.Show(node, place, view);
        }

        /// <summary>
        /// The 説明パネル's node: div.ocb-tip.ocbg-battle-chiptip (340 wide) — the head (the word's icon 20, or ∞ for a stance; the
        /// title; the family as small at the right), then 効き方 / 減り方 rows, or for "+n" one row per hidden chip
        /// (chipText：effect). Laid out as the DS's .ocb-tip with hud.css's chip-tip rules over it.
        /// </summary>
        // js: scenes/battle/hud/status.js:286-302
        private RectTransform BuildChipTip(ChipView view)
        {
            StatusChip c = view.Chip;
            bool rest = view.Rest != null;
            var tip = new HudDetailTip(_env.Layer.Over, TipWidth, "ocbg-battle-chiptip");
            RectTransform head = tip.Head;
            HudStatusIcon? known = !rest ? HudUtil.StatusIconOf(c.Label) : (HudStatusIcon?)null;
            if (known.HasValue)
            {
                if (!Ocb.GameIcon(head, known.Value.Id, 24f)) Ocb.Icon(head, known.Value.Id, 20f, DsTokens.Ink);
            }
            else if (c.Kind == ChipKind.Lasting) Ocb.Icon(head, "infinity", 20f, DsTokens.HpText);
            string title = rest ? c.Label : (string.IsNullOrEmpty(c.Title) ? ChipText(c) : c.Title);
            tip.Title(title);
            if (!rest) tip.Aside(c.Group);
            var rows = new List<string>();
            if (rest)
            {
                foreach (StatusChip o in view.Rest) rows.Add(HudDetailTip.Esc(ChipText(o) + RestJoin + (o.Effect ?? "")));
            }
            else if (!string.IsNullOrEmpty(c.Effect) || !string.IsNullOrEmpty(c.Decay))
            {
                rows.Add(HudDetailTip.Row(EffectHead, c.Effect));
                rows.Add(HudDetailTip.Row(DecayHead, c.Decay));
            }
            return tip.Finish(rows);
        }

        // ---- the Guard, on the bar --------------------------------------------------------------------------------------------

        /// <summary>The Guard badge shows: there is Guard, or it is breaking.</summary>
        private bool GuardShown => _guard > 0 || _cracking;

        private float Top => _commands ? CommandRows.Top : L.PanelTop;

        private float ChipTop => _commands ? CommandRows.RowTop : StatusRows.ChipTop(Named);

        // The command battle's row is wider than the bar, and centred under it.
        private float ChipsX => _commands ? -_width * .32f : 0f;

        private float ChipsW => _width - 2f * ChipsX;

        private void LayoutRows()
        {
            _elNode.H = Height;
            UiNode.Of(_chipsEl).Place(ChipsX, ChipTop);
        }

        // js: scenes/battle/hud/status.js:313
        private void SetGuardNow(int guard)
        {
            Label.SetText(_guardNum, guard.ToString(Inv));
            _guard = guard;
            StyleFill();
            LayoutGuard();
        }

        /// <summary>The bar's colour: a fallen unit's grey, the Guard's while it has any, else the HP's.</summary>
        private void StyleFill() => Ocb.Restyle(_fillEl, BarPartCss + (_down ? DownFillCss : _guard > 0 ? (_commands ? "background: #4f9cc0;" : GuardFillCss) : BarFillCss));

        // js: scenes/battle/hud/status.js:128
        private void LayoutGuard()
        {
            if (_commands)
            {
                UiNode shield = UiNode.Of(_guardBadge);
                shield.Visible = GuardShown;
                shield.Place(-CommandRows.ShieldW / 2f, (CommandRows.BarH - CommandRows.ShieldH) / 2f, CommandRows.ShieldW, CommandRows.ShieldH);
                shield.SetOrigin(0.5f, 0.5f);
                return;
            }
            Remeasure(_guardNum);
            Ocb.Flow(_guardBadge, GuardCss, null, null, StatusRows.RowH);
            UiNode badge = UiNode.Of(_guardBadge);
            badge.Visible = GuardShown;
            badge.Place(StatusRows.BarLeft(_hpMax) + StatusRows.GuardInset, 0f);
            badge.SetOrigin(StatusRows.GuardIcon / 2f / Math.Max(1f, badge.W), 0.5f);
        }

        /// <summary>A label measured again from its text before a flex layout (the solver fixed its last box).</summary>
        private static void Remeasure(TMP_Text t)
        {
            LabelState st = Label.StateOf(t);
            st.AutoW = true;
            st.AutoH = true;
        }

        // ---- HP -------------------------------------------------------------------------------------------------------

        // js: scenes/battle/hud/status.js:335
        private void SetHpKeepingTrailCore(int hp)
        {
            _hp = hp;
            WriteHp();
            _fill = WidthOf(hp);
            if (_trail < _fill) _trail = _fill; // a heal leaves no band behind
            DrawBar();
            DrawWick();
        }

        // js: scenes/battle/hud/status.js:343
        private void WriteHp() => Label.SetText(_hpNum, _commands ? CommandRows.Hp(_hp, _loss) : _hp.ToString(Inv));

        private void SnapTrailCore()
        {
            _trail = _fill;
            DrawBar();
        }

        // ---- the look the classes give -------------------------------------------------------------------------------

        private void StyleBar() =>
            Ocb.Restyle(_bar, BarLook());

        private string BarLook() =>
            (_commands ? "position: absolute; border-radius: 10px; background: #17131a; box-shadow: 0 0 0 2px #000000cc" : BarCss + BarEdge) + (_focus ? BarEdgeFocus : "") + ";";

        /// <summary>
        /// The panel's opacity and filter: greyOut's inline values while it runs, else a fallen unit's (--opacity-unplayed,
        /// grayscale(1)), else none.
        /// </summary>
        private void ApplyLook()
        {
            float op;
            ColorFilter f;
            if (_greyOpacity.HasValue)
            {
                op = _greyOpacity.Value;
                f = new ColorFilter(1f, _greyGray);
            }
            else if (_down)
            {
                op = DsTokens.OpacityUnplayed;
                f = new ColorFilter(1f, 1f);
            }
            else
            {
                op = 1f;
                f = ColorFilter.None;
            }
            if (!_el) return;
            _elNode.Opacity = op;
            if (!_elNode.Filter.Equals(f)) _elNode.Filter = f;
        }

        private void ApplyVisible()
        {
            // display: none (show) or visibility: hidden (setYielded): nothing drawn, nothing hovered
            if (_el) _elNode.Visible = _shown && !_yielded;
        }

        // ---- api ------------------------------------------------------------------------------------------------------

        /// <summary>el: the panel element (the hud fades it at the battle's end).</summary>
        // js: scenes/battle/hud/status.js:350
        public RectTransform El => _el;

        /// <summary>side.</summary>
        // js: scenes/battle/hud/status.js:351
        public UnitSide Side { get; }

        /// <summary>width.</summary>
        // js: scenes/battle/hud/status.js:352
        public float Width => _width;

        /// <summary>left: its left edge now (stage px).</summary>
        // js: scenes/battle/hud/status.js:353
        public float Left => _left;

        /// <summary>height: StatusRows.Height of the rows it has now.</summary>
        // js: scenes/battle/hud/status.js:354
        public float Height => _commands ? CommandRows.RowTop + CommandRows.RowH * Math.Max(1, _rows) : StatusRows.Height(_rows, Named);

        /// <summary>stamina: the stamina it shows.</summary>
        // js: scenes/battle/hud/status.js:355
        public int Stamina => _stamina;

        /// <summary>The HP the panel shows now (the bar's number).</summary>
        // js: scenes/battle/hud/status.js:357
        public int Hp => _hp;

        /// <summary>Shown and holding its place (a fallen enemy's panel that gave its place up to a standing one's is not).</summary>
        // js: scenes/battle/hud/status.js:359
        public bool Shown => _shown && !_yielded;

        /// <summary>The panel's box on the stage as it stands (from its layout numbers: no layout read, it is asked every frame).</summary>
        // js: scenes/battle/hud/status.js:361
        public PanelBox Box() => new PanelBox(_left, Top, _width, Height, _rows > 0 ? _chipsW : 0f);

        /// <summary>placeAt(left) = PlaceAt: the panel's top left at (left, L.PanelTop).</summary>
        // js: scenes/battle/hud/status.js:364
        public void PlaceAt(float left)
        {
            if (_placed && Math.Abs(left - _left) < 0.05f) return;
            _placed = true;
            _left = left;
            // el.style.left = left.toFixed(1) + 'px'; el.style.top = L.PanelTop + 'px'
            _elNode.Place(Fixed(left, 1), Top);
        }

        /// <summary>The name under the HP row (battle-visual-v1 §4.5); "" for none. The statuses stand under it.</summary>
        public void SetName(string name)
        {
            name = name ?? "";
            if (_name == name) return;
            _name = name;
            if (_nameText) Ui.Remove(_nameText.rectTransform);
            _nameText = Named ? Ocb.Text(_nameEl, name, _commands ? StoneArt.Body(CommandRows.NamePx, Rgba.White, 700).WithLineHeight(30f).WithWhiteSpace(WhiteSpace.NoWrap).WithOutline(2.5f, Rgba.Hex(0x0b0d12))
                : Ocb.EdgedWord(StatusRows.NamePx, DsTokens.Ink), "span") : null;
            ShowWho(_who);
            LayoutName();
            LayoutRows();
        }

        private bool Named => _name.Length > 0;

        /// <summary>The command battle: the name stands only while the pointer is on the body or its bar, over the faded statuses.</summary>
        public void ShowWho(bool on)
        {
            _who = on;
            if (!_commands) return;
            UiNode.Of(_nameEl).Opacity = on ? 1f : 0f;
            UiNode.Of(_chipsEl).Opacity = on ? CommandRows.FadedRow : 1f;
        }

        /// <summary>The name in the middle of the HP row, narrowed to the panel where it is longer.</summary>
        private void LayoutName()
        {
            if (!_nameText) return;
            Remeasure(_nameText);
            Ocb.Flow(_nameEl, NameCss, null, null, StatusRows.NameH);
            UiNode n = UiNode.Of(_nameEl);
            n.SetOrigin(0.5f, 0.5f);
            if (_commands)
            {
                n.Place((_width - n.W) / 2f, CommandRows.RowTop);
                return;
            }
            n.Place((_width - StatusRows.EndGap - n.W) / 2f, StatusRows.RowH);
            n.SetStyleTransform(sx: Math.Min(1f, _width / Math.Max(1f, n.W)));
        }

        /// <summary>Review 19: the battle's focus (the amber edge) — the enemy a Tab at rest chose (the floor's N is read to it).</summary>
        // js: scenes/battle/hud/status.js:392
        public void SetFocus(bool on)
        {
            if (_focus == on) return;
            _focus = on;
            StyleBar();
        }

        /// <summary>show(on): shown or not (display).</summary>
        // js: scenes/battle/hud/status.js:393
        public void Show(bool on)
        {
            _shown = on;
            ApplyVisible();
            if (!on && _tip != null) foreach (ChipView v in _chipViews) _tip.Hide(v);
        }

        /// <summary>
        /// setYielded(on) (several enemies, review fix): a fallen enemy's grey panel gives its place up — hidden — while a standing
        /// enemy's panel (or the hero's) stands over it; it comes back when that one moves on.
        /// </summary>
        // js: scenes/battle/hud/status.js:402
        public void SetYielded(bool on)
        {
            if (_yielded == on) return;
            _yielded = on;
            ApplyVisible();
            if (on && _tip != null) foreach (ChipView v in _chipViews) _tip.Hide(v);
        }

        /// <summary>battle_ui_ux_v2 §2.2.6: a fallen enemy's panel stays, grey (a greyOut under way ends here).</summary>
        // js: scenes/battle/hud/status.js:411
        public void SetDown(bool on)
        {
            if (_greying)
            {
                // a greyOut under way ends here: its inline look gives way to the class's
                _greying = false;
                _greyToken++;
                _greyOpacity = null;
                _greyGray = 0f;
                ApplyLook();
            }
            if (_down == on) return;
            _down = on;
            ApplyLook();
            StyleFill();
            if (on) ShowHpLoss(0);
        }

        /// <summary>
        /// battle_ui_ux_v2 §5.15 順 5 (several enemies; review fix: the panel turned grey at once): the panel turns grey over `ms`
        /// (linear) — to the fallen look's opacity and grey — and is then down (setDown).
        /// </summary>
        // js: scenes/battle/hud/status.js:429
        public Promise GreyOut(float ms)
        {
            if (_down) return Promise.Resolved();
            if (!(ms > 0f))
            {
                SetDown(true);
                return Promise.Resolved();
            }
            int mine = ++_greyToken;
            _greying = true;
            // parseFloat(getComputedStyle(el).getPropertyValue('--opacity-unplayed')) || 0.55
            float to = DsTokens.OpacityUnplayed;
            ShowHpLoss(0);
            return Clock.Run(ms, Ease.Linear, t =>
            {
                if (_greyToken != mine) return;
                _greyOpacity = Fixed(HudUtil.Lerp(1f, to, t), 3);
                _greyGray = Fixed(t, 3);
                ApplyLook();
            }).Then(() =>
            {
                if (_greyToken == mine) SetDown(true);
            });
        }

        /// <summary>bind(unit) = StatusBarView.Bind: HP and its most, Guard, the stamina, the chips (no stances).</summary>
        // js: scenes/battle/hud/status.js:443
        public void Bind(UnitFrame unit)
        {
            if (unit == null) return;
            int hpMax = Math.Max(1, unit.HpMax);
            if (_hpMax != hpMax)
            {
                _hpMax = hpMax;
                LayoutHpRow();
            }
            SetHp(unit.Hp);
            SetGuardNow(unit.Guard);
            if (unit.ShowStamina) SetStamina(unit.Stamina, unit.StaminaMax);
            // battle-visual-v1 §4.6 (v1.5, #505): a stance is not a chip here — its frame in the stance list alone carries "×n"
            // and 永続, so stances never push 出血 or 鈍足 into "+n".
            var list = new List<StatusChip>();
            if (unit.Statuses != null)
                foreach (StatusChip c in unit.Statuses)
                {
                    if (c == null) continue;
                    StatusChip copy = CopyChip(c);
                    if (_commands || copy.Kind != ChipKind.Lasting) list.Add(copy);
                }
            if (_foe && unit.Broken != null) list.Add(CopyChip(unit.Broken));
            _chips = OrderChips(list);
            RenderChips(false);
        }

        /// <summary>setGuard(n): the Guard number at once (n &lt; 0 ignored).</summary>
        // js: scenes/battle/hud/status.js:460
        public void SetGuard(int n)
        {
            if (n >= 0) SetGuardNow(n);
        }

        /// <summary>StatusBarView.PopGuard: the badge pops (UiTween.Pop) with the new number.</summary>
        // js: scenes/battle/hud/status.js:462
        public Promise PopGuard(int n, float ms = 260f)
        {
            if (n >= 0) SetGuardNow(n);
            return HudUtil.Pop(Clock, UiNode.Of(_guardBadge), ms);
        }

        /// <summary>StatusBarView.CrackGuard: the shield flashes white and shakes as it breaks, then leaves the bar.</summary>
        // js: scenes/battle/hud/status.js:467
        public Promise CrackGuard(float ms)
        {
            int mine = ++_crackToken;
            _cracking = true;
            LayoutGuard();
            UiNode icon = UiNode.Of(_guardIcon);
            Clock.Run(ms, Ease.Out, t =>
            {
                if (!icon) return;
                icon.Filter = t < 1f ? new ColorFilter(Fixed(HudUtil.Lerp(2.4f, 1f, t), 3), 0f) : ColorFilter.None;
            }).Forget();
            return HudUtil.Shake(Clock, UiNode.Of(_guardBadge), 7f, 2f, ms).Then(() =>
            {
                if (_crackToken != mine || !_el) return;
                _cracking = false;
                LayoutGuard();
            });
        }

        /// <summary>setHp(hp): the bar and its trail at once.</summary>
        // js: scenes/battle/hud/status.js:471
        public void SetHp(int hp)
        {
            SetHpKeepingTrailCore(hp);
            SnapTrailCore();
        }

        /// <summary>StatusBarView.AnimateHp: the number lands at once; the bar slides (Ease.Out).</summary>
        // js: scenes/battle/hud/status.js:473
        public Promise AnimateHp(int hp, float ms)
        {
            _hp = hp;
            WriteHp();
            DrawWick();
            float from = _fill;
            float to = WidthOf(hp);
            if (_trail < to) _trail = to;
            return Clock.Run(ms, Ease.Out, t =>
            {
                _fill = HudUtil.Lerp(from, to, t);
                if (_el) DrawBar();
            });
        }

        /// <summary>StatusBarView.AnimateTrail: the grey band catches up with the bar (Ease.InOut).</summary>
        // js: scenes/battle/hud/status.js:483
        public Promise AnimateTrail(float ms)
        {
            float from = _trail;
            float to = _fill;
            return Clock.Run(ms, Ease.InOut, t =>
            {
                _trail = HudUtil.Lerp(from, to, t);
                if (_el) DrawBar();
            });
        }

        /// <summary>snapTrail(): the grey band onto the bar at once.</summary>
        // js: scenes/battle/hud/status.js:488
        public void SnapTrail() => SnapTrailCore();

        /// <summary>setHpKeepingTrail(hp): the number and the bar at once, the grey band where it was.</summary>
        // js: scenes/battle/hud/status.js:489
        public void SetHpKeepingTrail(int hp) => SetHpKeepingTrailCore(hp);

        /// <summary>StatusBarView.ShowHpLoss: the wick stripes (HpWickSpec.Span); 0 takes them away. An enemy's panel only.</summary>
        // js: scenes/battle/hud/status.js:491
        public void ShowHpLoss(int n)
        {
            if (n == _loss) return;
            _loss = n;
            WriteHp();
            DrawWick();
        }

        /// <summary>StatusBarView.SetStatus: one word's chip settled at once — added, restacked, or gone at 0.</summary>
        // js: scenes/battle/hud/status.js:498
        public void SetStatus(string label, int stacks)
        {
            label = label ?? "";
            int i = _chips.FindIndex(c => c.Label == label);
            if (stacks <= 0)
            {
                if (i >= 0) _chips.RemoveAt(i);
            }
            else if (i >= 0)
            {
                // Object.assign({}, st.chips[i], { Stacks: stacks }): a new chip, the view's old one untouched
                StatusChip was = _chips[i];
                var copy = new StatusChip
                {
                    Label = was.Label, Stacks = stacks, Kind = was.Kind, Title = was.Title, Group = was.Group, Effect = was.Effect, Decay = was.Decay,
                };
                if (copy.Kind != ChipKind.Lasting) copy.Title = label + " " + stacks.ToString(Inv);
                _chips[i] = copy;
            }
            else
            {
                // The cue names the word only; the frame that settles the event brings its panel text. The corner is read off the
                // design system's status table until then (Unity draws the default, square).
                HudStatusIcon? known = HudUtil.StatusIconOf(label);
                _chips.Add(new StatusChip
                {
                    Label = label,
                    Stacks = stacks,
                    Kind = known.HasValue && known.Value.Self ? ChipKind.OnSelf : ChipKind.OnFoe,
                    Title = label + " " + stacks.ToString(Inv),
                    Group = "",
                    Effect = "",
                    Decay = "",
                });
            }
            _chips = OrderChips(_chips);
            RenderChips(false);
        }

        /// <summary>StatusBarView.PlayStatus: StatusApply swells in, StatusStack pops, StatusTick shrinks for a moment, StatusVanish fades.</summary>
        // js: scenes/battle/hud/status.js:515
        public Promise PlayStatus(string label, int stacks, EffectId beat, float ms)
        {
            if (beat == EffectId.StatusVanish)
            {
                ChipView going = ChipOf(label);
                Promise done;
                if (going != null)
                {
                    UiNode gn = going.Node;
                    done = Clock.Run(ms, Ease.Linear, t =>
                    {
                        if (!gn) return;
                        gn.Opacity = Fixed(1f - t, 3);
                        gn.PropScale = Fixed(HudUtil.Lerp(1f, 0.7f, t), 3);
                    });
                }
                else done = Promise.Resolved();
                return done.Then(() => SetStatus(label, 0));
            }
            SetStatus(label, stacks);
            ChipView shown = ChipOf(label);
            if (shown == null) return Clock.Wait(ms);
            UiNode chip = shown.Node;
            Promise run;
            if (beat == EffectId.StatusApply)
            {
                run = Clock.Run(ms, Ease.Out, t =>
                {
                    float s = t < 0.6f ? HudUtil.Lerp(0.3f, 1.2f, t / 0.6f) : HudUtil.Lerp(1.2f, 1f, (t - 0.6f) / 0.4f);
                    if (chip) chip.PropScale = Fixed(s, 3);
                });
            }
            else if (beat == EffectId.StatusStack)
            {
                run = HudUtil.Pop(Clock, chip, ms);
            }
            else
            {
                run = Clock.Run(ms, Ease.Out, t =>
                {
                    if (chip) chip.PropScale = Fixed(1f - 0.18f * (float)Math.Sin(t * Math.PI), 3);
                });
            }
            return run.Then(() =>
            {
                if (chip) chip.PropScale = 1f; // chip.style.scale = ''
            });
        }

        /// <summary>StatusBarView.SetStamina (the player's is handed on to the stamina tag: StaminaShown; an enemy's is only kept).</summary>
        // js: scenes/battle/hud/status.js:541
        public void SetStamina(int stamina, int max)
        {
            _stamina = stamina;
            _deps.OnStamina?.Invoke(stamina, max);
        }

        /// <summary>StatusBarView.LightPips: the recovered points light one at a time, perPipMs apart.</summary>
        // js: scenes/battle/hud/status.js:547
        public async Promise LightPips(int stamina, int max, float perPipMs)
        {
            int from = _stamina < 0 ? 0 : _stamina > max ? max : _stamina;
            if (stamina <= from)
            {
                SetStamina(stamina, max);
                return;
            }
            SetStamina(from, max);
            for (int next = from + 1; next <= stamina; next++)
            {
                await Clock.Wait(perPipMs);
                SetStamina(next, max);
                _deps.OnPip?.Invoke(next - 1, perPipMs);
            }
        }

        /// <summary>A spend pops beside the card's beats (Unity pops the pip row it has hidden; here the number shown).</summary>
        // js: scenes/battle/hud/status.js:559
        public Promise PopPips(float ms)
        {
            return _deps.OnStaminaPop != null ? _deps.OnStaminaPop(ms) : Promise.Resolved();
        }

        /// <summary>destroy(): hover-out and removal.</summary>
        // js: scenes/battle/hud/status.js:564
        public void Destroy()
        {
            if (_tip != null) foreach (ChipView v in _chipViews) _tip.Hide(v);
            if (_el) Ui.Remove(_el);
        }

        // ---- numbers --------------------------------------------------------------------------------------------------

        /// <summary>Number.prototype.toFixed(digits) read back as a number (the style string the JS writes).</summary>
        private static float Fixed(float x, int digits) => (float)Math.Round((double)x, digits, MidpointRounding.AwayFromZero);
    }
}
