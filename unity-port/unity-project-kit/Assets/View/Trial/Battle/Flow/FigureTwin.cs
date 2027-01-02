// Enemies painted twice, so that a pack of one kind does not stand as copies of one picture (枝の小鬼, Koudai-san,
// 2026-12-30). Only a look: the script names one id for them all. The second picture is filed as a figure of its own
// (Assets/Art/Characters/<id>/), so its sway, height and marks stand beside the first one's in FigureSway, FigureAura,
// FigureHeights and ArtStand.
using System;
using System.Collections.Generic;

namespace Trial.Battle
{
    public static class FigureTwin
    {
        private static readonly Dictionary<string, string> Second = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["twig_imp"] = "twig_imp_b",
        };

        /// <summary>The id of the picture the `nth` enemy (from 0) wearing `artId` in this battle wears: every other one the second.</summary>
        public static string Of(string artId, int nth) =>
            nth % 2 == 1 && artId != null && Second.TryGetValue(artId, out string twin) ? twin : artId;

        /// <summary>The same for enemy `k` of the battle's (their roster ids, the fallen among them).</summary>
        public static string PictureOf(IReadOnlyList<string> artIds, int k)
        {
            int nth = 0;
            for (int j = 0; j < k; j++)
                if (artIds[j] == artIds[k]) nth++;
            return Of(artIds[k], nth);
        }
    }
}
