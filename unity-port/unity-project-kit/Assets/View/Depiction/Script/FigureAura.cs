// The haze and the lights round a painted figure (#772): what drifts from its mouth or its antlers, the glow of its buds,
// the fireflies about it. Pure C#: the View asks for the soft dots of a moment and draws them over the picture.
//
// Points and sizes are in px of the standing picture, as FigureSway's are, and one loop is the figure's sway loop, in which
// every dot makes whole turns, so nothing jumps where the loop closes. The dots are worked out, not random: `Pick` gives the
// same fraction for the same number.
//
// Values: the approved samples' motion.json and drawing code (shadow_hound/sample.html put(), oojika/deer.html points()).
using System;
using System.Collections.Generic;

namespace Depiction
{
    public readonly struct AuraColor
    {
        public readonly byte R, G, B;
        public AuraColor(byte r, byte g, byte b) { R = r; G = g; B = b; }
    }

    /// <summary>One soft dot: its middle and size in picture px, its turn in radians.</summary>
    public readonly struct AuraDot
    {
        public readonly float X, Y, W, H, Turn, Alpha;
        public readonly AuraColor Color;
        /// <summary>The shape: 0 .. FigureAura.Wisps − 1 a torn wisp, FigureAura.Light a point of light, FigureAura.Glow a round fade.</summary>
        public readonly int Shape;

        public AuraDot(float x, float y, float w, float h, float turn, float alpha, AuraColor color, int shape)
        {
            X = x;
            Y = y;
            W = w;
            H = h;
            Turn = turn;
            Alpha = alpha;
            Color = color;
            Shape = shape;
        }
    }

    /// <summary>Wisps, or points of light, that leave one place, grow, and thin out.</summary>
    public sealed class AuraHaze
    {
        public SwayPoint At;
        /// <summary>At moves with the painted body (a mouth); else it stays on the ground.</summary>
        public bool Rides = true;
        public int Count;
        /// <summary>How often one wisp comes out in a loop.</summary>
        public int Turns = 1;
        /// <summary>How far a wisp goes in its life, fast at first; Rise bends the way late (up is negative), Sway sideways.</summary>
        public SwayPoint Drift;
        public float Rise, Sway;
        /// <summary>How far apart the wisps come out, across and down.</summary>
        public float Spread, Tall;
        /// <summary>Drawn behind the body.</summary>
        public bool Behind;
        /// <summary>Points of light that twinkle, not wisps. Their size is the halo's, as wide as the sample's.</summary>
        public bool Lit;
        public float SizeFrom, SizeTo;
        /// <summary>The height of a wisp as a share of its width. A flat one does not turn.</summary>
        public float Flat = 1f;
        public float Alpha;
        public AuraColor[] Colors;
    }

    /// <summary>A round fade that stays in one place: a light inside the body, or the shadow under a body that floats.</summary>
    public sealed class AuraGlow
    {
        public SwayPoint At;
        /// <summary>At moves with the painted body; a shadow does not.</summary>
        public bool Rides = true;
        public bool Behind;
        public float Radius;
        /// <summary>The height of the fade as a share of its width.</summary>
        public float Flat = 1f;
        /// <summary>At its brightest, and the share of that it loses at its darkest, Turns times a loop.</summary>
        public float Alpha, Depth;
        public int Turns = 1;
        public AuraColor Color;
    }

    /// <summary>Points of light that come out of the buds and rise, and others that wander over Field; the buds glow in turn.</summary>
    public sealed class AuraLights
    {
        public SwayPoint[] Buds;
        public int Count;
        /// <summary>Where the wandering ones fly: left, top, right, bottom.</summary>
        public float Left, Top, Right, Bottom;
        /// <summary>Picture px per px of the 1920 × 1080 sample the flights were written on.</summary>
        public float Scale;
        public AuraColor Color, Rare, Bud;
        /// <summary>The size of the flying ones against the sample's.</summary>
        public float Bright = 1f;
    }

    public sealed class AuraSpec
    {
        public AuraHaze[] Haze = Array.Empty<AuraHaze>();
        public AuraGlow[] Glows = Array.Empty<AuraGlow>();
        public AuraLights Lights;
    }

    public static class FigureAura
    {
        /// <summary>The number of wisp shapes, the shape numbers of a point of light and a round fade after them, and how many there are with ActFxKind's.</summary>
        public const int Wisps = 4, Light = 4, Glow = 5, Shapes = 16;

        /// <summary>A light's picture is this many times as wide as its bright core's radius.</summary>
        public const float LightSpan = 16f;

        private static readonly AuraColor[] Miasma = { new AuraColor(120, 72, 176), new AuraColor(64, 40, 104), new AuraColor(158, 116, 210) };
        private static readonly AuraColor[] Mist = { new AuraColor(158, 194, 173) };

