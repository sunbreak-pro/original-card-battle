// The shapes of a blow and of a breaking Guard (battle_ui_ux_v2 §5.3): ribbons of light that are pointed at both ends, bright
// along one hard edge, and gone within a few frames of landing. Pure geometry, so `dotnet test` holds it; the View only colours
// the triangles (StrikeCutView).
//
// Departs from the JS (scenes/battle/field/fx.js:151-320): its line, arc and band had one even width and stayed on screen for
// 200 ms after the blow, which read as flat. Koudai-san asked for sharper, quicker blows (2026-12-29).
using System;
using System.Collections.Generic;
using Depiction;

namespace Trial.Battle
{
    /// <summary>One corner of the light: px from the piece's top left, how white it is (0 = the blow's colour) and its alpha.</summary>
    public readonly struct CutVertex
    {
        public readonly float X, Y, White, Alpha;
        public CutVertex(float x, float y, float white, float alpha) { X = x; Y = y; White = white; Alpha = alpha; }
    }

    public sealed class CutMesh
    {
        public readonly List<CutVertex> Vertices = new List<CutVertex>();
        public readonly List<int> Triangles = new List<int>();
        public void Clear() { Vertices.Clear(); Triangles.Clear(); }
    }

    /// <summary>One blow: where it lands and how it is drawn, at any moment of its life.</summary>
    public sealed class StrikeCut
    {
        /// <summary>The light runs out along its own path this long after the blow has landed.</summary>
        public const float AfterMs = 150f;
        public const float SparkMs = 230f;
        public const float ShardMs = 420f;
        private const float StarMs = 120f, StarOpenMs = 25f;

        private readonly StrikeSystem _system;
        private readonly StagePoint _at;
        private readonly int _dir;
        private readonly bool _upward;
        private readonly float _near, _far, _length, _thickness, _landsAt;

        /// <param name="at">The struck chest.</param>
        /// <param name="near">How far the shape may reach towards the striker.</param>
        /// <param name="far">How far it may reach past the chest.</param>
        /// <param name="landsAt">ms from the first light until the blow lands; 0 lands at once.</param>
        /// <param name="upward">The blade comes the other way, from below.</param>
        public StrikeCut(StrikeSystem system, StagePoint at, bool towardLeft, float near, float far, float length, float thickness, float landsAt, bool upward = false)
        {
            _system = system;
            _at = at;
            _dir = towardLeft ? -1 : 1;
            _upward = upward;
            _near = near;
            _far = far;
            _length = length;
            _thickness = thickness;
            _landsAt = Math.Max(1f, landsAt);
        }

        public float TotalMs => _landsAt + Math.Max(AfterMs, SparkMs);

        // ---- the light across a ribbon: half widths from its middle, how white, alpha ----------------------------

        /// <summary>A blade's light: a hard outer edge that falls off softly inwards.</summary>
        private static readonly (float At, float White, float Alpha)[] Edge =
            { (-0.9f, 0f, 0f), (-0.12f, 0f, 0.22f), (-0.04f, 1f, 1f), (0.34f, 1f, 1f), (0.62f, 0.25f, 0.55f), (1.5f, 0f, 0f) };
        private static readonly (float At, float White, float Alpha)[] Core =
            { (-1.9f, 0f, 0f), (-0.7f, 0.1f, 0.3f), (-0.34f, 1f, 1f), (0.34f, 1f, 1f), (0.7f, 0.1f, 0.3f), (1.9f, 0f, 0f) };

        /// <summary>Water: its own colour through the whole width, with one thin line of light on it.</summary>
        private static readonly (float At, float White, float Alpha)[] Flow =
            { (-1.2f, 0f, 0f), (-0.9f, 0f, 0.55f), (0.1f, 0.05f, 0.45f), (0.35f, 0.9f, 0.9f), (0.6f, 0.1f, 0.5f), (1.1f, 0f, 0f) };

        // ---- how wide a ribbon is along its way (0 to 1); all of them end in a point --------------------------------

