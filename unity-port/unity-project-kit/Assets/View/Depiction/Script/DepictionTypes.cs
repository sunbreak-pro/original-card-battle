// Display data for the battle depiction. Pure C#: no UnityEngine, no BattleCore.
// The screen never computes a rule — every number, label and "did the condition hold"
// comes from these types. A played battle has them written from the BattleCore rules
// (Bridge/CoreScriptWriter, through CoreBattleSource); the filming scene replays the one
// turn written by hand in TurnSliceScript. Both stand the figures on the floor's cells.
using System;
using System.Collections.Generic;

namespace Depiction
{
    public enum UnitSide
    {
        Player,
        Enemy,
    }

    /// <summary>Attribute of a card face; the View borrows the role colours (battle_ui_ux_v2 §11.4).</summary>
    public enum CardKind
    {
        Attack,
        Guard,
        Stance,
        Skill,
        Move,
    }

    /// <summary>
    /// The icon on the omen badge (#349, battle-visual-v1 4.4). The script picks it; the View only
    /// draws it. Status is the star of a 技 that puts no status on the opponent (a buff on itself, a
    /// push or pull); Seal is the stamp of a 技 that does (状態付与, 決定 19, #455).
    /// </summary>
    public enum OmenIcon
    {
        None,
        Attack,
        Guard,
        Status,
        Move,
        Stance,
        Rest,
        Seal,
    }

    /// <summary>
    /// The icon of a status a 状態付与 omen puts on the player (battle-visual-v1 §4.4 / 付録 A, #455).
    /// None is a word with no icon in 付録 A (a boss's word, 鉤爪...): the badge writes its name in the
    /// boss colour's double frame instead.
    /// </summary>
    public enum StatusGlyph
    {
        None,
        Bleed,
        Fragile,
        Slow,
        Intimidate,
        Fatigue,
    }

    /// <summary>One status a 状態付与 omen puts on: its name as printed and its icon.</summary>
    public sealed class OmenStatus
    {
        public string Label = "";
        public StatusGlyph Glyph = StatusGlyph.None;
    }

    /// <summary>battle-visual-v1 §4.4 当たり外れの印: none, lands (phosphor, solid), or misses (steel, dashed, struck).</summary>
    public enum OmenHit
    {
        None,
        Lands,
        Misses,
    }

    /// <summary>How the card is released: on the target's receiver, or above the throw line.</summary>
    public enum CardAim
    {
        Single,
        Self,
    }

    public enum DropZone
    {
        None,
        Receiver,
        AboveThrowLine,
    }

    public sealed class CardFace
    {
        /// <summary>The dealt card's own id: each copy in the deck has a different one ("iron_block-1").</summary>
        public string Id;
        /// <summary>The definition's id ("iron_block"), the same for every copy: what the card's picture is looked up by.</summary>
        public string ArtId;
        public string Name;
        public int Cost;
        public CardKind Kind;
        public CardAim Aim;
        /// <summary>
        /// Throw-line cards only: whose figures the effect lands on, so the View can mark them
        /// while the card is held. Required when <see cref="Aim"/> is Self; a receiver card
        /// already shows its target with the dish.
        /// </summary>
        public UnitSide? Affects;
        /// <summary>Kind and target as printed under the name ("攻撃・敵単体", "防御・自分").</summary>
        public string TypeLabel = "";
        /// <summary>
        /// What the card does, as printed on its face: up to three sentences of at most nine full-width
        /// characters each. The card prints one sentence per line.
        /// </summary>
        public string Description = "";
        /// <summary>The face value as printed ("6", "13", "遠 +4"). Empty when the card has none.</summary>
        public string ValueText = "";
        /// <summary>True when the condition of <see cref="ConditionText"/> holds right now.</summary>
        public bool TraitLit;
        /// <summary>
        /// The reach the card is played from, as printed ("0〜1"). Empty when the card reads no reach.
        /// The screen only prints it; a core battle refuses by reach (<see cref="PlayVerdict.OutOfRange"/>).
        /// </summary>
        public string RequiredRangeGlyph = "";
        /// <summary>Whom the card is played on, as its face prints it: "敵 1 体", "敵すべて", "自分".</summary>
        public string TargetWord = "";
        /// <summary>The card's attribute as a word ("攻撃").</summary>
        public string KindWord = "";
        /// <summary>
        /// The line the hover panel beside the card prints when the card aims at the opponent and no
        /// standing enemy is inside its reach right now ("相手との間合いが 1〜2 のとき使用可能", #261).
        /// Empty when the card reaches someone, aims at nobody, or is only short of stamina.
        /// </summary>
        public string ReachHint = "";

        // ---- battle-visual-v1 §6 / §7 / §9 (#242). The script writes every line; the View prints. ----

        /// <summary>
        /// §6.1 値: the value columns, at most two (power, Guard, a move, a draw...). Statuses are never
        /// a column; they lead <see cref="TextLines"/>. A stance card has none.
        /// </summary>
        public List<CardValue> Values = new List<CardValue>();
        /// <summary>
        /// §6.1 説明: the rows under the values, at most three. A card that puts a status writes it on
        /// the first row ("敵に 鈍足 2・疲労 2"). A stance card writes one lasting effect per row and
        /// sets <see cref="Lasting"/>, so the View puts ∞ at the head of each row.
        /// </summary>
        public List<string> TextLines = new List<string>();
        /// <summary>§6.1 スタンスの札: the rows of <see cref="TextLines"/> are lasting effects (∞ at their head).</summary>
        public bool Lasting;
        /// <summary>
        /// The card's conditional effect as one sentence under its rows ("敵の予兆が攻撃なら、威力 +6。その場合、次の
        /// ターンのスタミナ回復が 1 減る"), in no word of its own (#1039). Empty for a card without one.
        /// </summary>
        public string ConditionText = "";
        /// <summary>The conditional effect takes stamina off the next turn's recovery, so the prediction carries that mark.</summary>
        public bool CutsRecovery;
        /// <summary>§6.1 コスト円: the printed cost before a discount; Cost below it means the circle is filled and "▼n" shows.</summary>
        public int PrintedCost;
        /// <summary>
        /// §6.3: the lamp for each enemy slot (the index in the core's enemy list), so the View can
        /// re-light the lamp for the enemy a held card frames without judging the condition itself.
        /// Empty when the card aims at nobody: <see cref="TraitLit"/> is its lamp everywhere.
        /// </summary>
        public List<bool> LitOn = new List<bool>();
        /// <summary>
        /// battle-visual-v1 §4.5 HP の減る分 (#507): for each enemy slot (the index in the core's enemy
        /// list), the HP this card would take off that enemy if it were played on it now — every blow
        /// past its Guard, plus the wall damage of a push it cannot take (decision A, 2026-10-17), never
        /// more than the HP it has. The View draws it as the wick stripe over that enemy's HP bar and
        /// works nothing out. 0 for a slot the card cannot reach or that has fallen. Empty when the
        /// card aims at nobody, or the source writes none.
        /// </summary>
        public List<int> HpLossOn = new List<int>();
        /// <summary>§7.2: the one line above a hovered card, with the values of now ("間合い 2 以上なら、この札の威力 13 → 18").</summary>
        public string HoverLine = "";
        /// <summary>
        /// battle-visual-v1 §4.2 届くマスの光 (#242): the floor cells (1-based, as <see cref="FloorFrame"/>
        /// counts them) this card reaches from where the player stands now, lit while it is hovered or
        /// held. Empty for a card that aims at nobody, or when the source draws no floor.
        /// </summary>
        public List<int> ReachCells = new List<int>();
        /// <summary>§7.4: the right-click detail. Null when the source writes none (the v4.2 script).</summary>
        public CardDetail Detail;
        /// <summary>
        /// battle-visual-v1 §4.9 / §5.3 構えの予告 (#455): the hint by the end-turn plate while this card
        /// is held — <see cref="DepictionFrame.StanceHint"/> as it would read once the card's cost is
        /// paid ("+3"), or "" when the stamina left would fall under 構え's threshold. Null: the source
        /// writes none, and the hint stays as the frame has it.
        /// </summary>
        public string StanceHintAfterPay;

