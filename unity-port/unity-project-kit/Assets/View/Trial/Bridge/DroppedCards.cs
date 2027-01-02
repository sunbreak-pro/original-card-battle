// A save written before #898 can still hold the nine cards swordsman_cards_v4 v4.11 dropped (#830), and the card table
// no longer knows them (CardCatalog.ById throws), so 「つづきから」 would refuse the whole life (#1129). The save is read
// with each of them as the similar card the design doc kept in its place. Only the read changes: the next write stores
// the new ids, so reading again changes nothing.
//
// Engine-free (no UnityEngine).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BattleCore;
using InheritanceCore;

namespace Trial.Bridge
{
    public static class DroppedCards
    {
        // swordsman_cards_v4.md §6, the v4.11 entry (#830): each dropped card and the similar cards that entry names as
        // kept, in the order it names them. The first is the one the card is read as; the deck falls back on the next
        // ones only when the first has no seat left (Seat).
        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["probe_thrust"] = new[] { CardCatalog.Overhead.Id },                                            // #7 探り突き
            ["deep_breath"] = new[] { CardCatalog.IronBlock.Id },                                            // #15 深い呼吸
            ["spirit_roar"] = new[] { CardCatalog.WarCry.Id },                                               // #20 気迫
            ["shield_bash"] = new[] { CardCatalog.EvadeCut.Id, CardCatalog.Deflect.Id },                     // #51 盾打ち
            ["whirlwind"] = new[] { CardCatalog.Overhead.Id, CardCatalog.CrescentCut.Id },                   // #54 旋風斬り
            ["hunter_mark"] = new[] { CardCatalog.StoneThrow.Id, CardCatalog.LeapBack.Id },                  // #56 狩人の印
            ["snap_guard"] = new[] { CardCatalog.IronBlock.Id, CardCatalog.LowGuard.Id, CardCatalog.Bulwark.Id }, // #59 咄嗟の受け
            ["leg_sweep"] = new[] { CardCatalog.BodyCheck.Id },                                              // #62 足払い
            ["mist_step"] = new[] { CardCatalog.WaterStance.Id, CardCatalog.PurgeFlash.Id, CardCatalog.RootStride.Id }, // #70 霞み足
            // v4.19: the two こうだいさん took out on 2026-12-29.
            ["reach_thrust"] = new[] { CardCatalog.KesaCut.Id, CardCatalog.ThrowBlade.Id },                  // #10 伸び突き
            ["step_in_guard"] = new[] { CardCatalog.SlideStep.Id, CardCatalog.DashIn.Id },                   // #37 足捌き・前
        };

        /// <summary>The dropped ids, each with the kept cards it is read as (the first is its successor).</summary>
        public static IReadOnlyDictionary<string, IReadOnlyList<string>> Similar { get; } =
            Table.ToDictionary(p => p.Key, p => (IReadOnlyList<string>)Array.AsReadOnly(p.Value), StringComparer.Ordinal);

        public static bool IsDropped(string id) => id != null && Table.ContainsKey(id);

        /// <summary>The card a dropped id is read as; any other id as it is.</summary>
        public static string SuccessorOf(string id) => IsDropped(id) ? Table[id][0] : id;

        // ------------------------------------------------------------------ the deck

        /// <summary>
        /// The deck by instance with each dropped card on a kept one. The instance id stays, because the log's TryPlay
        /// names the card by it. A row takes the first similar card with a seat left; one with none is left out.
        /// </summary>
        public static List<DeckRow> Deck(IReadOnlyList<DeckRow> rows)
        {
            if (rows == null) return new List<DeckRow>();
            if (!rows.Any(r => IsDropped(r.DefId))) return rows.ToList();
            var held = new List<string>();
            foreach (DeckRow r in rows) if (!IsDropped(r.DefId)) held.Add(r.DefId);
            var output = new List<DeckRow>(rows.Count);
            foreach (DeckRow r in rows)
            {
                if (!IsDropped(r.DefId))
                {
                    output.Add(r);
                    continue;
                }
                string seat = Seat(r.DefId, held);
                if (seat == null) continue;
                held.Add(seat);
                output.Add(new DeckRow(r.InstanceId, seat));
            }
            return output;
        }