        private static float Crescent(float u) => (float)Math.Sin(Math.PI * Math.Pow(u, 1.35));
        private static float Leaf(float u) => (float)Math.Sin(Math.PI * u);
        private static float Stream(float u) => (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(u, 1.6)), 0.7);
        private static float Needle(float u)
        {
            if (u < 0.82f) return (float)Math.Pow(u / 0.82f, 1.5);
            float k = (u - 0.82f) / 0.18f;
            return (float)Math.Sqrt(Math.Max(0f, 1f - k * k));
        }

        /// <summary>The sparks: degrees off the blow's own way, length, how far each flies.</summary>
        private static readonly (float Deg, float Length, float Far)[] Sparks =
            { (-58f, 30f, 70f), (-37f, 46f, 110f), (-19f, 34f, 150f), (-6f, 60f, 185f), (9f, 42f, 160f), (24f, 54f, 130f), (43f, 32f, 100f), (66f, 26f, 64f) };

        /// <summary>The light `ms` after its start, into `mesh`.</summary>
        public void Build(float ms, CutMesh mesh)
        {
            mesh.Clear();
            float x = _at.X, y = _at.Y;
            int d = _dir;
            float head = Unit(ms / _landsAt), past = Unit((ms - _landsAt) / AfterMs);
            float tail = 0.96f * Out(past), thin = 1f - 0.75f * past, alpha = 1f - past * past;
            float angle = d > 0 ? 0f : (float)Math.PI, size = 1f;
            var hit = new StagePoint(x - d * 26f, y);
            switch (_system)
            {
                case StrikeSystem.Thrust:
                {
                    float x0 = x - d * _near, x1 = x + d * _far;
                    Ribbon(mesh, s => new StagePoint(Lerp(x0, x1, s), y), tail, head, _thickness * 1.25f * thin, Needle, Core, alpha, 1);
                    break;
                }
                case StrikeSystem.Sweep:
                {
                    Func<float, StagePoint> way = Curve(new StagePoint(x - d * _near, y - 26f), new StagePoint(x + d * _far * 0.35f, y + 74f), new StagePoint(x + d * _far, y - 34f));
                    Ribbon(mesh, way, tail, head, _thickness * 3.1f * thin, Crescent, Edge, alpha, -d);
                    hit = new StagePoint(x - d * 4f, y + 16f);
                    break;
                }
                case StrikeSystem.Strike:
                {
                    // A weight, not a blade: a short push in, then a front of air thrown out past the body.
                    size = 1.15f;
                    if (ms < _landsAt) Line(mesh, new StagePoint(x + d * Lerp(-120f, -26f, head), y), angle, -95f, 12f, 17f, Needle, 0.9f);
                    else
                    {
                        float open = Lerp(50f, 96f, Out(past)), c = x + d * (46f * Out(past) - 20f);
                        Func<float, StagePoint> front = Curve(new StagePoint(c - d * open * 0.45f, y - open), new StagePoint(c + d * open * 0.75f, y), new StagePoint(c - d * open * 0.45f, y + open));
                        Ribbon(mesh, front, 0f, 1f, 30f * thin, Leaf, Edge, alpha, d);
                    }
                    break;
                }
                default:
                {
                    // The chord is held to the reach on both sides, so the cut never crosses a figure standing beside.
                    float r = Math.Max(60f, Math.Min(_length * 0.5f, Math.Min(_near / 0.95f, _far / 0.85f)));
                    Func<float, StagePoint> way = Curve(new StagePoint(x - d * r * 0.95f, y - r * 0.8f), new StagePoint(x + d * r * 0.45f, y - r * 0.5f), new StagePoint(x + d * r * 0.55f, y + r * 0.9f));
                    Ribbon(mesh, way, tail, head, _thickness * 3f * thin, Crescent, Edge, alpha, d);
                    StagePoint mid = way(0.52f);
                    hit = new StagePoint(mid.X - d * 6f, mid.Y);
                    angle = (float)Math.Atan2(1.0, d * 0.62);
                    break;
                }
            }
            if (ms >= _landsAt) Landing(mesh, hit, angle, ms - _landsAt, size);
            if (!_upward) return;
            for (int i = 0; i < mesh.Vertices.Count; i++)
            {
                CutVertex v = mesh.Vertices[i];
                mesh.Vertices[i] = new CutVertex(v.X, 2f * y - v.Y, v.White, v.Alpha);
            }
        }

