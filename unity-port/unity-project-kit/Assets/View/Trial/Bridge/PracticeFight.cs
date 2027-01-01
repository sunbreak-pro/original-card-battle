// One fight with an enemy's shade in 灰の夢 (CAMP_FACILITIES_DESIGN.md §7): at full strength, and nothing of it is kept.
using BattleCore;
using Depiction.Bridge;
using DungeonCore;
using Exploration.Bridge;

namespace Trial.Bridge
{
    public static class PracticeFight
    {
        /// <summary>The kind of room the enemy is met in, which sets its floor, its backdrop and its music.</summary>
        public static NodeKind KindOf(string enemyId) => Enemies.ById(enemyId).Rank == EnemyRank.Boss ? NodeKind.Boss : NodeKind.Battle;

        public static BattleLaunch Launch(string enemyId, CommandKit kit, DreamStay stay, int seed)
        {
            int grown = stay.Dream.Powers.MaxStamina;
            return new BattleLaunch
            {
                EnemyId = enemyId,
                Seed = seed,
                FieldCells = BattleField.CellsFor(stay.Layer, KindOf(enemyId), Enemies.ById(enemyId).Size),
                PlayerMaxHp = stay.MaxHp,
                MaxStamina = StaminaRules.BaseMaxStamina + grown,
                GrownStamina = grown,
                Commands = kit,
            };
        }
    }
}
