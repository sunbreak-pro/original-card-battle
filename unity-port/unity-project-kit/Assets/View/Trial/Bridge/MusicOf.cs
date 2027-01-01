// Which piece plays where (sound.md's choices, Koudai-san 2026-12-31): the strings by day, the cello by night, the slow
// strings in a fight, and the 和風 piece against the great stag. The files are Resources/Trial/Sound/<name>.
using System.Collections.Generic;
using System.Linq;
using DungeonCore;

namespace Trial.Bridge
{
    public static class MusicOf
    {
        public const string Day = "bgm_mid_strings";
        public const string Night = "bgm_night_cello";
        public const string Fight = "bgm_battle_strings_slow10";
        public const string Stag = "bgm_boss_wafu";

        /// <summary>Kept for the stronger bosses (2026-12-31).</summary>
        public const string DeepBoss = "bgm_boss_majestic";

        /// <summary>灰の夢 (chosen 2027-01-02).</summary>
        public const string Dream = "bgm_dream";

        // Asked for on 2027-01-02 and not chosen yet; until the files are there the spare handed to ITrialAudio.SetMusic plays.
        public const string Elite = "bgm_elite", Title = "bgm_title";

        private const string StagId = "vine_crown_stag";

        /// <summary>Under the dark of a fall, once the word stands (FallShow).</summary>
        public const string Fall = "bgm_fall";

        public static string Exploring(bool night) => night ? Night : Day;

        public static string Fighting(NodeKind kind, IEnumerable<string> enemyIds) =>
            enemyIds.Contains(StagId) ? Stag : kind == NodeKind.Boss ? DeepBoss : kind == NodeKind.Elite ? Elite : Fight;
    }
}