        /// <summary>The flash where the blow lands and the sparks it throws on.</summary>
        private static void Landing(CutMesh mesh, StagePoint hit, float angle, float ms, float size)
        {
            float gone = Unit(ms / StarMs);
            if (gone < 1f)
            {
                float a = 1f - gone * gone, z = Lerp(0.55f, 1f, Unit(ms / StarOpenMs)) * Lerp(1f, 0.8f, gone) * size, w = z * (1f - 0.6f * gone);
                Line(mesh, hit, angle, -95f * z, 150f * z, 13f * w, Leaf, a);
                Line(mesh, hit, angle + (float)Math.PI / 2f, -70f * z, 70f * z, 10f * w, Leaf, a);
                foreach (float off in new[] { 0.8f, -0.8f }) Line(mesh, hit, angle + off, -40f * z, 40f * z, 7f * z * (1f - gone), Leaf, a);
            }
            float t = Unit(ms / SparkMs);
            if (t >= 1f) return;
            foreach ((float deg, float length, float far) in Sparks)
            {
                float m = (22f + far * Out(t)) * size, half = length * (1f - 0.75f * t) * size / 2f;
                Line(mesh, hit, angle + Radians(deg), m - half, m + half, 3.6f * (1f - 0.7f * t) * size, Needle, 1f - t * t);
            }
        }

        /// <summary>A thrown blade `share` of its way from `from` to `to` (the prototype's cut.js, dart).</summary>
        public static void BuildDart(StagePoint from, StagePoint to, float share, CutMesh mesh)
        {
            mesh.Clear();
            var at = new StagePoint(Lerp(from.X, to.X, share), Lerp(from.Y, to.Y, share));
            Line(mesh, at, (float)Math.Atan2(to.Y - from.Y, to.X - from.X), -150f, 34f, 11f, Needle, 1f);
        }

        public const float SplashMs = 760f, SplashW = 620f, SplashH = 520f;

        /// <summary>
        /// Water that bursts up from the floor at `feet`: a few columns that rise and sink, and drops thrown out of them. The
        /// prototype's big splash (command-battle/game/water.js, splash) with its chances fixed, and lower, for the smaller figures here.
        /// </summary>
        public static void BuildSplash(StagePoint feet, float ms, CutMesh mesh)
        {
            mesh.Clear();
            if (ms < 0f || ms >= SplashMs) return;
            // Each stream lies along the way its water was thrown, so that it bends over and falls: a straight one reads as a spike of ice.
            for (int k = 0; k < 11; k++)
            {
                float aside = (k - 5f) / 5f, now = (ms - k * 29 % 40) / 1000f;
                float up = 1700f * (1f - 0.42f * Math.Abs(aside)) * (0.74f + k * 7 % 5 * 0.065f), vx = aside * 230f + (k * 13 % 7 - 3f) * 14f;
                float lands = up / 2600f, head = Math.Min(now, lands), tail = Math.Max(0f, now - 0.17f);
                if (head - tail <= 0.01f) continue;
                StagePoint Way(float u)
                {
                    float s = Lerp(tail, head, u);
                    return new StagePoint(feet.X + aside * 70f + vx * s, feet.Y - up * s + 2600f * s * s);
                }
                Ribbon(mesh, Way, 0f, 1f, (7f + k * 5 % 4 * 2f) * (1f - 0.9f * ms / SplashMs), Stream, Flow, Unit(1.7f - 2.4f * ms / SplashMs), 1);
            }
            for (int k = 0; k < 44; k++)
            {
                float s = (ms - k * 17 % 50) / 1000f;
                if (s <= 0f) continue;
                float way = k * 37 % 89 / 44f - 1f, up = 1150f * (0.3f + 0.7f * (k * 53 % 97 / 96f));
                float vx = way * 300f, x = feet.X + way * 110f + vx * s, y = feet.Y - up * s + 1500f * s * s, vy = -up + 3000f * s;
                if (y > feet.Y) continue;
                float l = Math.Max(5f, Math.Min(30f, 0.022f * (float)Math.Sqrt(vx * vx + vy * vy)));
                Line(mesh, new StagePoint(x, y), (float)Math.Atan2(vy, vx), -l, 0f, 5f + k % 4 * 2f, Leaf, Unit(1.3f - 1.3f * ms / SplashMs));
            }
        }

