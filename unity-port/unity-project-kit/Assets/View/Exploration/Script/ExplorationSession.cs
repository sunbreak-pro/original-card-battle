// Holds one run of the exploration screen: the core's state, the few flags the screen needs on top
// of it (the carving, the survey, the battle waiting on a combat node and who is fought there, the
// confirmations, what the top band has open), and the inputs the View forwards. Every rule is the core's: this class only chooses which ExplorationReducer call a click
// becomes, and refuses clicks the screen should not have offered.
using System;
using System.Globalization;
using System.Linq;
using DungeonContent;
using DungeonCore;

namespace Exploration
{
    /// <summary>How a run starts. The exploration screen's own stand-ins until 出立 (#104) hands a real one in.</summary>
    public sealed partial class RunStart
    {
        /// <summary>The battle core's PLAYER_MAX_HP (BattleCore.Constants). #99 hands it to every battle as the maximum.</summary>
        public const int DefaultMaxHp = 50;

        public ulong Seed { get; set; } = 1UL;

        public int MaxHp { get; set; } = DefaultMaxHp;

        public int Hp { get; set; } = DefaultMaxHp;

        public int Stamina { get; set; } = StaminaRules.BaseMaxStamina;

        /// <summary>The max stamina before the temporary changes (ExplorationState.BaseMaxStamina).</summary>
        public int BaseMaxStamina { get; set; } = StaminaRules.BaseMaxStamina;

        /// <summary>
        /// The collapse calendar the life starts on, shared by every life (seven_layers_v4.md §2). Fresh (360 days) for
        /// the first life; the game hands in what the lives before left of it. Null reads as fresh.
        /// </summary>
        public CalendarState Calendar { get; set; } = CalendarState.Fresh;

        /// <summary>
        /// The region the life goes down into after layer 2 (seven_layers_v4.md §3.1), when it is already known; null
        /// leaves the choice to the layer-two interlude (ScreenAction.ChooseRegion). Common reads as null.
        /// </summary>
        public Region? Region { get; set; }

        public RunLoadout Loadout { get; set; } = RunLoadout.Empty;

        /// <summary>Every move on the map takes stamina, and it comes back with a win, not a new node (ExplorationState.MovesTire).</summary>
        public bool MovesTire { get; set; }

        /// <summary>
        /// A won encounter grows the deck by one thing the player picks (battle_core_v4.md §3.2 「勝ったあとの二択」): a card
        /// it was won with goes up one 段, or a new card is learned. No 段 comes of itself, and a 習熟訓練 gives a whole
        /// 段. Read in trial mode only; false keeps the ticks.
        /// </summary>
        public bool PicksGrowth { get; set; }

        /// <summary>Each layer has day and night and a time limit, and the calendar's days stand still (DungeonCore.LayerClock).</summary>
        public bool DayAndNight { get; set; }

        /// <summary>The traces earlier lives left and nobody collected (#106). Empty for a first life; a save (#109) hands its own in.</summary>
        public TraceLedger Traces { get; set; } = TraceLedger.Empty;

        /// <summary>
        /// An イベント node resolves on arrival (encounters_and_rewards_v4.md §5, #718): the exploration screen turns
        /// this on. Trial mode always does, whatever this says. Off, the node only says what may happen.
        /// </summary>
        public bool ResolvesEvents { get; set; }

        /// <summary>
        /// A loadout for trying the screen: 帰り道の糸 and two 早駆けの丸薬 (tools_and_consumables_v4.md §2.4), carried
        /// items whose effect the exploration core honours.
        /// </summary>
        public static RunLoadout TrialLoadout()
        {
            var thread = ItemCatalogue.Tool("kaerimichi_no_ito");
            return new RunLoadout(
                new[] { ReliefItem.Return(thread.Id) },
                new[] { Consumable("hayagake_no_gan"), Consumable("hayagake_no_gan") });
        }

