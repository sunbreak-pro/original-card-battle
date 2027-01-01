// The shapes the trial's save holds (src/app/save.js, main.js, life.js makeStart), as JSON values with
// JS key order, so a save the C# writes reads like the browser's and a browser save reads here:
//
//   {"v":1,"rev":12,"tab":"…","lineage":{…},"life":null | {"start":{…},"log":[…],"memo":"…","scribbles":[…],"before":{…}},"deckSave":null | "…"}
//   (and "guideRead":true at the end once the journal's guide has opened, a Unity addition, #1105)
//
// - TrialSave: the lineage (the inheritance module's, InheritanceCore), the life in progress, the last set-out deck.
// - LifeSave: the life in progress as stored. It stays JSON (main.js keeps save.life as the plain object it read):
//   a life that does not load must not make the whole save unreadable, it fails when it is resumed (ReadStart /
//   ReadLog throw SaveFormatException there, inside the router's try, as lifeSetup / replayLife throw in the JS).
// - LifeStartData / ChoiceData: the life's start (life.js makeStart). The journal and the loadout stay JSON: they
//   are the inheritance module's and the loadout port's to read.
//
// Engine-free (no UnityEngine).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DungeonCore;
using Depiction.Bridge;
using InheritanceCore;

namespace Trial.Bridge
{
    /// <summary>A save, or a part of one, that does not have the shape the game writes (JS Error('bad save: …')).</summary>
    public sealed class SaveFormatException : Exception
    {
        public SaveFormatException(string message) : base(message) { }
        public SaveFormatException(string message, Exception inner) : base(message, inner) { }
    }

    /// <summary>The stored save: { lineage, life, deckSave } (main.js `save`). Mutable, as the router moves it on.</summary>
    public sealed class TrialSave
    {
        public TrialSave(Lineage lineage, LifeSave life = null, string deckSave = null)
        {
            Lineage = lineage;
            Life = life;
            DeckSave = deckSave;
        }

        /// <summary>The lineage. A save without one is not written (WriteSave) and does not load (OpenSave).</summary>
        public Lineage Lineage { get; set; }

        /// <summary>The life in progress, or null.</summary>
        public LifeSave Life { get; set; }

        /// <summary>The deck the last life set out with (DeckBuilder.Save's string), handed to 出立 as savedDeck; or null.</summary>
        public string DeckSave { get; set; }

        /// <summary>
        /// Unity addition (#1105): the journal's 「戦い方」 page has opened by itself at a fight's start (PlayGuideGate), so it
        /// does not again. Stored as "guideRead": true after the JS's keys, and only when set, so a save without it (the
        /// JS's, or one written before #1105) reads as not read and writes back byte for byte as it was.
        /// </summary>
        public bool GuideRead { get; set; }

        /// <summary>
        /// A save on a brand-new lineage (はじめから, a world that ended, a hall with nothing saved) that keeps what the device
        /// has already shown the player (<see cref="GuideRead"/>) from <paramref name="previous"/>, so the same player is not
        /// handed the guide again.
        /// </summary>
        public static TrialSave Fresh(Lineage lineage, TrialSave previous) =>
            new TrialSave(lineage) { GuideRead = previous != null && previous.GuideRead };
    }

    /// <summary>
    /// save.life: { start, log, memo, scribbles, before } as stored. Read back leniently (anything is kept as it was
    /// stored); the typed parts are read with <see cref="ReadStart"/> / <see cref="ReadLog"/>, which throw on a bad shape.
    /// </summary>
    public sealed class LifeSave
    {
        private readonly JsonObject _json;
        private readonly object _raw;   // a stored life that is not an object (kept, written back as it was)

        private LifeSave(JsonObject json, object raw)
        {
            _json = json;
            _raw = raw;
        }

        // js: app/main.js:131
        /// <summary>
        /// The life as persist writes it: { start, log, memo, scribbles, before }. `before` is the one the stored life
        /// held (main.js `before: save.life &amp;&amp; save.life.before`): null when there was no life, left out when that
        /// life had none.
        /// </summary>
        /// <param name="start">The life's start.</param>
        /// <param name="log">The log as it stands (written as it is now: a snapshot).</param>
        /// <param name="memo">The heir's memo sheet.</param>
        /// <param name="scribbles">The 走り書き the life carries, as JSON ([{Generation, Name, Text}]).</param>
        /// <param name="previous">The life the save held until now (save.life), or null.</param>
        public static LifeSave Compose(LifeStartData start, LifeLog log, string memo, object scribbles, LifeSave previous)
        {
            var o = new JsonObject();
            o["start"] = start?.ToJson();
            o["log"] = log == null ? new List<object>() : log.ToJson();
            o["memo"] = memo ?? "";
            o["scribbles"] = scribbles;
            if (previous == null) o["before"] = null;
            else if (previous.Has("before")) o["before"] = previous.Before;
            return new LifeSave(o, null);
        }

