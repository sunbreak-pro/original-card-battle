using System.Collections.Generic;

namespace BattleCore
{
    /// <summary>
    /// What happened, in the order it happened. The turn loop hands these back beside the new state,
    /// and the depiction converter (#73) turns them into the script the screen plays.
    ///
    /// Every event carries settled values (the *After fields), never inputs to a formula: whoever
    /// reads the stream shows numbers and does not compute them. <see cref="BattleEvent.Actor"/> is
    /// the side the event is about.
    /// </summary>
    public abstract record BattleEvent(Actor Actor)
    {
        /// <summary>
        /// §7.4 (#47): which enemy (its index in <see cref="BattleState.Enemies"/>) is on the enemy
        /// end of this event — the enemy acting in its phase, or the enemy a player's card read or
        /// hit. 0 in a one-enemy battle and for what concerns the player alone.
        /// </summary>
        public int Unit { get; init; }
    }

    // ---- Turn frame (§9 steps 1-5, 7-8) ----

    public sealed record TurnStarted(Actor Actor, int Turn) : BattleEvent(Actor);

    /// <summary>§9 steps 1 and 9: Guard goes to 0 at the start of the holder's own turn.</summary>
    public sealed record GuardCleared(Actor Actor, int Cleared) : BattleEvent(Actor);

    /// <summary>§9 steps 2 and 9. Amount is what was actually gained once the maximum capped it.</summary>
    public sealed record StaminaRecovered(Actor Actor, int Amount, int StaminaAfter, int MaxStamina) : BattleEvent(Actor);

    /// <summary>§5: a ターンで減る型 word lost one stack at its holder's turn start.</summary>
    public sealed record StatusTicked(Actor Actor, StatusKind Kind, int StacksAfter) : BattleEvent(Actor);

    /// <summary>§9 step 4: one card, so a hand of six is six events.</summary>
    public sealed record Drawn(Actor Actor, CardInstance Card, int HandCountAfter) : BattleEvent(Actor);

    /// <summary>§8: the draw pile ran out and the discard pile was shuffled back in.</summary>
    public sealed record DeckReshuffled(Actor Actor, int DrawPileCount) : BattleEvent(Actor);

    /// <summary>
    /// §9 steps 5 and 12. Decided is true when the enemy has just chosen this omen (battle start and
    /// step 12) and false when step 5 shows the omen already standing.
    /// </summary>
    public sealed record OmenSet(Actor Actor, Omen Omen, bool Decided) : BattleEvent(Actor);

    /// <summary>
    /// The second step of an elite's or boss's omen (#50, §9 step 12, §17.6 F11): the action it
    /// plans to take second, shown as a 予定 beside the first. Decided is as for <see cref="OmenSet"/>.
    /// It is not a commitment: the tree is read again after the first action.
    /// </summary>
    public sealed record PlanSet(Actor Actor, Omen Plan, bool Decided) : BattleEvent(Actor);

    /// <summary>
    /// 予定変更 (#50): the tree, read again after the first action, gives a different second action
    /// than the one planned. Now is a rest omen when nothing in the branch can be paid for, or when
    /// the first action itself could not be paid and the phase ends there.
    /// </summary>
    public sealed record PlanChanged(Actor Actor, Omen Was, Omen Now) : BattleEvent(Actor);

    /// <summary>
    /// A boss's tree was swapped (#50, <see cref="TreeSwitch"/>): From and To are switch ids, null for
    /// the base tree. Emitted at the omen decision that first sees the change.
    /// </summary>
    public sealed record TreeSwitched(Actor Actor, string? From, string? To) : BattleEvent(Actor);

    /// <summary>§9 step 7 (and the enemy's own turn end): 構え. GuardGained is 3 or 0.</summary>
    public sealed record ReserveChecked(Actor Actor, int StaminaLeft, int GuardGained, int GuardAfter) : BattleEvent(Actor);

    public sealed record HandDiscarded(Actor Actor, int Count) : BattleEvent(Actor);

    public sealed record TurnEnded(Actor Actor, int Turn) : BattleEvent(Actor);

    // ---- One card or one action (§9 steps 6 and 10) ----

    /// <summary>The player released a card. GapBefore is the N every gap condition reads (§2.2 / §2.3).</summary>
    public sealed record CardPlayed(Actor Actor, CardInstance Card, int GapBefore) : BattleEvent(Actor);

    /// <summary>The enemy carried out its omen. GapBefore is the N at execution, the one the reach is judged on (§6).</summary>
    public sealed record ActionExecuted(Actor Actor, EnemyActionDef Action, int GapBefore) : BattleEvent(Actor);

