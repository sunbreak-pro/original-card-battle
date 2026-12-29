using System;
using System.Collections.Generic;
using BattleCore;

namespace BattleCore.Tests
{
    /// <summary>
    /// 錆槍の竜兵 with the numbers of enemy_roster_v4.md v5.8, for the tests of a rule or of how the
    /// screen writes it: they count blows by hand and must not move each time the enemy is tuned.
    /// Its values in the game are read by PolearmTests and EnemyRosterTests. BattleCore.Tests compiles
    /// this file too.
    /// </summary>
    internal static class RulePolearm
    {
        public static readonly EnemyDef Def = Enemies.PolearmWarped with
        {
            MaxHp = 60,
            BranchAtGapZero = new[] { "shove", "guard_up", "reach_thrust" },
            BranchAtGapOneToTwo = new[] { "sweep", "reach_thrust", "guard_up" },
            BranchAtGapThreePlus = new[] { "step_forward", "guard_up" },
            Actions = new Dictionary<string, EnemyActionDef>(StringComparer.Ordinal)
            {
                ["sweep"] = new EnemyActionDef(
                    "sweep", "払い斬り", BattleAttribute.Attack, 2,
                    new Face(Power: 9, Reach: new Reach(1, 2)),
                    new Trait(TraitCondition.GapAtLeast, TraitEffect.PowerBonus, 3, Threshold: 2),
                    Description: "間合い 1〜2 に届く。間合い 2 以上: 威力 +3"),
                ["shove"] = new EnemyActionDef(
                    "shove", "柄尻の押し込み", BattleAttribute.Attack, 2,
                    new Face(Power: 6, Push: 2, Reach: Reach.Only(0)),
                    new Trait(TraitCondition.Unguarded, TraitEffect.PowerBonus, 3),
                    Description: "間合い 0 に届く。相手を 2 マス押す。無防備: 相手の Guard が 0 なら威力 +3"),
                ["reach_thrust"] = new EnemyActionDef(
                    "reach_thrust", "穂先の突き", BattleAttribute.Attack, 1,
                    new Face(Power: 5, Reach: new Reach(0, 2)),
                    Description: "間合い 0〜2 に届く"),
                ["guard_up"] = new EnemyActionDef(
                    "guard_up", "柄で受ける", BattleAttribute.Guard, 1,
                    new Face(Guard: 3), Targets: TargetKind.Self, Description: "Guard 3"),
                ["step_forward"] = new EnemyActionDef(
                    "step_forward", "踏み込み", BattleAttribute.Guard, 1,
                    new Face(Move: 1, Guard: 2), Targets: TargetKind.Self, Description: "前へ 1 動き、Guard 2 を得る"),
            },
        };
    }
}