        // ---- JS extension: several enemies (depiction-multi-enemy.md, js: DepictionTypes.js:195). ----

        /// <summary>
        /// battle-visual-v1 §5.2 届く敵の枠 / 届かない敵の枠: for each enemy slot (the index in the core's
        /// enemy list), whether this card can be aimed at that enemy now — it stands and its N is inside
        /// the card's reach (the core's Reach.Contains on BattleState.GapTo, as its aim check reads it).
        /// The View draws the amber corners on a true slot and the steel ones on a false one. Empty for
        /// a card aimed at nobody, and for the sources that write none.
        /// </summary>
        public List<bool> ReachOn = new List<bool>();
        /// <summary>
        /// The enemy slot the source sends this card to when it is released on the receiver without the
        /// screen naming one (CoreBattleSource.TargetFor): of the standing enemies it can be played on, the
        /// one it costs least on (the nearest on a tie); else the same among the ones in its reach; else the
        /// nearest standing one. <see cref="Cost"/>, <see cref="CostDrop"/>, <see cref="StanceHintAfterPay"/>
        /// and the preview on this face are read against it, so at rest the face shows the lowest cost the
        /// card has on any enemy in reach (the "any enemy" reading of its lamp, §6.3). −1 for a card that
        /// does not aim at one enemy.
        /// </summary>
        public int TargetUnit = -1;
        /// <summary>
        /// battle-visual-v1 §5.2 スタミナ「▸ n」/ §6.3 予測値もその敵で: for each enemy slot, the cost of this
        /// card played on that enemy now — the core's, which a trait read on the gap (石礫: 間合い 2 以上 →
        /// コスト −1) makes differ between enemies. A fallen slot holds <see cref="Cost"/>. Empty for a card
        /// that does not aim at one enemy (its cost is <see cref="Cost"/> whatever it frames), and for the
        /// sources that write none. <see cref="CostFor"/> reads it.
        /// </summary>
        public List<int> CostOn = new List<int>();
        /// <summary>
        /// §4.9 / §5.3 構えの予告 per enemy slot: <see cref="StanceHintAfterPay"/> as it reads once
        /// <see cref="CostOn"/>[k] is paid. Same length as <see cref="CostOn"/>. <see cref="StanceHintAfterPayFor"/> reads it.
        /// </summary>
        public List<string> StanceHintAfterPayOn = new List<string>();

        /// <summary>js: DepictionTypes.js:231 — §5.2, whether the card can be aimed at enemy slot <paramref name="enemy"/> now; false when the source writes none.</summary>
        public bool ReachFor(int enemy)
        {
            return enemy >= 0 && enemy < ReachOn.Count && ReachOn[enemy];
        }

        /// <summary>js: DepictionTypes.js:236 — §5.2 / §6.3, the cost while the card frames enemy slot <paramref name="enemy"/>; <see cref="Cost"/> when the source writes none for it.</summary>
        public int CostFor(int enemy)
        {
            return enemy >= 0 && enemy < CostOn.Count ? CostOn[enemy] : Cost;
        }

        /// <summary>js: DepictionTypes.js:241 — §6.1 / §6.3, <see cref="CostDrop"/> while the card frames enemy slot <paramref name="enemy"/>: "▼n" when <see cref="CostFor"/> is below the printed cost.</summary>
        public int CostDropFor(int enemy)
        {
            int cost = CostFor(enemy);
            return PrintedCost > cost ? PrintedCost - cost : 0;
        }

        /// <summary>js: DepictionTypes.js:247 — §4.9 / §5.3, the 構えの予告 while the card frames enemy slot <paramref name="enemy"/>; <see cref="StanceHintAfterPay"/> when the source writes none for it.</summary>
        public string StanceHintAfterPayFor(int enemy)
        {
            return enemy >= 0 && enemy < StanceHintAfterPayOn.Count ? StanceHintAfterPayOn[enemy] : StanceHintAfterPay;
        }

        /// <summary>
        /// §6.3: the lamp while the card frames enemy <paramref name="enemy"/>. A card with no lamp per
        /// enemy (one aimed at nobody, or a source that writes none) keeps <see cref="TraitLit"/>.
        /// </summary>
        public bool LitFor(int enemy)
        {
            return enemy >= 0 && enemy < LitOn.Count ? LitOn[enemy] : TraitLit;
        }

        /// <summary>§4.5 (#507): the wick stripe on enemy <paramref name="enemy"/>'s HP bar while this card is held. 0 when the source writes none.</summary>
        public int HpLossFor(int enemy)
        {
            return enemy >= 0 && enemy < HpLossOn.Count ? HpLossOn[enemy] : 0;
        }

        /// <summary>§6.1: the cost circle is filled and marked "▼n" when the cost is below the printed one.</summary>
        public int CostDrop => PrintedCost > Cost ? PrintedCost - Cost : 0;
    }

    /// <summary>The kind of one value column on a card face (battle-visual-v1 §6.1 / §8): its icon.</summary>
    public enum CardValueKind
    {
        Power,
        Guard,
        Heal,
        /// <summary>詰める: the one playing moves toward the opponent (→).</summary>
        Close,
        /// <summary>離れる: the one playing moves away (←).</summary>
        Back,
        /// <summary>押す: the opponent is moved away (→).</summary>
        Push,
        /// <summary>引く: the opponent is moved closer (←).</summary>
        Pull,
        Draw,
    }

    /// <summary>One value column: the icon's kind, the 36 px number and the 16 px word under it ("威力").</summary>
    public sealed class CardValue
    {
        public CardValueKind Kind;
        public string Number = "";
        public string Word = "";
        /// <summary>The same value as a row of the card's text, around its number: "敵に " 15 " ダメージ".</summary>
        public string Before = "", After = "";

        public string Row => Before + Number + After;
    }

    /// <summary>A word with a dotted underline and what it means (battle-visual-v1 §7.1 / §7.5).</summary>
    public sealed class TermDefinition
    {
        public string Word = "";
        public string Meaning = "";
    }

    /// <summary>The right-click detail of a card (battle-visual-v1 §7.4): name, kind line, full text, terms.</summary>
    public sealed class CardDetail
    {
        public string Name = "";
        /// <summary>"攻撃 ・ 敵 1 体 ・ 間合い 0〜1", or "防御 ・ 自分".</summary>
        public string KindLine = "";
        /// <summary>The full text, one sentence after another.</summary>
        public string Body = "";
        public List<TermDefinition> Terms = new List<TermDefinition>();
    }

