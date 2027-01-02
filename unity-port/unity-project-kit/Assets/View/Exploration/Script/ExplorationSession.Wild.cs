// The session's half of a wood (DungeonCore.WildMap, 2026-12-29 Koudai-san): it keeps the walk of the layer, draws what a
// place holds as the player enters it (WildRules), and writes what is learned on the wood's record. On a generated map nothing here acts.
using System.Collections.Generic;
using System.Linq;
using DungeonCore;

namespace Exploration
{
    public sealed partial class ExplorationSession
    {
        private readonly List<int> _walk = new List<int>();
        private readonly Dictionary<int, Encounter> _met = new Dictionary<int, Encounter>();
        private readonly Dictionary<int, EventKind> _wildEvents = new Dictionary<int, EventKind>();

        private readonly List<PathShut> _shutNow = new List<PathShut>();

        /// <summary>
        /// The woods with everything written on them so far, for the lineage to keep. A layer's outlives the layer.
        /// </summary>
        public WoodRecords Woods { get; private set; } = WoodRecords.None;

        private void KeepRecord() => Woods = Woods.With(State.Profile.Layer, State.Map.Record);

        /// <summary>The paths that fell shut on this walk, newest last.</summary>
        public IReadOnlyList<PathShut> ShutNow => _shutNow.ToList();

        /// <summary>Whether the map shows a place: one that is known, a scene of the wood, or any place of a road with no fork. Every place of a generated map is shown.</summary>
        public bool IsSeen(int nodeId) => IsKnown(nodeId) || IsScene(nodeId) || FoundOut(nodeId) != null || State.Map.Wood.Plan.IsLine;

        /// <summary>A scene nobody has entered: the map shows it, and not that a place is there until the player stands next to it.</summary>
        public bool IsScene(int nodeId) => !IsKnown(nodeId) && State.Map.Wood.Place(nodeId).Scene != null && (InSight(nodeId) || FoundOut(nodeId) != null);

        /// <summary>
        /// Whether it is known that a place is there: one entered on this walk or an earlier one, the entry, the trace,
        /// whose place the life before gave away, or a boss that was seen from the 踊り場.
        /// </summary>
        public bool IsKnown(int nodeId)
        {
            LayerMap map = State.Map;
            if (!map.IsWild) return true;
            MapNode node = map.Node(nodeId);
            return node.Row == 0 || node.Kind == NodeKind.Boss && SawBossWay || node.Kind == NodeKind.Trace || _sighted.Contains(nodeId) || map.Record.KindAt(nodeId) != null;
        }

        /// <summary>How many cells off a 標の石 finds a place of a wood the map does not show; along a road with no fork, how many places ahead it lands at most.</summary>
        private const int StoneReach = 2;

        /// <summary>
        /// Whether a 標の石 can land on a place. In a wood it finds the places on the map and those near the player; the
        /// screen shows the near ones only while the stone is aimed.
        /// </summary>
        public bool CanLand(int nodeId)
        {
            if (!ExplorationReducer.CanTeleport(State, nodeId)) return false;
            if (!State.Map.IsWild) return true;
            if (State.Map.Node(nodeId).Kind == NodeKind.Boss) return State.Map.Record.KindAt(nodeId) != null; // two cells off as the crow flies can be six steps of the wood
            if (State.Map.Wood.Plan.IsLine) return State.Map.Node(nodeId).Row <= State.Map.Node(State.CurrentNodeId).Row + StoneReach;
            if (IsKnown(nodeId)) return true;
            WildPlace here = State.Map.Wood.Place(State.CurrentNodeId), there = State.Map.Wood.Place(nodeId);
            return System.Math.Abs(here.CellX - there.CellX) + System.Math.Abs(here.CellY - there.CellY) <= StoneReach;
        }

        /// <summary>A place entered on an earlier walk and not on this one.</summary>
        public bool IsRemembered(int nodeId) => State.Map.IsWild && nodeId != DoorNode && State.Map.Record.KindAt(nodeId) != null && !_walk.Contains(nodeId);

