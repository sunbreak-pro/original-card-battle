// The light round the hero while his next attack is strengthened (集中), and the motes a technique draws to its blade: the
// prototype's (command-battle/game/rig.js _g and glow, the colours of its dust shader). Every bit of it rises from outside the
// outline or from the feet, and all of it is drawn behind the figure (command_battle_v1 §5.2.3).
using System;
using System.Collections.Generic;

namespace Depiction
{
    /// <summary>The colour of that light: the prototype's fig.tone.</summary>
    public enum StrengthTone
    {
        Ember,
        Moon,
        Water,
    }

    public sealed class StrengthLight
    {
        /// <summary>How strong it stands while the next attack is strengthened and no motion says otherwise.</summary>
        public const float Held = 0.55f;

        // Wisps and motes born in a second at full strength, and how much of a second's way the strength goes in one (1/s).
        private const float WispsPerSecond = 85f, MotesPerSecond = 95f, Ease = 7f;
        private const float Drag = 0.8f, Lift = -60f;
        private const float Floor = 1428f;
        private static readonly SwayPoint Hip = new SwayPoint(520f, 860f), Middle = new SwayPoint(520f, 760f), Grip = new SwayPoint(530f, 715f), Tip = new SwayPoint(426f, 98f);

        private static readonly AuraColor[] Wisp = { new AuraColor(255, 170, 62), new AuraColor(228, 224, 212), new AuraColor(96, 214, 218) };
        private static readonly AuraColor[] Round = { new AuraColor(255, 158, 51), new AuraColor(0, 0, 0), new AuraColor(64, 217, 230) };
        private static readonly float[] WispAlpha = { 0.2f, 0.3f, 0.2f }, RoundAlpha = { 0.3f, 0f, 0.28f };
        private static readonly AuraColor Mote = new AuraColor(255, 236, 190);

        private struct Bit
        {
            public float X, Y, Vx, Vy, R, Age, Life;
            public int Shape;
            public bool IsMote;
        }

        private readonly Random _random = new Random(7);
        private readonly List<Bit> _bits = new List<Bit>();
        private float _strength, _wisps, _motes, _clock;

        /// <summary>The dots as of the last step, in px of the standing picture.</summary>
        public readonly List<AuraDot> Dots = new List<AuraDot>();

        public bool Shown => _strength > 0.03f || _bits.Count > 0;

        public void Clear()
        {
            _strength = _wisps = _motes = 0f;
            _bits.Clear();
            Dots.Clear();
        }

        /// <param name="strength">How strong it is to be: 0 lets it go out.</param>
        /// <param name="gathers">Whether the blade draws motes in.</param>
        /// <param name="moved">Where a point of a part of the standing picture lies now (FigureRig.Moved).</param>
        public void Step(float seconds, float strength, bool gathers, StrengthTone tone, Func<int, SwayPoint, SwayPoint> moved)
        {
            _clock += seconds;
            _strength += (strength - _strength) * Math.Min(1f, seconds * Ease);
            if (_strength > 0.03f)
            {
                _wisps += seconds * WispsPerSecond * _strength;
                for (; _wisps > 1f; _wisps--) _bits.Add(NewWisp(moved(FigureRig.Body, Hip)));
            }
            if (gathers)
            {
                _motes += seconds * MotesPerSecond;
                for (; _motes > 1f; _motes--) _bits.Add(NewMote(moved));
            }

            Dots.Clear();
            int kind = (int)tone;
            if (_strength > 0.03f && RoundAlpha[kind] > 0f)
            {
                SwayPoint at = moved(FigureRig.Body, Middle);
                Dots.Add(new AuraDot(at.X, at.Y, 880f, 1400f, 0f, RoundAlpha[kind] * _strength * (0.93f + 0.07f * (float)Math.Sin(_clock * 3.1f)), Round[kind], FigureAura.Glow));
            }
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                Bit b = _bits[i];
                b.Age += seconds;
                if (b.Age >= b.Life)
                {
                    _bits.RemoveAt(i);
                    continue;
                }
                b.X += b.Vx * seconds;
                b.Y += b.Vy * seconds;
                b.Vx *= 1f - Drag * seconds;
                b.Vy = b.Vy * (1f - Drag * seconds) + Lift * seconds;
                if (b.Y > Floor + 16f) (b.Y, b.Vy) = (Floor + 16f, -0.3f * b.Vy);
                _bits[i] = b;
                float k = b.Age / b.Life;
                if (b.IsMote)
                {
                    float size = b.R * (1f - 0.5f * k) * 3f;
                    Dots.Add(new AuraDot(b.X, b.Y, size, size, 0f, 0.9f * (1f - k * k), Mote, FigureAura.Glow));
                }
                else
                {
                    float size = b.R * (0.8f + 1.1f * k);
                    Dots.Add(new AuraDot(b.X, b.Y, 2.3f * size, 2f * size, 0f, WispAlpha[kind] * Smooth(k / 0.3f) * (1f - Smooth((k - 0.35f) / 0.65f)), Wisp[kind], b.Shape));
                }
            }
        }

        private Bit NewWisp(SwayPoint hip)
        {
            bool low = _random.NextDouble() < 0.3;
            float side = _random.NextDouble() < 0.5 ? -1f : 1f, up = Any(0f, 1f);
            // Over the head it may stand anywhere; beside the body only outside the outline, which narrows upward.
            float x = low ? Any(-270f, 270f) : up > 0.82f ? Any(-150f, 150f) : side * Any(165f, 265f) * (1f - 0.25f * up);
            return new Bit
            {
                X = hip.X + x, Y = low ? Floor - Any(0f, 30f) : Floor - 60f + (hip.Y - 700f - Floor + 60f) * up, Vx = low ? Any(-30f, 30f) : side * Any(5f, 45f), Vy = -Any(60f, 210f),
                R = Any(60f, 115f) * (0.75f + 0.35f * _strength), Life = Any(0.7f, 1.3f), Shape = _random.Next(FigureAura.Wisps),
            };
        }

        private Bit NewMote(Func<int, SwayPoint, SwayPoint> moved)
        {
            float turn = Any(0f, 6.28f), far = Any(230f, 480f), life = Any(0.22f, 0.4f), along = Any(0.2f, 0.9f), cos = (float)Math.Cos(turn), sin = (float)Math.Sin(turn);
            SwayPoint at = moved(FigureRig.Sword, new SwayPoint(Grip.X + (Tip.X - Grip.X) * along, Grip.Y + (Tip.Y - Grip.Y) * along));
            return new Bit { X = at.X + cos * far, Y = at.Y + sin * far, Vx = -cos * far / life * 1.1f, Vy = -sin * far / life * 1.1f, R = Any(9f, 19f), Life = life, IsMote = true };
        }

        private float Any(float from, float to) => from + (float)_random.NextDouble() * (to - from);

        private static float Smooth(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return t * t * (3f - 2f * t);
        }
    }
}
