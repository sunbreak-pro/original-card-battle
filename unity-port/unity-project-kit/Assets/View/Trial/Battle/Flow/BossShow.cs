// The two scenes round the fight with layer 1's boss (battle-visual-v1.md §4.16): before the first turn its shadow stands in the
// mist, the lights on its antlers come up one by one and its name is shown; once it is down the mist leaves the wood and the
// 火種 it left comes to the explorer's lantern. This is the timetable and the places; HudBossScenes draws them, and
// BattleBackdrop keeps the mist and the light after. Like the fall's (FallShow) it runs on real time.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Trial.Battle
{
    /// <summary>One moment of the opening: opacities 0..1.</summary>
    public struct BossOpeningLook
    {
        public float Mist, Shadow, Name, Rule;
    }

    /// <summary>One moment of the closing: opacities 0..1, and how far the flame is on its way to the lantern.</summary>
    public struct BossClosingLook
    {
        public float Flame, FlameAt, FlameScale, Flash, Words;
    }

    public static class BossShow
    {
        public const string BossId = "vine_crown_stag";

        /// <summary>What rises from it: by the end it has taken the boss's place in the row.</summary>
        private const string RisenId = "vine_crown_stag_sprout";

        /// <summary>Whom a win says was beaten: the boss, not what rose from it.</summary>
        public static string Beaten(string enemyId) => enemyId == RisenId ? BossId : enemyId;

        /// <summary>The name comes with the sound of a 精鋭's, the 火種 with the one of a flame that comes near.</summary>
        public const string NameSound = "sfx_elite_in", EmberSound = FallShow.ComeSound;

        // ---- the places (stage px) ----
        public const float NameY = 842f, NameSize = 84f, RuleW = 720f, WordsY = 250f, WordsSize = 40f;
        public const float FlameW = 110f, FlameH = 176f;

        // ---- the opening (ms) ----
        public const float OpenMs = 3200f;
        private const float ShadowFrom = 150f, ShadowMs = 900f, LightsFrom = 800f, LightStep = 90f, LightMs = 260f;
        public const float NameFrom = 1750f;
        private const float NameMs = 350f, OutFrom = 2650f;

        // ---- the closing (ms) ----
        public const float ClearMs = 1600f, CloseMs = 3400f;
        private const float FlameFrom = 700f, FlameInMs = 500f, WayFrom = 1500f, WayMs = 1000f, FlashMs = 500f, WordsFrom = 1000f, WordsMs = 300f, CloseOut = 3000f;

        /// <summary>Whether a fight is the one with these scenes round it.</summary>
        public static bool IsFor(BattleNodeKind kind, IEnumerable<string> enemyIds) => kind == BattleNodeKind.Boss && enemyIds.Any(id => id == BossId || id == RisenId);

        public static BossOpeningLook OpeningAt(float t)
        {
            float stay = 1f - Smooth(Part(t, OutFrom, OpenMs - OutFrom));
            return new BossOpeningLook
            {
                Mist = stay,
                Shadow = Smooth(Part(t, ShadowFrom, ShadowMs)) * stay,
                Name = Smooth(Part(t, NameFrom, NameMs)) * stay,
                Rule = Smooth(Part(t, NameFrom, NameMs + 150f)),
            };
        }

        /// <summary>The light of bud `i`, lit one after another from the lowest place to the antlers' tips.</summary>
        public static float LightAt(int i, float t) => Smooth(Part(t, LightsFrom + i * LightStep, LightMs)) * (1f - Smooth(Part(t, OutFrom, OpenMs - OutFrom)));

        /// <summary>When the last of `count` lights stands.</summary>
        public static float LightsDone(int count) => LightsFrom + (count - 1) * LightStep + LightMs;

        public static BossClosingLook ClosingAt(float t)
        {
            float way = Part(t, WayFrom, WayMs), home = WayFrom + WayMs;
            return new BossClosingLook
            {
                Flame = Smooth(Part(t, FlameFrom, FlameInMs)) * (1f - Part(t, home, 120f)),
                FlameAt = Smooth(way),
                FlameScale = (.6f + .4f * Smooth(Part(t, FlameFrom, FlameInMs))) * (1f - .75f * Smooth(way)),
                Flash = t < home ? 0f : 1f - Smooth(Part(t, home, FlashMs)),
                Words = Smooth(Part(t, WordsFrom, WordsMs)) * (1f - Smooth(Part(t, CloseOut, CloseMs - CloseOut))),
            };
        }

        /// <summary>How long the closing takes: with no 火種 left, only as long as the mist needs.</summary>
        public static float CloseLength(bool ember) => ember ? CloseMs : ClearMs;

        private static float Part(float t, float from, float length) => Math.Max(0f, Math.Min(1f, (t - from) / length));

        private static float Smooth(float t) => t * t * (3f - 2f * t);
    }
}