        /// <summary>
        /// A catalogue consumable (tools_and_consumables_v4.md §3) as the exploration core carries it:
        /// the effect and its amount, from the catalogue.
        /// </summary>
        public static ReliefItem Consumable(string id)
        {
            var item = ItemCatalogue.Consumable(id);
            return item.Effect switch
            {
                ItemEffect.NextStepFree => ReliefItem.Haste(item.Id),
                ItemEffect.HealHp => ReliefItem.HealHp(item.Id, item.Amount),
                ItemEffect.MaxStamina => ReliefItem.MaxStamina(item.Id, item.Amount),
                ItemEffect.RefillStamina => ReliefItem.RefillStamina(item.Id),
                ItemEffect.Teleport => ReliefItem.Teleport(item.Id),
                ItemEffect.MarkTrail => new ReliefItem(item.Id, ReliefKind.Marker, item.Amount),
                ItemEffect.Empower or ItemEffect.DauntAll or ItemEffect.Stride => new ReliefItem(item.Id, ReliefKind.Battle, item.Amount),
                _ => throw new ArgumentOutOfRangeException(nameof(id), id, $"the exploration core has no slot effect for {item.Effect}"),
            };
        }
    }

    public sealed partial class ExplorationSession
    {
        internal const int None = -1;

        private readonly RunStart _start;

        // The layers whose 情報収集 node this life has resolved (#107: a survey's 開示度 lasts the life).
        private readonly System.Collections.Generic.HashSet<int> _surveyedLayers = new System.Collections.Generic.HashSet<int>();

        /// <summary>An イベント node resolves on arrival: trial mode, or RunStart.ResolvesEvents (#718).</summary>
        /// <summary>段 come only from a pick (<see cref="RunStart.PicksGrowth"/>).</summary>
        public bool PicksGrowth => Trial && _start.PicksGrowth;

        internal bool ResolvesEvents => Trial || _start.ResolvesEvents;

        /// <summary>
        /// An event of this life happened outside trial, on this layer, answered either way (#718): the journal
        /// keeps it (LifeJournal.Follow). The trial's lineage reads <see cref="Events"/> instead.
        /// </summary>
        public event Action<int, EventKind> EventHappened;

        public ExplorationSession(RunStart start = null, IEnemyIntel intel = null)
        {
            _start = start ?? new RunStart();
            Intel = intel ?? new NoEnemyIntel();
            Traces = _start.Traces ?? TraceLedger.Empty;
            Trial = _start.Trial; // Trial extension (js: ExplorationSession.js:113), read once like the JS
            _calendar = _start.Calendar ?? CalendarState.Fresh;
            Begin(_start.Seed);
        }

        public IEnemyIntel Intel { get; }

        /// <summary>
        /// The traces left by every life of this session and the ones handed in at the start, and what the
        /// life now in the lair has done about them (#106). It outlives 「新しい生」.
        /// </summary>
        public TraceLedger Traces { get; private set; }

        /// <summary>Who says what a dying life leaves (Exploration.Bridge.Expedition). Null: a trace with no candidates.</summary>
        public ILegacySource LegacySource { get; set; }

        /// <summary>The trace this life stepped on first and has not chosen from yet, or null (#106).</summary>
        public DeathTrace PendingTrace => Traces.Pending;

        // A life leaves one trace: the death is settled once, on the state that ended it.
        private bool _traceLeft;

        // The calendar the next Begin enters layer one on: the start's, then what NewLife handed over.
        private CalendarState _calendar;

        /// <summary>The collapse calendar as this life has left it so far (seven_layers_v4.md §2).</summary>
        public CalendarState Calendar => State.Calendar;

        /// <summary>
        /// The region this life goes down into after layer 2, or null until the layer-two interlude's choice
        /// (ScreenAction.ChooseRegion). Layers 1〜2 are Region.Common either way. The choice holds for the life.
        /// </summary>
        public Region? Region { get; private set; }

        /// <summary>
        /// The layer-two interlude waits on the choice of a region (dungeon_exploration_v4.md §6.5): its card offers
        /// the three ways down instead of 「次の層へ降りる」, and Descend is refused until one is chosen.
        /// </summary>
        public bool NeedsRegion =>
            State.Phase == RunPhase.Interlude && State.Profile.Layer == Lair.SacramentLayer && Region == null;

        /// <summary>The seed this life was started from. Each layer's map is drawn from it.</summary>
        public ulong RunSeed { get; private set; }

        /// <summary>How many lives this session has started, counting the first.</summary>
        public int Life { get; private set; }

        /// <summary>
        /// The core's state. The setter is internal: the session's own calls move it, and the EditMode tests set it the
        /// way the browser trial's tests do (its JS field is plain).
        /// </summary>
        public ExplorationState State { get; internal set; }

