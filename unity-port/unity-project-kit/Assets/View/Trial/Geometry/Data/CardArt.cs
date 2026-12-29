// The card face with its own picture (battle-visual-v1 §6.1, #1039 / #1023): the picture across the top, the name on its
// lower edge, then the values and the text. Pure C#: which card has a picture, and where the parts stand (px from the
// face's top left). In the hand only the top 184 px show at rest, so the picture, the name and the values stand there.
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

        public const float ValuesTop = 136f;

        /// <summary>The text box: under the values, or right under the picture for a card without values.</summary>
        public const float TextLeft = 16f, TextW = 188f, TextTop = 188f, TallTextTop = 140f, TextBottom = 8f;

        /// <summary>The text's largest and smallest size, and its line height over its size.</summary>
        public const int TextSize = 16, TextMinSize = 14;
        public const float TextPitch = 22f / 16f;

        /// <summary>The cards with a picture of their own: the starter's eleven and the six the first layer teaches.</summary>
        public static readonly IReadOnlyList<string> Ids = new[]
        {
            "wrist_cut", "kesa_cut", "side_sweep", "observe", "brace", "iron_block", "footwork", "leap_back", "dash_in",
            "water_stance", "iron_wall", "shield_push", "reach_thrust", "feint", "boar_rush", "step_in_guard", "first_aid",
        };

        private static readonly HashSet<string> Known = new HashSet<string>(Ids, StringComparer.Ordinal);

        /// <summary>The card's picture under Resources, no extension, or null when it has none yet.</summary>
        public static string PathOf(string cardId) => cardId != null && Known.Contains(cardId) ? Prefix + cardId : null;

        public static float TextTopOf(bool hasValues) => hasValues ? TextTop : TallTextTop;

        public static float TextHeightOf(bool hasValues) => CardH - TextBottom - TextTopOf(hasValues);
    }
}
