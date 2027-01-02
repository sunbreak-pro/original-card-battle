using System.Collections.Generic;

namespace BattleCore
{
    /// <summary>
    /// roster §18: the enemies of layer 2, ■■の秘跡. The numbers are a first proposal, set with CommandCore.Sim on the command
    /// battle's scale. Their art is not drawn yet, so they stay out of <see cref="All"/> as <see cref="LineageBosses"/> do.
    /// </summary>
    public static partial class Enemies
    {
        /// <summary>roster §18.1: 錆剣の霊兵. The first ghost one meets: it leaps between gaps 0 and 2, and its two cuts reach what it leaps to.</summary>
        public static readonly EnemyDef RustBladeWraith = Build(
            "rust_blade_wraith", "錆剣の霊兵", EnemyRank.Normal,
            maxHp: 72, maxStamina: 10, recovery: 2, size: 1,
            branchAtGapZero: new[] { "rust_cut", "sword_salute" },
            branchAtGapOneToTwo: new[] { "late_sweep", "sword_salute" },
            branchAtGapThreePlus: new[] { "late_sweep", "sword_salute" },
            lineage: EnemyLineage.Ghost,
            leapPlan: new[] { 0, 2 },
            actions: new[]
            {
                new EnemyActionDef(
                    "rust_cut", "近くを斬る", BattleAttribute.Attack, 2,
                    new Face(Power: 10, Reach: new Reach(0, 1), Statuses: new[] { Foe(StatusKind.Bleed, 1) }),
                    Description: "間合い 0〜1 に届く。出血を 1 付与する"),
                new EnemyActionDef(
                    "late_sweep", "剣で払う", BattleAttribute.Attack, 2,
                    new Face(Power: 10, Reach: new Reach(1, 3)),
                    Description: "間合い 1〜3 に届く"),
                new EnemyActionDef(
                    "sword_salute", "剣を構える", BattleAttribute.Guard, 1,
                    new Face(Guard: 3),
                    Targets: TargetKind.Self,
                    Description: "Guard 3"),
            });

        /// <summary>roster §18.2: 香炉の煙. Weak blows, but its smoke wears the player's recovery and next blow down, so a long fight is a losing one. Smoke, not a ghost: it can be pushed.</summary>
        public static readonly EnemyDef CenserSmoke = Build(
            "censer_smoke", "香炉の煙", EnemyRank.Normal,
            maxHp: 66, maxStamina: 10, recovery: 2, size: 1,
            branchAtGapZero: new[] { "heavy_smoke", "choking_smoke", "smoke_veil" },
            branchAtGapOneToTwo: new[] { "heavy_smoke", "choking_smoke", "smoke_veil" },
            branchAtGapThreePlus: new[] { "heavy_smoke", "smoke_drift" },
            lineage: EnemyLineage.Outside,
            actions: new[]
            {
                new EnemyActionDef(
                    "heavy_smoke", "まとわりつく煙", BattleAttribute.Skill, 1,
                    new Face(Reach: new Reach(0, 4), Statuses: new[] { Foe(StatusKind.Fatigue, 2) }),
                    Description: "間合い 0〜4 に届く。疲労を 2 付与する。疲労が残っているあいだは使わない",
                    NotWhileFoeHas: StatusKind.Fatigue),
                new EnemyActionDef(
                    "choking_smoke", "むせる煙", BattleAttribute.Attack, 2,
                    new Face(Power: 9, Reach: new Reach(0, 3), Statuses: new[] { Foe(StatusKind.Intimidate, 1) }),
                    Description: "間合い 0〜3 に届く。威圧を 1 付与する"),
                new EnemyActionDef(
                    "smoke_veil", "煙をまとう", BattleAttribute.Guard, 1,
                    new Face(Guard: 3),
                    Targets: TargetKind.Self,
                    Description: "Guard 3"),
                new EnemyActionDef(
                    "smoke_drift", "近づく", BattleAttribute.Guard, 1,
                    new Face(Move: 1, Guard: 2),
                    Targets: TargetKind.Self,
                    Description: "前へ 1、Guard 2"),
            });