        /// <summary>The layer-two carving has been read, so that layer shows its true name.</summary>
        public bool CarvingTaken { get; private set; }

        /// <summary>This layer's 情報収集 node has been resolved.</summary>
        public bool Surveyed { get; private set; }

        /// <summary>
        /// That layer's 情報収集 node has been resolved in this life. Unlike <see cref="Surveyed"/>, it stays
        /// true after the descent: the journal keeps what the survey taught for the rest of the life (#107).
        /// </summary>
        public bool HasSurveyed(int layer) => _surveyedLayers.Contains(layer);

        /// <summary>The combat node waiting on its battle's result, or −1.</summary>
        public int PendingBattleNode { get; private set; } = None;

        /// <summary>
        /// Who is fought on <see cref="PendingBattleNode"/> (encounters_and_rewards_v4.md §2), drawn
        /// from the layer's table as the node is reached; null while no battle waits. #99 hands it to
        /// the battle.
        /// </summary>
        public Encounter PendingEncounter { get; private set; }

        /// <summary>The node whose step waits on a confirmation because it runs the calendar out, or −1.</summary>
        public int PendingStepNode { get; private set; } = None;

        public RestChoice PendingStepChoice { get; private set; }

        public bool ConfirmingEndLife { get; private set; }

        /// <summary>A descent waits on a confirmation: the day the next layer's entry takes would run the calendar out.</summary>
        public bool ConfirmingDescend { get; private set; }

        /// <summary>HP the last 階層間の休憩 actually gave back, after the maximum clamped it.</summary>
        public int InterludeHealed { get; private set; }

        public bool HasPendingBattle => PendingBattleNode != None;

        // The trial's entry battle waits on the player's press (#1104): set as a layer is entered, cleared by the press
        // and by the battle's report. Never logged, so a reload waits on the press again.
        private bool _entryHeld;

        /// <summary>
        /// The trial's entry battle waits on the player (#1104): a layer was just entered, its entry's battle is pending,
        /// and the player has not pressed the entry yet. The rule is the core's as it was (the entry is resolved on
        /// arrival, its day is spent, and it is always a battle); only the screen waits, so the map stays up and the
        /// player can read it first. Always false outside trial.
        /// </summary>
        public bool AwaitsEntryBattle => _entryHeld && HasPendingBattle;

        /// <summary>
        /// The player pressed the entry (#1104): the battle that waited there may start. The press is the screen's only
        /// and goes into no save. False when no entry battle waits on a press.
        /// </summary>
        public bool StartEntryBattle()
        {
            if (!AwaitsEntryBattle) return false;
            _entryHeld = false;
            return true;
        }

        public bool HasPendingStep => PendingStepNode != None;

        /// <summary>
        /// Nothing waits on the player but the map. (Trial extension, js: ExplorationSession.js:176: nor a trial choice —
        /// always none outside trial.)
        /// </summary>
        public bool IsIdle => !HasPendingBattle && !HasPendingStep && !ConfirmingEndLife && !ConfirmingDescend &&
            !HasPendingEvent && !HasPendingFound && !HasPendingSurvey && !InDream;

        /// <summary>
        /// The map takes steps: the layer is being explored, and neither a card nor a screen opened
        /// from the band covers it. The journal drawer sits beside the map and leaves it live.
        /// </summary>
        public bool MapIsLive => State.Phase == RunPhase.Exploring && IsIdle && !CoversMap;

        /// <summary>What the top band has open over the screen (dungeon_exploration_v4.md §6.2).</summary>
        public Overlay OpenOverlay { get; private set; }

        internal bool CoversMap => OpenOverlay == Overlay.Cards || OpenOverlay == Overlay.Settings;

        public bool CanEndLife => !State.IsOver && IsIdle && CanLeave;

        /// <summary>
        /// Whether the life may be closed alive where it stands. Under a layer's time limit nobody turns back
        /// (2026-12-30 Koudai-san), so only where no layer lies below; a run by the calendar may at any time.
        /// </summary>
        internal bool CanLeave => State.Clock == null
            || (State.Phase == RunPhase.LayerCleared || State.Phase == RunPhase.Interlude) && !NeedsRegion && NextLayer() == null;

