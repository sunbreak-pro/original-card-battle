// The five landmarks that hold an event of their own (encounters_and_rewards_v4.md §5.1). They are on layer 1's wood, in a life that fights
// with techniques, and every answer but leaving is one of LandmarkDeeds.
using System.Collections.Generic;
using System.Linq;
using DungeonCore;

namespace Exploration
{
    public sealed record TechniqueName(string Id, string Name);

    /// <summary>What a landmark's event needs of the explorer's record. An Expedition is one.</summary>
    public interface ILandmarkKeeper
    {
        bool LacksTechnique(int layer);

        /// <summary>The name of the technique found at this node.</summary>
        string LearnAt(int layer, int nodeId);

        bool LacksScroll(int layer);

        /// <summary>The line about the part of a 伝書 found at this node (command_battle_v1.md §6.0), or null when none is lacking.</summary>
        string FindScrollPartAt(int layer, int nodeId);

        /// <summary>The next fight starts with this much Guard more.</summary>
        void Bless(int guard);

        /// <summary>The techniques a stone at this node shows, of those carried; fewer than asked for when the rest are fully grown.</summary>
        IReadOnlyList<TechniqueName> CarvedAt(int layer, int nodeId, int count);

        /// <summary>Counts a technique as used this many times more.</summary>
        void Practise(string techniqueId, int uses);

        string ItemAt(int layer, int nodeId);
    }

    /// <summary>The arguments of ScreenAction.DoDeed, as a save holds them.</summary>
    public static class LandmarkDeeds
    {
        public const string Learn = "learn", Scroll = "scroll", Pray = "pray", Follow = "follow:", Gaze = "gaze", TurnAway = "turn", Read = "read", Search = "search", Wake = "wake";

        /// <summary>旅人の書き置き, one for each life that looks into the tent: why the stag stays deep in the wood. Claude's proposal.</summary>
        public static readonly IReadOnlyList<string> Letters = new[]
        {
            "「森に入って 3 日目。角に蔓の巻いた大きな鹿を見た。鹿はこちらを見ていたが、襲わずに去っていった。」",
            "「あの鹿は、森の獣を連れて水場を回っている。弱った獣がいると、鹿は歩くのをやめて待っている。」",
            "「鹿の背中に、光る芽が生えていた。次の日には葉になった。鹿は、獣たちから離れて歩くようになった。」",
            "「昨日、鹿が仲間の獣を角で突いた。そのあと、鹿は 1 頭だけで森の奥へ入っていった。」",
            "「鹿は、ほかの獣を傷つけないように、森の奥にいるのだと思う。芽が鹿の体を動かしている。近づいてはいけない。」",
        };

        public static string LetterRead(int number) => $"旅人の書き置き（{number} / {Letters.Count}）を読んだ";

        /// <summary>The journal's note of an event is a letter read.</summary>
        public static bool IsLetter(string eventName, string text) =>
            eventName == ExplorationText.EventName(EventKind.LeftTent) && text != null && text.Contains("旅人の書き置き");
    }

    public sealed partial class ExplorationSession
    {
        private readonly HashSet<int> _sighted = new HashSet<int>();

        /// <summary>No enemy is met at the next new place (狼の石像).</summary>
        internal bool Unseen { get; private set; }

        private ILandmarkKeeper Landmarks => EventsAsk && State.Map.IsWild && State.Map.Wood.Plan.Picture == LandmarkEvents.Picture ? Keeper as ILandmarkKeeper : null;

        /// <summary>Whoever walks up to one of these landmarks finds its event, as a scene's is found.</summary>
        private EventKind? OwnEvent(WildPlace place, LayerClock clock) =>
            Landmarks == null || place.Scene != null || place.Drawn != null ? null : LandmarkEvents.At(place, clock == null || clock.IsNight);

        /// <summary>How many letters are read by now, this life's among them.</summary>
        internal int LettersRead => System.Math.Min(LandmarkDeeds.Letters.Count,
            _start.LettersRead + Events.Count(e => e.Accepted && LandmarkDeeds.IsLetter(e.Name, e.Summary)));

