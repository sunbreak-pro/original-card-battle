// How a life of techniques shows its end (battle-visual-v1 §5.19): while the body goes down the fire leaves its lantern
// and comes toward us, to the middle of the screen; the dark closes behind it, and the words rise over the dark. This is the timetable and the places;
// HudFallCurtain draws them. It runs on real time, whatever the battle's speed, because its sounds are as long as they are.
using System;

namespace Trial.Battle
{
    /// <summary>What the curtain says, and what the app does at its moments.</summary>
    public sealed class FallTold
    {
        public string Word = BattlePlayer.LossWord;

        /// <summary>Read once as the curtain comes: the app closes the lost fight here and tells what is kept.</summary>
        public Func<System.Collections.Generic.IReadOnlyList<string>> Lines;

        public string Button = "";

        /// <summary>A second button's word, which leads back into the same fight; null for none. Read as the curtain comes, before <see cref="Lines"/>.</summary>
        public Func<string> Again;

        /// <summary>The second button was the one pressed.</summary>
        public bool TookAgain;

        /// <summary>A fight that costs nothing: the same picture without the sounds of a death.</summary>
        public bool Light;

        /// <summary>The fight's music ends as the body begins to fall, and the dark's own begins with the button, under the end of OverSound.</summary>
        public Action Hush, Mourn;
    }

    /// <summary>One moment of the curtain: opacities 0..1, scales and places.</summary>
    public struct FallLook
    {
        public float Edge, Iris, IrisScale, Dark, Flame, FlameAt, FlameScale, WordScale, Rule, Button;
    }

    public readonly struct FallShow
    {
        public const string ComeSound = "sfx_flame_come", OverSound = "sfx_gameover", LeaveSound = "sfx_to_dream";

        // ---- the places (stage px) ----
        public const float FlameX = 960f, FlameFootY = 486f, FlameW = 170f, FlameH = 272f;
        public const float WordY = 520f, WordSize = 124f, WordGap = 34f;
        public const float RuleY = 706f, RuleW = 620f;
        public const float LinesY = 736f, LineH = 44f;
        public const float ButtonY = 912f, ButtonW = 380f, ButtonH = 84f, ButtonsGap = 40f;
        public const int MostLines = 3;

        // ---- the times (ms) ----

        /// <summary>The fire stands in the middle of the screen, and the body is down (BattlePacing.PlayerDownMs is as long).</summary>
        public const float ComeMs = 1500f;

        private const float BeatMs = 600f, IrisFrom = 450f, IrisMs = 1050f, DarkFrom = 1050f, DarkMs = 600f;
        private const float FlameFrom = 80f, FlameInMs = 220f, RiseFrom = 150f, SettleMs = 350f;
        private const float WordFrom = 1700f, LetterStep = 130f, LetterMs = 480f;
        private const float LineStep = 220f, LineMs = 400f, ButtonMs = 300f;

        /// <summary>The fire's size in the lantern, and how far past its own size it comes before it settles.</summary>
        private const float Far = .12f, Near = 1.14f;

        public const float LeaveMs = 1700f;

        /// <summary>A press before the button stands plays the rest at this many times the speed.</summary>
        public const float HurryRate = 10f;

        private readonly int _letters, _lines;

        public FallShow(int letters, int lines)
        {
            _letters = Math.Max(1, letters);
            _lines = Math.Max(0, Math.Min(MostLines, lines));
        }

        public float WordAt => WordFrom;

        private float LinesFrom => WordFrom + (_letters - 1) * LetterStep + LetterMs + 100f;

        private float ButtonFrom => LinesFrom + _lines * LineStep + 250f;

        /// <summary>From here the button stands and a press leaves.</summary>
        public float ReadyAt => ButtonFrom + ButtonMs;

        public float Letter(int i, float ms) => Smooth(Part(ms, WordFrom + i * LetterStep, LetterMs));

        public float Line(int i, float ms) => Smooth(Part(ms, LinesFrom + i * LineStep, LineMs));

        public FallLook At(float t)
        {
            float come = Part(t, RiseFrom, ComeMs - RiseFrom), word = Part(t, WordFrom, LinesFrom - WordFrom);
            return new FallLook
            {
                Edge = Beat(t) * (1f - Part(t, DarkFrom, DarkMs)),
                Iris = Smooth(Part(t, IrisFrom, IrisMs * .5f)),
                IrisScale = 3f - 2f * Smooth(Part(t, IrisFrom, IrisMs)),
                Dark = Smooth(Part(t, DarkFrom, DarkMs)),
                Flame = Smooth(Part(t, FlameFrom, FlameInMs)),
                FlameAt = Smooth(come),
                // Each moment nearer by the same share, as a thing that comes at us grows.
                FlameScale = come < 1f ? Far * (float)Math.Pow(Near / Far, come) : Near - (Near - 1f) * Smooth(Part(t, ComeMs, SettleMs)),
                WordScale = 1.06f - .06f * Smooth(word),
                Rule = Smooth(Part(t, LinesFrom - 300f, 500f)),
                Button = Smooth(Part(t, ButtonFrom, ButtonMs)),
            };
        }

        /// <summary>The edge's red, beating twice, harder the second time while the body falls.</summary>
        private static float Beat(float t)
        {
            int k = (int)(t / BeatMs);
            if (t < 0f || k > 1) return 0f;
            float u = t / BeatMs - k;
            return (.65f + .3f * k) * (u < .16f ? u / .16f : 1f - (u - .16f) / .84f);
        }

        /// <summary>The leaving: the words go, the flame swells and its light fills the screen, then all of it sinks into the dark the dream opens from.</summary>
        public static (float FlameScale, float Light, float Words, float Black) LeaveAt(float ms)
        {
            float swell = Part(ms, 0f, 1000f);
            return (1f + 3.4f * swell * swell, .4f * Smooth(Part(ms, 200f, 700f)), 1f - Smooth(Part(ms, 0f, 450f)), Smooth(Part(ms, 850f, LeaveMs - 950f)));
        }

        public const int Embers = 26;

        /// <summary>One ember over the dark: it leaves the flame's height, drifts up and greys into ash.</summary>
        public static (float X, float Y, float Size, float Opacity, float Ash) Ember(int i, float ms)
        {
            float a = Hash(i, 1), b = Hash(i, 2), c = Hash(i, 3), span = 5200f + 4200f * b;
            float u = (ms / span + a) % 1f;
            float x = 1920f * Hash(i, 4) + 60f * (float)Math.Sin(ms / (900f + 700f * c) + 6.28f * a);
            return (x, 1100f - 980f * u, 3f + 5f * c, .75f * Smooth(Part(u, 0f, .15f)) * (1f - Part(u, .45f, .55f)), Part(u, .2f, .4f));
        }

        private static float Hash(int i, int salt)
        {
            double v = Math.Sin(i * 127.1 + salt * 311.7) * 43758.5453;
            return (float)(v - Math.Floor(v));
        }

        private static float Part(float t, float from, float length) => Math.Max(0f, Math.Min(1f, (t - from) / length));

        private static float Smooth(float t) => t * t * (3f - 2f * t);
    }
}
