#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace InheritanceCore
{
    /// <summary>A 派生技 whose 伝書 is whole, and how many times it came out: 0 for one found on the road and not used yet.</summary>
    public sealed class ChainUse
    {
        public ChainUse(string chainId, int uses)
        {
            if (string.IsNullOrEmpty(chainId)) throw new InheritanceRuleException("a found chain needs its id");
            ChainId = chainId;
            Uses = Inheritance.RequireInt(uses, $"uses of {chainId}", 0);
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
            IEnumerable<KeyValuePair<string, int>>? practice = null, IEnumerable<string>? techniques = null,
            IEnumerable<string>? lapsed = null, IEnumerable<string>? lost = null, DreamRecord? dream = null, IEnumerable<string>? hints = null)
        {
            Dream = dream ?? DreamRecord.Empty;
            Found = Frozen.List(found ?? Array.Empty<ChainUse>());
            if (Found.Select(f => f.ChainId).Distinct(StringComparer.Ordinal).Count() != Found.Count)
                throw new InheritanceRuleException("a chain is found twice");
            Learned = Ids(learned, "a learned chain");
            Lineages = Ids(lineages, "a chosen lineage");
            Carried = Ids(carried, "a carried technique");
            Techniques = Ids(techniques, "a found technique");
            Hints = Ids(hints, "an incomplete 伝書").Where(id => Found.All(f => f.ChainId != id)).ToList();
            Lapsed = Ids(lapsed, "a lapsed technique");
            Lost = Ids(lost, "a lost technique");
            if (Lapsed.Any(Techniques.Contains)) throw new InheritanceRuleException("a technique is both in hand and lapsed");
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

        /// <summary>The chains whose incomplete 伝書 was found on the road (§6.1). One that is whole is not in it.</summary>
        public IReadOnlyList<string> Hints { get; }

        /// <summary>The 派生技 learned as techniques, by the chain's id, in the order they were learned.</summary>
        public IReadOnlyList<string> Learned { get; }

        /// <summary>The 流派 chosen last, the one that gives the stance first. Empty until one is chosen.</summary>
        public IReadOnlyList<string> Lineages { get; }

        /// <summary>The techniques chosen last. Empty until some are chosen.</summary>
        public IReadOnlyList<string> Carried { get; }

        /// <summary>The found basic techniques that may be used (§7.3), whichever 流派 they are of. What a 流派 starts with is not in it.</summary>
        public IReadOnlyList<string> Techniques { get; }

        /// <summary>The found ones a fall put out of use (§7.4): their names and conditions are shown, and a condition met in a fight gives one back.</summary>
        public IReadOnlyList<string> Lapsed { get; }

        /// <summary>What was in hand at the last fall: the ones 灯の石板 may let through to the life after it. Empty after a return.</summary>
        public IReadOnlyList<string> Lost { get; }

        /// <summary>石板のかけら.</summary>
        public int Shards { get; }

        /// <summary>How many times each technique was used, by its id (§6.2); one never used is not in it.</summary>
        public IReadOnlyDictionary<string, int> Practice { get; }

        /// <summary>The explorer's 灰の夢.</summary>
        public DreamRecord Dream { get; }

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
            return With(found: found);
        }

        /// <summary>The record with the whole 伝書 of a chain.</summary>
        public CommandRecord WithScroll(string chainId) =>
            Found.Any(f => f.ChainId == chainId) ? this : With(found: Found.Append(new ChainUse(chainId, 0)));

        /// <summary>The record with the incomplete 伝書 of a chain.</summary>
        public CommandRecord WithHint(string chainId) => Hints.Contains(chainId) ? this : With(hints: Hints.Append(chainId));

        /// <summary>The record with each of these techniques used once more; one named twice was used twice.</summary>
        public CommandRecord WithPractice(IEnumerable<string> commandIds)
        {
            var counts = Practice.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);
            foreach (string id in commandIds) counts[id] = (counts.TryGetValue(id, out int n) ? n : 0) + 1;
            return With(practice: counts);
        }

        public CommandRecord WithLearned(string chainId) => With(learned: Learned.Append(chainId));

        public CommandRecord WithChoice(IEnumerable<string> lineages, IEnumerable<string> carried) =>
            With(lineages: lineages, carried: carried);

        public CommandRecord WithShards(int shards) => With(shards: shards);

        public CommandRecord WithDream(DreamRecord dream) => With(dream: dream);

        /// <summary>Lights the next mark of a column of 灯の石板 for its 灯 and its 石板のかけら.</summary>
        public CommandRecord LightMark(StoneColumn column)
        {
            MarkRefusal no = Dream.WhyNot(column, Shards);
            if (no != MarkRefusal.None) throw new InheritanceRuleException($"the mark cannot be lit: {no}");
            return With(shards: Shards - LanternStone.CostOf(Dream.Lit[(int)column]).Shards, dream: Dream.Kindle(column));
        }

        /// <summary>The record with a technique found, or a lapsed one given back. It joins the ones carried where <paramref name="carry"/> says there is room.</summary>
        public CommandRecord WithTechnique(string commandId, bool carry) =>
            With(carried: carry && !Carried.Contains(commandId) ? Carried.Append(commandId) : Carried, techniques: Techniques.Append(commandId), lapsed: Lapsed.Where(id => id != commandId));

        /// <summary>
        /// The record after a fall (§7.4): every found technique lapses. When no more were in hand than 灯の石板 lets through,
        /// those stay without being chosen.
        /// </summary>
        public CommandRecord AfterFall(int keeps)
        {
            var fallen = With(techniques: Array.Empty<string>(), lapsed: Lapsed.Concat(Techniques), lost: Techniques, dream: Dream.Arrived());
            return Techniques.Count <= keeps ? fallen.Keeping(Techniques, keeps) : fallen;
        }

        public CommandRecord AfterReturn() => With(lost: Array.Empty<string>());

        /// <summary>The record with these of <see cref="Lost"/> in hand again in place of those chosen before.</summary>
        public CommandRecord Keeping(IReadOnlyCollection<string> commandIds, int keeps)
        {
            if (commandIds.Count > keeps || !commandIds.All(Lost.Contains)) throw new InheritanceRuleException("these techniques cannot be kept");
            return With(techniques: commandIds, lapsed: Lapsed.Concat(Techniques).Where(id => !commandIds.Contains(id)));
        }

        private CommandRecord With(IEnumerable<ChainUse>? found = null, IEnumerable<string>? learned = null, IEnumerable<string>? lineages = null,
            IEnumerable<string>? carried = null, int? shards = null, IEnumerable<KeyValuePair<string, int>>? practice = null,
            IEnumerable<string>? techniques = null, IEnumerable<string>? lapsed = null, IEnumerable<string>? lost = null, DreamRecord? dream = null, IEnumerable<string>? hints = null) =>
            new CommandRecord(found ?? Found, learned ?? Learned, lineages ?? Lineages, carried ?? Carried, shards ?? Shards, practice ?? Practice,
                techniques ?? Techniques, lapsed ?? Lapsed, lost ?? Lost, dream ?? Dream, hints ?? Hints);

        public JsonObject ToJson()
        {
            var practice = new JsonObject();
            foreach (var used in Practice.OrderBy(p => p.Key, StringComparer.Ordinal)) practice[used.Key] = used.Value;
            var json = new JsonObject
            {
                ["Found"] = Found.Select(f => (object?)new JsonObject { ["Chain"] = f.ChainId, ["Uses"] = f.Uses }).ToList(),
                ["Learned"] = Learned.Cast<object?>().ToList(),
                ["Lineages"] = Lineages.Cast<object?>().ToList(),
                ["Carried"] = Carried.Cast<object?>().ToList(),
                ["Shards"] = Shards,
                ["Practice"] = practice,
                ["Techniques"] = Techniques.Cast<object?>().ToList(),
                ["Lapsed"] = Lapsed.Cast<object?>().ToList(),
                ["Lost"] = Lost.Cast<object?>().ToList(),
            };
            // Only when there is one, so a record without it reads and writes as before.
            if (Hints.Count > 0) json["Hints"] = Hints.Cast<object?>().ToList();
            if (!Dream.IsEmpty) json["Dream"] = Dream.ToJson();
            return json;
        }

        /// <summary>A saved record. Absent or null: null, an explorer of the card battle. A save from before the uses were counted, before techniques were found or before a fall made them lapse, has none.</summary>
        public static CommandRecord? FromJson(object? json)
        {
            if (Js.IsNullish(json)) return null;
            if (!(json is JsonObject)) throw new InheritanceRuleException("bad save: the command record");
            IEnumerable<string> Strings(string key) => Js.List(Js.Get(json, key), key).Select(id =>
                id is string s ? s : throw new InheritanceRuleException($"bad save: {key}"));
            IEnumerable<string>? Later(string key) => Js.IsNullish(Js.Get(json, key)) ? null : Strings(key);
            return new CommandRecord(
                Js.List(Js.Get(json, "Found"), "found chains").Select(f => Js.Get(f, "Chain") is string id
                    ? new ChainUse(id, Js.RequireInt(Js.Get(f, "Uses"), $"uses of {id}", 0))
                    : throw new InheritanceRuleException("bad save: a found chain")),
                Strings("Learned"), Strings("Lineages"), Strings("Carried"),
                Js.RequireInt(Js.Get(json, "Shards"), "shards", 0),
                (Js.Get(json, "Practice") as JsonObject)?.Select(p => new KeyValuePair<string, int>(p.Key, Js.RequireInt(p.Value, $"uses of {p.Key}", 1))),
                Later("Techniques"), Later("Lapsed"), Later("Lost"), DreamRecord.FromJson(Js.Get(json, "Dream")), Later("Hints"));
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
