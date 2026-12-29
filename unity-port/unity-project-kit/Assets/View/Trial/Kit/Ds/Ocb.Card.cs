// The DS card (vendor/ds/bundle.js:192-298, bundle.css:14-52, 182-190): Card(def, st) 216×304 and the right-click
// CardDetail (560×280). Departs from the JS (#1039): the card's own picture stands across its top with the name on it, and the
// conditional effect is a sentence under the text instead of a trait box with a lamp. CardArt holds the places.
//
// The card is built part by part in its paint order (picture → cost → attribute icon → reach tag → name → values →
// text → dark sheet → edge), each part a builder on the OcbCard handle, so the battle hand (hand-card.js) composes the
// same parts with its own fits and the exploration / meta screens call Card(def, st) as the JS does. The card declares no
// CSS transition or animation; the scenes tween the dark sheet themselves.
using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using Trial.Geometry;
using UnityEngine;

namespace Trial.Kit
{
    /// <summary>One value column of a card: { icon, n, word, ink? }.</summary>
    public sealed class OcbCardValue
    {
        public string Icon;
        /// <summary>String(v.n).</summary>
        public string N;
        public string Word;
        /// <summary>v.ink; null = by icon (sword phosphor, shield guard, heal hp-text, else ink).</summary>
        public Rgba? Ink;

        public OcbCardValue() { }

        public OcbCardValue(string icon, string n, string word, Rgba? ink = null)
        {
            Icon = icon;
            N = n;
            Word = word;
            Ink = ink;
        }

        public OcbCardValue(string icon, int n, string word, Rgba? ink = null)
            : this(icon, n.ToString(CultureInfo.InvariantCulture), word, ink) { }
    }

    /// <summary>
    /// The def Card reads (bundle.js:194): { name, attr, cost, reach: [min, max] | 'self', values, rows, condition,
    /// terms, detail }, and the id its picture is found by.
    /// </summary>
    public sealed class OcbCardDef
    {
        /// <summary>The card's id (CardArt: its picture).</summary>
        public string Id = "";
        public string Name = "";
        /// <summary>attack / defense / skill / stance; anything else keeps the card's steel frame (and ATTR.attack's icon).</summary>
        public string Attr = "attack";
        public int Cost;
        /// <summary>reach === 'self'.</summary>
        public bool ReachSelf;
        /// <summary>reach[0], reach[1] as the card prints them.</summary>
        public string ReachMin = "", ReachMax = "";
        public List<OcbCardValue> Values = new List<OcbCardValue>();
        /// <summary>The text's rows, one line each where they fit.</summary>
        public List<string> Rows = new List<string>();
        /// <summary>A stance card's rows last (each with the ∞ mark).</summary>
        public bool Lasting;
        /// <summary>The conditional effect as a sentence, "" for none.</summary>
        public string Condition = "";
        /// <summary>CardDetail's terms: [word, meaning] rows.</summary>
        public List<KeyValuePair<string, string>> Terms = new List<KeyValuePair<string, string>>();
        /// <summary>CardDetail's full text.</summary>
        public string Detail = "";

        /// <summary>reach: [min, max].</summary>
        public OcbCardDef WithReach(string min, string max)
        {
            ReachSelf = false;
            ReachMin = min ?? "";
            ReachMax = max ?? "";
            return this;
        }

