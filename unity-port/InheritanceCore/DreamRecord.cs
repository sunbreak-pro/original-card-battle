#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace InheritanceCore
{
    /// <summary>The columns of 灯の石板, left to right (dungeon_exploration_v4.md §3.6). The names are saved.</summary>
    public enum StoneColumn
    {
        /// <summary>器.</summary>
        Vessel,

        /// <summary>明るさ.</summary>
        Brightness,

        /// <summary>命脈.</summary>
        Vitality,

        /// <summary>戦意.</summary>
        Spirit,
    }

    /// <summary>The items a 火種 is exchanged for at a 旅の拠点, one of each, which work for good by being held (CAMP_FACILITIES_DESIGN.md §7.2). The names are saved.</summary>
    public enum EmberGift
    {
        /// <summary>The dream's fire gives back all HP.</summary>
        Fire,

        /// <summary>Once a run, a lost fight is fought again from its start.</summary>
        FightAgain,

        /// <summary>A won encounter gives back more stamina.</summary>
        WinStamina,

        /// <summary>The boss comes a day later.</summary>
        LongerStay,

        /// <summary>Once a day, the way back to any place reached takes no stamina.</summary>
        Return,

        /// <summary>The map shows where the heavy chests and the stone altars of a wood are.</summary>
        Treasures,
    }

    /// <summary>Why a mark of the stone cannot be lit now.</summary>
    public enum MarkRefusal
    {
        None,
        AllLit,
        BandShut,
        NotEnoughLight,
        NotEnoughShards,
    }

    /// <summary>What the lit marks give. A later mark of a kind takes the earlier one's place; max HP and max stamina add up. TechniqueSlots is
    /// how many of the board's twelve places are open, and so how many techniques a fight is entered with.</summary>
    public sealed record StonePowers(
        int LightCap, int Keeps, int WinLight, int TechniqueSlots,
        int Sight, bool DeadEnds, bool Steady, int Lasts, bool Straight, bool BossWay,
        int MaxHp, int MaxStamina,
        int StartGuard, int WinHeal, int FirstBlow, int StartStamina);

    /// <summary>灯の石板 (dungeon_exploration_v4.md §3.6): 4 columns of 14 marks in 4 bands, what each costs and what it gives.</summary>
    public static class LanternStone
    {
        public const int Columns = 4, Bands = 4, Depth = 14;

        /// <summary>The places open before any mark is lit (Koudai-san, 2027-01-02): the board's upper row.</summary>
        public const int FirstTechniqueSlots = 6;

        /// <summary>灯 the altar leaves (dungeon_exploration_v4.md §3.6).</summary>
        public const int ShrineLight = 2;

        private static readonly int[] BandSizes = { 3, 3, 4, 4 };

        private static readonly (int Light, int Shards)[] Costs =
        {
            (2, 0), (3, 1), (4, 2),
            (4, 2), (5, 2), (6, 3),
            (5, 3), (6, 3), (7, 3), (8, 4),
            (8, 4), (9, 4), (10, 5), (12, 5),
        };

        public static int SizeOf(int band) => BandSizes[band];

        /// <summary>The first mark of a band, counted from 0 at the column's foot.</summary>
        public static int FirstOf(int band) => BandSizes.Take(band).Sum();

        public static int BandOf(int mark)
        {
            int band = 0;
            while (mark >= FirstOf(band) + BandSizes[band]) band++;
            return band;
        }

        public static (int Light, int Shards) CostOf(int mark) => Costs[mark];

        /// <summary>How many 火種 open the whole stone.</summary>
        public const int EmbersToOpen = 4;

        /// <summary>How many bands are open: the 1st, 2nd and 4th 火種 put into the stone open one each.</summary>
        public static int OpenBands(int embers) => embers >= EmbersToOpen ? 4 : embers >= 2 ? 3 : embers >= 1 ? 2 : 1;

        /// <summary>
        /// What these many lit marks of each column give. The marks of the 3rd and 4th bands that are not read here yet
        /// cannot be lit: no second boss leaves a 火種 in this build.
        /// </summary>
        public static StonePowers Powers(IReadOnlyList<int> lit)
        {
            int vessel = lit[(int)StoneColumn.Vessel], bright = lit[(int)StoneColumn.Brightness],
                vital = lit[(int)StoneColumn.Vitality], spirit = lit[(int)StoneColumn.Spirit];
            int[] stamina = { 3, 6, 10, 14 };
            return new StonePowers(
                LightCap: At(vessel, 3, (1, 5), (3, 7), (7, 12), (11, 20), (14, int.MaxValue)),
                Keeps: At(vessel, 0, (5, 1), (9, 2)),
                WinLight: At(vessel, 1, (13, 2)),
                TechniqueSlots: At(vessel, FirstTechniqueSlots, (2, 7), (4, 8), (6, 9), (8, 10), (10, 11), (12, 12)),
                Sight: At(bright, 0, (1, 1), (4, 2), (7, 3), (11, int.MaxValue)),
                DeadEnds: bright >= 2, Steady: bright >= 3, Lasts: At(bright, 1, (5, 2)), Straight: bright >= 6, BossWay: bright >= 8,
                MaxHp: 5 * (vital - stamina.Count(s => vital >= s)), MaxStamina: stamina.Count(s => vital >= s),
                StartGuard: At(spirit, 0, (1, 5), (4, 10), (11, 15)),
                WinHeal: At(spirit, 0, (2, 2), (5, 4), (8, 6)),
                FirstBlow: At(spirit, 0, (3, 5), (7, 10)),
                StartStamina: At(spirit, 0, (6, 1), (10, 2), (12, 3)));
        }

        private static int At(int lit, int none, params (int From, int Value)[] steps)
        {
            foreach (var (from, value) in steps) if (lit >= from) none = value;
            return none;
        }
    }

    /// <summary>A 火種 that was used: put into the stone, or exchanged for <paramref name="Gift"/>.</summary>
    public sealed record PlacedEmber(string BossId, EmberGift? Gift = null);

    /// <summary>
    /// What the explorer's 灰の夢 holds: the lantern's 灯, the marks lit on the stone and the 火種 put into it
    /// (CAMP_FACILITIES_DESIGN.md §7, dungeon_exploration_v4.md §3.6). All of it stays through a fall.
    /// </summary>
    public sealed class DreamRecord
    {
        public DreamRecord(int light = 0, int poured = 0, IEnumerable<int>? lit = null, IEnumerable<PlacedEmber>? embers = null, int reads = 0, int stocked = 0, string? foe = null, IEnumerable<string>? pack = null, IEnumerable<string>? again = null)
        {
            Light = Inheritance.RequireInt(light, "light", 0);
            Poured = Inheritance.RequireInt(poured, "poured light", 0);
            Lit = Frozen.List(lit ?? new int[LanternStone.Columns]);
            if (Lit.Count != LanternStone.Columns || Lit.Any(n => n < 0 || n > LanternStone.Depth)) throw new InheritanceRuleException("the stone has no such marks");
            Embers = Frozen.List(embers ?? Array.Empty<PlacedEmber>());
            Again = Frozen.List(again ?? Array.Empty<string>());
            if (Embers.Any(e => string.IsNullOrEmpty(e.BossId)) || Again.Any(string.IsNullOrEmpty)) throw new InheritanceRuleException("a 火種 needs its boss");
            List<EmberGift> gifts = Embers.Where(e => e.Gift != null).Select(e => e.Gift!.Value).ToList();
            if (gifts.Distinct().Count() != gifts.Count) throw new InheritanceRuleException("each item is taken once");
            if (InStone > LanternStone.EmbersToOpen) throw new InheritanceRuleException("the stone takes no more 火種");
            Reads = Inheritance.RequireInt(reads, "reads", 0);
            Stocked = Inheritance.RequireInt(stocked, "stocked", 0);
            Foe = foe;
            Pack = Frozen.List(pack ?? Array.Empty<string>());
            Powers = LanternStone.Powers(Lit);
        }

        public static DreamRecord Empty { get; } = new DreamRecord();

        /// <summary>灯 in the lantern.</summary>
        public int Light { get; }

        /// <summary>灯 moved into the stone and not spent on a mark yet. It has no cap.</summary>
        public int Poured { get; }

        /// <summary>How many marks of each column are lit, from its foot.</summary>
        public IReadOnlyList<int> Lit { get; }

        /// <summary>The 火種 used so far, in order.</summary>
        public IReadOnlyList<PlacedEmber> Embers { get; }

        /// <summary>The bosses beaten once more that left a 火種 over the one their first defeat left (BossProofs), used or not.</summary>
        public IReadOnlyList<string> Again { get; }

        /// <summary>All there is to use 火種 for: the stone's bands and one of each item. Nothing leaves more than that (Koudai-san, 2027-01-02).</summary>
        public static readonly int EmberUses = LanternStone.EmbersToOpen + Enum.GetValues(typeof(EmberGift)).Length;

        private int InStone => Embers.Count(e => e.Gift == null);

        /// <summary>The moves read at this layer's 旅の拠点 (§7.9).</summary>
        public int Reads { get; }

        /// <summary>The supplies taken from this layer's 石段の踊り場.</summary>
        public int Stocked { get; }

        /// <summary>The enemy fought last, whose shade stands in the mist; null before any fight.</summary>
        public string? Foe { get; }

        /// <summary>The tools and consumables chosen last at 最初の拠点, by id: a run sets out with them until others are chosen.</summary>
        public IReadOnlyList<string> Pack { get; }

        public StonePowers Powers { get; }

        internal bool IsEmpty => Light == 0 && Poured == 0 && Lit.All(n => n == 0) && Embers.Count == 0 && Foe == null && Pack.Count == 0 && Again.Count == 0;

        public int OpenBands => LanternStone.OpenBands(InStone);

        /// <summary>Whether a 火種 can still be put into the stone.</summary>
        public bool StoneTakesEmber => InStone < LanternStone.EmbersToOpen;

        /// <summary>How many bands one more 火種 in the stone leaves open.</summary>
        public int BandsWithOneMore => LanternStone.OpenBands(InStone + 1);

        public bool Has(EmberGift gift) => Embers.Any(e => e.Gift == gift);

        // The numbers of CAMP_FACILITIES_DESIGN.md §7.2 and §7.9 are Claude's proposal.
        public const int UsualRestPercent = 30, SwordsPerRest = 1, SuppliesPerCamp = 1, ReadsPerCamp = 1;

        public int RestPercent => Has(EmberGift.Fire) ? 100 : UsualRestPercent;

        /// <summary>灯 won: what the lantern has no room for is lost.</summary>
        public DreamRecord Gain(int light) => With(light: Math.Max(Light, (int)Math.Min((long)Powers.LightCap, (long)Light + light)));

        public DreamRecord SpendLight() => Light > 0 ? With(light: Light - 1) : throw new InheritanceRuleException("the lantern is empty");

        /// <summary>All the lantern's 灯 moves into the stone.</summary>
        public DreamRecord Pour() => With(light: 0, poured: Poured + Light);

        public MarkRefusal WhyNot(StoneColumn column, int shards)
        {
            int next = Lit[(int)column];
            if (next >= LanternStone.Depth) return MarkRefusal.AllLit;
            if (LanternStone.BandOf(next) >= OpenBands) return MarkRefusal.BandShut;
            var (light, cost) = LanternStone.CostOf(next);
            return Light + Poured < light ? MarkRefusal.NotEnoughLight : shards < cost ? MarkRefusal.NotEnoughShards : MarkRefusal.None;
        }

        /// <summary>The next mark of a column lit, with the 灯 in the stone spent before the lantern's. Its shards are the caller's to take.</summary>
        internal DreamRecord Kindle(StoneColumn column)
        {
            int next = Lit[(int)column], cost = LanternStone.CostOf(next).Light, fromStone = Math.Min(Poured, cost);
            return With(light: Light - (cost - fromStone), poured: Poured - fromStone, lit: Lit.Select((n, i) => i == (int)column ? n + 1 : n));
        }

        /// <summary>A 火種 put into the stone.</summary>
        public DreamRecord Place(string bossId) => With(embers: Embers.Append(new PlacedEmber(bossId)));

        /// <summary>A 火種 exchanged for an item.</summary>
        public DreamRecord Trade(string bossId, EmberGift gift) => With(embers: Embers.Append(new PlacedEmber(bossId, gift)));

        public DreamRecord BeatenAgain(string bossId) => With(again: Again.Append(bossId));

        public DreamRecord Met(string enemyId) => With(foe: enemyId);

        public DreamRecord Packed(IEnumerable<string> itemIds) => With(pack: itemIds);

        /// <summary>A way down to a new layer begins: what each 旅の拠点 allows is allowed again.</summary>
        public DreamRecord Arrived() => With(reads: 0, stocked: 0);

        public DreamRecord Read() => Reads < ReadsPerCamp ? With(reads: Reads + 1) : throw new InheritanceRuleException("nothing more can be read at this camp");

        public DreamRecord Stock() => Stocked < SuppliesPerCamp ? With(stocked: Stocked + 1) : throw new InheritanceRuleException("no more supplies at this camp");

        private DreamRecord With(int? light = null, int? poured = null, IEnumerable<int>? lit = null, IEnumerable<PlacedEmber>? embers = null, int? reads = null, int? stocked = null, string? foe = null, IEnumerable<string>? pack = null, IEnumerable<string>? again = null) =>
            new DreamRecord(light ?? Light, poured ?? Poured, lit ?? Lit, embers ?? Embers, reads ?? Reads, stocked ?? Stocked, foe ?? Foe, pack ?? Pack, again ?? Again);

        public JsonObject ToJson() => new JsonObject
        {
            ["Light"] = Light,
            ["Poured"] = Poured,
            ["Lit"] = Lit.Cast<object?>().ToList(),
            ["Embers"] = Embers.Select(e => (object?)new JsonObject { ["Boss"] = e.BossId, ["Use"] = e.Gift is EmberGift gift ? JsonName.Of(gift) : InTheStone }).ToList(),
            ["Reads"] = Reads,
            ["Stocked"] = Stocked,
            ["Foe"] = Foe,
            ["Pack"] = Pack.Cast<object?>().ToList(),
            ["Again"] = Again.Cast<object?>().ToList(),
        };

        private const string InTheStone = "Stone";

        /// <summary>
        /// A save from before the dream has none, which is an empty one. A 火種 of a save from before it was used for one thing
        /// alone has no "Use", and is in hand again, to be used anew.
        /// </summary>
        public static DreamRecord FromJson(object? json)
        {
            if (Js.IsNullish(json)) return Empty;
            return new DreamRecord(
                Js.RequireInt(Js.Get(json, "Light"), "light", 0),
                Js.RequireInt(Js.Get(json, "Poured"), "poured light", 0),
                Js.List(Js.Get(json, "Lit"), "lit marks").Select(n => Js.RequireInt(n, "lit marks", 0)),
                Js.List(Js.Get(json, "Embers"), "embers")
                    .Where(e => Js.Get(e, "Use") is string use && (use == InTheStone || Enum.TryParse(use, out EmberGift _)))
                    .Select(e => new PlacedEmber(
                        Js.Get(e, "Boss") as string ?? throw new InheritanceRuleException("bad save: an ember"),
                        Enum.TryParse(Js.Get(e, "Use") as string, out EmberGift gift) ? gift : (EmberGift?)null)),
                Js.RequireInt(Js.Get(json, "Reads"), "reads", 0),
                Js.RequireInt(Js.Get(json, "Stocked"), "stocked", 0), Js.Get(json, "Foe") as string,
                Js.IsNullish(Js.Get(json, "Pack")) ? null : Js.List(Js.Get(json, "Pack"), "pack").Select(id => id as string ?? throw new InheritanceRuleException("bad save: the pack")),
                Js.IsNullish(Js.Get(json, "Again")) ? null : Js.List(Js.Get(json, "Again"), "again").Select(id => id as string ?? throw new InheritanceRuleException("bad save: a 火種")));
        }
    }
}
