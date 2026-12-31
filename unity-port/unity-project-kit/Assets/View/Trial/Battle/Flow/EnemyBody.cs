// How far an enemy's whole body goes as it strikes, is struck, walks and falls. Departs from the JS (EnemyMotionShape and
// DefeatShape keep its numbers for Battle.unity): Koudai-san asked for larger moves of every enemy (2026-12-31). An enemy with motions of its own
// (Depiction.EnemyActs) plays those for its attack, its hits and its fall, and only walks as written here. Only the
// distances and the angles grow. The lengths are BattlePacing's, so a blow lands as soon as it did, and the body turns and
// travels whole, never stretched, so a painted head or claw keeps its shape (2026-12-28).
using System;
using Depiction;

namespace Trial.Battle
{
    public static class EnemyBody
    {
        /// <summary>The body at one moment of a move: px toward the other side, px up, degrees leaning toward the other side.</summary>
        public readonly struct Shift
        {
            public readonly float Toward, Up, Lean;
            public Shift(float toward, float up, float lean) { Toward = toward; Up = up; Lean = lean; }
        }

        /// <summary>The step in after the motion, as the blow comes (JS LUNGE_PX 46).</summary>
        public const float LungePx = 80f;

        /// <summary>How far it draws back before it drives in, and the share of the motion that takes.</summary>
        public const float WindPx = 34f, WindShare = 0.36f;

        /// <summary>The two steps in end this far from the hero's middle at the nearest, or where the JS steps ended if that is nearer.</summary>
        public const float HeroClear = 95f;

        /// <summary>An angle is whole for a body this tall or wide; a larger one leans less, since its far end travels further by the same angle.</summary>
        private const float WholeUpTo = 260f;

        public static float AngleShare(float height, float width) => Math.Min(1f, WholeUpTo / Math.Max(height, width));

        /// <summary>How far the motion travels (JS 90 / 40 / 60 / 0 / 70).</summary>
        public static float Reach(StrikeSystem system)
        {
            switch (system)
            {
                case StrikeSystem.Thrust: return 150f;
                case StrikeSystem.Sweep: return 90f;
                case StrikeSystem.Strike: return 115f;
                case StrikeSystem.Shield: return 0f;
                default: return 110f;
            }
        }

        /// <summary>`wanted` px, short of the hero `toHero` px away; `js`, the shorter step the JS took, is always left.</summary>
        public static float StopShort(float wanted, float js, float toHero, float clear = HeroClear) => Math.Max(Math.Min(wanted, js), Math.Min(wanted, toHero - clear));

        /// <summary>
        /// The one step in of an enemy with an attack of its own (EnemyActs), as long as the JS's two together (90 + 46) where the hero
        /// stands close. One that strikes from further off (`clear`) is let nearer only by less.
        /// </summary>
        public static float OwnReach(float toHero, float clear) => clear > 0f ? StopShort(230f, 90f, toHero, clear) : StopShort(230f, 136f, toHero);

        /// <summary>The share of an EnemyActs angle a figure leans: a large one less, though never so little that it is not seen.</summary>
        public static float OwnAngleShare(float height, float width, bool falling)
        {
            float share = AngleShare(height, width);
            return falling ? Math.Max(share, 0.6f) : 1.2f * Math.Max(share, 0.5f);
        }

        /// <summary>The motion at `t` (0..1, linear): it draws back and leans away, then drives `reach` px in with its weight before it.</summary>
        public static Shift Motion(StrikeSystem system, float reach, float t)
        {
            if (system == StrikeSystem.Shield)
            {
                float bell = (float)Math.Sin(t * Math.PI);
                return new Shift(-14f * bell, 26f * bell, -8f * bell);
            }
            float back = system == StrikeSystem.Sweep ? 24f : 14f, over = system == StrikeSystem.Thrust ? 14f : system == StrikeSystem.Sweep ? 22f : 18f;
            if (t < WindShare)
            {
                float w = Smooth(t / WindShare);
                return new Shift(-WindPx * w, 0f, -back * w);
            }
            float u = (t - WindShare) / (1f - WindShare), drive = 1f - (1f - u) * (1f - u);
            // from leaning away to leaning in at 0.6, and upright again as the step in takes over
            float lean = u < 0.6f ? -back + (back + over) * Smooth(u / 0.6f) : over * (1f - Smooth((u - 0.6f) / 0.4f));
            return new Shift(-WindPx + (reach + WindPx) * drive, 0f, lean);
        }

        /// <summary>A blow taken: thrown back at once, then slowly upright, shaking (JS: 7° / 12°, 10 / 20 px, and no step back).</summary>
        public static Shift Struck(bool strong, float t)
        {
            float back = (float)Math.Sin(Math.PI * Math.Sqrt(t)), shake = (float)Math.Sin(t * Math.PI * 6.0) * (strong ? 20f : 12f) * (1f - t);
            return new Shift(-(strong ? 62f : 38f) * back + shake, 0f, -(strong ? 24f : 15f) * back);
        }

        /// <summary>A walk of `cells` cells: a hop for each, the body leaning the way it goes. `along` = +1 toward the hero.</summary>
        public static Shift Walk(int cells, int along, float t)
        {
            float hop = (float)Math.Abs(Math.Sin(t * Math.PI * Math.Max(1, cells)));
            return new Shift(0f, 16f * hop, along * 7f * (float)Math.Sin(t * Math.PI));
        }

        /// <summary>The fall over the first DefeatShape.FadeFrom of `t`: thrown back and over, further than the JS 24° and 40 px down.</summary>
        public static Shift Fall(float t)
        {
            float u = Math.Min(1f, t / DefeatShape.FadeFrom), gone = u * u;
            // It is knocked off its feet first, so the drop is seen from above the floor line.
            return new Shift(-70f * u, 22f * (float)Math.Sin(u * Math.PI) - 56f * gone, -58f * gone);
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);
    }
}