        /// <summary>The player has stood there on this walk.</summary>
        internal bool WalkedNow(int nodeId) => nodeId == State.Map.EntryId || _walk.Contains(nodeId);

        /// <summary>
        /// The place whose rest was found and not chosen yet, or −1. The player stands at its door: what it holds is known
        /// and cannot be unknown again, so the only way on is into it.
        /// </summary>
        public int DoorNode { get; private set; } = None;

        /// <summary>The places entered on this layer, in order, with what they held and how it went.</summary>
        public IReadOnlyList<WildStep> Walk => _walk.Select(id =>
        {
            EventOutcome done = Events.FirstOrDefault(e => e.Layer == State.Profile.Layer && e.NodeId == id);
            _met.TryGetValue(id, out Encounter met);
            return new WildStep(id, State.Map.Node(id).Kind, done?.Kind, done != null && done.Accepted, met?.EnemyIds.ToList()) { Quiet = done != null && done.Quiet };
        }).ToList();

        /// <summary>
        /// The fight behind a combat node: the one met there, or the one the node's seed draws. Null when the node holds no
        /// fight, and for a place of a wood whose fight is not known before it is entered.
        /// </summary>
        public Encounter EncounterOf(MapNode node)
        {
            if (node == null || !node.Kind.IsCombat()) return null;
            if (_met.TryGetValue(node.Id, out Encounter met)) return met;
            int layer = State.Profile.Layer;
            var rng = new SeededRng(EncounterSeed(RunSeed, layer, node.Id));
            return State.Clock != null && node.Kind == NodeKind.Battle ? LayerEncounters.PickEntry(layer, rng) : LayerEncounters.Pick(node.Kind, layer, rng);
        }

        private void ClearWalk()
        {
            _walk.Clear();
            _met.Clear();
            _wildEvents.Clear();
            _shutNow.Clear();
            DoorNode = None;
            Strayed = null;
            Overlooked = None;
            SawBossWay = false;
            _sighted.Clear();
            Unseen = false;
        }

        /// <summary>The stray the player's last new place came of, until the next new place; null when it was reached as meant.</summary>
        public Stray Strayed { get; private set; }

        /// <summary>How a step to a place could go wrong now (WildRules.Drift). A stone's jump never strays.</summary>
        public WildDrift DriftTo(int nodeId) => IsAiming || DoorNode != None ? WildDrift.None : WildRules.Drift(State, nodeId, Strayed != null);

        /// <summary>
        /// Where a step toward <paramref name="nodeId"/> ends. The draw hangs on where the player stands, where they aim and
        /// how many places came before, so the same walk strays the same way and a reload does not undo it.
        /// </summary>
        private int WhereItLeads(int nodeId)
        {
            if (!State.Map.IsWild || State.HasResolved(nodeId)) return nodeId;
            int from = State.CurrentNodeId;
            WildDrift drift = DriftTo(nodeId);
            var rng = new SeededRng(unchecked(WildRules.Seed(LayerSeed(RunSeed, State.Profile.Layer), from * State.Map.NodeCount + nodeId, _walk.Count) + StraySalt));
            int? landed = WildRules.DrawStray(drift, State.Map.Wood, rng);
            Strayed = null;
            if (landed == null) return nodeId;
            Strayed = new Stray(from, nodeId, landed.Value, State.Map.Wood.Place(landed.Value).Scene != null);
            // trodden now, so that the player can go on from the door of a 休息 found this way
            State = State.With(map: State.Map.Tread(from, landed.Value));
            KeepRecord();
            return landed.Value;
        }

        private const ulong StraySalt = 0x57A7UL;

        private void Remember(int nodeId)
        {
            if (!State.Map.IsWild) return;
            State = State.With(map: State.Map.Remember(nodeId));
            KeepRecord();
        }

