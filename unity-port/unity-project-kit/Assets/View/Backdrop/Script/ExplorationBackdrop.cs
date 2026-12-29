// The exploration screen's backdrop for each layer (battle-visual-v1 §2.5, #90): the same place the battle
// stands in (BackdropSpec's sky, haze and motes), with a dark veil in the layer's own hue laid over it so the
// map, its links and its labels — drawn straight on the backdrop, not on panels — read on every layer.
// Pure C#, so `dotnet test` holds the values the screen draws.
//
// The veil is thin on the dark layer 7 and thick on the six bright ones (1 to 6, #916), and each alpha is the
// least that keeps the body text and the amber accent readable at the backdrop's brightest point, with
// a little to spare. The hand-drawn map ground, when it lands, goes between the place and the veil.
namespace Backdrop
{
    /// <summary>Everything the exploration screen draws behind its map on one layer.</summary>
    public sealed class ExplorationBackdrop
    {
        public int Layer;
        /// <summary>The place itself: the battle's backdrop of the same layer (§2.4).</summary>
        public LayerBackdrop Place;
        /// <summary>The veil laid over the whole place, under the map and the panels: a dark shade of the layer's hue.</summary>
        public Rgba Veil;
    }

    public static class ExplorationBackdropSpec
    {
        /// <summary>地 (battle-visual-v1 §2.1): the ground colour. Each layer's veil is a shade of its own hue no brighter than 1.6 times this.</summary>
        public static readonly Rgba Ground = Rgba.Hex("#10141d");

        /// <summary>本文 (§2.1): the map's labels and the node letters on the ground.</summary>
        public static readonly Rgba Ink = Rgba.Hex("#ecebf2");
        public const float InkMinContrast = 4.5f;

        /// <summary>琥珀 (§2.1): the frame of what can be done now, the player's one warm colour.</summary>
        public static readonly Rgba Amber = Rgba.Hex("#e8a84c");
        public const float AmberMinContrast = 3f;

        // The veil's colour by layer (index 0 is layer 1): a dark shade of the layer's own hue, so the place keeps its colour
        // under the map instead of turning grey. Each stays within 1.6 times the luminance of Ground, so it darkens as
        // the ground colour does.
        private static readonly Rgba[] VeilColor =
        {
            Rgba.Hex("#0d1f10"), // 1 deep green
            Rgba.Hex("#1c1a11"), // 2 deep warm neutral
            Rgba.Hex("#091d20"), // 3 deep teal
            Rgba.Hex("#1a1638"), // 4 deep indigo-lilac
            Rgba.Hex("#2c0a16"), // 5 deep wine
            Rgba.Hex("#0c1436"), // 6 deep cobalt
            Rgba.Hex("#140e34"), // 7 deep navy-violet
        };

        // The veil's alpha by layer (index 0 is layer 1). 1 to 6 are the bright layers (2026-11-04, #916: 4 as bright as 1,
        // 5 and 6 a little below 3); only the starry layer 7 is dark and keeps the thin veil.
        private static readonly float[] VeilAlpha = { 0.70f, 0.70f, 0.68f, 0.70f, 0.62f, 0.63f, 0.30f };

        // Over a layer's art: the paintings of 6 and 7 carry bright light (an aurora, lightning) the code-drawn places do not.
        private static readonly float[] VeilAlphaOverArt = { 0.70f, 0.70f, 0.68f, 0.70f, 0.62f, 0.68f, 0.72f };

        /// <summary>The veil of <paramref name="layer"/> while its painted art is laid, or while the code draws its far view.</summary>
        public static Rgba VeilOf(int layer, bool hasArt)
        {
            int at = BackdropSpec.Clamp(layer);
            return VeilColor[at - 1].WithAlpha((hasArt ? VeilAlphaOverArt : VeilAlpha)[at - 1]);
        }

        /// <summary>The exploration backdrop of <paramref name="layer"/>; anything outside 1〜7 is held to the nearest end.</summary>
        public static ExplorationBackdrop For(int layer)
        {
            int at = BackdropSpec.Clamp(layer);
            return new ExplorationBackdrop
            {
                Layer = at,
                Place = BackdropSpec.For(at),
                Veil = VeilOf(at, false),
            };
        }

        /// <summary>The brightest the veiled backdrop gets at height <paramref name="y"/> (0 top, 1 bottom).</summary>
        public static Rgba BrightestAt(ExplorationBackdrop backdrop, float y)
        {
            return BackdropSpec.Over(backdrop.Veil, BackdropSpec.BrightestAt(backdrop.Place, y));
        }

        /// <summary>
        /// The lowest contrast <paramref name="ink"/> gets on the veiled backdrop, top to bottom, every haze at its
        /// densest, and on every point of the far view (the map's labels may stand anywhere on it).
        /// </summary>
        public static double LowestContrast(ExplorationBackdrop backdrop, Rgba ink)
        {
            double lowest = double.MaxValue;
            for (int step = 0; step <= Steps; step++)
            {
                Rgba under = BrightestAt(backdrop, step / (float)Steps);
                lowest = System.Math.Min(lowest, BackdropSpec.Contrast(ink, under));
            }
            foreach (SceneryVertex p in BackdropScenery.Samples(backdrop.Place))
            {
                lowest = System.Math.Min(lowest, BackdropSpec.Contrast(ink, BackdropSpec.Over(backdrop.Veil, BackdropSpec.BrightestWith(backdrop.Place, p))));
            }
            return lowest;
        }

        /// <summary>The brightest luminance the veiled backdrop reaches anywhere, the far view included, for comparing layers.</summary>
        public static double PeakLuminance(ExplorationBackdrop backdrop)
        {
            double peak = 0;
            for (int step = 0; step <= Steps; step++)
            {
                peak = System.Math.Max(peak, BackdropSpec.Luminance(BrightestAt(backdrop, step / (float)Steps)));
            }
            foreach (SceneryVertex p in BackdropScenery.Samples(backdrop.Place))
            {
                peak = System.Math.Max(peak, BackdropSpec.Luminance(BackdropSpec.Over(backdrop.Veil, BackdropSpec.BrightestWith(backdrop.Place, p))));
            }
            return peak;
        }

        private const int Steps = 40;
    }
}
