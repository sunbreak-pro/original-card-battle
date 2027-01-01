// The rows of a unit's numbers under its feet (battle-visual-v1 §4.5, #1081), from their top edge: the HP row, with the
// Guard's shield and number on its bar, an enemy's name, then one row of status icons. A unity addition: the JS lays them in a padded panel
// of fixed rows (Depiction.StatusPanelLayout, which the old Battle.unity keeps).
using System;
using Depiction.Bridge;

namespace Trial.Battle
{
    /// <summary>
    /// The same rows in the command battle, as its prototype has them (battle-visual-v1 §4.5): the bar alone with its number in it, and
    /// under it the statuses, which fade for the name while the pointer is on the body.
    /// </summary>
    public static class CommandRows
    {
        public const float Top = 772f;
        public const float BarH = 20f, Round = 10f, NumberPx = 21f;
        public const float RowTop = 26f, RowH = 32f, NamePx = 25f, FadedRow = .28f;
        public const float Icon = 28f, IconGap = 2f, ChipGap = 5f, CountPx = 23f;
        public const float ShieldW = 34f, ShieldH = 37f, ShieldPx = 20f;
        public const string Shield = "M17 0L34 5.2V20.4L17 37L0 20.4V5.2Z";
        public const int Chips = 6;

        /// <summary>Half a Guard shield stands out of the bar's left end, so two bars on neighbouring cells stay that and 9 px apart.</summary>
        public static float Width(float cellWidth) => cellWidth > 0f ? Math.Min(230f, cellWidth - ShieldW / 2f - 9f) : 150f;

        /// <summary>What stands beside a status's picture: how much it adds, takes off or counts; "" where it only holds or does not.</summary>
        public static string Count(string word, int stacks)
        {
            if (stacks <= 0) return "";
            switch (word)
            {
                case CommandChips.Dulled:
                case CommandChips.Blunted:
                    return "−" + stacks;
                case CommandChips.Focus:
                case CommandChips.Cracks:
                case CommandChips.Drops:
                case CommandChips.Riposte:
                case "変幻の構え":
                case "水の構え":
                    return stacks.ToString();
                default:
                    return "+" + stacks;
            }
        }

        public static string Hp(int hp, int loss) => loss > 0 && hp > 0 ? hp + " → " + Math.Max(0, hp - loss) : hp.ToString();
    }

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
