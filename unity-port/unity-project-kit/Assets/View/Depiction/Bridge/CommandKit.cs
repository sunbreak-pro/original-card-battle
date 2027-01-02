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
        public CommandKit(IReadOnlyList<string> lineages, IReadOnlyList<string> commands, IEnumerable<string> known = null, IReadOnlyDictionary<string, int> ranks = null,
            IReadOnlyDictionary<string, int> uses = null, IReadOnlyList<string> seats = null,
            int slots = CommandRules.AllSlots, IEnumerable<string> chains = null)
        {
            if (lineages == null || lineages.Count == 0) throw new ArgumentException("A command battle has a lineage.", nameof(lineages));
            Lineages = lineages;
            Commands = commands ?? throw new ArgumentNullException(nameof(commands));
            Known = new HashSet<string>(known ?? Array.Empty<string>(), StringComparer.Ordinal);
            Ranks = ranks;
            Seats = seats;
            Slots = slots;
            Chains = chains == null ? null : new HashSet<string>(chains, StringComparer.Ordinal);
            Uses = uses ?? (ranks == null ? new Dictionary<string, int>() : null);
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

        /// <summary>How many of the twelve places are open.</summary>
        public int Slots { get; }

        /// <summary>The chains whose 伝書 is at hand, which alone go off; null for all.</summary>
        public IReadOnlyCollection<string> Chains { get; }

        /// <summary>The technique in each of the board's twelve places (CommandSeats), null for an empty one. Null: each role in its own four.</summary>
        public IReadOnlyList<string> Seats { get; }

        /// <summary>Fixed 段 by technique id; null for 段 that grow with <see cref="Uses"/>.</summary>
        public IReadOnlyDictionary<string, int> Ranks { get; }

        /// <summary>Uses so far by technique id (command_battle_v1 §6.2); null where <see cref="Ranks"/> are given.</summary>
        public IReadOnlyDictionary<string, int> Uses { get; }

        /// <summary>What 灯の石板 gives each fight, or null.</summary>
        public BattleBoons Boons { get; private set; }

        public CommandKit With(BattleBoons boons) => new CommandKit(Lineages, Commands, Known, Ranks, Uses, Seats, Slots, Chains) { Boons = boons };

        public CommandStance Stance => LineageCatalog.Get(Lineages[0]).Stance;

        /// <summary>This kit once the chains a battle set off are found and its techniques counted.</summary>
        public CommandKit After(IEnumerable<BattleEvent> history)
        {
            List<BattleEvent> events = history.ToList();
            Dictionary<string, int> uses = Uses?.ToDictionary(u => u.Key, u => u.Value, StringComparer.Ordinal);
            if (uses != null)
                foreach (CommandUsed used in events.OfType<CommandUsed>()) uses[used.Command.Id] = (uses.TryGetValue(used.Command.Id, out int n) ? n : 0) + 1;
            return new CommandKit(Lineages, Commands, Known.Concat(events.OfType<ChainSetOff>().Select(c => c.Chain.Id)), Ranks, uses, Seats, Slots, Chains) { Boons = Boons };
        }
    }
}
