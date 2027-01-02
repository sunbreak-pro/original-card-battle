// What a command battle is entered with, as it is being chosen (command_battle_v1 §7): one 流派 and up to four techniques of
// each kind, each in one of the board's twelve places. The screen that shows it is Trial.Meta's PrepScene; the order of the
// rules and the words is the prototype's (command-battle/game/game.js, prep, seatsOf and refill).
using System;
using System.Collections.Generic;
using System.Linq;
using CommandCore;

namespace Depiction.Bridge
{
    /// <summary>One technique as the list of them shows it.</summary>
    public sealed class TechniqueEntry
    {
        public string Id = "", Name = "", Lit = "", Lineage = "";
        public CommandRole Role;

        /// <summary>As CommandTile's, with the number it has before any fight.</summary>
        public CommandIcon Icon;
        public string Number = "";

        /// <summary>As CommandTile.Corners.</summary>
        public int Corners = 4;

        /// <summary>In hand: one the 流派 starts with or one found on the road.</summary>
        public bool Held = true;

        /// <summary>For a found one that a fall put out of use (§7.4): what to do in a fight to have it back. "" for any other.</summary>
        public string Condition = "";

        /// <summary>Found on the road and not used yet.</summary>
        public bool New;

        /// <summary>The uses that still bring it to its next 段 (command_battle_v1 §6.2); 0 at the last one.</summary>
        public int ToGrow;

        /// <summary>The gap it reaches, 「0〜2」; "" for one that is not aimed.</summary>
        public string Reach = "";

        /// <summary>What it does, and the gap it reaches when it is aimed.</summary>
        public string Text = "";
    }

    /// <summary>One 流派 as its plate and its details show it.</summary>
    public sealed class SchoolEntry
    {
        public string Id = "", Name = "", Stance = "", StanceName = "";

        /// <summary>The 派生技 of this 流派 found so far, out of all it has.</summary>
        public int Found, Chains;

        /// <summary>The 流派's own basic techniques in hand, out of all it has; the common ones are not counted (§7.3).</summary>
        public int Techniques, AllTechniques;
    }

    public sealed class TechniquePrep
    {
        /// <summary>The arrangements kept for each 流派 (command_battle_v1 §5.2.1).</summary>
        public const int Sets = 3;
        public const int SeatsPerRole = CommandRules.SlotsPerKind;

        /// <summary>A blow reaching this gap does in place of a step forward: 明水流 starts with none.</summary>
        private const int FarBlow = 6;

        private readonly Dictionary<string, IReadOnlyList<string>> _seatsOf = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        private readonly HashSet<string> _known;
        private readonly HashSet<string> _found;
        private readonly HashSet<string> _lapsed;
        private readonly IReadOnlyDictionary<string, int> _uses;
        private readonly Dictionary<string, int> _setOf = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly IReadOnlyCollection<string> _chains;
        private string[] _seats;

        /// <param name="seats">The places kept, by <see cref="KeyOf"/>: twelve technique ids, null for an empty one. One that no longer fits the rules is filled up again.</param>
        /// <param name="sets">Which of its arrangements each 流派 has in use; the first where it is not said.</param>
        /// <param name="known">The 派生技 found so far.</param>
        /// <param name="found">The basic techniques found on the road (CommandRecord.Techniques) and the 派生技 learned; null to choose from all the basic ones.</param>
        /// <param name="uses">How many times each technique was used, which gives its 段 in the fight.</param>
        /// <param name="lapsed">The found ones a fall put out of use (CommandRecord.Lapsed).</param>
        /// <param name="slots">How many of the twelve places are open (StonePowers.TechniqueSlots).</param>
        /// <param name="chains">The chains whose 伝書 is at hand, for the fight; null for all.</param>
        public TechniquePrep(string lineage, IReadOnlyDictionary<string, IReadOnlyList<string>> seats = null, IEnumerable<string> known = null,
            IEnumerable<string> found = null, IReadOnlyDictionary<string, int> uses = null, IEnumerable<string> lapsed = null,
            IReadOnlyDictionary<string, int> sets = null, int slots = CommandRules.AllSlots, IReadOnlyCollection<string> chains = null)
        {
            Slots = slots;
            _chains = chains;
            if (sets != null)
                foreach (KeyValuePair<string, int> used in sets)
                    if (used.Value > 0 && used.Value < Sets) _setOf[used.Key] = used.Value;
            _lapsed = new HashSet<string>(lapsed ?? Array.Empty<string>(), StringComparer.Ordinal);
            _uses = uses;
            _found = found == null ? null : new HashSet<string>(found, StringComparer.Ordinal);
            _known = new HashSet<string>(known ?? Array.Empty<string>(), StringComparer.Ordinal);
            if (seats != null)
                foreach (KeyValuePair<string, IReadOnlyList<string>> kept in seats) _seatsOf[kept.Key] = kept.Value;
            Lineage = LineageCatalog.Get(lineage).Id;
            _seats = SeatsFor(Lineage);
        }

