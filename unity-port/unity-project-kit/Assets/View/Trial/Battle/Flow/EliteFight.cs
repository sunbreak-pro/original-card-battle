// What tells a 精鋭 fight from a common one (encounters_and_rewards_v4.md §2.1, battle-visual-v1.md §4.15): how its
// company is named, which of them the light stands under, and how long it is announced.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Trial.Battle
{
    public static class EliteFight
    {
        public const string Kicker = "手ごわい敵";

        public const float InMs = 220f, HoldMs = 620f, OutMs = 260f;

        /// <summary>The enemies in the company by their own names, each once (2027-01-02 こうだいさん: no coined names).</summary>
        public static string NameOf(IEnumerable<string> enemyIds) =>
            string.Join("と", enemyIds.Select(BattleLayout.EnemyNameOf).Where(n => n.Length > 0).Distinct());

        /// <summary>The place in the row of the enemy with the most HP, the first of equals; −1 with nobody there.</summary>
        public static int StrongOf(IReadOnlyList<int> maxHp)
        {
            int at = -1;
            for (int i = 0; i < maxHp.Count; i++) if (at < 0 || maxHp[i] > maxHp[at]) at = i;
            return at;
        }
    }
}
