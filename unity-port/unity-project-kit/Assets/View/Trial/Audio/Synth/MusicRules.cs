// The music's loudness, without Unity. The curve is the prototype's (sound.js level(): the slider squared, times two),
// raised by the quarter that the master stage takes away, so the same slider sounds the same in both.
using System;

namespace Trial.Audio.Synth
{
    public static class MusicRules
    {
        /// <summary>The level Koudai-san found right (2026-12-31).</summary>
        public const double DefaultVolume = 0.25;

        /// <summary>Seconds a piece takes to go and to come (sound.js music()).</summary>
        public const double FadeOut = 0.8, FadeIn = 1.2;

        /// <summary>The 精鋭 piece comes in low and grows over its opening (Koudai-san, 2027-01-02); from then on it loops at its full level.</summary>
        public const double SwellSeconds = 8, SwellFromDb = -14;

        private const string Swelling = "bgm_elite";

        /// <summary>The level of a piece that has played this many seconds.</summary>
        public static double Swell(string track, double seconds)
        {
            if (track != Swelling) return 1;
            double left = 1 - SoundRules.Clamp01(seconds / SwellSeconds, 1);
            return Math.Pow(10, SwellFromDb * left / 20);
        }

        /// <summary>The sources' gain for a slider of 0..1.</summary>
        public static double Gain(double volume)
        {
            double v = SoundRules.Clamp01(volume, DefaultVolume);
            return Math.Min(1, 2.5 * v * v);
        }
    }
}