        public string Lineage { get; private set; }

        public int Slots { get; }

        /// <summary>Whether this place may hold a technique yet.</summary>
        public bool IsOpen(int seat) => CommandSeats.IsOpen(seat, Slots);

        /// <summary>Every open place is taken, so one technique has to go before another comes.</summary>
        public bool Full => Techniques.Count >= Slots;

        /// <summary>The twelve places, four to a role in the order of <see cref="CommandRole"/>; null for an empty one.</summary>
        public IReadOnlyList<string> Seats => _seats;

        /// <summary>The key an arrangement is kept under: the 流派 for its first one, "water#2" for the second.</summary>
        public static string KeyOf(string lineage, int set) => set == 0 ? lineage : lineage + "#" + (set + 1);

        public static bool IsKey(string key) => CommandKit.All.Any(l => Enumerable.Range(0, Sets).Any(set => KeyOf(l.Id, set) == key));

        /// <summary>Which of the chosen 流派's arrangements is in use, from 0.</summary>
        public int Set => _setOf.TryGetValue(Lineage, out int set) ? set : 0;

        /// <summary>The arrangement in use by 流派, to be kept with <see cref="Kept"/>.</summary>
        public IReadOnlyDictionary<string, int> SetsInUse => _setOf;

        /// <summary>Takes up another arrangement. One opened for the first time starts as a copy of the one in use. False when it is the one in use.</summary>
        public bool Open(int set)
        {
            if (set == Set || set < 0 || set >= Sets) return false;
            Keep();
            _setOf[Lineage] = set;
            if (!_seatsOf.ContainsKey(KeyOf(Lineage, set))) Keep();
            _seats = SeatsFor(Lineage);
            return true;
        }

        private void Keep() => _seatsOf[KeyOf(Lineage, Set)] = _seats.ToArray();

        /// <summary>The places of every 流派 chosen so far, to be kept.</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> Kept => _seatsOf;

        public IReadOnlyList<string> Techniques => _seats.Where(id => id != null).ToList();

        public bool Has(string id) => Array.IndexOf(_seats, id) >= 0;

        public int CountOf(CommandRole role) => Techniques.Count(id => RoleOf(id) == role);

        /// <summary>Changes the 流派, which comes back with the techniques it was left with. False when it is the one chosen.</summary>
        public bool Choose(string lineage)
        {
            if (lineage == Lineage) return false;
            Keep();
            Lineage = LineageCatalog.Get(lineage).Id;
            _seats = SeatsFor(Lineage);
            return true;
        }

        /// <summary>Takes a technique, or puts it back. False when its role's places are full.</summary>
        public bool Toggle(string id)
        {
            int at = Array.IndexOf(_seats, id);
            if (at >= 0) _seats[at] = null;
            else if (!MayTake(Lineage, id, _found) || Full || CountOf(RoleOf(id)) >= SeatsPerRole) return false;
            else Seat(_seats, id, Slots);
            Keep();
            return true;
        }

