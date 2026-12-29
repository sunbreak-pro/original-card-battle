// The session's half of a fixed map (DungeonCore.WildMap, 2026-12-29 Koudai-san): it keeps the walk of the layer, and
// draws what a place holds as the player enters it (WildRules). On a generated map nothing here acts.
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
            return new WildStep(id, State.Map.Node(id).Kind, done?.Kind, done != null && done.Accepted, met?.EnemyIds.ToList());
        }).ToList();

        /// <summary>
        /// The fight behind a combat node: the one met there, or the one the node's seed draws. Null when the node holds no
        /// fight, and for a place of a fixed map whose fight is not known before it is entered.
        /// </summary>
        public Encounter EncounterOf(MapNode node)
        {
            if (node == null || !node.Kind.IsCombat()) return null;
            if (_met.TryGetValue(node.Id, out Encounter met)) return met;
            int layer = State.Profile.Layer;
            return LayerEncounters.Pick(node.Kind, layer, new SeededRng(EncounterSeed(RunSeed, layer, node.Id)));
        }

        private void ClearWalk()
        {
            _walk.Clear();
            _met.Clear();
            _wildEvents.Clear();
            DoorNode = None;
        }

        private WildPlace PlaceOf(int nodeId) => WildMap.Places(State.Profile.Layer).First(p => p.Id == nodeId);

        private IRng WildRng(int nodeId) => new SeededRng(WildRules.Seed(LayerSeed(RunSeed, State.Profile.Layer), nodeId, _walk.Count));

        /// <summary>Draws what an unknown place holds; nothing on a place already known.</summary>
        private void Reveal(int nodeId)
        {
            if (State.Map.Node(nodeId).Kind != NodeKind.Unknown) return;
            WildPlace place = PlaceOf(nodeId);
            IReadOnlyList<WildStep> walk = Walk;
            IRng rng = WildRng(nodeId);
            NodeKind kind = WildRules.DrawKind(place, walk, rng);
            if (kind == NodeKind.Event) _wildEvents[nodeId] = WildRules.DrawEvent(State.Profile.Layer, place, walk, rng);
            else if (kind.IsCombat()) _met[nodeId] = WildRules.DrawEncounter(kind, State.Profile.Layer, place, walk, rng);
            State = State.With(map: State.Map.Reveal(nodeId, kind));
        }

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
}
