namespace BattleCore
{
    /// <summary>
    /// swordsman_cards_v4.md §3: the learned thirty-seven (#41-#79 less the four v4.10 dropped, #824, and the six
    /// v4.11 dropped, #830, then #84 背水の陣 and #85 覚醒 with their rules, #826, and v4.18's five #86〜#90), in canon order, grouped by where
    /// they are found. None of them is 素直; all but #84 and #85 carry a trait, except #60 and #63, which joined
    /// the starter (§2.1) and carry none since #1038.
    /// </summary>
    public static partial class CardCatalog
    {
        // ---- Boss: 大黒蛇 セルク ----

        /// <summary>#41. Fatigues on the hit, +5 into a fatigued foe.</summary>
        public static readonly CardDef MiasmaBlade = new CardDef(
            "miasma_blade", "瘴気の刃", BattleAttribute.Attack | BattleAttribute.Skill, 1,
            new Face(Power: 5, Statuses: new[] { Foe(StatusKind.Fatigue, 2) }),
            FoeHas(StatusKind.Fatigue, TraitEffect.PowerBonus, 5),
            Description: "疲れた相手を瘴気の刃で削る");

        /// <summary>#42. Stance: each hit taken gives 3 Guard and a stamina point, once a turn; costs one less while regenerating.</summary>
        public static readonly CardDef PriestPrayer = new CardDef(
            "priest_prayer", "司祭の祈り", BattleAttribute.Stance, 2,
            new Face(Stance: new StanceDef(StanceHook.OnHit, Guard: 3, Stamina: 1, OncePerTurn: true)),
            SelfHas(StatusKind.Regen, TraitEffect.CostDown, 1),
            Targets: TargetKind.Self,
            Description: "痛みを力に変える型");

        /// <summary>#43. Stance: 3 Guard on turns that start at a gap of 2 or more; a follow-up into a fragile foe (v4.13, #999).</summary>
        public static readonly CardDef PurgeFlash = new CardDef(
            "purge_flash", "遠間の構え", BattleAttribute.Stance, 2,
            new Face(Stance: new StanceDef(StanceHook.TurnStart, StanceWhen.GapAtLeast, Threshold: 2, Guard: 3)),
            FoeHas(StatusKind.Fragile, TraitEffect.FollowUp, Constants.FollowUpPower),
            Targets: TargetKind.Self,
            Description: "離れた場所で光を纏う");

        // ---- Boss: 獄竜 ガルド ----

        /// <summary>#44. Reaches 0〜2 (width 3, so 13, not the 15 of 0〜1) with a break; a heavy blow on a chain.</summary>
        public static readonly CardDef LineLash = new CardDef(
            "line_lash", "糸打ち", BattleAttribute.Attack, 2,
            new Face(Power: 13, Break: 2, Reach: new Reach(0, 2)),
            When(TraitCondition.Chain, TraitEffect.HeavyBlow),
            Description: "糸を鞭のように打ち続けて骨を折る");

        /// <summary>
        /// #45. Stance: each blow that lands after the holder moved this turn slows the foe 2 (v4.14, #903); a 追撃 when
        /// adjacent (#257 gave it 追撃 for the 威力 +3 that had no attack face left to land on).
        /// </summary>
        public static readonly CardDef AbyssStance = new CardDef(
            "abyss_stance", "変幻の構え", BattleAttribute.Stance, 3,
            new Face(Stance: new StanceDef(StanceHook.StatusOnAttack, StanceWhen.MovedThisTurn, Status: StatusKind.Slow, StatusStacks: 2)),
            AtMost(0, TraitEffect.FollowUp, Constants.FollowUpPower),
            Targets: TargetKind.Self,
            Description: "動き回って相手の足並みを乱す型");

        // ---- Boss: 歪みの根 ----

        /// <summary>#47. Stance: 5 Guard at the end of turns ended at a gap of 2 or more; +3 Guard now after a skill.</summary>
        public static readonly CardDef RootStride = new CardDef(
            "root_stride", "根渡り", BattleAttribute.Stance, 3,
            new Face(Stance: new StanceDef(StanceHook.TurnEnd, StanceWhen.GapAtLeast, Threshold: 2, Guard: 5)),
            Combo(BattleAttribute.Skill, TraitEffect.GuardBonus, 3),
            Targets: TargetKind.Self,
            Description: "伸びる根の上に立ち、離れて守る");