        /// <summary>
        /// Puts a technique in a place. One already on the board changes places with what stands there; one from the list takes
        /// its place, and is refused when its role would be one too many. A shut place takes none.
        /// </summary>
        public bool Stand(string id, int seat)
        {
            if (!IsOpen(seat)) return false;
            int from = Array.IndexOf(_seats, id);
            string there = _seats[seat];
            if (from >= 0) _seats[from] = there;
            else if (!MayTake(Lineage, id, _found) || _seats.Count(s => s != null && s != there && RoleOf(s) == RoleOf(id)) >= SeatsPerRole) return false;
            _seats[seat] = id;
            Keep();
            return true;
        }

        /// <summary>The techniques stand elsewhere than they would on their own.</summary>
        public bool Rearranged => !_seats.SequenceEqual(SeatsOf(null, Techniques, Slots));

        /// <summary>Puts the chosen techniques back where they would stand on their own.</summary>
        public void Reset()
        {
            _seats = SeatsOf(null, Techniques, Slots);
            Keep();
        }

        /// <summary>Why the fight cannot be entered yet; "" when it can.</summary>
        public string Lacks =>
            CountOf(CommandRole.Attack) == 0 ? "アタックを1つ以上選んでください。"
            : !Techniques.Select(CommandCatalog.Get).Any(c => c.Move > 0 || c.Dash > 0 || c.ReachMax >= FarBlow) ? "前へ出る技か、遠くへ届く技を入れてください。"
            : "";

        public CommandKit Kit() => KitOf(Lineage, _seats, _known, _uses, Slots, _chains);

        /// <summary>A 流派 with the techniques of these places.</summary>
        public static CommandKit KitOf(string lineage, IReadOnlyList<string> seats, IEnumerable<string> known = null, IReadOnlyDictionary<string, int> uses = null,
            int slots = CommandRules.AllSlots, IEnumerable<string> chains = null) =>
            new CommandKit(new[] { lineage }, seats.Where(id => id != null).ToList(), known, uses: uses, seats: seats, slots: slots, chains: chains);

        /// <summary>The 伝書 of the chosen 流派's chains that begin with this technique, as far as the journal has them; an incomplete one without its last step.</summary>
        public IReadOnlyList<string> ScrollsFrom(string id) =>
            LineageCatalog.Get(Lineage).Chains.Where(c => ChainCatalog.Get(c).Parts[0] == id && (_known.Contains(c) || _chains != null && _chains.Contains(c)))
                .OrderByDescending(_known.Contains).Select(c => CommandText.ScrollOf(c, _known.Contains(c))).ToList();

        public IReadOnlyList<SchoolEntry> Schools => LineageCatalog.All.Select(l => new SchoolEntry
        {
            Id = l.Id, Name = l.Name,
            StanceName = CommandText.StanceName(l.Stance), Stance = CommandText.StanceText(l.Stance),
            Techniques = l.Commands.Count(id => MayTake(l.Id, id, _found)), AllTechniques = l.Commands.Count,
            Found = l.Chains.Count(_known.Contains), Chains = l.Chains.Count,
        }).ToList();

        /// <summary>The techniques any 流派 may take, as the chosen one holds them.</summary>
        public IReadOnlyList<TechniqueEntry> Common => LineageCatalog.Common.Select(id => Entry(id, Lineage)).ToList();

        /// <summary>A technique as the chosen 流派 holds it.</summary>
        public TechniqueEntry Mine(string id) => Entry(id, Lineage);

        /// <summary>Every technique of one kind in hand, as the list has them: the 流派's own, the 派生技 learned, then the common ones.</summary>
        public IReadOnlyList<TechniqueEntry> InHand(CommandRole role) => Pool(role).Where(t => t.Held).ToList();

        /// <summary>The found ones of one kind a fall put out of use, each with its condition (§7.4).</summary>
        public IReadOnlyList<TechniqueEntry> OutOfUse(CommandRole role) => Pool(role).Where(t => t.Condition.Length > 0).ToList();

