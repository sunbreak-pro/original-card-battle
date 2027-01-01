// The twelve places of the command battle's board: 0〜3 the four on the left, 4〜7 the middle, 8〜11 the right, each four two over and
// two under, left to right (command-battle/game/game.js, OVAL and SEATS). The battle's board and the preparation's draw the same ones.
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

        private const float MidX = W / 2f, Across = 208f;
        private static readonly (float Aside, float Down)[] Oval = { (710f, 66f), (430f, 42f), (145f, 31f) };

        /// <summary>The middle of a place.</summary>
        public static (float X, float Y) Center(int seat)
        {
            if (seat < 0 || seat >= Count) throw new ArgumentOutOfRangeException(nameof(seat), seat, "The board has twelve places.");
            int part = seat / PerRole, col = seat % 2;
            bool low = seat % PerRole >= 2;
            int ring = part == 0 ? col : part == 1 ? 2 : 1 - col;
            int side = part == 0 || (part == 1 && col == 0) ? -1 : 1;
            return (MidX + side * Oval[ring].Aside, low ? Across - Oval[ring].Down : Oval[ring].Down);
        }

        /// <summary>The <paramref name="index"/>-th of a role's own four places.</summary>
        public static int Home(CommandRole role, int index) => (int)role * PerRole + index;
    }
}
