// The idle sway of a painted figure (#772): the one standing picture is laid on a grid and the grid's points move a
// little, so the enemy breathes and its tail and cloth swing without further pictures. Pure C#: the View asks for the
// points of a moment and draws them, and `dotnet test` holds the same numbers.
//
// Only an enemy whose moving parts are written in Specs sways; the others stand still. Points are in px of the picture
// as asset-intake.md §1.2 exports it: y down, the feet on the bottom row and centred, whatever its size. A new picture
// in the same pose keeps its spec; a picture in another pose needs its points read again.
//
// Nothing here assumes a standing human form: a spec names only the moves its body has. A slime takes Squash alone, a
// floating thing Hover, a beast a few limbs without a head nod.
//
// Every part is a sine of a whole number of turns per loop and moves a point by an amount that depends only on where
// the point is. So each point keeps one sine and one cosine coefficient per turn count, worked out once, and a frame
// costs a few multiplications per point.
//
// Those moves bend what they touch, which is right for cloth and wrong for a face or a claw. A Rigid part takes the
// place of the joint it hangs on and the tilt of the bone behind it, and moves as one piece with it, so its shape never changes.
using System;
using System.Collections.Generic;

namespace Depiction
{
    public readonly struct SwayPoint
    {
        public readonly float X, Y;
        public SwayPoint(float x, float y) { X = x; Y = y; }
    }

    /// <summary>A line through a part of the picture and how far from it the part reaches: whole within Inner, nothing past Outer.</summary>
    public sealed class SwayZone
    {
        public readonly SwayPoint[] Line;
        public readonly float Inner, Outer;

        public SwayZone(float inner, float outer, params SwayPoint[] line)
        {
            if (line == null || line.Length < 2) throw new ArgumentException("A zone needs a line of two points or more.", nameof(line));
            if (!(inner >= 0f) || !(outer > inner)) throw new ArgumentException("A zone needs 0 <= inner < outer.", nameof(outer));
            Line = line;
            Inner = inner;
            Outer = outer;
        }

        /// <summary>
        /// How much of (x, y) belongs to the zone (0..1), and how far along the line it lies (0..1). Along is a mean of the
        /// line's pieces that favours the near ones, so it has no jump inside a curl, where two far parts of the line meet.
        /// </summary>
        public float Weight(float x, float y, out float along)
        {
            float total = 0f;
            for (int i = 1; i < Line.Length; i++) total += Length(Line[i - 1], Line[i]);
            float best = float.MaxValue, passed = 0f;
            double sum = 0.0, weights = 0.0;
            for (int i = 1; i < Line.Length; i++)
            {
                SwayPoint a = Line[i - 1], b = Line[i];
                float len = Length(a, b), dx = b.X - a.X, dy = b.Y - a.Y;
                float k = len > 0f ? ((x - a.X) * dx + (y - a.Y) * dy) / (len * len) : 0f;
                k = Math.Max(0f, Math.Min(1f, k));
                float ex = x - a.X - k * dx, ey = y - a.Y - k * dy;
                float d = (float)Math.Sqrt(ex * ex + ey * ey);
                best = Math.Min(best, d);
                double near = 1.0 / (1.0 + (double)d * d * d * d);
                weights += near;
                sum += near * (passed + k * len);
                passed += len;
            }
            along = total > 0f ? (float)(sum / weights / total) : 0f;
            return _filled && Holds(x, y) ? 1f : 1f - FigureSway.Smooth(Inner, Outer, best);
        }

        /// <summary>A zone that is whole inside a closed outline (a head with its horns) and fades over `fade` px around it.</summary>
        public static SwayZone Inside(float fade, params SwayPoint[] outline)
        {
            if (outline == null || outline.Length < 3) throw new ArgumentException("An outline needs three points or more.", nameof(outline));
            var closed = new SwayPoint[outline.Length + 1];
            outline.CopyTo(closed, 0);
            closed[outline.Length] = outline[0];
            return new SwayZone(0f, fade, closed) { _filled = true };
        }

        private bool _filled;

        // An odd number of the outline's edges lies to the right of a point inside it.
        private bool Holds(float x, float y)
        {
            bool inside = false;
            for (int i = 1; i < Line.Length; i++)
            {
                SwayPoint a = Line[i - 1], b = Line[i];
                if (a.Y > y != b.Y > y && x < a.X + (b.X - a.X) * (y - a.Y) / (b.Y - a.Y)) inside = !inside;
            }
            return inside;
        }

        private static float Length(SwayPoint a, SwayPoint b)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }

    /// <summary>A part that swings about the first point of its line: a tail, an arm, a strip of cloth.</summary>
    public sealed class SwayLimb
    {
        public SwayZone Zone;
        /// <summary>The swing at the far end, in radians.</summary>
        public float Angle;
        /// <summary>Swings per loop.</summary>
        public int Turns = 2;
        /// <summary>How far behind the breath the part swings (radians), and how much further its far end trails.</summary>
        public float Lag, Whip;
        /// <summary>How the swing grows along the line: along^Power.</summary>
        public float Power = 1f;
        /// <summary>A Still zone holds this part too (a tail that lies beside a foot).</summary>
        public bool HeldByStill;
        /// <summary>The part rides on the chest, so the whole of it rises with the breath.</summary>
        public bool RidesBreath;
    }

    /// <summary>
    /// A part that keeps its painted shape: a head, a claw, a horn. It goes where Joint goes and tilts as the line from Bone
    /// to Joint tilts. The bend is left to what lies between the zone's Inner and Outer (the neck, the wrist).
    /// </summary>
    public sealed class SwayRigid
    {
        /// <summary>What lies within Inner keeps its shape whole.</summary>
        public SwayZone Zone;
        /// <summary>Where the part joins the body, and a point further back on the body (up the neck, the wrist or the wing).</summary>
        public SwayPoint Joint, Bone;
        /// <summary>How much of the bone's tilt the part takes: 1 = all, 0 = it only moves up, down and sideways.</summary>
        public float Tilt = 1f;
    }

    /// <summary>
    /// How much of a wave a point takes. Above: whole above one row, nothing below another. Outward: nothing left of a slanting
    /// edge, then growing with the square of the distance to its right, so what hangs behind the body swings more the further out it is.
    /// </summary>
    public sealed class SwayRamp
    {
        /// <summary>Outward grows until this many reaches from the edge.</summary>
        private const float MostOut = 1.1f;

        private readonly bool _outward;
        private readonly float _top, _base, _edgeTop, _edgeBase, _reach;

        private SwayRamp(bool outward, float top, float bottom, float edgeTop, float edgeBase, float reach)
        {
            if (!(bottom > top)) throw new ArgumentException("A ramp needs top < bottom.", nameof(bottom));
            if (outward && !(reach > 0f)) throw new ArgumentException("A ramp needs a reach.", nameof(reach));
            _outward = outward;
            _top = top;
            _base = bottom;
            _edgeTop = edgeTop;
            _edgeBase = edgeBase;
            _reach = reach;
        }

        public static SwayRamp Above(float whole, float nothing) => new SwayRamp(false, whole, nothing, 0f, 0f, 0f);

        /// <summary>The edge stands at x `edgeTop` down to row `top` and at `edgeBase` from row `bottom` on.</summary>
        public static SwayRamp Outward(float edgeTop, float edgeBase, float top, float bottom, float reach) =>
            new SwayRamp(true, top, bottom, edgeTop, edgeBase, reach);

        public float Weight(float x, float y)
        {
            float down = FigureSway.Smooth(_top, _base, y);
            if (!_outward) return 1f - down;
            float e = Math.Max(0f, Math.Min(MostOut, (x - _edgeTop - (_edgeBase - _edgeTop) * down) / _reach));
            return e * e;
        }
    }

    /// <summary>
    /// A move that runs through a part instead of swinging it about a joint (leaves in the air). With LagX and LagY 0 the part
    /// moves as one piece and keeps its shape wherever the ramp is whole (a head with wide antlers).
    /// </summary>
    public sealed class SwayWave
    {
        public SwayRamp Ramp;
        /// <summary>The move at the ramp's whole, in px.</summary>
        public float Dx, Dy;
        public int Turns = 1;
        /// <summary>How far behind the loop the wave is (radians): at x 0, y 0, and more per px across and down.</summary>
        public float Lag, LagX, LagY;
    }

