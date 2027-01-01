// The drawn line under the buttons: a stroke like a sword's cut from each joined technique to the next, gold where a found chain
// runs, a loose end to the pointer, and a light that runs along it as it is let go. Each 流派 draws the part that leads to its own
// technique in its own way, and opens a shape of its own where it joins. The look and the times are the prototype's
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
        /// <summary>Width is against the plain line's; Twin: how far the two thin lines beside it run; Sparks thrown at the join, and how far.</summary>
        private sealed class Hand
        {
            public Rgba Color, Hot;
            public float Width, Twin, Far = 20f;
            public int Sparks;
            /// <summary>How far the stroke leaves its path, (px along it, ms).</summary>
            public Func<float, float, float> Way;
        }

        private static readonly Hand Plain = new Hand { Color = Rgba.Hex(0xf4e6c4), Hot = Rgba.Hex(0xf4e6c4), Sparks = 7 };
        private static readonly Dictionary<string, Hand> Hands = new Dictionary<string, Hand>
        {
            ["shadow"] = new Hand { Color = Rgba.Hex(0x9c8ee6), Hot = Rgba.Hex(0xeae4ff), Width = .8f, Twin = 9f, Sparks = 5 },
            ["iron"] = new Hand { Color = Rgba.Hex(0xa9b6bf), Hot = Rgba.Hex(0xf2f6f8), Width = 1.55f, Sparks = 9 },
            ["water"] = new Hand { Color = Rgba.Hex(0x4fc0b8), Hot = Rgba.Hex(0xdcfff9), Width = 1f, Way = (x, ms) => Mathf.Sin(x / 17f - ms / 150f) * 5f },
            ["moon"] = new Hand
            {
                Color = Rgba.Hex(0xf0642e), Hot = Rgba.Hex(0xffe0a0), Width = 1.1f, Sparks = 12, Far = 34f,
                Way = (x, ms) => (Mathf.Abs((x / 30f + Mathf.Floor(ms / 70f) * .37f) % 1f - .5f) - .25f) * 20f,
            },
        };

        private static Hand HandOf(string lineage) => Hands.TryGetValue(lineage, out Hand own) ? own : Plain;

        private const float SparkMs = 300f;
        private const float JoinMs = 150f, RingMs = 280f, GildMs = 90f, RunMs = 260f, FadeMs = 180f;
        private static readonly Rgba Dark = Rgba.Hex(0x0a0c0a), Bone = Rgba.Hex(0xddd5c0), Gold = Rgba.Hex(0xf0a93c), Bright = Rgba.Hex(0xfff3cf),
            Loose = Rgba.Hex(0xe9e2cf), Gem = Rgba.Hex(0xffc861), Spark = Rgba.Hex(0xfffbe8);

        private readonly VectorGraphic _graphic;
        private readonly Func<float> _now;
        private readonly List<(Vec2 At, float Since, string Lineage)> _points = new List<(Vec2, float, string)>();
        private readonly List<(ChainMark Mark, float Since)> _marks = new List<(ChainMark, float)>();
        private Vec2? _tail;
        private float _freed = -1f;
        private bool _live;

        public CommandStroke(RectTransform layer, Func<float> now)
        {
            _now = now;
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
            _graphic.SetGeometryDirty();
        }

        public void Destroy()
        {
            if (_graphic) Ui.Remove(_graphic);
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

        /// <summary>A band along the path, `off` px beside it and as far again as the hand sways, meeting the path at both ends.</summary>
        private static void Band(MeshBuilder mesh, Vec2 a, Vec2 b, float to, float w, Rgba color, Hand hand, float off, float now)
        {
            const int n = 40;
            float dx = b.X - a.X, dy = b.Y - a.Y, d = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy)), nx = -dy / d, ny = dx / d;
            Vec2 At(float v)
            {
                Vec2 p = On(a, b, v);
                float o = ((hand.Way != null ? hand.Way(v * d, CssTime.ReducedMotion ? 0f : now) : 0f) + off) * Mathf.Sin(Mathf.PI * v);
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
            Band(mesh, a, b, to, w * hand.Width * 2f + 4f, Fade(Dark, .6f * fade), hand, 0f, now);
            if (hand.Twin > 0f)
            {
                Band(mesh, a, b, to, 1.6f, Fade(hand.Color, .75f * fade), hand, hand.Twin, now);
                Band(mesh, a, b, to, 1.6f, Fade(hand.Color, .4f * fade), hand, -hand.Twin, now);
            }
            Band(mesh, a, b, to, w * hand.Width * 2f, Fade(hand.Color, fade), hand, 0f, now);
            Band(mesh, a, b, to, w * hand.Width * .7f, Fade(hand.Hot, fade), hand, 0f, now);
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

        private void Paint(MeshBuilder mesh)
        {
            if (_points.Count == 0) return;
            float now = _now(), fade = _freed >= 0f ? 1f - Mathf.Clamp01((now - _freed - RunMs) / FadeMs) : 1f;
            Vec2 end = _points[_points.Count - 1].At;
            if (_tail.HasValue)
            {
                Cut(mesh, end, _tail.Value, 1f, 4.5f, Fade(Dark, .5f));
                Cut(mesh, end, _tail.Value, 1f, 2.2f, Fade(Loose, .75f));
            }
            for (int i = 1; i < _points.Count; i++)
            {
                Vec2 a = _points[i - 1].At, b = _points[i].At;
                float u = Out((now - _points[i].Since) / JoinMs), g = Gild(i, now);
                Hand hand = HandOf(_points[i].Lineage);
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
            for (int i = 0; i < _points.Count; i++)
            {
                Vec2 p = _points[i].At;
                float t = (now - _points[i].Since) / RingMs;
                Diamond(mesh, p, 8.5f, Fade(Dark, .8f * fade));
                Diamond(mesh, p, 5.5f, Fade(Math.Max(Gild(i, now), Gild(i + 1, now)) > 0f ? Gem : HandOf(_points[i].Lineage) == Plain ? Loose : HandOf(_points[i].Lineage).Hot, fade));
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
