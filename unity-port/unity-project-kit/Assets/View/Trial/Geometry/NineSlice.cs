// CSS border-image with one border on every side, as cells: the corners keep their size, the edges and the middle stretch.
// Engine-free; Trial.Kit.ArtPlate draws the cells.
using System;
using System.Collections.Generic;

namespace Trial.Geometry
{
    /// <summary>One cell: where it lies in the box (px, y down) and the part of the picture it shows (fractions, v down from the top).</summary>
    public readonly struct SliceCell
    {
        public readonly RectF Box, Uv;
        public SliceCell(RectF box, RectF uv) { Box = box; Uv = uv; }
    }

    public static class NineSlice
    {
        /// <summary>
        /// The cells of a w × h box. <paramref name="border"/> is the corner's size in box px (cut to half the shorter
        /// side), <paramref name="slice"/> the same corner in fractions of the picture's side. No border = the whole
        /// picture stretched over the box. <paramref name="mirror"/> flips the picture left to right.
        /// </summary>
        public static List<SliceCell> Cells(float w, float h, float border = 0f, float slice = 0f, bool mirror = false)
        {
            var cells = new List<SliceCell>();
            if (!(w > 0f) || !(h > 0f)) return cells;
            float b = Math.Min(border, Math.Min(w, h) / 2f);
            bool cut = b > 0f && slice > 0f && slice < 0.5f;
            float[] xs = cut ? new[] { 0f, b, w - b, w } : new[] { 0f, w };
            float[] ys = cut ? new[] { 0f, b, h - b, h } : new[] { 0f, h };
            float[] at = cut ? new[] { 0f, slice, 1f - slice, 1f } : new[] { 0f, 1f };
            for (int j = 0; j + 1 < ys.Length; j++)
                for (int i = 0; i + 1 < xs.Length; i++)
                {
                    float cw = xs[i + 1] - xs[i], ch = ys[j + 1] - ys[j];
                    if (cw <= 0f || ch <= 0f) continue;
                    float u = at[i], uw = at[i + 1] - at[i];
                    if (mirror) { u = 1f - u; uw = -uw; }
                    cells.Add(new SliceCell(new RectF(xs[i], ys[j], cw, ch), new RectF(u, at[j], uw, at[j + 1] - at[j])));
                }
            return cells;
        }
    }
}