        /// <summary>#48. Reaches 0〜3 (width 5, so 8, not the 15 of 0〜1); a heavy blow when desperate (v4.13, #999).</summary>
        public static readonly CardDef ThornShot = new CardDef(
            "thorn_shot", "棘の一射", BattleAttribute.Attack, 2,
            new Face(Power: 8, Reach: new Reach(0, 3)),
            When(TraitCondition.Desperate, TraitEffect.HeavyBlow),
            Description: "息が尽きかけても、棘を遠くへ飛ばす");

        /// <summary>
        /// #49. Stance: breaks 1 each time an enemy moves itself; a draw while the foe is slowed (#257
        /// gave it ドロー +1 for the 疲労 it could no longer put on anyone).
        /// </summary>
        public static readonly CardDef RootBind = new CardDef(
            "root_bind", "根縛り", BattleAttribute.Stance, 1,
            new Face(Stance: new StanceDef(StanceHook.BreakOnFoeMove, Break: 1)),
            FoeHas(StatusKind.Slow, TraitEffect.Draw, 1),
            Targets: TargetKind.Self,
            Description: "根を張って相手の足を縫う");

        // ---- Elite: 鉄壁の門竜 ----

        /// <summary>#50. Column-3 Guard, +3 into an attack omen.</summary>
        public static readonly CardDef Bulwark = new CardDef(
            "bulwark", "城壁の受け", BattleAttribute.Guard, 3,
            new Face(Guard: 15),
            OmenIs(OmenKind.Attack, TraitEffect.GuardBonus, 3),
            Targets: TargetKind.Self,
            Description: "城壁のように受ける");

        // ---- Elite: 統牙の長竜 ----

        /// <summary>#52. Empowers self and fatigues the foe at 0〜2; a follow-up while already empowered.</summary>
        public static readonly CardDef PackHowl = new CardDef(
            "pack_howl", "群れの咆哮", BattleAttribute.Skill, 2,
            new Face(Reach: new Reach(0, 2), Statuses: new[] { Self(StatusKind.Empower, 2), Foe(StatusKind.Fatigue, 2) }),
            SelfHas(StatusKind.Empower, TraitEffect.FollowUp, Constants.FollowUpPower),
            Description: "咆哮で己を奮わせ相手を疲れさせる");

        // ---- Elite: 不退の槍竜 ----

        /// <summary>#55. Column-1 Guard with parry; +3 when it leaves the hand thin.</summary>
        public static readonly CardDef RiposteStance = new CardDef(
            "riposte_stance", "返しの構え", BattleAttribute.Guard | BattleAttribute.Skill, 1,
            new Face(Guard: 3, Statuses: new[] { Self(StatusKind.Parry, 2) }),
            When(TraitCondition.Thin, TraitEffect.GuardBonus, 3),
            Targets: TargetKind.Self,
            Description: "手が尽きても受けて返す");

        /// <summary>#57. Stance: bleeds the attacker 1 on each hit taken; +3 Guard now into a bleeding foe.</summary>
        public static readonly CardDef SpearWall = new CardDef(
            "spear_wall", "槍衾", BattleAttribute.Stance, 1,
            new Face(Stance: new StanceDef(StanceHook.OnHit, Status: StatusKind.Bleed, StatusStacks: 1)),
            FoeHas(StatusKind.Bleed, TraitEffect.GuardBonus, 3),
            Targets: TargetKind.Self,
            Description: "触れた者を刺す受け");

        // ---- Exploration: 一層 ----

        /// <summary>#58. Adjacent only: Guard and a push of one cell; a stamina point as the third play or later.</summary>
        public static readonly CardDef ShieldPush = new CardDef(
            "shield_push", "盾押し", BattleAttribute.Guard, 2,
            new Face(Guard: 6, Push: 1, Reach: Reach.Only(0)),
            When(TraitCondition.Finisher, TraitEffect.StaminaGain, 1),
            Description: "盾で押して間合いを空ける");

        /// <summary>#60. Leaps back two and draws. A starter card (§2.1), so it carries no trait (#1038).</summary>
        public static readonly CardDef LeapBack = new CardDef(
            "leap_back", "跳び退り", BattleAttribute.None, 1,
            new Face(Move: -2, Draw: 1),
            Targets: TargetKind.Self,
            Description: "斬ってから跳んで退く");

        // ---- Exploration: 二層 ----

