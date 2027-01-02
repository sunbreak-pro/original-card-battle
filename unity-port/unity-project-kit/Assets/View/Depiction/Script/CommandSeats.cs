// The twelve places of the command battle's board: 0〜3 the four on the left, 4〜7 the middle, 8〜11 the right, each four two over and
// two under, left to right (command-battle/game/game.js, OVAL and SEATS). Center is the preparation's board; the battle's is a little
// taller (Trial.Battle.CommandLayout).
// The rows are bent on purpose: a straight line between two places runs clear of every other button's middle, which is what
// the traced line reads.
using System;

namespace Depiction
{
    public static class CommandSeats
    {
        public const int Count = 12, PerRole = 4;

        /// <summary>The board the places are measured on, and a button's size there.</summary>
        public const float W = 1664f, H = 224f, TileW = 200f, TileH = 54f;

        /// <summary>The oval the places stand on.</summary>
        public const float RingX = 92f, RingY = 31f, RingW = 1480f, RingH = 146f;

        /// <summary>The lower places in the order 灯の石板 opens them (command_battle_v1 §7), left to right. The upper six are open from the start.</summary>
        private static readonly int[] Lower = { 2, 3, 6, 7, 10, 11 };

        /// <summary>Whether a fight of this many places has this one; a shut one is drawn with a lock.</summary>
        public static bool IsOpen(int seat, int slots) => Array.IndexOf(Lower, seat) < slots - (Count - Lower.Length);

        private const float MidX = W / 2f, Across = 208f;
        private static readonly (float Aside, float Down)[] Oval = { (710f, 66f), (430f, 42f), (145f, 31f) };

        /// <summary>The middle of a place.</summary>
        public static (float X, float Y) Center(int seat)
        {
            (int ring, int side, bool low) = Ring(seat);
            return (MidX + side * Oval[ring].Aside, low ? Across - Oval[ring].Down : Oval[ring].Down);
        }

        /// <summary>Column: 0 the outermost to 2 the innermost; Side: -1 left of the middle, 1 right of it.</summary>
        public static (int Column, int Side, bool Low) Ring(int seat)
        {
            if (seat < 0 || seat >= Count) throw new ArgumentOutOfRangeException(nameof(seat), seat, "The board has twelve places.");
            int part = seat / PerRole, col = seat % 2;
            return (part == 0 ? col : part == 1 ? 2 : 1 - col, part == 0 || (part == 1 && col == 0) ? -1 : 1, seat % PerRole >= 2);
        }

        /// <summary>The <paramref name="index"/>-th of a role's own four places.</summary>
        public static int Home(CommandRole role, int index) => (int)role * PerRole + index;
    }
}