        public bool CanUseConsumables => !State.IsOver && IsIdle;

        /// <summary>
        /// The item in this slot can be used now. 標の石 never can yet: the screen that picks the node
        /// to jump to does not exist.
        /// </summary>
        public bool CanUseConsumable(int index) => CanUseConsumables && ExplorationReducer.CanUseConsumable(State, index);

        /// <summary>This frame of the screen.</summary>
        public ExplorationScreen Screen() => ExplorationScreenBuilder.Build(this);

        /// <summary>
        /// Walks to a neighbouring node. A step that would run the calendar out waits for
        /// ScreenAction.ConfirmStep instead of being taken (dungeon_exploration_v4.md §6.4). False when the screen
        /// should not have offered the step.
        /// </summary>
        public bool Step(int nodeId, RestChoice choice = RestChoice.Rest)
        {
            if (!MapIsLive) return false;
            if (IsAiming) return false; // Trial extension: a 標の石 being aimed takes Jump, not a step
            if (!ExplorationReducer.CanStep(State, nodeId)) return false;
            if (DoorNode != None && nodeId != DoorNode) return false;

            bool fresh = !State.HasResolved(nodeId);
            if (fresh && ExplorationReducer.Step(State, nodeId, choice).Phase == RunPhase.Expired)
            {
                PendingStepNode = nodeId;
                PendingStepChoice = choice;
                return true;
            }

            Apply(nodeId, choice);
            return true;
        }

        /// <summary>
        /// Burns the consumable in this slot. Costs no day. False for an empty slot and, outside trial, for 標の石.
        /// Trial extension (js: ExplorationSession.js:224): every consumable acts (ExplorationReducer.UseConsumable),
        /// one that would change nothing now is refused (CanUseSlot), and a 標の石 starts aiming instead — the map then
        /// offers Jump to the nodes it can land on. Using the aimed slot again stops aiming; using another slot that
        /// can be used stops it too. A refused call changes nothing — an aimed 標の石 stays aimed.
        /// </summary>
        public bool UseConsumable(int index)
        {
            if (Trial)
            {
                if (!CanUseConsumables) return false;
                if (index < 0 || index >= State.Loadout.Consumables.Count) return false;
                if (IsAiming && AimingSlot == index)
                {
                    AimingSlot = None;
                    return true;
                }
                if (!CanUseSlot(index)) return false;
                AimingSlot = None;
                if (State.Loadout.Consumables[index].Kind == ReliefKind.Teleport)
                {
                    AimingSlot = index;
                    return true;
                }
            }
            else if (!CanUseConsumable(index))
            {
                return false;
            }

            State = ExplorationReducer.UseConsumable(State, index);
            KeepOpened();
            return true;
        }

        /// <summary>
        /// Puts a consumable found on the way into the slots (ExplorationReducer.TakeConsumable): a free
        /// slot, or the one named in <paramref name="replaceSlot"/> when every slot is full. A full
        /// loadout with no slot named throws. False once the life is over.
        /// </summary>
        public bool TakeConsumable(ReliefItem item, int replaceSlot = -1)
        {
            if (State.IsOver) return false;

            State = ExplorationReducer.TakeConsumable(State, item, replaceSlot);
            return true;
        }

        /// <summary>
        /// Spends one 習熟訓練 mark (#625). The card it goes to is named outside the exploration
        /// (Exploration.Bridge.Expedition.Train). False when no mark is left or something else waits.
        /// </summary>
        public bool SpendTrainingMark()
        {
            if (State.IsOver || !IsIdle || State.TrainingMarks <= 0) return false;
            State = ExplorationReducer.SpendTrainingMark(State);
            if (State.TrainingMarks <= 0) TrainingWaiting = false; // Trial extension: no mark left to wait on
            return true;
        }

        /// <summary>
        /// Chooses from <see cref="PendingTrace"/> (#106): the trace is collected, and what it hands on
        /// comes back for the layer that holds the cards and the journal to take in. Null when no trace
        /// waits, the life is over, or the choice breaks the rules (DungeonCore.Heritage.CanChoose).
        /// </summary>
        public Bequest TakeLegacy(System.Collections.Generic.IReadOnlyCollection<string> keys)
        {
            DeathTrace trace = PendingTrace;
            if (trace == null || State.IsOver || !Heritage.CanChoose(trace, keys)) return null;
            Traces = Traces.Collect(keys, out Bequest bequest);
            return bequest;
        }

