#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using BattleCore;
using DungeonCore;

// The lineage as immutable C# types: the JS keeps it as plain, deep-frozen JSON objects
// (core/inheritance/Inheritance.js). Every type here has readonly properties and returns a new copy
// from its With-methods; lists are read-only views. ToJson() writes each in the JS's key order, so a
// lineage serialises byte for byte as JSON.stringify writes the JS lineage (LineageJson.cs).
namespace InheritanceCore
{
    /// <summary>Raised when a caller asks for something the inheritance rules do not allow.</summary>
    // js: core/inheritance/Inheritance.js:17
    public sealed class InheritanceRuleException : Exception
    {
        public InheritanceRuleException(string message) : base(message)
        {
        }
    }

    /// <summary>
    /// How a life ended (dungeon_exploration_v4.md §6.9). The values are RunPhase's member names, so a
    /// finished ExplorationState's Phase maps straight onto one.
    /// </summary>
    // js: core/inheritance/Inheritance.js:28
    public enum LifeEnding
    {
        /// <summary>
        /// 瘴気死. The gauge left the exploration (#888) and no life ends this way any more, but lineages saved before
        /// still hold it (dungeon_exploration_v4.md §7.9): it reads, and counts as a death.
        /// </summary>
        MiasmaDeath,
        Fallen,
        Completed,
        Survived,

        /// <summary>期限切れ: the calendar ran out while the life was in the lair (RunPhase.Expired).</summary>
        Expired,
    }

    /// <summary>What a trace holds (concept-v3.md §8.3 / §14, tier1-core.md R1-10 / R1-12).</summary>
    // js: core/inheritance/Inheritance.js:31
    public enum CandidateKind
    {
        Card,
        EnemyPage,
        DungeonPage,
        Scribble,
    }

    /// <summary>The player's own knowledge, kept across lives (R-01, R-18, R-20).</summary>
    public sealed class PlayerKnowledge
    {
        public PlayerKnowledge(bool carvingTaken = false, bool rootDefeated = false, WoodRecords? woods = null)
        {
            CarvingTaken = carvingTaken;
            RootDefeated = rootDefeated;
            Woods = woods ?? WoodRecords.None;
        }

        /// <summary>The layer-two carving was read: layer 2 shows 龍神の秘跡 from now on.</summary>
        public bool CarvingTaken { get; }

        /// <summary>歪みの根 was defeated once (the out-of-game unlock of 根の裂け目).</summary>
        public bool RootDefeated { get; }

        /// <summary>
        /// The layers' maps as the last life there left them (dungeon_exploration_v4.md §3.4): the next life finds the same wood
        /// with what was written on it, a little changed when that life fell. A layer nobody has reached has none.
        /// </summary>
        public WoodRecords Woods { get; }

        public PlayerKnowledge With(bool? carvingTaken = null, bool? rootDefeated = null) =>
            new PlayerKnowledge(carvingTaken ?? CarvingTaken, rootDefeated ?? RootDefeated, Woods);

        public PlayerKnowledge WithWoods(WoodRecords woods) => new PlayerKnowledge(CarvingTaken, RootDefeated, woods);

        /// <summary>Wood and Woods are the C#'s own keys, written only when there are some, so a lineage without them stays the JS's byte for byte.</summary>
        public JsonObject ToJson()
        {
            var o = new JsonObject
            {
                ["CarvingTaken"] = CarvingTaken,
                ["RootDefeated"] = RootDefeated,
            };
            WoodsToJson(o, Woods, "Wood", "Woods");
            return o;
        }

        /// <summary>
        /// Layer 1's record under <paramref name="first"/>, where it stood before the other layers had any, and theirs in a
        /// list under <paramref name="deeper"/>. Neither key is written when there is nothing to keep.
        /// </summary>
        public static void WoodsToJson(JsonObject o, WoodRecords woods, string first, string deeper)
        {
            if (woods.Of(1) is WoodRecord wood) o[first] = WoodToJson(wood);
            var rows = new List<object?>();
            foreach (int layer in woods.Layers.Where(l => l != 1))
            {
                WoodRecord record = woods.Of(layer)!;
                JsonObject row = WoodToJson(record);
                row["Layer"] = layer;
                row["Picture"] = record.Picture;
                rows.Add(row);
            }
            if (rows.Count > 0) o[deeper] = rows;
        }

        public static WoodRecords WoodsFromJson(object? json, string first, string deeper)
        {
            WoodRecords woods = WoodRecords.None.With(1, WoodFromJson(Js.Get(json, first)));
            object? rows = Js.Get(json, deeper);
            if (Js.IsNullish(rows)) return woods;
            foreach (object? row in rows as List<object?> ?? throw new InheritanceRuleException("the woods must be a list"))
                woods = woods.With(Js.RequireInt(Js.Get(row, "Layer"), "a wood's layer", 2, Lair.LayerCount),
                    WoodFromJson(row, Js.RequireInt(Js.Get(row, "Picture"), "a wood's picture", 1, Lair.BackdropCount)));
            return woods;
        }

        public static JsonObject WoodToJson(WoodRecord wood)
        {
            var o = new JsonObject
            {
                // a JSON number holds no ulong
                ["Seed"] = wood.Seed.ToString(CultureInfo.InvariantCulture),
                ["Seen"] = wood.Seen.Select(s => (object?)new JsonObject { ["NodeId"] = s.NodeId, ["Kind"] = s.Kind.ToString() }).ToList(),
                ["Shut"] = wood.Shut.Select(s => (object?)new JsonObject
                {
                    ["From"] = s.Path.From, ["To"] = s.Path.To, ["Block"] = s.Block.ToString(),
                }).ToList(),
                ["Trodden"] = wood.Trodden.Select(p => (object?)new JsonObject { ["From"] = p.From, ["To"] = p.To }).ToList(),
            };
            if (WoodPlan.OfPicture(wood.Picture).IsLine) o["Line"] = true;
            if (wood.Changed is Wood land)
            {
                o["Shifts"] = land.Shifts;
                // offsets are hundredths, so the list holds whole numbers
                o["Places"] = land.Places.Select(p => (object?)new List<object?> { p.CellX, p.CellY, Hundredths(p.OffX), Hundredths(p.OffY), p.Mark }).ToList();
                o["Paths"] = land.Paths.Select(p => (object?)new List<object?> { p.From, p.To }).ToList();
            }
            return o;
        }

        private static int Hundredths(float share) => (int)Math.Round(share * 100f);

