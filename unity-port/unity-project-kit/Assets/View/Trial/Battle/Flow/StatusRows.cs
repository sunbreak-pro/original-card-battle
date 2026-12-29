// The rows of a unit's numbers under its feet (battle-visual-v1 §4.5, #1081), from their top edge: the HP row always, the
// Guard row while it holds something (Guard, or an enemy's stamina), then the status chips. A unity addition: the JS lays
// them in a padded panel of fixed rows (Depiction.StatusPanelLayout, which the old Battle.unity keeps).
using System;

namespace Trial.Battle
{
    public static class StatusRows
    {
        /// <summary>The HP and the Guard row: a 28 px number.</summary>
        public const float RowH = 30f;
        public const float RowGap = 4f;
        public const float ChipH = Depiction.StatusPanelLayout.ChipHeight, ChipGap = Depiction.StatusPanelLayout.ChipGap;

        /// <summary>The HP row, left to right: the swatch (several enemies), the number, the bar.</summary>
        public const float Swatch = 16f, PartGap = 7f, BarH = 16f;

        /// <summary>The rows stop this short of the range's right edge: with no panel round them, a neighbour's number 8 px on reads as this bar's own.</summary>
        public const float EndGap = 16f;

        public const float GuardTop = RowH + RowGap;

        public static float ChipTop(bool guardRow) => guardRow ? GuardTop + RowH + RowGap : GuardTop;

        public static float Height(bool guardRow, int chipRows) =>
            chipRows > 0 ? ChipTop(guardRow) + chipRows * ChipH + (chipRows - 1) * ChipGap : guardRow ? GuardTop + RowH : RowH;

        public static float NumberLeft(bool swatch) => swatch ? Swatch + PartGap : 0f;

        /// <summary>The number's slot: as many 28 px digits as the unit's most HP has, so the bar does not move as HP falls.</summary>
        public static float NumberW(int hpMax) => hpMax >= 100 ? 52f : 36f;

        public static float BarLeft(bool swatch, int hpMax) => NumberLeft(swatch) + NumberW(hpMax) + PartGap;

        public static float BarW(float width, bool swatch, int hpMax) => Math.Max(8f, width - EndGap - BarLeft(swatch, hpMax));
    }
}
