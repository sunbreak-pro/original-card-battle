// Where the pile list's parts stand (battle-visual-v1 §4.7.2): the cards themselves in the middle of the screen, over a dark
// that still lets the battle through. A Unity addition: the JS lists the names in a drawer from the left. Pure C#.
using System;

namespace Trial.Battle
{
    public static class PileListLayout
    {
        /// <summary>The dark over the battle: the place still shows faintly, and the faces and the log read on it.</summary>
        public const float ScrimAlpha = 0.8f;

        public const float FadeMs = 160f;

        /// <summary>The tabs' top, the cards' band under them and the close button under that.</summary>
        public const float TabsTop = 44f, GridTop = 124f, GridBottom = 976f, CloseTop = 1000f;

        /// <summary>A face at full size, as in the hand, and the line under it.</summary>
        public const float CardW = 216f, CardH = 304f, CountGap = 12f, CountH = 28f;

        public const int Columns = 7;
        public const float ColGap = 28f, RowGap = 28f;

        /// <summary>Room inside the band for the painted frame, which reaches out of the faces of the first row.</summary>
        public const float Pad = 14f;

        public const float CellH = CardH + CountGap + CountH;

        /// <summary>The log's column.</summary>
        public const float LogW = 960f;

        public static int Rows(int cards) => (cards + Columns - 1) / Columns;

        /// <summary>The height the cards take, the band's inner room included.</summary>
        public static float ContentH(int cards)
        {
            int rows = Rows(cards);
            return rows == 0 ? 0f : 2f * Pad + rows * CellH + (rows - 1) * RowGap;
        }

        /// <summary>
        /// A card's top left in the band. The block stands in the band's middle, and at its top once it is taller than the band
        /// (it then scrolls); a last row that is not full keeps the columns of the rows over it.
        /// </summary>
        public static (float X, float Y) CardAt(int index, int cards)
        {
            if (index < 0 || index >= cards) throw new ArgumentOutOfRangeException(nameof(index));
            int across = Math.Min(cards, Columns);
            float left = (L.W - across * CardW - (across - 1) * ColGap) / 2f;
            float top = Math.Max(0f, (GridBottom - GridTop - ContentH(cards)) / 2f) + Pad;
            return (left + index % Columns * (CardW + ColGap), top + index / Columns * (CellH + RowGap));
        }
    }
}
