// Where the faces of the enemies that aim at a cell stand on it (battle-visual-v1 §4.2): side by side in its middle, in the
// frame's order.
using System;

namespace Trial.Battle
{
    public static class AimIcons
    {
        /// <summary>A face's width with two enemies in the battle, and with more.</summary>
        public const float Pair = 46f, Crowd = 40f;
        /// <summary>The red rim and the dark one round it, outside the face's width.</summary>
        public const float Rim = 2.5f, Edge = 2.5f;
        /// <summary>Between two faces: their dark rims lie one on the other.</summary>
        public const float Gap = 9f;
        private const float Least = 26f;
        /// <summary>The rims end this far over the numbers under the feet.</summary>
        private const float OverNumbers = 2f;

        /// <summary>One size for the whole battle, so a face does not change size from cell to cell: `enemies` of them fit on a cell `cellW` wide.</summary>
        public static float Size(int enemies, float cellW)
        {
            int n = Math.Max(1, enemies);
            float fits = (cellW - (n - 1) * Gap - 2f * (Rim + Edge)) / n;
            return Math.Max(Least, Math.Min(n > 2 ? Crowd : Pair, fits));
        }

        /// <summary>The left edge of face `k` of the `n` on a cell `cellW` wide, from the cell's.</summary>
        public static float Left(int k, int n, float size, float cellW) =>
            (cellW - (n * size + (n - 1) * Gap)) / 2f + k * (size + Gap);

        /// <summary>The faces' top on the stage: the middle of the feet's line, or higher, clear of the numbers.</summary>
        public static float Top(float size) =>
            Math.Min(L.FeetY - size / 2f, L.PanelTop - OverNumbers - Rim - Edge - size);
    }
}