        /// <summary>One path near <paramref name="nodeId"/> falls shut, when one can (WildRules.DrawShut).</summary>
        private void ShutPath(int nodeId, WildBlock block)
        {
            if (!State.Map.IsWild) return;
            var rng = new SeededRng(unchecked(WildRules.Seed(LayerSeed(RunSeed, State.Profile.Layer), nodeId, _walk.Count) + ShutSalt));
            WildPath path = WildRules.DrawShut(State.Map, State.CurrentNodeId, _walk, rng);
            if (path == null) return;
            State = State.With(map: State.Map.Shut(new WildShut(path, block)));
            KeepRecord();
            int from = _walk.Contains(path.From) ? path.From : path.To;
            _shutNow.Add(new PathShut(State.Map.Wood.WayTo(from, from == path.From ? path.To : path.From), from == State.CurrentNodeId, block, path));
        }

        /// <summary>After a consumable: a path it opened is no longer shut, on the record and among this walk's.</summary>
        private void KeepOpened()
        {
            if (!State.Map.IsWild) return;
            KeepRecord();
            _shutNow.RemoveAll(s => !State.Map.Record.IsShut(s.Path));
        }

        /// <summary>Keeps the path that falls shut from following the draw of what the place held.</summary>
        private const ulong ShutSalt = 0x5C0FUL;

        private IRng WildRng(int nodeId) => new SeededRng(WildRules.Seed(LayerSeed(RunSeed, State.Profile.Layer), nodeId, _walk.Count));

        /// <summary>Draws what an unknown place holds; nothing on a place already known.</summary>
        private void Reveal(int nodeId)
        {
            if (State.Map.Node(nodeId).Kind != NodeKind.Unknown) return;
            WildPlace place = State.Map.Wood.Place(nodeId);
            IReadOnlyList<WildStep> walk = Walk;
            IRng rng = WildRng(nodeId);
            LayerClock clock = State.Clock;
            EventKind? hidden = WildRules.HiddenEvent(place, State.Map.Record) ?? OwnEvent(place, clock);
            bool unseen = Unseen;
            Unseen = false;
            NodeKind kind = HidesCarving(place) ? NodeKind.Carving : hidden != null ? NodeKind.Event : State.Map.Wood.Plan.IsLine ? NodeKind.Battle : WildRules.DrawKind(State.Profile.Layer, place, walk, rng, State.Map.Nodes.Count(n => n.Kind == NodeKind.Rest), Strayed?.Landed == nodeId, clock, unseen);
            if (kind == NodeKind.Event) _wildEvents[nodeId] = hidden ?? place.Drawn.Value;
            else if (kind.IsCombat()) _met[nodeId] = WildRules.DrawEncounter(kind, State.Profile.Layer, place, walk, rng, clock);
            State = State.With(map: State.Map.Reveal(nodeId, kind));
            Remember(nodeId);
        }

        /// <summary>秘跡の彫り, until it is read once; the place is drawn like any other after that (seven_layers_v4.md §8).</summary>
        private bool HidesCarving(WildPlace place) => !CarvingTaken && State.Map.Wood.Plan.HasCarving && place.Mark == Wood.CarvingMark;

        /// <summary>True when the player must choose between rest and training first: the place turned out to be a 休息.</summary>
        private bool StopsAtDoor(int nodeId)
        {
            bool unknown = State.Map.Node(nodeId).Kind == NodeKind.Unknown;
            Reveal(nodeId);
            if (!unknown || State.Map.Node(nodeId).Kind != NodeKind.Rest) return false;
            DoorNode = nodeId;
            return true;
        }
    }

    /// <summary>A step that ended elsewhere than meant, and whether a scene drew the walker there.</summary>
    public sealed record Stray(int From, int Meant, int Landed, bool Pulled);

    /// <summary>A path that fell shut on this walk: the way it led, whether it left the place the player stood on, and what lies on it.</summary>
    public sealed record PathShut(WildWay Way, bool FromHere, WildBlock Block, WildPath Path);
}