        /// <summary>
        /// A button on a card, or 「この生を終える」. False when the action does not apply now.
        /// Trial extension (js: ExplorationSession.js:320): <paramref name="arg"/> carries what the button names
        /// (CardButton.Arg) — the slot of TakeFound (an invariant-culture integer), the enemy id of ChooseSurvey. The
        /// C#'s actions ignore it, except ChooseRegion, whose argument is (int)Region (#888).
        /// </summary>
        public bool Act(ScreenAction action, string arg = null)
        {
            switch (action)
            {
                case ScreenAction.WinBattle:
                    return ReportBattle(State.Hp, State.Stamina);

                case ScreenAction.FallInBattle:
                    return ReportBattle(0, State.Stamina);

                case ScreenAction.GoToInterlude:
                    if (!IsIdle) return false;
                    if (!ExplorationReducer.CanInterlude(State)) return false;
                    int hpBefore = State.Hp;
                    State = ExplorationReducer.Interlude(State);
                    if (InDream) Dreamt?.Invoke();
                    InterludeHealed = State.Hp - hpBefore;
                    if (Trial) InterludeState = State; // Trial extension: the rest's own result, for its card
                    return true;

                case ScreenAction.Descend:
                    if (!IsIdle) return false;
                    var below = TryDescend();
                    if (below == null) return false;
                    // Like a step, a descent whose entry day runs the calendar out asks first (dungeon_exploration_v4.md
                    // §6.5). With 日読みの砂 the entry takes no day, so the core never answers Expired here.
                    if (below.Phase == RunPhase.Expired)
                    {
                        ConfirmingDescend = true;
                        return true;
                    }
                    Descended(below);
                    return true;

                case ScreenAction.ConfirmDescend:
                    if (!ConfirmingDescend) return false;
                    ConfirmingDescend = false;
                    Descended(TryDescend());
                    return true;

                case ScreenAction.AskEndLife:
                    if (!CanEndLife) return false;
                    ConfirmingEndLife = true;
                    AimingSlot = None; // Trial extension: the card covers the map, so an aimed 標の石 stops (as Cancel does)
                    return true;

                case ScreenAction.ConfirmEndLife:
                    if (!ConfirmingEndLife) return false;
                    ConfirmingEndLife = false;
                    State = ExplorationReducer.EndLife(State);
                    return true;

                case ScreenAction.ConfirmStep:
                    if (!HasPendingStep) return false;
                    int node = PendingStepNode;
                    PendingStepNode = None;
                    if (PendingJumpSlot != None) ApplyJump(PendingJumpSlot, node, PendingStepChoice);
                    else Apply(node, PendingStepChoice, confirmed: true);
                    return true;

                case ScreenAction.Cancel:
                    if (!ConfirmingEndLife && !HasPendingStep && !ConfirmingDescend && !IsAiming) return false;
                    ConfirmingEndLife = false;
                    ConfirmingDescend = false;
                    PendingStepNode = None;
                    AimingSlot = None; // Trial extension: Esc or 「やめる」 also stops aiming a 標の石
                    PendingJumpSlot = None;
                    return true;

                // ---- Trial extension (js: ExplorationSession.js:388-426) ----
                case ScreenAction.AcceptEvent:
                case ScreenAction.DeclineEvent:
                case ScreenAction.OfferItem:
                case ScreenAction.LookIntoWater:
                case ScreenAction.OfferLight:
                case ScreenAction.DoDeed:
                case ScreenAction.SayPrayer:
                case ScreenAction.TakeFound:
                case ScreenAction.LeaveFound:
                case ScreenAction.ChooseSurvey:
                    return ActTrial(action, arg);

                case ScreenAction.ExchangeProof:
                    return ExchangeProof(arg);

                case ScreenAction.ChooseRegion:
                    if (!IsIdle || !NeedsRegion || !RegionOf(arg, out DungeonCore.Region region)) return false;
                    Region = region;
                    return true;

                case ScreenAction.NewLife:
                    if (!State.IsOver || !IsIdle) return false;
                    if (State.Phase == RunPhase.Expired)
                    {
                        // The calendar run out ends the world, not only the life (§6.9): the next life starts on a fresh
                        // calendar and finds no trace of the world before, as the trial's new lineage does (Trial.Bridge's Life).
                        _calendar = CalendarState.Fresh;
                        Traces = TraceLedger.Empty;
                    }
                    else
                    {
                        // The hand-over to the next life takes its days from the shared calendar (seven_layers_v4.md §2.1).
                        _calendar = State.Clock != null ? State.Calendar : State.Calendar.Handover(State.Phase, State.Loadout.ShortHandover);
                    }
                    Begin(RunSeed + 1UL);
                    return true;

                default:
                    throw new ArgumentOutOfRangeException(nameof(action), action, null);
            }
        }