        // js: app/main.js:290
        /// <summary>The life as 出立 sets it before it begins: { before } (the lineage JSON as it stood before 出立).</summary>
        public static LifeSave Departing(object before)
        {
            var o = new JsonObject();
            o["before"] = before;
            return new LifeSave(o, null);
        }

        /// <summary>
        /// A stored life, kept as it was; null when there is none (save.js: data.life || null — null, false, 0 and ""
        /// are no life). Never throws (a broken life fails when it is resumed).
        /// </summary>
        public static LifeSave FromJson(object value)
        {
            if (!JsonNumber.Truthy(value)) return null;
            if (value is JsonObject o)
            {
                // 「あきらめる」 reads the lineage kept here with Inheritance.FromJson itself (Main.ResumeLife).
                if (o.ContainsKey("before")) o["before"] = DroppedCards.Lineage(o["before"]);
                return new LifeSave(o, null);
            }
            return new LifeSave(new JsonObject(), value);
        }

        /// <summary>Whether the stored life has this key.</summary>
        public bool Has(string key) => _raw == null && _json.ContainsKey(key);

        /// <summary>The lineage as it stood before 出立 (for 「あきらめる」), as JSON; null when there is none.</summary>
        public object Before => _json["before"];

        /// <summary>The memo sheet (main.js beginLife: memo || ''); "" when it is not a string.</summary>
        public string Memo => _json["memo"] as string ?? "";

        /// <summary>The 走り書き the life held, as stored (life.js lifeScribbles reads it leniently); null when none.</summary>
        public object Scribbles => _json["scribbles"];

        /// <summary>The stored start, as JSON (null when none).</summary>
        public object StartJson => _json["start"];

        /// <summary>The life's start. Throws <see cref="SaveFormatException"/> when there is none or it has a bad shape.</summary>
        public LifeStartData ReadStart() => LifeStartData.FromJson(_raw != null ? null : _json["start"]);

        /// <summary>The life's log (resumeLife: l.log || []). Throws <see cref="SaveFormatException"/> on a bad shape.</summary>
        public LifeLog ReadLog() => LifeLog.FromJson(_raw != null ? null : _json["log"]);

        /// <summary>The JSON value the save writes (the object it was read as, or composed).</summary>
        public object ToJson() => _raw ?? _json;
    }

    /// <summary>One card of the deck by instance: [instanceId, defId] (instance ids and order drive the battle shuffles).</summary>
    public readonly struct DeckRow
    {
        public DeckRow(string instanceId, string defId)
        {
            InstanceId = instanceId;
            DefId = defId;
        }

        public string InstanceId { get; }
        public string DefId { get; }

        public override string ToString() => InstanceId + "/" + DefId;
    }

    /// <summary>
    /// The departure's choice as plain data (life.js choiceToData): the deck by instance, the tools that act in battle,
    /// the exploration loadout (JSON: { tools: [[id, kind, amount]], consumables: […], slots, trial }), and the ids 出立
    /// picked. A save written before #1045 (and the JS's) also holds `talent`, the card whose ticks counted twice: it is
    /// read past and not written back, so those saves still load and every card gathers at one pace.
    /// </summary>
    public sealed class ChoiceData
    {
        public List<DeckRow> Deck { get; set; } = new List<DeckRow>();
        public List<string> BattleToolIds { get; set; } = new List<string>();

        /// <summary>runLoadoutToData's object, as JSON (null when none).</summary>
        public object Loadout { get; set; }

        public List<string> ToolIds { get; set; } = new List<string>();
        public List<string> ConsumableIds { get; set; } = new List<string>();

        // js: app/life.js:30 (the shape)
        /// <summary>{ deck, battleToolIds, loadout, toolIds, consumableIds } in the JS order, less the JS's talent.</summary>
        public JsonObject ToJson()
        {
            var deck = new List<object>(Deck.Count);
            foreach (DeckRow row in Deck) deck.Add(new List<object> { row.InstanceId, row.DefId });
            var o = new JsonObject();
            o["deck"] = deck;
            o["battleToolIds"] = new List<object>(BattleToolIds ?? new List<string>());
            o["loadout"] = Loadout;
            o["toolIds"] = new List<object>(ToolIds ?? new List<string>());
            o["consumableIds"] = new List<object>(ConsumableIds ?? new List<string>());
            return o;
        }

