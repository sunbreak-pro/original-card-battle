using System;
using System.Collections.Generic;

namespace BattleCore
{
    /// <summary>Where a shift left its owner and how many of the asked-for cells it could not take.</summary>
    public sealed record Shift(int From, int To, int Blocked);

    /// <summary>
    /// §7: the line of cells. The player stands on the left and the enemies on the right, so "toward"
    /// is +1 for the player and −1 for an enemy. Nothing here holds state; the turn loop does.
    ///
    /// Several enemies (§7.1 / §7.4, #47): one enemy per cell (`CELL_CAPACITY` = 1) and a large enemy
    /// keeps its cells to itself. Nobody overtakes: the player stops short of the nearest standing
    /// enemy, and an enemy stops short of the player. Enemies pass each other — only the cells an
    /// enemy lands on must be free, not the ones it crosses. A fallen enemy holds no cells.
    /// </summary>
    public static class Field
    {
        /// <summary>§7.2: N = the opponent's near edge − own cell − 1. Never negative: nobody overtakes (§7.1).</summary>
        public static int GapBetween(CombatantState player, CombatantState enemy)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (enemy == null) throw new ArgumentNullException(nameof(enemy));
            return Gap(player.Cell, player.Size, enemy.Cell);
        }

        /// <summary>
        /// §7.2 (#573): N for a player whose cells start at <paramref name="playerCell"/> and run
        /// <paramref name="playerSize"/> long, against an enemy whose near edge stands on
        /// <paramref name="enemyCell"/>. The one place N is counted: the turn loop, the enemy's aim and
        /// the screen's tags and floor all read it from here or its inverses below.
        /// </summary>
        public static int Gap(int playerCell, int playerSize, int enemyCell) => GapFrom(FrontCell(playerCell, playerSize), enemyCell);

        /// <summary>§7.2: the player's cell facing the enemies (<see cref="CombatantState.FarCell"/>), which N is counted from.</summary>
        public static int FrontCell(int playerCell, int playerSize) => playerCell + playerSize - 1;

        /// <summary>§7.2: N from the player's front cell <paramref name="frontCell"/> to an enemy's near edge on <paramref name="enemyCell"/>.</summary>
        public static int GapFrom(int frontCell, int enemyCell) => enemyCell - frontCell - 1;

        /// <summary>§7.2 read back: the player's front cell that leaves N = <paramref name="gap"/> to an enemy's near edge on <paramref name="enemyCell"/>.</summary>
        public static int FrontCellAt(int gap, int enemyCell) => enemyCell - 1 - gap;

        /// <summary>§7.2 read back: the enemy's near edge that leaves N = <paramref name="gap"/> to the player's front cell <paramref name="frontCell"/>.</summary>
        public static int NearEdgeAt(int gap, int frontCell) => frontCell + 1 + gap;

