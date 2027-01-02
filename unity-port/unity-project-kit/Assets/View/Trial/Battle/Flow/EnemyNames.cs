// What the battle calls each of its enemies: the roster's name, and A, B, … after it for those that share one, so that the
// name under an enemy's HP, the one its icon on the cells opens and the log's all point at one body (2026-12-31 Koudai-san).
using System.Collections.Generic;

namespace Trial.Battle
{
    public static class EnemyNames
    {
        /// <summary>
        /// The names of the battle's enemies, by their roster ids in the frame's order. The fallen are to be in the list, so a
        /// letter stays with its enemy. An id off the roster has "".
        /// </summary>
        public static string[] Of(IReadOnlyList<string> ids)
        {
            var names = new string[ids != null ? ids.Count : 0];
            for (int k = 0; k < names.Length; k++) names[k] = BattleLayout.EnemyNameOf(ids[k]);
            var lettered = new string[names.Length];
            for (int k = 0; k < names.Length; k++)
            {
                int before = 0, all = 0;
                for (int j = 0; j < names.Length; j++)
                {
                    if (names[j] != names[k]) continue;
                    all++;
                    if (j < k) before++;
                }
                lettered[k] = all > 1 && names[k].Length > 0 ? names[k] + (char)('A' + before) : names[k];
            }
            return lettered;
        }
    }
}
