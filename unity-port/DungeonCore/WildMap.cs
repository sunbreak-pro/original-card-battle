using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCore
{
    /// <summary>
    /// The map of a layer that is a <see cref="Wood"/>. What waits in a place is <see cref="NodeKind.Unknown"/> until the
    /// player enters it, and is drawn then from what the life has done on the layer so far (<see cref="WildRules"/>). Only
    /// the entry's fight, the boss, a trace and the rests found on an earlier walk stand from the start. The carving of layer 2
    /// is a place like the others until it is entered (<see cref="Wood.CarvingMark"/>).
    /// </summary>
    public static class WildMap
    {
        /// <summary>
        /// The layer's map as it stands on arrival. <paramref name="seed"/> is kept for the life's draws;
        /// <paramref name="record"/> is the wood walked before, as the last fall there left it, or null for one grown from the same seed. A trace stands
        /// over a rest found on its place. A record of another picture is another region's wood, so it is left aside.
        /// </summary>
        public static LayerMap Of(LayerProfile profile, ulong seed, WoodRecord? record = null, bool trace = false)
        {
            WoodPlan plan = WoodPlan.Of(profile);
            if (record == null || record.Picture != plan.Picture) record = new WoodRecord(seed, picture: plan.Picture);
            Wood wood = record.Stand(plan);
            NodeKind KindOf(WildPlace p) =>
                p.Row == 0 ? NodeKind.Battle
                : p.Row == plan.BossRow ? NodeKind.Boss
                : trace && p.Id == wood.TracePlace ? NodeKind.Trace
                : record.KindAt(p.Id) == NodeKind.Rest ? NodeKind.Rest
                : NodeKind.Unknown;
            var nodes = wood.Places.Select(p => new MapNode(p.Id, p.Row, wood.Places.Count(q => q.Row == p.Row && q.Id < p.Id), KindOf(p))).ToList();
            return new LayerMap(profile.Layer, seed, nodes, EdgesOf(wood, record), wood, record);
        }

        /// <summary>A shared layer's map.</summary>
        public static LayerMap Of(int layer, ulong seed, WoodRecord? record = null, bool trace = false) => Of(Lair.Of(layer), seed, record, trace);

        internal static IReadOnlyDictionary<int, IReadOnlyList<int>> EdgesOf(Wood wood, WoodRecord record) =>
            wood.Places.ToDictionary(p => p.Id,
                p => (IReadOnlyList<int>)wood.Paths.Where(e => e.From == p.Id && !record.IsShut(e)).Select(e => e.To)
                    .Concat(record.Trodden.Where(e => e.From == p.Id).Select(e => e.To)).ToList());
    }
}
