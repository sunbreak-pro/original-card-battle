// Where the command battle's board stands (ui-design-base-v1 §7): twelve techniques on one flat oval (CommandSeats), and the
// found chains in a row inside it.
using System;
using System.Collections.Generic;
using System.Linq;
using Depiction;

namespace Trial.Battle
{
    public static class CommandLayout
    {
        public const float BoardTop = 874f;

        // The board's own origin: the places are CommandSeats'.
        private const float BoardX = 0f, SeatsTop = 871f, MidX = CommandSeats.W / 2f;

        public static readonly StageBox Ring = new StageBox(BoardX + CommandSeats.RingX, SeatsTop + CommandSeats.RingY, CommandSeats.RingW, CommandSeats.RingH);

        public const int FoundMax = 8;
        private const float FoundY = 953f, FoundH = 44f, FoundW = 158f, FoundGap = 12f, FoundSpan = 1050f;

        public static readonly StageBox EndTurn = new StageBox(1690f, 988f, 194f, 66f);

        public const float ItemX = 1668f, ItemY = 880f, ItemSize = 72f, ItemStep = 81f;

        /// <summary>「発動」 and 「やめる」, over the board's upper right while a line waits to be set off.</summary>
        public static readonly StageBox Fire = new StageBox(1600f, 795f, 196f, 72f), Quit = new StageBox(1808f, 795f, 96f, 72f);

        /// <summary>The row of the traced techniques' names, and its chains' brackets under it.</summary>
        public const float StripY = 112f;

        /// <summary>A place's button.</summary>
        public static StageBox Seat(int seat)
        {
            (float x, float y) = CommandSeats.Center(seat);
            return new StageBox(BoardX + x - CommandSeats.TileW / 2f, SeatsTop + y - CommandSeats.TileH / 2f, CommandSeats.TileW, CommandSeats.TileH);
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
