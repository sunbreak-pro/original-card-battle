// The drawn line under the buttons: a stroke like a sword's cut from each joined technique to the next, gold where a found chain
// runs, a loose end to the pointer, and a light that runs along it as it is let go. The part that leads to a 流派's own technique is
// no stroke but that school's thread, drawn where no button covers it: a haze of shadow with a violet thread, grains of iron, a thin
// stream, small flames (2027-01-02 Koudai-san). The look and the times are the prototype's (command-battle/game/chain.js).
using System;
using System.Collections.Generic;
using Depiction;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    /// <summary>The middle of a joined technique's button and its 流派 ("" for a shared one).</summary>
    public readonly struct StrokePoint
    {
        public readonly Vec2 At;
        public readonly string Lineage;

        public StrokePoint(StagePoint at, string lineage)
        {
            At = new Vec2(at.X, at.Y);
            Lineage = lineage;
        }
    }

    public sealed class CommandStroke
    {
        private enum Rope { None, Shadow, Iron, Water, Fire }

        /// <summary>Sparks thrown at the join, and how far.</summary>
        private sealed class Hand
        {
            public Rgba Color, Hot;
            public Rope Rope;
            public float Far = 20f;
            public int Sparks;
        }

        private static readonly Hand Plain = new Hand { Color = Rgba.Hex(0xf4e6c4), Hot = Rgba.Hex(0xf4e6c4), Sparks = 7 };
        private static readonly Dictionary<string, Hand> Hands = new Dictionary<string, Hand>
        {
            ["shadow"] = new Hand { Color = Rgba.Hex(0x7a62d0), Hot = Rgba.Hex(0x8f7ad6), Rope = Rope.Shadow, Sparks = 4 },
            ["iron"] = new Hand { Color = Rgba.Hex(0xa9b6bf), Hot = Rgba.Hex(0xf2f6f8), Rope = Rope.Iron, Sparks = 5 },
            ["water"] = new Hand { Color = Rgba.Hex(0x4fc0b8), Hot = Rgba.Hex(0xdcfff9), Rope = Rope.Water },
            ["moon"] = new Hand { Color = Rgba.Hex(0xf0642e), Hot = Rgba.Hex(0xffe9b0), Rope = Rope.Fire, Sparks = 5, Far = 34f },
        };

        private static Hand HandOf(string lineage) => Hands.TryGetValue(lineage, out Hand own) ? own : Plain;

        private const float SparkMs = 300f;
        private const float JoinMs = 150f, RingMs = 280f, GildMs = 90f, RunMs = 260f, FadeMs = 180f;
        private static readonly Rgba Dark = Rgba.Hex(0x0a0c0a), Bone = Rgba.Hex(0xddd5c0), Gold = Rgba.Hex(0xf0a93c), Bright = Rgba.Hex(0xfff3cf),
            Loose = Rgba.Hex(0xe9e2cf), Gem = Rgba.Hex(0xffc861), Spark = Rgba.Hex(0xfffbe8);

        private readonly VectorGraphic _fire, _graphic;
        private readonly Func<float> _now;
        private readonly List<(Vec2 At, float Since, string Lineage)> _points = new List<(Vec2, float, string)>();
        private readonly List<(ChainMark Mark, float Since)> _marks = new List<(ChainMark, float)>();
        private Vec2? _tail;
        private float _freed = -1f;
        private bool _live;

        public CommandStroke(RectTransform layer, Func<float> now)
        {
            _now = now;
            _fire = VectorGraphic.Draw(layer, 0f, 0f, L.W, L.H, (mesh, box, feather) => PaintEmbers(mesh), "command-stroke-fire");
            _fire.ScreenBlend = true;
            _graphic = VectorGraphic.Draw(layer, 0f, 0f, L.W, L.H, (mesh, box, feather) => Paint(mesh), "command-stroke");
        }

        public void Set(IReadOnlyList<StrokePoint> points, IReadOnlyList<ChainMark> marks, Vec2? tail)
        {
            if (_freed >= 0f) Clear();
            float now = _now();
            if (_points.Count > points.Count) _points.RemoveRange(points.Count, _points.Count - points.Count);
            for (int i = 0; i < points.Count; i++)
            {
                if (i == _points.Count) _points.Add((points[i].At, now, points[i].Lineage));
                else if (!_points[i].At.Equals(points[i].At)) _points[i] = (points[i].At, now, points[i].Lineage);
            }
            var kept = new List<(ChainMark, float)>();
            foreach (ChainMark m in marks)
            {
                int old = _marks.FindIndex(k => k.Mark.Id == m.Id && k.Mark.To == m.To);
                kept.Add((m, old >= 0 ? _marks[old].Since : now));
            }
            _marks.Clear();
            _marks.AddRange(kept);
            _tail = tail;
            _live = true;
        }

        /// <summary>The line is let go: a light runs along it and it fades.</summary>
        public void Release()
        {
            _tail = null;
            if (_points.Count > 0) _freed = _now();
            _live = true;
        }

        public void Clear()
        {
            _points.Clear();
            _marks.Clear();
            _tail = null;
            _freed = -1f;
            _live = true;
        }

        public void Frame()
        {
            if (!_live || !_graphic) return;
            if (_freed >= 0f && _now() - _freed > RunMs + FadeMs) Clear();
            _live = _points.Count > 0;
            _fire.SetGeometryDirty();
            _graphic.SetGeometryDirty();
        }

        public void Destroy()
        {
            foreach (VectorGraphic part in new[] { _fire, _graphic }) if (part) Ui.Remove(part);
        }

        private static float Out(float t) => 1f - (float)Math.Pow(1f - Mathf.Clamp01(t), 3);

        private static Vec2 On(Vec2 a, Vec2 b, float t)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y, l = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy)), k = Math.Min(14f, l * .09f), u = 1f - t;
            float cx = (a.X + b.X) / 2f - dy / l * k, cy = (a.Y + b.Y) / 2f + dx / l * k;
            return new Vec2(u * u * a.X + 2f * u * t * cx + t * t * b.X, u * u * a.Y + 2f * u * t * cy + t * t * b.Y);
        }

        private static Rgba Fade(Rgba c, float a) => new Rgba(c.R, c.G, c.B, c.A * a);

        /// <summary>Thin at both ends, full in the middle.</summary>
        private static void Cut(MeshBuilder mesh, Vec2 a, Vec2 b, float to, float w, Rgba color)
        {
            if (to < .01f) return;
            const int n = 14;
            float dx = b.X - a.X, dy = b.Y - a.Y;
            w *= Math.Min(1f, .45f + (float)Math.Sqrt(dx * dx + dy * dy) / 220f);
            int last = -1;
            for (int i = 0; i <= n; i++)
            {
                float t = to * i / n, h = w * (.3f + .7f * (float)Math.Sin(Math.PI * i / n));
                Vec2 p = On(a, b, t), q = On(a, b, t + .01f);
                float l = Math.Max(.001f, (float)Math.Sqrt((q.X - p.X) * (q.X - p.X) + (q.Y - p.Y) * (q.Y - p.Y))), nx = -(q.Y - p.Y) / l * h, ny = (q.X - p.X) / l * h;
                int v = mesh.AddVertex(new Vec2(p.X + nx, p.Y + ny), color);
                mesh.AddVertex(new Vec2(p.X - nx, p.Y - ny), color);
                if (last >= 0)
                {
                    mesh.AddTri(last, last + 1, v);
                    mesh.AddTri(last + 1, v + 1, v);
                }
                last = v;
            }
        }

        // Every part of a thread is a function of the time, so nothing is kept between frames. `gold`: how far the line has become part
        // of a 派生技: the shadow and the iron turn to gold, the fire grows.
        private const float CalmMs = 400f, LooseAlpha = .75f;

        /// <summary>A little of the thread goes under the buttons' edges.</summary>
        private const float Lap = 7f;
        private const int MostSpots = 220, MostVertices = 60000;

        private static readonly Puff Haze = new Puff(.45f, Of(126, 92, 214, .55f), Of(88, 58, 172, .34f), Of(56, 32, 124, 0f)), Murk = new Puff(.5f, Of(20, 10, 44, .85f), Of(26, 14, 56, .45f), Of(30, 16, 64, 0f)),
            Warm = new Puff(.5f, Of(255, 190, 96, .5f), Of(247, 170, 68, .25f), Of(240, 150, 40, 0f)), Ember = new Puff(.5f, Of(255, 110, 24, .8f), Of(210, 44, 8, .4f), Of(140, 16, 0, 0f)),
            Flying = new Puff(.4f, Of(255, 248, 210, 1f), Of(255, 180, 60, .9f), Of(255, 90, 10, 0f)), Drop = new Puff(.8f, Of(168, 239, 233, 1f), Of(168, 239, 233, 1f), Of(168, 239, 233, 0f));

        private static Rgba Of(float r, float g, float b, float a) => new Rgba(r / 255f, g / 255f, b / 255f, a);

        private sealed class Puff
        {
            public readonly float Knee;
            public readonly Rgba Mid, Ring, Rim;

            public Puff(float knee, Rgba mid, Rgba ring, Rgba rim)
            {
                (Knee, Mid, Ring, Rim) = (knee, mid, ring, rim);
            }
        }

        /// <summary>One of the three rows of flames: a leaf that bends to its tip, on the prototype's 64 x 128 picture.</summary>
        private sealed class Tongue
        {
            public readonly float High, Wide, Foot, Fat, Knee, Alpha;
            public readonly Rgba Low, Mid, Tip;
            public readonly float[] Bends;

            public Tongue(float high, float wide, float foot, float fat, float knee, float alpha, Rgba low, Rgba mid, Rgba tip, params float[] bends)
            {
                (High, Wide, Foot, Fat, Knee, Alpha, Low, Mid, Tip, Bends) = (high, wide, foot, fat, knee, alpha, low, mid, tip, bends);
            }
        }

        private static readonly Tongue Red = new Tongue(36f, 19f, 5f, 19f, .45f, .75f, Of(216, 48, 6, .95f), Of(228, 66, 10, .9f), Of(150, 20, 0, .25f), -15f, 11f, -6f, 16f),
            Golden = new Tongue(21f, 13f, 3f, 14f, .5f, .7f, Of(255, 196, 70, 1f), Of(255, 138, 26, .95f), Of(240, 80, 10, .2f), -11f, 9f, -5f, 12f),
            Pale = new Tongue(8f, 11f, 1f, 9f, .55f, .55f, Of(255, 255, 236, 1f), Of(255, 232, 140, .95f), Of(255, 190, 60, .1f), -6f, 5f, -3f, 7f);

        /// <summary>A point of a thread: where, the way across it, how far along, and how full it is (less at both ends).</summary>
        private readonly struct Spot
        {
            public readonly float X, Y, Nx, Ny, S, Full;

            public Spot(float x, float y, float nx, float ny, float s, float full)
            {
                (X, Y, Nx, Ny, S, Full) = (x, y, nx, ny, s, full);
            }
        }

        private static readonly List<Spot> Spots = new List<Spot>();

        private static bool Under(Vec2 button, Vec2 p) =>
            Math.Abs(p.X - button.X) < CommandLayout.TileW / 2f - Lap && Math.Abs(p.Y - button.Y) < CommandLayout.TileH / 2f - Lap;

        /// <summary>The part of the way no button covers, as points about `step` apart.</summary>
        private static List<Spot> Open(Vec2 a, Vec2 b, bool toButton, float grown, float step)
        {
            const int m = 90;
            Spots.Clear();
            int i = 0, j = m;
            while (i < m && Under(a, On(a, b, (float)i / m))) i++;
            while (toButton && j > i && Under(b, On(a, b, (float)j / m))) j--;
            float from = (float)i / m, to = Math.Min(grown, (float)j / m);
            if (to <= from) return Spots;
            float len = Length(a, b) * (to - from);
            int n = Mathf.Clamp(Mathf.RoundToInt(len / step), 1, MostSpots);
            for (int k = 0; k <= n; k++)
            {
                float v = from + (to - from) * k / n;
                Vec2 p = On(a, b, v), q = On(a, b, v + .01f);
                float l = Math.Max(.001f, Length0(p, q));
                Spots.Add(new Spot(p.X, p.Y, -(q.Y - p.Y) / l, (q.X - p.X) / l, k * len / n, Math.Min(1f, .35f + .3f * Math.Min(k, n - k))));
            }
            return Spots;
        }

        private static void Thread(MeshBuilder mesh, Rope rope, Vec2 a, Vec2 b, bool toButton, float grown, float gold, float alpha, float ms)
        {
            int seed = Mathf.RoundToInt(a.X * 3f + b.X);
            switch (rope)
            {
                case Rope.Shadow: Shadow(mesh, Open(a, b, toButton, grown, 6f), seed, gold, alpha, ms); break;
                case Rope.Iron: Iron(mesh, Open(a, b, toButton, grown, 10.5f), seed, gold, alpha, ms); break;
                case Rope.Water: Water(mesh, Open(a, b, toButton, grown, 4f), seed, gold, alpha, ms); break;
                case Rope.Fire: Fire(mesh, Open(a, b, toButton, grown, 7f), seed, gold, alpha, ms); break;
            }
        }

        private float ThreadMs => CssTime.ReducedMotion ? CalmMs : _now() % 1e6f;

        /// <summary>The fire's own light and its sparks, which brighten what is under them.</summary>
        private void PaintEmbers(MeshBuilder mesh)
        {
            if (_points.Count == 0) return;
            float now = _now(), ms = ThreadMs, fade = FadeAt(now);
            Vec2 end = _points[_points.Count - 1].At;
            if (_tail.HasValue && HandOf(_points[_points.Count - 1].Lineage).Rope == Rope.Fire) Embers(mesh, Open(end, _tail.Value, false, 1f, 7f), 0f, LooseAlpha, ms);
            for (int i = 1; i < _points.Count; i++)
                if (HandOf(_points[i].Lineage).Rope == Rope.Fire)
                    Embers(mesh, Open(_points[i - 1].At, _points[i].At, true, Out((now - _points[i].Since) / JoinMs), 7f), Gild(i, now), fade, ms);
        }

        private static void Dot(MeshBuilder mesh, Puff puff, float x, float y, float w, float h, float alpha)
        {
            if (alpha <= .01f || mesh.VertexCount > MostVertices) return;
            const int n = 9;
            alpha = Math.Min(1f, alpha);
            Rgba ring = Fade(puff.Ring, alpha), rim = Fade(puff.Rim, alpha);
            int mid = mesh.AddVertex(new Vec2(x, y), Fade(puff.Mid, alpha));
            for (int i = 0; i <= n; i++)
            {
                float a = 2f * Mathf.PI * i / n, c = Mathf.Cos(a) * w / 2f, s = Mathf.Sin(a) * h / 2f;
                int v = mesh.AddVertex(new Vec2(x + c * puff.Knee, y + s * puff.Knee), ring);
                mesh.AddVertex(new Vec2(x + c, y + s), rim);
                if (i == 0) continue;
                mesh.AddTri(mid, v - 2, v);
                mesh.AddTri(v - 2, v - 1, v);
                mesh.AddTri(v - 1, v + 1, v);
            }
        }

        private static float Seed(int i)
        {
            double v = Math.Sin(i * 127.1 + 11.7) * 43758.5453;
            return (float)(v - Math.Floor(v));
        }

        /// <summary>Seed between two whole numbers, smoothly.</summary>
        private static float Soft(float v)
        {
            int i = Mathf.FloorToInt(v);
            float f = v - i;
            return Seed(i) + (Seed(i + 1) - Seed(i)) * f * f * (3f - 2f * f);
        }

        private static float Length0(Vec2 a, Vec2 b)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        private static float Length(Vec2 a, Vec2 b) => Math.Max(1f, Length0(a, b));

        private static float FireSize(float gold) => .66f + .16f * gold;

        private static void Embers(MeshBuilder mesh, List<Spot> way, float gold, float alpha, float ms)
        {
            float big = FireSize(gold);
            for (int i = 0; i < way.Count; i += 2) Dot(mesh, Ember, way[i].X, way[i].Y - 4f, 40f * big, 34f * big, alpha * .3f);
            for (int i = 1; i < way.Count; i += 5)
            {
                float v = (ms / (900f + 500f * Seed(i + 5)) + Seed(i + 9)) % 1f;
                Dot(mesh, Flying, way[i].X + Mathf.Sin(ms / 190f + i) * 6f * v, way[i].Y - 6f - v * 24f, 3.4f, 3.4f, alpha * .8f * (1f - v));
            }
        }

        private static void Fire(MeshBuilder mesh, List<Spot> way, int seed, float gold, float alpha, float ms)
        {
            float big = FireSize(gold);
            foreach (Tongue row in new[] { Red, Golden, Pale })
            {
                float high = row.High + (row == Pale ? 4f * gold : 0f);
                for (int i = 0; i < way.Count; i++)
                {
                    Spot q = way[i];
                    float s = Seed(i * 3 + seed + (int)row.High), gust = Soft(i / 3f + seed - ms / 420f);
                    float h = high * big * q.Full * (.3f + .55f * Soft(ms / (130f + 70f * s) + i * 7.3f + row.High) + .6f * gust * gust);
                    Lick(mesh, row, row.Bends[(i + seed) & 3], new Vec2(q.X + (s - .5f) * 5f, q.Y + row.Foot * big), row.Wide * big, h, Mathf.Sin(ms / 240f + i * .55f) * .16f + (s - .5f) * .3f, alpha * row.Alpha);
                }
            }
        }

        private static readonly float[] LickRows = { 0f, .3f, .6f, .82f, 1f };

        private static void Lick(MeshBuilder mesh, Tongue row, float bend, Vec2 foot, float w, float h, float lean, float alpha)
        {
            if (mesh.VertexCount > MostVertices) return;
            float cos = Mathf.Cos(lean), sin = Mathf.Sin(lean);
            int last = -1;
            void Across(float left, float right, float y)
            {
                float up = (126f - y) / 122f, soft = (right - left) * .16f + .6f;
                Rgba ink = Fade(up < row.Knee ? Rgba.LerpStraight(row.Low, row.Mid, up / row.Knee) : Rgba.LerpStraight(row.Mid, row.Tip, Math.Min(1f, (up - row.Knee) / (1f - row.Knee))), alpha), none = Fade(ink, 0f);
                int At(float x, Rgba c)
                {
                    float px = (x / 64f - .5f) * w, py = -h + y / 128f * 1.06f * h;
                    return mesh.AddVertex(new Vec2(foot.X + px * cos - py * sin, foot.Y + px * sin + py * cos), c);
                }
                int v = At(left - soft, none);
                At(left + soft * .5f, ink);
                At(right - soft * .5f, ink);
                At(right + soft, none);
                if (last >= 0)
                    for (int k = 0; k < 3; k++)
                    {
                        mesh.AddTri(last + k, last + k + 1, v + k);
                        mesh.AddTri(last + k + 1, v + k + 1, v + k);
                    }
                last = v;
            }
            float Curve(float from, float c1, float c2, float to, float t)
            {
                float u = 1f - t;
                return u * u * u * from + 3f * u * u * t * c1 + 3f * u * t * t * c2 + t * t * t * to;
            }
            foreach (float t in LickRows)
                Across(Curve(32f + bend, 30f - .4f * bend, 32f - 1.5f * row.Fat, 32f - row.Fat, t), Curve(32f + bend, 36f + bend, 32f + 1.3f * row.Fat, 32f + row.Fat, t), Curve(4f, 45f, 72f, 104f, t));
            Across(32f - .45f * row.Fat, 32f + .45f * row.Fat, 118f);
        }

        /// <summary>A thin haze like the one 影踏み leaves: it drifts along the way, thickens and thins and lets go upwards, with a fine thread in it.</summary>
        private static void Shadow(MeshBuilder mesh, List<Spot> way, int seed, float gold, float alpha, float ms)
        {
            bool gilt = gold > .05f;
            for (int i = 0; i < way.Count; i++)
            {
                Spot q = way[i];
                float w = Mathf.Sin(q.S / 26f - ms / 620f + seed) * 3f, thick = Soft(i * .32f + seed - ms / 640f), k = (.45f + .75f * thick) * q.Full, x = q.X + q.Nx * w, y = q.Y + q.Ny * w;
                Dot(mesh, Haze, x, y, 38f * k + 8f, 27f * k + 6f, alpha * (.35f + .6f * thick));
                Dot(mesh, Murk, x, y, 17f * k + 4f, 11f * k + 3f, alpha * .6f * thick);
                if (gilt) Dot(mesh, Warm, x, y, 15f * k, 10f * k, alpha * .42f * Math.Min(1f, gold));
            }
            for (int i = 1; i < way.Count; i += 2)
            {
                float v = (ms / (1700f + 900f * Seed(i + 5)) + Seed(i + 9)) % 1f, k = 14f + 20f * v;
                Dot(mesh, Haze, way[i].X + Mathf.Sin(ms / 700f + i) * 9f * v, way[i].Y - 3f - 17f * v, k * 1.4f, k, alpha * .6f * Mathf.Sin(Mathf.PI * v));
            }
            void Strand(float w, int color, float a, float sway, float phase)
            {
                Rgba ink = Fade(Rgba.Hex(color), alpha * a);
                int last = -1;
                foreach (Spot q in way)
                {
                    float o = (Mathf.Sin(q.S / 21f - ms / 430f + seed + phase) + .5f * Mathf.Sin(q.S / 9f + ms / 610f + phase)) * sway;
                    last = Across(mesh, last, q, o + w / 2f, o - w / 2f, ink);
                }
            }
            Strand(1f, gilt ? 0xd9a860 : 0x7d5ce0, .7f, 4.2f, 2.4f);
            Strand(5f, gilt ? 0xc98a30 : 0x7a4cf0, .3f, 2.6f, 0f);
            Strand(1.7f, gilt ? 0xffdc9a : 0xb79cff, .95f, 2.6f, 0f);
        }

        /// <summary>The next pair of a band's edges, `left` and `right` px across the way.</summary>
        private static int Across(MeshBuilder mesh, int last, Spot q, float left, float right, Rgba ink)
        {
            int v = mesh.AddVertex(new Vec2(q.X + q.Nx * left, q.Y + q.Ny * left), ink);
            mesh.AddVertex(new Vec2(q.X + q.Nx * right, q.Y + q.Ny * right), ink);
            if (last >= 0) Quad(mesh, last, v);
            return v;
        }

        private static readonly List<Vec2> Grain = new List<Vec2>(), Facet = new List<Vec2>(), Scrap = new List<Vec2>();

        /// <summary>Small angular grains on a thread, no two cut alike; a glint runs along them now and then.</summary>
        private static void Iron(MeshBuilder mesh, List<Spot> way, int seed, float gold, float alpha, float ms)
        {
            bool gilt = gold > .05f;
            int last = -1;
            foreach (Spot q in way) last = Across(mesh, last, q, .8f, -.8f, Fade(Rgba.Hex(0x4c565c), alpha * .8f));
            Rgba dark = Fade(Rgba.Hex(0x0b0e10), alpha), side = Fade(Rgba.Hex(gilt ? 0xa07a3c : 0x66727a), alpha), lit = Fade(Rgba.Hex(gilt ? 0xf3cf86 : 0xaebac1), alpha), foot = Fade(Rgba.Hex(0x2c3439), alpha * .6f);
            for (int i = 0; i < way.Count; i++)
            {
                Spot q = way[i];
                float Own(int k) => Seed(i * 7 + k + seed);
                float r = 4.1f + 1.5f * Own(1) + .5f * Math.Min(1f, gold), turn = Own(3) * 6.3f;
                int n = Own(2) > .5f ? 6 : 5;
                void Cut(float grow)
                {
                    Grain.Clear();
                    for (int k = 0; k < n; k++)
                    {
                        float w = turn + Mathf.PI * 2f * (k + .3f * Own(k + 10)) / n;
                        Grain.Add(new Vec2(q.X + Mathf.Cos(w) * (r * 1.08f + grow), q.Y + Mathf.Sin(w) * (r * .95f + grow)));
                    }
                }
                Cut(1.4f);
                Fan(mesh, Grain, dark);
                Cut(0f);
                Fan(mesh, Grain, side);
                var mid = new Vec2(q.X + r * (Own(4) - .2f), q.Y - r * .1f);
                Facet.Clear();
                Facet.AddRange(Grain);
                Keep(Facet, mid, new Vec2(q.X + r * 1.3f, q.Y - r * 1.3f));
                Keep(Facet, new Vec2(q.X - r * 1.3f, q.Y + r * .35f), mid);
                Fan(mesh, Facet, lit);
                Facet.Clear();
                Facet.AddRange(Grain);
                Keep(Facet, new Vec2(q.X + r, q.Y + r * .45f), new Vec2(q.X - r, q.Y + r * .45f));
                Fan(mesh, Facet, foot);
                float glint = 1f - Math.Abs((ms / 9f + seed * 31f) % 520f - q.S) / 16f;
                if (glint > 0f) Fan(mesh, Grain, Fade(Rgba.White, alpha * glint));
            }
        }

        /// <summary>Cuts a convex shape along the line from a to b and keeps what is above it as it runs to the right.</summary>
        private static void Keep(List<Vec2> shape, Vec2 a, Vec2 b)
        {
            float Side(Vec2 p) => (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);
            Scrap.Clear();
            for (int i = 0; i < shape.Count; i++)
            {
                Vec2 p = shape[i], q = shape[(i + 1) % shape.Count];
                float s = Side(p), t = Side(q);
                if (s <= 0f) Scrap.Add(p);
                if (s < 0f && t > 0f || s > 0f && t < 0f) Scrap.Add(new Vec2(p.X + (q.X - p.X) * s / (s - t), p.Y + (q.Y - p.Y) * s / (s - t)));
            }
            shape.Clear();
            shape.AddRange(Scrap);
        }

        private static void Fan(MeshBuilder mesh, List<Vec2> shape, Rgba ink)
        {
            if (shape.Count < 3 || mesh.VertexCount > MostVertices) return;
            int first = mesh.VertexCount;
            foreach (Vec2 p in shape) mesh.AddVertex(p, ink);
            for (int i = 2; i < shape.Count; i++) mesh.AddTri(first, first + i - 1, first + i);
        }

        /// <summary>One thin stream: its edges swell and narrow as it runs, light lies on its upper side, and a few drops leave it.</summary>
        private static void Water(MeshBuilder mesh, List<Spot> way, int seed, float gold, float alpha, float ms)
        {
            bool gilt = gold > .05f;
            float Sway(Spot q) => Mathf.Sin(q.S / 19f - ms / 210f + seed) * 3.2f * q.Full;
            float Half(Spot q) => (2.3f + 2.1f * Soft(q.S / 13f - ms / 170f + seed)) * (.5f + .5f * q.Full);
            void Fill(float grow, int color, float a)
            {
                int last = -1;
                foreach (Spot q in way) last = Across(mesh, last, q, Sway(q) + Half(q) + grow, Sway(q) - Half(q) - grow, Fade(Rgba.Hex(color), alpha * a));
            }
            Fill(2.6f, 0x2f8f96, .28f);
            Fill(0f, gilt ? 0x6fb3a0 : 0x3aa7a8, .85f);
            Rgba light = Fade(Rgba.Hex(gilt ? 0xffe2a0 : 0xd9fbf6), alpha * .85f);
            int lit = -1;
            foreach (Spot q in way)
            {
                float o = Sway(q) - .4f * Half(q);
                lit = Soft(q.S / 15f - ms / 170f + 40f + seed) > .36f ? Across(mesh, lit, q, o + .6f, o - .6f, light) : -1;
            }
            for (int i = 4; i < way.Count; i += 9)
            {
                float v = (ms / (800f + 500f * Seed(i)) + Seed(i + 3)) % 1f, z = 1.9f * (1f - v * .5f), o = Sway(way[i]);
                Dot(mesh, Drop, way[i].X + way[i].Nx * o + (Seed(i + 6) - .5f) * 20f * v, way[i].Y + way[i].Ny * o - 20f * v + 30f * v * v, 2f * z * .85f + .8f, 2f * z * 1.15f + .8f, alpha * .8f * (1f - v));
            }
        }

        /// <summary>Between two pairs of vertices, each pair added together.</summary>
        private static void Quad(MeshBuilder mesh, int last, int v)
        {
            mesh.AddTri(last, last + 1, v);
            mesh.AddTri(last + 1, v + 1, v);
        }

        /// <summary>The shape that opens where a technique joins: a crescent, a square frame, ripples, or the plain ring.</summary>
        private static void Greet(MeshBuilder mesh, Vec2 p, string lineage, float t)
        {
            float r = 6f + 24f * Out(t), w = 2.5f * (1f - t) + .5f;
            Rgba color = Fade(HandOf(lineage).Hot, (1f - t) * .8f);
            switch (lineage)
            {
                case "shadow":
                    Arc(mesh, p, r, r, w, -2.2f, .6f, color);
                    Arc(mesh, new Vec2(p.X - 7f, p.Y + 3f), r - 3f, r - 3f, w, -2f, .3f, color);
                    break;
                case "iron":
                    var box = new[] { new Vec2(p.X - r, p.Y - r * .7f), new Vec2(p.X + r, p.Y - r * .7f), new Vec2(p.X + r, p.Y + r * .7f), new Vec2(p.X - r, p.Y + r * .7f) };
                    for (int i = 0; i < 4; i++) Line(mesh, box[i], box[(i + 1) % 4], w * 1.8f, color);
                    break;
                case "water":
                    foreach (float k in new[] { 1.5f, .9f, .4f }) Arc(mesh, p, r * k * 1.3f, r * k * .6f, w, 0f, 2f * Mathf.PI, color);
                    break;
                default:
                    Arc(mesh, p, r, r, w, 0f, 2f * Mathf.PI, color);
                    break;
            }
        }

        private static void Sparks(MeshBuilder mesh, Vec2 p, Hand hand, float t, int seed)
        {
            for (int i = 0; i < hand.Sparks; i++)
            {
                float a = Mathf.PI * 2f * (i + Scatter(seed, i) * .6f) / hand.Sparks, far = hand.Far * (.6f + Scatter(seed + 7, i) * .6f);
                float r = 6f + far * Out(t), c = Mathf.Cos(a), s = Mathf.Sin(a), to = r + 9f * (1f - t);
                Line(mesh, new Vec2(p.X + c * r, p.Y + s * r), new Vec2(p.X + c * to, p.Y + s * to), 2f, Fade(hand.Color, 1f - t));
            }
        }

        // The same spark goes the same way in every frame.
        private static float Scatter(int seed, int i)
        {
            float v = Mathf.Sin(seed * 12.9898f + i * 78.233f) * 43758.55f;
            return v - Mathf.Floor(v);
        }

        private static void Line(MeshBuilder mesh, Vec2 a, Vec2 b, float w, Rgba color)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y, l = Math.Max(.001f, (float)Math.Sqrt(dx * dx + dy * dy)), hx = -dy / l * w / 2f, hy = dx / l * w / 2f;
            int v = mesh.AddVertex(new Vec2(a.X + hx, a.Y + hy), color);
            mesh.AddVertex(new Vec2(a.X - hx, a.Y - hy), color);
            mesh.AddVertex(new Vec2(b.X + hx, b.Y + hy), color);
            mesh.AddVertex(new Vec2(b.X - hx, b.Y - hy), color);
            mesh.AddTri(v, v + 1, v + 2);
            mesh.AddTri(v + 1, v + 3, v + 2);
        }

        private static void Diamond(MeshBuilder mesh, Vec2 p, float r, Rgba color)
        {
            int v = mesh.AddVertex(new Vec2(p.X, p.Y - r), color);
            mesh.AddVertex(new Vec2(p.X + r, p.Y), color);
            mesh.AddVertex(new Vec2(p.X, p.Y + r), color);
            mesh.AddVertex(new Vec2(p.X - r, p.Y), color);
            mesh.AddTri(v, v + 1, v + 2);
            mesh.AddTri(v, v + 2, v + 3);
        }

        private static void Arc(MeshBuilder mesh, Vec2 p, float rx, float ry, float w, float from, float to, Rgba color)
        {
            const int n = 28;
            int first = mesh.VertexCount;
            for (int i = 0; i <= n; i++)
            {
                float a = from + (to - from) * i / n, c = Mathf.Cos(a), s = Mathf.Sin(a);
                int v = mesh.AddVertex(new Vec2(p.X + c * (rx - w / 2f), p.Y + s * (ry - w / 2f)), color);
                mesh.AddVertex(new Vec2(p.X + c * (rx + w / 2f), p.Y + s * (ry + w / 2f)), color);
                if (v == first) continue;
                mesh.AddTri(v - 2, v - 1, v);
                mesh.AddTri(v - 1, v + 1, v);
            }
        }

        /// <summary>How golden the stroke into point <paramref name="i"/> is: 0 plain, 1 a 派生技, more for the higher tiers.</summary>
        private float Gild(int i, float now)
        {
            float g = 0f;
            foreach ((ChainMark m, float since) in _marks)
                if (i > m.From && i <= m.To) g = Math.Max(g, Out((now - since - (i - m.From - 1) * GildMs) / 170f) * Math.Min(2, m.Tier));
            return g;
        }

        private float FadeAt(float now) => _freed >= 0f ? 1f - Mathf.Clamp01((now - _freed - RunMs) / FadeMs) : 1f;

        private void Paint(MeshBuilder mesh)
        {
            if (_points.Count == 0) return;
            float now = _now(), ms = ThreadMs, fade = FadeAt(now);
            Vec2 end = _points[_points.Count - 1].At;
            Rope loose = HandOf(_points[_points.Count - 1].Lineage).Rope;
            if (_tail.HasValue && loose != Rope.None) Thread(mesh, loose, end, _tail.Value, false, 1f, 0f, LooseAlpha, ms);
            else if (_tail.HasValue)
            {
                Cut(mesh, end, _tail.Value, 1f, 4.5f, Fade(Dark, .5f));
                Cut(mesh, end, _tail.Value, 1f, 2.2f, Fade(Loose, .75f));
            }
            for (int i = 1; i < _points.Count; i++)
            {
                Vec2 a = _points[i - 1].At, b = _points[i].At;
                float u = Out((now - _points[i].Since) / JoinMs), g = Gild(i, now);
                Rope rope = HandOf(_points[i].Lineage).Rope;
                if (rope != Rope.None)
                {
                    Thread(mesh, rope, a, b, true, u, g, fade, ms);
                    continue;
                }
                Cut(mesh, a, b, u, 6.5f + g, Fade(Dark, .7f * fade));
                Cut(mesh, a, b, u, 4f, Fade(Bone, fade));
                if (g <= 0f) continue;
                Cut(mesh, a, b, Math.Min(1f, g), 4f + 1.6f * g, Fade(Gold, fade));
                Cut(mesh, a, b, Math.Min(1f, g), 1.4f + .6f * g, Fade(Bright, fade));
            }
            for (int i = 0; i < _points.Count; i++)
            {
                Vec2 p = _points[i].At;
                float t = (now - _points[i].Since) / RingMs;
                bool rope = HandOf(_points[i].Lineage).Rope != Rope.None;
                if (!rope) Diamond(mesh, p, 8.5f, Fade(Dark, .8f * fade));
                if (!rope) Diamond(mesh, p, 5.5f, Fade(Math.Max(Gild(i, now), Gild(i + 1, now)) > 0f ? Gem : HandOf(_points[i].Lineage) == Plain ? Loose : HandOf(_points[i].Lineage).Hot, fade));
                if (CssTime.ReducedMotion) continue;
                if (t < 1f) Greet(mesh, p, _points[i].Lineage, t);
                float flown = (now - _points[i].Since) / SparkMs;
                if (flown < 1f) Sparks(mesh, p, HandOf(_points[i].Lineage), flown, i);
            }
            if (_freed < 0f || _points.Count < 2) return;
            float run = Mathf.Clamp01((now - _freed) / RunMs) * (_points.Count - 1);
            for (int j = 0; j < 9; j++)
            {
                float v = run - j * .05f;
                if (v < 0f) break;
                int q = Math.Min(_points.Count - 2, (int)v);
                Diamond(mesh, On(_points[q].At, _points[q + 1].At, v - q), 9f - j * .8f, Fade(j > 0 ? Gem : Spark, fade * (1f - j * .1f)));
            }
        }
    }
}
