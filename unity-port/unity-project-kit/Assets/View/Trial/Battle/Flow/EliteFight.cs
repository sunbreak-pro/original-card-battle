// What tells a 精鋭 fight from a common one (encounters_and_rewards_v4.md §2.1, battle-visual-v1.md §4.15): the name its
// company goes by, which of them the light stands under, and how long it is announced.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Trial.Battle
{
    public static class EliteFight
    {
        public const string Kicker = "手ごわい敵";

        public const float InMs = 220f, HoldMs = 620f, OutMs = 260f;

        /// <summary>The names are Claude's proposal (2027-01-02).</summary>
        private static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [Key("polearm_warped", "forest_piper")] = "巫を守る槍",
            [Key("shadow_hound", "forest_piper")] = "笛に従う牙",
            [Key("twig_imp", "forest_slime")] = "水底の王冠",
            [Key("twig_imp", "twig_imp", "mushroom_folk")] = "茸の輪の主",
            [Key("snare_bloom", "forest_piper")] = "歌う花",
            [Key("twig_imp", "twig_imp", "great_moth")] = "灯に集う翅",
            [Key("twig_imp", "crossbow_hunter")] = "物陰の弩",
        };

        private static string Key(params string[] ids) => string.Join("+", ids.OrderBy(id => id, StringComparer.Ordinal));

        /// <summary>The company's own name, or the names of the enemies in it, each once.</summary>
        public static string NameOf(IEnumerable<string> enemyIds)
        {
            string[] ids = enemyIds.ToArray();
            return Names.TryGetValue(Key(ids), out string name) ? name
                : string.Join("・", ids.Select(BattleLayout.EnemyNameOf).Where(n => n.Length > 0).Distinct());
        }

        /// <summary>The place in the row of the enemy with the most HP, the first of equals; −1 with nobody there.</summary>
        public static int StrongOf(IReadOnlyList<int> maxHp)
        {
            int at = -1;
            for (int i = 0; i < maxHp.Count; i++) if (at < 0 || maxHp[i] > maxHp[at]) at = i;
            return at;
        }
    }
}
