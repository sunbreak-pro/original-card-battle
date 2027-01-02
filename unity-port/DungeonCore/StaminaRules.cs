using System;

namespace DungeonCore
{
    /// <summary>
    /// Max stamina and field recovery on the exploration side. The 瘴気 gauge that used to lower max stamina left
    /// the exploration (concept-v3.md §6, #888), so only the temporary modifiers move the maximum now.
    /// </summary>
    public static class StaminaRules
    {
        /// <summary>Base max stamina before any modifier (battle_core_v4.md §1).</summary>
        public const int BaseMaxStamina = 10;

        public const int MaxStaminaFloor = 3;

        /// <summary>
        /// The same ceiling as the battle's (battle_core_v4.md §1, #822), so a battle takes every maximum the
        /// exploration hands it (#901).
        /// </summary>
        public const int MaxStaminaCeil = 20;

        /// <summary>
        /// The temporary modifiers together stop at +10, so rests and meals can reach the ceiling of 20 (#901).
        /// The name is kept from the symmetric ±4 it replaced (battle_core_v3.md §3.1).
        /// </summary>
        public const int TempModClamp = 10;

        /// <summary>The lower stop stays at −4: #901 widened only the upper one (miasma_and_battle_v4.md §2).</summary>
        public const int TempModFloor = -4;

        /// <summary>Stamina recovered outside battle, once per new node (concept-v3.md §12-16).</summary>
        public const int FieldRecovery = 3;

        /// <summary>
        /// Stamina one move on the map takes in a run whose moves tire (ExplorationState.MovesTire,
        /// dungeon_exploration_v4.md §3.4), down to 0. There <see cref="WinRecovery"/> comes with a won encounter, and a new node gives nothing.
        /// </summary>
        public const int MoveCost = 1;

        /// <summary>
        /// Stamina a won encounter gives back in a run whose moves tire. 5 is provisional: 3 let too few first
        /// dives through layer 1 (dungeon_exploration_v4.md §3.4). Setting it to 3 is the whole way back.
        /// </summary>
        public const int WinRecovery = 5;

        /// <summary>The same with the 火種 that was chosen for it (CAMP_FACILITIES_DESIGN.md §7.2). Provisional.</summary>
        public const int WinRecoveryRaised = 8;

        /// <summary>max = clamp(base + clamp(temp, −4..+10), 3..20); the base is 10 plus what the explorer's 証 gave.</summary>
        public static int MaxStamina(int tempModifierSum, int baseMax = BaseMaxStamina)
        {
            int temp = ClampTemp(tempModifierSum);
            return Math.Max(MaxStaminaFloor, Math.Min(MaxStaminaCeil, baseMax + temp));
        }

        /// <summary>A sum of temporary modifiers, held inside <see cref="TempModFloor"/>..<see cref="TempModClamp"/>.</summary>
        public static int ClampTemp(int tempModifierSum) =>
            Math.Max(TempModFloor, Math.Min(TempModClamp, tempModifierSum));
    }
}
