// What a technique throws up in its 流派's element (command_battle_v1 §5.2.4): 月影流's shadow, 霞退き's mist, 鋼鉄流's stone and
// sparks, 明水流's puddle with its rings and drops, 烈火流's fire. When and what are the table's (TechniqueMotions.Table.cs, from the
// prototype's element.js and motions.js); how each flies is the prototype's too (rig.js burst, game.js pools, water.js).
// Departs from it: the puddle is one soft light and the turning lines of 淀み受け are lights that circle.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Depiction
{
    /// <summary>One burst of a motion: when (seconds in the motion), of what, and for a puddle its radius in stage px.</summary>
    public readonly struct ElementBurst
    {
        public readonly float At, Radius;
        public readonly string Kind;
        public ElementBurst(float at, string kind, float radius) { At = at; Kind = kind; Radius = radius; }
    }

    public sealed class ElementDust
    {
        public const float Floor = 1428f;
        private const float FrontFoot = 652f, BodyX = 520f, Drag = 0.8f;
        private static readonly SwayPoint BladeMiddle = new SwayPoint(470f, 420f), BladeTip = new SwayPoint(426f, 98f);

        private enum Look { Flame, Spark, Shadow, Dust, Glow, Mist, Stone, Drop, Ring, Pool, Circle }

        private struct Bit
        {
            public Look Look;
            public float X, Y, Vx, Vy, R, Age, Life, Fall, Seed;
        }

        private readonly Random _random = new Random(11);
        private readonly List<Bit> _bits = new List<Bit>();

        /// <summary>What lies on the floor, drawn behind the figure, and what flies before him; in px of the standing picture.</summary>
        public readonly List<AuraDot> Behind = new List<AuraDot>(), Front = new List<AuraDot>();

        public bool Any => _bits.Count > 0;

        public static IReadOnlyList<string> Kinds { get; } = new[]
        {
            "mist", "haze", "shade", "stomp", "blaze", "embers", "stone", "clash", "dust", "slam", "glow", "drop", "ring", "lift", "fling", "swirl", "step", "wave", "break", "trail",
        };

        /// <summary>"0.11 mist; 0.3 ring 380" as the table has them.</summary>
        internal static ElementBurst[] Read(string text)
        {
            if (string.IsNullOrEmpty(text)) return Array.Empty<ElementBurst>();
            string[] parts = text.Split(';');
            var bursts = new ElementBurst[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                string[] words = parts[i].Trim().Split(' ');
                bursts[i] = new ElementBurst(Number(words[0]), words[1], words.Length > 2 ? Number(words[2]) : 0f);
            }
            return bursts;
        }

        private static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);

        public void Clear()
        {
            _bits.Clear();
            Behind.Clear();
            Front.Clear();
        }

        /// <param name="moved">FigureRig.Moved.</param>
        /// <param name="scale">Stage px to one px of the picture.</param>
        public void Throw(ElementBurst burst, Func<int, SwayPoint, SwayPoint> moved, float scale)
        {
            float x = moved(FigureRig.Body, new SwayPoint(BodyX, 860f)).X, foot = moved(FigureRig.Body, new SwayPoint(FrontFoot, 1335f)).X;
            switch (burst.Kind)
            {
                case "mist": Many(26, a => B(Look.Mist, x + a * 210f, Floor - Between(0f, 120f) - (1f - Abs(a)) * Between(0f, 420f), a * Between(40f, 260f), -Between(0f, 50f), Between(90f, 170f), Between(0.8f, 1.5f))); break;
                case "haze": Many(6, a => B(Look.Mist, x + a * 155f, Floor - Between(0f, 900f), Between(-60f, 90f), -Between(0f, 60f), Between(70f, 130f), Between(0.6f, 1.2f))); break;
                case "shade": Many(34, a => B(Look.Shadow, x + a * 120f, Floor - Between(0f, 18f), a * Between(120f, 620f), -Between(10f, 170f) * (1f - Abs(a) * 0.6f), Between(44f, 90f), Between(0.35f, 0.75f))); break;
                case "stomp": Many(50, a => B(Look.Shadow, foot + a * 50f, Floor - Between(0f, 16f), a * Between(300f, 1500f), -Between(20f, 420f) * (1f - Abs(a) * 0.7f), Between(50f, 120f), Between(0.35f, 0.8f))); break;
                case "blaze":
                    Many(70, a => B(Look.Flame, foot + a * 50f, Floor - Between(0f, 14f), a * Between(260f, 1300f), -Between(60f, 760f) * (1f - Abs(a) * 0.55f), Between(34f, 92f), Between(0.28f, 0.62f)));
                    Many(26, a => B(Look.Spark, foot + a * 40f, Floor - 10f, a * Between(200f, 1200f), -Between(300f, 1300f), Between(4f, 10f), Between(0.4f, 0.9f), 1500f));
                    break;
                case "embers":
                    Many(56, a => B(Look.Flame, x + 150f + a * 230f, Floor - Between(0f, 10f), a * Between(20f, 160f), -Between(120f, 520f) * (1f - Abs(a) * 0.5f), Between(28f, 66f), Between(0.3f, 0.6f)));
                    Many(16, a => B(Look.Spark, x + 150f + a * 200f, Floor - 10f, a * 150f, -Between(260f, 760f), Between(4f, 8f), Between(0.5f, 1f)));
                    break;
                case "stone":
                    Many(24, a => B(Look.Stone, foot + a * 130f, Floor - 4f, a * Between(120f, 620f), -Between(260f, 980f) * (1f - Abs(a) * 0.4f), Between(7f, 22f), Between(0.5f, 0.95f), 2600f));
                    Clash(14, moved);
                    break;
                case "clash": Clash(30, moved); break;
                case "dust": Many(26, a => Dust(a, foot, 1f)); break;
                case "slam":
                    float tip = moved(FigureRig.Sword, BladeTip).X;
                    Many(50, a => Dust(a, tip, 2.2f));
                    break;
                case "glow":
                    float at = moved(FigureRig.Sword, BladeTip).X;
                    Many(46, a => B(Look.Glow, at + a * 80f, Floor - Between(0f, 30f), a * Between(200f, 1300f), -Between(60f, 900f) * (1f - Abs(a) * 0.6f), Between(40f, 110f), Between(0.4f, 1f)));
                    break;
                case "break":
                    Water(burst, moved(FigureRig.Sword, BladeTip).X, scale);
                    Clash((int)(12f * burst.Radius / 230f), moved);
                    break;
                default: Water(burst, x, scale); break;
            }
        }

        private void Clash(int count, Func<int, SwayPoint, SwayPoint> moved)
        {
            SwayPoint at = moved(FigureRig.Sword, BladeMiddle);
            Many(count, a => B(Look.Spark, at.X, at.Y, Between(-500f, 1100f), -Between(-260f, 1100f), Between(4f, 10f), Between(0.2f, 0.5f), 1400f));
        }

        private Bit Dust(float a, float x, float size) =>
            B(Look.Dust, x + a * 50f, Floor - Between(0f, 12f), a * Between(150f, 700f) * size, -Between(20f, 260f) * size * (1f - Abs(a) * 0.6f), Between(24f, 70f) * (float)Math.Sqrt(size), Between(0.3f, 0.7f));

        // A puddle under him (under the blade's tip for what breaks on an enemy), its rings, and what it throws up.
        private void Water(ElementBurst burst, float x, float scale)
        {
            float k = 1f / Math.Max(0.01f, scale), r = burst.Radius * k, y = Floor + 6f;
            bool drop = burst.Kind == "drop", swirl = burst.Kind == "swirl";
            _bits.Add(B(Look.Pool, x, y, 0f, 0f, r, drop ? 1.5f : swirl ? 1.4f : 0.9f));
            void Ring(float at, float radius, float life, float late) => _bits.Add(After(B(Look.Ring, at, y, 0f, 0f, radius, life), late));
            void Drops(int count, float at, float up, float width, float speed, float aside) =>
                Many(count, a => After(B(Look.Drop, at + a * width, y - up, (a * 110f + aside * Between(0.4f, 1.2f)) * k, -speed * Between(0.35f, 1f) * k, Between(1.6f, 4.6f) * k, 0.76f, 3000f * k), Between(0f, 0.13f)));
            if (drop)
            {
                float at = x + 120f * k;
                _bits.Add(B(Look.Drop, at, y - 700f * k, 0f, 0f, 6f * k, 0.23f, 26000f * k));
                Ring(at, 760f * k, 1.3f, 0.23f);
                Ring(at, r * 1.5f, 1f, 0.42f);
                Many(9, a => After(B(Look.Drop, at + a * 12f * k, y, a * 110f * k, -420f * Between(0.35f, 1f) * k, Between(1.6f, 4.6f) * k, 0.5f, 3000f * k), 0.23f));
                return;
            }
            Ring(x, r * 1.25f, 0.9f, 0f);
            if (burst.Kind == "ring") Ring(x, r, 0.9f, 0.15f);
            if (burst.Kind == "lift" || swirl) Drops(24, x, 0f, r * 0.8f, 760f, 0f);
            if (burst.Kind == "fling") Drops(30, x + 60f * k, 90f * k, 50f * k, 640f, -520f);
            if (burst.Kind == "step") Drops(16, x, 0f, 60f * k, 560f, 0f);
            if (burst.Kind == "wave")
            {
                for (int i = 0; i < 4; i++)
                {
                    float at = x + (90f + i * 92f) * k;
                    Ring(at, r * 0.8f, 0.62f, i * 0.062f);
                    Drops(15, at, 0f, 46f * k, 520f - i * 50f, 430f);
                }
            }
            if (burst.Kind == "break")
            {
                float s = burst.Radius / 230f;
                Drops((int)(34f * s), x - 4f * k, 0f, 34f * k, 1150f * s, -170f);
                Drops((int)(14f * s), x + 10f * k, 110f * k, 26f * k, 420f, -520f);
            }
            if (burst.Kind == "trail") Drops(16, x, 0f, 50f * k, 3.5f * burst.Radius - 115f, -460f);
            if (swirl) Many(26, a => B(Look.Circle, x, y, 0f, 0f, r, 1.4f));
        }

        /// <param name="shift">How far the picture has moved since the last step (its px): what was thrown stays where it was thrown.</param>
        public void Step(float seconds, float shift)
        {
            Behind.Clear();
            Front.Clear();
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                Bit b = _bits[i];
                b.X -= shift;
                b.Age += seconds;
                if (b.Age >= b.Life)
                {
                    _bits.RemoveAt(i);
                    continue;
                }
                if (b.Age > 0f && b.Look < Look.Ring)
                {
                    b.X += b.Vx * seconds;
                    b.Y += b.Vy * seconds;
                    b.Vx *= 1f - Drag * seconds;
                    b.Vy = b.Vy * (1f - Drag * seconds) + b.Fall * seconds;
                    if (b.Y > Floor + 16f) (b.Y, b.Vy) = (Floor + 16f, -0.3f * b.Vy);
                }
                _bits[i] = b;
                if (b.Age > 0f) Draw(b, b.Age / b.Life);
            }
        }

        private void Draw(Bit b, float k)
        {
            float z, late = 1f - Smooth((k - 0.45f) / 0.55f);
            int wisp = (int)(b.Seed * FigureAura.Wisps) % FigureAura.Wisps;
            switch (b.Look)
            {
                case Look.Flame:
                    z = b.R * (0.75f + 0.75f * k);
                    Front.Add(new AuraDot(b.X, b.Y, 2f * z, 2.6f * z, 0f, 0.62f * Smooth(k / 0.12f + 0.4f) * (1f - Smooth((k - 0.5f) / 0.5f)), k < 0.35f ? Hot : k < 0.7f ? Fire : Burnt, k < 0.5f ? FigureAura.Glow : wisp));
                    break;
                case Look.Spark:
                    z = b.R * (1f - 0.5f * k);
                    float speed = (float)Math.Sqrt(b.Vx * b.Vx + b.Vy * b.Vy);
                    Front.Add(new AuraDot(b.X, b.Y, 3f * z, 3f * z * (1f + Math.Min(3f, speed / 320f)), Along(b), 1f - k * k, k < 0.5f ? Hot : Fire, FigureAura.Glow));
                    break;
                case Look.Shadow: Cloud(Front, b, wisp, 1.15f, 1f, 0.8f + 1.1f * k, 0.78f * late, Dark); break;
                case Look.Dust: Cloud(Front, b, wisp, 1.15f, 1f, 0.8f + 1.1f * k, 0.42f * late, Sand); break;
                case Look.Glow: Cloud(Front, b, wisp, 1.15f, 1f, 0.8f + 1.1f * k, 0.3f * Smooth(k / 0.3f) * late, Ember); break;
                case Look.Mist: Cloud(Front, b, wisp, 1.7f, 0.8f, 0.8f + 0.9f * k, 0.42f * Smooth(k / 0.18f) * (1f - Smooth((k - 0.4f) / 0.6f)), Haze); break;
                case Look.Stone: Front.Add(new AuraDot(b.X, b.Y, 2f * b.R, 1.5f * b.R, b.Seed * 6.3f + b.Age * (b.Seed - 0.5f) * 22f, 1f - Smooth((k - 0.75f) / 0.25f), b.Seed < 0.25f ? StoneLit : Stone, (int)ActFxKind.Shard)); break;
                case Look.Drop:
                    float fast = (float)Math.Sqrt(b.Vx * b.Vx + b.Vy * b.Vy);
                    Front.Add(new AuraDot(b.X, b.Y, 3f * b.R, 3f * b.R + Math.Min(60f, fast * 0.03f), Along(b), Math.Min(1f, 1.3f * (1f - k)), b.Seed < 0.5f ? White : Aqua, FigureAura.Glow));
                    break;
                case Look.Ring:
                    for (int i = 0; i < 3; i++)
                    {
                        z = b.R * Out(k) - i * 26f * (1f + k);
                        if (z > 4f) Behind.Add(new AuraDot(b.X, b.Y, 2f * z, 0.38f * z, 0f, (1f - k) * (0.85f - 0.25f * i), Foam, (int)ActFxKind.Ring));
                    }
                    break;
                case Look.Pool:
                    z = b.R * (0.55f + 0.45f * Out(Math.Min(1f, b.Age / 0.36f)));
                    Behind.Add(new AuraDot(b.X, b.Y, 2.4f * z, 0.48f * z, 0f, 0.5f * Math.Min(1f, b.Age / 0.12f) * Math.Min(1f, (b.Life - b.Age) / 0.42f), Deep, FigureAura.Glow));
                    break;
                default:
                    float turn = b.Seed * 6.28f + b.Age * 6.2f, far = b.R * (0.94f - 0.78f * ((b.Seed * 7f + b.Age * 0.5f) % 1f));
                    Behind.Add(new AuraDot(b.X + (float)Math.Cos(turn) * far, b.Y + 0.2f * (float)Math.Sin(turn) * far, 70f, 9f, 0f, 0.7f * Math.Min(1f, 4f * k) * Math.Min(1f, 3f * (1f - k)), Foam, FigureAura.Glow));
                    break;
            }
        }

        private static void Cloud(List<AuraDot> into, Bit b, int shape, float wide, float high, float grow, float alpha, AuraColor color) =>
            into.Add(new AuraDot(b.X, b.Y, 2f * wide * grow * b.R, 2f * high * grow * b.R, 0f, alpha, color, shape));

        private static readonly AuraColor Hot = new AuraColor(255, 226, 150), Fire = new AuraColor(255, 146, 48), Burnt = new AuraColor(186, 58, 22), Dark = new AuraColor(30, 20, 56), Sand = new AuraColor(133, 120, 94),
            Ember = new AuraColor(255, 190, 110), Haze = new AuraColor(196, 224, 246), Stone = new AuraColor(51, 48, 46), StoneLit = new AuraColor(158, 153, 140),
            White = new AuraColor(255, 255, 255), Aqua = new AuraColor(147, 220, 216), Foam = new AuraColor(226, 255, 251), Deep = new AuraColor(96, 205, 212);

        private static float Along(Bit b) => (float)(Math.Atan2(b.Vy, b.Vx) + Math.PI / 2.0);

        private Bit B(Look look, float x, float y, float vx, float vy, float r, float life, float fall = float.NaN) => new Bit
        {
            Look = look, X = x, Y = y, Vx = vx, Vy = vy, R = r, Life = life, Fall = !float.IsNaN(fall) ? fall : look == Look.Flame ? -420f : -60f, Seed = (float)_random.NextDouble(),
        };

        private static Bit After(Bit b, float late)
        {
            b.Age = -late;
            return b;
        }

        private void Many(int count, Func<float, Bit> of)
        {
            for (int i = 0; i < count; i++) _bits.Add(of(Between(-1f, 1f)));
        }

        private float Between(float from, float to) => from + (float)_random.NextDouble() * (to - from);
        private static float Abs(float v) => Math.Abs(v);
        private static float Out(float t) => 1f - (1f - t) * (1f - t) * (1f - t);

        private static float Smooth(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return t * t * (3f - 2f * t);
        }
    }
}