    /// <summary>
    /// §6 空振り: the player stood outside the action's reach when it was carried out, so its
    /// opponent-directed faces did not resolve. The cost was paid and the self faces followed.
    /// </summary>
    public sealed record ActionWhiffed(Actor Actor, string SourceId, int Gap, Reach Reach) : BattleEvent(Actor);

    /// <summary>§6: the declared action could not be paid for, so the phase is recovery only.</summary>
    public sealed record Rested(Actor Actor, Omen Declared) : BattleEvent(Actor);

    public sealed record StaminaSpent(Actor Actor, int Amount, int StaminaAfter) : BattleEvent(Actor);

    /// <summary>§2.2: judged once, before any face. Only emitted for a card or action that carries a trait.</summary>
    public sealed record TraitEvaluated(Actor Actor, string SourceId, Trait Trait, TraitOutcome Outcome) : BattleEvent(Actor);

    /// <summary>One face of the card resolved. They come in §2.2 order: Attack, Move, Guard, Skill, Stance (Move is the movement effect, not an attribute). Not emitted for a face a whiff skipped.</summary>
    public sealed record FaceResolved(Actor Actor, string SourceId, FaceKind Face) : BattleEvent(Actor);

    /// <summary>
    /// Actor is the attacker. Raw − Absorbed = Damage; Absorbed is what the target's Guard soaked.
    /// Multiplier names the one status that multiplied this blow (脆化 on the target or 強化 on the
    /// attacker, §19.5 S13: one a blow, 脆化 first), or null when none did (#455: the floating number's side label).
    /// PowerStance and TakenStance name the Multiplier stance (背水の陣, #826) that multiplied the blow
    /// in its own slot — the attacker's ×n on its power, the target's ×n on what it takes — or null
    /// when none did (#951: the side label says where a ×3 came from).
    /// </summary>
    public sealed record DamageDealt(
        Actor Actor,
        Actor Target,
        int Raw,
        int Absorbed,
        int Damage,
        int TargetGuardAfter,
        int TargetHpAfter) : BattleEvent(Actor)
    {
        public StatusKind? Multiplier { get; init; }

        public StanceTimes? PowerStance { get; init; }

        public StanceTimes? TakenStance { get; init; }
    }

    /// <summary>#951: a Multiplier stance that rode on one blow — the list entry's source id and its ×n.</summary>
    public sealed record StanceTimes(string SourceId, int Times);

    public sealed record GuardGained(Actor Actor, int Amount, int GuardAfter) : BattleEvent(Actor);

    /// <summary>
    /// §7.3: Actor is whose cell changed (From → To, To is the near edge for the enemy). Pushed is true
    /// when the other side moved them (push / pull). Only emitted when the cell did change.
    /// </summary>
    public sealed record CellsMoved(Actor Actor, int From, int To, bool Pushed) : BattleEvent(Actor)
    {
        /// <summary>
        /// #962 (battle_core_v4 §7.5 跳ぶ): a ghost leapt at its phase end, over the cells between.
        /// Not a move of its own: 鈍足, 呪縛 and 根縛り do not touch it.
        /// </summary>
        public bool Leap { get; init; }
    }

    /// <summary>
    /// §7.3 壁のダメージ: Actor is the pushed side that could not take BlockedCells of the push.
    /// Raw − Absorbed = Damage, as in <see cref="DamageDealt"/>.
    /// </summary>
    public sealed record WallHit(
        Actor Actor,
        int BlockedCells,
        int Raw,
        int Absorbed,
        int Damage,
        int GuardAfter,
        int HpAfter) : BattleEvent(Actor);

    /// <summary>
    /// §7.3: Actor is the target of a push / pull that its size (2 or more) refused. ByStance is true
    /// when a stance refused it instead (錨の構え, #188), ByLineage when the target is a ghost of size 1
    /// (#962, §7.5).
    /// </summary>
    public sealed record PushRefused(Actor Actor, int Size) : BattleEvent(Actor)
    {
        public bool ByStance { get; init; }

        public bool ByLineage { get; init; }
    }

    /// <summary>
    /// §5 俊敏 (#48): the holder takes its free cell, +1 forward or −1 back. What the line made of it
    /// follows as a <see cref="CellsMoved"/> (or a <see cref="MoveBlocked"/> under 鈍足, or nothing
    /// when the line stops it), exactly as for a move face.
    /// </summary>
    public sealed record FreeStepTaken(Actor Actor, int Direction) : BattleEvent(Actor);