        /// <summary>#61. Hits, then steps in one; +3 while focused (v4.13, #999).</summary>
        public static readonly CardDef RisingCut = new CardDef(
            "rising_cut", "斬り上げ", BattleAttribute.Attack, 3,
            new Face(Power: 16, Move: 1),
            SelfHas(StatusKind.Focus, TraitEffect.PowerBonus, 3),
            Description: "溜めた力で踏み込み、下から斬り上げる");

        /// <summary>#63. Dashes forward two and regains a stamina point. A starter card (§2.1), so it carries no trait (#1038).</summary>
        public static readonly CardDef DashIn = new CardDef(
            "dash_in", "駆け込み", BattleAttribute.None, 1,
            new Face(Move: 2, StaminaGain: 1),
            Targets: TargetKind.Self,
            Description: "遠くから駆けて視野を広げる");

        // ---- Exploration: 三層 ----

        /// <summary>#64. Guard while stepping in one; on a chain, a follow-up for the next attack face this turn (v4.13, #999).</summary>
        public static readonly CardDef GuardWalk = new CardDef(
            "guard_walk", "受け歩き", BattleAttribute.Guard, 2,
            new Face(Guard: 6, Move: 1),
            When(TraitCondition.Chain, TraitEffect.FollowUp, Constants.FollowUpPower),
            Targets: TargetKind.Self,
            Description: "受けを重ねて歩み寄り、次の一太刀につなぐ");

        /// <summary>#66. Guard with focus and regen; +1 recovery next turn while focused.</summary>
        public static readonly CardDef CalmGuard = new CardDef(
            "calm_guard", "静の受け", BattleAttribute.Guard | BattleAttribute.Skill, 3,
            new Face(Guard: 10, Statuses: new[] { Self(StatusKind.Focus, 2), Self(StatusKind.Regen, 3) }),
            SelfHas(StatusKind.Focus, TraitEffect.NextTurnRecovery, 1),
            Targets: TargetKind.Self,
            Description: "受けながら次の一手を溜める");

        // ---- Exploration: 四層 ----

        /// <summary>#67. Guard with intimidate and fatigue at 0〜1; +3 Guard when adjacent.</summary>
        public static readonly CardDef Deflect = new CardDef(
            "deflect", "弾き", BattleAttribute.Guard | BattleAttribute.Skill, 2,
            new Face(Guard: 6, Statuses: new[] { Foe(StatusKind.Intimidate, 2), Foe(StatusKind.Fatigue, 2) }),
            AtMost(0, TraitEffect.GuardBonus, 3),
            Description: "間近で弾いて手を鈍らせる");

        /// <summary>#68. Attack only since v4.10 (#824): a 転換 needs a Guard face, so the finisher became a heavy blow.</summary>
        public static readonly CardDef CrescentCut = new CardDef(
            "crescent_cut", "三日月斬り", BattleAttribute.Attack, 2,
            new Face(Power: 15),
            When(TraitCondition.Finisher, TraitEffect.HeavyBlow),
            Description: "手を尽くした後、弧を描いて大きく振り抜く");

        /// <summary>#69. Adjacent only (width 1, so 11, not the 10 of 0〜1) with intimidate and fatigue; +3 on a chain.</summary>
        public static readonly CardDef PommelStrike = new CardDef(
            "pommel_strike", "柄頭打ち", BattleAttribute.Attack | BattleAttribute.Skill, 2,
            new Face(Power: 11, Reach: Reach.Only(0), Statuses: new[] { Foe(StatusKind.Intimidate, 2), Foe(StatusKind.Fatigue, 2) }),
            When(TraitCondition.Chain, TraitEffect.PowerBonus, 3),
            Description: "続けざまに柄頭で顔を打つ");

        // ---- Exploration: 五層 ----

        /// <summary>#71. Stance: 3 Guard at turn starts facing an attack omen; a draw now once the foe is broken (v4.13, #999).</summary>
        public static readonly CardDef KeenEye = new CardDef(
            "keen_eye", "見切りの目", BattleAttribute.Stance, 2,
            new Face(Stance: new StanceDef(StanceHook.TurnStart, StanceWhen.OmenAttack, Guard: 3)),
            When(TraitCondition.Broken, TraitEffect.Draw, 1),
            Targets: TargetKind.Self,
            Description: "来る一撃も、息の切れた隙も見切る");