        /// <summary>
        /// A deck saved as DeckBuilder.Save writes it ("id:n,id:n") with each dropped card on a kept one, the same way
        /// as <see cref="Deck"/>. Text without a dropped id, or text that does not read as that shape, comes back as it
        /// is: DeckBuilder says why it cannot read it.
        /// </summary>
        public static string DeckText(string saved)
        {
            if (string.IsNullOrEmpty(saved)) return saved;
            var entries = new List<KeyValuePair<string, int>>();
            foreach (string entry in saved.Split(','))
            {
                string[] pair = entry.Split(':');
                if (pair.Length != 2 || pair[0].Length == 0
                    || !int.TryParse(pair[1], NumberStyles.None, CultureInfo.InvariantCulture, out int n) || n < 1)
                    return saved;
                entries.Add(new KeyValuePair<string, int>(pair[0], n));
            }
            if (!entries.Any(e => IsDropped(e.Key))) return saved;
            var held = new List<string>();
            foreach (var e in entries.Where(e => !IsDropped(e.Key))) held.AddRange(Enumerable.Repeat(e.Key, e.Value));
            foreach (var e in entries.Where(e => IsDropped(e.Key)))
            {
                for (int i = 0; i < e.Value; i++)
                {
                    string seat = Seat(e.Key, held);
                    if (seat != null) held.Add(seat);
                }
            }
            // DeckBuilder.Save writes the kinds in the catalog's order and refuses an id given twice.
            var counts = held.GroupBy(id => id, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
            var order = CardCatalog.All.Select(d => d.Id).Where(counts.ContainsKey)
                .Concat(entries.Select(e => e.Key).Where(id => counts.ContainsKey(id) && !CardCatalog.All.Any(d => d.Id == id)))
                .Distinct(StringComparer.Ordinal);
            return string.Join(",", order.Select(id => id + ":" + counts[id].ToString(CultureInfo.InvariantCulture)));
        }

        /// <summary>
        /// The first similar card of <paramref name="dropped"/> the deck still has a seat for: under three copies
        /// (§8) and not the other starter stance of a deck that holds one (#1038). Null: none has.
        /// </summary>
        private static string Seat(string dropped, IReadOnlyCollection<string> held)
        {
            foreach (string id in Table[dropped])
            {
                if (held.Count(h => h == id) >= Constants.CopiesMax) continue;
                if (IsStarterStance(id) && held.Any(h => h != id && IsStarterStance(h))) continue;
                return id;
            }
            return null;
        }

        private static bool IsStarterStance(string id) => CardCatalog.StarterStances.Any(s => s.Id == id);

        // ------------------------------------------------------------------ mastery and kinds

        /// <summary>
        /// Mastery with each dropped card's record on its successor. A successor that has a record of its own keeps the
        /// higher rank and the higher ticks, as Inheritance.MergeMastery keeps an inherited card; two cards merged into
        /// one never add a card at 段 3.
        /// </summary>
        public static List<CardMastery> Mastery(IEnumerable<CardMastery> records)
        {
            var output = new List<CardMastery>();
            if (records == null) return output;
            if (!records.Any(r => r != null && IsDropped(r.CardId))) return records.ToList();
            foreach (CardMastery r in records)
            {
                if (r == null) continue;
                string id = SuccessorOf(r.CardId);
                int at = output.FindIndex(m => m.CardId == id);
                if (at < 0) output.Add(r with { CardId = id });
                else output[at] = new CardMastery(id, Math.Max(output[at].Ticks, r.Ticks), Math.Max(output[at].Rank, r.Rank));
            }
            return output;
        }

        /// <summary>Card kinds with each dropped id as its successor, each once, in the order first named.</summary>
        public static List<string> Kinds(IEnumerable<string> ids)
        {
            List<string> list = (ids ?? Array.Empty<string>()).ToList();
            return list.Any(IsDropped) ? list.Select(SuccessorOf).Distinct(StringComparer.Ordinal).ToList() : list;
        }

        // ------------------------------------------------------------------ the lineage, as JSON

        /// <summary>
        /// The lineage JSON (Inheritance.ToJson's shape) with its card ids read through the table, changed in place:
        /// the traces' card candidates and withheld cards, named again at their 段, and the carry-over's cards and kinds.
        /// Read before Inheritance.FromJson, which refuses a carry-over listing a card twice. Any other shape is left as
        /// it is for FromJson to judge. Returns <paramref name="json"/>.
        /// </summary>
        public static object Lineage(object json)
        {
            if (!(json is JsonObject lineage)) return json;
            if (lineage["Traces"] is List<object> traces)
            {
                foreach (object t in traces)
                {
                    if (!(t is JsonObject trace)) continue;
                    if (trace["Candidates"] is List<object> candidates)
                        trace["Candidates"] = CardRows(candidates, c => c["Kind"] as string == "Card", "Ticks", setId: true);
                    if (trace["Withheld"] is List<object> withheld)
                        trace["Withheld"] = CardRows(withheld, c => true, null, setId: false);
                }
            }
            if (lineage["Carryover"] is JsonObject carry)
            {
                if (carry["Cards"] is List<object> cards) carry["Cards"] = CardRows(cards, c => true, "Ticks", setId: false, rename: false);
                if (carry["Owned"] is List<object> owned && owned.Any(o => IsDropped(o as string)))
                    carry["Owned"] = owned.Select(o => o is string s ? SuccessorOf(s) : o).Distinct().ToList();
            }
            return json;
        }

        // ------------------------------------------------------------------ the life's log

        /// <summary>
        /// A logged call's arguments with its card ids read through the table: E.Learn, E.Raise and E.Train name a card, and
        /// E.Inherit carries the take's cards (TakenLegacy.ToJson), which Expedition.Inherit looks up in the catalog.
        /// Other calls name cards by instance id only, which <see cref="Deck"/> keeps.
        /// </summary>
        public static List<object> CallArgs(string tag, string method, List<object> args)
        {
            if (tag != "E" || args == null || args.Count == 0) return args;
            if ((method == "Learn" || method == "Raise" || method == "Train") && args[0] is string id && IsDropped(id))
            {
                var copy = new List<object>(args);
                copy[0] = SuccessorOf(id);
                return copy;
            }
            if (method == "Inherit" && args[0] is JsonObject take && take["Cards"] is List<object> cards)
                take["Cards"] = CardRows(cards, c => true, "Ticks", setId: false);
            return args;
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>
        /// JSON card rows ({ CardId, Rank, Ticks?, Name?, Id? }) with each dropped CardId on its successor. A successor
        /// listed twice keeps one row, where it first stood, with the higher Rank and Ticks (a trace offers a card once,
        /// and Inheritance.TakeTrace takes the first candidate of an id). <paramref name="setId"/> rewrites a candidate's
        /// Id ("card:" + CardId); <paramref name="rename"/> names the row again at its 段 (Names.CardName).
        /// </summary>
        private static List<object> CardRows(List<object> rows, Func<JsonObject, bool> isCard, string ticksKey, bool setId, bool rename = true)
        {
            if (!rows.Any(r => r is JsonObject o && isCard(o) && IsDropped(o["CardId"] as string))) return rows;
            var output = new List<object>(rows.Count);
            var byId = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
            foreach (JsonObject o in rows.OfType<JsonObject>().Where(isCard))
                if (o["CardId"] is string kept && !IsDropped(kept) && !byId.ContainsKey(kept)) byId[kept] = o;
            foreach (object row in rows)
            {
                if (!(row is JsonObject o) || !isCard(o) || !(o["CardId"] is string id) || !IsDropped(id))
                {
                    output.Add(row);
                    continue;
                }
                string to = SuccessorOf(id);
                if (byId.TryGetValue(to, out JsonObject had))
                {
                    Raise(had, o, "Rank");
                    if (ticksKey != null) Raise(had, o, ticksKey);
                    if (rename) had["Name"] = Names.CardName(to, Int(had["Rank"]));
                    continue;
                }
                o["CardId"] = to;
                if (setId) o["Id"] = "card:" + to;
                if (rename) o["Name"] = Names.CardName(to, Int(o["Rank"]));
                byId[to] = o;
                output.Add(o);
            }
            return output;
        }

        private static void Raise(JsonObject into, JsonObject from, string key)
        {
            if (JsonNumber.TryInt(from[key], out int v) && (!JsonNumber.TryInt(into[key], out int had) || v > had)) into[key] = v;
        }

        private static int Int(object v) => JsonNumber.TryInt(v, out int i) ? i : 0;
    }
}