    /// <summary>What moves on one enemy's standing picture.</summary>
    public sealed class SwaySpec
    {
        /// <summary>The size of the picture the points were read from (px). Any shape: wide, square or tall.</summary>
        public float ArtWidth = 640f, ArtHeight = 1536f;

        /// <summary>One loop of every part. A large, slow body takes longer than the standard.</summary>
        public float LoopSeconds = FigureSway.LoopSeconds;

        /// <summary>
        /// The most cells the grid has a side. A rigid part keeps its shape only as far as whole cells lie in it, so a
        /// picture with small claws needs more than the standard number.
        /// </summary>
        public int MaxCells = 64;

        /// <summary>The whole body is pressed down and spreads, about its feet: the share of its height it loses and of its width it gains.</summary>
        public float SquashDown, SquashOut;
        public int SquashTurns = 2;

        /// <summary>The whole body rises and sinks by this many px (a thing that floats).</summary>
        public float Hover;
        public int HoverTurns = 1;
        /// <summary>How far behind the loop it rises (radians): a body lifted by wings follows their beat.</summary>
        public float HoverLag;

        /// <summary>
        /// The whole body, whatever it holds with it, leans to and fro (radians) and draws itself up (a share of its height) about
        /// the row Ground, once and BreathTurns times a loop. Every cell takes the same slant and stretch, so none folds however
        /// far the body goes; a Rigid part only tilts. 0 = no Ground: a floating body has Hover, and one whose head has no Rigid
        /// part must not be slanted.
        /// </summary>
        public float Ground, Lean = 0.036f, Rise = 0.022f;

        /// <summary>The breath: what stands above BreathTop rises by BreathLift px, fading to nothing at Waist.</summary>
        public float BreathLift, BreathTop, Waist;
        public int BreathTurns = 2;
        /// <summary>What rises with the breath also widens by this share of its distance from x BreathMiddle; a soft body that stretches up narrows (negative).</summary>
        public float BreathOut, BreathMiddle;

        /// <summary>The chest widens by ChestSwell of its distance from Chest.X, over ChestReach px up and down.</summary>
        public SwayPoint Chest;
        public float ChestReach = 1f, ChestSwell;

        /// <summary>The head nods about Neck: whole above HeadTop, nothing below HeadBase.</summary>
        public SwayPoint Neck;
        public float HeadTop, HeadBase, HeadAngle, HeadLag;

        /// <summary>What the breath and the nod leave where it is (a weapon planted on the ground and the hand on it).</summary>
        public SwayZone[] Still = Array.Empty<SwayZone>();
        public SwayLimb[] Limbs = Array.Empty<SwayLimb>();
        public SwayWave[] Waves = Array.Empty<SwayWave>();
        /// <summary>The parts whose shape the moves above must not bend. A Still zone wins over them.</summary>
        public SwayRigid[] Rigid = Array.Empty<SwayRigid>();
    }

    public static class FigureSway
    {
        /// <summary>One loop of every part, unless the spec names its own.</summary>
        public const float LoopSeconds = 7.2f;

        /// <summary>
        /// How strong every sway is. The sample page's steps: 控えめ 0.6, 標準 1, 大きめ 1.6. Koudai-san asked for larger moves
        /// (2026-12-31). Past this the grid's cells begin to fold beside the narrow parts; Lean and Rise carry the rest.
        /// </summary>
        public const float Strength = 1.6f;

        /// <summary>Two enemies of the same kind breathe this far apart, so they do not move as one.</summary>
        public const float UnitOffsetSeconds = 1.7f;

        /// <summary>
        /// A grid for one spec: square cells whatever the picture's shape, the spec's MaxCells along its longer side.
        /// </summary>
        public static SwayGrid GridOf(SwaySpec spec)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            float cell = Math.Max(spec.ArtWidth, spec.ArtHeight) / spec.MaxCells;
            return new SwayGrid(spec, Math.Max(1, (int)Math.Ceiling(spec.ArtWidth / cell)), Math.Max(1, (int)Math.Ceiling(spec.ArtHeight / cell)));
        }