        /// <summary>roster §18.3: 壺の小竜. Inside its jar it holds more Guard than a turn breaks; it has to put its head out to bite, and that is the turn to strike.</summary>
        public static readonly EnemyDef JarLurker = Build(
            "jar_lurker", "壺の小竜", EnemyRank.Normal,
            maxHp: 74, maxStamina: 10, recovery: 2, size: 1,
            branchAtGapZero: new[] { "jar_hide", "jar_bite" },
            branchAtGapOneToTwo: new[] { "jar_hide", "jar_bite" },
            branchAtGapThreePlus: new[] { "jar_spit", "jar_roll" },
            actions: new[]
            {
                new EnemyActionDef(
                    "jar_hide", "壺に隠れる", BattleAttribute.Guard, 1,
                    new Face(Guard: 10),
                    Targets: TargetKind.Self,
                    Description: "Guard 10。次の番は必ず噛みつく",
                    Then: "jar_bite"),
                new EnemyActionDef(
                    "jar_bite", "噛みつく", BattleAttribute.Attack, 2,
                    new Face(Power: 17, Reach: new Reach(0, 2)),
                    Description: "間合い 0〜2 に届く。2 フェーズ続けては使わない",
                    NotTwiceRunning: true),
                new EnemyActionDef(
                    "jar_spit", "瘴気の水を吐く", BattleAttribute.Attack, 1,
                    new Face(Power: 9, Reach: new Reach(3, 4), Statuses: new[] { Foe(StatusKind.Slow, SlowStacks) }),
                    Description: "間合い 3〜4 に届く。鈍足を 2 付与する。2 フェーズ続けては使わない",
                    NotTwiceRunning: true),
                new EnemyActionDef(
                    "jar_roll", "壺ごと転がる", BattleAttribute.Guard, 1,
                    new Face(Move: 2, Guard: 2),
                    Targets: TargetKind.Self,
                    Description: "前へ 2、Guard 2"),
            });

        /// <summary>roster §18.4: 石の手. It lifts itself for a whole turn, then falls on gaps 0〜2 with the heaviest blow of the layer, then lies open. Size 2, outside the lineages.</summary>
        public static readonly EnemyDef StonePalm = Build(
            "stone_palm", "石の手", EnemyRank.Normal,
            maxHp: 100, maxStamina: 10, recovery: 2, size: 2,
            branchAtGapZero: new[] { "palm_raise", "palm_flick" },
            branchAtGapOneToTwo: new[] { "palm_raise", "palm_flick" },
            branchAtGapThreePlus: new[] { "palm_crawl", "palm_raise" },
            lineage: EnemyLineage.Outside,
            actions: new[]
            {
                new EnemyActionDef(
                    "palm_raise", "振りかぶる", BattleAttribute.Guard, 1,
                    new Face(Guard: 3),
                    Targets: TargetKind.Self,
                    Description: "Guard 3。次の番は必ず振り下ろす",
                    Then: "palm_slam"),
                new EnemyActionDef(
                    "palm_slam", "振り下ろす", BattleAttribute.Attack, 3,
                    new Face(Power: 20, Reach: new Reach(0, 2)),
                    Description: "間合い 0〜2 に届く。次の番は必ず指ではじく",
                    Then: "palm_flick"),
                new EnemyActionDef(
                    "palm_flick", "指ではじく", BattleAttribute.Attack, 1,
                    new Face(Power: 9, Reach: new Reach(0, 2)),
                    Description: "間合い 0〜2 に届く"),
                new EnemyActionDef(
                    "palm_crawl", "這い寄る", BattleAttribute.Attack, 1,
                    new Face(Power: 8, Move: 2, Reach: new Reach(2, 4)),
                    Description: "間合い 2〜4 に届く。当ててから前へ 2。2 フェーズ続けては使わない",
                    NotTwiceRunning: true),
            });

        /// <summary>roster §18.5: 人魂. Comes only beside others: it mends the strongest of them every other phase.</summary>
        public static readonly EnemyDef PrayerFlame = Build(
            "prayer_flame", "人魂", EnemyRank.Normal,
            maxHp: 24, maxStamina: 10, recovery: 2, size: 1,
            branchAtGapZero: new[] { "flame_mend", "flame_ember" },
            branchAtGapOneToTwo: new[] { "flame_mend", "flame_ember" },
            branchAtGapThreePlus: new[] { "flame_mend", "flame_ember" },
            lineage: EnemyLineage.Ghost,
            leapPlan: new[] { 4, 2 },
            actions: new[]
            {
                new EnemyActionDef(
                    "flame_mend", "味方を治す", BattleAttribute.Skill, 2,
                    new Face(Statuses: new[] { Self(StatusKind.Regen, 2) }),
                    Targets: TargetKind.Self,
                    Description: "最大 HP がいちばん高い味方に再生を 2 付与する。2 フェーズ続けては使わない",
                    NotTwiceRunning: true, ForAlly: true),
                new EnemyActionDef(
                    "flame_ember", "瘴気の火", BattleAttribute.Attack, 1,
                    new Face(Power: 5, Reach: new Reach(0, 4), Statuses: new[] { Foe(StatusKind.Fatigue, 1) }),
                    Description: "間合い 0〜4 に届く。疲労を 1 付与する"),
            });

