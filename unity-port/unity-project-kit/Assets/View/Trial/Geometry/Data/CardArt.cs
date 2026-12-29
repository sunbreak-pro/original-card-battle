// The card face with its own picture (battle-visual-v1 §6.1, #1039 / #1023): the picture across the top, the name on its
// lower edge, a row with the reach, the target and the attribute, then the text with the numbers in it. Pure C#: which card
// has a picture, and where the parts stand (px from the face's top left). In the hand only the top 184 px show at rest, so
// the text's first line (the blow's damage) stands there. On the picture stand the cost, the attribute's icon and the name only.
using System;
using System.Collections.Generic;

namespace Trial.Geometry
{
    public static class CardArt
    {
        /// <summary>The folder under Resources.</summary>
        public const string Prefix = "CardArt/";

        public const float CardW = 216f, CardH = 304f;

        /// <summary>The picture's box, from the face's top left. A picture is 3 × this, with the card's corners cut out of it.</summary>
        public const float ArtW = CardW, ArtH = 132f;

        /// <summary>The dark that rises from the picture's lower edge under the name.</summary>
        public const float ShadeTop = 76f;

        public const float NameTop = 103f;

        /// <summary>The attribute's icon and the disc behind it, as tall as the cost circle beside it.</summary>
        public const float AttrDiscX = 72f, AttrDiscY = 11f, AttrDisc = 44f, AttrIcon = 32f;

        /// <summary>The row under the picture: the reach and the target from the left, the attribute's word at the right end.</summary>
        public const float InfoTop = ArtH + 2f, InfoH = 25f, InfoLeft = 14f, InfoRight = 12f, InfoGap = 12f;

        public const float TextLeft = 16f, TextW = 188f, TextTop = InfoTop + InfoH + 2f, TextBottom = 8f;
        public const float TextH = CardH - TextBottom - TextTop;

        /// <summary>The number in a value's row, larger than the row's words.</summary>
        public const int NumberSize = 22;

        /// <summary>The text's largest and smallest size, and its line height over its size.</summary>
        public const int TextSize = 16, TextMinSize = 14;
        public const float TextPitch = 22f / 16f;

        /// <summary>The cards with a picture of their own: the starter's eleven and eight the first layer teaches.</summary>
        public static readonly IReadOnlyList<string> Ids = new[]
        {
            "wrist_cut", "kesa_cut", "side_sweep", "observe", "brace", "iron_block", "footwork", "leap_back", "dash_in",
            "water_stance", "iron_wall", "shield_push", "feint", "boar_rush", "first_aid", "mow_down", "thrust_away",
            "blood_gale", "wash_back",
        };

        private static readonly HashSet<string> Known = new HashSet<string>(Ids, StringComparer.Ordinal);

        /// <summary>The card's picture under Resources, no extension, or null when it has none yet.</summary>
        public static string PathOf(string cardId) => cardId != null && Known.Contains(cardId) ? Prefix + cardId : null;
    }
}