        private static readonly Dictionary<string, SwaySpec> ByArtId = new Dictionary<string, SwaySpec>(StringComparer.Ordinal)
        {
            // 錆槍の竜兵: the spear and the hand on it stand still, the free arm hangs from the shoulder
            ["polearm_warped"] = new SwaySpec
            {
                BreathLift = 5.6f, BreathTop = 679f, Waist = 969f,
                // Held back beside the other enemies (Koudai-san, 2026-12-31): what it does at rest is the spear's, in EnemyActs
                Ground = 1440f, Lean = 0.0108f, Rise = 0.0077f,
                Chest = new SwayPoint(330f, 739f), ChestReach = 110f, ChestSwell = 0.02f,
                Neck = new SwayPoint(340f, 679f), HeadTop = 559f, HeadBase = 689f, HeadAngle = 0.0186f, HeadLag = 0.9f,
                Still = new[]
                {
                    new SwayZone(60f, 103f, new SwayPoint(95f, 200f), new SwayPoint(95f, 660f)),
                    new SwayZone(33f, 150f, new SwayPoint(95f, 740f), new SwayPoint(95f, 1500f)),
                },
                Limbs = new[]
                {
                    // tail
                    new SwayLimb
                    {
                        Zone = new SwayZone(42f, 85f, new SwayPoint(455f, 1129f), new SwayPoint(480f, 1229f), new SwayPoint(520f, 1309f),
                            new SwayPoint(575f, 1354f), new SwayPoint(618f, 1314f), new SwayPoint(618f, 1259f), new SwayPoint(578f, 1231f)),
                        Angle = 0.071f, Whip = 2f, Power = 1.2f,
                    },
                    // free arm
                    new SwayLimb
                    {
                        Zone = new SwayZone(48f, 80f, new SwayPoint(445f, 719f), new SwayPoint(500f, 879f), new SwayPoint(470f, 1069f)),
                        Angle = 0.0136f, Lag = 0.5f, RidesBreath = true,
                    },
                    // the long strip of cloth, then the hems left and right of it
                    new SwayLimb
                    {
                        Zone = new SwayZone(42f, 64f, new SwayPoint(270f, 969f), new SwayPoint(270f, 1199f)),
                        Angle = 0.035f, Turns = 3, Whip = 2.2f, Power = 0.4f,
                    },
                    new SwayLimb
                    {
                        Zone = new SwayZone(15f, 37f, new SwayPoint(197f, 989f), new SwayPoint(197f, 1114f)),
                        Angle = 0.028f, Turns = 3, Lag = 1f,
                    },
                    new SwayLimb
                    {
                        Zone = new SwayZone(28f, 50f, new SwayPoint(378f, 939f), new SwayPoint(378f, 1079f)),
                        Angle = 0.025f, Turns = 3, Lag = 1f,
                    },
                },
                // the head from the snout to the horn tips; the neck bends for it
                Rigid = new[]
                {
                    new SwayRigid
                    {
                        Zone = new SwayZone(72f, 135f, new SwayPoint(235f, 565f), new SwayPoint(300f, 530f), new SwayPoint(375f, 455f)),
                        Joint = new SwayPoint(330f, 600f), Bone = new SwayPoint(345f, 680f),
                    },
                },
            },
            // 瘴牙の走竜: low on four legs that stand still; the neck carries the head up and down, the tail trails behind.
            // Values: the enemy's motion.json (its notes.md says how they are read)
            ["shadow_hound"] = new SwaySpec
            {
                ArtWidth = 1308f, ArtHeight = 630f, MaxCells = 96,
                Ground = 590f,
                BreathLift = 7f, BreathTop = 250f, Waist = 400f,
                Chest = new SwayPoint(700f, 200f), ChestReach = 150f, ChestSwell = 0.006f,
                // the near hind leg: the tail curls right beside its foot
                Still = new[] { new SwayZone(30f, 58f, new SwayPoint(1060f, 460f), new SwayPoint(1085f, 590f), new SwayPoint(1030f, 610f)) },
                Limbs = new[]
                {
                    // the neck, slowly and then a little faster over it
                    new SwayLimb { Zone = HoundNeck(), Angle = 0.05f, Turns = 1, Lag = 0.4f, Whip = 0.7f, Power = 1.3f },
                    new SwayLimb { Zone = HoundNeck(), Angle = 0.014f, Lag = 1.2f, Whip = 0.7f, Power = 1.3f },
                    // tail
                    new SwayLimb
                    {
                        Zone = new SwayZone(46f, 78f, new SwayPoint(975f, 300f), new SwayPoint(1090f, 380f), new SwayPoint(1200f, 470f),
                            new SwayPoint(1275f, 535f), new SwayPoint(1282f, 585f), new SwayPoint(1240f, 606f), new SwayPoint(1190f, 603f),
                            new SwayPoint(1164f, 575f), new SwayPoint(1195f, 545f)),
                        Angle = 0.044f, Whip = 2.4f, Power = 1.5f, HeldByStill = true,
                    },
                },
                // the head with its horns
                Rigid = new[]
                {
                    new SwayRigid
                    {
                        Zone = SwayZone.Inside(40f, new SwayPoint(50f, 385f), new SwayPoint(50f, 325f), new SwayPoint(110f, 285f),
                            new SwayPoint(190f, 240f), new SwayPoint(330f, 160f), new SwayPoint(400f, 160f), new SwayPoint(395f, 195f),
                            new SwayPoint(270f, 262f), new SwayPoint(226f, 300f), new SwayPoint(212f, 365f)),
                        Joint = new SwayPoint(212f, 318f), Bone = new SwayPoint(330f, 295f), Tilt = 0.6f,
                    },
                },
            },
            // 瘴角の芽鹿: three legs stand still, the raised one swings from the knee; the leaves on its back stir out of step.
            // Values: the enemy's motion.json, with softer edges and a smaller tail, leaf and foreleg, so that no cell folds over
            ["sprout_stag"] = new SwaySpec
            {
                ArtWidth = 719f, ArtHeight = 907f, MaxCells = 80, LoopSeconds = 7.6f,
                Ground = 855f,
                BreathLift = 6f, BreathTop = 360f, Waist = 560f,
                Chest = new SwayPoint(360f, 360f), ChestReach = 200f, ChestSwell = 0.006f,
                // the near hind leg: the tail hangs right beside its hock
                Still = new[] { new SwayZone(18f, 52f, new SwayPoint(572f, 640f), new SwayPoint(585f, 800f), new SwayPoint(570f, 890f)) },
                Limbs = new[]
                {
                    // the neck, slowly and then a little faster over it
                    new SwayLimb { Zone = FawnNeck(), Angle = 0.05f, Turns = 1, Lag = 0.4f, Whip = 0.5f, Power = 1.2f },
                    new SwayLimb { Zone = FawnNeck(), Angle = 0.016f, Turns = 3, Lag = 1.2f, Whip = 0.5f, Power = 1.2f },
                    // the stem on its back with the upright leaf, the leaf behind, the leaf under it
                    new SwayLimb
                    {
                        Zone = new SwayZone(110f, 150f, new SwayPoint(260f, 285f), new SwayPoint(304f, 161f), new SwayPoint(335f, 12f)),
                        Angle = 0.022f, Lag = 2f, Whip = 0.3f,
                    },
                    new SwayLimb
                    {
                        Zone = new SwayZone(44f, 130f, new SwayPoint(372f, 123f), new SwayPoint(465f, 121f), new SwayPoint(558f, 133f)),
                        Angle = 0.07f, Lag = 2.6f, Whip = 0.8f,
                    },
                    new SwayLimb
                    {
                        Zone = new SwayZone(34f, 54f, new SwayPoint(298f, 198f), new SwayPoint(341f, 229f), new SwayPoint(375f, 279f)),
                        Angle = 0.07f, Lag = 3.4f, Whip = 0.6f,
                    },
                    // tail
                    new SwayLimb
                    {
                        Zone = new SwayZone(30f, 90f, new SwayPoint(530f, 397f), new SwayPoint(564f, 477f), new SwayPoint(589f, 577f), new SwayPoint(620f, 663f)),
                        Angle = 0.041f, Whip = 1.6f, Power = 1.4f, HeldByStill = true,
                    },
                    // the raised foreleg, from the knee
                    new SwayLimb
                    {
                        Zone = new SwayZone(22f, 46f, new SwayPoint(124f, 549f), new SwayPoint(149f, 707f), new SwayPoint(138f, 815f)),
                        Angle = 0.032f, Turns = 1, Lag = 1.4f, Whip = 0.3f,
                    },
                },
                // the head with its antlers
                Rigid = new[]
                {
                    new SwayRigid
                    {
                        Zone = SwayZone.Inside(36f, new SwayPoint(0f, 285f), new SwayPoint(0f, 136f), new SwayPoint(16f, 87f), new SwayPoint(68f, 37f),
                            new SwayPoint(180f, 6f), new SwayPoint(231f, 6f), new SwayPoint(231f, 87f), new SwayPoint(192f, 124f),
                            new SwayPoint(183f, 149f), new SwayPoint(130f, 205f), new SwayPoint(87f, 270f)),
                        Joint = new SwayPoint(99f, 198f), Bone = new SwayPoint(130f, 267f), Tilt = 0.7f,
                    },
                },
            },
            // 落ち角の芽: the stem leans about its roots, which stand still, and the two outer petals open and close.
            // Values: the enemy's motion.json
            ["sprout_stag_bud"] = new SwaySpec
            {
                ArtWidth = 640f, ArtHeight = 834f, MaxCells = 80, LoopSeconds = 7f,
                Ground = 700f,
                BreathLift = 4f, BreathTop = 260f, Waist = 640f,
                Limbs = new[]
                {
                    // the stem, slowly and then a little faster over it
                    new SwayLimb { Zone = BudStem(), Angle = 0.055f, Turns = 1, Lag = 0.3f, Whip = 0.6f, Power = 1.4f },
                    new SwayLimb { Zone = BudStem(), Angle = 0.016f, Turns = 3, Lag = 1.4f, Whip = 0.8f, Power = 1.4f },
                    new SwayLimb
                    {
                        Zone = new SwayZone(24f, 52f, new SwayPoint(236f, 190f), new SwayPoint(226f, 120f), new SwayPoint(170f, 70f)),
                        Angle = 0.085f, Lag = 1.2f, Whip = 0.6f,
                    },
                    new SwayLimb
                    {
                        Zone = new SwayZone(24f, 52f, new SwayPoint(400f, 190f), new SwayPoint(416f, 130f), new SwayPoint(482f, 108f)),
                        Angle = -0.085f, Lag = 1.2f, Whip = 0.6f,
                    },
                },
            },
            // 散り葉の芽: the whole whirl floats up and down and leans; its leaf tips stir one after another, and the roots hang.
            // Values: the enemy's motion.json
            ["vine_crown_stag_sprout"] = new SwaySpec
            {
                ArtWidth = 714f, ArtHeight = 790f, MaxCells = 80, LoopSeconds = 8f,
                Hover = 20f,
                Limbs = new[]
                {
                    new SwayLimb
                    {
                        Zone = new SwayZone(420f, 900f, new SwayPoint(340f, 760f), new SwayPoint(345f, 640f), new SwayPoint(352f, 370f), new SwayPoint(352f, 0f)),
                        Angle = 0.035f, Turns = 1, Lag = 1.1f, Whip = 0.5f,
                    },
                    LeafTip(0, new SwayPoint(160f, 450f), new SwayPoint(225f, 608f)),
                    LeafTip(1, new SwayPoint(150f, 230f), new SwayPoint(60f, 455f)),
                    LeafTip(2, new SwayPoint(180f, 130f), new SwayPoint(55f, 240f)),
                    LeafTip(3, new SwayPoint(300f, 80f), new SwayPoint(170f, 70f)),
                    LeafTip(4, new SwayPoint(430f, 90f), new SwayPoint(333f, 8f)),
                    LeafTip(5, new SwayPoint(590f, 180f), new SwayPoint(523f, 28f)),
                    LeafTip(6, new SwayPoint(640f, 290f), new SwayPoint(665f, 160f)),
                    LeafTip(7, new SwayPoint(640f, 420f), new SwayPoint(707f, 262f)),
                    LeafTip(8, new SwayPoint(560f, 520f), new SwayPoint(665f, 472f)),
                    LeafTip(9, new SwayPoint(250f, 500f), new SwayPoint(315f, 590f)),
                    new SwayLimb
                    {
                        Zone = new SwayZone(44f, 110f, new SwayPoint(346f, 655f), new SwayPoint(342f, 720f), new SwayPoint(340f, 788f)),
                        Angle = 0.12f, Lag = 0.8f, Whip = 1.2f, Power = 1.2f,
                    },
                },
            },
            // 茸の小人: the body leans about its roots, which stand still with the staff's foot; the cap keeps its shape.
            // Values: the enemy's motion.json
            ["mushroom_folk"] = new SwaySpec
            {
                ArtWidth = 930f, ArtHeight = 890f, MaxCells = 80, LoopSeconds = 7.4f,
                Ground = 775f,
                BreathLift = 6f, BreathTop = 420f, Waist = 740f,
                Limbs = new[]
                {
                    // the body, slowly and then a little faster over it
                    new SwayLimb { Zone = FolkBody(), Angle = 0.05f, Turns = 1, Lag = 0.3f, Whip = 0.7f, Power = 1.4f },
                    new SwayLimb { Zone = FolkBody(), Angle = 0.014f, Turns = 3, Lag = 1.4f, Whip = 0.7f, Power = 1.4f },
                    // the staff and the hand on it, then the root that hangs on the chest
                    new SwayLimb
                    {
                        Zone = new SwayZone(48f, 100f, new SwayPoint(220f, 820f), new SwayPoint(155f, 480f), new SwayPoint(110f, 290f), new SwayPoint(40f, 20f)),
                        Angle = 0.016f, Turns = 1, Lag = 1.5f, Whip = 0.3f,
                    },
                    new SwayLimb
                    {
                        Zone = new SwayZone(14f, 34f, new SwayPoint(432f, 400f), new SwayPoint(404f, 430f), new SwayPoint(414f, 478f)),
                        Angle = 0.1f, Lag = 1f, Whip = 0.5f,
                    },
                },
                Rigid = new[]
                {
                    new SwayRigid
                    {
                        Zone = SwayZone.Inside(44f, new SwayPoint(166f, 300f), new SwayPoint(190f, 230f), new SwayPoint(320f, 150f), new SwayPoint(400f, 60f),
                            new SwayPoint(490f, 44f), new SwayPoint(570f, 75f), new SwayPoint(640f, 190f), new SwayPoint(735f, 265f), new SwayPoint(752f, 330f),
                            new SwayPoint(710f, 384f), new SwayPoint(640f, 394f), new SwayPoint(430f, 380f), new SwayPoint(330f, 362f),
                            new SwayPoint(220f, 360f), new SwayPoint(170f, 325f)),
                        Joint = new SwayPoint(470f, 350f), Bone = new SwayPoint(470f, 480f), Tilt = 0.75f,
                    },
                },
            },
            // 森のスライム: the body stretches and narrows, and leans about its skirt, which lies still with the moss on it; the seven
            // tips of its crown lick out of step. Values: the enemy's motion.json, with a smaller swing for each tip,
            // so that no cell between two tips folds over
            ["forest_slime"] = new SwaySpec
            {
                ArtWidth = 882f, ArtHeight = 850f, MaxCells = 80, LoopSeconds = 8.4f,
                Ground = 745f,
                BreathLift = 11f, BreathTop = 381f, Waist = 706f, BreathOut = -0.028f, BreathMiddle = 454f,
                Still = new[] { new SwayZone(50f, 160f, new SwayPoint(0f, 790f), new SwayPoint(882f, 790f)) },
                Limbs = new[]
                {
                    new SwayLimb
                    {
                        Zone = new SwayZone(320f, 560f, new SwayPoint(441f, 736f), new SwayPoint(441f, 556f), new SwayPoint(451f, 356f), new SwayPoint(488f, 8f)),
                        Angle = 0.05f, Turns = 1, Lag = 0.3f, Whip = 0.9f, Power = 1.6f, HeldByStill = true,
                    },
                    // the crown as a whole, then its tips
                    new SwayLimb
                    {
                        Zone = new SwayZone(230f, 420f, new SwayPoint(454f, 406f), new SwayPoint(471f, 216f), new SwayPoint(488f, 8f)),
                        Angle = 0.045f, Lag = 1.2f, Whip = 1f, Power = 1.5f,
                    },
                    // the middle
                    CrownTip(26f, 84f, 0.075f, 2, 0.2f, new SwayPoint(501f, 191f), new SwayPoint(471f, 66f), new SwayPoint(488f, 8f)),
                    // left, from the middle out
                    CrownTip(14f, 56f, 0.05f, 3, 1.0f, new SwayPoint(386f, 236f), new SwayPoint(378f, 191f), new SwayPoint(411f, 136f)),
                    CrownTip(16f, 62f, 0.085f, 2, 2.5f, new SwayPoint(311f, 321f), new SwayPoint(288f, 251f), new SwayPoint(331f, 174f)),
                    CrownTip(14f, 56f, 0.09f, 2, 3.9f, new SwayPoint(241f, 396f), new SwayPoint(216f, 351f), new SwayPoint(248f, 301f)),
                    // right, from the middle out
                    CrownTip(18f, 66f, 0.085f, 2, 1.7f, new SwayPoint(556f, 256f), new SwayPoint(596f, 166f), new SwayPoint(568f, 98f)),
                    CrownTip(14f, 56f, 0.09f, 3, 3.1f, new SwayPoint(626f, 316f), new SwayPoint(656f, 256f), new SwayPoint(641f, 211f)),
                    CrownTip(14f, 56f, 0.09f, 2, 4.6f, new SwayPoint(686f, 406f), new SwayPoint(706f, 351f), new SwayPoint(688f, 298f)),
                },
            },
            // 捕り花: the stem bends about its root and the flower keeps its shape; the vine it catches with feels its way forward. Values:
            // the enemy's motion.json
            ["snare_bloom"] = new SwaySpec
            {
                ArtWidth = 1106f, ArtHeight = 1075f, MaxCells = 80, LoopSeconds = 7.6f,
                Ground = 900f,
                BreathLift = 5f, BreathTop = 450f, Waist = 860f, BreathOut = 0.006f, BreathMiddle = 720f,
                Limbs = new[]
                {
                    // the stem with the flower, slowly and then a little faster over it
                    new SwayLimb { Zone = BloomStem(), Angle = 0.045f, Turns = 1, Lag = 0.2f, Whip = 0.8f, Power = 1.3f },
                    new SwayLimb { Zone = BloomStem(), Angle = 0.012f, Turns = 3, Lag = 1.4f, Whip = 0.8f, Power = 1.3f },
                    // the vine it catches with
                    new SwayLimb
                    {
                        Zone = new SwayZone(70f, 260f, new SwayPoint(692f, 856f), new SwayPoint(532f, 726f), new SwayPoint(392f, 716f), new SwayPoint(302f, 576f), new SwayPoint(202f, 531f), new SwayPoint(22f, 636f)),
                        Angle = 0.06f, Lag = 0.6f, Whip = 1.5f, Power = 1.3f,
                    },
                    // the vine on the ground
                    new SwayLimb
                    {
                        Zone = new SwayZone(36f, 100f, new SwayPoint(722f, 886f), new SwayPoint(652f, 986f), new SwayPoint(512f, 1006f), new SwayPoint(412f, 1016f), new SwayPoint(297f, 1036f)),
                        Angle = 0.018f, Lag = 1.8f, Whip = 1.2f, Power = 1.4f,
                    },
                    // the tendril behind
                    new SwayLimb
                    {
                        Zone = new SwayZone(36f, 130f, new SwayPoint(942f, 796f), new SwayPoint(1017f, 656f), new SwayPoint(972f, 516f), new SwayPoint(1012f, 476f), new SwayPoint(1072f, 461f)),
                        Angle = 0.045f, Lag = 2.4f, Whip = 0.9f, Power = 1.3f,
                    },
                },
                Rigid = new[]
                {
                    new SwayRigid
                    {
                        Zone = SwayZone.Inside(110f, new SwayPoint(415f, 260f), new SwayPoint(455f, 195f), new SwayPoint(530f, 95f),
                            new SwayPoint(640f, 20f), new SwayPoint(720f, 2f), new SwayPoint(830f, 2f), new SwayPoint(925f, 100f),
                            new SwayPoint(850f, 262f), new SwayPoint(700f, 300f), new SwayPoint(580f, 458f), new SwayPoint(430f, 395f)),
                        Joint = new SwayPoint(620f, 190f), Bone = new SwayPoint(760f, 330f), Tilt = 0.9f,
                    },
                },
            },
            // 大きな蛾: it hangs in the air by five wing beats a loop, the body answering each beat a little later; the head and the
            // chest keep their shape. Values: the enemy's motion.json
            ["great_moth"] = new SwaySpec
            {
                ArtWidth = 1112f, ArtHeight = 1060f, MaxCells = 80, LoopSeconds = 6f,
                Hover = 17f, HoverTurns = 5, HoverLag = 1.5f,
                Limbs = new[]
                {
                    // the near wings, the far one the other way round
                    new SwayLimb
                    {
                        Zone = new SwayZone(250f, 420f, new SwayPoint(572f, 625f), new SwayPoint(800f, 380f), new SwayPoint(1075f, 60f)),
                        Angle = 0.085f, Turns = 5, Whip = 0.35f, Power = 0.9f,
                    },
                    new SwayLimb
                    {
                        Zone = new SwayZone(130f, 250f, new SwayPoint(590f, 700f), new SwayPoint(800f, 800f), new SwayPoint(1045f, 935f)),
                        Angle = 0.05f, Turns = 5, Lag = 0.4f, Whip = 0.35f,
                    },
                    new SwayLimb
                    {
                        Zone = new SwayZone(170f, 330f, new SwayPoint(470f, 560f), new SwayPoint(280f, 350f), new SwayPoint(80f, 120f)),
                        Angle = -0.085f, Turns = 5, Whip = 0.35f, Power = 0.9f,
                    },
                    // the feelers
                    new SwayLimb
                    {
                        Zone = new SwayZone(36f, 110f, new SwayPoint(331f, 630f), new SwayPoint(200f, 560f), new SwayPoint(11f, 530f)),
                        Angle = 0.05f, Turns = 3, Lag = 1f, Whip = 0.8f, Power = 1.2f,
                    },
                    // the legs
                    new SwayLimb
                    {
                        Zone = new SwayZone(100f, 200f, new SwayPoint(495f, 820f), new SwayPoint(500f, 910f), new SwayPoint(550f, 1050f)),
                        Angle = 0.06f, Lag = 0.5f, Whip = 0.6f, Power = 1.2f,
                    },
                },
                Rigid = new[]
                {
                    new SwayRigid
                    {
                        Zone = SwayZone.Inside(70f, new SwayPoint(316f, 700f), new SwayPoint(330f, 600f), new SwayPoint(400f, 545f),
                            new SwayPoint(480f, 530f), new SwayPoint(560f, 620f), new SwayPoint(585f, 740f), new SwayPoint(540f, 830f),
                            new SwayPoint(430f, 850f), new SwayPoint(350f, 790f)),
                        Joint = new SwayPoint(430f, 660f), Bone = new SwayPoint(520f, 760f), Tilt = 0.4f,
                    },
                },
            },
            // 灰弩の竜兵 breathes by its joints (CrossbowFigure), not by the grid
            ["crossbow_hunter"] = new SwaySpec { ArtWidth = 1560f, ArtHeight = 1560f, MaxCells = 4, LoopSeconds = 12f, Ground = 1480f },
            // 枝の小鬼, crouching: the body leans about its feet, the hood keeps its shape. Values: the enemy's motion.json, the
            // young leaf fading over more px so that no cell beside it folds over
            ["twig_imp"] = new SwaySpec
            {
                ArtWidth = 777f, ArtHeight = 1084f, MaxCells = 80, LoopSeconds = 5.2f,
                Ground = 1000f,
                BreathLift = 9f, BreathTop = 560f, Waist = 1000f, BreathOut = 0.012f, BreathMiddle = 250f,
                Limbs = new[]
                {
                    // the body, slowly and then a little faster over it
                    new SwayLimb { Zone = ImpBody(), Angle = 0.05f, Turns = 1, Lag = 0.3f, Whip = 0.6f, Power = 1.5f },
                    new SwayLimb { Zone = ImpBody(), Angle = 0.016f, Turns = 3, Lag = 1.2f, Whip = 0.6f, Power = 1.5f },
                    // the front arm
                    new SwayLimb
                    {
                        Zone = new SwayZone(40f, 100f, new SwayPoint(133f, 584f), new SwayPoint(78f, 644f), new SwayPoint(28f, 744f)),
                        Angle = 0.12f, Lag = 0.8f, Whip = 0.5f,
                    },
                    // the tail
                    new SwayLimb
                    {
                        Zone = new SwayZone(70f, 170f, new SwayPoint(398f, 834f), new SwayPoint(508f, 934f), new SwayPoint(768f, 964f)),
                        Angle = 0.022f, Lag = 1.6f, Whip = 0.8f, Power = 1.4f,
                    },
                    // the young leaf
                    new SwayLimb
                    {
                        Zone = new SwayZone(36f, 96f, new SwayPoint(408f, 640f), new SwayPoint(448f, 554f), new SwayPoint(498f, 504f)),
                        Angle = 0.13f, Lag = 0.2f, Whip = 0.6f,
                    },
                },
                Rigid = new[]
                {
                    new SwayRigid
                    {
                        Zone = SwayZone.Inside(70f, new SwayPoint(40f, 110f), new SwayPoint(260f, 5f), new SwayPoint(530f, 40f),
                            new SwayPoint(470f, 220f), new SwayPoint(400f, 330f), new SwayPoint(330f, 400f), new SwayPoint(150f, 435f),
                            new SwayPoint(75f, 350f)),
                        Joint = new SwayPoint(220f, 230f), Bone = new SwayPoint(220f, 440f),
                    },
                },
            },
            // 枝の小鬼, hopping on one foot: the picture every other one wears (Trial.Battle.FigureTwin). Values: the enemy's
            // motion_b.json, the front arm swinging less and the back arm and the lifted foot fading over more px, for the same reason
            ["twig_imp_b"] = new SwaySpec
            {
                ArtWidth = 619f, ArtHeight = 1080f, MaxCells = 80, LoopSeconds = 4.4f,
                Ground = 1030f,
                BreathLift = 12f, BreathTop = 640f, Waist = 1040f, BreathOut = 0.01f, BreathMiddle = 380f,
                Limbs = new[]
                {
                    // the body, slowly and then a little faster over it
                    new SwayLimb { Zone = HoppingImpBody(), Angle = 0.055f, Turns = 1, Lag = 1.3f, Whip = 0.6f, Power = 1.4f },
                    new SwayLimb { Zone = HoppingImpBody(), Angle = 0.016f, Turns = 3, Lag = 0.2f, Whip = 0.6f, Power = 1.4f },
                    // the front arm
                    new SwayLimb
                    {
                        Zone = new SwayZone(44f, 110f, new SwayPoint(150f, 492f), new SwayPoint(50f, 582f), new SwayPoint(30f, 682f)),
                        Angle = 0.11f, Whip = 0.5f,
                    },
                    // the back arm
                    new SwayLimb
                    {
                        Zone = new SwayZone(44f, 120f, new SwayPoint(450f, 472f), new SwayPoint(500f, 622f), new SwayPoint(530f, 732f)),
                        Angle = 0.09f, Lag = 2.2f, Whip = 0.5f,
                    },
                    // the lifted foot
                    new SwayLimb
                    {
                        Zone = new SwayZone(56f, 150f, new SwayPoint(110f, 762f), new SwayPoint(230f, 832f), new SwayPoint(200f, 962f)),
                        Angle = 0.07f, Lag = 1f, Whip = 0.6f, Power = 1.2f,
                    },
                    // the tail
                    new SwayLimb
                    {
                        Zone = new SwayZone(50f, 120f, new SwayPoint(460f, 812f), new SwayPoint(530f, 892f), new SwayPoint(600f, 932f)),
                        Angle = 0.09f, Lag = 1.6f, Whip = 0.6f, Power = 1.1f,
                    },
                },
                Rigid = new[]
                {
                    new SwayRigid
                    {
                        Zone = SwayZone.Inside(70f, new SwayPoint(50f, 130f), new SwayPoint(110f, 60f), new SwayPoint(270f, 2f),
                            new SwayPoint(500f, 50f), new SwayPoint(420f, 180f), new SwayPoint(390f, 300f), new SwayPoint(250f, 360f),
                            new SwayPoint(190f, 375f), new SwayPoint(90f, 300f)),
                        Joint = new SwayPoint(230f, 190f), Bone = new SwayPoint(270f, 390f),
                    },
                },
            },
            // はじけ種: it hangs in the air, its roots and stem trailing; the hull keeps its shape. Values: the enemy's
            // motion.json, the middle root swinging less so that no cell beside its tip folds over
            ["forest_pelter"] = new SwaySpec
            {
                ArtWidth = 800f, ArtHeight = 1082f, MaxCells = 80, LoopSeconds = 4.8f,
                Hover = 26f, HoverTurns = 2, HoverLag = 0.4f,
                Limbs = new[]
                {
                    // the middle root, the left and the right one
                    new SwayLimb
                    {
                        Zone = new SwayZone(60f, 130f, new SwayPoint(432f, 755f), new SwayPoint(450f, 855f), new SwayPoint(495f, 935f), new SwayPoint(460f, 1080f)),
                        Angle = 0.075f, Lag = 0.4f, Whip = 1f, Power = 1.2f,
                    },
                    new SwayLimb
                    {
                        Zone = new SwayZone(45f, 100f, new SwayPoint(265f, 735f), new SwayPoint(290f, 825f), new SwayPoint(305f, 865f), new SwayPoint(320f, 940f)),
                        Angle = 0.09f, Lag = 1.5f, Whip = 0.9f, Power = 1.2f,
                    },
                    new SwayLimb
                    {
                        Zone = new SwayZone(50f, 100f, new SwayPoint(560f, 745f), new SwayPoint(580f, 805f), new SwayPoint(610f, 835f), new SwayPoint(632f, 880f)),
                        Angle = 0.09f, Lag = 2.3f, Whip = 0.9f, Power = 1.2f,
                    },
                    // the stem
                    new SwayLimb
                    {
                        Zone = new SwayZone(60f, 120f, new SwayPoint(500f, 175f), new SwayPoint(540f, 75f), new SwayPoint(600f, 35f), new SwayPoint(660f, 55f)),
                        Angle = 0.05f, Lag = 0.8f, Whip = 0.6f, Power = 1.2f,
                    },
                },
            },
            // 柳の巫: the body leans about its root, the willow strands swing one after another, the hood keeps its shape. Values: the
            // enemy's motion.json, and the spread roots held where they are, under the end of the last strand
            ["forest_piper"] = new SwaySpec
            {
                ArtWidth = 926f, ArtHeight = 1086f, MaxCells = 80, LoopSeconds = 7.2f,
                Ground = 985f,
                BreathLift = 6f, BreathTop = 420f, Waist = 980f, BreathOut = 0.006f, BreathMiddle = 880f,
                Still = new[] { new SwayZone(75f, 200f, new SwayPoint(640f, 1060f), new SwayPoint(926f, 1060f)) },
                Limbs = new[]
                {
                    // the body
                    new SwayLimb
                    {
                        Zone = new SwayZone(330f, 560f, new SwayPoint(734f, 908f), new SwayPoint(699f, 608f), new SwayPoint(649f, 338f), new SwayPoint(469f, 88f)),
                        Angle = 0.03f, Turns = 1, Lag = 0.3f, Whip = 0.7f, Power = 1.5f,
                    },
                    // the willow strands from the front to the back
                    new SwayLimb
                    {
                        Zone = new SwayZone(80f, 230f, new SwayPoint(254f, 208f), new SwayPoint(244f, 408f), new SwayPoint(244f, 658f), new SwayPoint(257f, 958f)),
                        Angle = 0.055f, Lag = 0.2f, Whip = 1.2f, Power = 1.2f,
                    },
                    new SwayLimb
                    {
                        Zone = new SwayZone(55f, 170f, new SwayPoint(394f, 168f), new SwayPoint(394f, 328f), new SwayPoint(399f, 468f), new SwayPoint(394f, 608f)),
                        Angle = 0.035f, Lag = 1.1f, Whip = 1.2f, Power = 1.2f,
                    },
                    new SwayLimb
                    {
                        Zone = new SwayZone(55f, 170f, new SwayPoint(504f, 138f), new SwayPoint(504f, 328f), new SwayPoint(509f, 528f), new SwayPoint(499f, 768f)),
                        Angle = 0.042f, Lag = 1.9f, Whip = 1.2f, Power = 1.2f,
                    },
                    new SwayLimb
                    {
                        Zone = new SwayZone(60f, 190f, new SwayPoint(814f, 288f), new SwayPoint(814f, 508f), new SwayPoint(819f, 708f), new SwayPoint(799f, 908f)),
                        Angle = 0.034f, Lag = 2.8f, Whip = 1.2f, Power = 1.2f, HeldByStill = true,
                    },
                },
                Rigid = new[]
                {
                    new SwayRigid
                    {
                        Zone = SwayZone.Inside(110f, new SwayPoint(334f, 78f), new SwayPoint(389f, -2f), new SwayPoint(479f, 23f),
                            new SwayPoint(569f, 18f), new SwayPoint(629f, 108f), new SwayPoint(569f, 188f), new SwayPoint(529f, 308f),
                            new SwayPoint(459f, 218f)),
                        Joint = new SwayPoint(399f, 58f), Bone = new SwayPoint(529f, 238f), Tilt = 0.9f,
                    },
                },
            },
            // 蔓冠の大鹿: the head with its antlers moves as one piece, the leaves behind it stream, the legs stand still.
            // Values: the shader of the approved sample (deer.html), whose points lie 60 px in from the picture's edge
            ["vine_crown_stag"] = new SwaySpec
            {
                ArtWidth = 1656f, ArtHeight = 1656f, LoopSeconds = 12f,
                BreathLift = 4f, BreathTop = 840f, Waist = 1310f, BreathTurns = 3,
                Waves = new[]
                {
                    new SwayWave { Ramp = SwayRamp.Above(560f, 860f), Dx = 10f, Lag = -0.6f },
                    new SwayWave { Ramp = SwayRamp.Above(560f, 860f), Dy = -14f },
                    new SwayWave { Ramp = SwayRamp.Above(560f, 860f), Dy = -2f, Turns = 2 },
                    new SwayWave { Ramp = StagLeaves(), Dx = 10f, Turns = 2, Lag = -0.36f, LagY = 0.006f },
                    new SwayWave { Ramp = StagLeaves(), Dx = 4f, Turns = 5, Lag = -0.72f, LagX = 0.012f },
                    new SwayWave { Ramp = StagLeaves(), Dy = 26f, Turns = 2, Lag = -0.09f, LagX = 0.0035f, LagY = -0.002f },
                    new SwayWave { Ramp = StagLeaves(), Dy = 7f, Turns = 5, Lag = -0.3f, LagX = 0.011f, LagY = -0.006f },
                },
            },
            // 大黒蛇: nothing of the whole body moves; its neck is EnemyActs'
            ["miasma_priest"] = new SwaySpec { ArtWidth = 1944f, ArtHeight = 1024f, LoopSeconds = 12f, MaxCells = 136, Lean = 0f, Rise = 0f },
            // Layer 2, written by enemies/layer2-acts/src/gen_cs.py
            ["rust_blade_wraith"] = new SwaySpec
            {
                ArtWidth = 1117f, ArtHeight = 1171f, MaxCells = 80, Ground = 0f, Lean = 0f, Rise = 0f,
                BreathLift = 5f, BreathTop = 366f, Waist = 846f, BreathMiddle = 562f,
                Limbs = new[]
                {
                    new SwayLimb { Zone = new SwayZone(60f, 150f, new SwayPoint(752f, 746f), new SwayPoint(832f, 986f), new SwayPoint(912f, 1096f), new SwayPoint(1102f, 1106f)), Angle = 0.05f, Turns = 2, Lag = 0f, Whip = 1.2f, Power = 1.2f },
                    new SwayLimb { Zone = new SwayZone(60f, 110f, new SwayPoint(502f, 826f), new SwayPoint(502f, 986f)), Angle = 0.03f, Turns = 3, Lag = 1f, Whip = 1.2f, Power = 1.2f },
                },
            },
            ["stone_palm"] = new SwaySpec
            {
                ArtWidth = 633f, ArtHeight = 1099f, MaxCells = 80, Ground = 0f, Lean = 0f, Rise = 0f,
            },
            ["censer_smoke"] = new SwaySpec
            {
                ArtWidth = 728f, ArtHeight = 993f, MaxCells = 80, Ground = 0f, Lean = 0f, Rise = 0f,
                Limbs = new[]
                {
                    new SwayLimb { Zone = new SwayZone(230f, 420f, new SwayPoint(601f, 316f), new SwayPoint(381f, 236f), new SwayPoint(201f, 256f), new SwayPoint(21f, 226f)), Angle = 0.05f, Turns = 1, Lag = 0f, Whip = 1.6f, Power = 1.2f },
                    new SwayLimb { Zone = new SwayZone(230f, 420f, new SwayPoint(601f, 316f), new SwayPoint(381f, 236f), new SwayPoint(201f, 256f), new SwayPoint(21f, 226f)), Angle = 0.018f, Turns = 3, Lag = 1f, Whip = 1.6f, Power = 1.2f },
                },
            },
            ["shade_child"] = new SwaySpec
            {
                ArtWidth = 950f, ArtHeight = 1103f, MaxCells = 80, Ground = 0f, Lean = 0f, Rise = 0f,
                BreathLift = 4f, BreathTop = 301f, Waist = 801f, BreathMiddle = 429f,
                Limbs = new[]
                {
                    new SwayLimb { Zone = new SwayZone(90f, 170f, new SwayPoint(669f, 961f), new SwayPoint(809f, 861f), new SwayPoint(839f, 701f), new SwayPoint(919f, 541f)), Angle = 0.07f, Turns = 2, Lag = 0f, Whip = 1.8f, Power = 1.2f },
                    new SwayLimb { Zone = new SwayZone(120f, 220f, new SwayPoint(379f, 701f), new SwayPoint(369f, 1021f)), Angle = 0.02f, Turns = 2, Lag = 0.8f, Whip = 1.2f, Power = 1.2f },
                },
            },
            // Layer 2 ends
        };

