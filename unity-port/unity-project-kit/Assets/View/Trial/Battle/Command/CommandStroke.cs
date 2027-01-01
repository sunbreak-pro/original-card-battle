// The drawn line under the buttons: a stroke like a sword's cut from each joined technique to the next, gold where a found chain
// runs, a loose end to the pointer, and a light that runs along it as it is let go. Each 流派 draws the part that leads to its own
// technique in its own way, and opens a shape of its own where it joins: 月影流 and 烈火流 draw no stroke at all, the thread itself is
// a rope of shadow or a line of fire (2027-01-02 Koudai-san). The look and the times are the prototype's
// (command-battle/game/chain.js).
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
        private enum Rope { None, Shadow, Fire }

        /// <summary>Width is against the plain line's; Sparks thrown at the join, and how far.</summary>
        private sealed class Hand
        {
            public Rgba Color, Hot;
            public Rope Rope;
            public float Width, Far = 20f;
            public int Sparks;
            /// <summary>How far the stroke leaves its path, (px along it, ms).</summary>
            public Func<float, float, float> Way;
        }

        private static readonly Hand Plain = new Hand { Color = Rgba.Hex(0xf4e6c4), Hot = Rgba.Hex(0xf4e6c4), Sparks = 7 };
        private static readonly Dictionary<string, Hand> Hands = new Dictionary<string, Hand>
        {
            ["shadow"] = new Hand { Color = Rgba.Hex(0x7a62d0), Hot = Rgba.Hex(0x1a0d36), Rope = Rope.Shadow, Sparks = 7 },
            ["iron"] = new Hand { Color = Rgba.Hex(0xa9b6bf), Hot = Rgba.Hex(0xf2f6f8), Width = 1.55f, Sparks = 9 },
            ["water"] = new Hand { Color = Rgba.Hex(0x4fc0b8), Hot = Rgba.Hex(0xdcfff9), Width = 1f, Way = (x, ms) => Mathf.Sin(x / 17f - ms / 150f) * 5f },
            ["moon"] = new Hand { Color = Rgba.Hex(0xf0642e), Hot = Rgba.Hex(0xffe9b0), Rope = Rope.Fire, Sparks = 12, Far = 34f },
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
            _fire = VectorGraphic.Draw(layer, 0f, 0f, L.W, L.H, (mesh, box, feather) => Ropes((a, b, to, size, gold, alpha, ms) => Embers(mesh, a, b, to, size, gold, alpha, ms), Rope.Fire), "command-stroke-fire");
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

        /// <summary>A band along the path, as far beside it as the hand sways, meeting the path at both ends.</summary>
        private static void Band(MeshBuilder mesh, Vec2 a, Vec2 b, float to, float w, Rgba color, Hand hand, float now)
        {
            const int n = 40;
            float dx = b.X - a.X, dy = b.Y - a.Y, d = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy)), nx = -dy / d, ny = dx / d;
            Vec2 At(float v)
            {
                Vec2 p = On(a, b, v);
                float o = hand.Way != null ? hand.Way(v * d, CssTime.ReducedMotion ? 0f : now) * Mathf.Sin(Mathf.PI * v) : 0f;
                return new Vec2(p.X + nx * o, p.Y + ny * o);
            }
            if (to < .01f) return;
            int last = -1;
            for (int i = 0; i <= n; i++)
            {
                float v = to * i / n;
                Vec2 p = At(v), from = At(Math.Max(0f, v - to / n)), next = At(Math.Min(to, v + to / n));
                float tx = next.X - from.X, ty = next.Y - from.Y, l = Math.Max(.001f, (float)Math.Sqrt(tx * tx + ty * ty)), hx = -ty / l * w / 2f, hy = tx / l * w / 2f;
                int at = mesh.AddVertex(new Vec2(p.X + hx, p.Y + hy), color);
                mesh.AddVertex(new Vec2(p.X - hx, p.Y - hy), color);
                if (last >= 0)
                {
                    mesh.AddTri(last, last + 1, at);
                    mesh.AddTri(last + 1, at + 1, at);
                }
                last = at;
            }
        }

        private static void Own(MeshBuilder mesh, Vec2 a, Vec2 b, float to, Hand hand, float fade, float now)
        {
            const float w = 2.6f;
            Band(mesh, a, b, to, w * hand.Width * 2f + 4f, Fade(Dark, .6f * fade), hand, now);
            Band(mesh, a, b, to, w * hand.Width * 2f, Fade(hand.Color, fade), hand, now);
            Band(mesh, a, b, to, w * hand.Width * .7f, Fade(hand.Hot, fade), hand, now);
        }

        // Every part of a rope is a function of the time, so nothing is kept between frames. `size`: 1 for a joined line, less for the
        // one that follows the pointer. `gold`: how far the line has become part of a 派生技: the shadow takes a golden edge, the fire grows.
        private const float CalmMs = 400f;
        private const int MostSteps = 90;
        private const float LooseSize = .6f, JointSize = 1.15f, Joint = 9f;

        private static readonly Puff Shade = new Puff(.5f, Of(8, 3, 20, .9f), Of(14, 6, 34, .6f), Of(26, 12, 60, 0f)), Haze = new Puff(.5f, Of(140, 108, 255, .6f), Of(125, 94, 243, .3f), Of(110, 80, 230, 0f)),
            Ember = new Puff(.5f, Of(255, 110, 24, .8f), Of(210, 44, 8, .4f), Of(140, 16, 0, 0f)), Flying = new Puff(.4f, Of(255, 248, 210, 1f), Of(255, 180, 60, .9f), Of(255, 90, 10, 0f));
        private static readonly Rgba Edge = Rgba.Hex(0x8d74e6), GoldEdge = Rgba.Hex(0xe0a24a), Body = Rgba.Hex(0x0b0518), Vein = Rgba.Hex(0x5b41b4), GoldVein = Rgba.Hex(0xffd58a);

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
            public readonly float High, Wide, Foot, Fat, Knee;
            public readonly Rgba Low, Mid, Tip;
            public readonly float[] Bends;

            public Tongue(float high, float wide, float foot, float fat, float knee, Rgba low, Rgba mid, Rgba tip, params float[] bends)
            {
                (High, Wide, Foot, Fat, Knee, Low, Mid, Tip, Bends) = (high, wide, foot, fat, knee, low, mid, tip, bends);
            }
        }

        private static readonly Tongue Red = new Tongue(46f, 27f, 7f, 19f, .45f, Of(216, 48, 6, .95f), Of(228, 66, 10, .9f), Of(150, 20, 0, .25f), -15f, 11f, -6f, 16f),
            Golden = new Tongue(31f, 21f, 5f, 14f, .5f, Of(255, 196, 70, 1f), Of(255, 138, 26, .95f), Of(240, 80, 10, .2f), -11f, 9f, -5f, 12f),
            Pale = new Tongue(15f, 21f, 2f, 9f, .55f, Of(255, 255, 236, 1f), Of(255, 232, 140, .95f), Of(255, 190, 60, .1f), -6f, 5f, -3f, 7f);

        private delegate void RopeBrush(Vec2 a, Vec2 b, float to, float size, float gold, float alpha, float ms);

        /// <summary>The ropes of one kind: between the joined, over each of them, and to the pointer.</summary>
        private void Ropes(RopeBrush draw, Rope rope)
        {
            if (_points.Count == 0) return;
            float now = _now(), ms = CssTime.ReducedMotion ? CalmMs : now, fade = FadeAt(now);
            if (_tail.HasValue && HandOf(_points[_points.Count - 1].Lineage).Rope == rope) draw(_points[_points.Count - 1].At, _tail.Value, 1f, LooseSize, 0f, .9f, ms);
            for (int i = 1; i < _points.Count; i++)
                if (HandOf(_points[i].Lineage).Rope == rope) draw(_points[i - 1].At, _points[i].At, Out((now - _points[i].Since) / JoinMs), 1f, Gild(i, now), fade, ms);
            for (int i = 0; i < _points.Count; i++)
            {
                Vec2 p = _points[i].At;
                if (HandOf(_points[i].Lineage).Rope == rope)
                    draw(new Vec2(p.X - Joint, p.Y), new Vec2(p.X + Joint, p.Y), 1f, JointSize, Math.Max(Gild(i, now), Gild(i + 1, now)), fade, ms);
            }
        }

        private static void Dot(MeshBuilder mesh, Puff puff, float x, float y, float w, float h, float alpha)
        {
            if (alpha <= .01f) return;
            const int n = 10;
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

        private static float Length(Vec2 a, Vec2 b)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            return Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy));
        }

        private static int SeedOf(Vec2 a, Vec2 b) => Mathf.RoundToInt(a.X * 3f + b.X);

        private static int FireSteps(Vec2 a, Vec2 b, float to) => Mathf.Clamp(Mathf.CeilToInt(Length(a, b) * to / 8f), 2, MostSteps);

        private static float FireSize(float size, float gold) => size * (1.38f + .2f * gold);

        private static void Embers(MeshBuilder mesh, Vec2 a, Vec2 b, float to, float size, float gold, float alpha, float ms)
        {
            int n = FireSteps(a, b, to);
            float big = FireSize(size, gold);
            for (int i = 0; i <= n; i += 2)
            {
                Vec2 p = On(a, b, to * i / n);
                Dot(mesh, Ember, p.X, p.Y - 8f * big, 70f * big, 62f * big, alpha * .34f);
            }
            for (int i = 0; i < n; i += 3)
            {
                float q = (ms / (520f + 420f * Seed(i + 5)) + Seed(i + 9)) % 1f;
                Vec2 p = On(a, b, to * (i + Seed(i)) / n);
                Dot(mesh, Flying, p.X + Mathf.Sin(ms / 130f + i) * 11f * q, p.Y - 12f - q * 78f * big, 6f * big, 6f * big, alpha * (1f - q));
            }
        }

        private static void Fire(MeshBuilder mesh, Vec2 a, Vec2 b, float to, float size, float gold, float alpha, float ms)
        {
            int n = FireSteps(a, b, to), seed = SeedOf(a, b);
            float big = FireSize(size, gold);
            foreach (Tongue row in new[] { Red, Golden, Pale })
            {
                int own = seed + (int)row.High;
                float high = row.High + (row == Pale ? 5f * gold : 0f);
                for (int i = 0; i <= n; i++)
                {
                    Vec2 p = On(a, b, to * Math.Min(1f, (i + 1.6f * Seed(i * 5 + own)) / n));
                    float s = Seed(i * 3 + own), lick = .3f + 1.05f * Soft(ms % 1e6f / (95f + 60f * s) + i * 7.3f + row.High);
                    float lean = Mathf.Sin(ms / 190f + i * .55f) * .2f + (s - .5f) * .35f;
                    Lick(mesh, row, row.Bends[(i + seed) & 3], new Vec2(p.X, p.Y + row.Foot * big), row.Wide * big * (.8f + .35f * s), high * big * lick, lean, alpha);
                }
            }
        }

        private static readonly float[] LickRows = { 0f, .3f, .6f, .82f, 1f };

        private static void Lick(MeshBuilder mesh, Tongue row, float bend, Vec2 foot, float w, float h, float lean, float alpha)
        {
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

        /// <summary>Its two edges wander apart, and thin wisps tear off it and curl back along the line.</summary>
        private static void Shadow(MeshBuilder mesh, Vec2 a, Vec2 b, float to, float size, float gold, float alpha, float ms)
        {
            float len = Length(a, b), nx = -(b.Y - a.Y) / len, ny = (b.X - a.X) / len, big = size * (1.3f + .18f * gold), slow = ms % 1e6f;
            int n = Mathf.Clamp(Mathf.CeilToInt(len * to / 7f), 3, MostSteps), seed = SeedOf(a, b);
            var at = new Vec2[n + 1];
            var left = new float[n + 1];
            var right = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float v = to * i / n, ends = Math.Min(1f, .55f + Math.Min(i, n - i) * .2f), sway = Mathf.Sin(v * len / 42f - ms / 380f) * 5f * Mathf.Sin(Mathf.PI * v);
                Vec2 p = On(a, b, v);
                at[i] = new Vec2(p.X + nx * sway, p.Y + ny * sway);
                left[i] = (4.5f + 8f * Soft(i * .62f + seed - slow / 210f)) * ends * big;
                right[i] = (4.5f + 8f * Soft(i * .62f + seed + 400 - slow / 210f)) * ends * big;
            }
            for (int i = 0; i <= n; i += 2) Dot(mesh, Haze, at[i].X, at[i].Y, 74f * big, 60f * big, alpha * .5f);
            for (int i = 0; i <= n; i += 2)
            {
                float s = (ms / (1100f + 600f * Seed(i)) + Seed(i + 3)) % 1f, side = Seed(i + 30) < .5f ? -1f : 1f;
                Dot(mesh, Shade, at[i].X + nx * side * 24f * s, at[i].Y + ny * side * 24f * s - 14f * s, (30f + 30f * s) * big, (26f + 24f * s) * big, alpha * .8f * Mathf.Sin(Mathf.PI * Math.Min(1f, s + .2f)));
            }
            bool gilt = gold > .05f;
            void Whole(float grow, Rgba ink)
            {
                int last = -1;
                for (int i = 0; i <= n; i++)
                {
                    int v = mesh.AddVertex(new Vec2(at[i].X + nx * (left[i] + grow), at[i].Y + ny * (left[i] + grow)), ink);
                    mesh.AddVertex(new Vec2(at[i].X - nx * (right[i] + grow), at[i].Y - ny * (right[i] + grow)), ink);
                    if (last >= 0) Quad(mesh, last, v);
                    last = v;
                }
                for (int i = 2; i < n - 1; i += 3)
                {
                    float s = (ms / (760f + 520f * Seed(i + 71)) + Seed(i + 77)) % 1f, side = (i & 1) == 1 ? -1f : 1f, far = (16f + 30f * Seed(i + 5)) * big * Mathf.Sin(Mathf.PI * s);
                    Wisp(mesh, at[i], nx * side, ny * side, ny, -nx, (side > 0f ? left[i] : right[i]) * .5f, far, (4.2f * (1f - s * .5f) + grow * .7f) * big, ink);
                }
            }
            Whole(2.2f, Fade(gilt ? GoldEdge : Edge, (gilt ? .9f : .75f) * alpha));
            Whole(0f, Fade(Body, alpha));
            Rgba vein = Fade(gilt ? GoldVein : Vein, .55f * alpha);
            foreach (float k in new[] { 0f, 2.1f })
            {
                Vec2 was = default;
                for (int i = 0; i <= n; i++)
                {
                    float o = Mathf.Sin(i * .55f - ms / 170f + k) * (left[i] + right[i]) * .26f;
                    var p = new Vec2(at[i].X + nx * o, at[i].Y + ny * o);
                    if (i > 0) Line(mesh, was, p, 1.6f * big, vein);
                    was = p;
                }
            }
        }

        /// <summary>From a broad foot on the rope to a point: out along n, and back against t.</summary>
        private static void Wisp(MeshBuilder mesh, Vec2 at, float nx, float ny, float tx, float ty, float off, float far, float w, Rgba ink)
        {
            const int n = 6;
            float bx = at.X + nx * off, by = at.Y + ny * off, back = far * 1.25f;
            float ex = bx + nx * far - tx * back, ey = by + ny * far - ty * back, cx = bx + nx * far * 1.05f - tx * back * .2f, cy = by + ny * far * 1.05f - ty * back * .2f;
            int last = -1;
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n, u = 1f - t, k = 2f * u * t;
                int v = mesh.AddVertex(new Vec2(u * u * (bx + tx * w * 1.6f) + k * (cx + nx * w * .5f) + t * t * ex, u * u * (by + ty * w * 1.6f) + k * (cy + ny * w * .5f) + t * t * ey), ink);
                mesh.AddVertex(new Vec2(u * u * (bx - tx * w * 1.6f) + k * (cx - nx * w) + t * t * ex, u * u * (by - ty * w * 1.6f) + k * (cy - ny * w) + t * t * ey), ink);
                if (last >= 0) Quad(mesh, last, v);
                last = v;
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
            float now = _now(), fade = FadeAt(now);
            Vec2 end = _points[_points.Count - 1].At;
            if (_tail.HasValue && HandOf(_points[_points.Count - 1].Lineage).Rope == Rope.None)
            {
                Cut(mesh, end, _tail.Value, 1f, 4.5f, Fade(Dark, .5f));
                Cut(mesh, end, _tail.Value, 1f, 2.2f, Fade(Loose, .75f));
            }
            for (int i = 1; i < _points.Count; i++)
            {
                Vec2 a = _points[i - 1].At, b = _points[i].At;
                float u = Out((now - _points[i].Since) / JoinMs), g = Gild(i, now);
                Hand hand = HandOf(_points[i].Lineage);
                if (hand.Rope != Rope.None) continue;
                if (hand != Plain) Own(mesh, a, b, u, hand, fade, now);
                else
                {
                    Cut(mesh, a, b, u, 6.5f + g, Fade(Dark, .7f * fade));
                    Cut(mesh, a, b, u, 4f, Fade(Bone, fade));
                }
                if (g <= 0f) continue;
                Cut(mesh, a, b, Math.Min(1f, g), 4f + 1.6f * g, Fade(Gold, fade));
                Cut(mesh, a, b, Math.Min(1f, g), 1.4f + .6f * g, Fade(Bright, fade));
            }
            Ropes((a, b, to, size, gold, alpha, ms) => Shadow(mesh, a, b, to, size, gold, alpha, ms), Rope.Shadow);
            Ropes((a, b, to, size, gold, alpha, ms) => Fire(mesh, a, b, to, size, gold, alpha, ms), Rope.Fire);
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