    /// <summary>
    /// Which family a status chip belongs to (battle-visual-v1 §7.3). The View draws the corner from it:
    /// a square chip for the words put on the opponent, a round one for the words put on oneself, the
    /// boss colour's double frame for a boss's word. Lasting is a stance's family: its panel text is the
    /// stance frame's (§4.6, #605), and no chip of it stands in the status row.
    /// </summary>
    public enum ChipKind
    {
        OnFoe,
        OnSelf,
        Lasting,
        Boss,
    }

    public sealed class StatusChip
    {
        public string Label;
        /// <summary>The stacks; for a stance's <see cref="ChipKind.Lasting"/> text the times it is held (1 prints no "×1").</summary>
        public int Stacks;
        public ChipKind Kind = ChipKind.OnFoe;
        /// <summary>§7.3 説明パネルの見出し: "鈍足 2", "岩の構え ×2".</summary>
        public string Title = "";
        /// <summary>§7.3: the family on the panel's right, "相手に付ける系" / "自分に付ける系" / "永続" / "ボス専用".</summary>
        public string Group = "";
        /// <summary>§7.3 効き方, written from the status table's values.</summary>
        public string Effect = "";
        /// <summary>§7.3 減り方.</summary>
        public string Decay = "";
    }

    public sealed class UnitFrame
    {
        public int Hp;
        public int HpMax;
        public int Guard;
        public bool ShowStamina;
        public int Stamina;
        public int StaminaMax;
        /// <summary>
        /// battle-visual-v1 §4.7 次のターンに回復する分 (#455): the stamina that comes back at the next turn
        /// start if the turn ended now (the core's estimate, already capped at the maximum). The stamina
        /// tag draws that many dashed dots after the ones held. 0 draws none.
        /// </summary>
        public int NextRecovery;
        /// <summary>
        /// battle-visual-v1 §4.5 構えの盾 (#455), an enemy's only: whether 構え is expected to give it
        /// Guard at the end of its phase, read off the stamina it holds now against the rule's
        /// threshold (残り 3 以上). A solid shield when set, a dashed one when not. It is an estimate:
        /// 構え is judged after the enemy acts.
        /// </summary>
        public bool ReserveLikely;
        /// <summary>
        /// battle-visual-v1 §4.5 崩し中 (#1081), an enemy's only: the mark and its panel text while its stamina meets the 崩し後
        /// condition (battle_core_v4 §2.3), null while it does not. Not one of <see cref="Statuses"/>: the core puts no such status.
        /// </summary>
        public StatusChip Broken;
        /// <summary>battle-visual-v1 §4.5 (#455): an elite's number panel has a phosphor frame.</summary>
        public bool Elite;
        /// <summary>The unit carries the gap tag (the player). With a floor the floor's one number says it instead.</summary>
        public bool HasRange;
        /// <summary>The gap N on the tag at the unit's feet ("2"). Required when <see cref="HasRange"/>.</summary>
        public string RangeGlyph = "";
        public List<StatusChip> Statuses = new List<StatusChip>();
        /// <summary>command_battle_v1 §5.2.3: the next attack is strengthened, which lights the hero from behind, in this tone.</summary>
        public bool Strengthened;
        public StrengthTone Tone;
        /// <summary>
        /// Whose art the figure wears (#288): the enemy's id, as the art folder is named
        /// (<see cref="CharacterArt"/>). Empty, or an id with no art, keeps the placeholder silhouette.
        /// </summary>
        public string ArtId = "";
        /// <summary>The unit has fallen and its figure is gone (battle_ui_ux_v2 §2.2 の 6). Set from the Defeat beat on.</summary>
        public bool Down;
        /// <summary>
        /// battle-visual-v1 §4.6 / battle_core_v4 §4 v4.4 (#455): the stances the unit holds, in the
        /// order its list shows them (<see cref="StanceList.Rows"/>: the newest last, a repeat counted
        /// on one row). Drawn at the unit's edge when <see cref="DepictionFrame.StanceListsShown"/>.
        /// </summary>
        public List<StanceRow> Stances = new List<StanceRow>();
    }

    /// <summary>One stance on a side's list (#455): its name and how many times it is held (1 prints no "×1").</summary>
    public sealed class StanceRow
    {
        public string Name = "";
        public int Count = 1;
        /// <summary>
        /// battle-visual-v1 §4.6 / §7.3 永続の状態 (#605): the hover panel's 効き方, the stance's effect
        /// and that it works as many times as it is held. The bridge writes it; the frame only prints it.
        /// </summary>
        public string Effect = "";
        /// <summary>§7.3 減り方 of a stance: "減らない（永続）".</summary>
        public string Decay = "";
    }

    public sealed class OmenFrame
    {
        public bool Visible;
        /// <summary>The icon of the omen's kind (#349). None draws no icon.</summary>
        public OmenIcon Icon = OmenIcon.None;
        /// <summary>The kind as a word: "攻撃", "防御", "移動", "構え", "技", "休み".</summary>
        public string KindLabel = "";
        /// <summary>
        /// The reach the omen aims at ("1〜2"), kept until the floor shows the aimed cells (#242).
        /// The fixed script (TurnSliceScript), written for v4.2, still writes the side glyph. Empty when none.
        /// </summary>
        public string SideGlyph = "";
        /// <summary>The number beside the icon: attack (the core preview) and guard only (#349). Empty for any other kind.</summary>
        public string ValueText = "";
        /// <summary>
        /// battle-visual-v1 §4.4 当たり外れの印 (#242): whether the omen reaches the player where they
        /// stand now. The core's OmenPreview.Lands when the bridge holds one for this omen that is not
        /// a rest; otherwise the aimed cells against the player's near edge. None for an omen that aims
        /// at nobody, and for the v4.2 sources, which keep <see cref="SideGlyph"/> in its place.
        /// </summary>
        public OmenHit Hit = OmenHit.None;

        /// <summary>
        /// battle-visual-v1 §4.4 状態付与 (#455): for a <see cref="OmenIcon.Seal"/> omen, the statuses it
        /// puts on the player, at most two, drawn at 28 px where the number would stand. Empty for any
        /// other omen, and below 開示度 2 (<see cref="OmenDisclosure"/>).
        /// </summary>
        public List<OmenStatus> Statuses = new List<OmenStatus>();

        /// <summary>battle-visual-v1 §4.4 (2026-12-29): the head of the panel a hover opens, the action's name; the kind word below 開示度 2.</summary>
        public string DetailTitle = "";
        /// <summary>That panel's lines, one for each thing the action does; below 開示度 2 the single <see cref="OmenDisclosure.UnknownLine"/>.</summary>
        public List<string> DetailLines = new List<string>();

        /// <summary>
        /// battle-visual-v1 §4.4 / battle_ui_ux_v2 §7 (#455): how far the journal has read this enemy,
        /// 0〜2. The writer has already blanked what the level does not show (<see cref="OmenDisclosure"/>),
        /// so the View draws the frame as it is. Every source writes <see cref="OmenDisclosure.Full"/>
        /// until the journal hands a level to the battle.
        /// </summary>
        public int Disclosure = OmenDisclosure.Full;

        /// <summary>The core's id of the action the omen shows, so the screen can tell an omen read further from the next one.</summary>
        public string ActionId = "";