        /// <summary>#72. 3 Guard (the two-face column-1 Guard) and empower (防御 since v4.5); regen 1 when desperate.</summary>
        public static readonly CardDef Resolve = new CardDef(
            "resolve", "覚悟", BattleAttribute.Guard | BattleAttribute.Skill, 1,
            new Face(Guard: 3, Statuses: new[] { Self(StatusKind.Empower, 2) }),
            When(TraitCondition.Desperate, TraitEffect.Status, grant: Self(StatusKind.Regen, 1)),
            Targets: TargetKind.Self,
            Description: "追い詰められて腹を括り、受け止める");

        // ---- Exploration: 六層 ----

        /// <summary>#73. The one card reaching 2〜3 (two faces, width 3: 14, not the 16 of 0〜1): hits, then dashes in two; a stamina point from a gap of 3.</summary>
        public static readonly CardDef GaleThrust = new CardDef(
            "gale_thrust", "疾風突き", BattleAttribute.Attack, 3,
            new Face(Power: 14, Move: 2, Reach: new Reach(2, 3)),
            AtLeast(3, TraitEffect.StaminaGain, 1),
            Description: "離れた所から突き、風のように詰める");

        /// <summary>#74. Stance: push and pull no longer move the holder; +3 Guard now into an intimidated foe.</summary>
        public static readonly CardDef AnchorStance = new CardDef(
            "anchor_stance", "錨の構え", BattleAttribute.Stance, 1,
            new Face(Stance: new StanceDef(StanceHook.PushImmune)),
            FoeHas(StatusKind.Intimidate, TraitEffect.GuardBonus, 3),
            Targets: TargetKind.Self,
            Description: "怯んだ相手に押されない型");

        /// <summary>#75. Column-1 attack that breaks 2 (#208); a heavy blow once the foe is broken.</summary>
        public static readonly CardDef VitalThrust = new CardDef(
            "vital_thrust", "急所突き", BattleAttribute.Attack, 1,
            new Face(Power: 7, Break: 2),
            When(TraitCondition.Broken, TraitEffect.HeavyBlow),
            Description: "崩れた急所を突く");

        /// <summary>#76. Attack and Guard; into an attack omen, half the Guard joins the power.</summary>
        public static readonly CardDef EvadeCut = new CardDef(
            "evade_cut", "躱し斬り", BattleAttribute.Attack | BattleAttribute.Guard, 2,
            new Face(Power: 10, Guard: 6),
            OmenIs(OmenKind.Attack, TraitEffect.Convert),
            Description: "躱した分を刃に変える");

        // ---- Exploration: 七層 ----

        /// <summary>#77. Reaches 0〜2 (two faces, width 3: 8, not the 10 of 0〜1) with bleed 2, one more stack from a gap of 2 or more.</summary>
        public static readonly CardDef BloodDance = new CardDef(
            "blood_dance", "血の舞", BattleAttribute.Attack | BattleAttribute.Skill, 2,
            new Face(Power: 8, Reach: new Reach(0, 2), Statuses: new[] { Foe(StatusKind.Bleed, 2) }),
            AtLeast(2, TraitEffect.Status, grant: Foe(StatusKind.Bleed, 1)),
            Description: "流れた血の分だけ舞う");

        /// <summary>
        /// #78. Stance: +3 on attacks at a bleeding foe; a 追撃 while empowered (#257 gave it 追撃 for
        /// the 重撃 that had no attack face left to land on).
        /// </summary>
        public static readonly CardDef WolfStance = new CardDef(
            "wolf_stance", "大狼の構え", BattleAttribute.Stance, 2,
            new Face(Stance: new StanceDef(StanceHook.AttackBonus, StanceWhen.TargetHasStatus, Status: StatusKind.Bleed, Power: 3)),
            SelfHas(StatusKind.Empower, TraitEffect.FollowUp, Constants.FollowUpPower),
            Targets: TargetKind.Self,
            Description: "傷ついた獲物を追う型");

        /// <summary>
        /// #79. Hits at 1〜2, then steps in one; +5 after a move this turn (v4.13, #999). The +2 it carried for the rare
        /// move omen (#208) left with that condition, so the face is the band's 10 (two faces, width 2).
        /// </summary>
        public static readonly CardDef ShadowLunge = new CardDef(
            "shadow_lunge", "影踏み", BattleAttribute.Attack, 2,
            new Face(Power: 10, Move: 1, Reach: new Reach(1, 2)),
            When(TraitCondition.Moved, TraitEffect.PowerBonus, 5),
            Description: "動いた勢いのまま影を踏んで斬る");

