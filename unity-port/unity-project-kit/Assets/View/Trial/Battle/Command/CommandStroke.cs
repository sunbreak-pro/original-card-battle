// The drawn line under the buttons: a stroke like a sword's cut from each joined technique to the next, gold where a found chain
// runs, a loose end to the pointer, and a light that runs along it as it is let go. The look and the times are the prototype's
// (command-battle/game/chain.js).
using System;
using System.Collections.Generic;
using Depiction;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    public sealed class CommandStroke
    {
        private const float JoinMs = 150f, RingMs = 280f, GildMs = 90f, RunMs = 260f, FadeMs = 180f;
        private static readonly Rgba Dark = Rgba.Hex(0x0a0c0a), Bone = Rgba.Hex(0xddd5c0), Gold = Rgba.Hex(0xf0a93c), Bright = Rgba.Hex(0xfff3cf),
            Loose = Rgba.Hex(0xe9e2cf), Gem = Rgba.Hex(0xffc861), Ring = Rgba.Hex(0xf4e6c4), Spark = Rgba.Hex(0xfffbe8);

        private readonly VectorGraphic _graphic;
        private readonly Func<float> _now;
        private readonly List<(Vec2 At, float Since)> _points = new List<(Vec2, float)>();
        private readonly List<(ChainMark Mark, float Since)> _marks = new List<(ChainMark, float)>();
        private Vec2? _tail;
        private float _freed = -1f;
        private bool _live;

        public CommandStroke(RectTransform layer, Func<float> now)
        {
            _now = now;
            _graphic = VectorGraphic.Draw(layer, 0f, 0f, L.W, L.H, (mesh, box, feather) => Paint(mesh), "command-stroke");
        }

        public void Set(IReadOnlyList<Vec2> points, IReadOnlyList<ChainMark> marks, Vec2? tail)
        {
            if (_freed >= 0f) Clear();
            float now = _now();
            if (_points.Count > points.Count) _points.RemoveRange(points.Count, _points.Count - points.Count);
            for (int i = 0; i < points.Count; i++)
            {
                if (i == _points.Count) _points.Add((points[i], now));
                else if (!_points[i].At.Equals(points[i])) _points[i] = (points[i], now);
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

        private static void Diamond(MeshBuilder mesh, Vec2 p, float r, Rgba color)
        {
            int v = mesh.AddVertex(new Vec2(p.X, p.Y - r), color);
            mesh.AddVertex(new Vec2(p.X + r, p.Y), color);
            mesh.AddVertex(new Vec2(p.X, p.Y + r), color);
            mesh.AddVertex(new Vec2(p.X - r, p.Y), color);
            mesh.AddTri(v, v + 1, v + 2);
            mesh.AddTri(v, v + 2, v + 3);
        }

        private static void Circle(MeshBuilder mesh, Vec2 p, float r, float w, Rgba color)
        {
            const int n = 28;
            int first = mesh.VertexCount;
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.PI * 2f * i / n, c = Mathf.Cos(a), s = Mathf.Sin(a);
                int v = mesh.AddVertex(new Vec2(p.X + c * (r - w / 2f), p.Y + s * (r - w / 2f)), color);
                mesh.AddVertex(new Vec2(p.X + c * (r + w / 2f), p.Y + s * (r + w / 2f)), color);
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
                Diamond(mesh, p, 8.5f, Fade(Dark, .8f * fade));
                Diamond(mesh, p, 5.5f, Fade(Math.Max(Gild(i, now), Gild(i + 1, now)) > 0f ? Gem : Loose, fade));
                if (t < 1f) Circle(mesh, p, 6f + 24f * Out(t), 2.5f * (1f - t) + .5f, Fade(Ring, (1f - t) * .8f));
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