        /// <summary>
        /// #50, §17.6 F11: the 予定 of an elite or a boss — the second action it plans, shown beside the
        /// omen. It is not a commitment (the tree is read again after the first action). It stays up
        /// after the first omen is spent, until the second action acts. Independent of
        /// <see cref="Visible"/>.
        /// </summary>
        public bool PlanVisible;
        /// <summary>The icon of the plan's kind (#349), as <see cref="Icon"/> picks it.</summary>
        public OmenIcon PlanIcon = OmenIcon.None;
        /// <summary>The plan's kind: "攻撃", "防御", "休み"...</summary>
        public string PlanKindLabel = "";
        /// <summary>
        /// The plan's number, attack and guard only (#349): the face alone, no trait, stance or wall,
        /// since the plan is not a commitment. Empty for any other kind.
        /// </summary>
        public string PlanValueText = "";
        /// <summary>§4.4: the plan's statuses as <see cref="Statuses"/> writes them, drawn at 20 px.</summary>
        public List<OmenStatus> PlanStatuses = new List<OmenStatus>();
        public string PlanDetailTitle = "";
        public List<string> PlanDetailLines = new List<string>();
        /// <summary>
        /// The cells the plan aims at, as <see cref="SideGlyph"/> writes them. Empty when none. The plan
        /// badge does not draw it (battle-visual-v1 4.4 gives the plan no reach); it stays in the
        /// script for the floor cells of #242.
        /// </summary>
        public string PlanSideGlyph = "";
        /// <summary>True on the frames after a 予定変更, so the badge can mark the plan as changed.</summary>
        public bool PlanChanged;

        /// <summary>The tag on the plan badge: 予定, or 予定変更 once the plan was replaced (#50).</summary>
        public string PlanTag => PlanChanged ? DepictionText.PlanChangedTag : DepictionText.PlanTag;
    }

    public sealed class CornerFrame
    {
        public int Turn;
        public int Floor;
        public int ChainIndex;
        public int ChainTotal;
        public int MiasmaPercent;
    }

    /// <summary>How the battle stands: still going, or over one way or the other (the one card, #77).</summary>
    public enum BattleOutcome
    {
        Ongoing,
        Won,
        Lost,
    }

    /// <summary>One settled screen. The View can rebuild everything it shows from a frame alone.</summary>
    public sealed class DepictionFrame
    {
        /// <summary>Won or Lost once the battle is over; the View shows the one card for it.</summary>
        public BattleOutcome Outcome = BattleOutcome.Ongoing;
        public CornerFrame Corner = new CornerFrame();
        public UnitFrame Player = new UnitFrame();
        public UnitFrame Enemy = new UnitFrame();
        public OmenFrame Omen = new OmenFrame();
        public List<CardFace> Hand = new List<CardFace>();
        /// <summary>Shield hint beside the end-turn button ("+3"); empty when the stance would not trigger.</summary>
        public string StanceHint = "";
        /// <summary>
        /// battle-visual-v1 §4.7 (#242): the stamina 構え needs left at the turn end; the stamina tag
        /// puts its divider after that many dots. 0 draws no divider.
        /// </summary>
        public int StanceDivider;
        /// <summary>battle-visual-v1 §4.2 (#242): the floor. <see cref="FloorFrame.Cells"/> 0 draws none (the v4.2 sources).</summary>
        public FloorFrame Floor = new FloorFrame();
        /// <summary>battle-visual-v1 §4.7 (#455): the draw, discard and exile piles. <see cref="PileFrame.Shown"/> false draws none.</summary>
        public PileFrame Piles = new PileFrame();
        /// <summary>
        /// battle-visual-v1 §4.6 (#455): the source keeps the stance lists (<see cref="UnitFrame.Stances"/>),
        /// so each side's edge shows its list, or the dashed empty frame. False draws neither (the v4.2
        /// sources and the filming script).
        /// </summary>
        public bool StanceListsShown;
        /// <summary>battle-visual-v1 §4.9 (#455): the attributes played this turn. <see cref="PlayedFrame.Shown"/> false draws no frames.</summary>
        public PlayedFrame Played = new PlayedFrame();
        /// <summary>
        /// battle-visual-v1 §5.5 (#455): the enemy's turn — from the player's turn end until the next
        /// turn start. The screen sinks below y 790 and the end-turn plate dims while it holds. The
        /// v4.2 sources leave it false.
        /// </summary>
        public bool EnemyTurn;
        /// <summary>
        /// battle_ui_ux_v2 §2.2 / battle-visual-v1 §4.2 (#589): every enemy of the battle, in the core's
        /// order (the first acts first). The first is <see cref="Enemy"/>, <see cref="Omen"/> and the
        /// floor's enemy cells and aimed cells, the same objects, so a View that reads only those still
        /// shows it. Empty from a source that keeps one enemy (the filming script): the single-enemy
        /// fields stand alone.
        ///
        /// Once the first has fallen, or another stands ahead of it in the line (§7.1), those single-enemy
        /// fields and the player's range follow the first enemy standing in the line (the lowest cell; once
        /// none stands, the one that fell last), so a one-enemy View keeps showing an enemy to fight
        /// (depiction-multi-enemy.md). Enemies[k] is enemy k for the whole battle; a fallen one stays,
        /// with <see cref="UnitFrame.Down"/> set.
        /// </summary>
        public List<EnemyFrame> Enemies = new List<EnemyFrame>();
    }

    /// <summary>
    /// One enemy's share of the screen when the battle has several (#589): its number panel and stance
    /// list (<see cref="Unit"/>), its omen badge, where it stands, the cells its shown omen aims at, and
    /// the stripes that tell its cells from the others'.
    /// </summary>
    public sealed class EnemyFrame
    {
        public UnitFrame Unit = new UnitFrame();
        public OmenFrame Omen = new OmenFrame();
        /// <summary>Its lowest cell and how many cells it takes (2 for a large elite), as the floor draws them.</summary>
        public int Cell;
        public int Size = 1;
        /// <summary>
        /// battle_core_v4 §7.2: its own N to the player (the empty cells between them), the number the
        /// floor shows while a held card frames this enemy. −1 once it has fallen in the core (also while
        /// its fall is still to play: the core has taken its cells). Depiction-multi-enemy.md.
        /// </summary>
        public int Gap = -1;
        /// <summary>The cells its shown omen reaches, as <see cref="FloorFrame.AimCells"/> holds them for the first enemy.</summary>
        public List<int> AimCells = new List<int>();
        /// <summary>Of <see cref="AimCells"/>, the ones that meet the boundary its action reads (<see cref="FloorFrame.DenseCells"/>).</summary>
        public List<int> DenseCells = new List<int>();
        /// <summary>The cells it would stand on after the move its shown omen makes (<see cref="FloorFrame.MoveCells"/>).</summary>
        public List<int> MoveCells = new List<int>();
        /// <summary>
        /// battle_ui_ux_v2 §1.4 / battle-visual-v1 §4.2: the direction of its red stripes on the floor —
        /// 0 is 45° (the first enemy), 1 is −45° (the second), 2 is upright (the third). The View's
        /// stripe art takes the same numbers.
        /// </summary>
        public int StripeDirection;
        /// <summary>
        /// battle-visual-v1 §4.4 / §4.5 / §4.6: the swatch of <see cref="StripeDirection"/> beside its omen,
        /// on its HP row and on its stance frame. Only a battle of two or more enemies draws it; one enemy
        /// needs nothing to tell its cells apart.
        /// </summary>
        public bool Swatch;

        /// <summary>roster §2.4 灰弩の竜兵: it has shot and not loaded again yet, so its weapon is drawn empty.</summary>
        public bool Unloaded;

