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
            return 1f - FigureSway.Smooth(Inner, Outer, best);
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
        /// <summary>The part rides on the chest, so the whole of it rises with the breath.</summary>
        public bool RidesBreath;
    }

    /// <summary>What moves on one enemy's standing picture.</summary>
    public sealed class SwaySpec
    {
        /// <summary>The size of the picture the points were read from (px). Any shape: wide, square or tall.</summary>
        public float ArtWidth = 640f, ArtHeight = 1536f;

        /// <summary>The whole body is pressed down and spreads, about its feet: the share of its height it loses and of its width it gains.</summary>
        public float SquashDown, SquashOut;
        public int SquashTurns = 2;

        /// <summary>The whole body rises and sinks by this many px (a thing that floats).</summary>
        public float Hover;
        public int HoverTurns = 1;

        /// <summary>The breath: what stands above BreathTop rises by BreathLift px, fading to nothing at Waist.</summary>
        public float BreathLift, BreathTop, Waist;
        public int BreathTurns = 2;

        /// <summary>The chest widens by ChestSwell of its distance from Chest.X, over ChestReach px up and down.</summary>
        public SwayPoint Chest;
        public float ChestReach = 1f, ChestSwell;

        /// <summary>The head nods about Neck: whole above HeadTop, nothing below HeadBase.</summary>
        public SwayPoint Neck;
        public float HeadTop, HeadBase, HeadAngle, HeadLag;

        /// <summary>What the breath and the nod leave where it is (a weapon planted on the ground and the hand on it).</summary>
        public SwayZone[] Still = Array.Empty<SwayZone>();
        public SwayLimb[] Limbs = Array.Empty<SwayLimb>();
    }

    public static class FigureSway
    {
        /// <summary>One loop of every part.</summary>
        public const float LoopSeconds = 7.2f;

        /// <summary>How strong every sway is. The sample page's steps: 控えめ 0.6, 標準 1, 大きめ 1.6.</summary>
        public const float Strength = 1f;

        /// <summary>Two enemies of the same kind breathe this far apart, so they do not move as one.</summary>
        public const float UnitOffsetSeconds = 1.7f;

        /// <summary>
        /// A grid for one spec: cells of about CellPx picture px at the standard 1536 px height, square whatever the
        /// picture's shape, and never more than MaxCells a side.
        /// </summary>
        public static SwayGrid GridOf(SwaySpec spec)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            float cell = Math.Max(CellPx, Math.Max(spec.ArtWidth, spec.ArtHeight) / MaxCells);
            return new SwayGrid(spec, Math.Max(1, (int)Math.Ceiling(spec.ArtWidth / cell)), Math.Max(1, (int)Math.Ceiling(spec.ArtHeight / cell)));
        }

        private const float CellPx = 24f;
        private const int MaxCells = 64;

        private static readonly Dictionary<string, SwaySpec> ByArtId = new Dictionary<string, SwaySpec>(StringComparer.Ordinal)
        {
            // 錆槍の竜兵: the spear and the hand on it stand still, the free arm hangs from the shoulder
            ["polearm_warped"] = new SwaySpec
            {
                BreathLift = 9f, BreathTop = 679f, Waist = 969f,
                Chest = new SwayPoint(330f, 739f), ChestReach = 110f, ChestSwell = 0.02f,
                Neck = new SwayPoint(340f, 679f), HeadTop = 559f, HeadBase = 689f, HeadAngle = 0.03f, HeadLag = 0.9f,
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
                        Angle = 0.13f, Whip = 2f, Power = 1.2f,
                    },
                    // free arm
                    new SwayLimb
                    {
                        Zone = new SwayZone(48f, 80f, new SwayPoint(445f, 719f), new SwayPoint(500f, 879f), new SwayPoint(470f, 1069f)),
                        Angle = 0.022f, Lag = 0.5f, RidesBreath = true,
                    },
                    // the long strip of cloth, then the hems left and right of it
                    new SwayLimb
                    {
                        Zone = new SwayZone(42f, 64f, new SwayPoint(270f, 969f), new SwayPoint(270f, 1199f)),
                        Angle = 0.056f, Turns = 3, Whip = 2.2f, Power = 0.4f,
                    },
                    new SwayLimb
                    {
                        Zone = new SwayZone(15f, 37f, new SwayPoint(197f, 989f), new SwayPoint(197f, 1114f)),
                        Angle = 0.045f, Turns = 3, Lag = 1f,
                    },
                    new SwayLimb
                    {
                        Zone = new SwayZone(28f, 50f, new SwayPoint(378f, 939f), new SwayPoint(378f, 1079f)),
                        Angle = 0.04f, Turns = 3, Lag = 1f,
                    },
                },
            },
        };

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

        public int PointCount => (Columns + 1) * (Rows + 1);

        public SwayGrid(SwaySpec spec, int columns, int rows)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            if (columns < 1) throw new ArgumentOutOfRangeException(nameof(columns));
            if (rows < 1) throw new ArgumentOutOfRangeException(nameof(rows));
            Columns = columns;
            Rows = rows;
            for (int r = 0, i = 0; r <= rows; r++)
                for (int c = 0; c <= columns; c++, i++)
                    Fill(spec, i, spec.ArtWidth * c / columns, spec.ArtHeight * r / rows);
        }

        /// <summary>
        /// Writes how far each point is moved at <paramref name="seconds"/>: x then y per point, in fractions of the
        /// picture's width and height, y down. <paramref name="into"/> holds 2 x PointCount values.
        /// </summary>
        public void At(float seconds, float strength, float[] into)
        {
            if (into == null || into.Length != 2 * PointCount) throw new ArgumentException("Two values per point are needed.", nameof(into));
            Array.Clear(into, 0, into.Length);
            foreach (Wave w in _waves)
            {
                double a = 2.0 * Math.PI * w.Turns * (seconds % FigureSway.LoopSeconds) / FigureSway.LoopSeconds;
                float s = strength * (float)Math.Sin(a), c = strength * (float)Math.Cos(a);
                for (int i = 0; i < into.Length; i++) into[i] += w.Sin[i] * s + w.Cos[i] * c;
            }
        }

        private void Fill(SwaySpec spec, int point, float x, float y)
        {
            Add(spec, point, spec.SquashOut * (x - spec.ArtWidth / 2f), spec.SquashDown * (spec.ArtHeight - y), spec.SquashTurns, 0f);
            Add(spec, point, 0f, -spec.Hover, spec.HoverTurns, 0f);

            float free = 1f;
            foreach (SwayZone still in spec.Still) free *= 1f - still.Weight(x, y, out _);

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
                Turn(spec, point, x, y, root, limb.Angle * w * (float)Math.Pow(along, limb.Power), limb.Turns, limb.Lag + limb.Whip * along);
            }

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
                wave = new Wave { Turns = turns, Sin = new float[2 * PointCount], Cos = new float[2 * PointCount] };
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
