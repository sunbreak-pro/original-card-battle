using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCore
{
    /// <summary>Which part of the wood a place lies in: each part leans toward its own finds and dwellers.</summary>
    public enum WildQuarter
    {
        /// <summary>Broad-leaved, full of mushrooms: meals and 茸の小人.</summary>
        West,

        /// <summary>Firs over old arms: 竜兵 and heavy chests.</summary>
        East,

        /// <summary>Wet ground: springs and 森のスライム.</summary>
        South,

        /// <summary>The thin wood round the entry and the middle: no lean.</summary>
        Middle,
    }

    /// <summary>One place of a fixed map. A <paramref name="DeadEnd"/> has one way in and no way on.</summary>
    public sealed record WildPlace(int Id, int Row, WildQuarter Quarter, bool DeadEnd);

    /// <summary>
    /// The map of a layer whose places and paths are the same on every visit (2026-12-29 Koudai-san). What waits in a
    /// place is <see cref="NodeKind.Unknown"/> until the player enters it, and is drawn then from what the life has done
    /// on the layer so far (<see cref="WildRules"/>). Only the entry's fight, the boss and a trace stand from the start.
    /// Layer 1 has one; the other layers keep MapGenerator's.
    /// </summary>
    public static class WildMap
    {
        private const WildQuarter W = WildQuarter.West, E = WildQuarter.East, S = WildQuarter.South, M = WildQuarter.Middle;

        private static readonly WildPlace[] FirstLayer =
        {
            new WildPlace(0, 0, M, false),
            new WildPlace(1, 1, W, false), new WildPlace(2, 1, E, false),
            new WildPlace(3, 2, W, false), new WildPlace(4, 2, M, false), new WildPlace(5, 2, M, false), new WildPlace(6, 2, E, false),
            new WildPlace(7, 3, W, false), new WildPlace(8, 3, W, false), new WildPlace(9, 3, M, false), new WildPlace(10, 3, E, false), new WildPlace(11, 3, E, false),
            new WildPlace(12, 4, W, false), new WildPlace(13, 4, M, false), new WildPlace(14, 4, E, false), new WildPlace(15, 4, S, false),
            new WildPlace(16, 5, S, true), new WildPlace(17, 5, S, false), new WildPlace(18, 5, S, false), new WildPlace(19, 5, E, true),
            new WildPlace(20, 6, S, false),
        };

        private static readonly (int From, int To)[] FirstLayerPaths =
        {
            (0, 1), (0, 2), (1, 3), (1, 4), (2, 5), (2, 6), (3, 7), (3, 8), (4, 9), (5, 9), (5, 10), (6, 10), (6, 11),
            (7, 12), (8, 12), (8, 13), (9, 13), (9, 15), (10, 14), (11, 14), (12, 16), (12, 17), (13, 17), (14, 18), (14, 19),
            (15, 18), (17, 20), (18, 20),
        };

        /// <summary>The dead end a trace stands on, off every route to the boss.</summary>
        public const int TracePlace = 16;

        public static bool Has(int layer) => layer == 1;

        /// <summary>A layer's fixed places, by id. Empty for a layer without a fixed map.</summary>
        public static IReadOnlyList<WildPlace> Places(int layer) => Has(layer) ? FirstLayer : Array.Empty<WildPlace>();

        /// <summary>The layer's map as it stands on arrival. The seed does not move a place: it is kept for the draws.</summary>
        public static LayerMap Of(int layer, ulong seed, bool trace = false)
        {
            if (!Has(layer)) throw new ArgumentOutOfRangeException(nameof(layer), layer, "the layer has no fixed map");
            int last = FirstLayer.Max(p => p.Row);
            var nodes = FirstLayer.Select(p => new MapNode(
                p.Id, p.Row, FirstLayer.Count(q => q.Row == p.Row && q.Id < p.Id),
                p.Row == 0 ? NodeKind.Battle : p.Row == last ? NodeKind.Boss : trace && p.Id == TracePlace ? NodeKind.Trace : NodeKind.Unknown)).ToList();
            var edges = FirstLayer.ToDictionary(p => p.Id,
                p => (IReadOnlyList<int>)FirstLayerPaths.Where(e => e.From == p.Id).Select(e => e.To).ToList());
            return new LayerMap(layer, seed, nodes, edges, wild: true);
        }
    }
}