        private static Wood? ChangedWood(object? json, WoodPlan plan, ulong seed)
        {
            if (Js.IsNullish(Js.Get(json, "Shifts"))) return null;
            List<int> Row(object? row, int count)
            {
                var numbers = row as List<object?>;
                if (numbers == null || numbers.Count != count) throw new InheritanceRuleException("a row of a changed wood is not as long as it must be");
                return numbers.Select(n => Js.RequireInt(n, "a number of a changed wood", -100, 100)).ToList();
            }
            var places = WoodList(json, "Places").Select(p => Row(p, 5)).Select(p => (p[0], p[1], p[2] / 100f, p[3] / 100f, p[4])).ToList();
            var paths = WoodList(json, "Paths").Select(p => Row(p, 2)).Select(p => new WildPath(p[0], p[1])).ToList();
            try
            {
                return Wood.Restore(plan, seed, Js.RequireInt(Js.Get(json, "Shifts"), "a wood's falls", 1, int.MaxValue), places, paths);
            }
            catch (ArgumentException e)
            {
                throw new InheritanceRuleException(e.Message);
            }
        }

        /// <summary>The wood of a save, or null when the key is absent or its rules are older. A record that does not fit the wood its seed grows is refused.</summary>
        public static WoodRecord? WoodFromJson(object? json, int picture = 1)
        {
            if (Js.IsNullish(json)) return null;
            if (!ulong.TryParse(Js.Get(json, "Seed") as string, NumberStyles.None, CultureInfo.InvariantCulture, out ulong seed))
                throw new InheritanceRuleException("the seed of a wood must be a whole number in a string");
            WoodPlan plan = WoodPlan.OfPicture(picture);
            // layer 7 was a map with forks once; a record of that one fits no place of the road
            if (plan.IsLine && Js.IsNullish(Js.Get(json, "Line"))) return null;
            Wood? changed = ChangedWood(json, plan, seed);
            Wood wood = changed ?? Wood.Grow(plan, seed);
            int last = wood.Places.Count - 1;
            // a save from before anyone could stray: its seed may grow another wood now, so the next life walks a new one
            bool old = Js.IsNullish(Js.Get(json, "Trodden"));
            var record = new WoodRecord(seed,
                WoodList(json, "Seen").Select(s => new WildSeen(Js.RequireInt(Js.Get(s, "NodeId"), "a place of a wood", 0, last), WoodName<NodeKind>(s, "Kind"))),
                WoodList(json, "Shut").Select(s => new WildShut(WoodPath(s, last), WoodName<WildBlock>(s, "Block"))),
                old ? null : WoodList(json, "Trodden").Select(p => WoodPath(p, last)), picture, changed);
            if (old) return null;
            if (record.Shut.Any(s => !wood.Paths.Contains(s.Path))) throw new InheritanceRuleException("a shut path is not one of the wood's");
            if (record.Trodden.Any(p => p.From >= p.To)) throw new InheritanceRuleException("a trodden way runs from the lower place to the higher");
            return record;
        }

        private static WildPath WoodPath(object? json, int last) =>
            new WildPath(Js.RequireInt(Js.Get(json, "From"), "a path's start", 0, last), Js.RequireInt(Js.Get(json, "To"), "a path's end", 0, last));

        private static List<object?> WoodList(object? json, string key) =>
            Js.Get(json, key) as List<object?> ?? throw new InheritanceRuleException($"a wood's {key} must be a list");

        private static T WoodName<T>(object? json, string key) where T : struct, Enum =>
            Js.Get(json, key) is string name && Enum.TryParse(name, out T value) && Enum.IsDefined(typeof(T), value) && value.ToString() == name
                ? value
                : throw new InheritanceRuleException($"a wood's {key} is not one of the known names");
    }

    /// <summary>
    /// One life of the lineage: open (Current, no Ending) or closed (in Lives). Seed is the life's run seed
    /// as a decimal string (a ulong does not fit a JS number).
    /// </summary>
    public sealed class LifeRecord
    {
        public LifeRecord(
            int generation,
            string name,
            int tier,
            string seed,
            bool survivorBonus,
            int? survivorFrom,
            bool inheritedJournal,
            string? takenTraceId,
            LifeEnding? ending,
            int? layer,
            int? nodeId,
            NodeKind? nodeKind,
            string? traceId,
            int? collectedBy,
            int? replacedSurvivor)
        {
            Generation = generation;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Tier = tier;
            Seed = seed ?? throw new ArgumentNullException(nameof(seed));
            SurvivorBonus = survivorBonus;
            SurvivorFrom = survivorFrom;
            InheritedJournal = inheritedJournal;
            TakenTraceId = takenTraceId;
            Ending = ending;
            Layer = layer;
            NodeId = nodeId;
            NodeKind = nodeKind;
            TraceId = traceId;
            CollectedBy = collectedBy;
            ReplacedSurvivor = replacedSurvivor;
        }

        public int Generation { get; }
        public string Name { get; }
        /// <summary>The 装束 tier (AttireTiers).</summary>
        public int Tier { get; }
        public string Seed { get; }
        /// <summary>This life carried the 生存者ボーナス.</summary>
        public bool SurvivorBonus { get; }
        /// <summary>The survivor whose bonus this life carried, or null.</summary>
        public int? SurvivorFrom { get; }
        /// <summary>The life set out with something in its journal (a survivor's journal).</summary>
        public bool InheritedJournal { get; }
        /// <summary>The trace this life took (one per life), or null.</summary>
        public string? TakenTraceId { get; }
        public LifeEnding? Ending { get; }
        public int? Layer { get; }
        public int? NodeId { get; }
        public NodeKind? NodeKind { get; }
        /// <summary>The trace this life left, or null.</summary>
        public string? TraceId { get; }
        /// <summary>The generation that took this life's trace, or null while it is untaken.</summary>
        public int? CollectedBy { get; }
        /// <summary>The survivor this life replaced when it closed alive, or null.</summary>
        public int? ReplacedSurvivor { get; }

        public LifeRecord WithTakenTraceId(string? takenTraceId) => new LifeRecord(Generation, Name, Tier, Seed, SurvivorBonus,
            SurvivorFrom, InheritedJournal, takenTraceId, Ending, Layer, NodeId, NodeKind, TraceId, CollectedBy, ReplacedSurvivor);

        public LifeRecord WithCollectedBy(int? collectedBy) => new LifeRecord(Generation, Name, Tier, Seed, SurvivorBonus,
            SurvivorFrom, InheritedJournal, TakenTraceId, Ending, Layer, NodeId, NodeKind, TraceId, collectedBy, ReplacedSurvivor);

