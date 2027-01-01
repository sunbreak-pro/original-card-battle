using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using CommandCore;

namespace Depiction.Bridge
{
    /// <summary>What a command battle is fought with (command_battle_v1 §2, §6, §7): the 流派, its stance and techniques, and the chains found so far.</summary>
    public sealed class CommandKit
    {
        public CommandKit(IReadOnlyList<string> lineages, IReadOnlyList<string> commands, IEnumerable<string> known = null, IReadOnlyDictionary<string, int> ranks = null)
        {
            if (lineages == null || lineages.Count == 0) throw new ArgumentException("A command battle has a lineage.", nameof(lineages));
            Lineages = lineages;
            Commands = commands ?? throw new ArgumentNullException(nameof(commands));
            Known = new HashSet<string>(known ?? Array.Empty<string>(), StringComparer.Ordinal);
            Ranks = ranks;
        }

        /// <summary>The 流派 with the techniques it starts with.</summary>
        public static CommandKit Of(string lineage, IEnumerable<string> known = null) =>
            new CommandKit(new[] { lineage }, LineageCatalog.DeckOf(LineageCatalog.Get(lineage)), known);

        /// <summary>Every 流派 by id and name, for a screen that offers them.</summary>
        public static IReadOnlyList<(string Id, string Name)> All => LineageCatalog.All.Select(l => (l.Id, l.Name)).ToList();

        public static bool IsLineage(string id) => LineageCatalog.All.Any(l => l.Id == id);

        public IReadOnlyList<string> Lineages { get; }
        public IReadOnlyList<string> Commands { get; }
        public IReadOnlyCollection<string> Known { get; }

        /// <summary>段 by technique id; null for none.</summary>
        public IReadOnlyDictionary<string, int> Ranks { get; }

        public CommandStance Stance => LineageCatalog.Get(Lineages[0]).Stance;

        /// <summary>This kit once the chains a battle set off are found.</summary>
        public CommandKit After(IEnumerable<BattleEvent> history) =>
            new CommandKit(Lineages, Commands, Known.Concat(history.OfType<ChainSetOff>().Select(c => c.Chain.Id)), Ranks);
    }
}