    /// <summary>
    /// §5 鈍足: the holder's move, push or pull was shortened to 0 cells and so did not happen. #51:
    /// By is 呪縛 when the holder is bound (no own move resolves) and 鉤爪 when a move back was
    /// caught (one stack spent, StatusConsumed beside it).
    /// </summary>
    public sealed record MoveBlocked(Actor Actor, StatusKind By) : BattleEvent(Actor);

    /// <summary>
    /// Actor is who applied it. Stacks is what the face, trait or stance gave; StacksAfter is what
    /// the target holds now. Refused is true when the target was at its kind limit (§5) and nothing
    /// went on.
    /// </summary>
    public sealed record StatusApplied(
        Actor Actor,
        Actor Target,
        StatusKind Kind,
        int Stacks,
        int StacksAfter,
        bool Refused) : BattleEvent(Actor)
    {
        /// <summary>§5 (#205): what the ターンで減る型 cap threw away. A word already at the cap drops all of it; that is not a refusal.</summary>
        public int Dropped { get; init; }

        /// <summary>§9.1 竜語の符 (#452): the stacks of a boss-only word the player's ward kept off. Not a refusal either.</summary>
        public int Warded { get; init; }

        /// <summary>What actually went on — the number the screen shows. 0 when refused or when all of it was dropped or warded.</summary>
        public int Landed => Refused ? 0 : Stacks - Dropped - Warded;
    }

    public sealed record StaminaGained(Actor Actor, int Amount, int StaminaAfter) : BattleEvent(Actor);

    // ---- The demo vocabulary (#188): statuses, heal, break, stance ----

    /// <summary>§5 使うと減る型: the word's effect landed and it lost one stack. Actor is the holder.</summary>
    public sealed record StatusConsumed(Actor Actor, StatusKind Kind, int StacksAfter) : BattleEvent(Actor);

    /// <summary>
    /// §5 出血 / 再生: HP moved at the holder's turn start. Actor is the holder; Amount is the signed
    /// change that happened (−4 for 出血 2; 再生 3 is +6 unless the maximum capped it, 0 at full HP)
    /// and HpAfter is settled.
    /// </summary>
    public sealed record StatusHpChanged(Actor Actor, StatusKind Kind, int Amount, int HpAfter) : BattleEvent(Actor);

    /// <summary>A heal face: Actor gained Amount HP (after the maximum capped it).</summary>
    public sealed record Healed(Actor Actor, int Amount, int HpAfter) : BattleEvent(Actor);

    /// <summary>崩し: Actor took Amount stamina off Target (floor 0).</summary>
    public sealed record StaminaBroken(Actor Actor, Actor Target, int Amount, int StaminaAfter) : BattleEvent(Actor);

    /// <summary>
    /// §5 見切り: Actor (the one hit) returned half of what its Guard absorbed to Target (the
    /// attacker). Raw − Absorbed = Damage against the attacker's own Guard, as in <see cref="DamageDealt"/>.
    /// </summary>
    public sealed record Reflected(
        Actor Actor,
        Actor Target,
        int Raw,
        int Absorbed,
        int Damage,
        int TargetGuardAfter,
        int TargetHpAfter) : BattleEvent(Actor);

    /// <summary>§4: Actor put a stance on its list of permanent effects. Nothing is pushed out (v4.4): the list has no cap and a repeat is another entry.</summary>
    public sealed record StanceSet(Actor Actor, string SourceId, string Name, StanceDef Stance) : BattleEvent(Actor);

    /// <summary>§4: Actor's stance took effect. What it did follows as its own events (GuardGained, …).</summary>
    public sealed record StanceFired(Actor Actor, string SourceId, StanceHook Hook) : BattleEvent(Actor);

    /// <summary>
    /// #334 (roster §6.4 root_st): Actor's newest permanent effect — Index on its list, put there by
    /// SourceId — stopped working, through battle turn Through. It stays on the list; see
    /// <see cref="StanceResumed"/>.
    /// </summary>
    public sealed record StanceStopped(Actor Actor, string SourceId, int Index, int Through) : BattleEvent(Actor);

    /// <summary>#334: Actor's permanent effect at Index (put there by SourceId) works again, from this turn start on.</summary>
    public sealed record StanceResumed(Actor Actor, string SourceId, int Index) : BattleEvent(Actor);

    /// <summary>§4: a stance card left for the exile pile once it resolved. It is not drawn again this battle.</summary>
    public sealed record CardExiled(Actor Actor, CardInstance Card) : BattleEvent(Actor);