        private static SwayZone HoundNeck() => new SwayZone(100f, 170f, new SwayPoint(500f, 290f), new SwayPoint(400f, 290f),
            new SwayPoint(300f, 295f), new SwayPoint(205f, 300f), new SwayPoint(70f, 345f));

        private static SwayZone FawnNeck() => new SwayZone(62f, 122f, new SwayPoint(198f, 347f), new SwayPoint(149f, 285f),
            new SwayPoint(112f, 223f), new SwayPoint(93f, 186f), new SwayPoint(93f, 99f));

        private static SwayZone BudStem() => new SwayZone(230f, 360f, new SwayPoint(325f, 690f), new SwayPoint(322f, 460f),
            new SwayPoint(320f, 250f), new SwayPoint(320f, 20f));

        private static SwayZone FolkBody() => new SwayZone(170f, 330f, new SwayPoint(472f, 760f), new SwayPoint(455f, 600f),
            new SwayPoint(480f, 400f), new SwayPoint(470f, 40f));

        private static SwayZone BloomStem() => new SwayZone(130f, 300f, new SwayPoint(722f, 881f), new SwayPoint(712f, 696f),
            new SwayPoint(832f, 476f), new SwayPoint(812f, 316f), new SwayPoint(632f, 156f));

        private static SwayZone ImpBody() => new SwayZone(280f, 480f, new SwayPoint(248f, 980f), new SwayPoint(250f, 700f),
            new SwayPoint(240f, 450f), new SwayPoint(240f, 60f));

