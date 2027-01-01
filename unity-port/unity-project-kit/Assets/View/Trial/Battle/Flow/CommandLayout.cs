// Where the command battle's board stands (ui-design-base-v1 §6.9): twelve techniques on one flat oval in CommandSeats' order, and
// the found chains in a row inside it. The buttons are 1.18 times the preparation's and the oval a little taller for them (the
// prototype's BIG and WIDE, command-battle/game/game.js).
using System;
using System.Collections.Generic;
using System.Linq;
using Depiction;

namespace Trial.Battle
{
    public static class CommandLayout
    {
        public const float BoardTop = 856f;

        /// <summary>A button against the preparation's.</summary>
        public const float Big = 1.18f;

        private const float SeatsTop = 853f, MidX = CommandSeats.W / 2f, Across = 224f;
        private const float TileW = CommandSeats.TileW * Big, TileH = CommandSeats.TileH * Big;

        /// <summary>From the outer column in, as <see cref="CommandSeats.Ring"/> counts them.</summary>
        private static readonly (float Aside, float Down)[] Oval = { (709f, 64f), (430f, 45f), (145f, 34f) };

        public static readonly StageBox Ring = new StageBox(CommandSeats.RingX, SeatsTop + 34f, CommandSeats.RingW, 156f);

        public const int FoundMax = 8;
        private const float FoundY = 943f, FoundH = 44f, FoundW = 158f, FoundGap = 12f, FoundSpan = 1050f;

        public static readonly StageBox EndTurn = new StageBox(1690f, 988f, 194f, 66f);

        public const float ItemX = 1668f, ItemY = 880f, ItemSize = 72f, ItemStep = 81f;

        /// <summary>「発動」 and 「やめる」, over the board's upper right while a line waits to be set off.</summary>
        public static readonly StageBox Fire = new StageBox(1600f, 795f, 196f, 72f), Quit = new StageBox(1808f, 795f, 96f, 72f);

        /// <summary>The row of the traced techniques' names, and its chains' brackets under it.</summary>
        public const float StripY = 112f;

        /// <summary>A place's button.</summary>
        public static StageBox Seat(int seat)
        {
            (int ring, int side, bool low) = CommandSeats.Ring(seat);
            (float aside, float down) = Oval[ring];
            return new StageBox(MidX + side * aside - TileW / 2f, SeatsTop + (low ? Across - down : down) - TileH / 2f, TileW, TileH);
        }

        /// <summary>The slab with a button's words (the prototype's say.js): its width, the line it stands on above the board, its gap over a lower button.</summary>
        public const float SlabW = 540f, SlabFoot = 844f;
        private const float SlabGap = 13f, SlabEdge = 16f, NoseEdge = 40f;

        /// <summary>A button of the lower row, or a found chain: its slab stands over the upper row.</summary>
        public static bool Low(StageBox button) => button.Y > 900f && button.X < MidX * 2f;

        /// <summary>The slab's left and foot over a button, and its point's distance from its left. 「発動」 stays clear of a technique's slab.</summary>
        public static (float X, float Foot, float Nose) Slab(StageBox button, bool armed)
        {
            float mid = button.X + button.W / 2f, right = (armed && mid < MidX * 2f ? Fire.X : L.W) - SlabEdge;
            float x = Math.Min(Math.Max(mid - SlabW / 2f, SlabEdge), right - SlabW);
            return (x, Low(button) ? button.Y - SlabGap : SlabFoot, Math.Min(Math.Max(mid - x, NoseEdge), SlabW - NoseEdge));
        }

        /// <summary>The found chains' boxes for <paramref name="count"/> of them (at most <see cref="FoundMax"/>), left to right.</summary>
        public static IReadOnlyList<StageBox> Found(int count)
        {
            int n = Math.Min(FoundMax, Math.Max(0, count));
            if (n == 0) return Array.Empty<StageBox>();
            float w = Math.Min(FoundW, (FoundSpan - FoundGap * (n - 1)) / n);
            return Enumerable.Range(0, n).Select(i => new StageBox(MidX + (i - (n - 1) / 2f) * (w + FoundGap) - w / 2f, FoundY, w, FoundH)).ToList();
        }
    }
}
