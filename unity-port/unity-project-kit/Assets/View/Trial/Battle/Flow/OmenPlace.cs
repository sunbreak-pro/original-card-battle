// Where an enemy's omen stands (battle-visual-v1 §4.4, #1081): over its own head, whoever stands beside it. A unity addition:
// the JS hangs a 200 × 98 plate over the row's highest head, and over a tall enemy at a fixed y.
using System;

namespace Trial.Battle
{
    public static class OmenPlace
    {
        /// <summary>No omen stands higher: under the guide line and the stance lists' high place (y 144). A head above it has the omen across it.</summary>
        public const float MinTop = 150f;

        /// <summary>The next omen's top over the omen's: 34 tall, its foot 6 px into the omen's row.</summary>
        public const float PlanRise = 28f;

        /// <summary>The strip under an omen, with the 6 px between them.</summary>
        public const float StripRise = 18f;

        /// <summary>An omen this far off its head's middle needs the ▼ to say whose it is.</summary>
        public const float TailFrom = 24f;

        /// <summary>The omen's top, its foot (the strip's, where it has one) 14 px over the head and `lift` px more.</summary>
        public static float Top(float headTop, bool strip, bool plan, float lift = 0f) =>
            Math.Max(MinTop + (plan ? PlanRise : 0f), headTop - L.Omen.OverHead - L.Omen.H - (strip ? StripRise : 0f) - lift);
    }
}