        public OcbCardDef WithReach(int min, int max) =>
            WithReach(min.ToString(CultureInfo.InvariantCulture), max.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>The state Card reads (bundle.js:195): { cost, costDown, lit, unpayable }.</summary>
    public sealed class OcbCardState
    {
        /// <summary>The cost shown (null = def.cost).</summary>
        public int? Cost;
        public bool CostDown;
        /// <summary>The conditional effect holds: the card is lit (.is-lit).</summary>
        public bool Lit;
        public bool Unpayable;
        /// <summary>
        /// The card sits in the game's .ocbg-stage, so common.css:23 prints the reach tag's 「自分」 at 17 px (the DS's own
        /// 14 px only outside the game). True by default: every card the game shows is on its stage.
        /// </summary>
        public bool InStage = true;
    }

    /// <summary>A painted frame for a card: the iron, the line inside it (white, coloured by the attribute) and the cost's ring.</summary>
    public sealed class OcbCardSkin
    {
        public Sprite Base, Inlay, Cost;
        /// <summary>How far the frame reaches outside the face, and the ring outside the cost circle (px).</summary>
        public float Outset, CostOutset;
    }

    /// <summary>A built card: its parts in paint order and its state classes.</summary>
    public sealed class OcbCard : OcbElement
    {
        /// <summary>The card's attribute (the is-… class).</summary>
        public string Attr { get; internal set; }

        /// <summary>The scope holding --attr and --attr-ink (the parts' var() resolve against it).</summary>
        public CssVars Vars { get; internal set; }

        public bool IsStance => Attr == "stance";

        public OcbElement CostEl { get; internal set; }
        public TextMeshProUGUI CostLabel { get; internal set; }
        /// <summary>The 「▼n」 tag (null when the cost is not down).</summary>
        public OcbElement DownTag { get; internal set; }
        public PathGraphic AttrIcon { get; internal set; }
        public OcbElement ReachEl { get; internal set; }
        public TextMeshProUGUI NameLabel { get; internal set; }
        public OcbElement ValuesEl { get; internal set; }
        public OcbElement DescEl { get; internal set; }
        /// <summary>The box round the conditional effect's sentence, or null for a card without one.</summary>
        public RectTransform ConditionEl { get; internal set; }
        private readonly List<TextMeshProUGUI> _condition = new List<TextMeshProUGUI>();
        public OcbElement Dim { get; internal set; }
        public OcbElement Edge { get; internal set; }

        private bool _lit, _unpayable;
        private ArtPlate _frame, _inlay;

        /// <summary>The painted frame, or null for the drawn one. Set it before the parts: the cost and the edge take it when they are built.</summary>
        public OcbCardSkin Skin { get; set; }

        private string EdgeCss() => Ocb.CardEdgeCss + (_lit ? Ocb.CardLitEdgeCss : "") + (Skin != null ? "border-color: transparent;" : "");

        /// <summary>The frame stands over the dark sheet, so it darkens with it; the line takes the edge's colour.</summary>
        private void TintFrame()
        {
            if (!_frame || !_inlay) return;
            float k = 1f - DimOpacity;
            _frame.Tint = new Rgba(k, k, k);
            Rgba c = Ocb.BoxOf(Ocb.CardEdgeCss + (_lit ? Ocb.CardLitEdgeCss : ""), Vars).Top.Color;
            _inlay.Tint = new Rgba(c.R * k, c.G * k, c.B * k, c.A);
        }

        // ---- states ----------------------------------------------------------------------------------------

        /// <summary>.is-lit: the edge and the conditional effect's sentence in --wick, and the card's shadow with the ring and glow (shadow-card, shadow-lamp).</summary>
        public bool Lit
        {
            get => _lit;
            set
            {
                _lit = value;
                if (Root) Ocb.Restyle(Root, Ocb.CardRootCss(Attr, _lit), Vars);
                if (Edge != null && Edge.Root) Ocb.Restyle(Edge.Root, EdgeCss(), Vars);
                foreach (TextMeshProUGUI line in _condition) if (line) Label.SetColor(line, ConditionInk);
                TintFrame();
            }
        }

        private Rgba ConditionInk => _lit ? DsTokens.Wick : DsTokens.Ink;

        /// <summary>.is-unpayable: the dark sheet at --opacity-unpayable (else 0).</summary>
        public bool Unpayable
        {
            get => _unpayable;
            set
            {
                _unpayable = value;
                if (Dim != null && Dim.Root) Ocb.Restyle(Dim.Root, Ocb.CardDimCss + (_unpayable ? Ocb.CardUnpayableDimCss : ""), Vars, opacity: true);
                TintFrame();
            }
        }

        /// <summary>The dark sheet's opacity set directly (the battle hand tweens it on its clock).</summary>
        public float DimOpacity
        {
            get => Dim != null && Dim.Node ? Dim.Node.Opacity : 0f;
            set
            {
                if (Dim == null || !Dim.Node || Dim.Node.Opacity == value) return;
                Dim.Node.Opacity = value;
                TintFrame();
            }
        }

        internal void SetFlags(bool lit, bool unpayable)
        {
            _lit = lit;
            _unpayable = unpayable;
        }

        // ---- the parts, in paint order -----------------------------------------------------------------------

        /// <summary>
        /// The card's picture across its top (CardArt), and under the name the dark that rises from its lower edge. A card
        /// without a picture shows its attribute there: a wash of its colour and its icon, large and faint.
        /// </summary>
        public void ArtPart(string id, string attrIcon)
        {
            Sprite art = ArtImage.Load(CardArt.PathOf(id));
            Rgba attr = Ocb.Attr.TryGetValue(Attr, out OcbAttrInfo info) ? info.Frame : DsTokens.Steel;
            if (art)
            {
                ArtPlate.Make(Root, art, 0f, 0f, CardArt.ArtW, CardArt.ArtH, name: "ocb-card-art");
            }
            else
            {
                GradientGraphic wash = GradientGraphic.Css(Root, "linear-gradient(" + Rgb(attr, .34f) + ", " + Rgb(attr, .06f) + ")",
                    0f, 0f, CardArt.ArtW, CardArt.ArtH);
                wash.raycastTarget = false;
                PathGraphic mark = Ocb.Icon(Root, attrIcon, 72f, new Rgba(attr.R, attr.G, attr.B, .3f));
                Ui.Place(mark.rectTransform, (CardArt.ArtW - 72f) * 0.5f, 28f);
            }
            GradientGraphic shade = GradientGraphic.Css(Root, "linear-gradient(rgba(8,7,12,0), rgba(8,7,12,.88))",
                0f, CardArt.ShadeTop, CardArt.ArtW, CardArt.ArtH - CardArt.ShadeTop);
            shade.raycastTarget = false;
            RectTransform line = Ocb.El(Root, "ocb-card-art-line", "background: var(--attr);", Vars);
            UiNode.Of(line).Place(0f, CardArt.ArtH, CardArt.ArtW, 2f);
        }

        private static string Rgb(Rgba c, float a) =>
            "rgba(" + Ocb.Num(c.R * 255f) + "," + Ocb.Num(c.G * 255f) + "," + Ocb.Num(c.B * 255f) + "," + Ocb.Num(a) + ")";

        // js: vendor/ds/bundle.js:204
        /// <summary>
        /// .ocb-cost at (16, 11), 44×44: the number centred (700 28/1 mono amber); .is-down = amber ground, --ground
        /// text, and the 「▼n」 tag (downText, null = none) under the circle: centred, 9 px below its padding box.
        /// </summary>
        public OcbElement CostPart(string text, bool down, string downText = null)
        {
            string css = Ocb.CostCss + (down ? Ocb.CostDownCss : "") + (down ? "" : "background: rgba(0,0,0,.7);") + (Skin != null ? "border-color: transparent;" : "");
            OcbElement cost = Ocb.Make<OcbElement>(Root, "ocb-cost", css, Vars);
            cost.Place(16f, 11f);   // .ocb-cost left 16, top 11
            Insets bw = cost.Box.Style.BorderWidths;
            float cw = cost.W - bw.Horizontal, ch = cost.H - bw.Vertical;
            TextStyle ts = Ocb.TextOf(Ocb.CardCss + css, Vars);
            float lh = ts.LineHeightPx;
            if (Skin != null)
                ArtPlate.Make(cost.Root, Skin.Cost, -Skin.CostOutset, -Skin.CostOutset, cost.W + 2f * Skin.CostOutset, cost.H + 2f * Skin.CostOutset, name: "ring");
            // display: flex, centred: the text's line box in the middle of the content box
            CostLabel = Ocb.Text(cost.Root, text, ts, bw.Left, bw.Top + (ch - lh) * 0.5f, cw, lh, TextAlign.Center, "text");
            cost.SetPart("text", CostLabel);
            if (downText != null)
            {
                OcbElement tag = Ocb.Make<OcbElement>(cost.Root, "ocb-down", Ocb.CostDownTagCss, Vars);
                BoxStyle ds = tag.Box.Style;
                Insets tb = ds.BorderWidths, tp = ds.Padding;
                TextStyle dts = Ocb.TextOf(Ocb.CardCss + css + Ocb.CostDownTagCss, Vars);
                TextMeshProUGUI dl = Ocb.Text(tag.Root, downText, dts);
                float tw = Ocb.TextWidth(downText, dts);
                float th = tag.H;   // height: 18px (border-box)
                float w = tw + tp.Horizontal + tb.Horizontal;
                Ui.Place(dl.rectTransform, tb.Left + tp.Left, tb.Top + tp.Top);   // the line box at the top of the content box
                // position: absolute in the cost's padding box: left 50% + translateX(-50%), bottom -9px
                float padW = cost.W - bw.Horizontal, padH = cost.H - bw.Vertical;
                tag.Node.Place(bw.Left + padW * 0.5f - w * 0.5f, bw.Top + padH + 9f - th, w, th);
                tag.SetPart("text", dl);
                DownTag = tag;
                cost.SetPart("down", tag.Root);
            }
            CostEl = cost;
            SetPart("cost", cost.Root);
            return cost;
        }

        // js: vendor/ds/bundle.js:207
        /// <summary>.ocb-attr-icon: the attribute's icon, 24 px, at (68, 21), on a dark disc over the picture.</summary>
        public PathGraphic AttrIconPart(string icon, Rgba color)
        {
            RectTransform disc = Ocb.El(Root, "ocb-attr-disc", "border-radius: 50%; background: rgba(0,0,0,.6);", Vars);
            UiNode.Of(disc).Place(64f, 17f, 32f, 32f);
            AttrIcon = Ocb.Icon(Root, icon, 24f, color);
            Ui.Place(AttrIcon.rectTransform, 68f, 21f);   // .ocb-attr-icon left 68, top 21
            SetPart("attr-icon", AttrIcon);
            return AttrIcon;
        }

        // js: vendor/ds/bundle.js:208
        /// <summary>
        /// .ocb-reach, right 12 / top 11, 32 tall: `range` 18 + the reach text, or (self) `person` 22 + 「自分」 (small: 14 px,
        /// or 17 px on the game's stage, common.css:23).
        /// </summary>
        public OcbElement ReachPart(bool self, string text, bool inStage = true)
        {
            OcbElement reach = Ocb.Make<OcbElement>(Root, "ocb-reach", Ocb.ReachCss, Vars);
            if (self)
            {
                Ocb.Icon(reach.Root, "person", 22f, DsTokens.Ink);
                string small = Ocb.ReachCss + Ocb.ReachSmallCss + (inStage ? CommonStyles.CardReachSmallCss : "");
                reach.SetPart("small", Ocb.Text(reach.Root, "自分", Ocb.TextOf(small, Vars), "small"));
            }
            else
            {
                Ocb.Icon(reach.Root, "range", 18f, DsTokens.Ink);
                reach.SetPart("text", Ocb.Text(reach.Root, text, Ocb.TextOf(Ocb.ReachCss, Vars)));
            }
            Ocb.Flow(reach.Root, Ocb.ReachCss, Vars);
            reach.Place(DsTokens.CardW - 12f - reach.W, 11f);   // right 12, top 11
            ReachEl = reach;
            SetPart("reach", reach.Root);
            return reach;
        }

        // js: vendor/ds/bundle.js:212
        /// <summary>.ocb-card-name: left 16, right 12, on the picture's lower edge; 700 22/28 display, .02em, nowrap (overflow visible). fontSize overrides the size.</summary>
        public TextMeshProUGUI NamePart(string name, float? fontSize = null)
        {
            TextStyle ts = Ocb.TextOf(Ocb.CardNameCss, Vars);
            if (fontSize.HasValue) ts.Size = fontSize.Value;
            NameLabel = Ocb.Text(Root, name, ts, 16f, CardArt.NameTop, DsTokens.CardW - 16f - 12f, ts.LineHeightPx, TextAlign.Start, "ocb-card-name");
            SetPart("name", NameLabel);
            return NameLabel;
        }

        // js: vendor/ds/bundle.js:213
        /// <summary>
        /// .ocb-values at (16, CardArt.ValuesTop): one .ocb-val per value, 14 apart. A column is the grid `24px auto` (gap 4, centred):
        /// the icon 24 and the number (700 32/34 mono in the value's ink) on the first row, the word (400 16/16 ink-muted,
        /// margin-top −2) under the number: the row ends above the part of the hand's card that stands off the screen.
        /// </summary>
        public OcbElement ValuesPart(IReadOnlyList<OcbCardValue> values)
        {
            OcbElement row = Ocb.Make<OcbElement>(Root, "ocb-values", Ocb.ValuesCss, Vars);
            row.Place(16f, CardArt.ValuesTop);
            float x = 0f, rowH = 0f;
            float gap = Ocb.Rule(Ocb.ValuesCss).Layout.ColumnGap ?? 0f;
            float colGap = Ocb.Rule(Ocb.ValCss).Layout.ColumnGap ?? 4f;
            var vals = new List<(RectTransform val, PathGraphic ic, TextMeshProUGUI b, TextMeshProUGUI s, float bLh, float smallH, float row1, float row2, float col2)>();
            foreach (OcbCardValue v in values ?? Array.Empty<OcbCardValue>())
            {
                Rgba ink = v.Ink ?? Ocb.ValueInk(v.Icon);
                RectTransform val = Ocb.El(row.Root, "ocb-val", Ocb.ValCss, Vars);
                PathGraphic ic = Ocb.Icon(val, v.Icon, 24f, ink);
                TextStyle bs = Ocb.TextOf(Ocb.ValBCss + "font: 700 32px/34px var(--font-mono);", Vars).WithColor(ink);   // color: var(--val-ink) = the value's ink
                TextStyle ss = Ocb.TextOf(Ocb.ValSmallCss + "font: 400 16px/16px var(--font-body);", Vars);
                string n = v.N ?? "", word = v.Word ?? "";
                TextMeshProUGUI b = Ocb.Text(val, n, bs, "b");
                TextMeshProUGUI s = Ocb.Text(val, word, ss, "small");
                // grid-template-columns: 24px auto; column-gap 4; align-items: center
                float bw = Ocb.TextWidth(n, bs), sw = Ocb.TextWidth(word, ss);
                float col2 = Math.Max(bw, sw);
                float row1 = Math.Max(24f, bs.LineHeightPx);
                // an empty <small> has no line box: 0 tall, and its −2 margin cannot make the track negative
                float smallH = word.Length > 0 ? ss.LineHeightPx : 0f;
                float row2 = Math.Max(0f, smallH - 2f);
                float w = 24f + colGap + col2;
                UiNode.Of(val).Place(x, 0f, w, row1 + row2);
                x += w + gap;
                rowH = Math.Max(rowH, row1 + row2);
                vals.Add((val, ic, b, s, bs.LineHeightPx, smallH, row1, row2, col2));
            }
            // display: flex (align-items: stretch): every column as tall as the row. A shorter grid (a value without a
            // word) is stretched, and align-content: normal shares the extra height equally between its two auto rows,
            // so its icon and number move down (measured in Chrome: 40 + 16 → rows 48 / 8, the number at 4, the icon at 12).
            foreach (var c in vals)
            {
                float extra = Math.Max(0f, rowH - (c.row1 + c.row2)) * 0.5f;
                float r1 = c.row1 + extra, r2 = c.row2 + extra;
                Ui.Place(c.ic.rectTransform, 0f, (r1 - 24f) * 0.5f);
                Ui.Place(c.b.rectTransform, 24f + colGap, (r1 - c.bLh) * 0.5f, c.col2, c.bLh);
                Ui.Place(c.s.rectTransform, 24f + colGap, r1 + (r2 - (c.smallH - 2f)) * 0.5f - 2f, c.col2, c.smallH);
                UiNode.Of(c.val).H = rowH;
            }
            row.Node.W = Math.Max(0f, x - (vals.Count > 0 ? gap : 0f));
            row.Node.H = rowH;
            ValuesEl = row;
            SetPart("values", row.Root);
            return row;
        }

        /// <summary>The empty text box at CardArt's place: under the values when the card has some, else under the picture.</summary>
        public OcbElement TextBox()
        {
            bool values = ValuesEl != null;
            OcbElement desc = Ocb.Make<OcbElement>(Root, "ocb-desc", Ocb.DescCss, Vars);
            desc.Node.Place(CardArt.TextLeft, CardArt.TextTopOf(values), CardArt.TextW, CardArt.TextHeightOf(values));
            DescEl = desc;
            _condition.Clear();
            ConditionEl = null;
            SetPart("desc", desc.Root);
            return desc;
        }

        /// <summary>The style of the text at a size: its line is CardArt.TextPitch of it.</summary>
        public TextStyle TextStyleOf(float size) =>
            Ocb.TextOf(Ocb.DescCss + "font-size: " + Ocb.Num(size) + "px; line-height: " + Ocb.Num(size * CardArt.TextPitch) + "px;", Vars);

        /// <summary>
        /// The conditional effect's sentence from <paramref name="y"/> of the text box, one label a line; it lights with the card.
        /// </summary>
        public void ConditionPart(IReadOnlyList<string> lines, TextStyle style, float y)
        {
            float lh = style.LineHeightPx, h = lines.Count * lh;
            ConditionEl = Ocb.El(DescEl.Root, "ocb-condition");
            UiNode.Of(ConditionEl).Place(0f, y, DescEl.W, h);
            for (int i = 0; i < lines.Count; i++)
                _condition.Add(Ocb.Text(ConditionEl, lines[i], style.WithColor(ConditionInk), 0f, i * lh, DescEl.W, lh, TextAlign.Start, "text"));
            SetPart("condition", ConditionEl);
        }

        /// <summary>
        /// The text: the rows (a stance card's with `infinity` 18 in --hp-text before each) and the conditional effect's
        /// sentence, wrapped at the largest size from CardArt.TextSize down to TextMinSize whose lines stay in the box.
        /// </summary>
        public OcbElement TextPart(IReadOnlyList<string> rows, bool lasting, string condition)
        {
            OcbElement box = TextBox();
            const float iconW = 18f + 6f;
            float rowX = lasting ? iconW : 0f, rowW = box.W - rowX;
            bool conditional = !string.IsNullOrEmpty(condition);
            TextStyle ts = null;
            for (int size = CardArt.TextSize; size >= CardArt.TextMinSize; size--)
            {
                ts = TextStyleOf(size);
                int lines = conditional ? TextMeasure.Lines(condition, ts, box.W) : 0;
                foreach (string row in rows) lines += TextMeasure.Lines(row, ts, rowW);
                if (lines * ts.LineHeightPx <= box.H + 0.5f) break;
            }
            float y = 0f;
            foreach (string row in rows)
            {
                float h = TextMeasure.Lines(row, ts, rowW) * ts.LineHeightPx;
                if (lasting) Ui.Place(Ocb.Icon(box.Root, "infinity", 18f, DsTokens.HpText).rectTransform, 0f, y + (ts.LineHeightPx - 18f) * 0.5f);
                Ocb.Text(box.Root, row, ts, rowX, y, rowW, h, TextAlign.Start, "text");
                y += h;
            }
            if (!conditional) return box;
            // one label, wrapped by the kit; its box is what the fired condition's sign stands over
            float ch = TextMeasure.Lines(condition, ts, box.W) * ts.LineHeightPx;
            ConditionEl = Ocb.El(box.Root, "ocb-condition");
            UiNode.Of(ConditionEl).Place(0f, y, box.W, ch);
            _condition.Add(Ocb.Text(ConditionEl, condition, ts.WithColor(ConditionInk), 0f, 0f, box.W, ch, TextAlign.Start, "text"));
            SetPart("condition", ConditionEl);
            return box;
        }

        // js: vendor/ds/bundle.js:237
        /// <summary>.ocb-card-dim: inset 0, radius 6, black at opacity 0 (.is-unpayable: --opacity-unpayable).</summary>
        public OcbElement DimPart(bool unpayable)
        {
            Dim = Ocb.Make<OcbElement>(Root, "ocb-card-dim", Ocb.CardDimCss + (unpayable ? Ocb.CardUnpayableDimCss : ""), Vars);
            Dim.Node.Place(0f, 0f, DsTokens.CardW, DsTokens.CardH);
            _unpayable = unpayable;
            SetPart("dim", Dim.Root);
            return Dim;
        }

        // js: vendor/ds/bundle.js:238
        /// <summary>.ocb-card-edge: inset 0, 2px solid --attr, radius 6 (.is-lit: --wick).</summary>
        public OcbElement EdgePart()
        {
            Edge = Ocb.Make<OcbElement>(Root, "ocb-card-edge", EdgeCss(), Vars);
            Edge.Node.Place(0f, 0f, DsTokens.CardW, DsTokens.CardH);
            if (Skin != null)
            {
                float o = Skin.Outset, w = DsTokens.CardW + 2f * o, h = DsTokens.CardH + 2f * o;
                _frame = ArtPlate.Make(Edge.Root, Skin.Base, -o, -o, w, h, name: "iron");
                _inlay = ArtPlate.Make(Edge.Root, Skin.Inlay, -o, -o, w, h, name: "line");
                TintFrame();
            }
            SetPart("edge", Edge.Root);
            return Edge;
        }
    }

    /// <summary>A built CardDetail: the card at 80 % and the text column.</summary>
    public sealed class OcbCardDetail : OcbElement
    {
        public OcbCard Card { get; internal set; }
        public RectTransform CardHolder { get; internal set; }
        public RectTransform Body { get; internal set; }
        public TextMeshProUGUI Title { get; internal set; }
        public TextMeshProUGUI Meta { get; internal set; }
        public TextMeshProUGUI Full { get; internal set; }
        /// <summary>The terms box (null without terms).</summary>
        public OcbElement Terms { get; internal set; }
    }

    public static partial class Ocb
    {
        /// <summary>The card element's declarations: .ocb-card, its attribute class, .is-lit.</summary>
        public static string CardRootCss(string attr, bool lit)
        {
            string a;
            switch (attr)
            {
                case "attack": a = CardAttackCss; break;
                case "defense": a = CardDefenseCss; break;
                case "skill": a = CardSkillCss; break;
                case "stance": a = CardStanceCss; break;
                default: a = ""; break;   // an unknown is-… class sets nothing: the card's steel and ink stay
            }
            return CardCss + a + (lit ? CardLitCss : "");
        }

        // js: vendor/ds/bundle.js:216
        /// <summary>A value's ink by its icon: sword phosphor, shield guard, heal hp-text, else ink.</summary>
        public static Rgba ValueInk(string icon) =>
            icon == "sword" ? DsTokens.Phosphor : icon == "shield" ? DsTokens.Guard : icon == "heal" ? DsTokens.HpText : DsTokens.Ink;

        /// <summary>
        /// The card's ground: the 216×304 element with its box (--card, radius 6, --shadow-card; lit: + --shadow-lamp).
        /// The JS's two attribute bars are gone: the picture stands there, and the edge keeps the attribute's colour. Add the parts with the handle's *Part builders, in paint order.
        /// </summary>
        public static OcbCard CardShell(RectTransform parent, string attr, bool lit = false)
        {
            string css = CardRootCss(attr, lit);
            CssVars vars = VarsOf(css);
            var card = new OcbCard { Attr = attr ?? "", Vars = vars };
            card.Root = El(parent, "ocb-card", css, vars);
            card.Node = UiNode.Of(card.Root);
            card.Box = card.Root.GetComponent<BoxGraphic>();
            card.Node.Place(0f, 0f, DsTokens.CardW, DsTokens.CardH);
            card.SetFlags(lit, false);

            return card;
        }

        // js: vendor/ds/bundle.js:197
        /// <summary>Card(def, st): a 216×304 card at (0, 0) of parent, its text fitted with TMP's own measurement.</summary>
        public static OcbCard Card(RectTransform parent, OcbCardDef def, OcbCardState st = null)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            st = st ?? new OcbCardState();
            OcbAttrInfo a = AttrOf(def.Attr);
            OcbCard card = CardShell(parent, def.Attr, st.Lit);
            card.Root.name = "ocb-card " + def.Name;
            card.ArtPart(def.Id, a.Icon);
            int cost = st.Cost ?? def.Cost;
            bool down = st.CostDown || cost < def.Cost;
            card.CostPart(cost.ToString(CultureInfo.InvariantCulture), down,
                down ? "▼" + (def.Cost - cost).ToString(CultureInfo.InvariantCulture) : null);
            card.AttrIconPart(a.Icon, a.Ink);
            card.ReachPart(def.ReachSelf, def.ReachSelf ? null : ReachText(def.ReachMin, def.ReachMax), st.InStage);
            card.NamePart(def.Name);
            if (def.Attr != "stance" && def.Values != null && def.Values.Count > 0) card.ValuesPart(def.Values);
            card.TextPart(def.Rows ?? new List<string>(), def.Lasting, def.Condition);
            card.DimPart(st.Unpayable);
            card.EdgePart();
            return card;
        }

        /// <summary>Math.round for a non-negative value (half up).</summary>
        internal static float JsRound(float x) => (float)Math.Floor(x + 0.5f);

        // ---- the right-click detail ---------------------------------------------------------------------------

        // js: vendor/ds/bundle.js:288
        /// <summary>
        /// CardDetail(def, st): .ocb-detail 560×280 (padding 16, gap 16, panel-solid, 2px steel, radius 6, shadow-tip):
        /// the card at scale .8 in a 173×243 slot, then the column (gap 6): h3 the name (700 24/32 display), the meta line
        /// (「攻撃 ・ 敵 1 体 ・ 間合い 1〜2」 / 「… ・ 自分」, ink-muted), the full text, and the terms box at the bottom
        /// (margin-top: auto; padding 8 10, black .35, radius 4; each row 「<b>word</b> meaning」, the word 6 px apart).
        /// </summary>
        public static OcbCardDetail CardDetail(RectTransform parent, OcbCardDef def, OcbCardState st = null)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            OcbCardDetail det = Make<OcbCardDetail>(parent, "ocb-detail", DetailCss);
            BoxStyle bs = det.Box.Style;
            Insets bw = bs.BorderWidths, pad = bs.Padding;
            float gap = Rule(DetailCss).Layout.ColumnGap ?? 16f;
            float cx = bw.Left + pad.Left, cy = bw.Top + pad.Top;
            float innerW = det.W - bw.Horizontal - pad.Horizontal, innerH = det.H - bw.Vertical - pad.Vertical;

            // .ocb-detail-card: 173×243, flex: none; the card at scale(.8), transform-origin 0 0
            CssBlock holderRule = Rule(DetailCardCss);
            float hw = Px(holderRule.Layout.Width) ?? 173f, hh = Px(holderRule.Layout.Height) ?? 243f;
            det.CardHolder = El(det.Root, "ocb-detail-card", DetailCardCss);
            UiNode.Of(det.CardHolder).Place(cx, cy, hw, hh);
            det.Card = Card(det.CardHolder, def, st ?? new OcbCardState());
            det.Card.Node.SetOrigin(0f, 0f);
            det.Card.Node.SetStyleTransform(sx: 0.8f, sy: 0.8f);

            // .ocb-detail-body: column, gap 6, min-width 0 (its max-content width, shrunk to what is left)
            float colGap = Rule(DetailBodyCss).Layout.RowGap ?? 6f;
            TextStyle h3 = TextOf(DetailCss + DetailH3Css);
            TextStyle meta = TextOf(DetailCss + DetailMetaCss);
            TextStyle full = TextOf(DetailCss + DetailFullCss);
            TextStyle terms = TextOf(DetailCss + DetailTermsCss);
            terms.RichText = true;
            string metaText = AttrOf(def.Attr).Name + " ・ " + (def.ReachSelf ? "自分" : "敵 1 体 ・ 間合い " + ReachText(def.ReachMin, def.ReachMax));
            string fullText = def.Detail ?? "";
            var termRows = new List<string>();
            string bold = "<font=\"" + TrialFonts.Tag(Family.Body, 700) + "\">";
            float marginB = Px(Rule(DetailTermsBCss).Layout.MarginRight) ?? 6f;
            foreach (KeyValuePair<string, string> t in def.Terms ?? new List<KeyValuePair<string, string>>())
                termRows.Add(bold + Escape(t.Key) + "</font><space=" + Num(marginB) + ">" + Escape(t.Value));
            BoxStyle termsBox = BoxOf(DetailTermsCss);
            Insets tp = termsBox.Padding;

            float avail = Math.Max(0f, innerW - hw - gap);
            float maxContent = Math.Max(Math.Max(TextWidth(def.Name ?? "", h3), TextWidth(metaText, meta)), TextWidth(fullText, full));
            foreach (string r in termRows) maxContent = Math.Max(maxContent, TextWidth(r, terms) + tp.Horizontal);
            float bodyW = Math.Min(maxContent, avail);
            det.Body = El(det.Root, "ocb-detail-body", DetailBodyCss);
            UiNode.Of(det.Body).Place(cx + hw + gap, cy, bodyW, innerH);   // align-items: stretch: as tall as the row

            float y = 0f;
            float th = TextHeight(def.Name ?? "", h3, bodyW);
            det.Title = Label.Make(det.Body, def.Name ?? "", h3, 0f, y, bodyW, th, "h3");
            y += th + colGap;
            float mh = TextHeight(metaText, meta, bodyW);
            det.Meta = Label.Make(det.Body, metaText, meta, 0f, y, bodyW, mh, "ocb-meta");
            y += mh + colGap;
            float fh = TextHeight(fullText, full, bodyW);
            det.Full = Label.Make(det.Body, fullText, full, 0f, y, bodyW, fh, "ocb-full");
            y += fh + colGap;
            if (termRows.Count > 0)
            {
                det.Terms = Make<OcbElement>(det.Body, "ocb-detail-terms", DetailTermsCss);
                float rw = Math.Max(0f, bodyW - tp.Horizontal);
                float ry = tp.Top;
                foreach (string r in termRows)
                {
                    float rh = TextHeight(r, terms, rw);
                    Label.Make(det.Terms.Root, r, terms, tp.Left, ry, rw, rh, "term");
                    ry += rh;
                }
                float termsH = ry + tp.Bottom;
                // margin-top: auto takes the free space of the column; with none left (the text overflows the fixed
                // 280) it resolves to 0 and the box follows the full text, overflowing the bottom as the browser does
                det.Terms.Node.Place(0f, Math.Max(y, innerH - termsH), bodyW, termsH);
            }
            det.SetPart("card", det.Card.Root);
            det.SetPart("body", det.Body);
            return det;
        }
    }
}
