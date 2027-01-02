// 旅の拠点 as its scene sees it (CAMP_FACILITIES_DESIGN.md §7.9): 最初の拠点 over the lair, and 石段の踊り場 at the head of each layer under it.
// Nothing is ruled here; every refusal is Expedition's or the session's.
using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCore;
using Exploration;
using Exploration.Bridge;
using InheritanceCore;

namespace Trial.Bridge
{
    public sealed class CampStay
    {
        private readonly RecordedExpedition _run;

        public CampStay(RecordedExpedition run) => _run = run ?? throw new ArgumentNullException(nameof(run));

        private ExplorationSession Session => _run.Raw.Session;
        private ExplorationState State => Session.State;

        public bool IsFirst => Session.IsFirstCamp;
        /// <summary>The layer whose place this one is painted as.</summary>
        public int Backdrop => State.Profile.BackdropLayer;
        public DreamRecord Dream => _run.Raw.TechniqueRecord.Dream;
        public int Hp => State.Hp;
        public int MaxHp => State.MaxHp;
        public int Stamina => State.Stamina;
        public int MaxStamina => State.MaxStamina;

        /// <summary>The names of what the run carries now, the tools first.</summary>
        public IReadOnlyList<string> Carried => State.Loadout.Tools.Concat(State.Loadout.Consumables).Select(i => ExplorationText.ItemName(i.Id)).ToList();

        public void Pack(IReadOnlyList<string> tools, IReadOnlyList<string> consumables) => Did(_run.PackSupplies(tools, consumables));

        public int SuppliesLeft => Math.Max(0, _run.SuppliesLeft);
        public bool HasRoom => State.Loadout.Consumables.Count < RunLoadout.ConsumableSlots;
        public void Stock(string itemId) => Did(_run.StockSupply(itemId));

        /// <summary>The enemies of which a move can still be read, and how many moves are still read here.</summary>
        public IReadOnlyList<string> Readable => DreamRules.Readable(_run.Raw.Moves);

        public int ReadsLeft => _run.CanReadMove ? Dream.ReadsPerCamp - Dream.Reads : 0;
        public void Read(string enemyId) => Did(_run.ReadMove(enemyId));

        public IReadOnlyList<int> ScenesInSight => Session.ScenesInSight;
        public int Overlooked => Session.Overlooked;
        public EventKind? OverlookedEvent => Overlooked < 0 ? null : Session.EventAt(Overlooked);
        public void Overlook(int nodeId) => Did(_run.Overlook(nodeId));

        public bool SawBossWay => Session.SawBossWay;
        public bool CanSeeBossWay => Session.CanSeeBossWay;
        public void SeeBossWay() => Did(_run.SeeBossWay());

        public string NameOf(int nodeId) => WildText.MarkName(State.Map.Wood, nodeId);

        /// <summary>The way a place lies from the entry, as one of the eight.</summary>
        public string WayTo(int nodeId) => WildText.Toward(State.Map.Wood, State.Map.EntryId, nodeId);

        public string BossWay => WayTo(State.Map.Nodes.First(n => n.Kind == NodeKind.Boss).Id);

        private static void Did(bool done)
        {
            if (!done) throw new InvalidOperationException("the camp does not allow this now");
        }
    }
}