        /// <summary>roster §18.6: 子どもの影. Comes only beside others: weak, but it leaps to the player's side again and again.</summary>
        public static readonly EnemyDef ShadeChild = Build(
            "shade_child", "子どもの影", EnemyRank.Normal,
            maxHp: 28, maxStamina: 10, recovery: 2, size: 1,
            branchAtGapZero: new[] { "shade_tug", "shade_hide" },
            branchAtGapOneToTwo: new[] { "shade_tug", "shade_hide" },
            branchAtGapThreePlus: new[] { "shade_hide" },
            lineage: EnemyLineage.Ghost,
            leapPlan: new[] { 0, 1, 2 },
            actions: new[]
            {
                new EnemyActionDef(
                    "shade_tug", "服を引っ張る", BattleAttribute.Attack, 1,
                    new Face(Power: 7, Reach: new Reach(0, 1)),
                    Description: "間合い 0〜1 に届く"),
                new EnemyActionDef(
                    "shade_hide", "柱に隠れる", BattleAttribute.Guard, 1,
                    new Face(Guard: 2),
                    Targets: TargetKind.Self,
                    Description: "Guard 2"),
            });

        /// <summary>
        /// roster §18.7: 祀りの大霊, the boss. Light falls near it or far from it by turns: the player has to
        /// be on the other side when it lands. From half HP (stage_2) it rings on without a pause.
        /// </summary>
        public static readonly EnemyDef RiteKeeper = Build(
            "rite_keeper", "祀りの大霊", EnemyRank.Boss,
            maxHp: 116, maxStamina: 14, recovery: 4, size: 1,
            branchAtGapZero: RiteBase.Zero,
            branchAtGapOneToTwo: RiteBase.One,
            branchAtGapThreePlus: RiteBase.Three,
            actions: new[]
            {
                new EnemyActionDef(
                    "light_near", "光の柱・手前", BattleAttribute.Attack, 3,
                    new Face(Power: 12, Reach: new Reach(0, 2)),
                    Description: "間合い 0〜2 に届く。2 フェーズ続けては使わない",
                    NotTwiceRunning: true),
                new EnemyActionDef(
                    "light_far", "光の柱・奥", BattleAttribute.Attack, 3,
                    new Face(Power: 12, Reach: new Reach(3, 5)),
                    Description: "間合い 3〜5 に届く。2 フェーズ続けては使わない",
                    NotTwiceRunning: true),
                new EnemyActionDef(
                    "staff_sweep", "杖で払う", BattleAttribute.Attack, 2,
                    new Face(Power: 9, Reach: new Reach(0, 1)),
                    Description: "間合い 0〜1 に届く"),
                new EnemyActionDef(
                    "mute_bell", "鈴を振る", BattleAttribute.Skill, 1,
                    new Face(Reach: new Reach(0, 4), Statuses: new[] { Foe(StatusKind.Intimidate, 1), Foe(StatusKind.Fatigue, 1) }),
                    Description: "間合い 0〜4 に届く。威圧を 1、疲労を 1 付与する。威圧が残っているあいだは使わない",
                    NotWhileFoeHas: StatusKind.Intimidate),
                new EnemyActionDef(
                    "broken_prayer", "祈る", BattleAttribute.Guard, 1,
                    new Face(Guard: 4),
                    Targets: TargetKind.Self,
                    Description: "Guard 4"),
            },
            actionsPerPhase: Constants.EliteActions,
            switches: Layered(
                RiteBase,
                adaptations: new Adaptation[0],
                stages: new[]
                {
                    new Stage("stage_2", view => view.Hp <= 58,
                        tree => new Tree(
                            new[] { "light_near", "light_far", "staff_sweep", "broken_prayer" },
                            new[] { "light_far", "light_near", "staff_sweep", "broken_prayer" },
                            new[] { "light_far", "light_near", "broken_prayer" }),
                        new EnemyActionDef[0],
                        LeapPlan: new[] { 1, 3, 0 }),
                }),
            lineage: EnemyLineage.Ghost,
            leapPlan: new[] { 2, 0, 4 });

        private static Tree RiteBase => new Tree(
            new[] { "light_near", "staff_sweep", "mute_bell", "broken_prayer" },
            new[] { "light_near", "mute_bell", "broken_prayer" },
            new[] { "light_far", "mute_bell", "broken_prayer" });

        /// <summary>roster §18's enemies, in its order.</summary>
        public static readonly IReadOnlyList<EnemyDef> SecondLayer = new[]
        {
            RustBladeWraith, CenserSmoke, JarLurker, StonePalm, PrayerFlame, ShadeChild, RiteKeeper,
        };
    }
}