        /// <summary>
        /// <see cref="Act(ScreenAction, string)"/> with an integer argument, as ScreenAction.ChooseRegion takes it:
        /// <c>Act(ScreenAction.ChooseRegion, (int)Region.Dragon)</c>.
        /// </summary>
        public bool Act(ScreenAction action, int arg) => Act(action, arg.ToString(CultureInfo.InvariantCulture));

        /// <summary>The 証 waiting to be exchanged at the rest after its boss, or null.</summary>
        public ProofOffer Proof { get; private set; }

        /// <summary>The 証 exchanged in this life: the boss's id and the argument chosen (<see cref="ProofOffer"/>).</summary>
        public System.Collections.Generic.IReadOnlyDictionary<string, string> ProofsTaken => _proofsTaken;

        private readonly System.Collections.Generic.Dictionary<string, string> _proofsTaken = new System.Collections.Generic.Dictionary<string, string>();

        /// <summary>Under a layer's time limit nobody comes back alive, so a 証 is exchanged where it was won; by the calendar it waits for the base.</summary>
        public void OfferProof(ProofOffer proof)
        {
            if (State.Clock != null) Proof = proof;
        }

        private bool ExchangeProof(string arg)
        {
            if (!IsIdle || Proof == null || State.Phase != RunPhase.Interlude) return false;
            if (arg == ProofOffer.MaxHpArg) State = ExplorationReducer.Strengthen(State, Proof.MaxHp, 0);
            else if (arg == ProofOffer.MaxStaminaArg) State = ExplorationReducer.Strengthen(State, 0, Proof.MaxStamina);
            else return false;
            _proofsTaken[Proof.BossId] = arg;
            Proof = null;
            InterludeState = State;
            return true;
        }

        /// <summary>
        /// ChooseRegion's argument: (int)Region as an invariant-culture integer, or the region's token (「dragon」).
        /// Only the three regions a layer-two interlude leads to are taken.
        /// </summary>
        private static bool RegionOf(string arg, out DungeonCore.Region region)
        {
            region = DungeonCore.Region.Common;
            if (arg == null) return false;
            foreach (DungeonCore.Region candidate in Lair.Regions)
            {
                bool number = int.TryParse(arg, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) && value == (int)candidate;
                if (!number && !string.Equals(arg, candidate.ToToken(), StringComparison.Ordinal)) continue;
                region = candidate;
                return true;
            }
            return false;
        }

        /// <summary>
        /// The battle on the pending node is over (#99): HP and current stamina come back through the
        /// core's ReportBattle, and HP 0 is a fall. The consumables the fights used leave their slots. The stand-in card's two buttons come here as well.
        /// False when no battle waits.
        /// </summary>
        public bool ReportBattle(int hpAfter, int staminaAfter, System.Collections.Generic.IEnumerable<int> spentSlots = null)
        {
            if (!HasPendingBattle) return false;
            if (spentSlots != null) State = ExplorationReducer.SpendInBattle(State, spentSlots);
            State = ExplorationReducer.ReportBattle(State, hpAfter, staminaAfter);
            if (!State.IsOver && State.Map.Node(PendingBattleNode).Kind == NodeKind.Elite) ShutPath(PendingBattleNode, WildBlock.Log);
            PendingBattleNode = None;
            PendingEncounter = null;
            _entryHeld = false; // a battle reported without the press (an unattended fight) leaves no hold for a later node
            LeaveTraceIfDead();
            return true;
        }

