// The rows of a unit's numbers under its feet (battle-visual-v1 §4.5, #1081), from their top edge: the HP row, with the
// Guard's shield and number on its bar, an enemy's name, then one row of status icons. A unity addition: the JS lays them in a padded panel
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

        /// <summary>The HP row, left to right: the number, the bar.</summary>
        public const float PartGap = 7f, BarH = 10f;

        /// <summary>An enemy's name under its HP (2026-12-31 Koudai-san). NameH is its line.</summary>
        public const float NamePx = 18f, NameH = 26f;

        /// <summary>The Guard on the bar: a shield and a number as tall as the row lets them be, over the bar's left end (the right end is where a held card's loss is striped).</summary>
        public const float GuardIcon = 22f, GuardNumber = 20f, GuardInset = 5f;

        /// <summary>The rows stop this short of the range's right edge: with no panel round them, a neighbour's number 8 px on reads as this bar's own.</summary>
        public const float EndGap = 16f;

        public static float ChipTop(bool named) => RowH + (named ? NameH : 0f) + RowGap;

        /// <summary>The icons a row holds before the rest fold into "+n" (2026-12-29: 「多くて困る」). They stay on one row.</summary>
        public const int PlayerChips = 5, EnemyChips = 3;

        public static float Height(int chipRows, bool named)
        {
            if (chipRows > 0) return ChipTop(named) + chipRows * ChipH + (chipRows - 1) * ChipGap;
            return RowH + (named ? NameH : 0f);
        }

        /// <summary>The number's slot: as many 24 px digits as the unit's most HP has, so the bar does not move as HP falls.</summary>
        public static float NumberW(int hpMax) => hpMax >= 100 ? 45f : 31f;

        public static float BarLeft(int hpMax) => NumberW(hpMax) + PartGap;

        public static float BarW(float width, int hpMax) => Math.Max(8f, width - EndGap - BarLeft(hpMax));
    }
}
