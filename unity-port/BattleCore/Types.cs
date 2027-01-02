using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleCore
{
    // Battle core v4.3 (battle_document/battle_core_v4.md, 2026-09-22). C# is the source of truth.
    //
    // This file holds the vertical slice's bones (#69): the values a battle carries (§1), the
    // attribute / face / trait shape that cards and enemy actions share (§2, §17.6 F5), and the
    // state record the turn loop (#72) drives. It carries no data: the ten prototype cards are
    // #71 and the polearm's actions are #70.
    //
    // v4.3 (#162): the two-valued Position (近間 / 遠間) became a cell on a line (§7.1) and the
    // distance N between the two sides (§7.2). Faces carry a reach (§2.4), move by cells (§7.3) and
    // push / pull by cells; the enemy tree branches on the gap band (§6.1). v4.2 stays in git history.

    /// <summary>
    /// §2.1 の属性 4 つ (v4.4, #258): 攻撃 / 防御 / スキル / スタンス. Movement is not one: it is an
    /// effect any card can carry (<see cref="Face.Move"/>, <see cref="Face.Push"/>).
    ///
    /// Flags because a card DECLARES the faces it carries (攻撃 + 防御 is one card) — that is what
    /// <see cref="CardDef.Attributes"/> holds. What a card COUNTS as is one value, folded by
    /// <see cref="AttributeRule.Fold"/> (<see cref="CardDef.Attribute"/>): 攻撃 ＞ 防御 ＞ スキル, and
    /// スタンス on its own. Everything that counts attributes (played this turn, 連動, 連打, the
    /// tally) reads the folded value. Named BattleAttribute, not Attribute, so it never shadows
    /// System.Attribute.
    /// </summary>
    [Flags]
    public enum BattleAttribute
    {
        None = 0,
        Attack = 1 << 0,
        Guard = 1 << 1,
        Skill = 1 << 2,
        Stance = 1 << 3,
    }

    /// <summary>
    /// §2.2: the five things one card resolves, in the order it resolves them. Not an attribute:
    /// <see cref="Move"/> is the movement effect, which sits between the attack and the guard.
    /// </summary>
    public enum FaceKind
    {
        Attack,
        Move,
        Guard,
        Skill,
        Stance,
    }

    public enum Actor
    {
        Player,
        Enemy,
    }

    public enum GameResult
    {
        Ongoing,
        Won,
        Lost,
    }

    /// <summary>
    /// §9: where the turn loop stands. It only ever waits in two places — before a player turn is
    /// opened (steps 1-5) and while the player plays cards (step 6). Steps 7-12 run in one go.
    /// </summary>
    public enum BattlePhase
    {
        AwaitingTurnStart,
        PlayerAction,
        Finished,
    }

    /// <summary>
    /// §2.4 / §7.4 targets. One is the opponent-directed default (the player picks one enemy on the
    /// drop zone); All is every enemy inside the reach; Self reads no reach. v4.3's cell left with
    /// one enemy per cell (2026-09-23, #169). ally (a status put on another enemy) stays a rule of
    /// §2.4 with no user yet (decided 2026-10-03, #269): no enemy carries it, so it has no value here
    /// until one does.
    /// </summary>
    public enum TargetKind
    {
        One,
        Self,
        All,
    }

    /// <summary>§6: 予兆の種別. Rest is the enemy outcome when the declared action cannot be paid for.</summary>
    public enum OmenKind
    {
        Attack,
        Guard,
        Move,
        Skill,
        Stance,
        Rest,
    }

    /// <summary>
    /// §5 の状態: all ten words (俊敏 came in with #48). The order is the order the chips are listed
    /// in. The six boss-only words follow the ten (#51).
    /// </summary>
    public enum StatusKind
    {
        /// <summary>鈍足: the holder's own cell changes (move, push, pull) are one cell shorter. OnTurn.</summary>
        Slow,

        /// <summary>
        /// 俊敏 (#48): at the start of each turn it is held (the stacks before the tick, as 再生 and
        /// 出血 read them), the holder may move one cell forward or back for free. The player takes
        /// it with <see cref="TurnLoop.TakeFreeStep"/> before the first card, or lets it go; an enemy
        /// steps toward its omen's reach (<see cref="EnemyAi.FreeStepDirection"/>). OnTurn.
        /// </summary>
        Swift,

        /// <summary>出血: HP −2 × stacks at the holder's turn start. OnTurn.</summary>
        Bleed,

        /// <summary>脆化: the next attack the holder takes is ×1.5. OnUse.</summary>
        Fragile,

        /// <summary>威圧: the holder's next action that lands an attack face or has a Guard loses 3 power and 3 Guard. OnUse.</summary>
        Intimidate,

        /// <summary>疲労: the holder recovers 1 less stamina at its turn start. OnTurn.</summary>
        Fatigue,

        /// <summary>強化: the holder's next attack face is ×1.5. OnUse.</summary>
        Empower,

        /// <summary>
        /// 集中: the holder's next card resolves one column to the right, never beyond column 4
        /// (<see cref="FocusStep"/>): power, Guard and heal, and the stacks of the 出血 / 再生 it
        /// gives, come from the next column of their scales. OnUse.
        /// </summary>
        Focus,

        /// <summary>見切り: the next hit the holder's Guard absorbs returns half of it. OnUse.</summary>
        Parry,

        /// <summary>再生: HP +2 × stacks at the holder's turn start. OnTurn.</summary>
        Regen,

        // Boss-only words (#51): battle_core_v4 §5 「ボス専用の状態」, written in enemy_roster_v4
        // §4.1 / §5.1 / §6.2. Each boss puts two of them on the player; nothing else gives them.

        /// <summary>瘴気纏い (大黒蛇 セルク): the holder's max stamina is 1 lower per stack, and the stamina held is cut to it (§6.2). Lasting.</summary>
        MiasmaShroud,

        /// <summary>呪縛 (セルク): the holder's own movement effect does not resolve, and a card of movement only cannot be played. OnTurn.</summary>
        Binding,

        /// <summary>鉤爪 (獄竜 ガルド): the holder's own move back is stopped (0 cells), one stack spent each time. A move forward goes through. OnUse.</summary>
        Hook,

        /// <summary>深み (ガルド): starting a turn at N 0 to the nearest enemy, the holder recovers 1 less per stack (floor 0). Lasting.</summary>
        Depths,

        /// <summary>根張り (歪みの根): having ended two turns in a row on the same cell, the holder loses 4 HP per stack at the next turn start. Lasting.</summary>
        Rooting,

        /// <summary>枯らし (歪みの根): the holder recovers 1 less per stack at every turn start, never below 1 even with 疲労 (#400). Lasting.</summary>
        Withering,

        // The words of the parasite and ghost lineages' bosses (#962): roster §13.1 / §14.1 / §15.1,
        // proposed. Each lasts its stacks in turns and is read after the turn-start tick, so the 2
        // stacks an enemy phase puts on work through the player's next turn only.

        /// <summary>芽吹き (爛れた世界樹): each card the holder plays costs 2 HP, past Guard. OnTurn.</summary>
        Sprouting,

        /// <summary>爛れ (爛れた世界樹): the holder's 出血 does not lose its stack at the turn start. OnTurn.</summary>
        Festering,

        /// <summary>惑い (死霊王): the enemies' aimed cells are not shown to the holder; the kind still is. The core only carries it. OnTurn.</summary>
        Bewildered,

        /// <summary>凍て (死霊王): the holder cannot play a stance card. OnTurn.</summary>
        Frost,

        /// <summary>影縫い (還らずの英雄): each own move that changes the holder's cell costs 3 HP, past Guard. OnTurn.</summary>
        Shadowstitch,

        // 蔓冠の大鹿's own pair (roster §17.1): the one word a boss puts on itself, and one on the player.

        /// <summary>朝霧 (蔓冠の大鹿): an attack from gap 2 or more lands on the holder at half its power (rounded up). OnTurn.</summary>
        MorningMist,

        /// <summary>宿り種 (蔓冠の大鹿): each enemy attack that takes HP off the holder heals that enemy by 5. OnTurn.</summary>
        LodgedSeed,
    }

    /// <summary>
    /// One status a face or a trait gives: the word, its stacks, and whether it lands on the one who
    /// played it (自分に) or on the opponent (相手に, which reads the reach). Cap (#51) is the most the
    /// holder may hold of the word through this grant (0: no cap of its own); what would go past it
    /// is dropped, as at the turn-decay cap. The bosses' words are capped this way (roster §4.1:
    /// 瘴気纏いは 2 スタックまで, and 1 until the stage that lets it reach 2).
    /// </summary>
    public sealed record StatusGrant(StatusKind Kind, int Stacks = Constants.StatusApplyDefault, bool OnSelf = false, int Cap = 0);

    /// <summary>§5: 減り方の 2 型, and the boss-only words that last the battle (#51).</summary>
    public enum StatusDecay
    {
        OnUse,
        OnTurn,

        /// <summary>戦闘終了まで (roster §4.1 / §5.1 / §6.2): neither the turn start nor its use takes a stack off.</summary>
        Lasting,
    }

    /// <summary>§6.1: the three branches every enemy tree has, keyed on the gap N when the omen is decided.</summary>
    public enum GapBand
    {
        /// <summary>間合い 0: the two sides are adjacent.</summary>
        Zero,

        /// <summary>間合い 1〜2.</summary>
        OneToTwo,

        /// <summary>間合い 3 以上.</summary>
        ThreePlus,
    }

    /// <summary>
    /// §2.3 の条件: the thirteen words, plus 無防備 for enemy actions (§17.6 F1). 間合い is two rows
    /// (at most / at least). The demo (#188) carries them at the precision a playable battle needs;
    /// #48 keeps the tests that pin every pairing.
    /// </summary>
    public enum TraitCondition
    {
        /// <summary>間合い n 以下: the gap to the opponent, read before the card is played (§2.3).</summary>
        GapAtMost,

        /// <summary>間合い n 以上.</summary>
        GapAtLeast,

        /// <summary>無防備: the opponent Guard is 0 (§17.6 F1). Not the card-side word 手薄.</summary>
        Unguarded,

        /// <summary>温存: the stamina left after paying the cost is at or above the threshold.</summary>
        Reserve,

        /// <summary>連動(X): something that counts as <see cref="Trait.Attribute"/> (folded, §2.1) was played earlier this turn (an enemy: this phase).</summary>
        Combo,

        /// <summary>移動後 (v4.4): the holder's own cell changed earlier this turn (an enemy: this phase). Replaces 連動(ムーブ).</summary>
        Moved,

        /// <summary>予兆(種別): the opponent's standing omen is <see cref="Trait.Omen"/>. Player cards only.</summary>
        OmenIs,

        /// <summary>死力: the stamina before paying is at most DESPERATE_THRESHOLD (2).</summary>
        Desperate,

        /// <summary>初手: the first card played this turn.</summary>
        FirstPlay,

        /// <summary>締め: the third card played this turn, or later.</summary>
        Finisher,

        /// <summary>崩し後: the opponent's stamina is below 3.</summary>
        Broken,

        /// <summary>連打: shares an attribute with the card played just before it this turn.</summary>
        Chain,

        /// <summary>手薄: the hand left after this card is played holds at most THIN_HAND (2; decided 2026-09-23, #193).</summary>
        Thin,

        /// <summary>相手の状態(語): the opponent holds <see cref="Trait.Watch"/>.</summary>
        FoeHas,

        /// <summary>自分の状態(語): the one playing holds <see cref="Trait.Watch"/>.</summary>
        SelfHas,
    }

    /// <summary>§2.3 の効果: the ten words, plus 崩し +1 for enemy actions (roster §1.6).</summary>
    public enum TraitEffect
    {
        PowerBonus,
        GuardBonus,
        NextTurnRecovery,

        /// <summary>重撃: power +6 now, recovery −1 at the next turn start. Cost and 構え are untouched.</summary>
        HeavyBlow,

        /// <summary>スタミナ +n, at once.</summary>
        StaminaGain,

        /// <summary>ドロー +n, drawn with the face's own draws.</summary>
        Draw,

        /// <summary>状態: <see cref="Trait.Grant"/> lands with the skill face.</summary>
        Status,

        /// <summary>コスト −n (floor 0). CanPlay and Preview read it, so a card it makes payable can be played.</summary>
        CostDown,

        /// <summary>転換: half of this card's Guard face (rounded up) is added to its power.</summary>
        Convert,

        /// <summary>追撃: the next attack face this turn (not this card's own) gets +5. Gone at turn end (§17.6 F7).</summary>
        FollowUp,

        /// <summary>崩し +n (enemy actions, roster §1.6): the face's break gets n more.</summary>
        BreakBonus,
    }

    /// <summary>
    /// §2.3: one card or action carries at most one trait (the v4.9 背水の陣 was the one card with two, see
    /// <see cref="CardDef.ExtraTrait"/>), and a trait is one condition paired with one effect.
    /// Threshold is the gap for 間合い and the stamina bar for 温存. Attribute is 連動's, Omen
    /// 予兆's, Watch the word 相手の状態 / 自分の状態 look for, and Grant the status the Status
    /// effect gives.
    /// </summary>
    public sealed record Trait(
        TraitCondition Condition,
        TraitEffect Effect,
        int Amount = 0,
        int Threshold = 0,
        BattleAttribute Attribute = BattleAttribute.None,
        OmenKind? Omen = null,
        StatusKind? Watch = null,
        StatusGrant? Grant = null);

    /// <summary>
    /// §4: when a stance takes effect. The six shapes of §4 cut down to the ones the 14 stance cards
    /// and the enemy stances use (#188 / #189).
    /// </summary>
    public enum StanceHook
    {
        /// <summary>ターン開始付与: Guard and / or recovery at the holder's turn start (§9 steps 2-3 / 9).</summary>
        TurnStart,

        /// <summary>At the holder's turn end, before 構え: Guard and / or next-turn recovery.</summary>
        TurnEnd,

        /// <summary>条件付き加算: +Power on the holder's attack faces while the condition holds for the foe hit.</summary>
        AttackBonus,

        /// <summary>被弾時の反応: each time an attack lands on the holder.</summary>
        OnHit,

        /// <summary>The holder does not take push or pull (錨の構え).</summary>
        PushImmune,

        /// <summary>Each time an enemy moves itself, it loses Break stamina (根縛り).</summary>
        BreakOnFoeMove,

        /// <summary>
        /// 攻撃ごとの状態付与 (#253): each blow of the holder's attack faces that lands on a foe still
        /// standing puts Status × StatusStacks on that foe, while the condition holds for it. A face
        /// of several blows gives it once a blow, and it counts from the next blow on. Status is both
        /// the word it gives and, with When = TargetHasStatus, the word it watches: that pairing only
        /// tops up a word the foe already has. No card uses it.
        /// </summary>
        StatusOnAttack,

        /// <summary>
        /// コストの割引 (鉄壁の構え, v4.4 #257): 「毎ターン 1 回、<属性> のカードのコスト −1」. Each entry
        /// takes 1 off one card a turn that counts as <see cref="StanceDef.Attribute"/> (folded,
        /// §2.1), floor 0, after the card's own コスト −1 trait; two entries discount two cards a turn
        /// (§4), never the same card twice. An entry is spent only on a card it makes cheaper, and
        /// it marks <see cref="StanceEntry.ReactedTurn"/>. See <see cref="TurnLoop.CostNow"/>.
        /// The player's cards only: an enemy action pays its column (no enemy carries one).
        /// </summary>
        CostDiscount,

        /// <summary>
        /// 背水の陣 (#826): the holder's attack blows ×<see cref="StanceDef.PowerTimes"/> and the attack
        /// blows it takes ×<see cref="StanceDef.TakenTimes"/>. The first is a slot of its own, put on
        /// after the 脆化 / 強化 one (§5.1, the exception to S13's one multiplier per blow); the second
        /// multiplies the attacker's raw before Guard. Unlike every other hook, a second entry adds
        /// nothing: the largest of each number works, once (2026-11-03 こうだいさん決定).
        /// </summary>
        Multiplier,

        /// <summary>
        /// 覚醒 (#826): every card the holder plays afterwards gains <see cref="StanceDef.Power"/> on each
        /// attack blow, <see cref="StanceDef.Guard"/> when it carries a Guard and
        /// <see cref="StanceDef.Move"/> cells on its own move. Two entries add twice (§4), but the
        /// move stops at <see cref="Constants.AwakenedMoveStepMax"/> cells.
        /// </summary>
        CardBoost,
    }

    /// <summary>§4 `when`: the condition a stance effect waits for.</summary>
    public enum StanceWhen
    {
        Always,

        /// <summary>The gap is at least Threshold: the nearest enemy's for the player, the player's for an enemy.</summary>
        GapAtLeast,

        /// <summary>The gap is at most Threshold (for AttackBonus: the gap to the foe hit).</summary>
        GapAtMost,

        /// <summary>A standing enemy's omen is an attack (見切りの目). Player only.</summary>
        OmenAttack,

        /// <summary>The holder's own cell changed earlier this turn (移動後, §2.3; the v4.9 流れの構え read it, no card since v4.10).</summary>
        MovedThisTurn,

        /// <summary>The foe hit holds <see cref="StanceDef.Status"/> (大狼の構え).</summary>
        TargetHasStatus,
    }

    /// <summary>
    /// One entry of the holder's permanent effects (§4): the stance, the card or action that put it
    /// there, and the turn an OncePerTurn stance last reacted in (or a CostDiscount stance last took
    /// a cost down). Each entry works on its own.
    ///
    /// StoppedThrough (#334, roster §6.4 root_st) is the last battle turn the entry does nothing in,
    /// 0 for an entry that works: a <see cref="Face.StopStance"/> that lands stops the holder's newest
    /// entry for the rest of the turn it lands in and the whole of the next one. The entry stays on
    /// the list meanwhile, and it is back at the start of the turn after (<see cref="StanceResumed"/>).
    /// </summary>
    public sealed record StanceEntry(StanceDef Def, string Source, int ReactedTurn = 0, int StoppedThrough = 0)
    {
        /// <summary>Whether the entry does nothing in battle turn <paramref name="turn"/> (#334).</summary>
        public bool StoppedIn(int turn) => StoppedThrough >= turn;
    }

    /// <summary>
    /// §4: the stance a stance face puts on the holder's list of permanent effects. The numbers are
    /// the card's own (its column already decided them), and the list keeps them until the battle
    /// ends. Nothing replaces a stance and there is no cap: the same stance twice is two entries and
    /// works twice (v4.4, #258). Status is the word 大狼の構え watches, the word 槍衾 gives the
    /// attacker, or the word a StatusOnAttack stance gives the foe it hits; OncePerTurn limits an
    /// OnHit stance to one reaction per turn (司祭の祈り). Attribute is the one a CostDiscount
    /// stance discounts (鉄壁の構え: 防御), null for every other hook. PowerTimes and TakenTimes are
    /// a Multiplier stance's (背水の陣: 3 and 2; 1 changes nothing), Move a CardBoost stance's cells
    /// (覚醒: 1).
    /// </summary>
    public sealed record StanceDef(
        StanceHook Hook,
        StanceWhen When = StanceWhen.Always,
        int Threshold = 0,
        int Guard = 0,
        int Recovery = 0,
        int NextRecovery = 0,
        int Power = 0,
        int Stamina = 0,
        StatusKind? Status = null,
        int StatusStacks = 0,
        int Break = 0,
        bool OncePerTurn = false,
        BattleAttribute? Attribute = null,
        int PowerTimes = 1,
        int TakenTimes = 1,
        int Move = 0);

    /// <summary>
    /// §2.4 / §7.2: the gaps a face lands at, both ends inclusive. A card cannot be played at an
    /// opponent outside it; an enemy action whiffs (§6). The default is 0〜1 (`REACH_DEFAULT`).
    /// </summary>
    public sealed record Reach(int Min, int Max)
    {
        public static readonly Reach Default = new Reach(0, 1);

        public static Reach Only(int gap) => new Reach(gap, gap);

        public bool Contains(int gap) => gap >= Min && gap <= Max;

        /// <summary>As printed on the omen badge and the card: "0〜1", or "0" when one gap only.</summary>
        public string ToText() => Min == Max ? Min.ToString() : $"{Min}〜{Max}";
    }

    /// <summary>
    /// §2.3 / §6 間合いの境目: the gap a trait of 間合い n 以上 (AtLeast) or 間合い n 以下 reads.
    /// An enemy action reads it at the gap it is carried out at; the screen thickens the aimed cells
    /// that meet it (battle-visual-v1 §4.2). See <see cref="EnemyAi.BoundaryOf"/>.
    /// </summary>
    public sealed record GapBoundary(bool AtLeast, int Threshold)
    {
        /// <summary>Whether gap <paramref name="gap"/> meets the boundary.</summary>
        public bool Holds(int gap) => AtLeast ? gap >= Threshold : gap <= Threshold;
    }

    /// <summary>
    /// §2.4: what one column of a card or action does. Cards and enemy actions share this table
    /// (a CardDef and an EnemyActionDef are written from the same face rows), which is why #70 and
    /// #71 add data without adding types.
    ///
    /// Move is the movement effect in cells (an effect any card can carry, not an attribute, v4.4):
    /// positive is 前へ (toward the opponent), negative is 後ろへ (§7.3). Push moves the opponent by cells: positive pushes them away, negative pulls them in;
    /// Guard does not reduce it (§2.4). Reach is null for the default 0〜1; read it through
    /// <see cref="ReachOrDefault"/>. Both are at most `MOVE_STEP_MAX` in size.
    ///
    /// #188 adds Heal (HP to the one playing), Break (崩し: the opponent's stamina −n, riding the
    /// attack face), the status list (each to self or to the opponent) and the stance a stance face
    /// sets. Statuses is null for none; read it through <see cref="StatusList"/>.
    ///
    /// Hits (§2.4 `hits`, #189) splits the attack face into that many blows, each against Guard on
    /// its own; the opponent statuses of a face with two or more land after the first blow. A face
    /// of two or more carries no opponent status, on the face or in a trait, on a card (#253) and on
    /// an enemy action alike (v4.4, <see cref="Cards.MultiHitCarriesNoFoeStatus(BattleAttribute, Face, IReadOnlyList{Trait})"/>).
    /// The resolver would still land one after the first blow where an action carried it; none does
    /// since #51 put 二段斬り on v4.5's 7 × 2. A status given on every blow comes from a stance
    /// (<see cref="StanceHook.StatusOnAttack"/>), not from the face.
    ///
    /// StopStance (#334, roster §6.4 root_st) stops the newest permanent effect of each opponent the
    /// face lands on (in reach, still standing) for the rest of this turn and the whole next one
    /// (<see cref="StanceEntry.StoppedThrough"/>). Only the 枯らしの息 歪みの根 takes under root_st
    /// carries it; an opponent with no permanent effect loses nothing.
    /// </summary>
    public sealed record Face(
        int Power = 0,
        int Guard = 0,
        int Move = 0,
        int Push = 0,
        int Draw = 0,
        int StaminaGain = 0,
        Reach? Reach = null,
        IReadOnlyList<StatusGrant>? Statuses = null,
        int Heal = 0,
        int Break = 0,
        StanceDef? Stance = null,
        int Hits = 1,
        bool StopStance = false)
    {
        public Reach ReachOrDefault => Reach ?? Reach.Default;

        /// <summary>command_battle_v1 §3: the blow goes past Guard and leaves it standing. No card sets it.</summary>
        public bool Pierces { get; init; }

        /// <summary>
        /// command_battle_v1 §3.1: the power of each cut, by enemy unit; in place of Power and Hits. Unlike a face of
        /// several Hits, its statuses land once, after the last cut. No card sets it.
        /// </summary>
        public IReadOnlyDictionary<int, IReadOnlyList<int>>? Cuts { get; init; }

        public IReadOnlyList<StatusGrant> StatusList => Statuses ?? Array.Empty<StatusGrant>();

        /// <summary>Whether any status of this face lands on the opponent (and so reads the reach).</summary>
        public bool GivesFoeStatus
        {
            get
            {
                foreach (var grant in StatusList)
                {
                    if (!grant.OnSelf) return true;
                }
                return false;
            }
        }
    }

    /// <summary>
    /// §3: a card picks one column of 1-4 up front. The column number is the cost and that column's
    /// values are the effect, so there is no invest choice at play time any more.
    ///
    /// ExtraTrait was the second trait of the v4.9 背水の陣 (#80), the one card the canon let carry two;
    /// no catalog card carries one since v4.10 dropped it (#824). The core still reads one: both
    /// traits are judged at once and their bonuses add up.
    ///
    /// FixedCost is set only by mastery (§3.2, #59): 伸び moves the faces (and Column) right while
    /// the cost stays, and 軽さ takes the cost down to as low as 0. Null is the column's own cost.
    /// </summary>
    public sealed record CardDef(
        string Id,
        string Name,
        BattleAttribute Attributes,
        int Column,
        Face Face,
        Trait? Trait = null,
        TargetKind Targets = TargetKind.One,
        string Description = "",
        Trait? ExtraTrait = null,
        int? FixedCost = null)
    {
        public int Cost => FixedCost ?? Columns.CostOf(Column);

        /// <summary>The one attribute this card counts as (§2.1): the declared faces folded by 攻撃 ＞ 防御 ＞ スキル.</summary>
        public BattleAttribute Attribute => AttributeRule.Fold(Attributes, Face);

        /// <summary>The traits in the order they are judged: <see cref="Trait"/>, then <see cref="ExtraTrait"/>.</summary>
        public IReadOnlyList<Trait> AllTraits
        {
            get
            {
                var traits = new List<Trait>(2);
                if (Trait != null) traits.Add(Trait);
                if (ExtraTrait != null) traits.Add(ExtraTrait);
                return traits;
            }
        }
    }

    /// <summary>A card in a deck: definition plus a unique instance id (kesa_cut-0).</summary>
    public sealed record CardInstance(string InstanceId, CardDef Def);

    /// <summary>
    /// §6: 予兆は「種別 + 狙うマス」. Reach is the action's reach, counted from the enemy's current
    /// cell; null for an action with no opponent-directed face. The screen turns it into cells.
    /// </summary>
    public sealed record OmenLabel(OmenKind Kind, Reach? Reach = null);

    /// <summary>The declared next enemy action (§6). Committed: it is shown, then executed as shown.</summary>
    public sealed record Omen(string ActionId, OmenLabel Label);

    /// <summary>
    /// One enemy action. Same Column / Face / Trait / Targets rows as CardDef. The omen label is
    /// derived (<see cref="EnemyAi.LabelOf"/>): with the one-character side gone (v4.3), kind and
    /// reach are both on the action itself, so there is nothing left to author separately.
    /// </summary>
    public sealed record EnemyActionDef(
        string Id,
        string Name,
        BattleAttribute Attributes,
        int Column,
        Face Face,
        Trait? Trait = null,
        TargetKind Targets = TargetKind.One,
        string Description = "",
        OmenKind? Omen = null,
        StatusKind? NotWhileFoeHas = null,
        int? PullBeyond = null,
        bool NotAtFoeCap = false,
        StatusKind? NotWhileSelfHas = null,
        bool NotTwiceRunning = false,
        bool ForAlly = false,
        bool SelfDestruct = false,
        bool Fuse = false,
        string? Then = null)
    {
        public int Cost => Columns.CostOf(Column);

        /// <summary>The one attribute this action counts as (§2.1), folded like a card's.</summary>
        public BattleAttribute Attribute => AttributeRule.Fold(Attributes, Face);

        // NotWhileFoeHas (#51, roster §4.3): the tree passes over this action while the player holds
        // the word at the phase it would be taken in (縛りの言葉 and 呪縛). See EnemyAi.Barred.
        //
        // NotAtFoeCap (#497, roster v4.18 §4.3): the tree passes over this action while every capped
        // word it puts on the player is already held at the cap of the action as it stands under the
        // active switch (瘴気の儀: 瘴気纏い 1, 2 from the second stage). See EnemyAi.Barred.
        //
        // PullBeyond (#51, roster §6.3 伸びる根): when set, the face's Push is a push of |Push| cells
        // while N is at most PullBeyond and a pull of |Push| cells beyond it, read when it resolves.
        // See EnemyAi.FaceAt.
        //
        // NotWhileSelfHas (#962, roster §13.5 根を下ろす): as NotWhileFoeHas, on the enemy's own word.
        //
        // NotTwiceRunning (#962, roster §14.2 魂の奔流): the tree passes over this action in the phase
        // right after one that took it.
        //
        // ForAlly (roster §2.15 柳の巫): the face's Guard and its statuses on oneself go to another enemy
        // (TurnLoop.AllyOf). The tree passes over it with no other enemy standing; one that falls between the omen
        // and the action leaves it without effect.
        //
        // SelfDestruct (roster §2.14 はじけ種): once the action has resolved, hit or whiff, the enemy falls
        // (<see cref="SelfDestructed"/>). An enemy felled before it acts does nothing.
        //
        // Fuse: the enemy's next action is its SelfDestruct one. The tree sees to that; the flag only lets the omen say so a turn ahead.
        //
        // Then (roster §2.4 灰弩の竜兵): the action the enemy has to take after this one, at any gap. A phase in which it
        // rests or is stalled leaves it still to be taken. See EnemyAi.Following.
    }

    /// <summary>
    /// One finished player turn, as a boss's adaptation may read it (roster §1.5, §4.4): the Guard
    /// the player held once 構え was judged, N to the nearest enemy, and whether their own cell
    /// changed that turn (移動後, §2.3). Cell is where the player stood at the turn's end and Played
    /// how many cards they played in it (#51: 根張り counts the cell, root_st the stance cards).
    /// LastMove is the way the player's own last move in the turn went (+1 前へ, -1 後ろへ, 0 none):
    /// root_m reads it, not the change of Cell, since a push or pull would hide the way they went.
    /// </summary>
    public sealed record PlayerTurnEnd(int Guard, int Gap, bool Moved, int Cell = 0, int Played = 0, int LastMove = 0);

    /// <summary>
    /// The player's side of the battle so far, kept so a boss's adaptation can be judged by counting
    /// (roster §1.5: 条件は行動履歴を数えるだけで判定でき、乱数を使いません). Cards holds the attribute
    /// each played card counted as (§2.1, folded), oldest first; TurnEnds one entry per finished turn.
    /// HookSnags (#51) is the turn of each 鉤爪 stack a stopped move back spent (roster §5.4 snap);
    /// Inflictions the turn of each status the player put on an enemy (§6.4 root_sk).
    /// MasteryPlays (#59) is the contexts each played card met (§3.2), oldest first; the ticks
    /// they make are only applied once the battle has ended (<see cref="MasteryBook.AfterBattle"/>).
    /// </summary>
    public sealed record BattleHistory(
        IReadOnlyList<BattleAttribute>? PlayedCards = null,
        IReadOnlyList<PlayerTurnEnd>? PlayerTurns = null,
        IReadOnlyList<int>? HookSnagTurns = null,
        IReadOnlyList<int>? InflictionTurns = null,
        IReadOnlyList<MasteryPlay>? MasteryPlayList = null)
    {
        public IReadOnlyList<MasteryPlay> MasteryPlays => MasteryPlayList ?? Array.Empty<MasteryPlay>();

        public BattleHistory WithMasteryPlay(MasteryPlay play)
        {
            if (play == null) throw new ArgumentNullException(nameof(play));
            var plays = new List<MasteryPlay>(MasteryPlays) { play };
            return this with { MasteryPlayList = plays };
        }

        public IReadOnlyList<BattleAttribute> Cards => PlayedCards ?? Array.Empty<BattleAttribute>();

        public IReadOnlyList<PlayerTurnEnd> TurnEnds => PlayerTurns ?? Array.Empty<PlayerTurnEnd>();

        public IReadOnlyList<int> HookSnags => HookSnagTurns ?? Array.Empty<int>();

        public IReadOnlyList<int> Inflictions => InflictionTurns ?? Array.Empty<int>();

        public BattleHistory WithCard(BattleAttribute counted)
        {
            var cards = new List<BattleAttribute>(Cards) { counted };
            return this with { PlayedCards = cards };
        }

        public BattleHistory WithTurnEnd(PlayerTurnEnd turn)
        {
            var turns = new List<PlayerTurnEnd>(TurnEnds) { turn };
            return this with { PlayerTurns = turns };
        }

        public BattleHistory WithHookSnag(int turn)
        {
            var snags = new List<int>(HookSnags) { turn };
            return this with { HookSnagTurns = snags };
        }

        public BattleHistory WithInfliction(int turn)
        {
            var inflictions = new List<int>(Inflictions) { turn };
            return this with { InflictionTurns = inflictions };
        }

        /// <summary>The attributes of the cards played in the last finished turn, oldest first.</summary>
        public IReadOnlyList<BattleAttribute> LastTurnCards
        {
            get
            {
                if (TurnEnds.Count == 0) return Array.Empty<BattleAttribute>();
                int played = Math.Min(Cards.Count, TurnEnds[TurnEnds.Count - 1].Played);
                var last = new List<BattleAttribute>();
                for (int i = Cards.Count - played; i < Cards.Count; i++) last.Add(Cards[i]);
                return last;
            }
        }
    }

    /// <summary>
    /// What an adaptation reads when the enemy decides its omen (#50): the enemy's own HP and the
    /// actions it has taken, and the player's history. Nothing here is random and nothing can be
    /// changed through it. #51 adds the enemy's N to the player at that moment (roster §4.4 pusher:
    /// 「間合いが 1 以上になる」で戻る) and the ids of the switches that have held so far this battle,
    /// so a stage that never goes back (戻らない) can say so after 再生 lifts the HP over its line.
    /// </summary>
    public sealed record AdaptationView(
        int Turn,
        int Hp,
        int MaxHp,
        IReadOnlyList<string> EnemyActions,
        BattleHistory Player,
        int Gap = 0,
        IReadOnlyList<string>? HeldSwitches = null)
    {
        public IReadOnlyList<string> Held => HeldSwitches ?? Array.Empty<string>();

        /// <summary>Whether the switch of this id has held at some omen decision before this one.</summary>
        public bool HasHeld(string id)
        {
            foreach (var each in Held)
            {
                if (string.Equals(each, id, StringComparison.Ordinal)) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// The one hook that swaps a boss's decision tree (#50, §9 step 12; roster §1.5). An adaptation
    /// (a count over the player's history) and a stage (the enemy's HP) are the same thing here: a
    /// named condition and the branches that replace the base ones while it holds. A branch left null
    /// keeps the base branch of that band. Of the switches that hold, the LAST in the enemy's list
    /// wins, so a later stage overrides an earlier one. Holds is judged at every omen decision, so a
    /// switch that stops holding lets the base tree back. The conditions themselves are enemy data
    /// (#51); the core fixes only how they are asked.
    ///
    /// What the roster's adaptations and stages do besides swapping branches (#51, roster §4.4 /
    /// §5.4 / §6.1 / §6.4) rides on the same switch:
    /// - Overrides: actions that stand in for the enemy's own of the same id while the switch is the
    ///   active one (錫杖 with 崩し 2, 鉤縄 with 鉤爪 2, 枯らしの息 reaching 0〜4 …). The omen is
    ///   decided, and the action resolved, on the override.
    /// - EnterMove: the enemy moves this many cells (前へ positive) the first time the switch holds in
    ///   the battle, as far as the line lets it (ガルドの淵を出る 前へ 2, 根のせり上がり 前へ 1).
    /// - Sway: once the switch has held, the enemy moves 前へ 1 and 後ろへ 1 in turn, one step at the
    ///   start of each of its phases (歪みの根 段階 3).
    /// - Cleanse: the enemy's own statuses are all taken off when the switch becomes the active one
    ///   (root_sk 「自分に付いた状態を全て消す」).
    /// </summary>
    public sealed record TreeSwitch(
        string Id,
        Func<AdaptationView, bool> Holds,
        IReadOnlyList<string>? BranchAtGapZero = null,
        IReadOnlyList<string>? BranchAtGapOneToTwo = null,
        IReadOnlyList<string>? BranchAtGapThreePlus = null,
        IReadOnlyList<EnemyActionDef>? Overrides = null,
        int EnterMove = 0,
        bool Sway = false,
        bool Cleanse = false,
        IReadOnlyList<int>? LeapPlan = null,
        int? LeapOnce = null)
    {
        // LeapPlan (#962, roster §14.4 / §15.4 stage_2): the ghost's leap plan while this switch is
        // the one holding at its phase end; null keeps the enemy's own.
        // LeapOnce (#962, roster §14.4 anchor / §15.4 pursuit): while this switch holds at the phase
        // end, the leap goes to this gap instead of the plan's next one, and the plan does not move on.

        public IReadOnlyList<string>? Branch(GapBand band) => band switch
        {
            GapBand.Zero => BranchAtGapZero,
            GapBand.OneToTwo => BranchAtGapOneToTwo,
            GapBand.ThreePlus => BranchAtGapThreePlus,
            _ => throw new ArgumentOutOfRangeException(nameof(band), band, null),
        };

        /// <summary>The action that stands in for the enemy's own <paramref name="actionId"/> while this switch is active, or null.</summary>
        public EnemyActionDef? Override(string actionId)
        {
            if (Overrides == null) return null;
            foreach (var each in Overrides)
            {
                if (string.Equals(each.Id, actionId, StringComparison.Ordinal)) return each;
            }
            return null;
        }
    }

    /// <summary>
    /// roster §1.1 `rank`: what kind of fight the enemy is. Elites, bosses and kings act twice a
    /// phase. Boss is the 中ボス of roster v5.0 (§1.8); King (#962) is the 王 of each lineage.
    /// </summary>
    public enum EnemyRank
    {
        Normal,
        Elite,
        Boss,
        King,
    }

    /// <summary>
    /// roster §1.1 `lineage` / §1.8 (#962): the three lineages and the one outside them. The lineage
    /// carries rules of its own (battle_core_v4 §7.5): a ghost refuses push and pull at any size, leaps
    /// at its phase end (<see cref="EnemyDef.LeapPlan"/>) and acts on its omens one phase late. A
    /// parasite's rules ride on its data (<see cref="EnemyDef.Parasite"/>, <see cref="EnemyDef.RootCrawlGap"/>).
    /// </summary>
    public enum EnemyLineage
    {
        Dragon,
        Parasite,
        Ghost,
        Outside,
    }

    /// <summary>
    /// §6.1: every enemy branches three ways on the gap band. Each branch is an ordered list of
    /// action ids; the first affordable one becomes the omen. Size is the cells the enemy uses
    /// (§7.1, 1〜3); a size of 2 or more refuses push and pull (§7.3). ActionsPerPhase is 2 for
    /// elites and bosses (roster §1.3, #189). Switches is the hook a boss's tree is swapped through
    /// (#50, <see cref="TreeSwitch"/>): null for an enemy that fights on its base tree.
    /// </summary>
    public sealed record EnemyDef(
        string Id,
        string Name,
        int MaxHp,
        int MaxStamina,
        int Recovery,
        int Size,
        IReadOnlyList<string> BranchAtGapZero,
        IReadOnlyList<string> BranchAtGapOneToTwo,
        IReadOnlyList<string> BranchAtGapThreePlus,
        IReadOnlyDictionary<string, EnemyActionDef> Actions,
        EnemyRank Rank = EnemyRank.Normal,
        int ActionsPerPhase = 1,
        IReadOnlyList<TreeSwitch>? Switches = null,
        EnemyLineage Lineage = EnemyLineage.Dragon,
        EnemyDef? Parasite = null,
        IReadOnlyList<int>? LeapPlan = null,
        int? RootCrawlGap = null,
        int ParasiteCount = 1)
    {
        // #962 (battle_core_v4 §7.5): Parasite is the body that comes out where the host falls, null
        // for an enemy that simply falls, and ParasiteCount how many of it do. LeapPlan is a ghost's leap plan, the gaps it leaps to in
        // turn. RootCrawlGap is the gap at or below which 根の這い takes 1 off the player's recovery,
        // null for none.

        /// <summary>Whether this enemy acts on its omens one phase late (§7.5): every ghost does.</summary>
        public bool DelaysOmen => Lineage == EnemyLineage.Ghost;

        /// <summary>This enemy with its max HP, and its parasite's, at a percentage: enemies that stand side by side are lighter (encounters_and_rewards_v4 §2.2).</summary>
        public EnemyDef WithHpPercent(int percent)
        {
            if (percent < 1 || percent > 100) throw new ArgumentOutOfRangeException(nameof(percent), percent, "1..100");
            return percent == 100 ? this : this with { MaxHp = Math.Max(1, (MaxHp * percent + 50) / 100), Parasite = Parasite?.WithHpPercent(percent) };
        }

        /// <summary>
        /// This enemy, and its parasite, with its max HP at a percentage and <paramref name="attack"/> more power on each
        /// attack, on its own actions and on those its switches bring (dungeon_exploration_v4 §3.5: time makes enemies stronger).
        /// </summary>
        public EnemyDef Stronger(int hpPercent, int attack)
        {
            if (hpPercent < 1) throw new ArgumentOutOfRangeException(nameof(hpPercent), hpPercent, "1 or more");
            if (attack < 0) throw new ArgumentOutOfRangeException(nameof(attack), attack, "0 or more");
            if (hpPercent == 100 && attack == 0) return this;
            EnemyActionDef Hit(EnemyActionDef a) => a.Face.Power > 0 ? a with { Face = a.Face with { Power = a.Face.Power + attack } } : a;
            return this with
            {
                MaxHp = Math.Max(1, (MaxHp * hpPercent + 50) / 100),
                Actions = Actions.ToDictionary(p => p.Key, p => Hit(p.Value), StringComparer.Ordinal),
                Switches = Switches?.Select(s => s.Overrides == null ? s : s with { Overrides = s.Overrides.Select(Hit).ToList() }).ToList(),
                Parasite = Parasite?.Stronger(hpPercent, attack),
            };
        }

        public IReadOnlyList<string> Branch(GapBand band) => band switch
        {
            GapBand.Zero => BranchAtGapZero,
            GapBand.OneToTwo => BranchAtGapOneToTwo,
            GapBand.ThreePlus => BranchAtGapThreePlus,
            _ => throw new ArgumentOutOfRangeException(nameof(band), band, null),
        };
    }

    /// <summary>
    /// §1 の「戦闘中に持つ値」for one side. Cell is the leftmost cell the combatant uses (§7.1; the
    /// player is on the left, the enemy on the right, so the enemy's Cell is its near edge) and
    /// Size the cells it uses. NextTurnRecoveryBonus is what 温存 leaves behind for the next turn
    /// start (§9 step 2).
    ///
    /// #188 / v4.4: Stances is the list of permanent effects (§4), no cap, each entry with the card or
    /// action that put it there. Moved says the holder's own cell changed this turn (移動後, §2.3);
    /// it is cleared with Played. LastMove (#51) is the way the holder's own last move this turn went
    /// (+1 前へ, -1 後ろへ, 0 none), cleared with Moved; pushes and pulls do not touch it. FollowUp is the 追撃 waiting for the next attack face (§17.6 F7: gone at the end of the
    /// holder's turn). Played lists the attributes of what the holder played this turn, in order and
    /// folded (§2.1, §2.3 `playedAttributes`; 連動 / 初手 / 締め / 連打 read it), cleared at turn end.
    /// FreeStep is the player's 俊敏 step waiting to be taken (§5, #48): set at the turn start when
    /// 俊敏 is held, gone once taken, once a card is played or once the turn ends.
    /// </summary>
    public sealed record CombatantState(
        int Hp,
        int MaxHp,
        int Stamina,
        int MaxStamina,
        int Guard,
        int Cell,
        int Size,
        StatusSet Statuses,
        int NextTurnRecoveryBonus = 0,
        IReadOnlyList<StanceEntry>? Stances = null,
        int FollowUp = 0,
        IReadOnlyList<BattleAttribute>? Played = null,
        bool Moved = false,
        bool FreeStep = false,
        int LastMove = 0)
    {
        // command_battle_v1 §3 and §7: marks only the command battle sets. 0 / false / null leaves every card rule as it was.

        /// <summary>Damage the player gives back to the next enemy whose attack lands, once; gone at the player's next turn start.</summary>
        public int Riposte { get; init; }

        /// <summary>Taken off each attack of an enemy's next phase (its first blow), after the multiplier; gone when the phase ends.</summary>
        public int Dulled { get; init; }

        /// <summary>An enemy's next action does not happen. An enemy of two actions still takes its second.</summary>
        public bool Stalled { get; init; }

        /// <summary>刃こぼれ: taken off each attack of an enemy, like <see cref="Dulled"/>, for the rest of the battle.</summary>
        public int Blunted { get; init; }

        /// <summary>鉄壁の構え: what an enemy's attack adds to its <see cref="Blunted"/> when the holder's Guard takes all of it, up to <see cref="BluntingMax"/>.</summary>
        public int Blunting { get; init; }

        public int BluntingMax { get; init; }

        /// <summary>影縫い: the far end of an enemy's reach is this much nearer, never below its near end; gone when its phase ends.</summary>
        public int ReachCut { get; init; }

        /// <summary>鉄壁の構え: the most cells one push moves the holder; null for no limit.</summary>
        public int? PushLimit { get; init; }

        /// <summary>ひび. The command battle counts it here and adds it to its own cuts; no rule of the core reads it.</summary>
        public int Cracks { get; init; }

        /// <summary>しずく, counted here like <see cref="Cracks"/>.</summary>
        public int Drops { get; init; }

        /// <summary>A reach as this enemy has it now.</summary>
        public Reach ReachNow(Reach reach) => ReachCut <= 0 ? reach : new Reach(reach.Min, Math.Max(reach.Min, reach.Max - ReachCut));

        /// <summary>The permanent effects held, oldest first; empty for none.</summary>
        public IReadOnlyList<StanceEntry> StanceList => Stances ?? Array.Empty<StanceEntry>();

        /// <summary>This holder with one more permanent effect (the same stance twice is two entries).</summary>
        public CombatantState WithStance(StanceDef stance, string source)
        {
            var list = new List<StanceEntry>(StanceList) { new StanceEntry(stance, source) };
            return this with { Stances = list };
        }

        /// <summary>The rightmost cell used (equal to Cell for size 1).</summary>
        public int FarCell => Field.FrontCell(Cell, Size);

        /// <summary>The attributes played this turn, in order; empty at the start of a turn.</summary>
        public IReadOnlyList<BattleAttribute> PlayedThisTurn => Played ?? Array.Empty<BattleAttribute>();
    }

    /// <summary>
    /// §7.4: one enemy on the field — what it is, where and how it stands, and the omen it has
    /// declared. A fallen enemy stays in <see cref="BattleState.Enemies"/> (so the numbers events
    /// carry never shift) but leaves its cells and its omen: see <see cref="Alive"/>.
    /// </summary>
    public sealed record EnemyUnit(
        EnemyDef Def,
        CombatantState Body,
        Omen? Omen,
        IReadOnlyList<string>? SpentStances = null,
        Omen? Plan = null,
        string? ActiveSwitch = null,
        IReadOnlyList<string>? Executed = null,
        IReadOnlyList<string>? HeldSwitches = null,
        Omen? Later = null,
        Omen? LaterPlan = null,
        string? LaterSwitch = null,
        int LeapIndex = 0,
        EnemyDef? Host = null,
        bool EmergePending = false,
        IReadOnlyList<string>? ThisPhase = null,
        IReadOnlyList<string>? PreviousPhase = null)
    {
        // #962 (battle_core_v4 §7.5). Later / LaterPlan / LaterSwitch are a ghost's omen for the phase
        // after next, decided under that switch; Omen and Plan stay the ones its next phase carries
        // out. LeapIndex is where its leap plan stands. Host is the host a parasite came out of, null
        // until then; EmergePending marks a host that has fallen while the card or phase that felled
        // it is still resolving. ThisPhase and PreviousPhase are the actions of its current (or last)
        // phase and of the one before, for NotTwiceRunning.

        public bool Alive => !Combat.IsDefeated(Body.Hp);

        /// <summary>The actions taken in the enemy's current or last phase.</summary>
        public IReadOnlyList<string> ThisPhaseActions => ThisPhase ?? Array.Empty<string>();

        /// <summary>The actions taken in the phase before that.</summary>
        public IReadOnlyList<string> PreviousPhaseActions => PreviousPhase ?? Array.Empty<string>();

        /// <summary>#51: the ids of the switches that have held at some omen decision this battle, in the order they first did.</summary>
        public IReadOnlyList<string> Held => HeldSwitches ?? Array.Empty<string>();

        /// <summary>
        /// roster §1.2 (#189): the stance actions this enemy has used. Each is used once a battle and
        /// then leaves its tree.
        /// </summary>
        public IReadOnlyList<string> Spent => SpentStances ?? Array.Empty<string>();

        /// <summary>#50: the ids of the actions this enemy has taken this battle, in order, for an adaptation to count.</summary>
        public IReadOnlyList<string> ExecutedActions => Executed ?? Array.Empty<string>();
    }

    /// <summary>
    /// §9.1 (#452): the departure tools (tools_and_consumables_v4.md §2) that act inside one battle,
    /// as amounts. 息継ぎの笛 is spent at the start (<see cref="BattleSetup.StartStamina"/>) and is
    /// not kept here.
    ///
    /// FirstHitGuard is 竜鱗の欠片: the Guard the player gains just before the first enemy blow or wall
    /// damage that reaches them this battle; 0 once it has been given (or without the tool).
    /// BossWordWard is 竜語の符: how many stacks lower the boss-only words sit on the player.
    /// Warded counts, per 戦闘終了まで word (瘴気纏い / 深み / 根張り / 枯らし), the stacks the ward
    /// has already kept off, so that the word sits exactly BossWordWard lower than it would.
    /// </summary>
    public sealed record CarriedTools(int FirstHitGuard = 0, int BossWordWard = 0, StatusSet? Warded = null)
    {
        public static readonly CarriedTools None = new CarriedTools();

        /// <summary>The stacks the ward has kept off so far, per lasting boss word.</summary>
        public StatusSet WardedStacks => Warded ?? StatusSet.Empty;
    }

    /// <summary>
    /// The whole battle. <see cref="TurnLoop"/> moves it forward; this record only fixes what the
    /// loop may carry. The event stream is handed back beside the state, not kept inside it.
    /// FieldCells is the width of the line (§7.1), handed in per battle.
    ///
    /// Enemies (§7.4, #47) holds one to three, in definition order — which is also their phase
    /// order and the index every event's <see cref="BattleEvent.Unit"/> means. Each stands on its
    /// own cells (`CELL_CAPACITY` = 1). <see cref="Enemy"/>, <see cref="EnemyDef"/>,
    /// <see cref="Omen"/> and <see cref="Gap"/> read the first one: the whole of a one-enemy battle,
    /// such as the vertical slice.
    /// </summary>
    public sealed record BattleState(
        int Turn,
        int FieldCells,
        CombatantState Player,
        IReadOnlyList<EnemyUnit> Enemies,
        IReadOnlyList<CardInstance> Hand,
        IReadOnlyList<CardInstance> DrawPile,
        IReadOnlyList<CardInstance> DiscardPile,
        GameResult Result = GameResult.Ongoing,
        BattlePhase Phase = BattlePhase.AwaitingTurnStart,
        IReadOnlyList<CardInstance>? ExilePile = null,
        BattleHistory? PlayerHistory = null,
        CarriedTools? PlayerTools = null)
    {
        /// <summary>§9.1 (#452): what the player's departure tools still hold for this battle; <see cref="CarriedTools.None"/> without them.</summary>
        public CarriedTools Tools => PlayerTools ?? CarriedTools.None;

        /// <summary>§9.2: the consumables still in the slots, in slot order. Empty when the battle was handed none.</summary>
        public IReadOnlyList<BattleItem> Items { get; init; } = Array.Empty<BattleItem>();

        /// <summary>
        /// command_battle_v1 §3.2: 出血 works when the player's turn ends, and a ターンで減る型 word put on by the other side
        /// loses its stack at the end of the holder's turn. A word one puts on oneself keeps to the turn start, where it works. False: battle_core_v4 §5, all at the holder's turn start.
        /// </summary>
        public bool TicksAtTurnEnd { get; init; }

        /// <summary>§4 (#188): the stance cards played this battle, one instance each. Those instances never go back into the deck; a copy still in the deck is another instance.</summary>
        public IReadOnlyList<CardInstance> Exiled => ExilePile ?? Array.Empty<CardInstance>();

        /// <summary>The player's side of the battle so far, for a boss's adaptation (#50).</summary>
        public BattleHistory History => PlayerHistory ?? new BattleHistory();

        /// <summary>The first enemy's body.</summary>
        public CombatantState Enemy => Enemies[0].Body;

        /// <summary>The first enemy's definition.</summary>
        public EnemyDef EnemyDef => Enemies[0].Def;

        /// <summary>The first enemy's standing omen.</summary>
        public Omen? Omen => Enemies[0].Omen;

        /// <summary>§7.2: the empty cells between the player and the first enemy (0 when adjacent).</summary>
        public int Gap => GapTo(0);

        /// <summary>§7.2: N to one enemy, counted from its near edge.</summary>
        public int GapTo(int unit) => Field.GapBetween(Player, Enemies[unit].Body);

        /// <summary>The standing enemies' indices, in definition order.</summary>
        public IReadOnlyList<int> Living
        {
            get
            {
                var living = new List<int>();
                for (int i = 0; i < Enemies.Count; i++)
                {
                    if (Enemies[i].Alive) living.Add(i);
                }
                return living;
            }
        }

        /// <summary>
        /// §7.4: the standing enemy nearest the player (lowest cell), whose N a self-directed card
        /// reads. −1 once none is standing.
        /// </summary>
        public int Nearest
        {
            get
            {
                int nearest = -1;
                foreach (int i in Living)
                {
                    if (nearest < 0 || Enemies[i].Body.Cell < Enemies[nearest].Body.Cell) nearest = i;
                }
                return nearest;
            }
        }

        public BattleState WithEnemy(int unit, CombatantState body) => WithUnit(unit, Enemies[unit] with { Body = body });

        /// <summary>The first enemy's body replaced; the one-enemy shorthand tests and the slice use.</summary>
        public BattleState WithEnemy(CombatantState body) => WithEnemy(0, body);

        public BattleState WithOmen(int unit, Omen? omen) => WithUnit(unit, Enemies[unit] with { Omen = omen });

        public BattleState WithUnit(int unit, EnemyUnit value)
        {
            var enemies = new List<EnemyUnit>(Enemies);
            enemies[unit] = value;
            return this with { Enemies = enemies };
        }

        public BattleState WithOneMore(EnemyUnit value) => this with { Enemies = new List<EnemyUnit>(Enemies) { value } };
    }

    public static class EnumTokens
    {
        /// <summary>§6.1: which branch a gap falls in.</summary>
        public static GapBand ToBand(this int gap)
        {
            if (gap < 0) throw new ArgumentOutOfRangeException(nameof(gap), gap, "A gap is never negative.");
            if (gap == 0) return GapBand.Zero;
            return gap <= 2 ? GapBand.OneToTwo : GapBand.ThreePlus;
        }

        public static string ToToken(this StatusKind kind) => kind switch
        {
            StatusKind.Slow => "slow",
            StatusKind.Swift => "swift",
            StatusKind.Bleed => "bleed",
            StatusKind.Fragile => "fragile",
            StatusKind.Intimidate => "intimidate",
            StatusKind.Fatigue => "fatigue",
            StatusKind.Empower => "empower",
            StatusKind.Focus => "focus",
            StatusKind.Parry => "parry",
            StatusKind.Regen => "regen",
            // Boss-only words (#51).
            StatusKind.MiasmaShroud => "miasma_shroud",
            StatusKind.Binding => "binding",
            StatusKind.Hook => "hook",
            StatusKind.Depths => "depths",
            StatusKind.Rooting => "rooting",
            StatusKind.Withering => "withering",
            // The lineage bosses' words (#962).
            StatusKind.Sprouting => "sprouting",
            StatusKind.Festering => "festering",
            StatusKind.Bewildered => "bewildered",
            StatusKind.Frost => "frost",
            StatusKind.Shadowstitch => "shadowstitch",
            StatusKind.MorningMist => "morning_mist",
            StatusKind.LodgedSeed => "lodged_seed",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        public static string ToLabel(this StatusKind kind) => kind switch
        {
            StatusKind.Slow => "鈍足",
            StatusKind.Swift => "俊敏",
            StatusKind.Bleed => "出血",
            StatusKind.Fragile => "脆化",
            StatusKind.Intimidate => "威圧",
            StatusKind.Fatigue => "疲労",
            StatusKind.Empower => "強化",
            StatusKind.Focus => "集中",
            StatusKind.Parry => "見切り",
            StatusKind.Regen => "再生",
            // Boss-only words (#51).
            StatusKind.MiasmaShroud => "瘴気纏い",
            StatusKind.Binding => "呪縛",
            StatusKind.Hook => "鉤爪",
            StatusKind.Depths => "深み",
            StatusKind.Rooting => "根張り",
            StatusKind.Withering => "枯らし",
            // The lineage bosses' words (#962).
            StatusKind.Sprouting => "芽吹き",
            StatusKind.Festering => "爛れ",
            StatusKind.Bewildered => "惑い",
            StatusKind.Frost => "凍て",
            StatusKind.Shadowstitch => "影縫い",
            StatusKind.MorningMist => "朝霧",
            StatusKind.LodgedSeed => "宿り種",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }
}