        /// <summary>
        /// 所持カード and 設定・セーブ stay shut while the stand-in battle waits, which counts as being in
        /// battle (§6.2): a battle plays its deck only, and its state is not part of a save. The journal
        /// opens everywhere. The trial's entry battle that waits on the press (#1104) has not begun: the map is the
        /// screen, and a save taken then comes back to the same wait, so both open. An explorer who fights with commands has no cards to show.
        /// </summary>
        public bool CanOpen(Overlay overlay) =>
            overlay == Overlay.Journal || (!(overlay == Overlay.Cards && Keeper is { FightsWithCommands: true }) && overlay != Overlay.None && (!HasPendingBattle || AwaitsEntryBattle));

        /// <summary>
        /// A band button, J or C: opens that screen in place of whichever was open, or closes it when it
        /// is the one open. False when it may not open now.
        /// </summary>
        public bool Toggle(Overlay overlay)
        {
            if (overlay == Overlay.None) return false;
            if (OpenOverlay == overlay)
            {
                OpenOverlay = Overlay.None;
                return true;
            }
            if (!CanOpen(overlay)) return false;
            OpenOverlay = overlay;
            return true;
        }

        /// <summary>
        /// Esc (§6.2): an open confirmation is answered 「やめる」 first; failing that, the journal or
        /// 所持カード closes; only when neither is open does 設定・セーブ open or close.
        /// </summary>
        public bool Escape()
        {
            if (HasPendingStep || ConfirmingDescend || ConfirmingEndLife || IsAiming) return Act(ScreenAction.Cancel);
            if (OpenOverlay == Overlay.Journal || OpenOverlay == Overlay.Cards)
            {
                OpenOverlay = Overlay.None;
                return true;
            }
            return Toggle(Overlay.Settings);
        }

        /// <summary>
        /// The state the next layer's entry would leave, tried without taking it: the core's own
        /// Descend on the immutable state. Null outside the interlude, on the king layer, and at the layer-two
        /// interlude until a region is chosen (layer 3 belongs to a region: seven_layers_v4.md §3.1).
        /// </summary>
        public ExplorationState TryDescend()
        {
            if (State.Phase != RunPhase.Interlude || State.Profile.IsKingLayer) return null;
            var next = NextLayer();
            return next == null ? null : ExplorationReducer.Descend(State, next, MapOf(next, LayerSeed(RunSeed, next.Layer)));
        }

        /// <summary>
        /// The layer below this one on the life's route (Lair.Of with the chosen region), or null below the king layer
        /// and while the region below layer 2 is not chosen yet.
        /// </summary>
        public LayerProfile NextLayer()
        {
            int layer = State.Profile.Layer + 1;
            if (layer > Lair.LayerCount) return null;
            if (layer > Lair.SacramentLayer && Region == null) return null;
            return Lair.Of(layer, Region ?? DungeonCore.Region.Common);
        }

        /// <summary>A layer's map seed, drawn from the life's seed so a life replays from one number.</summary>
        public static ulong LayerSeed(ulong runSeed, int layer) =>
            unchecked(runSeed * SeededRng.Gamma + (ulong)layer);

        /// <summary>
        /// The seed a combat node's encounter is drawn from: the layer's map seed and the node, so the
        /// same life meets the same enemies on the same nodes.
        /// </summary>
        public static ulong EncounterSeed(ulong runSeed, int layer, int nodeId) =>
            unchecked(LayerSeed(runSeed, layer) * SeededRng.Mix1 + (ulong)(nodeId + 1));

        private void Begin(ulong seed)
        {
            RunSeed = seed;
            Life += 1;
            CarvingTaken = CarvingKnownAt(seed); // Trial extension: false in the C# (and outside trial)
            Surveyed = false;
            _surveyedLayers.Clear();
            ClearWalk();
            _shutNow.Clear();
            Woods = WoodRecords.None;
            Proof = null;
            _proofsTaken.Clear();
            PendingBattleNode = None;
            PendingEncounter = null;
            _entryHeld = false;
            PendingStepNode = None;
            ConfirmingEndLife = false;
            ConfirmingDescend = false;
            InterludeHealed = 0;
            Traces = Traces.BeginLife();
            _traceLeft = false;
            // A region handed in with the start is taken as chosen; layers 1〜2 belong to no region (seven_layers_v4.md §3.1).
            Region = _start.Region is DungeonCore.Region chosen && Lair.Regions.Contains(chosen) ? chosen : (DungeonCore.Region?)null;
            BeginTrial(); // Trial extension: a new life starts with nothing waiting and no events behind it

            var first = Lair.Of(1);
            State = ExplorationReducer.Enter(
                first,
                MapOf(first, LayerSeed(seed, first.Layer)),
                _start.Loadout ?? RunLoadout.Empty,
                _start.Hp,
                _start.MaxHp,
                _start.Stamina,
                _calendar,
                0,
                Trial,
                _start.MovesTire,
                _start.BaseMaxStamina,
                _start.DayAndNight,
                _start.Lantern);

            // The entry node is resolved on arrival, and it is always a battle (dungeon_exploration_v4.md §4.1).
            Arrived(State.CurrentNodeId);
            HoldEntryBattle();
            LeaveTraceIfDead();
        }