        /// <summary>How many of one kind are still to be found.</summary>
        public int Unfound(CommandRole role) => Pool(role).Count(t => !t.Held && t.Condition.Length == 0);

        private IEnumerable<TechniqueEntry> Pool(CommandRole role) =>
            LineageCatalog.Get(Lineage).Commands.Concat(LearnedOf(Lineage)).Concat(LineageCatalog.Common).Where(id => RoleOf(id) == role).Select(id => Entry(id, Lineage));

        /// <summary>The 流派 a 派生技 belongs to, or null for one that several share.</summary>
        public static string LineageOfChain(string chainId)
        {
            List<string> owners = LineageCatalog.All.Where(l => l.Chains.Contains(chainId)).Select(l => l.Id).ToList();
            return owners.Count == 1 ? owners[0] : null;
        }

        private IEnumerable<string> LearnedOf(string lineage) =>
            _found == null ? Enumerable.Empty<string>() : CommandCatalog.Learned.Select(c => c.Id).Where(id => MayTake(lineage, id, _found));

        private TechniqueEntry Entry(string id, string lineage)
        {
            TechniqueEntry entry = Entry(id);
            CommandDef def = CommandCatalog.Get(id);
            (entry.Icon, entry.Number) = CommandBattleSource.BadgeOf(def, CommandLoop.AtRest(id, RankOf(id), LineageCatalog.Get(lineage).Stance), def.Move);
            entry.Held = MayTake(lineage, id, _found);
            if (!entry.Held && _lapsed.Contains(id)) entry.Condition = CommandText.ConditionOf(id);
            int uses = _uses != null && _uses.TryGetValue(id, out int n) ? n : 0;
            entry.New = uses == 0 && _found != null && _found.Contains(id) && def.ChainId == null;
            entry.ToGrow = CommandRules.UsesToGrow.Where(need => need > uses).Select(need => need - uses).FirstOrDefault();
            return entry;
        }

        /// <summary>Whether a fight may be entered with these places: twelve, holding techniques of the 流派 or common, each once, no role over its four and none on a shut place.</summary>
        public static bool MayCarry(string lineage, IReadOnlyList<string> seats, IReadOnlyCollection<string> found = null, int slots = CommandRules.AllSlots)
        {
            if (seats == null || seats.Count != CommandSeats.Count || seats.Where((id, i) => id != null && !CommandSeats.IsOpen(i, slots)).Any()) return false;
            List<string> held = seats.Where(id => id != null).ToList();
            return held.Count > 0 && held.Distinct().Count() == held.Count && held.All(id => CommandCatalog.Basic.Any(c => c.Id == id) || found != null && found.Contains(id) && CommandCatalog.Learned.Any(c => c.Id == id))
                && held.All(id => MayTake(lineage, id, found)) && CommandRules.OverfullKinds(held).Count == 0;
        }

        /// <summary>
        /// The place of each technique: the one <paramref name="kept"/> gives it, and for the rest the first empty one of its
        /// role's four, from the one that steps back to the one that steps forward, or else the first empty one anywhere. Only open places count.
        /// </summary>
        public static string[] SeatsOf(IReadOnlyList<string> kept, IEnumerable<string> techniques, int slots = CommandRules.AllSlots)
        {
            List<string> rest = techniques.ToList();
            var seats = new string[CommandSeats.Count];
            for (int i = 0; kept != null && i < seats.Length && i < kept.Count; i++)
                if (kept[i] != null && CommandSeats.IsOpen(i, slots) && rest.Remove(kept[i])) seats[i] = kept[i];
            foreach (string id in rest.OrderBy(id => CommandCatalog.Get(id).Move)) Seat(seats, id, slots);
            return seats;
        }

