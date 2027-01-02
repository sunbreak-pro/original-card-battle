// The height a figure stands on the 1920 x 1080 screen, when it is not the 226 / 264 px its
// cells give (battle-visual-v1 §4.3 大型の敵, #843). The height is the picture's, a look and not a rule,
// so it sits beside the art, keyed by the art id the script names (UnitFrame.ArtId, the roster's
// internal id, the folder under Assets/Art/Characters) and never in BattleCore. Both screens read it:
// the trial's FieldView and Depiction's FigureView stand the figure this tall with its feet on y 570.
// An enemy off this list keeps FigureFrame.HeightFor(cells). The values themselves are #590's to set;
// write the same height in the asset ledger's notes when the art goes in (asset-intake.md §1.2).
using System;
using System.Collections.Generic;

namespace Depiction
{
    public static class FigureHeights
    {
        private static readonly Dictionary<string, float> ByArtId = new Dictionary<string, float>(StringComparer.Ordinal)
        {
            // Layer 1's enemies, from the highest painted point (the spear's tip, the fin, the antlers) to the soles: the sizes
            // Koudai-san set by hand or left as shown (2026-12-29). The trial draws them this tall under each one's own camera
            // on layer 1 (Trial.Battle.BattleCamera).
            // Its horns at 1.2 of the hero (240 px in its fight), a little taller as Koudai-san asked (2026-12-30); the spear reaches over them.
            ["polearm_warped"] = 348f,
            ["shadow_hound"] = 215f,
            ["sprout_stag"] = 272f,
            ["vine_crown_stag"] = 644f,
            // To the staff's tip; the cap's top is at 232. Its near roots reach 16 px under the feet line.
            ["mushroom_folk"] = 244f,
            // To the crown's highest tip; the near edge of its skirt lies 18 px under the feet line.
            ["forest_slime"] = 223f,
            // To the feet line, not the lowest painted point: the bud's near roots reach 20 px under it, the whirl floats 17 px over it.
            ["sprout_stag_bud"] = 242f,
            ["vine_crown_stag_sprout"] = 220f,
            // As tall beside the hero as on the page Koudai-san chose them from (2026-12-30): there the hero is 272 px, here 240.
            // The bloom to the feet line, its leaves reach 19 px under it; the moth with the 53 px of air under its legs.
            ["snare_bloom"] = 288f,
            ["great_moth"] = 360f,
            ["twig_imp"] = 175f,
            ["twig_imp_b"] = 176f,
            // The same way, from the page of 2026-12-31. はじけ種 with the 28 px of air under its roots.
            ["forest_pelter"] = 178f,
            ["forest_piper"] = 226f,
            // 灰弩の竜兵, from its whole horn to the soles: the sample's size (2027-01-02)
            ["crossbow_hunter"] = 298f,
            // Layer 2, as tall beside the hero as on the page they were shown on (2027-01-02); 香炉の煙 with the 24 px of air under its censer
            ["rust_blade_wraith"] = 284f,
            ["stone_palm"] = 254f,
            ["censer_smoke"] = 352f,
            ["shade_child"] = 189f,
            // 大黒蛇: from the horns' tips to the chin over the floor; the neck and the coils reach out of the screen above and to the right.
            ["miasma_priest"] = 385f,
            // Head to soles, without the upright sword. Only the old Battle.unity reads it: the trial's hero is the camera's.
            ["swordsman"] = 272f,
        };

        /// <summary>Every art id with a height of its own, and that height in px.</summary>
        public static IReadOnlyDictionary<string, float> All => ByArtId;

        /// <summary>The screen height filed for <paramref name="artId"/>, or 0 when it has none (an empty id has none).</summary>
        public static float Of(string artId)
        {
            if (string.IsNullOrEmpty(artId)) return 0f;
            return ByArtId.TryGetValue(artId, out float height) ? height : 0f;
        }
    }
}
