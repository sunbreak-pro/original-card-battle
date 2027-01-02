// Where a layer's painted backdrop is looked for and how a screen lays it (battle-visual-v1 §2.4, #858). The old battle
// screen (BackdropLayers) and the trial's battle, exploration and meta screens all read the art from this one path, so a
// picture dropped into Resources reaches every screen at once. Pure C#, so `dotnet test` holds the rules the views follow.
namespace Backdrop
{
    /// <summary>The part of a picture a screen shows, in fractions of the picture with v from its bottom (as uGUI's uvRect).</summary>
    public readonly struct ArtCrop
    {
        public readonly float X;
        public readonly float Y;
        public readonly float W;
        public readonly float H;

        public ArtCrop(float x, float y, float w, float h)
        {
            X = x;
            Y = y;
            W = w;
            H = h;
        }

        /// <summary>The whole picture.</summary>
        public static ArtCrop Whole => new ArtCrop(0f, 0f, 1f, 1f);
    }

    /// <summary>One stop of the battle's dark earth: <see cref="At"/> runs 0 at the horizon to 1 at the bottom of the stage.</summary>
    public readonly struct EarthStop
    {
        public readonly float At;
        public readonly float Alpha;

        public EarthStop(float at, float alpha)
        {
            At = at;
            Alpha = alpha;
        }
    }

    public static class BackdropArt
    {
        /// <summary>
        /// The part of <paramref name="whole"/> (a crop that fills the screen) a camera <paramref name="near"/> times nearer
        /// shows: 1/near of it each way, about the middle across and <paramref name="stillY"/> down (a share of the screen's
        /// height, the feet line), so the ground under the feet does not move.
        /// </summary>
        public static ArtCrop Nearer(ArtCrop whole, float near, float stillY)
        {
            if (!(near > 1f)) return whole;
            float k = 1f / near;
            return new ArtCrop(whole.X + whole.W * (1f - k) / 2f, whole.Y + whole.H * (1f - stillY) * (1f - k), whole.W * k, whole.H * k);
        }

        /// <summary>The art of layer n is the Sprite at Resources/Backdrops/layer-n (n = 1〜7).</summary>
        public const string ResourcePrefix = "Backdrops/layer-";

        /// <summary>Whether <paramref name="layer"/> has a place for art: the seven layers do; the hall's room (layer 0) is not a layer.</summary>
        public static bool HasSlot(int layer) => layer >= 1 && layer <= BackdropSpec.Layers;

        /// <summary>The Resources path of <paramref name="layer"/>'s art, or null for a layer without a slot (never clamped: a wrong layer shows no art rather than another layer's).</summary>
        public static string ResourcePath(int layer) =>
            HasSlot(layer) ? ResourcePrefix + layer.ToString(System.Globalization.CultureInfo.InvariantCulture) : null;

        /// <summary>
        /// The Resources path of <paramref name="layer"/>'s art for its boss fight (2026-12-28 Koudai-san, #89), or null for a
        /// layer without a slot. A layer without this picture fights its boss before the layer's own art.
        /// </summary>
        public static string BossResourcePath(int layer) => HasSlot(layer) ? ResourcePath(layer) + "-boss" : null;

        // 1〜4 are painted by day and 6 by night, so each has one more picture for its other hour (battle-visual-v1 §2.4).
        // 5 knows no day and 7 neither day nor night: one picture each.
        private const int LastDaylitLayer = 4, DarkLayerWithADay = 6;

        /// <summary>What the name of <paramref name="layer"/>'s art ends in at an hour it has a picture of its own for; otherwise "".</summary>
        private static string HourOf(int layer, bool? night) =>
            night == true && layer <= LastDaylitLayer ? "-night" : night == false && layer == DarkLayerWithADay ? "-day" : "";