        private static SwayZone HoppingImpBody() => new SwayZone(280f, 470f, new SwayPoint(435f, 1072f), new SwayPoint(360f, 752f),
            new SwayPoint(290f, 462f), new SwayPoint(230f, 202f), new SwayPoint(230f, 20f));

        private static SwayLimb CrownTip(float inner, float outer, float angle, int turns, float lag, params SwayPoint[] line) =>
            new SwayLimb { Zone = new SwayZone(inner, outer, line), Angle = angle, Turns = turns, Lag = lag, Whip = 1.1f, Power = 1.3f };

        // Ten tips round the whirl, each a tenth of a swing after the one before it. A long leaf swings by a smaller angle than
        // the motion.json's 0.1, so that no tip goes further than 14 px and no cell beside it folds over.
        private static SwayLimb LeafTip(int nth, SwayPoint root, SwayPoint tip)
        {
            double length = Math.Sqrt((tip.X - root.X) * (tip.X - root.X) + (tip.Y - root.Y) * (tip.Y - root.Y));
            return new SwayLimb
            {
                Zone = new SwayZone(26f, 70f, root, tip), Angle = (float)Math.Min(0.1, 14.0 / length), Lag = nth * (float)(Math.PI / 5.0), Whip = 0.6f, Power = 1.2f,
            };
        }