        /// <summary>
        /// §7.3: move one side by <paramref name="cells"/> toward the other (positive) or away
        /// (negative), as far as the line allows. <paramref name="unit"/> names the enemy when
        /// <paramref name="who"/> is <see cref="Actor.Enemy"/>. The caller has already taken 鈍足 off
        /// the count.
        ///
        /// The player stops one cell short of the nearest standing enemy and at cell 1, and leaves a
        /// parasite that is about to come out a cell to stand on. An enemy
        /// stops one cell past the player and at the line's end, and lands on the furthest cell it
        /// asked for whose span no other standing enemy uses; it crosses occupied cells freely.
        /// </summary>
        public static Shift Move(BattleState state, Actor who, int cells, int unit = 0)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return who == Actor.Player ? MovePlayer(state, cells) : MoveEnemy(state, unit, cells);
        }

        private static Shift MovePlayer(BattleState state, int cells)
        {
            var self = state.Player;
            int from = self.Cell;
            if (cells == 0) return new Shift(from, from, 0);

            int to;
            if (cells > 0)
            {
                // Toward = right, capped one cell short of the nearest standing enemy.
                int nearest = state.Nearest;
                int cap = nearest < 0 ? state.FieldCells - self.Size + 1 : state.Enemies[nearest].Body.Cell - self.Size;
                to = Math.Min(from + cells, cap);
                while (to > from && !LeavesRoomForParasites(state, FrontCell(to, self.Size))) to--;
            }
            else
            {
                to = Math.Max(from + cells, 1);
            }
            return new Shift(from, to, Math.Abs(cells) - Math.Abs(to - from));
        }

        /// <summary>
        /// battle_core_v4 §7.5: whether the cells right of <paramref name="frontCell"/> still hold every parasite
        /// waiting to come out. A fallen host holds no cells, so a card that moves after its blow could take the
        /// line's last cell and leave the parasite nowhere to stand.
        /// </summary>
        private static bool LeavesRoomForParasites(BattleState state, int frontCell)
        {
            int needed = 0;
            foreach (var enemy in state.Enemies) if (enemy.EmergePending) needed += enemy.Def.Parasite!.Size * enemy.Def.ParasiteCount;
            if (needed == 0) return true;
            int free = 0;
            for (int cell = frontCell + 1; cell <= state.FieldCells; cell++) if (IsFree(state, -1, cell, 1)) free++;
            return free >= needed;
        }

        private static Shift MoveEnemy(BattleState state, int unit, int cells)
        {
            var self = state.Enemies[unit].Body;
            int from = self.Cell;
            if (cells == 0) return new Shift(from, from, 0);

            // Toward = left, floor one cell past the player; away = right, cap at the line's end.
            int floor = state.Player.FarCell + 1;
            int cap = state.FieldCells - self.Size + 1;
            int step = cells > 0 ? -1 : 1;
            int wanted = from + step * Math.Abs(cells);
            int limit = Math.Max(floor, Math.Min(cap, wanted));

            // Walk back from the furthest cell asked for until the whole body fits.
            int to = from;
            for (int cell = limit; cell != from; cell -= step)
            {
                if (IsFree(state, unit, cell, self.Size))
                {
                    to = cell;
                    break;
                }
            }
            return new Shift(from, to, Math.Abs(cells) - Math.Abs(to - from));
        }

        /// <summary>
        /// #962 (battle_core_v4 §7.5 跳ぶ): whether enemy <paramref name="unit"/> could stand with its near
        /// edge on <paramref name="cell"/> — right of the player, inside the line and on cells no other
        /// standing enemy uses. The cells in between are not looked at: a leap passes over them.
        /// <paramref name="size"/> is the body's own when left out; a parasite coming out of its host
        /// passes its own.
        /// </summary>
        public static bool CanStand(BattleState state, int unit, int cell, int? size = null)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            int cells = size ?? state.Enemies[unit].Body.Size;
            if (cell <= state.Player.FarCell) return false;
            if (cell + cells - 1 > state.FieldCells) return false;
            return IsFree(state, unit, cell, cells);
        }

        /// <summary>Whether cells [cell, cell + size − 1] hold no standing enemy other than <paramref name="unit"/>.</summary>
        private static bool IsFree(BattleState state, int unit, int cell, int size)
        {
            int far = cell + size - 1;
            for (int i = 0; i < state.Enemies.Count; i++)
            {
                if (i == unit || !state.Enemies[i].Alive) continue;
                var other = state.Enemies[i].Body;
                if (cell <= other.FarCell && other.Cell <= far) return false;
            }
            return true;
        }

        /// <summary>
        /// §7.3 開始のマス: the enemy's near edge starts <paramref name="startGap"/> empty cells to the
        /// right of the player. When the line is too short to hold that — a 5-cell line, or a large
        /// enemy on a narrow one — the enemy stands at the right end instead and the gap shrinks;
        /// the player keeps its cell and the room behind it (2026-09-23, #169). Whether the result
        /// still fits at all is Validate's to say.
        /// </summary>
        public static int EnemyStartCell(int fieldCells, int playerCell, int playerSize, int enemySize, int startGap)
        {
            if (startGap < 0) throw new ArgumentOutOfRangeException(nameof(startGap), startGap, "A gap is never negative.");
            int wanted = playerCell + playerSize + startGap;
            return Math.Min(wanted, fieldCells - enemySize + 1);
        }

        /// <summary>§7.3: the damage for the cells a pushed side could not take, before Guard.</summary>
        public static int WallDamage(int blockedCells) =>
            Math.Max(0, blockedCells) * Constants.WallDamage;

        /// <summary>
        /// Refuses a setup the line cannot hold: the width outside 5〜10, a side off the line, the
        /// player not to the left of the enemy, or an enemy wider than `ENEMY_SIZE_MAX`.
        /// </summary>
        public static void Validate(int fieldCells, int playerCell, int playerSize, int enemyCell, int enemySize)
        {
            Validate(fieldCells, playerCell, playerSize, new[] { (enemyCell, enemySize) });
        }

        /// <summary>
        /// §7.1 / §7.4: the same for one to three enemies (`ENEMIES_MAX`), which must also each keep
        /// their own cells (`CELL_CAPACITY` = 1).
        /// </summary>
        public static void Validate(int fieldCells, int playerCell, int playerSize, IReadOnlyList<(int Cell, int Size)> enemies)
        {
            if (enemies == null) throw new ArgumentNullException(nameof(enemies));
            if (fieldCells < Constants.FieldCellsMin || fieldCells > Constants.FieldCellsMax)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(fieldCells), fieldCells, $"The line is {Constants.FieldCellsMin}..{Constants.FieldCellsMax} cells.");
            }
            if (enemies.Count < 1 || enemies.Count > Constants.EnemiesMax)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(enemies), enemies.Count, $"A battle has 1..{Constants.EnemiesMax} enemies (§7.4).");
            }
            if (playerSize < 1) throw new ArgumentOutOfRangeException(nameof(playerSize), playerSize, "At least one cell.");
            if (playerCell < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(playerCell), playerCell, "Cells start at 1.");
            }

            for (int i = 0; i < enemies.Count; i++)
            {
                var (cell, size) = enemies[i];
                if (size < 1 || size > Constants.EnemySizeMax)
                {
                    throw new ArgumentOutOfRangeException(nameof(enemies), size, $"An enemy uses 1..{Constants.EnemySizeMax} cells.");
                }
                if (cell + size - 1 > fieldCells)
                {
                    throw new ArgumentOutOfRangeException(nameof(enemies), cell, $"Enemy {i} does not fit on the line.");
                }
                if (playerCell + playerSize - 1 >= cell)
                {
                    throw new ArgumentException("The player must stand to the left of every enemy (§7.1).");
                }
                for (int j = 0; j < i; j++)
                {
                    var (otherCell, otherSize) = enemies[j];
                    if (cell <= otherCell + otherSize - 1 && otherCell <= cell + size - 1)
                    {
                        throw new ArgumentException($"Enemies {j} and {i} share a cell; a cell holds one enemy (§7.1).");
                    }
                }
            }
        }
    }
}
