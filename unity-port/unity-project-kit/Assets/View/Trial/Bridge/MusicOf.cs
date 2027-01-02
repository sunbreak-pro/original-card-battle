// Which piece plays where (sound.md's choices, Koudai-san 2026-12-31): the strings by day, the cello by night, the slow
// strings in a fight (by turns with the 剣舞 in three since 2027-01-02), and the 和風 piece against the great stag. The files are Resources/Trial/Sound/<name>.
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
        public const string SwordDance = "bgm_battle_sword_dance";
        public const string Stag = "bgm_boss_wafu";

        /// <summary>Kept for the stronger bosses (2026-12-31).</summary>
        public const string DeepBoss = "bgm_boss_majestic";

        // Chosen on 2027-01-02.
        public const string Elite = "bgm_elite", Dream = "bgm_dream", Title = "bgm_title";

        private const string StagId = "vine_crown_stag";

        /// <summary>Under the dark of a fall, once the word stands (FallShow).</summary>
        public const string Fall = "bgm_fall";

        public static string Exploring(bool night) => night ? Night : Day;

        /// <param name="fight">How many fights have opened before this one: the two common pieces take turns.</param>
        public static string Fighting(NodeKind kind, IEnumerable<string> enemyIds, int fight) =>
            enemyIds.Contains(StagId) ? Stag : kind == NodeKind.Boss ? DeepBoss : kind == NodeKind.Elite ? Elite : fight % 2 == 1 ? SwordDance : Fight;
    }
}