        // Ten tips round the whirl, each a tenth of a swing after the one before it. A long leaf swings by a smaller angle than
        // the motion.json's 0.1, so that no tip goes further than 14 px and no cell beside it folds over.
        private static SwayRamp StagLeaves() => SwayRamp.Outward(990f, 1165f, 960f, 1160f, 480f);

        /// <summary>Every art id that sways, and its spec.</summary>
        public static IReadOnlyDictionary<string, SwaySpec> All => ByArtId;

        /// <summary>The sway of <paramref name="artId"/>'s standing picture, or null when it stands still.</summary>
        public static SwaySpec Of(string artId) =>
            !string.IsNullOrEmpty(artId) && ByArtId.TryGetValue(artId, out SwaySpec spec) ? spec : null;

        internal static float Smooth(float from, float to, float value)
        {
            float t = Math.Max(0f, Math.Min(1f, (value - from) / (to - from)));
            return t * t * (3f - 2f * t);
        }
    }

    /// <summary>One spec worked out on a grid of (Columns + 1) x (Rows + 1) points, row by row from the picture's top left.</summary>
    public sealed class SwayGrid
    {
        public readonly int Columns, Rows;

        private sealed class Wave
        {
            public int Turns;
            // x and y per point, in fractions of the picture's width and height
            public float[] Sin, Cos;
        }

        private readonly List<Wave> _waves = new List<Wave>();

        // Each rigid part reads the body's move at its joint and its bone, kept in the waves after the grid's own points.
        private const int Probes = 2;
        private readonly SwaySpec _spec;
        private readonly float[][] _rigidWeights;
        private readonly float[] _probed;

        public int PointCount => (Columns + 1) * (Rows + 1);

        public float LoopSeconds => _spec.LoopSeconds;

        public SwayGrid(SwaySpec spec, int columns, int rows)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            if (columns < 1) throw new ArgumentOutOfRangeException(nameof(columns));
            if (rows < 1) throw new ArgumentOutOfRangeException(nameof(rows));
            Columns = columns;
            Rows = rows;
            _spec = spec;
            _rigidWeights = new float[spec.Rigid.Length][];
            _probed = new float[2 * Probes * spec.Rigid.Length];
            for (int k = 0; k < spec.Rigid.Length; k++)
            {
                SwayRigid part = spec.Rigid[k];
                int probe = PointCount + Probes * k;
                Fill(spec, probe, part.Joint.X, part.Joint.Y);
                Fill(spec, probe + 1, part.Bone.X, part.Bone.Y);
                _rigidWeights[k] = new float[PointCount];
                for (int i = 0; i < PointCount; i++)
                {
                    float x = X(i), y = Y(i);
                    _rigidWeights[k][i] = part.Zone.Weight(x, y, out _) * Free(spec, x, y);
                }
            }
            for (int r = 0, i = 0; r <= rows; r++)
                for (int c = 0; c <= columns; c++, i++)
                    Fill(spec, i, spec.ArtWidth * c / columns, spec.ArtHeight * r / rows);
        }

        private float X(int point) => _spec.ArtWidth * (point % (Columns + 1)) / Columns;
        private float Y(int point) => _spec.ArtHeight * (point / (Columns + 1)) / Rows;

        private static float Free(SwaySpec spec, float x, float y)
        {
            float free = 1f;
            foreach (SwayZone still in spec.Still) free *= 1f - still.Weight(x, y, out _);
            return free;
        }

        /// <summary>
        /// Writes how far each point is moved at <paramref name="seconds"/>: x then y per point, in fractions of the
        /// picture's width and height, y down. <paramref name="into"/> holds 2 x PointCount values.
        /// </summary>
        public void At(float seconds, float strength, float[] into)
        {
            if (into == null || into.Length != 2 * PointCount) throw new ArgumentException("Two values per point are needed.", nameof(into));
            Array.Clear(into, 0, into.Length);
            Array.Clear(_probed, 0, _probed.Length);
            foreach (Wave w in _waves)
            {
                double a = 2.0 * Math.PI * w.Turns * (seconds % _spec.LoopSeconds) / _spec.LoopSeconds;
                float s = strength * (float)Math.Sin(a), c = strength * (float)Math.Cos(a);
                for (int i = 0; i < into.Length; i++) into[i] += w.Sin[i] * s + w.Cos[i] * c;
                for (int i = 0; i < _probed.Length; i++) _probed[i] += w.Sin[into.Length + i] * s + w.Cos[into.Length + i] * c;
            }
            for (int k = 0; k < _rigidWeights.Length; k++) Stiffen(k, into);
        }

        /// <summary>Where a point painted at `at` (picture px) lies now, read from the moves At wrote: what comes out of the body rides on it.</summary>
        public SwayPoint Moved(SwayPoint at, float[] moves)
        {
            float gx = Math.Max(0f, Math.Min(Columns, at.X / _spec.ArtWidth * Columns)), gy = Math.Max(0f, Math.Min(Rows, at.Y / _spec.ArtHeight * Rows));
            int c = Math.Min(Columns - 1, (int)gx), r = Math.Min(Rows - 1, (int)gy);
            float fx = gx - c, fy = gy - r;
            int a = 2 * (r * (Columns + 1) + c), b = a + 2 * (Columns + 1);
            float Mix(int k) => (moves[a + k] * (1f - fx) + moves[a + 2 + k] * fx) * (1f - fy) + (moves[b + k] * (1f - fx) + moves[b + 2 + k] * fx) * fy;
            return new SwayPoint(at.X + Mix(0) * _spec.ArtWidth, at.Y + Mix(1) * _spec.ArtHeight);
        }

        private void Stiffen(int k, float[] into)
        {
            SwayRigid part = _spec.Rigid[k];
            float w = _spec.ArtWidth, h = _spec.ArtHeight;
            int p = 2 * Probes * k;
            float dx = _probed[p] * w, dy = _probed[p + 1] * h;
            float bx = part.Joint.X - part.Bone.X, by = part.Joint.Y - part.Bone.Y;
            float mx = bx + dx - _probed[p + 2] * w, my = by + dy - _probed[p + 3] * h;
            // the signed angle between the bone as painted and as moved; a jump at half a turn cannot come up
            double turn = part.Tilt * Math.Atan2(bx * my - by * mx, bx * mx + by * my);
            float sin = (float)Math.Sin(turn), cos1 = (float)Math.Cos(turn) - 1f;
            float[] weights = _rigidWeights[k];
            for (int i = 0; i < weights.Length; i++)
            {
                float share = weights[i];
                if (share <= 0f) continue;
                float ax = X(i) - part.Joint.X, ay = Y(i) - part.Joint.Y;
                into[2 * i] += share * ((dx + cos1 * ax - sin * ay) / w - into[2 * i]);
                into[2 * i + 1] += share * ((dy + sin * ax + cos1 * ay) / h - into[2 * i + 1]);
            }
        }

        private void Fill(SwaySpec spec, int point, float x, float y)
        {
            Add(spec, point, spec.SquashOut * (x - spec.ArtWidth / 2f), spec.SquashDown * (spec.ArtHeight - y), spec.SquashTurns, 0f);
            Add(spec, point, 0f, -spec.Hover, spec.HoverTurns, spec.HoverLag);
            float above = Math.Max(0f, spec.Ground - y);
            Add(spec, point, -spec.Lean * above, 0f, 1, 0f);
            Add(spec, point, 0f, -spec.Rise * above, spec.BreathTurns, 0f);

            float free = Free(spec, x, y);

            float rises = spec.Waist > spec.BreathTop ? 1f - FigureSway.Smooth(spec.BreathTop, spec.Waist, y) : 0f;
            float limbs = 0f;
            foreach (SwayLimb limb in spec.Limbs)
            {
                float w = limb.Zone.Weight(x, y, out float along);
                if (limb.RidesBreath)
                {
                    rises = Math.Max(rises, w);
                    limbs = Math.Max(limbs, w);
                }
                SwayPoint root = limb.Zone.Line[0];
                Turn(spec, point, x, y, root, limb.Angle * w * (limb.HeldByStill ? free : 1f) * (float)Math.Pow(along, limb.Power), limb.Turns, limb.Lag + limb.Whip * along);
            }

            foreach (SwayWave wave in spec.Waves)
            {
                float w = wave.Ramp.Weight(x, y) * free;
                Add(spec, point, wave.Dx * w, wave.Dy * w, wave.Turns, wave.Lag + wave.LagX * x + wave.LagY * y);
            }

            Add(spec, point, spec.BreathOut * (x - spec.BreathMiddle) * rises * free, 0f, spec.BreathTurns, 0f);

            float up = (y - spec.Chest.Y) / spec.ChestReach;
            float chest = (float)Math.Exp(-up * up) * (1f - limbs);
            Add(spec, point, spec.ChestSwell * (x - spec.Chest.X) * chest * free, -spec.BreathLift * rises * free, spec.BreathTurns, 0f);

            if (spec.HeadBase > spec.HeadTop)
            {
                float head = 1f - FigureSway.Smooth(spec.HeadTop, spec.HeadBase, y);
                Turn(spec, point, x, y, spec.Neck, spec.HeadAngle * head * free, spec.BreathTurns, spec.HeadLag);
            }
        }

        // The angles are small, so a turn is its straight first-order move.
        private void Turn(SwaySpec spec, int point, float x, float y, SwayPoint about, float angle, int turns, float lag) =>
            Add(spec, point, -angle * (y - about.Y), angle * (x - about.X), turns, lag);

        // (dx, dy) x sin(turns x t - lag)
        private void Add(SwaySpec spec, int point, float dx, float dy, int turns, float lag)
        {
            if (dx == 0f && dy == 0f) return;
            Wave wave = null;
            foreach (Wave w in _waves)
                if (w.Turns == turns) wave = w;
            if (wave == null)
            {
                wave = new Wave { Turns = turns, Sin = new float[2 * PointCount + _probed.Length], Cos = new float[2 * PointCount + _probed.Length] };
                _waves.Add(wave);
            }
            float s = (float)Math.Cos(lag), c = -(float)Math.Sin(lag);
            wave.Sin[2 * point] += s * dx / spec.ArtWidth;
            wave.Cos[2 * point] += c * dx / spec.ArtWidth;
            wave.Sin[2 * point + 1] += s * dy / spec.ArtHeight;
            wave.Cos[2 * point + 1] += c * dy / spec.ArtHeight;
        }
    }
}
