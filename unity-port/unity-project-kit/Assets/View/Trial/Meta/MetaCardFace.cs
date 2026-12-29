// A card face as the design system draws it (Ocb.Card, 216×304), from the face the bridge writes (CoreText.FaceOf →
// CardFace, filled by CardFaceText). Port of scenes/meta/cardFace.js and the meta.css rules for cards inside a meta
// scene (meta.css:173, :199-200). Like Unity's CardView.Bind it only maps fields: the kind to the frame colour
// (a movement card is drawn as a skill), every value column to its icon (no limit on the columns), the rows and the
// conditional effect's sentence. Nothing here judges a card.
using System;
using System.Collections.Generic;
using System.Linq;
using Depiction;
using Depiction.Bridge;
using TMPro;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;
using TextMeasure = Trial.Kit.TextMeasure;

namespace Trial.Meta
{
    public static class MetaCardFace
    {
        // ---- meta.css, verbatim ---------------------------------------------------------------------------------------

        /// <summary>meta.css:173 .ocbg-meta .ocbg-meta-cardslot.</summary>
        public const string CardSlotCss = "position: relative; flex: none;";

        /// <summary>meta.css:199 .ocbg-meta .ocbg-meta-term.</summary>
        public const string TermCss = "font: 400 16px/1.4 var(--font-body);";

        /// <summary>meta.css:200 .ocbg-meta .ocbg-meta-term b.</summary>
        public const string TermBCss = "font: 700 16px/1.4 var(--font-display); margin-right: 10px;";

        // ---- the maps ---------------------------------------------------------------------------------------------

        // js: scenes/meta/cardFace.js:10
        /// <summary>CardKind (DepictionTypes) → the design system's attribute key (a movement card is a skill).</summary>
        public static readonly IReadOnlyDictionary<CardKind, string> AttrOf = new Dictionary<CardKind, string>
        {
            [CardKind.Attack] = "attack", [CardKind.Guard] = "defense", [CardKind.Skill] = "skill", [CardKind.Stance] = "stance", [CardKind.Move] = "skill",
        };

        // js: scenes/meta/cardFace.js:13
        /// <summary>CardValueKind → icon (battle-visual-v1 付録 A): 詰める / 押す point forward, 離れる / 引く back.</summary>
        public static readonly IReadOnlyDictionary<CardValueKind, string> ValueIcon = new Dictionary<CardValueKind, string>
        {
            [CardValueKind.Power] = "sword", [CardValueKind.Guard] = "shield", [CardValueKind.Heal] = "heal", [CardValueKind.Close] = "forward",
            [CardValueKind.Back] = "back", [CardValueKind.Push] = "forward", [CardValueKind.Pull] = "back", [CardValueKind.Draw] = "draw",
        };

        // js: scenes/meta/cardFace.js:16
        /// <summary>faceOf(def): the face of a catalog card as the deck screen shows it.</summary>
        public static CardFace FaceOf(BattleCore.CardDef def) => CoreText.FaceOf(def);

        // js: scenes/meta/cardFace.js:31
        /// <summary>ocbDef(face): CardFace → the def Ocb.Card reads.</summary>
        public static OcbCardDef OcbDef(CardFace face)
        {
            if (face == null) throw new ArgumentNullException(nameof(face));
            string attr = AttrOf.TryGetValue(face.Kind, out string a) ? a : "skill";
            var def = new OcbCardDef
            {
                Id = face.Id ?? "",
                Name = face.Name ?? "",
                Attr = attr,
                Cost = face.PrintedCost != 0 ? face.PrintedCost : face.Cost,   // face.PrintedCost || face.Cost
                Target = face.TargetWord,
                Rows = face.Lasting || face.Values.Count > 0 ? face.TextLines : CardTextFit.DescriptionRows(face),
                Lasting = face.Lasting,
                Condition = face.ConditionText,
            };
            if (!string.IsNullOrEmpty(face.RequiredRangeGlyph)) def.WithReach(face.RequiredRangeGlyph, face.RequiredRangeGlyph);
            else def.ReachSelf = true;
            foreach (CardValue v in face.Values ?? new List<CardValue>())
                def.Values.Add(new OcbCardValue(ValueIcon.TryGetValue(v.Kind, out string icon) ? icon : "plus", v.Number, v.Before, v.After));
            return def;
        }