        /// <summary>battle_ui_ux_v2 §1.4: the stripe direction of the enemy at <paramref name="index"/> (0, 1, 2; a fourth and on repeat upright).</summary>
        public static int DirectionOf(int index) => index <= 0 ? 0 : index >= 2 ? 2 : 1;

        /// <summary>
        /// battle-visual-v1 §3.2 斜線: the angle in degrees of stripe direction <paramref name="direction"/>
        /// (<see cref="StripeDirection"/>) — 45, −45, 90 — so two or three enemies' aims are told apart by
        /// direction alone and cross where they overlap. 45 for one outside 0..2.
        /// </summary>
        public static int AngleOf(int direction) => direction == 1 ? -45 : direction == 2 ? 90 : 45;
    }

    /// <summary>
    /// The three piles at the bottom left (battle-visual-v1 §4.7, #455): how many cards each holds.
    /// The View stacks that many sheets' worth of thickness (PileLayout) and writes no number
    /// (battle_ui_ux_v2 §1.1 B9: 束は厚みだけ).
    /// </summary>
    public sealed class PileFrame
    {
        /// <summary>Whether the source keeps piles at all. The fixed filming script does not.</summary>
        public bool Shown;
        public int Draw;
        public int Discard;
        public int Exile;

        /// <summary>
        /// battle_ui_ux_v2 §1.1 C4 / §3.13 (#455): what each pile holds, for the list a click on the pile
        /// opens. One row per kind of card, never in draw order (the order of the draw pile stays
        /// hidden). Empty when the source keeps no lists.
        /// </summary>
        public List<PileCard> DrawCards = new List<PileCard>();
        public List<PileCard> DiscardCards = new List<PileCard>();
        public List<PileCard> ExileCards = new List<PileCard>();

        /// <summary>The rows of <paramref name="pile"/>'s list.</summary>
        public List<PileCard> CardsOf(PileKind pile)
        {
            switch (pile)
            {
                case PileKind.Draw: return DrawCards;
                case PileKind.Discard: return DiscardCards;
                case PileKind.Exile: return ExileCards;
                default: throw new ArgumentOutOfRangeException(nameof(pile), pile, null);
            }
        }
    }

    /// <summary>
    /// One row of a pile's list (battle_ui_ux_v2 §1.1 C4 同種の残り「突き 2 / 3」): a kind of card, how
    /// many of it the pile holds, and how many the battle's deck holds in all.
    /// </summary>
    public sealed class PileCard
    {
        public string Name = "";
        public int InPile;
        public int InDeck;

        private Func<CardFace> _face;

        /// <summary>How to write the card's face. A call and not the face: a frame whose list nobody opens writes none.</summary>
        public PileCard WithFace(Func<CardFace> face)
        {
            _face = face;
            return this;
        }

        /// <summary>The card's face with nothing at stake, or null when the source keeps none.</summary>
        public CardFace Face() => _face?.Invoke();

        /// <summary>What stands under the card's face in the list: "2 枚", or "2 枚（全 3 枚）" while others of its kind are elsewhere.</summary>
        public string CountText => InPile + " 枚" + (InDeck > InPile ? "（全 " + InDeck + " 枚）" : "");

        /// <summary>"突き 2 / 3".</summary>
        public string RowText => Name + " " + InPile + " / " + InDeck;
    }

    /// <summary>
    /// The attributes played this turn (battle-visual-v1 §4.9 / battle_ui_ux_v2 §1.1 B6, #455): how many
    /// cards of each, and which attribute the last one counted as. The core folds a card into one
    /// attribute (battle_core_v4 §2.1); a card of movement only counts as none.
    /// </summary>
    public sealed class PlayedFrame
    {
        /// <summary>Whether the source keeps this tally. The v4.2 sources do not, and draw no frames.</summary>
        public bool Shown;
        public int Attack;
        public int Guard;
        public int Skill;
        public int Stance;
        /// <summary>B6 直前のカードに下線: the attribute of the card played last this turn, or null.</summary>
        public CardKind? Last;
        /// <summary>
        /// battle_ui_ux_v2 §1.1 B6 / §3.6 (f) (#455): the power a 追撃 adds to the player's next attack face
        /// this turn, as the core holds it (CombatantState.FollowUp). The row shows "+5" at its left end
        /// while it is above 0; the core clears it when the next attack face spends it or the turn ends.
        /// </summary>
        public int FollowUp;

        public int CountOf(CardKind kind)
        {
            switch (kind)
            {
                case CardKind.Attack: return Attack;
                case CardKind.Guard: return Guard;
                case CardKind.Skill: return Skill;
                case CardKind.Stance: return Stance;
                default: return 0;
            }
        }

        /// <summary>Counts one more card of <paramref name="kind"/> and makes it the last one.</summary>
        public void Add(CardKind kind)
        {
            switch (kind)
            {
                case CardKind.Attack: Attack++; break;
                case CardKind.Guard: Guard++; break;
                case CardKind.Skill: Skill++; break;
                case CardKind.Stance: Stance++; break;
                default: return;
            }
            Last = kind;
        }
    }

    /// <summary>
    /// The line of floor cells under the figures (battle-visual-v1 §4.2, #242). Cells count from 1 at
    /// the player's end, as BattleCore does. Every cell here is the core's; the View only draws them.
    /// </summary>
    public sealed class FloorFrame
    {
        /// <summary>How many cells the line has (5〜8). 0: the source draws no floor.</summary>
        public int Cells;
        /// <summary>The player's lowest cell and how many cells it takes.</summary>
        public int PlayerCell;
        public int PlayerSize = 1;
        /// <summary>The enemy's lowest cell and how many cells it takes (2 for a large elite).</summary>
        public int EnemyCell;
        public int EnemySize = 1;
        /// <summary>N: the empty cells between the player and the enemy. The one number on the floor.</summary>
        public int Gap;
        /// <summary>The cells the shown omen reaches (赤の斜線). Empty when it aims at nobody or is hidden.</summary>
        public List<int> AimCells = new List<int>();
        /// <summary>
        /// battle-visual-v1 §4.2 境目を満たすマス (#455): of <see cref="AimCells"/>, the ones whose gap meets
        /// the boundary the omen's action reads (間合い n 以上 / n 以下). Their stripes are drawn 6 px
        /// apart instead of 11. Empty when the action reads no boundary or the omen is hidden.
        /// </summary>
        public List<int> DenseCells = new List<int>();
        /// <summary>
        /// battle_ui_ux_v2 §5.8 / battle-visual-v1 §4.2 敵が動く予兆の移る先 (#455): the cells the enemy
        /// would stand on after the move its shown omen makes (菫の破線の枠, no stripes). Empty when the
        /// omen does not move it, or is hidden.
        /// </summary>
        public List<int> MoveCells = new List<int>();
    }

    /// <summary>
    /// battle_ui_ux_v2 §5.3 の系統, as far as the slice plays them: the shape a blow draws and the way
    /// an enemy moves into it. The writer of the script picks it (<see cref="StrikeSystems.Of"/>); the
    /// View only draws what it is told.
    /// </summary>
    public enum StrikeSystem
    {
        /// <summary>斬: a diagonal arc across the target. The default.</summary>
        Slash,

        /// <summary>突: one straight line into the target.</summary>
        Thrust,

