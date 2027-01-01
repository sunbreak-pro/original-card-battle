// A push against an enemy that cannot be pushed (command_battle_v1 §2, 2027-01-02 Koudai-san): the blade holds against it, water breaks
// on its body, and then he is the one who goes back. The times are the prototype's (motions.js, strain and hop of divert_x and surge_x;
// game.js, contest).
using System.Collections.Generic;

namespace Depiction
{
    public static class PushedBack
    {
        /// <summary>Seconds in the motion: the blade meets the enemy, he begins to slide, he stands again.</summary>
        private static readonly Dictionary<string, (float Meets, float Slides, float Stands)> Times = new Dictionary<string, (float, float, float)>
        {
            ["divert_x"] = (.28f, .70f, 1.06f), ["surge_x"] = (.34f, .72f, 1.08f),
        };

        public static IEnumerable<string> Motions => Times.Keys;

        public static bool Is(string motion) => motion != null && Times.ContainsKey(motion);

        public static float SlideMs(string motion) => (Times[motion].Stands - Times[motion].Slides) * 1000f;

        /// <summary>What is thrown while the two hold: three waves that break on the enemy, weaker each time; then a trail after the heels.</summary>
        public static IReadOnlyList<ElementBurst> Thrown(string motion)
        {
            (float meets, float slides, _) = Times[motion];
            float held = slides - meets;
            var bursts = new List<ElementBurst>
            {
                new ElementBurst(meets, "break", 230f), new ElementBurst(meets + held * .42f, "break", 161f), new ElementBurst(meets + held * .74f, "break", 138f),
            };
            for (int i = 0; i < 5; i++) bursts.Add(new ElementBurst(slides + i * .06f, "trail", 210f - 20f * i));
            return bursts;
        }

        /// <summary>The enemy leans in against the blade, and back once he has gone (stage px towards him), `ms` after the two met.</summary>
        public static float Lean(string motion, float ms)
        {
            float held = (Times[motion].Slides - Times[motion].Meets) * 1000f, from = held * .55f;
            float t = ms < held ? (ms - from) / (held - from) : 1f - (ms - held) / LeanBackMs;
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return 20f * t * t * (3f - 2f * t);
        }

        public const float LeanBackMs = 520f;

        public static float MeetsAt(string motion) => Times[motion].Meets;

        public static float SlidesAt(string motion) => Times[motion].Slides;
    }
}