        /// <summary>A stored choice. Throws <see cref="SaveFormatException"/> when it is not an object or its deck is not a list of [instanceId, defId].</summary>
        public static ChoiceData FromJson(object json)
        {
            if (!(json is JsonObject o)) throw new SaveFormatException("bad save: the start has no choice");
            var c = new ChoiceData();
            if (!(o["deck"] is IList deck) || o["deck"] is string) throw new SaveFormatException("bad save: the choice has no deck");
            for (int i = 0; i < deck.Count; i++)
            {
                if (!(deck[i] is IList row) || row.Count < 2 || !(row[0] is string iid) || !(row[1] is string defId))
                    throw new SaveFormatException("bad save: deck row " + i.ToString(CultureInfo.InvariantCulture));
                c.Deck.Add(new DeckRow(iid, defId));
            }
            c.Deck = DroppedCards.Deck(c.Deck);
            c.BattleToolIds = Strings(o["battleToolIds"], "battleToolIds");
            c.Loadout = o["loadout"];
            c.ToolIds = Strings(o["toolIds"], "toolIds");
            c.ConsumableIds = Strings(o["consumableIds"], "consumableIds");
            return c;
        }

        /// <summary>A list of strings (JS [...(x || [])]): null reads as empty.</summary>
        internal static List<string> Strings(object json, string what)
        {
            var list = new List<string>();
            if (json == null) return list;
            if (!(json is IList items) || json is string) throw new SaveFormatException("bad save: " + what);
            foreach (object item in items)
            {
                if (!(item is string s)) throw new SaveFormatException("bad save: " + what);
                list.Add(s);
            }
            return list;
        }
    }

    /// <summary>
    /// The saved start of a life (life.js makeStart): everything a replay needs and nothing that changes as the lineage
    /// moves on. Numbers that the JS reads with a default when they are missing are nullable here.
    /// </summary>
    public sealed class LifeStartData
    {
        /// <summary>
        /// The version of a life's start and log. A life in progress is never converted (#109, dungeon_exploration_v4.md
        /// §7.9): its log replays only on the rules of the build that recorded it, so a start of another version does not
        /// load and the app offers to give the life up (Main.ResumeLife). The cards v4.11 dropped are read as the similar
        /// cards kept (DroppedCards, #1129) without a new version, since a new one would refuse every life saved before.
        /// </summary>
        public const int Version = 1;

        public int V { get; set; } = Version;
        public int? Generation { get; set; }
        public string Name { get; set; } = "";

        /// <summary>The life's seed as a decimal string (JS String(BigInt)).</summary>
        public string Seed { get; set; } = "0";

        public int? ToolSlots { get; set; }
        public int? DeckMax { get; set; }
        public bool SurvivorBonus { get; set; }
        public List<int> TraceLayers { get; set; } = new List<int>();
        public bool CarvingKnown { get; set; }

        /// <summary>The woods the lives before left standing; the life enters a new one on every other layer. Written only when there are some, so an older start reads and writes as before.</summary>
        public WoodRecords Woods { get; set; } = WoodRecords.None;

        /// <summary>The journal the heir carries (Inheritance.heirJournal's object, as JSON: { Disclosure, Pages, Memo, Scribbles }).</summary>
        public object Journal { get; set; }

        public ChoiceData Choice { get; set; } = new ChoiceData();

        /// <summary>
        /// The mastery the explorer carries in under the carry-over (#1025), or null: none. Written only when set, so a
        /// start without it reads and writes as before.
        /// </summary>
        public List<BattleCore.CardMastery> Mastery { get; set; }

        /// <summary>The card kinds the explorer carries in under the carry-over (#1025), or null: none.</summary>
        public List<string> Owned { get; set; }

        /// <summary>
        /// The life was begun under the pick after a win and moves that tire (RunStart.PicksGrowth / MovesTire). A life
        /// begun before keeps the rules its log was recorded on. Written only when set.
        /// </summary>
        public bool PicksGrowth { get; set; }

        /// <summary>The life was begun under a time limit on each layer in place of the calendar's days (RunStart.DayAndNight). Written only when set.</summary>
        public bool DayAndNight { get; set; }

        /// <summary>The layers under the first are woods too (WildMap); a life begun before keeps MapGenerator's maps there, which its saved steps were taken on. Written only when set.</summary>
        public bool DeepWoods { get; set; }

        /// <summary>The 流派 the life fights with (command_battle_v1), or null: its battles are fought with the deck. Written only when set.</summary>
        public string Lineage { get; set; }

