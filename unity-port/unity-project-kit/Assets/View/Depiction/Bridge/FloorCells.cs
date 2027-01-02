// The floor the screen draws (battle-visual-v1 §4.2, #242): which cells a card reaches from where the
// player stands, which cells the shown omen aims at, and whether the player stands in them; and
// (#455) which aimed cells meet the boundary the omen reads and where a moving omen takes the enemy.
// Every cell is read from the core (EnemyAi.TargetCells, TurnLoop.OmenBoundaryCells / OmenMoveCell,
// the card's printed reach, Field's gap), so the View only draws. Pure C#: BattleCore +
// Depiction.Script, no UnityEngine.
using System;
using System.Collections.Generic;
using BattleCore;

namespace Depiction.Bridge
{
    public static class FloorCells
    {
        /// <summary>
        /// §4.2 届くマスの光: the cells a card aimed at an opponent reaches, from the player's front edge
        /// out: gap g of the card's reach is the cell g + 1 past it (battle_core_v4 §7.2's N). Cells past
        /// the end of the line are left out. Empty for a card that aims at nobody.
        /// </summary>
        public static List<int> ReachOf(CardDef def, int playerCell, int playerSize, int fieldCells)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            var cells = new List<int>();
            if (!EnemyAi.IsOpponentDirected(def.Attributes, def.Face, def.Targets)) return cells;
            return ReachOf(def.Face.ReachOrDefault, playerCell, playerSize, fieldCells);
        }

        internal static List<int> ReachOf(Reach reach, int playerCell, int playerSize, int fieldCells)
        {
            var cells = new List<int>();
            int front = Field.FrontCell(playerCell, Math.Max(1, playerSize));
            for (int gap = reach.Min; gap <= reach.Max; gap++)
            {
                int cell = Field.NearEdgeAt(gap, front);
                if (cell >= 1 && cell <= fieldCells) cells.Add(cell);
            }
            return cells;
        }

        /// <summary>
        /// §4.2 狙うマス: the cells the omen aims at with the enemy standing on <paramref name="enemyCell"/>
        /// (EnemyAi.TargetCells, lowest first). Empty for an omen that aims at nobody.
        /// </summary>
        public static List<int> AimOf(Omen omen, CombatantState enemy, int enemyCell)
        {
            var cells = new List<int>();
            if (omen == null || enemy == null) return cells;
            cells.AddRange(EnemyAi.TargetCells(omen.Label, enemy with { Cell = enemyCell }));
            return cells;
        }

        /// <summary>
        /// §4.2 境目を満たすマス (#455): the aimed cells whose gap meets the boundary the omen's action
        /// reads (TurnLoop.OmenBoundaryCells), lowest first. Empty when it reads none.
        /// </summary>
        public static List<int> DenseOf(BattleState state, int unit)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return new List<int>(TurnLoop.OmenBoundaryCells(state, unit));
        }

        /// <summary>
        /// §4.2 敵が動く予兆の移る先 (#455): every cell enemy <paramref name="unit"/> would take after the
        /// move its omen makes (TurnLoop.OmenMoveCell, then its size), lowest first. Empty when it does
        /// not move.
        /// </summary>
        public static List<int> MoveOf(BattleState state, int unit)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            var cells = new List<int>();
            int to = TurnLoop.OmenMoveCell(state, unit);
            if (to < 1) return cells;
            int size = Math.Max(1, state.Enemies[unit].Body.Size);
            for (int i = 0; i < size; i++) cells.Add(to + i);
            return cells;
        }

        /// <summary>
        /// §4.4 当たり外れの印, read off the cells drawn now: Lands when the player's near edge (the cell
        /// facing the enemy, CombatantState.FarCell — the one the core counts N from) is aimed at,
        /// Misses when it is not, and None for an omen that aims at nobody (自分にだけ効く行動には出しません).
        /// The writer prefers the core's OmenPreview.Lands and falls back to this only without one.
        /// </summary>
        public static OmenHit HitOf(Omen omen, IReadOnlyList<int> aim, int playerCell, int playerSize)
        {
            if (omen == null || omen.Label.Reach == null) return OmenHit.None;
            int near = Field.FrontCell(playerCell, Math.Max(1, playerSize));
            return Contains(aim, near) ? OmenHit.Lands : OmenHit.Misses;
        }

        private static bool Contains(IReadOnlyList<int> cells, int cell)
        {
            foreach (int c in cells)
            {
                if (c == cell) return true;
            }
            return false;
        }
    }
}