        /// <summary>The unknown place 狼の石像 looks at: the nearest one an elite can be at, or −1.</summary>
        private int GazeTarget()
        {
            WildPlace here = State.Map.Wood.Place(State.CurrentNodeId);
            MapNode found = State.Map.Nodes.Where(n => n.Kind == NodeKind.Unknown && n.Row > 1 && !IsKnown(n.Id))
                .Where(n => WildRules.HiddenEvent(State.Map.Wood.Place(n.Id), State.Map.Record) == null && OwnEvent(State.Map.Wood.Place(n.Id), null) == null && !HidesCarving(State.Map.Wood.Place(n.Id)))
                .OrderBy(n => System.Math.Abs(State.Map.Wood.Place(n.Id).CellX - here.CellX) + System.Math.Abs(State.Map.Wood.Place(n.Id).CellY - here.CellY)).ThenBy(n => n.Id)
                .FirstOrDefault();
            return found == null ? None : found.Id;
        }

        /// <summary>The deeds the pending landmark event allows now, each a button. Empty for any other event.</summary>
        internal IReadOnlyList<CardButton> DeedsNow()
        {
            var deeds = new List<CardButton>();
            ILandmarkKeeper keeper = Landmarks;
            if (!HasPendingEvent || keeper == null) return deeds;
            int layer = State.Profile.Layer, node = PendingEvent.NodeId;
            void Add(string label, string deed, string note) => deeds.Add(new CardButton(label, ScreenAction.DoDeed, deed, note));
            switch (PendingEvent.Kind)
            {
                case EventKind.StuckSword:
                    if (State.Stamina >= LandmarkEvents.SwordStamina && keeper.LacksTechnique(layer))
                        Add("剣を握って、型をなぞる", LandmarkDeeds.Learn, ExplorationText.StaminaChange(State.Stamina, State.Stamina - LandmarkEvents.SwordStamina) + "　新しい技を 1 つ見つける");
                    if (Keeper.LanternLight >= LandmarkEvents.PrayerLight)
                        Add($"灯を {LandmarkEvents.PrayerLight} つ使って祈る", LandmarkDeeds.Pray, $"次の戦いを Guard {LandmarkEvents.PrayerGuard} で始める");
                    break;
                case EventKind.CarvedStone:
                    bool carved = keeper.LacksScroll(layer);
                    if (carved) Add("彫られた技の順番を書き写す", LandmarkDeeds.Scroll, "伝書の一部が 1 つ見つかる　時間が 1 回分進む");
                    foreach (TechniqueName t in keeper.CarvedAt(layer, node, LandmarkEvents.CarvingChoices - (carved ? 1 : 0)))
                        Add($"「{t.Name}」を練習する", LandmarkDeeds.Follow + t.Id, $"使った回数が {LandmarkEvents.CarvingUses} 回分増える　時間が 1 回分進む");
                    break;
                case EventKind.WolfStatue:
                    if (GazeTarget() != None) Add("にらんでいる先を見る", LandmarkDeeds.Gaze, "近くにいる手ごわい敵の場所が、地図に出る");
                    Add("石像から離れて、静かに進む", LandmarkDeeds.TurnAway, "次に着く新しい場所では、敵に会わない");
                    break;
                case EventKind.LeftTent:
                    if (LettersRead < LandmarkDeeds.Letters.Count) Add("書き置きを読む", LandmarkDeeds.Read, $"手記に書き写す（{LettersRead + 1} / {LandmarkDeeds.Letters.Count}）");
                    Add("荷物を探す", LandmarkDeeds.Search, (keeper.LacksScroll(layer) ? "消耗品と伝書の一部が 1 つずつ見つかる" : "消耗品が 1 つ見つかる") + "　敵に会うことがある");
                    break;
                case EventKind.OwlStatue:
                    if (!SawBossWay && Keeper.LanternLight >= LandmarkEvents.OwlLight)
                        Add($"灯を {LandmarkEvents.OwlLight} つ使う", LandmarkDeeds.Wake, "この森の主がいる場所が、地図に出る");
                    break;
            }
            return deeds;
        }