        // ---- v4.10 (#824): the two stances whose rules #826 wrote, after the dragon god's three (#81〜#83, not in the core) ----

        /// <summary>
        /// #84 (探索: 七層). Stance: attack blows ×3 and attack blows taken ×2; a second copy adds
        /// nothing (#826). No trait: the effect is large enough to measure on its own first (§5 の 18).
        /// </summary>
        public static readonly CardDef Backwater = new CardDef(
            "backwater", "背水の陣", BattleAttribute.Stance, 3,
            new Face(Stance: new StanceDef(StanceHook.Multiplier, PowerTimes: 3, TakenTimes: 2)),
            Targets: TargetKind.Self,
            Description: "退路を断ち、受ける傷と引き換えに斬る型");

        /// <summary>
        /// #85 (ボス: 獄竜 ガルド). Stance, the one card that starts in column 4: every later card +5 on
        /// each attack blow, +5 Guard when it guards, +1 cell on its own move (3 at most); a second
        /// copy adds again (#826).
        /// </summary>
        public static readonly CardDef Awakening = new CardDef(
            "awakening", "覚醒", BattleAttribute.Stance, 4,
            new Face(Stance: new StanceDef(StanceHook.CardBoost, Guard: 5, Power: 5, Move: 1)),
            Targets: TargetKind.Self,
            Description: "眠っていた力が目を覚ます型");

        // ---- v4.18: cards that hit every enemy in reach, and cards that shove ----
        // §1.4: a card that hits everyone in reach pays one more step of width in the band table, and its 出血 is one
        // column lower.

        /// <summary>#86 (探索: 一層). Every enemy at 0〜2 (width 3 + 1, so 10); +3 after a guard this turn.</summary>
        public static readonly CardDef MowDown = new CardDef(
            "mow_down", "薙ぎ倒し", BattleAttribute.Attack, 2,
            new Face(Power: 10, Reach: new Reach(0, 2)),
            Combo(BattleAttribute.Guard, TraitEffect.PowerBonus, 3),
            Targets: TargetKind.All,
            Description: "受けた構えから、並んだ敵をまとめて薙ぐ");

        /// <summary>#87 (探索: 一層). Every enemy at 0〜2 (two faces, width 3 + 1, so 7) with bleed 1; one more stack after an attack.</summary>
        public static readonly CardDef BloodGale = new CardDef(
            "blood_gale", "血風", BattleAttribute.Attack | BattleAttribute.Skill, 2,
            new Face(Power: 7, Reach: new Reach(0, 2), Statuses: new[] { Foe(StatusKind.Bleed, 1) }),
            Combo(BattleAttribute.Attack, TraitEffect.Status, grant: Foe(StatusKind.Bleed, 1)),
            Targets: TargetKind.All,
            Description: "斬った勢いで、届く敵すべてに血を流させる");

        /// <summary>#88 (探索: 一層). Every enemy at 0〜2 (two faces, width 3 + 1, so 11), each shoved one cell, the far one first; +3 Guard after a move.</summary>
        public static readonly CardDef WashBack = new CardDef(
            "wash_back", "押し流し", BattleAttribute.Attack, 3,
            new Face(Power: 11, Push: 1, Reach: new Reach(0, 2)),
            When(TraitCondition.Moved, TraitEffect.GuardBonus, 3),
            Targets: TargetKind.All,
            Description: "大きく振り抜いて、群れごと押し戻す");

        /// <summary>#89 (探索: 一層). Adjacent only (two faces, width 1, so 11) and a shove of two cells; +5 after a move this turn.</summary>
        public static readonly CardDef ThrustAway = new CardDef(
            "thrust_away", "突き飛ばし", BattleAttribute.Attack, 2,
            new Face(Power: 11, Push: 2, Reach: Reach.Only(0)),
            When(TraitCondition.Moved, TraitEffect.PowerBonus, 5),
            Description: "踏み込んだ勢いで、相手を今いる場所から突き飛ばす");

        /// <summary>#90 (探索: 二層). The column-1 shove (two faces, width 2, so 5): one cell; a draw when desperate.</summary>
        public static readonly CardDef KickAway = new CardDef(
            "kick_away", "蹴り退け", BattleAttribute.Attack, 1,
            new Face(Power: 5, Push: 1),
            When(TraitCondition.Desperate, TraitEffect.Draw, 1),
            Description: "息が切れても、足で相手を押しのける");
    }
}
