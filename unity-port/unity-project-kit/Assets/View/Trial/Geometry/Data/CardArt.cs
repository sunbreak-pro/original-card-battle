// The places of the card face's parts (battle-visual-v1 §6.1, #1039): the attribute's wash and mark across the top, the name
// on its lower edge, a row with the reach, the target and the attribute, then the text with the numbers in it. Pure C#, in px
// from the face's top left. In the hand only the top 184 px show at rest, so the text's first line (the blow's damage)
// stands there. Over the top part stand the cost and the name only.
namespace Trial.Geometry
{
    public static class CardArt
    {
        public const float CardW = 216f, CardH = 304f;

        /// <summary>The top part: the attribute's wash.</summary>
        public const float ArtW = CardW, ArtH = 132f;

        /// <summary>The dark that rises from the top part's lower edge under the name.</summary>
        public const float ShadeTop = 76f;

        public const float NameTop = 103f;

        /// <summary>The row under the top part: the reach and the target from the left, the attribute's word at the right end.</summary>
        public const float InfoTop = ArtH + 2f, InfoH = 25f, InfoLeft = 14f, InfoRight = 12f, InfoGap = 12f;

        public const float TextLeft = 16f, TextW = 188f, TextTop = InfoTop + InfoH + 2f, TextBottom = 8f;
        public const float TextH = CardH - TextBottom - TextTop;

        /// <summary>The number in a value's row, larger than the row's words.</summary>
        public const int NumberSize = 22;

        /// <summary>The text's largest and smallest size, and its line height over its size.</summary>
        public const int TextSize = 16, TextMinSize = 14;
        public const float TextPitch = 22f / 16f;
    }
}
