// The 説明パネル a hover opens over a status icon and over an omen (battle-visual-v1 §4.4, §7.3): a head (icon, title, a word at
// the right) and a paragraph a row. The DS's .ocb-tip with hud.css's chip-tip rules over it, laid out as
// scenes/battle/hud/status.js:286-302 builds its node; HudTip shows and places it.
using System.Collections.Generic;
using Depiction;
using TMPro;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    public sealed class HudDetailTip
    {
        /// <summary>hud.css:49 .ocbg-battle-tip</summary>
        private const string TipCss = "position: absolute; pointer-events: none; box-sizing: border-box;";
        /// <summary>hud.css:50 .ocbg-battle-chiptip .ocb-tip-head</summary>
        private const string HeadCss = Ocb.TipHeadCss + "color: var(--ink);";
        /// <summary>hud.css:51 .ocbg-battle-chiptip .ocb-tip-head small</summary>
        private const string SmallCss = Ocb.TipHeadSmallCss + "color: var(--ink); font-weight: 400;";
        /// <summary>hud.css:52 .ocbg-battle-chiptip p</summary>
        private const string PCss = Ocb.TipPCss + "color: var(--ink);";
        /// <summary>hud.css:53 .ocbg-battle-chiptip p + p</summary>
        private const float PGap = 4f;
        /// <summary>hud.css:54 .ocbg-battle-chiptip p span</summary>
        private const float SpanGap = 10f;

        private readonly RectTransform _node;
        private readonly float _innerW;
        private readonly float _x;
        private readonly float _top;
        private readonly float _foot;

        public HudDetailTip(RectTransform over, float width, string name)
        {
            string css = Ocb.TipCss + TipCss + "width: " + Ocb.Num(width) + "px;";
            _node = Ocb.El(over, "ocb-tip " + name, css);
            BoxGraphic box = _node.GetComponent<BoxGraphic>();
            BoxStyle bs = box ? box.Style : Ocb.BoxOf(css);
            Insets bw = bs.BorderWidths, pad = bs.Padding;
            _innerW = UiNode.Of(_node).W - bw.Horizontal - pad.Horizontal;
            _x = bw.Left + pad.Left;
            _top = bw.Top + pad.Top;
            _foot = pad.Bottom + bw.Bottom;
            Head = Ocb.El(_node, "ocb-tip-head", HeadCss);
        }

        /// <summary>The head row: an icon goes in before <see cref="Title"/>.</summary>
        public RectTransform Head { get; }

        public void Title(string text) => Ocb.Text(Head, text ?? "", Ocb.TextOf(Ocb.TipCss + HeadCss), "span");

        /// <summary>The small word at the head's right end; empty draws nothing.</summary>
        public void Aside(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            TextMeshProUGUI small = Ocb.Text(Head, text, Ocb.TextOf(Ocb.TipCss + HeadCss + SmallCss), "small");
            Ocb.AutoMarginLeft(small);
        }

        /// <summary>A row with its bold head ("効き方").</summary>
        public static string Row(string head, string text) =>
            "<font=\"" + TrialFonts.Tag(Family.Body, 700) + "\">" + Esc(head) + "</font><space=" + Ocb.Num(SpanGap) + ">" + Esc(text);

        /// <summary>Text made safe for TMP rich text (a literal '&lt;' cannot open a tag).</summary>
        public static string Esc(string text) => string.IsNullOrEmpty(text) ? "" : text.Replace("<", "<noparse><</noparse>");

        /// <summary>Lays the head out over <paramref name="rows"/> (rich text) and returns the node at its full height.</summary>
        public RectTransform Finish(IReadOnlyList<string> rows)
        {
            Ocb.Flow(Head, HeadCss, null, _innerW);
            UiNode headNode = UiNode.Of(Head);
            headNode.Place(_x, _top);
            float y = _top + headNode.H + (Ocb.Px(Ocb.Rule(Ocb.TipHeadCss).Layout.MarginBottom) ?? 6f);
            TextStyle ps = Ocb.TextOf(Ocb.TipCss + PCss);
            ps.RichText = true;
            for (int i = 0; i < rows.Count; i++)
            {
                if (i > 0) y += PGap;
                float h = Ocb.TextHeight(rows[i], ps, _innerW);
                Label.Make(_node, rows[i], ps, _x, y, _innerW, h, "p");
                y += h;
            }
            UiNode.Of(_node).H = y + _foot;
            return _node;
        }
    }
}
