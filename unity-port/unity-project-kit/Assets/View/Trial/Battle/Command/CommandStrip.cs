// The traced techniques' names in a row under the header, with a gold bracket for each found chain among them and the damage the
// whole line does; once the line is let go, the names light up one after another as they go off.
using System.Collections.Generic;
using System.Linq;
using Depiction;
using TMPro;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    public sealed class CommandStrip
    {
        private const float GroundH = 84f, PlateH = 52f, PadX = 20f, Gap = 12f, MarkH = 42f;
        private const string GroundCss = "background: linear-gradient(90deg, transparent 4%, #0b0d0bd9 32% 68%, transparent 96%);";

        private readonly RectTransform _layer;
        private RectTransform _el;

        public CommandStrip(RectTransform layer)
        {
            _layer = layer;
        }

        /// <summary>The lowest of its chains' names ends here; 0 while it is not shown.</summary>
        public float Foot { get; private set; }

        /// <param name="running">The technique going off now; −1 while the line is still being drawn.</param>
        public void Show(IReadOnlyList<string> names, IReadOnlyList<ChainMark> marks, int damage, int running)
        {
            Clear();
            if (names.Count == 0) return;
            _el = Ui.Div(_layer, "command-strip", 0f, CommandLayout.StripY, L.W, 10f);
            UiNode.Of(_el).PointerEvents = PointerEvents.None;
            TextStyle name = StoneArt.Display(30f, StoneArt.Ink);
            List<float> widths = names.Select(n => Ocb.TextWidth(n, name) + 2f * PadX).ToList();
            float all = widths.Sum() + Gap * (names.Count - 1), left = (L.W - all) / 2f;
            int rows = marks.Count > 0 ? marks.Max(m => m.Row) + 1 : 0;
            Foot = CommandLayout.StripY + GroundH + rows * MarkH;
            BoxGraphic.Make(_el, GroundCss, 430f, 0f, L.W - 860f, GroundH + rows * MarkH, "ground");

            var at = new List<float>();
            float x = left;
            for (int i = 0; i < names.Count; i++)
            {
                at.Add(x);
                bool gold = marks.Any(m => i >= m.From && i <= m.To);
                string ground = running == i ? gold ? "#f0b44e" : "#e7dcc0" : running >= 0 && i > running ? "#1c211f" : gold ? "#7c5113" : "#2b3230";
                Rgba ink = running == i ? StoneArt.Paper : running >= 0 && i > running ? StoneArt.Dim : gold ? Rgba.Hex(0xfff1cd) : StoneArt.Ink;
                RectTransform plate = PathGraphic.Make(_el, x, 12f, widths[i], PlateH, "plate").rectTransform;
                plate.GetComponent<PathGraphic>().AddFill("M12 0H" + Ocb.Num(widths[i]) + "L" + Ocb.Num(widths[i] - 12f) + " " + Ocb.Num(PlateH) + "H0Z", CssColor.Parse(ground));
                Label.Make(plate, names[i], name.WithColor(ink), PadX, (PlateH - name.LineHeight) / 2f, widths[i], name.LineHeight);
                x += widths[i] + Gap;
            }
            foreach (ChainMark m in marks)
            {
                bool top = m.Tier > 1;
                Rgba color = top ? Rgba.Hex(0xfff1cd) : StoneArt.Amber;
                TextStyle st = StoneArt.Display(top ? 32f : 27f, color);
                float from = at[m.From], to = at[m.To] + widths[m.To], y = 12f + PlateH + 6f + m.Row * MarkH, w = Ocb.TextWidth(m.Name, st);
                BoxGraphic.Make(_el, "background: " + (top ? "#fff1cd" : "#e8a84c") + ";", from, y, to - from, 3f, "bracket");
                Label.Make(_el, m.Name, st, (from + to - w) / 2f, y + 2f, w + 2f, st.LineHeight);
            }
            if (running >= 0) return;
            TextStyle count = StoneArt.Number(62f, StoneArt.Ink).WithLineHeight(62f), small = StoneArt.Body(25f, StoneArt.Dim).WithLineHeight(30f);
            string n0 = names.Count.ToString();
            float cw = Ocb.TextWidth(n0, count);
            Label.Make(_el, n0, count, left - 58f - cw, 12f, cw + 2f, count.LineHeight);
            Label.Make(_el, "連", small, left - 54f, 41f, 30f, small.LineHeight);
            if (damage <= 0) return;
            TextStyle sum = StoneArt.Number(48f, Rgba.Hex(0xff6b84)).WithLineHeight(48f);
            Label.Make(_el, damage.ToString(), sum, left + all + 26f, 8f, 160f, sum.LineHeight);
            Label.Make(_el, "ダメージ", small.WithSize(19f, 22f).WithColor(StoneArt.Ink), left + all + 26f, 56f, 120f, 22f);
        }

        public void Clear()
        {
            if (_el) Ui.Remove(_el);
            _el = null;
            Foot = 0f;
        }
    }
}