        /// <summary>A Guard that breaks: slivers thrown out from the shield at `at`, carried on the way the blow was going.</summary>
        public static void BuildShards(StagePoint at, bool towardLeft, float ms, CutMesh mesh)
        {
            mesh.Clear();
            float t = Unit(ms / ShardMs);
            if (ms < 0f || t >= 1f) return;
            float q = Out(t), slim = 1f - 0.5f * t;
            var from = new StagePoint(at.X + (towardLeft ? -26f : 26f) * q, at.Y + 90f * t * t);
            for (int k = 0; k < 14; k++)
            {
                float turn = Radians(k * 360f / 14f + k * 53 % 17) + (k % 2 == 0 ? -0.36f : 0.36f) * t;
                float m = 26f + (60f + k * 37 % 70) * q, half = (16f + k * 29 % 22) * slim / 2f;
                Line(mesh, from, turn, m - half, m + half, (4f + k % 3 * 2f) * slim, Leaf, 1f - t * t);
            }
        }

        // ---- ribbons ------------------------------------------------------------------------------------------------

        private static void Line(CutMesh mesh, StagePoint from, float angle, float start, float end, float width, Func<float, float> taper, float alpha)
        {
            float c = (float)Math.Cos(angle), s = (float)Math.Sin(angle);
            Ribbon(mesh, t => new StagePoint(from.X + c * Lerp(start, end, t), from.Y + s * Lerp(start, end, t)), 0f, 1f, width, taper, Core, alpha, 1, 10);
        }

        /// <summary>The stretch s0 to s1 of `way`. `side` turns the band over: 1 lays its positive half to the right of a path that runs down.</summary>
        private static void Ribbon(CutMesh mesh, Func<float, StagePoint> way, float s0, float s1, float width, Func<float, float> taper,
            (float At, float White, float Alpha)[] band, float alpha, int side, int steps = 22)
        {
            if (!(s1 - s0 > 0.001f) || !(width > 0f) || !(alpha > 0f)) return;
            // A stretch that is running out narrows with its length, or its last piece would be a wedge.
            width *= (float)Math.Sqrt(s1 - s0);
            int first = mesh.Vertices.Count, n = band.Length;
            for (int i = 0; i <= steps; i++)
            {
                float u = (float)i / steps, s = Lerp(s0, s1, u);
                StagePoint p = way(s), q = way(s + 0.01f);
                float dx = q.X - p.X, dy = q.Y - p.Y, l = (float)Math.Sqrt(dx * dx + dy * dy);
                if (!(l > 0f)) l = 1f;
                float half = width * taper(u) * side;
                foreach ((float at, float white, float a) in band)
                    mesh.Vertices.Add(new CutVertex(p.X - dy / l * at * half, p.Y + dx / l * at * half, white, a * alpha));
                if (i == 0) continue;
                for (int j = 1; j < n; j++)
                {
                    int here = first + i * n + j, before = here - n;
                    mesh.Triangles.Add(before - 1); mesh.Triangles.Add(before); mesh.Triangles.Add(here - 1);
                    mesh.Triangles.Add(here - 1); mesh.Triangles.Add(before); mesh.Triangles.Add(here);
                }
            }
        }

        private static Func<float, StagePoint> Curve(StagePoint a, StagePoint bend, StagePoint b) => s =>
        {
            float r = 1f - s;
            return new StagePoint(r * r * a.X + 2f * r * s * bend.X + s * s * b.X, r * r * a.Y + 2f * r * s * bend.Y + s * s * b.Y);
        };

        private static float Unit(float v) => Math.Max(0f, Math.Min(1f, v));
        private static float Out(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
        private static float Radians(float deg) => deg * (float)Math.PI / 180f;
    }
}