        // js: scenes/meta/cardFace.js:50
        /// <summary>cardEl(face, { lit, unpayable }): one card at full size (216×304) at (0, 0) of parent.</summary>
        public static OcbCard CardEl(RectTransform parent, CardFace face, bool lit = false, bool unpayable = false)
        {
            OcbCardDef def = OcbDef(face);
            OcbCard card = Ocb.Card(parent, def, new OcbCardState { Cost = face.Cost, Lit = lit, Unpayable = unpayable });
            card.Root.name = "ocb-card " + face.Id;   // el.dataset.card
            return card;
        }

        // js: scenes/meta/cardFace.js:85
        /// <summary>
        /// scaledCard(face, scale, opts): a holder of the card's scaled size (round(216 × scale) × round(304 × scale),
        /// .ocbg-meta-cardslot) with the card inside at (0, 0), scaled from its top-left (the deck grid uses 0.72, the
        /// owned grid 0.68). The holder sits at (0, 0) of parent; place it.
        /// </summary>
        public static RectTransform ScaledCard(RectTransform parent, CardFace face, float scale, bool lit = false, bool unpayable = false) =>
            ScaledCard(parent, face, scale, out _, lit, unpayable);

        /// <summary>scaledCard, also handing out the card.</summary>
        public static RectTransform ScaledCard(RectTransform parent, CardFace face, float scale, out OcbCard card, bool lit = false, bool unpayable = false)
        {
            RectTransform holder = Ui.Div(parent, "ocbg-meta-cardslot", 0f, 0f, MetaUtil.JsRound(DsTokens.CardW * scale), MetaUtil.JsRound(DsTokens.CardH * scale));
            UiNode.Of(holder);
            Ocb.NoShrink(holder);
            card = CardEl(holder, face, lit, unpayable);
            card.Node.SetOrigin(0f, 0f);
            card.Node.SetStyleTransform(sx: scale, sy: scale);
            card.Node.Place(0f, 0f);
            return holder;
        }

        // ---- the small card of 出立's table (#1051) ---------------------------------------------------------------

        /// <summary>The frame colour of a kind as CSS (the DS's --attr: a movement card is drawn as a skill).</summary>
        public static string FrameCss(CardKind kind) => Ocb.AttrOf(AttrOf.TryGetValue(kind, out string a) ? a : "skill").FrameCss;

        /// <summary>The colour of a value column's number (the DS's role colours; a move or a draw keeps the body colour).</summary>
        public static Rgba ValueInk(CardValueKind? kind) =>
            kind == CardValueKind.Power ? DsTokens.Phosphor
            : kind == CardValueKind.Guard ? DsTokens.Guard
            : kind == CardValueKind.Heal ? DsTokens.HpText
            : DsTokens.Ink;