        private void Descended(ExplorationState below)
        {
            State = below;
            Surveyed = false;
            ClearWalk();
            DescendedTrial(); // Trial extension: the survey's target, the aim and the training wait are per layer
            Arrived(State.CurrentNodeId);
            HoldEntryBattle();
            LeaveTraceIfDead();
        }

        // The trial's screen waits on the player before the entry's battle (#1104). The old exploration screen has no
        // press to give, so outside trial the battle starts at once, as it did.
        private void HoldEntryBattle() => _entryHeld = Trial && HasPendingBattle;

        private void Apply(int nodeId, RestChoice choice, bool confirmed = false)
        {
            if (ExplorationReducer.BossComes(State, nodeId))
            {
                Strayed = null;
                DoorNode = None;
                State = ExplorationReducer.Step(State, nodeId, choice);
                Arrived(State.CurrentNodeId);
                return;
            }
            // a confirmed step is the calendar's last: there is no rest left to choose
            if (DoorNode == None) nodeId = WhereItLeads(nodeId);
            if (!confirmed && StopsAtDoor(nodeId)) return;
            Reveal(nodeId);
            DoorNode = None;
            bool fresh = !State.HasResolved(nodeId);
            int marks = State.TrainingMarks;
            State = ExplorationReducer.Step(State, nodeId, choice);
            if (Trial && State.TrainingMarks > marks) TrainingWaiting = true; // Trial extension: the training card opens
            if (fresh) Arrived(nodeId);
            if (InDream) Dreamt?.Invoke();
            LeaveTraceIfDead();
        }

        /// <summary>
        /// Settles a death the moment the state reaches one, by either cause (#106): the trace goes into
        /// the ledger with what <see cref="LegacySource"/> says the life leaves. Once per life.
        /// Trial extension: the browser trial's lineage settles its deaths itself (Trial.Bridge's Life), so nothing
        /// goes into this ledger and its maps stay the ones the trial draws.
        /// </summary>
        private void LeaveTraceIfDead()
        {
            if (Trial || _traceLeft || !Heritage.IsDeath(State)) return;
            _traceLeft = true;
            ILegacySource source = LegacySource;
            Traces = Traces.Leave(State, Life, source?.Name, source?.Cards, source?.Pages);
        }

        /// <summary>What resolving a node means for the screen, on top of what the core already did.</summary>
        private void Arrived(int nodeId)
        {
            var kind = State.Map.Node(nodeId).Kind;
            _walk.Add(nodeId);
            Remember(nodeId);
            if (kind == NodeKind.Carving) CarvingTaken = true;
            if (kind == NodeKind.Survey)
            {
                Surveyed = true;
                _surveyedLayers.Add(State.Profile.Layer);
            }
            // The first trace a life steps on is the one it receives from (#106). A death on the step claims nothing.
            if (kind == NodeKind.Trace && !State.IsOver) Traces = Traces.Visit(State.Profile.Layer);
            // An expired calendar ends the world on the node before any fight starts.
            if (kind.IsCombat() && State.Phase != RunPhase.Expired)
            {
                PendingBattleNode = nodeId;
                PendingEncounter = EncounterOf(State.Map.Node(nodeId));
                _met[nodeId] = PendingEncounter;
            }
            ArrivedTrial(nodeId, kind); // Trial extension: events, 写しの帳 and the layer's survey target
            // Trial extension (js: app/intel.js:67): an intel that wants every resolved node is told last.
            if (Intel is IArrivalIntel arrival) arrival.Arrived(nodeId);
        }
    }
}
