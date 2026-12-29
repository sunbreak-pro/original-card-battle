using System;
using System.Collections.Generic;

namespace BattleCore
{
    /// <summary>
    /// §3 and §3.1: the column a card sits in, and the scale each column is authored from.
    ///
    /// The old tier table used to be a range the player picked at play time. It is now a design-time
    /// ruler: a card is written into one column, the column number is its cost, and that column's
    /// value is its effect, column 4 included (cost 4 since #823). 集中 and 習熟's 伸び still climb a
    /// cost-3 card into column 4, but neither touches the cost: 集中 leaves the card's column alone
    /// and only reads the next column's values, and 伸び pins the cost it had (CardDef.FixedCost).
    ///
    /// The heal scales came in with the eighty cards (#188), the 出血 / 再生 stack scale with #48:
    /// 集中 reads them to find the column to the right. The stance step-up stays on the cards
    /// themselves. The two attack scales only hold the steps 集中 and 伸び add to an attack face
    /// (§5): a card's own power also depends on its reach (swordsman_cards_v4.md §1.4).
    /// </summary>
    public static class Columns
    {
        public const int Min = 1;
        public const int Max = Constants.ColumnCount;

        /// <summary>§2.1: a single-attribute move card is always cost 1, whatever it carries.</summary>
        public const int MoveCardColumn = 1;

        /// <summary>§2.1: each face of a two-face card is about 65% of the single-face column (the card still counts as one attribute).</summary>
        public const double DualFaceRatio = 0.65;

        /// <summary>
        /// §5 集中 (#364, #451): the base of what one column to the right adds to a lone attack face,
        /// +5 / +6 / +7 through <see cref="StepRight"/>. The values are §3.1's attack row, the reach 0〜1
        /// row of the band table in swordsman_cards_v4.md §1.4, where a card's own power comes from.
        /// </summary>
        public static readonly IReadOnlyList<int> SingleAttackPower = new[] { 4, 9, 15, 22 };

        /// <summary>§3.1: a lone guard face.</summary>
        public static readonly IReadOnlyList<int> SingleGuard = new[] { 4, 9, 15, 22 };

        /// <summary>
        /// §5 集中 (#364, #451): the base of what one column to the right adds to the attack face of a
        /// card with two faces, +3 / +4 / +5 through <see cref="StepRight"/>. The values are §3.1's row.
        /// </summary>
        public static readonly IReadOnlyList<int> DualAttackPower = new[] { 3, 6, 10, 15 };

        /// <summary>§3.1: the guard face of a card with two faces.</summary>
        public static readonly IReadOnlyList<int> DualGuard = new[] { 3, 6, 10, 14 };
        public static readonly IReadOnlyList<int> SingleHeal = new[] { 3, 8, 13, 19 };
        public static readonly IReadOnlyList<int> DualHeal = new[] { 2, 5, 8, 12 };

        /// <summary>§3.1 出血 / 再生のスタック: the stacks a face of each column gives.</summary>
        public static readonly IReadOnlyList<int> TickStacks = new[] { 1, 2, 3, 4 };

        /// <summary>
        /// §5 集中 (#188, #48): what one column to the right adds on a scale — the step from
        /// <paramref name="column"/> to the next. 0 at column 4, which 集中 never passes.
        /// </summary>
        public static int StepRight(IReadOnlyList<int> scale, int column)
        {
            if (scale == null) throw new ArgumentNullException(nameof(scale));
            Validate(column);
            return column >= Max ? 0 : scale[column] - scale[column - 1];
        }

        /// <summary>§3.1: how many status kinds a single-attribute skill face applies. Column 4 also draws 1.</summary>
        public static readonly IReadOnlyList<int> SingleSkillKinds = new[] { 1, 2, 3, 3 };

        /// <summary>§3: the column number is the cost.</summary>
        public static int CostOf(int column)
        {
            Validate(column);
            // The clamp is a no-op while CostMax == ColumnCount; it keeps the cost inside §10's range
            // should the two ever part again (column 4 cost 3 until #823).
            return Math.Min(column, Constants.CostMax);
        }

        /// <summary>Reads one column off a scale. Columns are 1-based; the lists are not.</summary>
        public static int Value(IReadOnlyList<int> scale, int column)
        {
            if (scale == null) throw new ArgumentNullException(nameof(scale));
            Validate(column);
            return scale[column - 1];
        }

        public static bool IsValid(int column) => column >= Min && column <= Max;

        public static void Validate(int column)
        {
            if (!IsValid(column))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(column), column, $"Column must be {Min}..{Max}.");
            }
        }
    }
}