        /// <summary>
        /// The Resources paths of the art a fight is shown before, the one to take first: the boss's place comes before the
        /// hour, so a picture still to be painted never moves a boss out of its place. <paramref name="night"/> null is a
        /// fight with no hour. Empty for a layer without a slot.
        /// </summary>
        public static System.Collections.Generic.IReadOnlyList<string> BattlePaths(int layer, bool boss, bool? night)
        {
            var paths = new System.Collections.Generic.List<string>();
            if (!HasSlot(layer)) return paths;
            string hour = HourOf(layer, night);
            foreach (string place in boss ? new[] { BossResourcePath(layer), ResourcePath(layer) } : new[] { ResourcePath(layer) })
            {
                if (hour.Length > 0) paths.Add(place + hour);
                paths.Add(place);
            }
            return paths;
        }

        /// <summary>
        /// Whether the code-drawn far view (BackdropScenery) is drawn: only while the layer has no art. The art is one opaque
        /// picture of the far view and the ground, so drawing both would stack two far views.
        /// </summary>
        public static bool DrawsFarView(bool hasArt) => !hasArt;

        /// <summary>
        /// How much of a haze's light is kept over the art. The hazes were tuned to light flat gradients; at full strength they
        /// wash out a painting that already carries its own light and mist, so over art they only make that light breathe.
        /// </summary>
        public const float HazeOverArt = 0.4f;

        /// <summary>The hazes are daylight on layers 1〜4: over their night this little is left, or they would turn the dark milky.</summary>
        private const float HazeByNight = 0.1f;

        /// <summary>The share of each haze's opacity a battle draws (battle-visual-v1 §2.4).</summary>
        public static float HazeShare(int layer, bool hasArt, bool? night) =>
            !hasArt ? 1f : night == true && layer <= LastDaylitLayer ? HazeByNight : HazeOverArt;

        // The ground of the battle, from the horizon (At 0) to the bottom of the stage (At 1), as the share of the ground token.
        // The plain earth is the design system's (field.css:9). Over art it opens at the horizon so the painted ground shows
        // under the feet, and is as dark as the plain earth where the hand and the panels stand.
        private static readonly EarthStop[] PlainEarth = { new EarthStop(0f, 0.80f), new EarthStop(1f, 0.92f) };
        private static readonly EarthStop[] ArtEarth =
        {
            new EarthStop(0f, 0.12f), new EarthStop(0.16f, 0.40f), new EarthStop(0.42f, 0.78f), new EarthStop(1f, 0.92f),
        };

        // The figures of layers 5 and 7 stand in a lake that mirrors the sky, so the water has to show under the feet too.
        private static readonly int[] LakeLayers = { 5, 7 };
        private static readonly EarthStop[] LakeEarth =
        {
            new EarthStop(0f, 0f), new EarthStop(0.30f, 0.18f), new EarthStop(0.52f, 0.60f), new EarthStop(1f, 0.92f),
        };

        /// <summary>How dark the battle's earth is from the horizon down, top → bottom.</summary>
        public static System.Collections.Generic.IReadOnlyList<EarthStop> Earth(int layer, bool hasArt) =>
            !hasArt ? PlainEarth : System.Array.IndexOf(LakeLayers, layer) >= 0 ? LakeEarth : ArtEarth;

        /// <summary>
        /// The crop that fills a <paramref name="boxW"/> × <paramref name="boxH"/> box with an
        /// <paramref name="artW"/> × <paramref name="artH"/> picture without stretching it (CSS object-fit: cover, centred):
        /// a picture wider than the box loses its sides, a taller one its top and bottom. A 1920×1080 picture fills the
        /// stage whole; the exploration's sky strip shows its middle band. A size that is not positive shows the whole picture.
        /// </summary>
        public static ArtCrop Cover(float artW, float artH, float boxW, float boxH)
        {
            if (!(artW > 0f) || !(artH > 0f) || !(boxW > 0f) || !(boxH > 0f)) return ArtCrop.Whole;
            float art = artW / artH;
            float box = boxW / boxH;
            if (art > box)
            {
                float w = box / art;
                return new ArtCrop((1f - w) / 2f, 0f, w, 1f);
            }
            if (art < box)
            {
                float h = art / box;
                return new ArtCrop(0f, (1f - h) / 2f, 1f, h);
            }
            return ArtCrop.Whole;
        }
    }
}