        /// <summary>払: a wide horizontal band.</summary>
        Sweep,

        /// <summary>打: a ripple where it lands. Pushes and pulls play as this.</summary>
        Strike,

        /// <summary>盾: no blow; the figure raises its guard.</summary>
        Shield,

        /// <summary>A move without a blow: the figure steps.</summary>
        Step,
    }

    /// <summary>
    /// §5.3: the blow's shape and the enemy's move from the technique's name and faces. The words and
    /// their priority (突 → 打 → 払 → 斬) are the grammar's (<see cref="EffectGrammar.BlowOf"/>).
    /// </summary>
    public static class StrikeSystems
    {
        public static StrikeSystem Of(string name, bool attacks, bool guards, bool moves, bool pushes)
        {
            // A push or pull is what the action is for, even when its name holds 突 or 払, so it plays as 打.
            if (attacks) return EffectGrammar.ToStrike(EffectGrammar.BlowOf(name, pushes));
            if (moves) return StrikeSystem.Step;
            return guards ? StrikeSystem.Shield : StrikeSystem.Step;
        }
    }

    public enum DepictionEventKind
    {
        TurnStart,
        PlayCard,
        TurnEnd,
        EnemyAction,
        NextOmen,
        /// <summary>A unit falls (#288): the beat of its own that plays the 800 ms fall, after the blow's event.</summary>
        Defeat,
        /// <summary>
        /// JS extension (js: CoreBattleSource.js:58 FreeStepKind): 俊敏's free cell (battle_core_v4 §5 #48,
        /// battle_ui_ux_v2 §3.8 / §5.7 順 10), the screen event CoreBattleSource.TakeFreeStep returns. None of
        /// the kinds above fits (PlayCard waits for a card's release, TurnStart for its banner); with this
        /// one EffectPlan lists only the cues' own steps (the walk and the gap's recount, or a MoveBlocked
        /// line). Appended last so every value above keeps its number.
        /// </summary>
        FreeStep,
        /// <summary>
        /// A parasite comes out of its fallen host (battle_core_v4 §7.5): the beat after the host's Defeat and
        /// before the parasite's own next omen. It has no cues; the frame after it shows the parasite standing
        /// where the host stood, under its own <see cref="UnitFrame.ArtId"/>. A motion for it hangs here.
        /// </summary>
        Emerge,

        /// <summary>A consumable used in the player's turn (battle_core_v4 §9.2). Like <see cref="FreeStep"/> it lists only its cues' own steps.</summary>
        ItemUse,

        /// <summary>A chain of techniques goes off by itself (command_battle_v1 §4), after the technique that completed it. It waits for no release.</summary>
        Chain,
    }

    public enum CueKind
    {
        GuardReset,
        StaminaChange,
        DrawHand,
        OmenShow,
        TraitFire,
        Slash,
        GuardGain,
        RangeSwitch,
        StanceCue,
        DiscardHand,
        EnemyWindup,
        SideBonusMiss,
        GuardBlock,
        Hit,
        /// <summary>
        /// A status word gained or lost stacks (battle_core_v4 §5). Added for the core-driven turn
        /// (issue #73); how it plays is issue #77's, and until then the chips simply settle with the frame.
        /// </summary>
        StatusChange,
        /// <summary>
        /// HP moved without a blow (#188): 出血 / 再生 at turn start, a heal face, a 見切り return.
        /// <see cref="Cue.Amount"/> is signed (−4, +6), <see cref="Cue.HpAfter"/> settled and
        /// <see cref="Cue.Text"/> names the cause ("出血"). Unlike <see cref="Hit"/> it spends no omen.
        /// </summary>
        HpChange,
        /// <summary>
        /// The target falls (#288, battle_ui_ux_v2 §2.2 の 6): it tilts, sinks, darkens and is gone, and its
        /// cell is empty. The frame after it carries <see cref="UnitFrame.Down"/>.
        /// </summary>
        Defeat,
    }

    /// <summary>The number of the same event a fired effect is part of.</summary>
    public enum FiredNumber
    {
        /// <summary>It adds to no number of this event (a draw, a stamina point, the next attack's power).</summary>
        None,
        Hp,
        Guard,
    }

    /// <summary>
    /// #1040: a conditional effect that fired, in <see cref="Cue.Text"/>'s words ("威力 +5") and here as what the
    /// number it adds to carries beside it.
    /// </summary>
    public sealed class FiredEffect
    {
        public FiredNumber Number;
        /// <summary>The label beside that number ("+5"). Empty when <see cref="Number"/> is None.</summary>
        public string Side = "";
    }

    /// <summary>
    /// One beat inside an event. Values are settled results, never inputs to a formula:
    /// the View shows <see cref="Amount"/> and then sets the gauges to the *After values.
    /// </summary>
    public sealed class Cue
    {
        public const int Unchanged = -1;

        public CueKind Kind;
        public UnitSide Target;
        /// <summary>Slash only: who attacks. Required there, so the View never guesses it from the target.</summary>
        public UnitSide? Source;
        public int Amount;
        public string Text = "";
        /// <summary>
        /// Slash and Hit only (battle_ui_ux_v2 §5.0 脇ラベル, #455): what rode on the blow, written by the
        /// script — what a conditional effect added ("+5"), then the status that multiplied it
        /// ("×1.5 脆化"). Empty when nothing did. The View prints it beside the number and adds nothing.
        /// </summary>
        public string SideLabel = "";
        /// <summary>
        /// TraitFire only (#1040): the conditional effect that fired. Null on the other lines of that kind (a stance
        /// set, stopped or resumed, a move that was stopped), so the View tells them apart without reading the words.
        /// </summary>
        public FiredEffect Fired;
        /// <summary>Strength of the effect, 1..4, decided by whoever writes the script (for now always <see cref="EffectStrength.Uniform"/>, §5.3 / #30).</summary>
        public int Intensity = 1;
        public int HpAfter = Unchanged;
        public int GuardAfter = Unchanged;
        public int StaminaAfter = Unchanged;
        /// <summary>StaminaChange only: how many pips the unit has, so the View never looks outside the cue.</summary>
        public int StaminaMax = Unchanged;
        /// <summary>RangeSwitch only: the gap N after the move, as the tag prints it ("2").</summary>
        public string RangeGlyphAfter = "";
        /// <summary>StatusChange only: the stacks left of the word named in <see cref="Text"/> (0 = gone).</summary>
        public int StacksAfter = Unchanged;
        /// <summary>
        /// DrawHand only (battle_ui_ux_v2 §3.14 山札切れ, #455): the draw pile ran out while this cue's
        /// cards were drawn and the core made it again from the discard pile (DeckReshuffled) after this
        /// many of them. <see cref="Unchanged"/> when the pile was not made again.
        /// </summary>
        public int RebuildAfter = Unchanged;
        /// <summary>Slash and EnemyWindup: the shape of the blow and of the enemy's move (§5.3).</summary>
        public StrikeSystem System = StrikeSystem.Slash;
        /// <summary>
        /// §5.3 (#57): the system this beat draws, written by the script from the card or action that
        /// plays it: the blow's on a Slash, 盾 on a guard gained, 型 on a stance set, 気 on a status put
        /// on, 息 on a heal, a draw or a stamina point. Null: the beat draws no shape of the grammar
        /// (a turn start's tick, the reserve's Guard). The View draws <see cref="EffectGrammar.LookId"/>.
        /// </summary>
        public FxSystem? Fx;
        /// <summary>
        /// Slash only (§5.9 順 1, J2): a trait of the card or action fired, so the View layers a short
        /// cue on the blow. It never changes <see cref="Intensity"/>.
        /// </summary>
        public bool TraitAccent;
        /// <summary>RangeSwitch only: the other side moved the player (a push or a pull), not the player itself.</summary>
        public bool Pushed;
        /// <summary>
        /// RangeSwitch only (battle-visual-v1 §4.2, #242): the lowest cell of the player and of the enemy
        /// after the move, and N after it, for a source that draws the floor. 0 when it draws none.
        /// </summary>
        public int PlayerCellAfter;
        public int EnemyCellAfter;
        public int GapAfter;
        /// <summary>
        /// RangeSwitch on the floor only (battle_ui_ux_v2 §5.7 順 1, #586): how many cells the side that
        /// moved went, so the walk takes 160 ms a cell. 0 when the source draws no floor.
        /// </summary>
        public int CellsMoved;
        /// <summary>
        /// #589: which enemy (its index in <see cref="DepictionFrame.Enemies"/>) is on the enemy end of the
        /// beat — the enemy that acts, or the one a card struck. 0 in a one-enemy battle and for a beat
        /// about the player alone.
        /// </summary>
        public int Unit;
        /// <summary>
        /// RangeSwitch only, when an enemy moved (by itself or pushed; depiction-multi-enemy.md): that
        /// enemy's (<see cref="Unit"/>) lowest cell and its N after the move. 0 when the player moved.
        /// <see cref="EnemyCellAfter"/> / <see cref="GapAfter"/> describe the enemy <see cref="DepictionFrame.Enemy"/> does.
        /// </summary>
        public int UnitCellAfter;
        public int UnitGapAfter;
        /// <summary>
        /// A technique's Slash only: what each of its cuts left on this enemy, in order, when there is more than one. The cue's own
        /// values, and the GuardBlock and Hit cues after it, are their sum.
        /// </summary>
        public List<CutLanding> Cuts;
        /// <summary>A technique's Slash only: the 明水流 drops on the enemy burst. No one swings, so the player makes no motion.</summary>
        public bool Burst;
    }