        /// <summary>The technique in each of the board's places for the descent (TechniquePrep.Seats, null for an empty one), or null: the ones <see cref="Lineage"/> starts with. Written only when set.</summary>
        public List<string> Techniques { get; set; }

        /// <summary>The bosses' 証 the explorer sets out with (BossProofs), or null: none. Written only when set.</summary>
        public List<BossProof> Proofs { get; set; }

        /// <summary>The command battle's record the explorer sets out with, or null: the life is fought with cards. Written only when set.</summary>
        public CommandRecord Commands { get; set; }

        /// <summary>The life plays 灰の夢 and its dark nights (RunStart.Lantern, CAMP_FACILITIES_DESIGN.md §7); one begun before keeps the rests its log was recorded on. Written only when set.</summary>
        public bool Dreams { get; set; }

        /// <summary>The seed as the number the cores take (JS BigInt(start.seed)). Throws <see cref="SaveFormatException"/> when it is not a decimal u64.</summary>
        public ulong SeedValue
        {
            get
            {
                if (Seed != null && Seed.Length > 0 && ulong.TryParse(Seed, NumberStyles.None, CultureInfo.InvariantCulture, out ulong s)) return s;
                throw new SaveFormatException("bad save: the seed " + (Seed ?? "null"));
            }
        }

        // js: app/life.js:55 (the shape)
        /// <summary>{ v, generation, name, seed, toolSlots, deckMax, survivorBonus, traceLayers, carvingKnown, journal, choice } in the JS order.</summary>
        public JsonObject ToJson()
        {
            var o = new JsonObject();
            o["v"] = V;
            if (Generation.HasValue) o["generation"] = Generation.Value;
            o["name"] = Name;
            o["seed"] = Seed;
            if (ToolSlots.HasValue) o["toolSlots"] = ToolSlots.Value;
            if (DeckMax.HasValue) o["deckMax"] = DeckMax.Value;
            o["survivorBonus"] = SurvivorBonus;
            var layers = new List<object>(TraceLayers?.Count ?? 0);
            if (TraceLayers != null) foreach (int l in TraceLayers) layers.Add(l);
            o["traceLayers"] = layers;
            o["carvingKnown"] = CarvingKnown;
            o["journal"] = Journal;
            o["choice"] = (Choice ?? new ChoiceData()).ToJson();
            // The carry-over's (#1025), after the JS's keys and only when set.
            if (Mastery != null)
            {
                var rows = new List<object>(Mastery.Count);
                foreach (BattleCore.CardMastery m in Mastery)
                    rows.Add(new JsonObject { ["cardId"] = m.CardId, ["ticks"] = m.Ticks, ["rank"] = m.Rank });
                o["mastery"] = rows;
            }
            PlayerKnowledge.WoodsToJson(o, Woods, "wood", "woods");
            if (Owned != null) o["owned"] = new List<object>(Owned);
            if (PicksGrowth) o["picksGrowth"] = true;
            if (DayAndNight) o["dayAndNight"] = true;
            if (DeepWoods) o["deepWoods"] = true;
            if (Dreams) o["dreams"] = true;
            if (Lineage != null) o["lineage"] = Lineage;
            if (Techniques != null) o["techniques"] = Techniques.Cast<object>().ToList();
            if (Proofs != null && Proofs.Count > 0)
                o["proofs"] = Proofs.Select(p => (object)new JsonObject { ["boss"] = p.BossId, ["use"] = p.Use?.ToString() }).ToList();
            if (Commands != null) o["commands"] = Commands.ToJson();
            return o;
        }

