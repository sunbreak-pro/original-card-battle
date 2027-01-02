// 旅の拠点 as its scene sees it (CAMP_FACILITIES_DESIGN.md §7.9): 最初の拠点 before the wood, and 石段の踊り場 at the head of each layer under it.
// Nothing is ruled here; every refusal is Expedition's or the session's.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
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

        /// <summary>What the run carries now, by id.</summary>
        public IReadOnlyList<string> Tools => State.Loadout.Tools.Select(i => i.Id).ToList();
        public IReadOnlyList<string> Consumables => State.Loadout.Consumables.Select(i => i.Id).ToList();
        public int ToolSlots => State.Loadout.ToolSlotCount;

        public void Pack(IReadOnlyList<string> tools, IReadOnlyList<string> consumables) => Did(_run.PackSupplies(tools, consumables));

        public int SuppliesLeft => Math.Max(0, _run.SuppliesLeft);
        public bool HasRoom => State.Loadout.Consumables.Count < RunLoadout.ConsumableSlots;
        public void Stock(string itemId) => Did(_run.StockSupply(itemId));

        /// <summary>The enemies of which a move can still be read, and how many moves are still read here.</summary>
        public IReadOnlyList<string> Readable => DreamRules.Readable(_run.Raw.Moves);

        public bool HasMet => _run.Raw.Moves.Count > 0;

        public int ReadsLeft => _run.CanReadMove ? DreamRecord.ReadsPerCamp - Dream.Reads : 0;
        public void Read(string enemyId) => Did(_run.ReadMove(enemyId));

        /// <summary>How many of an enemy's moves the journal holds, of how many.</summary>
        public (int Seen, int All) MovesOf(string enemyId)
        {
            int all = Enemies.ById(enemyId).Actions.Count;
            return (all - DreamRules.Unread(_run.Raw.Moves, enemyId).Count, all);
        }

        /// <summary>The move of an enemy <see cref="Read"/> wrote down last.</summary>
        public EnemyActionDef LastReadOf(string enemyId) => Enemies.ById(enemyId).Actions[_run.Raw.Moves[enemyId].Last()];

        public IReadOnlyList<string> EmbersWaiting => _run.EmbersWaiting;

        /// <summary>Exchanges the 火種 held longest for an item.</summary>
        public void Trade(EmberGift gift) => Did(_run.TradeEmber(EmbersWaiting[0], gift));

        public IReadOnlyList<int> ScenesInSight => Session.ScenesInSight;
        public int Overlooked => Session.Overlooked;
        public EventKind? OverlookedEvent => Overlooked < 0 ? null : Session.EventAt(Overlooked);
        public void Overlook(int nodeId) => Did(_run.Overlook(nodeId));

        public bool SawBossWay => Session.SawBossWay;
        public bool CanSeeBossWay => Session.CanSeeBossWay;
        public void SeeBossWay() => Did(_run.SeeBossWay());

        /// <summary>The large picture of a place, by its path under Resources.</summary>
        public string PictureOf(int nodeId) => MapArt.ForLayer(Backdrop).Large(State.Map.Wood.Place(nodeId).Mark);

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