    /// <summary>One cut of several: the HP it took and what the enemy has left.</summary>
    public readonly struct CutLanding
    {
        public readonly int Damage, HpAfter, GuardAfter;
        public readonly bool Blocked;

        public CutLanding(int damage, int hpAfter, int guardAfter, bool blocked)
        {
            Damage = damage;
            HpAfter = hpAfter;
            GuardAfter = guardAfter;
            Blocked = blocked;
        }
    }

    public sealed class DepictionEvent
    {
        public int Order;
        public DepictionEventKind Kind;
        public string Title = "";
        /// <summary>PlayCard only: the card the script expects and where it must be released.</summary>
        public string CardId = "";
        public CardAim Aim;
        /// <summary>PlayCard only: the single predicted value shown on the receiver while dragging.</summary>
        public string PreviewText = "";
        /// <summary>
        /// PlayCard only (battle-visual-v1 §4.7 / battle_ui_ux_v2 §5.11 順 4, #455): the pile the played
        /// card goes to, as the core put it — the exile pile for a stance card (CardExiled), the discard
        /// pile for any other. Its ghost flies there.
        /// </summary>
        public PileKind PlayedTo = PileKind.Discard;
        /// <summary>
        /// PlayCard and the enemy's action (#57): the systems of the card or action, in the order its
        /// faces resolve (§5.4). Empty for any other event, and for a movement-only card.
        /// </summary>
        public List<FxSystem> Systems = new List<FxSystem>();
        public List<Cue> Cues = new List<Cue>();
        /// <summary>The settled screen once every cue has played.</summary>
        public DepictionFrame After;
        /// <summary>
        /// JS extension (depiction-multi-enemy.md, js: DepictionTypes.js:981): which enemy the event is about —
        /// the one whose phase an EnemyAction beat belongs to, whose next omen a NextOmen shows, who falls in
        /// a Defeat, and the one a PlayCard aimed at one enemy was played on. −1 for a turn start, a turn
        /// end, a free step and a card aimed at nobody or at every enemy in reach.
        /// </summary>
        public int Unit = -1;
        /// <summary>EnemyAction only (roster §2.14 はじけ種): the enemy blows itself up with this action. Its Defeat event follows, unless the player fell to it.</summary>
        public bool SelfDestruct;
        /// <summary>EnemyAction only (roster §2.14): the enemy swells; its next action is the blast.</summary>
        public bool Fuse;
        /// <summary>EnemyAction only: the id of the action (roster §2), for a body that moves differently for each (灰弩の竜兵: bolt, backstep, kick_off, load, brace). "" for a rest.</summary>
        public string ActionId = "";
        /// <summary>A PlayCard of the command battle: no card leaves a hand, so the beat starts with what the technique does.</summary>
        public bool Technique;

        /// <summary>Chain only: the chain's id, its tier (1 派生技 〜 4 神技), and whether the player sees it for the first time.</summary>
        public string ChainId = "";
        public int ChainTier;
        public bool ChainFound;
        /// <summary>The techniques that set it off, by name.</summary>
        public string ChainParts = "";

        public bool WaitsForDrag => Kind == DepictionEventKind.PlayCard;
    }

    public sealed class DepictionScript
    {
        public DepictionFrame Opening;
        public List<DepictionEvent> Events = new List<DepictionEvent>();
    }

    public enum PlayVerdict
    {
        Accepted,
        /// <summary>Nothing waits for the player: an event is still playing.</summary>
        NotWaiting,
        /// <summary>The card is no longer in the hand.</summary>
        NotInHand,
        /// <summary>The card costs more stamina than is left.</summary>
        NotEnoughStamina,
        /// <summary>The card only works from the other range side.</summary>
        OutOfRange,
        /// <summary>Released somewhere this card cannot be released.</summary>
        WrongZone,
        /// <summary>
        /// Fixed-script playback only: the script writes one order and this is not its next card.
        /// A played battle never answers this — there the hand is free (issue #36).
        /// </summary>
        OffScript,
        /// <summary>
        /// The player is bound (呪縛, enemy_roster_v4 §4.1) and the card is one of movement only (#335).
        /// Only the core-driven source answers this; the View treats it as any other refusal.
        /// </summary>
        Bound,
        /// <summary>command_battle_v1 §3: the technique was the last one used this turn.</summary>
        JustUsed,
    }

    /// <summary>Zones and strings the screen shows as given. Shared by every source.</summary>
    public static class DepictionText
    {
        public static DropZone RequiredZone(CardAim aim)
        {
            return aim == CardAim.Single ? DropZone.Receiver : DropZone.AboveThrowLine;
        }

        /// <summary>The turn banners and the one card at the end (battle_ui_ux_v2 §5.1 順 1 / §5.13 順 5, #77).</summary>
        public const string YourTurn = "あなたの番";
        public const string EnemyTurn = "敵の番";
        public const string Won = "勝ち";
        public const string Lost = "負け";

        /// <summary>The muted label on a figure the other side pushed (battle_ui_ux_v2 §5.7 順 6).</summary>
        public const string Pushed = "押し出し";

        /// <summary>The tag on the plan badge (battle-visual-v1 4.4) and its form after a plan change (#50).</summary>
        public const string PlanTag = "予定";
        public const string PlanChangedTag = "予定変更";