        public LifeRecord WithReplacedSurvivor(int? replacedSurvivor) => new LifeRecord(Generation, Name, Tier, Seed, SurvivorBonus,
            SurvivorFrom, InheritedJournal, TakenTraceId, Ending, Layer, NodeId, NodeKind, TraceId, CollectedBy, replacedSurvivor);

        /// <summary>The life closed: its ending and place of the end, and the trace it left (or null).</summary>
        public LifeRecord Closed(LifeEnding ending, int layer, int? nodeId, NodeKind? nodeKind, string? traceId) =>
            new LifeRecord(Generation, Name, Tier, Seed, SurvivorBonus, SurvivorFrom, InheritedJournal, TakenTraceId,
                ending, layer, nodeId, nodeKind, traceId, CollectedBy, ReplacedSurvivor);

        public JsonObject ToJson() => new JsonObject
        {
            ["Generation"] = Generation,
            ["Name"] = Name,
            ["Tier"] = Tier,
            ["Seed"] = Seed,
            ["SurvivorBonus"] = SurvivorBonus,
            ["SurvivorFrom"] = SurvivorFrom,
            ["InheritedJournal"] = InheritedJournal,
            ["TakenTraceId"] = TakenTraceId,
            ["Ending"] = JsonName.Of(Ending),
            ["Layer"] = Layer,
            ["NodeId"] = NodeId,
            ["NodeKind"] = JsonName.Of(NodeKind),
            ["TraceId"] = TraceId,
            ["CollectedBy"] = CollectedBy,
            ["ReplacedSurvivor"] = ReplacedSurvivor,
        };
    }

    /// <summary>
    /// One thing a trace holds. The fields that matter depend on the kind: a card (CardId, Rank, Ticks), an
    /// enemy page (EnemyId, Disclosure), a dungeon page (PageId, Text), a 走り書き (Generation, From, Text).
    /// </summary>
    public sealed class Candidate
    {
        public Candidate(
            string id,
            CandidateKind kind,
            string name,
            string? cardId = null,
            int? rank = null,
            int? ticks = null,
            string? enemyId = null,
            int? disclosure = null,
            string? pageId = null,
            string? text = null,
            int? generation = null,
            string? from = null)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Kind = kind;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            CardId = cardId;
            Rank = rank;
            Ticks = ticks;
            EnemyId = enemyId;
            Disclosure = disclosure;
            PageId = pageId;
            Text = text;
            Generation = generation;
            From = from;
        }

        public static Candidate Card(string cardId, int rank, int ticks, string name) =>
            new Candidate("card:" + cardId, CandidateKind.Card, name, cardId: cardId, rank: rank, ticks: ticks);

        public static Candidate EnemyPage(string enemyId, int disclosure, string name) =>
            new Candidate("enemy:" + enemyId, CandidateKind.EnemyPage, name, enemyId: enemyId, disclosure: disclosure);

        public static Candidate DungeonPage(string pageId, string name, string? text) =>
            new Candidate("page:" + pageId, CandidateKind.DungeonPage, name, pageId: pageId, text: text);

        public static Candidate Scribble(string id, int generation, string from, string text, string name) =>
            new Candidate(id, CandidateKind.Scribble, name, text: text, generation: generation, from: from);

        public string Id { get; }
        public CandidateKind Kind { get; }
        public string Name { get; }
        public string? CardId { get; }
        public int? Rank { get; }
        public int? Ticks { get; }
        public string? EnemyId { get; }
        public int? Disclosure { get; }
        public string? PageId { get; }
        public string? Text { get; }
        public int? Generation { get; }
        public string? From { get; }

        /// <summary>The candidate as the JS writes it: Id, Kind, then the kind's fields in its order.</summary>
        public JsonObject ToJson()
        {
            var o = new JsonObject { ["Id"] = Id, ["Kind"] = JsonName.Of(Kind) };
            switch (Kind)
            {
                case CandidateKind.Card:
                    SetIf(o, "CardId", CardId);
                    SetIf(o, "Rank", Rank);
                    SetIf(o, "Ticks", Ticks);
                    o["Name"] = Name;
                    break;
                case CandidateKind.EnemyPage:
                    SetIf(o, "EnemyId", EnemyId);
                    SetIf(o, "Disclosure", Disclosure);
                    o["Name"] = Name;
                    break;
                case CandidateKind.DungeonPage:
                    SetIf(o, "PageId", PageId);
                    o["Name"] = Name;
                    SetIf(o, "Text", Text);
                    break;
                default:
                    SetIf(o, "Generation", Generation);
                    SetIf(o, "From", From);
                    SetIf(o, "Text", Text);
                    o["Name"] = Name;
                    break;
            }
            return o;
        }