        private bool DoDeed(string deed)
        {
            if (deed == null || DeedsNow().All(b => b.Arg != deed)) return false;
            ILandmarkKeeper keeper = Landmarks;
            (int node, EventKind kind) = PendingEvent;
            int layer = State.Profile.Layer;
            PendingEvent = null;
            var lines = new List<string>();
            var found = ChestFind.None;
            switch (deed)
            {
                case LandmarkDeeds.Learn:
                    lines.Add(ExplorationText.StaminaChange(State.Stamina, State.Stamina - LandmarkEvents.SwordStamina));
                    State = ExplorationReducer.Spend(State, LandmarkEvents.SwordStamina, 0);
                    lines.Add(ExplorationText.FoundTechnique(keeper.LearnAt(layer, node)));
                    break;
                case LandmarkDeeds.Scroll:
                    lines.Add(keeper.FindScrollPartAt(layer, node));
                    State = ExplorationReducer.Spend(State, 0, 1);
                    break;
                case LandmarkDeeds.Pray:
                    Keeper.GiveLight(LandmarkEvents.PrayerLight);
                    keeper.Bless(LandmarkEvents.PrayerGuard);
                    lines.Add($"剣の前で祈った。次の戦いを Guard {LandmarkEvents.PrayerGuard} で始める");
                    break;
                case LandmarkDeeds.Gaze:
                {
                    int at = GazeTarget();
                    WildPlace place = State.Map.Wood.Place(at);
                    _met[at] = WildRules.DrawEncounter(NodeKind.Elite, layer, place, Walk, WildRng(at), State.Clock);
                    State = State.With(map: State.Map.Reveal(at, NodeKind.Elite));
                    _sighted.Add(at);
                    lines.Add($"{WildText.Toward(State.Map.Wood, node, at)}の「{WildText.MarkName(State.Map.Wood, at)}」に、手ごわい敵がいる");
                    break;
                }
                case LandmarkDeeds.TurnAway:
                    Unseen = true;
                    lines.Add("足音を立てずに進む。次に着く新しい場所では、敵に会わない");
                    break;
                case LandmarkDeeds.Read:
                {
                    int next = LettersRead;
                    lines.Add(LandmarkDeeds.LetterRead(next + 1));
                    lines.Add(LandmarkDeeds.Letters[next]);
                    break;
                }
                case LandmarkDeeds.Search:
                {
                    string id = keeper.ItemAt(layer, node);
                    found = new ChestFind(null, new[] { id }, 0, false);
                    lines.Add(ExplorationText.FoundConsumable(ExplorationText.ItemName(id)));
                    string part = keeper.FindScrollPartAt(layer, node);
                    if (part != null) lines.Add(part);
                    if (WildRng(node).NextInt(0, 100) < LandmarkEvents.TentFightPercent)
                    {
                        lines.Add("荷物を探す音を聞いて、敵が来た");
                        var fight = WildRules.DrawEncounter(NodeKind.Battle, layer, State.Map.Wood.Place(node), Walk, WildRng(node), State.Clock);
                        State = ExplorationReducer.Ambush(State, node);
                        Keep(node, kind, lines, found);
                        _met[node] = PendingEncounter = fight;
                        PendingBattleNode = node;
                        return true;
                    }
                    break;
                }
                case LandmarkDeeds.Wake:
                    Keeper.GiveLight(LandmarkEvents.OwlLight);
                    SawBossWay = true;
                    lines.Add($"梟の目の光が、森の奥を照らした。{WildText.Toward(State.Map.Wood, node, State.Map.BossId)}に、この森の主がいる");
                    break;
                default:
                {
                    string id = deed.Substring(LandmarkDeeds.Follow.Length);
                    string name = keeper.CarvedAt(layer, node, LandmarkEvents.CarvingChoices).First(t => t.Id == id).Name;
                    keeper.Practise(id, LandmarkEvents.CarvingUses);
                    State = ExplorationReducer.Spend(State, 0, 1);
                    lines.Add($"「{name}」を練習した。使った回数が {LandmarkEvents.CarvingUses} 回分増えた");
                    break;
                }
            }
            Keep(node, kind, lines, found, deed == LandmarkDeeds.Read ? lines.Take(1).ToList() : null);
            return true;
        }
    }

    public static partial class ExplorationScreenBuilder
    {
        private static ScreenCard LandmarkCard(ExplorationSession session, EventKind kind)
        {
            string name = ExplorationText.EventName(kind);
            var deeds = session.DeedsNow().ToList();
            var lines = new List<string> { ExplorationText.EventScene(kind, name, session.State.Profile.Layer) };
            if (deeds.Count == 0) lines.Add(kind == EventKind.CarvedStone ? "持っている技は、どれも十分に使い込んでいる" : ExplorationText.NothingToDo);
            deeds.Add(new CardButton(ExplorationText.LeaveEvent, ScreenAction.DeclineEvent, null, ExplorationText.NothingChanges));
            return new ScreenCard(CardKind.EventChoice, name, lines, deeds);
        }
    }
}