        /// <summary>The 流派 a technique belongs to; "" for one any of them may take.</summary>
        public static string LineageOf(string id)
        {
            string chain = CommandCatalog.Get(id).ChainId;
            return LineageCatalog.All.FirstOrDefault(l => chain == null ? l.Commands.Contains(id) : l.Chains.Contains(chain))?.Id ?? "";
        }

        /// <summary>CommandTile.Corners.</summary>
        public static int CornersOf(string id)
        {
            string chain = CommandCatalog.Get(id).ChainId;
            return chain == null ? 4 : CommandText.TierOf(ChainCatalog.Get(chain)) > 1 ? 12 : 8;
        }

        /// <summary>The 段 its uses have brought a technique to.</summary>
        public int RankOf(string id) => _uses != null && _uses.TryGetValue(id, out int uses) ? CommandRules.RankAt(uses) : 0;

        /// <summary>What the list says of a technique.</summary>
        public static TechniqueEntry Entry(string id)
        {
            CommandDef def = CommandCatalog.Get(id);
            string reach = def.ReachMax == null ? "" : def.ReachMin == def.ReachMax ? def.ReachMin.ToString() : def.ReachMin + "〜" + def.ReachMax;
            return new TechniqueEntry { Id = id, Name = def.Name, Role = RoleOf(id), Reach = reach, Text = CommandText.Of(id) + (reach.Length > 0 ? "　間合い " + reach : ""), Lit = CommandText.LitOf(id), Lineage = LineageOf(id), Corners = CornersOf(id) };
        }

        // A kept arrangement that no longer fits (a fall took a technique out of use) keeps what still does and is filled up with what is in hand.
        private string[] SeatsFor(string lineage)
        {
            IReadOnlyList<string> deck = LineageCatalog.DeckOf(LineageCatalog.Get(lineage), _found, Slots);
            if (!_seatsOf.TryGetValue(KeyOf(lineage, _setOf.TryGetValue(lineage, out int set) ? set : 0), out IReadOnlyList<string> kept)) return SeatsOf(null, deck, Slots);
            if (MayCarry(lineage, kept, _found, Slots)) return kept.ToArray();
            var all = new HashSet<string>(CommandCatalog.Basic.Concat(CommandCatalog.Learned).Select(c => c.Id), StringComparer.Ordinal);
            var take = new List<string>();
            foreach (string id in OpenFirst(kept, Slots).Concat(deck))
                if (id != null && all.Contains(id) && !take.Contains(id) && MayTake(lineage, id, _found) && CommandRules.Fits(take.Append(id), Slots)) take.Add(id);
            return SeatsOf(kept, take, Slots);
        }

        /// <summary>The techniques of these places, those on shut ones last: with too many, they are the ones left behind.</summary>
        public static IEnumerable<string> OpenFirst(IReadOnlyList<string> seats, int slots) =>
            seats.Select((id, i) => (Id: id, Open: CommandSeats.IsOpen(i, slots))).Where(s => s.Id != null).OrderBy(s => s.Open ? 0 : 1).Select(s => s.Id);

        private static bool MayTake(string lineage, string id, IReadOnlyCollection<string> found) =>
            found == null ? LineageCatalog.MayTake(new[] { lineage }, id) : LineageCatalog.IsHeld(new[] { lineage }, id, found);

        // Its own role's first empty place; with those taken, the first empty one anywhere. Open places alone.
        private static void Seat(string[] seats, string id, int slots)
        {
            int home = CommandSeats.Home(RoleOf(id), 0);
            List<int> free = Enumerable.Range(0, seats.Length).Where(i => seats[i] == null && CommandSeats.IsOpen(i, slots)).ToList();
            seats[free.Where(i => i >= home && i < home + SeatsPerRole).DefaultIfEmpty(free[0]).First()] = id;
        }

        private static CommandRole RoleOf(string id)
        {
            CommandKind kind = CommandCatalog.Get(id).Kind;
            return kind == CommandKind.Attack ? CommandRole.Attack : kind == CommandKind.Guard ? CommandRole.Guard : CommandRole.Skill;
        }
    }
}