        // An absent field stays absent (JSON.stringify drops undefined).
        private static void SetIf(JsonObject o, string key, object? value)
        {
            if (value != null) o[key] = value;
        }
    }

    /// <summary>A card the shallow-death rule kept out of a trace (R-05), so the hall and the ending can say why.</summary>
    public sealed class WithheldCard
    {
        public WithheldCard(string cardId, int rank, string name)
        {
            CardId = cardId ?? throw new ArgumentNullException(nameof(cardId));
            Rank = rank;
            Name = name ?? throw new ArgumentNullException(nameof(name));
        }

        public string CardId { get; }
        public int Rank { get; }
        public string Name { get; }

        public JsonObject ToJson() => new JsonObject { ["CardId"] = CardId, ["Rank"] = Rank, ["Name"] = Name };
    }

    /// <summary>死亡地点の痕跡: what a closed life left at its place of death (or, cleared, on layer 7).</summary>
    public sealed class Trace
    {
        public Trace(
            string id,
            int generation,
            string name,
            int layer,
            int? nodeId,
            NodeKind? nodeKind,
            LifeEnding ending,
            bool cleared,
            IEnumerable<Candidate> candidates,
            IEnumerable<WithheldCard> withheld)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Generation = generation;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Layer = layer;
            NodeId = nodeId;
            NodeKind = nodeKind;
            Ending = ending;
            Cleared = cleared;
            Candidates = Frozen.List(candidates);
            Withheld = Frozen.List(withheld);
        }

        public string Id { get; }
        public int Generation { get; }
        public string Name { get; }
        public int Layer { get; }
        public int? NodeId { get; }
        public NodeKind? NodeKind { get; }
        public LifeEnding Ending { get; }
        /// <summary>The trace of a life that defeated 歪みの根 (cards only, 試作で決めたこと 10).</summary>
        public bool Cleared { get; }
        public IReadOnlyList<Candidate> Candidates { get; }
        public IReadOnlyList<WithheldCard> Withheld { get; }

        public JsonObject ToJson() => new JsonObject
        {
            ["Id"] = Id,
            ["Generation"] = Generation,
            ["Name"] = Name,
            ["Layer"] = Layer,
            ["NodeId"] = NodeId,
            ["NodeKind"] = JsonName.Of(NodeKind),
            ["Ending"] = JsonName.Of(Ending),
            ["Cleared"] = Cleared,
            ["Candidates"] = Candidates.Select(c => (object?)c.ToJson()).ToList(),
            ["Withheld"] = Withheld.Select(w => (object?)w.ToJson()).ToList(),
        };
    }

    /// <summary>A rare dungeon page: id, title, and what is written on it (none has any yet, #107).</summary>
    public sealed class JournalPage
    {
        /// <param name="title">Null in a journal handed in: normalising titles it 「希少な頁 n」 by its place.</param>
        public JournalPage(string? id, string? title = null, string? text = null)
        {
            Id = id;
            Title = title;
            Text = text;
        }

        public string? Id { get; }
        public string? Title { get; }
        public string? Text { get; }

        public JsonObject ToJson()
        {
            var o = new JsonObject { ["Id"] = Id, ["Title"] = Title };
            if (Text != null) o["Text"] = Text;
            return o;
        }
    }

    /// <summary>A 走り書き: a memo of an earlier heir, carried in the journal under that heir's name.</summary>
    public sealed class Scribble
    {
        public Scribble(int generation, string? name, string? text)
        {
            Generation = generation;
            Name = name;
            Text = text;
        }

        public int Generation { get; }
        public string? Name { get; }
        public string? Text { get; }

        public JsonObject ToJson() => new JsonObject { ["Generation"] = Generation, ["Name"] = Name, ["Text"] = Text };
    }

    /// <summary>An event a life met, as the journal keeps it (2026-12-29 Koudai-san: kept without being asked).</summary>
    public sealed class EventNote
    {
        /// <param name="generation">The life that met it; 0 while that life is still running (its end stamps it).</param>
        /// <param name="name">「泉」 and the like, the key the journal gathers a layer's meetings under.</param>
        /// <param name="text">What it did (「HP 30 → 40」); empty when it was turned down.</param>
        public EventNote(int generation, int layer, string name, bool accepted, string text)
        {
            Generation = generation;
            Layer = layer;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Accepted = accepted;
            Text = text ?? "";
        }

        public int Generation { get; }
        public int Layer { get; }
        public string Name { get; }
        public bool Accepted { get; }
        public string Text { get; }

        public EventNote Of(int generation) => new EventNote(generation, Layer, Name, Accepted, Text);

        public JsonObject ToJson() => new JsonObject
        {
            ["Generation"] = Generation, ["Layer"] = Layer, ["Name"] = Name, ["Accepted"] = Accepted, ["Text"] = Text,
        };
    }

    /// <summary>
    /// A journal as this module keeps it: 開示度 by enemy id, the rare pages, the memo and the 走り書き inherited
    /// from earlier heirs. The page of terms and statuses is not part of it (tier1 R1-10). A journal handed in
    /// may be loose (titles missing, 開示度 0, any order); <see cref="Inheritance.NormalizeJournal"/> gives the
    /// kept form. <see cref="CarvingTaken"/> and <see cref="Woods"/> are inputs only (what the life read and the map it wrote:
    /// recordEnd records them on the player); a normalised journal never carries them and its JSON has no such keys.
    /// </summary>
    public sealed class Journal
    {
        public Journal(
            IEnumerable<KeyValuePair<string, int>>? disclosure = null,
            IEnumerable<JournalPage>? pages = null,
            string? memo = null,
            IEnumerable<Scribble>? scribbles = null,
            bool carvingTaken = false,
            WoodRecords? woods = null,
            IEnumerable<KeyValuePair<string, IReadOnlyList<string>>>? moves = null,
            IEnumerable<EventNote>? events = null)
        {
            Disclosure = new OrderedMap<int>(disclosure ?? Array.Empty<KeyValuePair<string, int>>());
            Pages = Frozen.List(pages ?? Array.Empty<JournalPage>());
            Memo = memo ?? "";
            Scribbles = Frozen.List(scribbles ?? Array.Empty<Scribble>());
            CarvingTaken = carvingTaken;
            Woods = woods ?? WoodRecords.None;
            Moves = new OrderedMap<IReadOnlyList<string>>((moves ?? Array.Empty<KeyValuePair<string, IReadOnlyList<string>>>())
                .Select(p => new KeyValuePair<string, IReadOnlyList<string>>(p.Key, Frozen.List(p.Value))));
            Events = Frozen.List(events ?? Array.Empty<EventNote>());
        }

        /// <summary>
        /// A journal whose rare pages are a count (what Expedition.Pages gives): pages page-1 … page-n titled
        /// 「希少な頁 n」. A negative count is refused, as the JS refuses it.
        /// </summary>
        public static Journal WithPageCount(
            int pageCount,
            IEnumerable<KeyValuePair<string, int>>? disclosure = null,
            string? memo = null,
            IEnumerable<Scribble>? scribbles = null,
            bool carvingTaken = false,
            WoodRecords? woods = null,
            IEnumerable<KeyValuePair<string, IReadOnlyList<string>>>? moves = null,
            IEnumerable<EventNote>? events = null)
        {
            Inheritance.RequireInt(pageCount, "page count", 0);
            var pages = Enumerable.Range(1, pageCount).Select(i => new JournalPage("page-" + i, InheritanceText.RarePageTitle(i)));
            return new Journal(disclosure, pages, memo, scribbles, carvingTaken, woods, moves, events);
        }

        /// <summary>A journal whose rare pages are given by id only (titled 「希少な頁 n」 by their place).</summary>
        public static Journal WithPageIds(
            IEnumerable<string> pageIds,
            IEnumerable<KeyValuePair<string, int>>? disclosure = null,
            string? memo = null,
            IEnumerable<Scribble>? scribbles = null,
            bool carvingTaken = false) =>
            new Journal(disclosure, pageIds.Select(id => new JournalPage(id)), memo, scribbles, carvingTaken);

        /// <summary>開示度 by enemy id, in JS object order (array-index-like ids first, then as set).</summary>
        public IReadOnlyDictionary<string, int> Disclosure { get; }

        /// <summary>The enemies' actions written down one by one, action ids by enemy id in the order they were seen. The C#'s own.</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> Moves { get; }

        /// <summary>The events met, oldest first, over every life the journal came through. The C#'s own.</summary>
        public IReadOnlyList<EventNote> Events { get; }
        public IReadOnlyList<JournalPage> Pages { get; }
        public string Memo { get; }
        public IReadOnlyList<Scribble> Scribbles { get; }
        public bool CarvingTaken { get; }

        /// <summary>The woods this life walked, as it left them.</summary>
        public WoodRecords Woods { get; }

        /// <summary>
        /// The journal as the JS writes it: Disclosure, Pages, Memo, Scribbles. Moves and Events are the C#'s own keys, written
        /// only when there are some, so a journal without them stays the JS's byte for byte.
        /// </summary>
        public JsonObject ToJson()
        {
            var disclosure = new JsonObject();
            foreach (var pair in Disclosure) disclosure[pair.Key] = pair.Value;
            var o = new JsonObject
            {
                ["Disclosure"] = disclosure,
                ["Pages"] = Pages.Select(p => (object?)p.ToJson()).ToList(),
                ["Memo"] = Memo,
                ["Scribbles"] = Scribbles.Select(s => (object?)s.ToJson()).ToList(),
            };
            if (Moves.Count > 0)
            {
                var moves = new JsonObject();
                foreach (var pair in Moves) moves[pair.Key] = pair.Value.Select(id => (object?)id).ToList();
                o["Moves"] = moves;
            }
            if (Events.Count > 0) o["Events"] = Events.Select(e => (object?)e.ToJson()).ToList();
            return o;
        }
    }

    /// <summary>The one survivor (R-13〜R-17): whose journal passes once and whose bonus lasts BonusLivesLeft lives.</summary>
    public sealed class Survivor
    {
        public Survivor(int generation, string name, int bonusLivesLeft, int bonusLives, Journal? journal)
        {
            Generation = generation;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            BonusLivesLeft = bonusLivesLeft;
            BonusLives = bonusLives;
            Journal = journal;
        }

        public int Generation { get; }
        public string Name { get; }
        public int BonusLivesLeft { get; }
        public int BonusLives { get; }
        /// <summary>The whole journal, until the next life has taken it (then null).</summary>
        public Journal? Journal { get; }

        public Survivor With(int bonusLivesLeft, Journal? journal) =>
            new Survivor(Generation, Name, bonusLivesLeft, BonusLives, journal);

        public JsonObject ToJson() => new JsonObject
        {
            ["Generation"] = Generation,
            ["Name"] = Name,
            ["BonusLivesLeft"] = BonusLivesLeft,
            ["BonusLives"] = BonusLives,
            ["Journal"] = Journal?.ToJson(),
        };
    }

    /// <summary>
    /// What one explorer keeps from one life to the next when the lineage plays the carry-over (#1025, opt-in): the
    /// cards with their 段 and ticks, the card kinds learned on the way (beyond the ones every character owns), and the
    /// whole journal. A fall keeps each card at the 段 it reached and drops the ticks short of the next one; a life that
    /// comes back keeps the ticks too. Cards and kinds are kept in ordinal id order, the journal normalised.
    /// </summary>
    public sealed class Carryover
    {
        public Carryover(IEnumerable<CardMastery>? cards = null, IEnumerable<string>? owned = null, Journal? journal = null,
            IEnumerable<BossProof>? proofs = null, CommandRecord? commands = null)
        {
            var byId = new SortedDictionary<string, CardMastery>(StringComparer.Ordinal);
            foreach (var c in cards ?? Array.Empty<CardMastery>())
            {
                if (c == null || string.IsNullOrEmpty(c.CardId)) throw new InheritanceRuleException("a carried card needs a CardId");
                if (byId.ContainsKey(c.CardId)) throw new InheritanceRuleException($"card {c.CardId} is carried twice");
                Inheritance.RequireInt(c.Rank, $"rank of {c.CardId}", 0, 3);
                Inheritance.RequireInt(c.Ticks, $"ticks of {c.CardId}", 0);
                byId[c.CardId] = c;
            }
            Cards = Frozen.List(byId.Values);
            Owned = Frozen.List((owned ?? Array.Empty<string>())
                .Where(id => !string.IsNullOrEmpty(id))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(id => id, StringComparer.Ordinal));
            Journal = Inheritance.NormalizeJournal(journal);
            Proofs = Frozen.List(proofs ?? Array.Empty<BossProof>());
            if (Proofs.Select(p => p.BossId).Distinct(StringComparer.Ordinal).Count() != Proofs.Count)
                throw new InheritanceRuleException("a boss's proof is carried twice");
            Commands = commands;
        }

        /// <summary>The record before the first life: nothing carried yet.</summary>
        public static Carryover Empty { get; } = new Carryover();

        /// <summary>The cards the next life starts its mastery book with.</summary>
        public IReadOnlyList<CardMastery> Cards { get; }

        /// <summary>The card kinds learned in earlier lives: the next life owns them from its start.</summary>
        public IReadOnlyList<string> Owned { get; }

        /// <summary>The journal the next life starts with, its memo among it.</summary>
        public Journal Journal { get; }

        /// <summary>The bosses' 証, exchanged ones included, in the order they were won.</summary>
        public IReadOnlyList<BossProof> Proofs { get; }

        /// <summary>
        /// What the explorer's techniques grew to, or null: the explorer fights with cards. Set, every life begun from here
        /// fights with techniques (command_battle_v1.md).
        /// </summary>
        public CommandRecord? Commands { get; }

        public Carryover WithCommands(CommandRecord? commands) => new Carryover(Cards, Owned, Journal, Proofs, commands);

        /// <summary>The cards as a mastery book's records (MergeMastery's input), in ordinal id order.</summary>
        public IReadOnlyDictionary<string, CardMastery> Records =>
            new OrderedMap<CardMastery>(Cards.Select(c => new KeyValuePair<string, CardMastery>(c.CardId, c)), jsOrder: false);

        public JsonObject ToJson()
        {
            var o = new JsonObject
            {
                ["Cards"] = Cards.Select(c => (object?)new JsonObject { ["CardId"] = c.CardId, ["Rank"] = c.Rank, ["Ticks"] = c.Ticks }).ToList(),
                ["Owned"] = Owned.Cast<object?>().ToList(),
                ["Journal"] = Journal.ToJson(),
            };
            // Only when there is one, so a record without them reads and writes as before.
            if (Proofs.Count > 0) o["Proofs"] = Proofs.Select(p => (object?)p.ToJson()).ToList();
            if (Commands != null) o["Commands"] = Commands.ToJson();
            return o;
        }
    }

    /// <summary>
    /// A lineage (R-01): the closed lives, the life in progress, the untaken traces, the one survivor, the
    /// player's own knowledge and 崩壊の暦 every life shares. No lives counter, no reset. Seed is a decimal string
    /// (it draws the heirs' names).
    /// </summary>
    public sealed class Lineage
    {
        /// <param name="calendar">Null is <see cref="CalendarState.Fresh"/>: a world with every day left.</param>
        /// <param name="carryover">
        /// Null plays the generations as the browser trial does. Set, one explorer keeps what the record holds from life
        /// to life (#1025); such a lineage is saved at <see cref="Inheritance.CarryoverVersion"/> at least, so a build that
        /// cannot read the record refuses the save instead of dropping it.
        /// </param>
        public Lineage(
            int version,
            string seed,
            IEnumerable<LifeRecord> lives,
            LifeRecord? current,
            IEnumerable<Trace> traces,
            Survivor? survivor,
            PlayerKnowledge player,
            CalendarState? calendar = null,
            Carryover? carryover = null)
        {
            Version = carryover != null ? Math.Max(version, Inheritance.CarryoverVersion) : version;
            Seed = seed ?? throw new ArgumentNullException(nameof(seed));
            Lives = Frozen.List(lives);
            Current = current;
            Traces = Frozen.List(traces);
            Survivor = survivor;
            Player = player ?? throw new ArgumentNullException(nameof(player));
            Calendar = calendar ?? CalendarState.Fresh;
            Carryover = carryover;
        }

        /// <summary>
        /// The save version this lineage is written at: the one it was read at (or <see cref="Inheritance.PlainVersion"/>
        /// for a new one), and <see cref="Inheritance.CarryoverVersion"/> once it holds a carry-over.
        /// </summary>
        public int Version { get; }
        public string Seed { get; }
        public IReadOnlyList<LifeRecord> Lives { get; }
        public LifeRecord? Current { get; }
        public IReadOnlyList<Trace> Traces { get; }
        public Survivor? Survivor { get; }
        public PlayerKnowledge Player { get; }

        /// <summary>
        /// 崩壊の暦 (seven_layers_v4.md §2): it outlives every life. The rules here never move it; whoever closes a
        /// life counts the life's days and the handover (CalendarState.Handover) and hands the result to
        /// <see cref="WithCalendar"/>.
        /// </summary>
        public CalendarState Calendar { get; }

        /// <summary>
        /// What one explorer carries from life to life (#1025), or null: the lineage plays the generations (traces, the
        /// survivor and its bonus). Set, StartLife hands the record to the next life, a closed life adds to it, and no
        /// trace or survivor bonus is made.
        /// </summary>
        public Carryover? Carryover { get; }

        /// <summary>The lineage plays the carry-over (<see cref="Carryover"/> is set).</summary>
        public bool CarriesOver => Carryover != null;

        public Lineage WithLives(IEnumerable<LifeRecord> lives) => new Lineage(Version, Seed, lives, Current, Traces, Survivor, Player, Calendar, Carryover);
        public Lineage WithCurrent(LifeRecord? current) => new Lineage(Version, Seed, Lives, current, Traces, Survivor, Player, Calendar, Carryover);
        public Lineage WithTraces(IEnumerable<Trace> traces) => new Lineage(Version, Seed, Lives, Current, traces, Survivor, Player, Calendar, Carryover);
        public Lineage WithSurvivor(Survivor? survivor) => new Lineage(Version, Seed, Lives, Current, Traces, survivor, Player, Calendar, Carryover);
        public Lineage WithPlayer(PlayerKnowledge player) => new Lineage(Version, Seed, Lives, Current, Traces, Survivor, player, Calendar, Carryover);

        public Lineage WithCalendar(CalendarState calendar) =>
            new Lineage(Version, Seed, Lives, Current, Traces, Survivor, Player, calendar ?? throw new ArgumentNullException(nameof(calendar)), Carryover);

        /// <summary>The same lineage carrying <paramref name="carryover"/> (null: the generations again, at the version it has).</summary>
        public Lineage WithCarryover(Carryover? carryover) => new Lineage(Version, Seed, Lives, Current, Traces, Survivor, Player, Calendar, carryover);

        /// <summary>
        /// The lineage as the JS writes it (Inheritance.toJSON): a fresh JSON value. The calendar is the C#'s own
        /// (#888) and is written only once it has moved from <see cref="CalendarState.Fresh"/>, so a lineage on an
        /// untouched calendar is still the JS's byte for byte.
        /// </summary>
        public JsonObject ToJson()
        {
            var o = new JsonObject
            {
                ["Version"] = Version,
                ["Seed"] = Seed,
                ["Lives"] = Lives.Select(l => (object?)l.ToJson()).ToList(),
                ["Current"] = Current?.ToJson(),
                ["Traces"] = Traces.Select(t => (object?)t.ToJson()).ToList(),
                ["Survivor"] = Survivor?.ToJson(),
                ["Player"] = Player.ToJson(),
            };
            if (!Calendar.Equals(CalendarState.Fresh)) o["Calendar"] = CalendarJson(Calendar);
            if (Carryover != null) o["Carryover"] = Carryover.ToJson();
            return o;
        }

        /// <summary>{ "DaysLeft": n, "KingReturns": { "dragon": n, … } }, the kings in Region order.</summary>
        internal static JsonObject CalendarJson(CalendarState calendar)
        {
            var kings = new JsonObject();
            foreach (var pair in calendar.KingReturns) kings[pair.Key.ToToken()] = pair.Value;
            return new JsonObject { ["DaysLeft"] = calendar.DaysLeft, ["KingReturns"] = kings };
        }
    }

    /// <summary>An heir by generation and name: the writer of a survivor's memo (startLife's JournalFrom).</summary>
    public sealed class HeirRef
    {
        public HeirRef(int generation, string? name)
        {
            Generation = generation;
            Name = name;
        }

        public int Generation { get; }
        public string? Name { get; }

        public JsonObject ToJson() => new JsonObject { ["Generation"] = Generation, ["Name"] = Name };
    }

    /// <summary>The heir who sets out next (or is out now): generation, name, 装束 tier.</summary>
    public sealed class Heir
    {
        public Heir(int generation, string name, int tier)
        {
            Generation = generation;
            Name = name;
            Tier = tier;
        }

        public int Generation { get; }
        public string Name { get; }
        public int Tier { get; }
    }

    /// <summary>One 装束 tier (試作で決めたこと 2): names of the three parts and their colours (MaskColor null on tier 0).</summary>
    public sealed class AttireTier
    {
        public AttireTier(int tier, string name, string mask, string lining, string clasp, string? maskColor, string liningColor, string claspColor)
        {
            Tier = tier;
            Name = name;
            Mask = mask;
            Lining = lining;
            Clasp = clasp;
            MaskColor = maskColor;
            LiningColor = liningColor;
            ClaspColor = claspColor;
        }

        public int Tier { get; }
        public string Name { get; }
        public string Mask { get; }
        public string Lining { get; }
        public string Clasp { get; }
        public string? MaskColor { get; }
        public string LiningColor { get; }
        public string ClaspColor { get; }
    }

    /// <summary>
    /// What startLife gives 出立: the new lineage, the life, the run seed, the slots and deck bounds (生存者ボーナス:
    /// ToolSlots 4, DeckMax 45), an empty RunLoadout with the right slot count, the journal the heir starts with
    /// (a survivor's whole journal or nothing) and who wrote its memo, the layers that hold a trace, whether the
    /// carving is known, and the 装束.
    /// </summary>
    public sealed class LifeStart
    {
        public LifeStart(
            Lineage lineage,
            LifeRecord life,
            ulong seed,
            int toolSlots,
            int consumableSlots,
            int deckMin,
            int deckMax,
            RunLoadout loadout,
            Journal journal,
            HeirRef? journalFrom,
            bool survivorBonus,
            IEnumerable<int> traceLayers,
            bool carvingKnown,
            AttireTier attire,
            Carryover? carryover = null,
            string? memo = null)
        {
            Carryover = carryover;
            Memo = memo ?? "";
            Lineage = lineage;
            Life = life;
            Seed = seed;
            ToolSlots = toolSlots;
            ConsumableSlots = consumableSlots;
            DeckMin = deckMin;
            DeckMax = deckMax;
            Loadout = loadout;
            Journal = journal;
            JournalFrom = journalFrom;
            SurvivorBonus = survivorBonus;
            TraceLayers = Frozen.List(traceLayers);
            CarvingKnown = carvingKnown;
            Attire = attire;
        }

        public Lineage Lineage { get; }
        public LifeRecord Life { get; }
        public ulong Seed { get; }
        public int ToolSlots { get; }
        public int ConsumableSlots { get; }
        public int DeckMin { get; }
        public int DeckMax { get; }
        public RunLoadout Loadout { get; }
        public Journal Journal { get; }
        /// <summary>Who wrote the journal's memo (the survivor it came from), for HeirJournal; null with no journal.</summary>
        public HeirRef? JournalFrom { get; }
        public bool SurvivorBonus { get; }
        public IReadOnlyList<int> TraceLayers { get; }
        public bool CarvingKnown { get; }
        public AttireTier Attire { get; }

        /// <summary>
        /// What the life starts with under the carry-over (#1025): the cards for its mastery book and the kinds it owns.
        /// <see cref="Journal"/> is the record's journal less its memo, which is <see cref="Memo"/>. Null: the generations.
        /// </summary>
        public Carryover? Carryover { get; }

        /// <summary>The memo sheet the explorer picks up again under the carry-over; "" otherwise (a new heir's sheet is empty).</summary>
        public string Memo { get; }
    }

    /// <summary>Where and how a life ended: layer 1..7, the node, its kind, and the RunPhase that ended it.</summary>
    public sealed class LifePlace
    {
        public LifePlace(int layer, int? nodeId = null, NodeKind? nodeKind = null, RunPhase? ending = null)
        {
            Layer = layer;
            NodeId = nodeId;
            NodeKind = nodeKind;
            Ending = ending;
        }

        /// <summary>
        /// A place whose ending is named as a LifeEnding. This is how the legacy MiasmaDeath, which has no RunPhase
        /// since #888, is still handed in (a JS lineage's calls, an old replay).
        /// </summary>
        public LifePlace(int layer, int? nodeId, NodeKind? nodeKind, LifeEnding ending)
        {
            Layer = layer;
            NodeId = nodeId;
            NodeKind = nodeKind;
            Ending = Inheritance.PhaseOf(ending);
            NamedEnding = ending;
        }

        public int Layer { get; }
        public int? NodeId { get; }
        public NodeKind? NodeKind { get; }

        /// <summary>The ending as a LifeEnding when the place was built from one; null when it was built from a RunPhase.</summary>
        public LifeEnding? NamedEnding { get; }
        /// <summary>
        /// Null: recordDeath reads it as MiasmaDeath (the JS's default, kept so the lineage stays the JS's byte for
        /// byte), recordSurvival as Survived, recordEnd refuses it.
        /// </summary>
        public RunPhase? Ending { get; }
    }

    /// <summary>A card taken from a trace: its id, 段, the ticks of that 段's threshold, and its stored name.</summary>
    public sealed class TakenCard
    {
        public TakenCard(string cardId, int rank, int ticks, string? name)
        {
            CardId = cardId ?? throw new ArgumentNullException(nameof(cardId));
            Rank = rank;
            Ticks = ticks;
            Name = name;
        }

        public string CardId { get; }
        public int Rank { get; }
        public int Ticks { get; }
        public string? Name { get; }

        public JsonObject ToJson() => new JsonObject { ["CardId"] = CardId, ["Rank"] = Rank, ["Ticks"] = Ticks, ["Name"] = Name };
    }

    /// <summary>
    /// What a take gave (takeTrace's Taken): the trace, the cards with their 段 (to seed the mastery book and the
    /// cards owned), the pages and 走り書き as journal additions (merge with MergeJournal), and how many candidates
    /// were lost.
    /// </summary>
    public sealed class TakenLegacy
    {
        public TakenLegacy(string traceId, IEnumerable<TakenCard> cards, Journal journal, int lost)
        {
            TraceId = traceId;
            Cards = Frozen.List(cards);
            Journal = journal;
            Lost = lost;
        }

        public string TraceId { get; }
        public IReadOnlyList<TakenCard> Cards { get; }
        public Journal Journal { get; }
        public int Lost { get; }

        /// <summary>The take as the JS writes it ({ TraceId, Cards, Journal, Lost }): what the recorder logs for Inherit.</summary>
        public JsonObject ToJson() => new JsonObject
        {
            ["TraceId"] = TraceId,
            ["Cards"] = Cards.Select(c => (object?)c.ToJson()).ToList(),
            ["Journal"] = Journal.ToJson(),
            ["Lost"] = Lost,
        };

        /// <summary>A take back from its JSON (a logged Inherit's argument). The journal is normalised.</summary>
        public static TakenLegacy FromJson(object? json) => LineageJson.TakenFromJson(json);
    }

    /// <summary>takeTrace's result: the lineage after the take and what was taken.</summary>
    public sealed class TakeResult
    {
        public TakeResult(Lineage lineage, TakenLegacy taken)
        {
            Lineage = lineage;
            Taken = taken;
        }

        public Lineage Lineage { get; }
        public TakenLegacy Taken { get; }
    }

    /// <summary>
    /// One card of a life's mastery handed in as a list entry (the JS's { CardId, Rank, Name?, Thresholds? }):
    /// a string converts to a card at 段 0 (歪みの根's cards in RootCards).
    /// </summary>
    public sealed class CardEntry
    {
        public CardEntry(string? cardId, int rank = 0, string? name = null, IReadOnlyList<int>? thresholds = null)
        {
            CardId = cardId;
            Rank = rank;
            Name = name;
            Thresholds = thresholds;
        }

        public string? CardId { get; }
        public int Rank { get; }
        public string? Name { get; }
        public IReadOnlyList<int>? Thresholds { get; }

        public static implicit operator CardEntry(string cardId) => new CardEntry(cardId);
    }

    /// <summary>
    /// A life's mastery as recordDeath / recordSurvival read it: a MasteryBook (its Records; ProfileOf gives the
    /// thresholds and the names at each 段) or a list of <see cref="CardEntry"/>.
    /// </summary>
    public sealed class LifeDeck
    {
        public LifeDeck(MasteryBook book)
        {
            Book = book ?? throw new ArgumentNullException(nameof(book));
        }

        public LifeDeck(IEnumerable<CardEntry> entries)
        {
            Entries = Frozen.List(entries ?? throw new ArgumentNullException(nameof(entries)));
        }

        public MasteryBook? Book { get; }
        public IReadOnlyList<CardEntry>? Entries { get; }

        // A null book or list stays null: masteredCards(null) is no cards, as in the JS.
        public static implicit operator LifeDeck?(MasteryBook? book) => book == null ? null : new LifeDeck(book);
        public static implicit operator LifeDeck?(CardEntry[]? entries) => entries == null ? null : new LifeDeck(entries);
        public static implicit operator LifeDeck?(List<CardEntry>? entries) => entries == null ? null : new LifeDeck(entries);
    }

    /// <summary>
    /// recordDeath / recordSurvival / recordEnd options: display names stored in the trace (so the hall needs no
    /// catalogue), 歪みの根's cards for a cleared life (R-18), and a won extra boss (R-17).
    /// </summary>
    public sealed class EndOptions
    {
        /// <summary>The card's name at a 段 (null falls back to the profile's name, then the id).</summary>
        public Func<string, int, string?>? CardName { get; set; }

        /// <summary>The enemy's name (null falls back to the id).</summary>
        public Func<string, string?>? EnemyName { get; set; }

        /// <summary>歪みの根's cards, left on the cleared trace at any 段 (試作で決めたこと 10).</summary>
        public IReadOnlyList<CardEntry>? RootCards { get; set; }

        /// <summary>A won extra boss stretches the survivor bonus to two lives.</summary>
        public bool ExtraBossWon { get; set; }

        /// <summary>
        /// The card kinds the life owned at its end beyond the ones every character starts with. Read only under the
        /// carry-over (#1025), which keeps them for the next life; the generations leave them behind.
        /// </summary>
        public IReadOnlyCollection<string>? Owned { get; set; }

        /// <summary>The bosses whose 証 the life won (BossProofs). Read only under the carry-over.</summary>
        public IReadOnlyCollection<string>? Proofs { get; set; }

        /// <summary>The command record the life ended with; null keeps the one carried in. Read only under the carry-over.</summary>
        public CommandRecord? Commands { get; set; }

        /// <summary>How many found techniques 灯の石板 lets through a fall (command_battle_v1 §7.4).</summary>
        public int TechniquesKept { get; set; }

        /// <summary>What the life exchanged those of <see cref="Proofs"/> for that it exchanged on the way.</summary>
        public IReadOnlyDictionary<string, ProofUse>? ProofUses { get; set; }

        /// <summary>
        /// A fall changes every wood the life walked a little (WoodRecord.AfterFall, 2026-12-31 Koudai-san). Off, the wood of the
        /// layer fallen on is gone and the ones above stay: the rules of a life with the calendar's days.
        /// </summary>
        public bool WoodsChange { get; set; }
    }

    /// <summary>An enum as its JSON value: its name (the JS's enums are their names), null for none.</summary>
    internal static class JsonName
    {
        public static string? Of(Enum? value) => value?.ToString();
    }

    /// <summary>Read-only list views (the JS deep-freezes every lineage).</summary>
    internal static class Frozen
    {
        public static IReadOnlyList<T> List<T>(IEnumerable<T> items) => new ReadOnlyCollection<T>(items.ToArray());
    }

    /// <summary>
    /// A read-only string-keyed map that enumerates in a fixed order: JS object order (array-index keys first,
    /// ascending, then the others as given) unless <c>jsOrder</c> is false (a JS Map: as given).
    /// </summary>
    internal sealed class OrderedMap<TValue> : IReadOnlyDictionary<string, TValue>
    {
        private readonly Dictionary<string, TValue> _values = new Dictionary<string, TValue>(StringComparer.Ordinal);
        private readonly List<string> _keys = new List<string>();

        public OrderedMap(IEnumerable<KeyValuePair<string, TValue>> pairs, bool jsOrder = true)
        {
            foreach (var pair in pairs)
            {
                if (pair.Key == null) throw new ArgumentException("a key is null", nameof(pairs));
                if (!_values.ContainsKey(pair.Key)) _keys.Add(pair.Key);
                _values[pair.Key] = pair.Value;
            }
            if (jsOrder)
            {
                var index = _keys.Where(JsonObject.IsArrayIndex).OrderBy(k => uint.Parse(k, System.Globalization.CultureInfo.InvariantCulture)).ToList();
                var named = _keys.Where(k => !JsonObject.IsArrayIndex(k)).ToList();
                _keys.Clear();
                _keys.AddRange(index);
                _keys.AddRange(named);
            }
        }

        public TValue this[string key] => _values[key];
        public IEnumerable<string> Keys => _keys;
        public IEnumerable<TValue> Values => _keys.Select(k => _values[k]);
        public int Count => _keys.Count;
        public bool ContainsKey(string key) => _values.ContainsKey(key);

        public bool TryGetValue(string key, out TValue value) => _values.TryGetValue(key, out value!);

        public IEnumerator<KeyValuePair<string, TValue>> GetEnumerator() =>
            _keys.Select(k => new KeyValuePair<string, TValue>(k, _values[k])).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