    /// <summary>
    /// §7.4 / §17.6 F9: one of several enemies fell (Unit says which) and the battle goes on. It
    /// leaves its cells at once. The last enemy to fall ends the battle instead: <see cref="BattleEnded"/>.
    /// </summary>
    public sealed record EnemyDefeated(Actor Actor) : BattleEvent(Actor);

    /// <summary>
    /// roster §2.14: the enemy (Unit) took its own last HP with a <see cref="EnemyActionDef.SelfDestruct"/> action. Its fall
    /// follows as any other's: <see cref="EnemyDefeated"/>, or <see cref="BattleEnded"/> for the last one. Not emitted when the
    /// action felled the player, whose loss ends the battle first.
    /// </summary>
    public sealed record SelfDestructed(Actor Actor, string ActionId) : BattleEvent(Actor);

    /// <summary>§9 steps 6 and 11. Actor is the side that just acted.</summary>
    public sealed record DefeatChecked(Actor Actor, GameResult Result) : BattleEvent(Actor);

    /// <summary>Actor is the winner's side.</summary>
    public sealed record BattleEnded(Actor Actor, GameResult Result) : BattleEvent(Actor);

    // ---- The boss-only words and the bosses' switches (#51) ----

    /// <summary>
    /// battle_core_v4 §6.2 瘴気纏い: Actor's maximum stamina moved by Amount (negative: lowered) to
    /// MaxAfter, and the stamina held was cut to it (StaminaAfter). The one exception to a maximum
    /// that never changes in battle.
    /// </summary>
    public sealed record MaxStaminaChanged(Actor Actor, int Amount, int MaxAfter, int StaminaAfter) : BattleEvent(Actor);

    /// <summary>roster §6.4 root_sk: Actor shook off a word it held, all Stacks of it, when the switch that cleanses became active.</summary>
    public sealed record StatusCleared(Actor Actor, StatusKind Kind, int Stacks) : BattleEvent(Actor);

    // ---- The lineages' rules (#962, battle_core_v4 §7.5) ----

    /// <summary>
    /// A ghost's omen for the phase after next (§7.5 予兆が 1 フェーズ遅れる), with the second step an
    /// elite, a boss or a king plans for it (null for none). Decided is as for <see cref="OmenSet"/>:
    /// true when just chosen, false when step 5 shows it again. The phase in between carries out the
    /// omen of the last <see cref="OmenSet"/>.
    /// </summary>
    public sealed record LaterOmenSet(Actor Actor, Omen Omen, Omen? Plan, bool Decided) : BattleEvent(Actor);

    /// <summary>
    /// A parasite's host fell (§7.5 宿主と寄生体). It leaves its omen; the parasite comes out on its
    /// near edge once the card or the phase that felled it has resolved (<see cref="ParasiteEmerged"/>).
    /// No <see cref="EnemyDefeated"/> is emitted for the host.
    /// </summary>
    public sealed record HostFell(Actor Actor, string HostId) : BattleEvent(Actor);

    /// <summary>
    /// The parasite came out of the fallen host on Cell, at full HP, with no status, Guard or stance of
    /// the host's. It shows its omen at once and acts from the next enemy phase. Unit stays the host's; of a host
    /// that lets out several (<see cref="EnemyDef.ParasiteCount"/>), each one more is a new enemy after the last.
    /// </summary>
    public sealed record ParasiteEmerged(Actor Actor, string HostId, string ParasiteId, int Cell, int HpAfter, int MaxHp) : BattleEvent(Actor);

    /// <summary>
    /// 根の這い (§7.5): the player started a turn within a crawling enemy's gap (Unit, the nearest of
    /// them) and the recovery lost Lost (1, or 0 when it was already at the floor of 1).
    /// </summary>
    public sealed record RootCrawled(Actor Actor, int Lost) : BattleEvent(Actor);

    /// <summary>§9.2: the player used the consumable in slot Index. What it did follows as its own events.</summary>
    public sealed record ItemUsed(Actor Actor, BattleItem Item, int Index) : BattleEvent(Actor);

    /// <summary>command_battle_v1 §3: the declared action was stopped by <see cref="CombatantState.Stalled"/>. Nothing is paid.</summary>
    public sealed record ActionStalled(Actor Actor, Omen Declared) : BattleEvent(Actor);

    /// <summary>command_battle_v1 §7 刃こぼれ: the enemy's attack was taken whole. Amount is what its attacks lose from now on.</summary>
    public sealed record AttackBlunted(Actor Actor, int Amount) : BattleEvent(Actor);

    /// <summary>One move of the loop: the state it left and what happened on the way there.</summary>
    public sealed record StepResult(BattleState State, IReadOnlyList<BattleEvent> Events);
}