        /// <summary>
        /// The small card's words inside its frame (Trial.Bridge.DepartTable's boxes, from the cell's top left): the cost
        /// circle and the attribute's icon on the top row, the name, then the first value's number and word (or, without a value,
        /// the card's first row of text) and the reach tag. Only the number takes a role colour (30 px); every text
        /// under 24 px keeps the body colour (battle-visual-v1 §2.3). A card with a picture of its own (CardArt) has it behind
        /// the top row and the name.
        /// </summary>
        public static void SmallFace(RectTransform parent, SmallCard card, string cardId)
        {
            if (card == null) throw new ArgumentNullException(nameof(card));
            Sprite art = ArtImage.Load(CardArt.PathOf(cardId));
            if (art)
            {
                TableBox at = DepartTable.CardPicture;
                ArtPlate.Make(parent, art, at.X, at.Y, at.W, at.H, name: "art");
                GradientGraphic shade = GradientGraphic.Css(parent, DepartTable.Css.CardPictureShade, at.X, at.Y, at.W, at.H + 1f);
                shade.raycastTarget = false;
            }
            TableBox top = DepartTable.CardTop;

            // the cost circle
            RectTransform cost = Ocb.El(parent, "cost", DepartTable.Css.CardCost);
            Label.Make(cost, card.Cost.ToString(System.Globalization.CultureInfo.InvariantCulture), MetaStyle.Text(DepartTable.Css.CardCost), "n");
            Ocb.Flow(cost, DepartTable.Css.CardCost);
            UiNode.Of(cost).Place(top.X, top.Y);

            // the attribute's icon in its frame colour
            OcbAttrInfo attr = Ocb.AttrOf(AttrOf.TryGetValue(card.Kind, out string a) ? a : "skill");
            PathGraphic icon = Ocb.Icon(parent, attr.Icon, DepartTable.AttrIconSize, attr.Frame);
            Ui.Place(icon.rectTransform, top.X + DepartTable.CostSize + 8f, top.Y + (top.H - DepartTable.AttrIconSize) / 2f);

            // the reach tag at the right end of the value's row, off the picture; a stance's text needs the whole row
            TableBox val = DepartTable.CardValue;
            bool tagged = card.Number.Length > 0 || card.Reach != DepartTable.SelfReach;
            TextStyle rs = MetaStyle.Text(DepartTable.Css.CardReach);
            float rw = TextMeasure.Width(card.Reach, rs) + 12f + 2f, rh = rs.LineHeightPx + 2f + 2f;
            if (tagged)
            {
                BoxGraphic reach = BoxGraphic.Make(parent, DepartTable.Css.CardReach, val.Right - rw, val.Y + (val.H - rh) / 2f, rw, rh, "reach");
                Label.Make(reach.rectTransform, card.Reach, rs, 7f, 2f, null, null, "text");
            }
            float right = tagged ? val.Right - rw - 6f : val.Right;

            // the name
            TableBox nameBox = DepartTable.CardName;
            TextStyle ns = MetaStyle.Text(DepartTable.Css.CardName);
            Label.Make(parent, card.Name, ns, nameBox.X, nameBox.Y, nameBox.W, nameBox.H, "name");

            // the one value: its number and word on one baseline, or a row of the card's text
            TextStyle ws = MetaStyle.Text(DepartTable.Css.CardWord);
            float x = val.X;
            if (card.Number.Length > 0)
            {
                TextStyle num = MetaStyle.Text(DepartTable.Css.CardNumber);
                TextMeshProUGUI n = Label.Make(parent, card.Number, num, x, val.Y, null, null, "number");
                Label.SetColor(n, ValueInk(card.ValueKind));
                x += TextMeasure.Width(card.Number, num) + 8f;
                float baseline = val.Y + TextMath.CssBaselineFromTop(num.Spec);
                Label.Make(parent, card.Word, ws, x, baseline - TextMath.CssBaselineFromTop(ws.Spec), Math.Max(1f, right - x), null, "word");
                return;
            }
            Label.Make(parent, card.Word, ws, x, val.Y, right - x, val.H, "word");
        }

        // js: scenes/meta/cardFace.js:98
        /// <summary>
        /// termRows(face): the right-click detail's terms (CardDetail.Terms) as 「<b>語</b>意味」 rows (.ocbg-meta-term:
        /// 400 16px/1.4 body; the word 700 16px/1.4 display, 10 px before the meaning), each a block `width` wide at
        /// (0, 0) of parent, as tall as its lines. Stack them (the departure's terms box: gap 4).
        /// </summary>
        public static List<TextMeshProUGUI> TermRows(RectTransform parent, CardFace face, float width)
        {
            var rows = new List<TextMeshProUGUI>();
            List<TermDefinition> terms = face?.Detail?.Terms;
            if (terms == null) return rows;
            TextStyle s = MetaStyle.Text(TermCss);
            s.RichText = true;
            string bold = "<font=\"" + TrialFonts.Tag(Family.Display, 700) + "\">";
            foreach (TermDefinition t in terms)
            {
                string text = bold + Escape(t.Word) + "</font><space=10>" + Escape(t.Meaning);
                float h = TextMeasure.Lines(text, s, width) * s.LineHeightPx;
                rows.Add(Label.Make(parent, text, s, 0f, 0f, width, h, "ocbg-meta-term"));
            }
            return rows;
        }

        /// <summary>Text made safe for TMP rich text (a literal '&lt;' cannot open a tag).</summary>
        private static string Escape(string text) => string.IsNullOrEmpty(text) ? "" : text.Replace("<", "<noparse><</noparse>");
    }
}