        /// <summary>
        /// A stored start. Throws <see cref="SaveFormatException"/> when there is none, the seed is not a decimal u64 or
        /// the choice is not there; the rest reads as the JS reads it (a missing list is empty, a missing flag false).
        /// </summary>
        public static LifeStartData FromJson(object json)
        {
            if (!(json is JsonObject o)) throw new SaveFormatException("bad save: the life has no start");
            var s = new LifeStartData();
            if (JsonNumber.TryInt(o["v"], out int v)) s.V = v;
            if (s.V != Version)
                throw new SaveFormatException("bad save: the life is version " + s.V.ToString(CultureInfo.InvariantCulture)
                    + "; this build replays version " + Version.ToString(CultureInfo.InvariantCulture) + " only");
            s.Generation = OptionalInt(o, "generation");
            s.Name = o["name"] as string ?? "";
            s.Seed = SeedText(o["seed"]);
            _ = s.SeedValue;   // throws on a bad seed
            s.ToolSlots = OptionalInt(o, "toolSlots");
            s.DeckMax = OptionalInt(o, "deckMax");
            s.SurvivorBonus = JsonNumber.Truthy(o["survivorBonus"]);
            object layers = o["traceLayers"];
            if (layers != null)
            {
                if (!(layers is IList list) || layers is string) throw new SaveFormatException("bad save: traceLayers");
                foreach (object l in list)
                {
                    if (!JsonNumber.TryInt(l, out int layer)) throw new SaveFormatException("bad save: traceLayers");
                    s.TraceLayers.Add(layer);
                }
            }
            s.CarvingKnown = JsonNumber.Truthy(o["carvingKnown"]);
            s.Woods = PlayerKnowledge.WoodsFromJson(o, "wood", "woods");
            s.Journal = o["journal"];
            s.Choice = ChoiceData.FromJson(o["choice"]);
            object mastery = o["mastery"];
            if (mastery != null)
            {
                if (!(mastery is IList rows) || mastery is string) throw new SaveFormatException("bad save: mastery");
                s.Mastery = new List<BattleCore.CardMastery>();
                foreach (object row in rows)
                {
                    if (!(row is JsonObject m) || !(m["cardId"] is string id) || !JsonNumber.TryInt(m["ticks"], out int ticks)
                        || !JsonNumber.TryInt(m["rank"], out int rank) || ticks < 0 || rank < 0 || rank > 3)
                        throw new SaveFormatException("bad save: mastery");
                    s.Mastery.Add(new BattleCore.CardMastery(id, ticks, rank));
                }
                s.Mastery = DroppedCards.Mastery(s.Mastery);
            }
            s.PicksGrowth = JsonNumber.Truthy(o["picksGrowth"]);
            s.DayAndNight = JsonNumber.Truthy(o["dayAndNight"]);
            s.DeepWoods = JsonNumber.Truthy(o["deepWoods"]);
            s.Dreams = JsonNumber.Truthy(o["dreams"]);
            s.Lineage = o["lineage"] as string;
            if (s.Lineage != null && !CommandKit.IsLineage(s.Lineage)) throw new SaveFormatException("bad save: lineage");
            try
            {
                s.Commands = CommandRecord.FromJson(o["commands"]);
            }
            catch (InheritanceRuleException e)
            {
                throw new SaveFormatException("bad save: commands (" + e.Message + ")", e);
            }
            if (o["techniques"] is IList techniques)
            {
                s.Techniques = techniques.Cast<object>().Select(t => t as string).ToList();
                if (!TechniquePrep.MayCarry(s.Lineage ?? "", s.Techniques, s.Commands?.Techniques.Concat(s.Commands.Learned).ToList())) throw new SaveFormatException("bad save: techniques");
            }
            object proofs = o["proofs"];
            if (proofs != null)
            {
                if (!(proofs is IList held) || proofs is string) throw new SaveFormatException("bad save: proofs");
                s.Proofs = new List<BossProof>();
                foreach (object row in held)
                {
                    if (!(row is JsonObject p) || !(p["boss"] is string boss) || boss.Length == 0) throw new SaveFormatException("bad save: proofs");
                    ProofUse? use = null;
                    if (p["use"] is string name) use = Enum.TryParse(name, out ProofUse of) ? of : throw new SaveFormatException("bad save: proofs");
                    s.Proofs.Add(new BossProof(boss, use));
                }
            }
            if (o["owned"] != null) s.Owned = DroppedCards.Kinds(ChoiceData.Strings(o["owned"], "owned"));
            return s;
        }

        private static int? OptionalInt(JsonObject o, string key)
        {
            object v = o[key];
            if (v == null) return null;
            if (JsonNumber.TryInt(v, out int i)) return i;
            throw new SaveFormatException("bad save: " + key);
        }

        /// <summary>A seed as stored: a decimal string, an integer, or the {"$big": "…"} tag of save.js's replacer.</summary>
        private static string SeedText(object v)
        {
            switch (v)
            {
                case string text: return text;
                case JsonObject big when big["$big"] is string b: return b;
            }
            if (JsonNumber.TryLong(v, out long l) && l >= 0) return l.ToString(CultureInfo.InvariantCulture);
            throw new SaveFormatException("bad save: the life has no seed");
        }
    }

    /// <summary>The lineage's JSON, through the inheritance module (Inheritance.toJSON / fromJSON, which validates).</summary>
    internal static class LineageCodec
    {
        internal static Lineage Read(object json) => Inheritance.FromJson(DroppedCards.Lineage(json));

        internal static object Write(Lineage lineage) => Inheritance.ToJson(lineage);
    }
}
