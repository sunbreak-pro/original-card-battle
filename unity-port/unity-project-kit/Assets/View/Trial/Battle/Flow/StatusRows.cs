// The rows of a unit's numbers under its feet (battle-visual-v1 §4.5, #1081), from their top edge: the HP row, with the
// Guard's shield and number on its bar, then one row of status icons. A unity addition: the JS lays them in a padded panel
// of fixed rows (Depiction.StatusPanelLayout, which the old Battle.unity keeps).
using System;

namespace Trial.Battle
{
    public static class StatusRows
    {
        public const float NumberPx = 24f;
        public const float RowH = 26f;
        public const float RowGap = 4f;
        public const float ChipH = Depiction.StatusPanelLayout.ChipHeight, ChipGap = Depiction.StatusPanelLayout.ChipGap;

        /// <summary>The HP row, left to right: the swatch (several enemies), the number, the bar.</summary>
        public const float Swatch = 16f, PartGap = 7f, BarH = 10f;

        /// <summary>The Guard on the bar: a shield and a number as tall as the row lets them be, over the bar's left end (the right end is where a held card's loss is striped).</summary>
        public const float GuardIcon = 22f, GuardNumber = 20f, GuardInset = 5f;

        /// <summary>The rows stop this short of the range's right edge: with no panel round them, a neighbour's number 8 px on reads as this bar's own.</summary>
        public const float EndGap = 16f;

        public const float ChipTop = RowH + RowGap;

        /// <summary>The icons a row holds before the rest fold into "+n" (2026-12-29: 「多くて困る」). They stay on one row.</summary>
        public const int PlayerChips = 5, EnemyChips = 3;

        public static float Height(int chipRows) => chipRows > 0 ? ChipTop + chipRows * ChipH + (chipRows - 1) * ChipGap : RowH;

        public static float NumberLeft(bool swatch) => swatch ? Swatch + PartGap : 0f;

        /// <summary>The number's slot: as many 24 px digits as the unit's most HP has, so the bar does not move as HP falls.</summary>
        public static float NumberW(int hpMax) => hpMax >= 100 ? 45f : 31f;

        public static float BarLeft(bool swatch, int hpMax) => NumberLeft(swatch) + NumberW(hpMax) + PartGap;

        public static float BarW(float width, bool swatch, int hpMax) => Math.Max(8f, width - EndGap - BarLeft(swatch, hpMax));
    }
}
