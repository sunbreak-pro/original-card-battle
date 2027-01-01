#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace InheritanceCore
{
    /// <summary>A 派生技 that was found, and how many times it came out.</summary>
    public sealed class ChainUse
    {
        public ChainUse(string chainId, int uses)
        {
            if (string.IsNullOrEmpty(chainId)) throw new InheritanceRuleException("a found chain needs its id");
            ChainId = chainId;
            Uses = Inheritance.RequireInt(uses, $"uses of {chainId}", 1);
        }

        public string ChainId { get; }

        public int Uses { get; }
    }

    /// <summary>
    /// What an explorer of the command battle keeps from fight to fight and through a fall (command_battle_v1.md §6, §6.1
    /// and §7). The ids are CommandCore's; this assembly does not know them, so whoever reads the record skips one that
    /// its build no longer has.
    /// </summary>
    public sealed class CommandRecord
    {
        public CommandRecord(IEnumerable<ChainUse>? found = null, IEnumerable<string>? learned = null,
            IEnumerable<string>? lineages = null, IEnumerable<string>? carried = null, int shards = 0,
            IEnumerable<KeyValuePair<string, int>>? practice = null, IEnumerable<string>? techniques = null)
        {
            Found = Frozen.List(found ?? Array.Empty<ChainUse>());
            if (Found.Select(f => f.ChainId).Distinct(StringComparer.Ordinal).Count() != Found.Count)
                throw new InheritanceRuleException("a chain is found twice");
            Learned = Ids(learned, "a learned chain");
            Lineages = Ids(lineages, "a chosen lineage");
            Carried = Ids(carried, "a carried technique");
            Techniques = Ids(techniques, "a found technique");
            Shards = Inheritance.RequireInt(shards, "shards", 0);
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var used in practice ?? Array.Empty<KeyValuePair<string, int>>())
            {
                if (string.IsNullOrEmpty(used.Key)) throw new InheritanceRuleException("a used technique needs its id");
                counts.Add(used.Key, Inheritance.RequireInt(used.Value, $"uses of {used.Key}", 1));
            }
            Practice = counts;
        }

        /// <summary>The record of an explorer who has not fought yet.</summary>
        public static CommandRecord Empty { get; } = new CommandRecord();

        /// <summary>The 派生技 found, in the order they were found.</summary>
        public IReadOnlyList<ChainUse> Found { get; }

        /// <summary>The 派生技 learned as techniques, by the chain's id, in the order they were learned.</summary>
        public IReadOnlyList<string> Learned { get; }

        /// <summary>The 流派 chosen last, the one that gives the stance first. Empty until one is chosen.</summary>
        public IReadOnlyList<string> Lineages { get; }

        /// <summary>The techniques chosen last. Empty until some are chosen.</summary>
        public IReadOnlyList<string> Carried { get; }

        /// <summary>The basic techniques found on the road (§7.3), in that order, whichever 流派 they are of. What a 流派 starts with is not in it.</summary>
        public IReadOnlyList<string> Techniques { get; }

        /// <summary>石板のかけら.</summary>
        public int Shards { get; }

        /// <summary>How many times each technique was used, by its id (§6.2); one never used is not in it.</summary>
        public IReadOnlyDictionary<string, int> Practice { get; }

        public int UsesOf(string chainId) => Found.FirstOrDefault(f => f.ChainId == chainId)?.Uses ?? 0;

        /// <summary>The record with each of these chains out once more; one named twice came out twice.</summary>
        public CommandRecord WithUses(IEnumerable<string> chainIds)
        {
            var found = Found.ToList();
            foreach (string id in chainIds)
            {
                int at = found.FindIndex(f => f.ChainId == id);
                if (at < 0) found.Add(new ChainUse(id, 1));
                else found[at] = new ChainUse(id, found[at].Uses + 1);
            }
            return new CommandRecord(found, Learned, Lineages, Carried, Shards, Practice, Techniques);
        }

        /// <summary>The record with each of these techniques used once more; one named twice was used twice.</summary>
        public CommandRecord WithPractice(IEnumerable<string> commandIds)
        {
            var counts = Practice.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);
            foreach (string id in commandIds) counts[id] = (counts.TryGetValue(id, out int n) ? n : 0) + 1;
            return new CommandRecord(Found, Learned, Lineages, Carried, Shards, counts, Techniques);
        }

        public CommandRecord WithLearned(string chainId) => new CommandRecord(Found, Learned.Concat(new[] { chainId }), Lineages, Carried, Shards, Practice, Techniques);

        public CommandRecord WithChoice(IEnumerable<string> lineages, IEnumerable<string> carried) =>
            new CommandRecord(Found, Learned, lineages, carried, Shards, Practice, Techniques);

        public CommandRecord WithShards(int shards) => new CommandRecord(Found, Learned, Lineages, Carried, shards, Practice, Techniques);

        /// <summary>The record with a technique found. It joins the ones carried where <paramref name="carry"/> says there is room.</summary>
        public CommandRecord WithTechnique(string commandId, bool carry) =>
            new CommandRecord(Found, Learned, Lineages, carry ? Carried.Concat(new[] { commandId }) : Carried, Shards, Practice, Techniques.Concat(new[] { commandId }));

        public JsonObject ToJson()
        {
            var practice = new JsonObject();
            foreach (var used in Practice.OrderBy(p => p.Key, StringComparer.Ordinal)) practice[used.Key] = used.Value;
            return new JsonObject
            {
                ["Found"] = Found.Select(f => (object?)new JsonObject { ["Chain"] = f.ChainId, ["Uses"] = f.Uses }).ToList(),
                ["Learned"] = Learned.Cast<object?>().ToList(),
                ["Lineages"] = Lineages.Cast<object?>().ToList(),
                ["Carried"] = Carried.Cast<object?>().ToList(),
                ["Shards"] = Shards,
                ["Practice"] = practice,
                ["Techniques"] = Techniques.Cast<object?>().ToList(),
            };
        }

        /// <summary>A saved record. Absent or null: null, an explorer of the card battle. A save from before the uses were counted, or before techniques were found, has none.</summary>
        public static CommandRecord? FromJson(object? json)
        {
            if (Js.IsNullish(json)) return null;
            if (!(json is JsonObject)) throw new InheritanceRuleException("bad save: the command record");
            IEnumerable<string> Strings(string key) => Js.List(Js.Get(json, key), key).Select(id =>
                id is string s ? s : throw new InheritanceRuleException($"bad save: {key}"));
            return new CommandRecord(
                Js.List(Js.Get(json, "Found"), "found chains").Select(f => Js.Get(f, "Chain") is string id
                    ? new ChainUse(id, Js.RequireInt(Js.Get(f, "Uses"), $"uses of {id}", 1))
                    : throw new InheritanceRuleException("bad save: a found chain")),
                Strings("Learned"), Strings("Lineages"), Strings("Carried"),
                Js.RequireInt(Js.Get(json, "Shards"), "shards", 0),
                (Js.Get(json, "Practice") as JsonObject)?.Select(p => new KeyValuePair<string, int>(p.Key, Js.RequireInt(p.Value, $"uses of {p.Key}", 1))),
                Js.IsNullish(Js.Get(json, "Techniques")) ? null : Strings("Techniques"));
        }

        private static IReadOnlyList<string> Ids(IEnumerable<string>? ids, string what)
        {
            var list = Frozen.List(ids ?? Array.Empty<string>());
            if (list.Any(string.IsNullOrEmpty)) throw new InheritanceRuleException($"{what} needs its id");
            if (list.Distinct(StringComparer.Ordinal).Count() != list.Count) throw new InheritanceRuleException($"{what} is there twice");
            return list;
        }
    }
}