        /// <summary>The guide line while the player waits: with a card to play, and with none (battle_ui_ux_v2 §3.5).</summary>
        public const string IdleGuide = "出したい札を離してください。手が済んだら「ターン終了」";
        public const string NothingPlayableGuide = "出せる札がありません。「ターン終了」を押してください";

        /// <summary>
        /// The guide line the trial's battle prints: the source's line less <see cref="IdleGuide"/>. Koudai-san dropped the
        /// everyday line on 2026-11-28 (#1079); the line that says no card can be played stays, as do the trial's own lines.
        /// </summary>
        public static string TrialGuide(string guide)
        {
            return guide == null || guide == IdleGuide ? "" : guide;
        }

        public static string OutcomeText(BattleOutcome outcome)
        {
            return outcome == BattleOutcome.Won ? Won : outcome == BattleOutcome.Lost ? Lost : "";
        }

        public static string ZoneName(CardAim aim)
        {
            return aim == CardAim.Single ? "敵の受け皿の上" : "投げ上げ線より上";
        }

        /// <summary>Why a card released in the wrong zone went back to the hand. Every source says it the same way.</summary>
        public static string WrongZoneText(CardFace face)
        {
            return "「" + face.Name + "」は" + ZoneName(face.Aim) + "で離すと出せます";
        }

        public static CardFace Find(List<CardFace> hand, string cardId)
        {
            foreach (CardFace face in hand)
            {
                if (face.Id == cardId) return face;
            }
            return null;
        }

        public static string NameOf(List<CardFace> hand, string cardId)
        {
            CardFace face = Find(hand, cardId);
            return face == null ? "" : face.Name;
        }
    }

    /// <summary>
    /// What the screen plays, and what it may refuse. Two sources answer it: the fixed script kept
    /// for filming (<see cref="DepictionRunner"/>) and the fight the player actually plays, which the
    /// bridge runs on the BattleCore rules (CoreBattleSource, #571). The View holds one of them and
    /// never asks which it is.
    /// Every line of text it shows is written here, so the View still prints rather than computes.
    ///
    /// JS extension (depiction-multi-enemy.md, js: DepictionTypes.js:1090): CoreBattleSource's Inspect,
    /// TryPlay, PreviewFor and RefusalText also take the enemy a card is released on (its index in the
    /// core's enemy list, k of DepictionFrame.Enemies[k]), and TargetFor(cardId) names the one it goes to
    /// when none is given (Depiction.Bridge's ITrialSource). This interface is unchanged.
    /// </summary>
    public interface IDepictionSource
    {
        /// <summary>The settled screen right now.</summary>
        DepictionFrame Frame { get; }

        /// <summary>True when nothing is left to play.</summary>
        bool Finished { get; }

        /// <summary>True while the screen waits for the player to release a card or end the turn.</summary>
        bool WaitingForPlayer { get; }

        /// <summary>True when the player may end the turn right now.</summary>
        bool CanEndTurn { get; }

        /// <summary>Takes the next event that runs on its own. Throws while the source waits for the player.</summary>
        DepictionEvent AdvanceAuto();

        /// <summary>Ends the turn. Throws when <see cref="CanEndTurn"/> is false.</summary>
        DepictionEvent EndTurn();

        /// <summary>Why the card cannot be released at all right now; Accepted when it can.</summary>
        PlayVerdict Inspect(string cardId);

        PlayVerdict TryPlay(string cardId, DropZone zone, out DepictionEvent played);

        /// <summary>The one predicted value shown on the receiver while the card is dragged; "" when none.</summary>
        string PreviewFor(string cardId);

        /// <summary>The card the source would drag by itself for a capture, or "" when it has no opinion.</summary>
        string SuggestedCardId { get; }

        /// <summary>The line above the hand while the source waits, or "".</summary>
        string GuideText { get; }

        /// <summary>Why a released card went back to the hand, or "" when there is nothing to say.</summary>
        string RefusalText(string cardId, PlayVerdict verdict);
    }

    /// <summary>
    /// Walks a fixed script in order, for captures and for filming a known slice. Holds no rules:
    /// it only knows which event is next, whether that event waits for a drag, and whether a
    /// released card is the one the script wrote. A player who wants a free hand fights through the
    /// bridge's CoreBattleSource instead.
    /// </summary>
    public sealed class DepictionRunner : IDepictionSource
    {
        private readonly DepictionScript _script;

        public DepictionRunner(DepictionScript script)
        {
            _script = script ?? throw new ArgumentNullException(nameof(script));
            Frame = script.Opening;
        }

        public int Index { get; private set; }
        public DepictionFrame Frame { get; private set; }
        public bool Finished => Index >= _script.Events.Count;
        public DepictionEvent Next => Finished ? null : _script.Events[Index];
        public bool WaitingForPlayer => !Finished && Next.WaitsForDrag;

        /// <summary>A fixed script ends its own turns, so the player never does.</summary>
        public bool CanEndTurn => false;

        public string SuggestedCardId => WaitingForPlayer ? Next.CardId : "";

        public string GuideText
        {
            get
            {
                if (!WaitingForPlayer) return "";
                DepictionEvent next = Next;
                return "台本の次の一手：「" + DepictionText.NameOf(Frame.Hand, next.CardId) + "」を"
                    + DepictionText.ZoneName(next.Aim) + "へ";
            }
        }

        /// <summary>Takes the next automatic event. Throws when the script is waiting for a drag.</summary>
        public DepictionEvent AdvanceAuto()
        {
            if (Finished) throw new InvalidOperationException("The script has already finished.");
            if (WaitingForPlayer) throw new InvalidOperationException("Event " + Next.Order + " waits for a drag.");
            return Take();
        }

        public DepictionEvent EndTurn()
        {
            throw new InvalidOperationException("A fixed script ends its own turn; the player cannot.");
        }

        public PlayVerdict Inspect(string cardId)
        {
            if (!WaitingForPlayer) return PlayVerdict.NotWaiting;
            return Next.CardId == cardId ? PlayVerdict.Accepted : PlayVerdict.OffScript;
        }

        public PlayVerdict TryPlay(string cardId, DropZone zone, out DepictionEvent played)
        {
            played = null;
            PlayVerdict verdict = Inspect(cardId);
            if (verdict != PlayVerdict.Accepted) return verdict;
            if (zone != DepictionText.RequiredZone(Next.Aim)) return PlayVerdict.WrongZone;
            played = Take();
            return PlayVerdict.Accepted;
        }

        public string PreviewFor(string cardId)
        {
            DepictionEvent next = Next;
            return next != null && next.CardId == cardId ? next.PreviewText : "";
        }

        public string RefusalText(string cardId, PlayVerdict verdict)
        {
            CardFace face = DepictionText.Find(Frame.Hand, cardId);
            if (face == null || Next == null) return "";
            if (verdict == PlayVerdict.OffScript)
            {
                return "「" + face.Name + "」はまだ出せません。台本の次は「"
                    + DepictionText.NameOf(Frame.Hand, Next.CardId) + "」です";
            }
            if (verdict == PlayVerdict.WrongZone)
            {
                return DepictionText.WrongZoneText(face);
            }
            return "";
        }

        private DepictionEvent Take()
        {
            DepictionEvent ev = _script.Events[Index];
            Index += 1;
            Frame = ev.After;
            return ev;
        }
    }
}
