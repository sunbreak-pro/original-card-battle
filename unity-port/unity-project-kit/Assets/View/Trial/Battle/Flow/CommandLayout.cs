// Where the command battle's board stands (ui-design-base-v1 §7): twelve techniques on one flat oval, guards on the left, skills in
// the middle, attacks on the right, and the found chains in a row inside it. The places are the prototype's (command-battle/game/
// game.js, RINGED and OVAL). The rows are bent on purpose: a straight line between two buttons runs clear of every other button's
// middle, which is what TraceLine reads.
using System;
using System.Collections.Generic;
using System.Linq;
using Depiction;

namespace Trial.Battle
{
    public static class CommandLayout
    {
        public const float BoardTop = 874f;

        public const float TileW = 200f, TileH = 54f;
        private const float MidX = 832f;
        private static readonly float[] Aside = { 710f, 430f, 145f };
        private static readonly float[] Upper = { 937f, 913f, 902f };
        private static readonly float[] Lower = { 1013f, 1037f, 1048f };

        public static readonly StageBox Ring = new StageBox(92f, 902f, 1480f, 146f);

        public const int FoundMax = 8;
        private const float FoundY = 953f, FoundH = 44f, FoundW = 158f, FoundGap = 12f, FoundSpan = 1050f;

        public static readonly StageBox EndTurn = new StageBox(1690f, 988f, 194f, 66f);

        public const float ItemX = 1668f, ItemY = 880f, ItemSize = 72f, ItemStep = 81f;

        /// <summary>「発動」 and 「やめる」, over the board's upper right while a line waits to be set off.</summary>
        public static readonly StageBox Fire = new StageBox(1600f, 795f, 196f, 72f), Quit = new StageBox(1808f, 795f, 96f, 72f);

        /// <summary>The row of the traced techniques' names, and its chains' brackets under it.</summary>
        public const float StripY = 112f;

        /// <summary>Each technique's box, in the order of <paramref name="tiles"/> (each role from the one that steps back to the one that steps forward).</summary>
        public static IReadOnlyList<StageBox> Tiles(IReadOnlyList<CommandTile> tiles)
        {
            var seen = new Dictionary<CommandRole, int>();
            return tiles.Select(tile =>
            {
                seen.TryGetValue(tile.Role, out int i);
                seen[tile.Role] = i + 1;
                return Box(tile.Role, i);
            }).ToList();
        }

        /// <summary>The <paramref name="index"/>-th place of a role: two over, two under, left to right.</summary>
        public static StageBox Box(CommandRole role, int index)
        {
            if (index < 0 || index > 3) throw new ArgumentOutOfRangeException(nameof(index), "A role has four places.");
            int col = index % 2;
            bool low = index >= 2;
            int ring = role == CommandRole.Guard ? col : role == CommandRole.Skill ? 2 : 1 - col;
            int side = role == CommandRole.Guard || (role == CommandRole.Skill && col == 0) ? -1 : 1;
            return new StageBox(MidX + side * Aside[ring] - TileW / 2f, (low ? Lower[ring] : Upper[ring]) - TileH / 2f, TileW, TileH);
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