        private static readonly AuraColor[] Fireflies = { new AuraColor(196, 236, 120), new AuraColor(170, 222, 140) };
        private static readonly AuraColor Shade = new AuraColor(8, 9, 12);

        private static readonly Dictionary<string, AuraSpec> ByArtId = new Dictionary<string, AuraSpec>(StringComparer.Ordinal)
        {
            // 瘴牙の走竜: the miasma that hangs from its jaws, and what stays between the teeth
            ["shadow_hound"] = new AuraSpec
            {
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(84f, 372f), Count = 16, Turns = 2, Drift = new SwayPoint(-105f, 120f), Rise = -60f, Sway = 26f,
                        SizeFrom = 30f, SizeTo = 150f, Alpha = 0.62f, Colors = Miasma,
                    },
                    new AuraHaze
                    {
                        At = new SwayPoint(104f, 366f), Count = 6, Turns = 4, Drift = new SwayPoint(-24f, 26f), Rise = -10f, Sway = 8f, Spread = 50f,
                        SizeFrom = 18f, SizeTo = 46f, Alpha = 0.6f, Colors = Miasma,
                    },
                },
            },
            // 瘴角の芽鹿: the miasma that rises from its antlers' lit tip, and what stays between the branches
            ["sprout_stag"] = new AuraSpec
            {
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(220f, 22f), Count = 12, Turns = 2, Drift = new SwayPoint(70f, -120f), Rise = -40f, Sway = 22f,
                        SizeFrom = 16f, SizeTo = 90f, Alpha = 0.5f, Colors = Miasma,
                    },
                    new AuraHaze
                    {
                        At = new SwayPoint(183f, 81f), Count = 6, Turns = 3, Drift = new SwayPoint(26f, -40f), Rise = -14f, Sway = 10f, Spread = 60f,
                        SizeFrom = 12f, SizeTo = 40f, Alpha = 0.5f, Colors = Miasma,
                    },
                },
            },
            // 落ち角の芽: the shadow under its spread roots, the light in the bud, what spills from its mouth, the miasma behind its roots
            ["sprout_stag_bud"] = new AuraSpec
            {
                Glows = new[]
                {
                    new AuraGlow { At = new SwayPoint(320f, 772f), Rides = false, Behind = true, Radius = 330f, Flat = 0.15f, Alpha = 0.6f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(320f, 760f), Rides = false, Behind = true, Radius = 170f, Flat = 0.15f, Alpha = 0.5f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(318f, 140f), Radius = 120f, Alpha = 0.34f, Depth = 0.7f, Turns = 2, Color = new AuraColor(150, 205, 84) },
                },
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(318f, 60f), Lit = true, Count = 10, Drift = new SwayPoint(-20f, -110f), Rise = -40f, Sway = 30f, Spread = 90f, Tall = 60f,
                        SizeFrom = 34f, SizeTo = 46f, Alpha = 0.95f, Colors = new[] { new AuraColor(190, 232, 120) },
                    },
                    new AuraHaze
                    {
                        At = new SwayPoint(320f, 770f), Rides = false, Behind = true, Count = 10, Drift = new SwayPoint(0f, -40f), Rise = -20f, Sway = 30f, Spread = 420f,
                        SizeFrom = 60f, SizeTo = 150f, Alpha = 0.2f, Colors = Miasma,
                    },
                },
            },
            // 散り葉の芽: it floats, so it has a shadow on the ground; the light deep in the whirl, and the stag's fireflies round it
            ["vine_crown_stag_sprout"] = new AuraSpec
            {
                Glows = new[]
                {
                    new AuraGlow { At = new SwayPoint(356f, 910f), Rides = false, Behind = true, Radius = 300f, Flat = 0.15f, Alpha = 0.5f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(356f, 910f), Rides = false, Behind = true, Radius = 150f, Flat = 0.15f, Alpha = 0.35f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(354f, 372f), Radius = 230f, Alpha = 0.52f, Depth = 0.55f, Turns = 2, Color = new AuraColor(172, 222, 100) },
                    new AuraGlow { At = new SwayPoint(354f, 372f), Radius = 70f, Alpha = 0.55f, Depth = 0.5f, Turns = 2, Color = new AuraColor(226, 246, 170) },
                },
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(356f, 400f), Lit = true, Count = 34, Drift = new SwayPoint(0f, -90f), Rise = -50f, Sway = 40f, Spread = 900f, Tall = 640f,
                        SizeFrom = 30f, SizeTo = 44f, Alpha = 0.95f, Colors = Fireflies,
                    },
                    new AuraHaze
                    {
                        At = new SwayPoint(354f, 372f), Lit = true, Count = 12, Turns = 2, Drift = new SwayPoint(-70f, -60f), Rise = -90f, Sway = 50f, Spread = 120f, Tall = 120f,
                        SizeFrom = 22f, SizeTo = 32f, Alpha = 0.95f, Colors = Fireflies,
                    },
                },
            },
            // 茸の小人: the light round its eyes, the haze and the spores that fall from under its cap
            ["mushroom_folk"] = new AuraSpec
            {
                Glows = new[]
                {
                    new AuraGlow { At = new SwayPoint(480f, 818f), Rides = false, Behind = true, Radius = 370f, Flat = 0.15f, Alpha = 0.6f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(470f, 815f), Rides = false, Behind = true, Radius = 190f, Flat = 0.15f, Alpha = 0.5f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(220f, 828f), Rides = false, Behind = true, Radius = 60f, Flat = 0.15f, Alpha = 0.5f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(364f, 317f), Radius = 30f, Alpha = 0.34f, Depth = 0.6f, Turns = 2, Color = new AuraColor(110, 220, 196) },
                    new AuraGlow { At = new SwayPoint(422f, 309f), Radius = 40f, Alpha = 0.38f, Depth = 0.6f, Turns = 2, Color = new AuraColor(110, 220, 196) },
                },
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(450f, 390f), Count = 10, Drift = new SwayPoint(-60f, 110f), Rise = 30f, Sway = 34f, Spread = 420f,
                        SizeFrom = 50f, SizeTo = 130f, Alpha = 0.3f, Colors = new[] { new AuraColor(52, 108, 104), new AuraColor(70, 70, 120) },
                    },
                    new AuraHaze
                    {
                        At = new SwayPoint(460f, 380f), Lit = true, Count = 26, Drift = new SwayPoint(-50f, 210f), Rise = 60f, Sway = 46f, Spread = 540f, Tall = 40f,
                        SizeFrom = 26f, SizeTo = 36f, Alpha = 0.9f, Colors = new[] { new AuraColor(150, 236, 212), new AuraColor(190, 226, 190) },
                    },
                },
            },
            // 森のスライム: the three lit seeds in its body, the mist round its skirt, small lights that leave its crown
            ["forest_slime"] = new AuraSpec
            {
                Glows = new[]
                {
                    new AuraGlow { At = new SwayPoint(441f, 806f), Rides = false, Behind = true, Radius = 470f, Flat = 0.15f, Alpha = 0.62f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(451f, 801f), Rides = false, Behind = true, Radius = 300f, Flat = 0.15f, Alpha = 0.5f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(344f, 526f), Radius = 78f, Alpha = 0.3f, Depth = 0.65f, Turns = 2, Color = new AuraColor(110, 220, 130) },
                    new AuraGlow { At = new SwayPoint(538f, 471f), Radius = 78f, Alpha = 0.3f, Depth = 0.65f, Turns = 2, Color = new AuraColor(110, 220, 130) },
                    new AuraGlow { At = new SwayPoint(476f, 618f), Radius = 86f, Alpha = 0.3f, Depth = 0.65f, Turns = 2, Color = new AuraColor(110, 220, 130) },
                    new AuraGlow { At = new SwayPoint(451f, 531f), Radius = 230f, Alpha = 0.16f, Depth = 0.5f, Turns = 1, Color = new AuraColor(70, 170, 120) },
                },
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(441f, 826f), Rides = false, Behind = true, Count = 12, Drift = new SwayPoint(-60f, -20f), Rise = -20f, Sway = 40f, Spread = 860f,
                        SizeFrom = 70f, SizeTo = 170f, Alpha = 0.34f, Colors = new[] { new AuraColor(58, 92, 92), new AuraColor(44, 66, 78) },
                    },
                    new AuraHaze
                    {
                        At = new SwayPoint(461f, 336f), Lit = true, Count = 9, Drift = new SwayPoint(0f, -130f), Rise = -70f, Sway = 28f, Spread = 440f, Tall = 200f,
                        SizeFrom = 22f, SizeTo = 30f, Alpha = 0.75f, Colors = new[] { new AuraColor(120, 220, 150) },
                    },
                },
            },
            // 捕り花: pollen that spills from the flower, and the sweet haze under it that draws things in
            ["snare_bloom"] = new AuraSpec
            {
                Glows = new[]
                {
                    new AuraGlow { At = new SwayPoint(740f, 960f), Rides = false, Behind = true, Radius = 430f, Flat = 0.15f, Alpha = 0.6f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(740f, 950f), Rides = false, Behind = true, Radius = 220f, Flat = 0.15f, Alpha = 0.5f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(420f, 1035f), Rides = false, Behind = true, Radius = 170f, Flat = 0.15f, Alpha = 0.4f, Color = Shade },
                },
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(600f, 250f), Lit = true, Count = 18, Drift = new SwayPoint(-90f, 240f), Rise = 60f, Sway = 50f, Spread = 300f, Tall = 60f,
                        SizeFrom = 24f, SizeTo = 34f, Alpha = 0.8f, Colors = new[] { new AuraColor(214, 150, 226), new AuraColor(176, 200, 190) },
                    },
                    new AuraHaze
                    {
                        At = new SwayPoint(520f, 420f), Count = 7, Drift = new SwayPoint(-120f, 120f), Rise = 20f, Sway = 40f, Spread = 320f,
                        SizeFrom = 60f, SizeTo = 150f, Alpha = 0.22f, Colors = new[] { new AuraColor(120, 60, 124), new AuraColor(70, 80, 110) },
                    },
                },
            },
            // 大きな蛾: the scales its wings shed, the haze of them behind it, the gleam of its eye. Its shadow lies on the floor, far under it
            ["great_moth"] = new AuraSpec
            {
                Glows = new[]
                {
                    new AuraGlow { At = new SwayPoint(560f, 1225f), Rides = false, Behind = true, Radius = 330f, Flat = 0.15f, Alpha = 0.55f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(560f, 1222f), Rides = false, Behind = true, Radius = 160f, Flat = 0.15f, Alpha = 0.4f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(394f, 680f), Radius = 34f, Alpha = 0.3f, Depth = 0.6f, Turns = 2, Color = new AuraColor(70, 190, 190) },
                },
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(640f, 640f), Lit = true, Count = 26, Turns = 2, Drift = new SwayPoint(60f, 330f), Rise = 80f, Sway = 50f, Spread = 820f, Tall = 160f,
                        SizeFrom = 22f, SizeTo = 32f, Alpha = 0.8f, Colors = new[] { new AuraColor(110, 214, 206), new AuraColor(130, 160, 210) },
                    },
                    new AuraHaze
                    {
                        At = new SwayPoint(660f, 700f), Behind = true, Count = 8, Drift = new SwayPoint(80f, 150f), Rise = 20f, Sway = 40f, Spread = 560f,
                        SizeFrom = 70f, SizeTo = 170f, Alpha = 0.26f, Colors = new[] { new AuraColor(40, 92, 104), new AuraColor(52, 58, 98) },
                    },
                },
            },
            // 枝の小鬼: only shadows. Nothing gleams inside the hood (Koudai-san, 2026-12-30)
            ["twig_imp"] = new AuraSpec
            {
                Glows = new[]
                {
                    new AuraGlow { At = new SwayPoint(270f, 1040f), Rides = false, Behind = true, Radius = 300f, Flat = 0.15f, Alpha = 0.6f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(270f, 1035f), Rides = false, Behind = true, Radius = 150f, Flat = 0.15f, Alpha = 0.5f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(600f, 1020f), Rides = false, Behind = true, Radius = 170f, Flat = 0.15f, Alpha = 0.4f, Color = Shade },
                },
            },
            ["twig_imp_b"] = new AuraSpec
            {
                Glows = new[]
                {
                    new AuraGlow { At = new SwayPoint(430f, 1070f), Rides = false, Behind = true, Radius = 230f, Flat = 0.15f, Alpha = 0.6f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(430f, 1068f), Rides = false, Behind = true, Radius = 110f, Flat = 0.15f, Alpha = 0.5f, Color = Shade },
                },
            },
            // はじけ種: the light in its cleft and the motes that spill from it. Its shadow lies on the floor, under it
            ["forest_pelter"] = new AuraSpec
            {
                Glows = new[]
                {
                    new AuraGlow { At = new SwayPoint(410f, 1235f), Rides = false, Behind = true, Radius = 300f, Flat = 0.15f, Alpha = 0.55f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(410f, 1232f), Rides = false, Behind = true, Radius = 150f, Flat = 0.15f, Alpha = 0.4f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(215f, 405f), Radius = 150f, Alpha = 0.34f, Depth = 0.7f, Turns = 2, Color = new AuraColor(70, 200, 170) },
                },
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(200f, 465f), Lit = true, Count = 10, Drift = new SwayPoint(-70f, 150f), Rise = 20f, Sway = 40f, Spread = 180f, Tall = 160f,
                        SizeFrom = 30f, SizeTo = 44f, Alpha = 0.75f, Colors = new[] { new AuraColor(120, 214, 180), new AuraColor(150, 150, 210) },
                    },
                },
            },
            // 柳の巫: lit leaves that drift forward, to where its friends stand
            ["forest_piper"] = new AuraSpec
            {
                Glows = new[]
                {
                    new AuraGlow { At = new SwayPoint(749f, 1073f), Rides = false, Behind = true, Radius = 250f, Flat = 0.15f, Alpha = 0.6f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(749f, 1068f), Rides = false, Behind = true, Radius = 130f, Flat = 0.15f, Alpha = 0.5f, Color = Shade },
                },
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(349f, 528f), Lit = true, Count = 16, Drift = new SwayPoint(-150f, -60f), Rise = 60f, Sway = 60f, Spread = 620f, Tall = 420f,
                        SizeFrom = 24f, SizeTo = 36f, Alpha = 0.75f, Colors = new[] { new AuraColor(168, 220, 140), new AuraColor(120, 210, 180) },
                    },
                },
            },
            // 蔓冠の大鹿: mist off the antlers and low over the hooves, lit buds, fireflies (「多め」, no butterflies: Koudai-san, 2026-12-29).
            // The sample drew the mist in a shader; these wisps stand in for it.
            ["vine_crown_stag"] = new AuraSpec
            {
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(540f, 370f), Count = 10, Turns = 2, Drift = new SwayPoint(70f, 330f), Sway = 24f, Spread = 150f,
                        SizeFrom = 80f, SizeTo = 220f, Alpha = 0.3f, Colors = Mist,
                    },
                    new AuraHaze
                    {
                        At = new SwayPoint(1000f, 1470f), Rides = false, Count = 18, Turns = 1, Drift = new SwayPoint(-160f, 0f), Rise = -30f, Sway = 30f, Spread = 1300f,
                        SizeFrom = 560f, SizeTo = 800f, Flat = 0.34f, Alpha = 0.2f, Colors = Mist,
                    },
                },
                Lights = new AuraLights
                {
                    Buds = new[]
                    {
                        new SwayPoint(614f, 698f), new SwayPoint(766f, 737f), new SwayPoint(940f, 774f), new SwayPoint(1098f, 949f), new SwayPoint(1282f, 1142f),
                        new SwayPoint(508f, 667f), new SwayPoint(466f, 632f), new SwayPoint(528f, 599f), new SwayPoint(505f, 524f), new SwayPoint(743f, 802f),
                    },
                    // Nearly twice the sample's fireflies and larger (Koudai-san, 2026-12-31)
                    Count = 120, Bright = 1.3f, Left = -63f, Top = 259f, Right = 1625f, Bottom = 1428f, Scale = 2.1645f,
                    Color = new AuraColor(200, 245, 120), Rare = new AuraColor(140, 240, 212), Bud = new AuraColor(176, 230, 128),
                },
            },
            // 大黒蛇: the light in the crystals along its neck, the miasma that hangs about them, and what leaks from its mouth
            ["miasma_priest"] = new AuraSpec
            {
                Glows = new[]
                {
                    new AuraGlow { At = new SwayPoint(600f, 90f), Radius = 62f, Flat = 1.15f, Alpha = 0.34f, Depth = 0.55f, Turns = 3, Color = new AuraColor(160, 96, 255) },
                    new AuraGlow { At = new SwayPoint(570f, 175f), Radius = 59f, Flat = 1.15f, Alpha = 0.34f, Depth = 0.55f, Turns = 3, Color = new AuraColor(160, 96, 255) },
                    new AuraGlow { At = new SwayPoint(545f, 270f), Radius = 56f, Flat = 1.15f, Alpha = 0.34f, Depth = 0.55f, Turns = 3, Color = new AuraColor(160, 96, 255) },
                    new AuraGlow { At = new SwayPoint(530f, 362f), Radius = 53f, Flat = 1.15f, Alpha = 0.34f, Depth = 0.55f, Turns = 3, Color = new AuraColor(160, 96, 255) },
                    new AuraGlow { At = new SwayPoint(512f, 428f), Radius = 50f, Flat = 1.15f, Alpha = 0.34f, Depth = 0.55f, Turns = 3, Color = new AuraColor(160, 96, 255) },
                    new AuraGlow { At = new SwayPoint(484f, 482f), Radius = 47f, Flat = 1.15f, Alpha = 0.34f, Depth = 0.55f, Turns = 3, Color = new AuraColor(160, 96, 255) },
                    new AuraGlow { At = new SwayPoint(452f, 534f), Radius = 44f, Flat = 1.15f, Alpha = 0.34f, Depth = 0.55f, Turns = 3, Color = new AuraColor(160, 96, 255) },
                    new AuraGlow { At = new SwayPoint(386f, 575f), Radius = 41f, Flat = 1.15f, Alpha = 0.34f, Depth = 0.55f, Turns = 3, Color = new AuraColor(160, 96, 255) },
                },
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(545f, 270f), Count = 12, Turns = 2, Drift = new SwayPoint(-120f, -40f), Rise = 190f, Sway = 30f, Spread = 130f, Tall = 360f,
                        SizeFrom = 60f, SizeTo = 210f, Alpha = 0.3f, Colors = new[] { new AuraColor(74, 44, 120), new AuraColor(51, 32, 79), new AuraColor(107, 70, 160) },
                    },
                    new AuraHaze
                    {
                        At = new SwayPoint(150f, 815f), Count = 7, Turns = 3, Drift = new SwayPoint(-90f, 0f), Rise = 70f, Sway = 16f, Spread = 20f, Tall = 0f,
                        SizeFrom = 20f, SizeTo = 100f, Alpha = 0.34f, Colors = new[] { new AuraColor(74, 44, 120), new AuraColor(51, 32, 79), new AuraColor(107, 70, 160) },
                    },
                },
            },
            // Layer 2, written by enemies/layer2-acts/src/gen_cs.py
            ["rust_blade_wraith"] = new AuraSpec
            {
                Glows = new[]
                {
                    new AuraGlow { At = new SwayPoint(562f, 1166f), Rides = false, Behind = true, Radius = 330f, Flat = 0.15f, Alpha = 0.55f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(562f, 1166f), Rides = false, Behind = true, Radius = 165f, Flat = 0.15f, Alpha = 0.4f, Color = Shade },
                },
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(812f, 1076f), Behind = true, Count = 12, Turns = 2, Drift = new SwayPoint(150f, -30f), Rise = -50f, Sway = 20f, Spread = 60f, Tall = 40f,
                        SizeFrom = 40f, SizeTo = 130f, Alpha = 0.5f, Colors = new[] { new AuraColor(107, 74, 156), new AuraColor(60, 42, 96), new AuraColor(138, 104, 192) },
                    },
                },
            },
            ["stone_palm"] = new AuraSpec
            {
                Glows = new[]
                {
                    new AuraGlow { At = new SwayPoint(291f, 1092f), Rides = false, Behind = true, Radius = 250f, Flat = 0.15f, Alpha = 0.55f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(291f, 1092f), Rides = false, Behind = true, Radius = 125f, Flat = 0.15f, Alpha = 0.4f, Color = Shade },
                },
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(431f, 250f), Behind = false, Count = 9, Turns = 2, Drift = new SwayPoint(10f, -60f), Rise = -60f, Sway = 20f, Spread = 160f, Tall = 10f,
                        SizeFrom = 20f, SizeTo = 80f, Alpha = 0.5f, Colors = new[] { new AuraColor(107, 74, 156), new AuraColor(60, 42, 96), new AuraColor(138, 104, 192) },
                    },
                },
            },
            ["censer_smoke"] = new AuraSpec
            {
                Glows = new[]
                {
                    new AuraGlow { At = new SwayPoint(521f, 1062f), Rides = false, Behind = true, Radius = 240f, Flat = 0.15f, Alpha = 0.55f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(521f, 1062f), Rides = false, Behind = true, Radius = 120f, Flat = 0.15f, Alpha = 0.4f, Color = Shade },
                },
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(201f, 236f), Behind = true, Count = 14, Turns = 2, Drift = new SwayPoint(-240f, -40f), Rise = -60f, Sway = 20f, Spread = 160f, Tall = 220f,
                        SizeFrom = 70f, SizeTo = 190f, Alpha = 0.45f, Colors = new[] { new AuraColor(91, 70, 144), new AuraColor(58, 48, 96), new AuraColor(122, 98, 180) },
                    },
                    new AuraHaze
                    {
                        At = new SwayPoint(521f, 741f), Behind = false, Count = 8, Turns = 2, Drift = new SwayPoint(0f, -130f), Rise = -30f, Sway = 20f, Spread = 30f, Tall = 10f,
                        SizeFrom = 16f, SizeTo = 60f, Alpha = 0.5f, Colors = new[] { new AuraColor(122, 98, 180), new AuraColor(91, 70, 144) },
                    },
                },
            },
            ["shade_child"] = new AuraSpec
            {
                Glows = new[]
                {
                    new AuraGlow { At = new SwayPoint(429f, 1098f), Rides = false, Behind = true, Radius = 330f, Flat = 0.15f, Alpha = 0.55f, Color = Shade },
                    new AuraGlow { At = new SwayPoint(429f, 1098f), Rides = false, Behind = true, Radius = 165f, Flat = 0.15f, Alpha = 0.4f, Color = Shade },
                },
                Haze = new[]
                {
                    new AuraHaze
                    {
                        At = new SwayPoint(649f, 1031f), Behind = true, Count = 12, Turns = 2, Drift = new SwayPoint(150f, -60f), Rise = -80f, Sway = 20f, Spread = 60f, Tall = 40f,
                        SizeFrom = 40f, SizeTo = 120f, Alpha = 0.5f, Colors = new[] { new AuraColor(107, 74, 156), new AuraColor(60, 42, 96), new AuraColor(138, 104, 192) },
                    },
                },
            },
            // Layer 2 ends
        };

        /// <summary>Every art id with haze or lights, and its values.</summary>
        public static IReadOnlyDictionary<string, AuraSpec> All => ByArtId;

        public static AuraSpec Of(string artId) =>
            !string.IsNullOrEmpty(artId) && ByArtId.TryGetValue(artId, out AuraSpec spec) ? spec : null;

        /// <summary>The same with red lights: the boss that comes when the layer's time is up (battle-visual-v1.md §4.16).</summary>
        public static AuraSpec Raging(string artId)
        {
            AuraSpec plain = Of(artId);
            AuraLights z = plain?.Lights;
            if (z == null) return plain;
            return new AuraSpec
            {
                Haze = plain.Haze, Glows = plain.Glows,
                Lights = new AuraLights
                {
                    Buds = z.Buds, Count = z.Count, Left = z.Left, Top = z.Top, Right = z.Right, Bottom = z.Bottom, Scale = z.Scale, Bright = z.Bright,
                    Color = new AuraColor(255, 96, 64), Rare = new AuraColor(255, 168, 84), Bud = new AuraColor(255, 72, 52),
                },
            };
        }

        /// <summary>
        /// The dots of a moment, `turn` 0..1 through the loop. `moved` says where a painted point lies now. `behind` takes what
        /// lies or flies behind the body, `front` everything else; both are cleared first. `ground` says where a point of the floor
        /// lies in the picture while the whole body is off it: a shadow does not jump with what throws it.
        /// </summary>
        public static void Fill(AuraSpec spec, float turn, Func<SwayPoint, SwayPoint> moved, List<AuraDot> behind, List<AuraDot> front, Func<SwayPoint, SwayPoint> ground = null)
        {
            behind.Clear();
            front.Clear();
            foreach (AuraGlow glow in spec.Glows) Shine(glow, turn, glow.Rides ? moved(glow.At) : ground != null ? ground(glow.At) : glow.At, glow.Behind ? behind : front);
            foreach (AuraHaze haze in spec.Haze) Drift(haze, turn, haze.Rides ? moved(haze.At) : haze.At, haze.Behind ? behind : front);
            if (spec.Lights != null) Fly(spec.Lights, turn, moved, behind, front);
        }

        private static void Shine(AuraGlow z, float turn, SwayPoint at, List<AuraDot> into)
        {
            double dim = z.Depth * (0.5 - 0.5 * Math.Sin(2.0 * Math.PI * z.Turns * turn));
            into.Add(new AuraDot(at.X, at.Y, 2f * z.Radius, 2f * z.Radius * z.Flat, 0f, (float)(z.Alpha * (1.0 - dim)), z.Color, Glow));
        }

        private static void Drift(AuraHaze z, float turn, SwayPoint at, List<AuraDot> into)
        {
            for (int i = 0; i < z.Count; i++)
            {
                double u = (turn * z.Turns + (double)i / z.Count) % 1.0, gone = u * (2.0 - u);
                double alpha = Math.Min(1.0, u * 5.0) * Math.Pow(1.0 - u, 1.3) * z.Alpha * (0.7 + 0.3 * Pick(i + 9));
                double x = at.X + z.Drift.X * gone + z.Sway * Math.Sin(u * 6.0 + Pick(i) * 2.0 * Math.PI) * u + z.Spread * (Pick(i + 3) - 0.5);
                double y = at.Y + z.Drift.Y * gone + z.Rise * u * u + z.Tall * (Pick(i + 13) - 0.5);
                double size = (z.SizeFrom + (z.SizeTo - z.SizeFrom) * gone) * (0.8 + 0.4 * Pick(i + 5));
                if (z.Lit)
                {
                    // The sample's point has its core in the inner eighth of its picture, Light's in a sixteenth.
                    alpha *= 0.75 + 0.25 * Math.Sin(u * 18.0 + i * 2.0);
                    into.Add(new AuraDot((float)x, (float)y, (float)(2.0 * size), (float)(2.0 * size), 0f, (float)alpha, z.Colors[i % z.Colors.Length], Light));
                    continue;
                }
                double spin = z.Flat < 1f ? 0.0 : (Pick(i + 7) - 0.5) * 2.0 + u * 1.4 * (i % 2 == 1 ? 1 : -1);
                into.Add(new AuraDot((float)x, (float)y, (float)size, (float)(size * z.Flat), (float)spin, (float)alpha, z.Colors[i % z.Colors.Length], i % Wisps));
            }
        }

        private static void Fly(AuraLights z, float turn, Func<SwayPoint, SwayPoint> moved, List<AuraDot> behind, List<AuraDot> front)
        {
            double w = 2.0 * Math.PI * turn, k = z.Scale, whole = 2.0 * Math.PI;
            foreach (SwayPoint bud in z.Buds)
            {
                SwayPoint p = moved(bud);
                float size = (float)(56.0 * k);
                front.Add(new AuraDot(p.X, p.Y, size, size, 0f, (float)(0.6 + 0.4 * Math.Sin(3.0 * w + bud.X * 0.013 + bud.Y * 0.009)), z.Bud, Light));
            }
            for (int i = 0; i < z.Count; i++)
            {
                double R(int j) => Pick(i * 7 + j);
                double u = (turn * (1 + i % 2) + R(0)) % 1.0, x, y, a = 1.0;
                if (i % 3 != 0)
                {
                    SwayPoint b = z.Buds[(int)(R(1) * z.Buds.Length)];
                    x = b.X + k * ((R(5) - 0.5) * 150.0 + (30.0 + 60.0 * R(2)) * Math.Sin(w * (1 + i % 2) + R(3) * whole) + 70.0 * u * (R(4) - 0.4));
                    y = b.Y + k * (40.0 + (R(6) - 0.5) * 120.0 - (150.0 + 200.0 * R(6)) * u);
                    a = Math.Min(1.0, u * 6.0) * Math.Min(1.0, (1.0 - u) * 4.0);
                }
                else
                {
                    x = z.Left + (z.Right - z.Left) * R(2) + k * (38.0 * Math.Sin(w * 2.0 + R(3) * whole) + 22.0 * Math.Sin(w * 3.0 + R(5) * whole));
                    y = z.Top + (z.Bottom - z.Top) * R(4) + k * (30.0 * Math.Sin(w + R(5) * whole) + 16.0 * Math.Sin(w * 3.0 + R(6) * whole));
                }
                a *= 0.28 + 0.72 * Math.Pow(0.5 + 0.5 * Math.Sin(w * (3 + i % 3) + R(4) * whole), 1.4);
                bool far = i % 4 == 1;
                float size = (float)((2.1 + 2.2 * R(3) * R(3) + (far ? -0.4 : 0.0)) * LightSpan * k) * z.Bright;
                (far ? behind : front).Add(new AuraDot((float)x, (float)y, size, size, 0f, (float)a, i % 5 == 0 ? z.Rare : z.Color, Light));
            }
        }

        /// <summary>A fraction 0..1 that is the same for the same n.</summary>
        internal static double Pick(int n)
        {
            double x = Math.Sin(n * 127.1 + 3.7) * 43758.5453;
            return x - Math.Floor(x);
        }

        /// <summary>
        /// How dense shape `shape` is at (u, v), each −1..1 from its middle: a wisp is soft noise in a round fade, a light a small
        /// core in a faint halo, a glow one even fade. The View paints its texture from this.
        /// </summary>
        public static float Density(int shape, float u, float v)
        {
            double d = Math.Sqrt(u * u + v * v);
            if (shape == Light)
            {
                double r = d * LightSpan / 2.0;
                double l = 1.0 - FigureSway.Smooth(0.1f, 1f, (float)r) + Math.Exp(-r * r / 3.2) * 0.40 + Math.Exp(-r * r / 16.0) * 0.17;
                return (float)Math.Min(1.0, l * (1.0 - FigureSway.Smooth(5f, 8f, (float)r)));
            }
            if (shape > Glow) return ActFxShape.Density((ActFxKind)shape, u, v);
            if (shape == Glow) return d >= 1.0 ? 0f : (float)(d < 0.4 ? 1.0 - 1.45 * d : 0.42 * (1.0 - d) / 0.6);
            double i = (u + 1.0) * 48.0, j = (v + 1.0) * 48.0;
            double noise = Noise(i / 22.0 + 3.0, j / 30.0, shape) * 0.7 + Noise(i / 11.0, j / 17.0 + 7.0, shape) * 0.3;
            return (1f - FigureSway.Smooth(0.15f, 1f, (float)d)) * FigureSway.Smooth(0.3f, 0.72f, (float)noise);
        }

        private static double Noise(double u, double v, int k)
        {
            double i = Math.Floor(u), j = Math.Floor(v), e = u - i, f = v - j;
            double a = e * e * (3.0 - 2.0 * e), b = f * f * (3.0 - 2.0 * f);
            double At(double p, double q)
            {
                double x = Math.Sin(p * 127.1 + q * 311.7 + k * 74.7) * 43758.5453;
                return x - Math.Floor(x);
            }
            return (At(i, j) * (1.0 - a) + At(i + 1, j) * a) * (1.0 - b) + (At(i, j + 1) * (1.0 - a) + At(i + 1, j + 1) * a) * b;
        }
    }
}
