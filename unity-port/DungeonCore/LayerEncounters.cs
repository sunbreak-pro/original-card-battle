using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace DungeonCore
{
    /// <summary>
    /// One battle: the enemies fought at once, in phase order. One id for a single enemy, two for
    /// roster §9's pair (錆槍 in front, 灰弩 one cell behind).
    /// </summary>
    public sealed record Fight
    {
        public Fight(IReadOnlyList<string> enemyIds, int hpPercent = 100)
        {
            if (hpPercent < 1 || hpPercent > 100) throw new ArgumentOutOfRangeException(nameof(hpPercent), hpPercent, "1..100");
            HpPercent = hpPercent;
            if (enemyIds == null) throw new ArgumentNullException(nameof(enemyIds));
            if (enemyIds.Count == 0) throw new ArgumentException("a fight needs at least one enemy", nameof(enemyIds));
            if (enemyIds.Any(string.IsNullOrEmpty)) throw new ArgumentException("an enemy id is empty", nameof(enemyIds));
            EnemyIds = new ReadOnlyCollection<string>(enemyIds.ToArray());
        }

        /// <summary>Enemy ids as BattleCore.Enemies knows them, in phase order.</summary>
        public IReadOnlyList<string> EnemyIds { get; }

        /// <summary>The share of its max HP each enemy comes with: enemies side by side are lighter than one alone (§2.2).</summary>
        public int HpPercent { get; }

        /// <summary>"polearm_warped+crossbow_hunter" — the same joiner as BattleCore's -chain switch.</summary>
        public override string ToString() => string.Join("+", EnemyIds);

        /// <summary>
        /// Value equality over the ids, in order. The compiler's record equality would compare the
        /// list by reference, so two fights with the same enemies would not be equal.
        /// </summary>
        public bool Equals(Fight? other) =>
            other is not null && HpPercent == other.HpPercent && EnemyIds.SequenceEqual(other.EnemyIds, StringComparer.Ordinal);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (string id in EnemyIds) hash.Add(id, StringComparer.Ordinal);
            hash.Add(HpPercent);
            return hash.ToHashCode();
        }
    }

    /// <summary>
    /// What one combat node holds. Every node of the tables is one fight; a list stays because the battle hand-over can carry
    /// several fought back to back, which the lair no longer uses.
    /// </summary>
    public sealed record Encounter
    {
        public Encounter(IReadOnlyList<Fight> fights, bool isStandIn)
        {
            if (fights == null) throw new ArgumentNullException(nameof(fights));
            if (fights.Count == 0) throw new ArgumentException("an encounter needs at least one fight", nameof(fights));
            if (fights.Any(f => f == null)) throw new ArgumentException("a fight is null", nameof(fights));
            Fights = new ReadOnlyCollection<Fight>(fights.ToArray());
            IsStandIn = isStandIn;
        }

        /// <summary>The fights in the order they are fought.</summary>
        public IReadOnlyList<Fight> Fights { get; }

        /// <summary>
        /// True when the enemy in this slot is not the one roster §9 puts in that column on this
        /// layer, and the table borrows it from the same layer instead
        /// (encounters_and_rewards_v4.md §2.2). That covers an empty §9 slot filled from another
        /// column, and a §9 elite moved up to an empty boss slot (門竜 on layer 4, 不退 on layer 5).
        /// Cards replaces these once §9 fills the slot.
        /// </summary>
        public bool IsStandIn { get; }

        /// <summary>Every enemy id of every fight, in order.</summary>
        public IEnumerable<string> EnemyIds => Fights.SelectMany(f => f.EnemyIds);

        /// <summary>"polearm_warped,shadow_hound" — fights joined the way the -chain switch joins them.</summary>
        public override string ToString() => string.Join(",", Fights);

        /// <summary>Value equality over the fights, in order, and the stand-in flag.</summary>
        public bool Equals(Encounter? other) =>
            other is not null && IsStandIn == other.IsStandIn && Fights.SequenceEqual(other.Fights);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (var fight in Fights) hash.Add(fight);
            hash.Add(IsStandIn);
            return hash.ToHashCode();
        }
    }

    /// <summary>One layer's pools. Each is drawn from uniformly, but the normal fights of a wood by <see cref="WildRules.FightWeight"/>.</summary>
    public sealed class LayerEncounterTable
    {
        public LayerEncounterTable(int layer, IReadOnlyList<Encounter> normal, IReadOnlyList<Encounter> elite, IReadOnlyList<Encounter> boss, IReadOnlyList<Encounter>? weak = null, IReadOnlyList<Encounter>? strong = null)
        {
            if (layer < 1 || layer > Lair.LayerCount) throw new ArgumentOutOfRangeException(nameof(layer));
            Layer = layer;
            Normal = Freeze(normal, nameof(normal));
            Elite = Freeze(elite, nameof(elite));
            Boss = Freeze(boss, nameof(boss));
            Weak = weak == null ? Normal : Freeze(weak, nameof(weak));
            Strong = strong == null ? Normal : Freeze(strong, nameof(strong));
            Groups = new ReadOnlyCollection<Encounter>(Weak.Concat(Strong).Where(e => e.EnemyIds.Count() > 1).ToArray());
        }

        public int Layer { get; }

        /// <summary>通常戦闘 with one enemy, as a run without a clock draws them (<see cref="Weak"/> and <see cref="Strong"/> are the clock's). Also what a 死亡地点の痕跡 would replace, once #106 fills it.</summary>
        public IReadOnlyList<Encounter> Normal { get; }

        /// <summary>
        /// 通常戦闘 by day until the last, singles and groups together (encounters_and_rewards_v4.md §2.1, 2027-01-02 Koudai-san).
        /// A layer whose fights are not split has <see cref="Normal"/> here and in <see cref="Strong"/>.
        /// </summary>
        public IReadOnlyList<Encounter> Weak { get; }

        /// <summary>通常戦闘 by night and on the last day (<see cref="LayerClock.MeetsStrong"/>).</summary>
        public IReadOnlyList<Encounter> Strong { get; }

        /// <summary>The fights of <see cref="Weak"/> and <see cref="Strong"/> with several enemies at once.</summary>
        public IReadOnlyList<Encounter> Groups { get; }

        /// <summary>精鋭.</summary>
        public IReadOnlyList<Encounter> Elite { get; }

        /// <summary>階層ボス.</summary>
        public IReadOnlyList<Encounter> Boss { get; }

        /// <summary>The pool a node kind draws from, or an empty list for a kind that holds no fight.</summary>
        public IReadOnlyList<Encounter> PoolFor(NodeKind kind)
        {
            if (!kind.IsCombat()) return Array.Empty<Encounter>();
            return kind switch
            {
                NodeKind.Battle => Normal,
                NodeKind.Elite => Elite,
                NodeKind.Boss => Boss,
                _ => throw new InvalidOperationException($"{kind} holds a fight but no pool is kept for it"),
            };
        }

        private static IReadOnlyList<Encounter> Freeze(IReadOnlyList<Encounter> pool, string name)
        {
            if (pool == null) throw new ArgumentNullException(name);
            if (pool.Count == 0) throw new ArgumentException("a pool needs at least one encounter", name);
            return new ReadOnlyCollection<Encounter>(pool.ToArray());
        }
    }

    /// <summary>
    /// Who is fought on each combat node of each layer
    /// (`.claude/docs/danjeon_document/encounters_and_rewards_v4.md` §2, Issue #102).
    ///
    /// The enemies and the layers they may appear on come from `enemy_document/enemy_roster_v4.md`
    /// §9 (cards lane). This table never moves an enemy to a layer §9 does not put it on; where §9
    /// leaves an elite or boss slot empty, the slot borrows an enemy from the same layer and is
    /// flagged <see cref="Encounter.IsStandIn"/>. On layers 4 and 5 that borrowing moves a §9 elite
    /// into the boss slot. Layer 1's boss is §17's (the seven-layer line made first). Enemy ids are plain strings that match BattleCore.Enemies (roster §1.8)
    /// — DungeonCore does not reference BattleCore (#97).
    ///
    /// The exploration screen draws a combat node's encounter from here as the node is reached
    /// (Exploration.ExplorationSession.PendingEncounter), and #99 hands it to the battle.
    /// </summary>
    public static class LayerEncounters
    {
        // roster §2: normals.
        private const string PolearmWarped = "polearm_warped";        // 錆槍の竜兵, layers 1〜2
        private const string ShadowHound = "shadow_hound";            // 瘴牙の走竜, layers 1〜2
        private const string RustedRevenant = "rusted_revenant";      // 瘴甲の竜兵, layers 2〜4
        private const string CrossbowHunter = "crossbow_hunter";      // 灰弩の竜兵, layers 1〜3
        private const string MistArcher = "mist_archer";              // 燐弓の竜兵, layers 4〜6
        private const string TwinBladeWarped = "twin_blade_warped";   // 燐刃の竜兵, layers 4〜7
        private const string PolearmCrystal = "polearm_crystal";      // 晶槍の竜兵, layers 3〜4
        private const string SproutStag = "sprout_stag";              // 瘴角の芽鹿, layer 1 (§9 puts it on 2 as well)
        private const string SnareBloom = "snare_bloom";              // 捕り花, layer 1
        private const string GreatMoth = "great_moth";                // 大きな蛾, layer 1
        private const string TwigImp = "twig_imp";                    // 枝の小鬼, layer 1, never alone
        private const string ForestPelter = "forest_pelter";          // はじけ種, layer 1, never alone
        private const string ForestPiper = "forest_piper";            // 柳の巫, layer 1, never alone
        private const string MushroomFolk = "mushroom_folk";          // 茸の小人, layer 1
        private const string ForestSlime = "forest_slime";            // 森のスライム, layer 1

        // roster §3: elites.
        private const string ArmoredWarden = "armored_warden";        // 鉄壁の門竜, layers 4〜5
        private const string PackAlpha = "pack_alpha";                // 統牙の長竜, layers 5〜7
        private const string PolearmUnyielding = "polearm_unyielding"; // 不退の槍竜, layers 5〜6

        // roster §4〜§6 and §17: bosses.
        private const string VineCrownStag = "vine_crown_stag";       // 蔓冠の大鹿, layer 1
        private const string MiasmaPriest = "miasma_priest";          // 大黒蛇 セルク, layer 3
        private const string AbyssAngler = "abyss_angler";            // 獄竜 ガルド, layer 6
        private const string DistortionRoot = "distortion_root";      // 歪みの根, layer 7

        /// <summary>
        /// §2.2: the HP of each enemy side by side, in percent: several strike each turn. GroupHpPercent is a normal group's that
        /// holds an enemy that also comes alone, EliteGroupHpPercent that of an elite made of two normals (layer 4).
        /// </summary>
        public const int GroupHpPercent = 70, EliteGroupHpPercent = 50;

        // roster §18: layer 2's own.
        private const string RustBladeWraith = "rust_blade_wraith";   // 錆剣の霊兵
        private const string CenserSmoke = "censer_smoke";            // 香炉の煙
        private const string JarLurker = "jar_lurker";                // 壺の小竜
        private const string StonePalm = "stone_palm";                // 石の手
        private const string PrayerFlame = "prayer_flame";            // 人魂, never alone
        private const string ShadeChild = "shade_child";              // 子どもの影, never alone
        private const string RiteKeeper = "rite_keeper";              // 祀りの大霊, the boss

        private static readonly IReadOnlyList<LayerEncounterTable> Tables = Array.AsReadOnly(BuildTables());

        /// <summary>The seven tables, layer 1 first. Read-only: callers cannot swap a layer out.</summary>
        public static IReadOnlyList<LayerEncounterTable> All => Tables;

        /// <summary>
        /// Layer 2 with the enemies made for it (encounters_and_rewards_v4.md §2.1). It takes the place of <see cref="Of"/>(2) once they have
        /// their art; until then only CommandCore.Sim fights it. No more than half of a pool refuses a push (ghosts and size 2).
        /// </summary>
        public static LayerEncounterTable SecondToCome { get; } = new LayerEncounterTable(2,
            Singles(RustBladeWraith, CenserSmoke, JarLurker, StonePalm, RustedRevenant, CrossbowHunter, PolearmWarped),
            new[]
            {
                Helped(PrayerFlame, StonePalm), Helped(ShadeChild, StonePalm), Helped(PrayerFlame, CrossbowHunter), Helped(ShadeChild, RustedRevenant),
            },
            new[] { Single(RiteKeeper, standIn: false) },
            weak: Singles(RustBladeWraith, CenserSmoke, JarLurker).Concat(new[]
            {
                Group(100, ShadeChild, ShadeChild), Group(GroupHpPercent, ShadeChild, CenserSmoke), Group(GroupHpPercent, PrayerFlame, JarLurker),
            }).ToArray(),
            strong: Singles(StonePalm, RustedRevenant, CrossbowHunter, PolearmWarped).Concat(new[]
            {
                Group(GroupHpPercent, ShadeChild, ShadeChild, RustBladeWraith), Group(100, ShadeChild, PrayerFlame, ShadeChild),
                Group(GroupHpPercent, PrayerFlame, RustBladeWraith), Group(GroupHpPercent, ShadeChild, JarLurker),
            }).ToArray());

        public static LayerEncounterTable Of(int layer)
        {
            if (layer < 1 || layer > Lair.LayerCount)
                throw new ArgumentOutOfRangeException(nameof(layer), layer, $"the lair has {Lair.LayerCount} layers");
            return Tables[layer - 1];
        }

        /// <summary>
        /// The encounter behind a node of this kind on this layer, drawn uniformly from its pool
        /// with one rng draw. Null for kinds that hold no fight: rest, survey, event and carving.
        /// A trace is null as well until #106 decides what it holds.
        /// </summary>
        public static Encounter? Pick(NodeKind kind, int layer, IRng rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var pool = Of(layer).PoolFor(kind);
            if (pool.Count == 0) return null;
            return pool[rng.NextInt(0, pool.Count)];
        }

        /// <summary>The fight at a layer's entry where the time counts: one enemy of the weak pool, as the day is the first.</summary>
        public static Encounter PickEntry(int layer, IRng rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var pool = Of(layer).Weak.Where(e => e.EnemyIds.Count() == 1).ToList();
            return pool[rng.NextInt(0, pool.Count)];
        }

        private static LayerEncounterTable[] BuildTables() => new[]
        {
            // Layer 1. 錆槍, 走竜, 捕り花 and 灰弩 cost the most HP alone, so they are the strong pool's, and have others beside them
            // only as an elite (こうだいさん, 2027-01-02). No fight holds two of the enemies that come alone (2026-12-30), and §9
            // having no elite here, the elite is one at full HP with help.
            // 灰弩 is in the strong pool only: the normals are what a run without a clock draws, and its saves replay that draw.
            // The boss is §17's, which wins over §9's boss column until the three domains are made.
            new LayerEncounterTable(1,
                Singles(PolearmWarped, ShadowHound, SproutStag, MushroomFolk, ForestSlime, SnareBloom, GreatMoth),
                new[]
                {
                    Helped(PolearmWarped, ForestPiper), Helped(TwigImp, ForestSlime), Helped(ShadowHound, ForestPiper),
                    Helped(TwigImp, TwigImp, MushroomFolk), Helped(SnareBloom, ForestPiper), Helped(TwigImp, TwigImp, GreatMoth),
                    Helped(TwigImp, CrossbowHunter),
                },
                new[] { Single(VineCrownStag, standIn: false) },
                weak: Singles(SproutStag, MushroomFolk, ForestSlime, GreatMoth).Concat(new[]
                {
                    Group(100, TwigImp, TwigImp), Group(100, TwigImp, ForestPelter), Group(100, TwigImp, ForestPiper),
                }).ToArray(),
                strong: Singles(PolearmWarped, ShadowHound, SnareBloom, CrossbowHunter).Concat(new[]
                {
                    Group(100, TwigImp, TwigImp, TwigImp), Group(100, TwigImp, TwigImp, ForestPiper), Group(100, TwigImp, ForestPelter, ForestPiper),
                    Group(GroupHpPercent, TwigImp, MushroomFolk), Group(GroupHpPercent, TwigImp, GreatMoth),
                    Group(GroupHpPercent, TwigImp, SproutStag), Group(GroupHpPercent, ForestSlime, ForestPelter),
                }).ToArray()),

            // Layer 2. The pair fills the elite slot: 141 HP over two cells, needing 7 cells — the
            // elite field of the layer. The boss is the sturdiest normal (瘴甲 87 HP).
            new LayerEncounterTable(2,
                Singles(PolearmWarped, ShadowHound, RustedRevenant, CrossbowHunter),
                new[] { Pair(standIn: true, PolearmWarped, CrossbowHunter) },
                new[] { Single(RustedRevenant, standIn: true) }),

            // Layer 3. The pair again in the elite slot; セルク is the real boss.
            new LayerEncounterTable(3,
                Singles(RustedRevenant, CrossbowHunter, PolearmCrystal),
                new[] { Pair(standIn: true, PolearmWarped, CrossbowHunter) },
                new[] { Single(MiasmaPriest, standIn: false) }),

            // Layer 4. §9's only elite (門竜) takes the boss slot, so the elite slot becomes two
            // different normals side by side. Every ordered pair is listed, so which one stands in
            // front is as random as which two are drawn.
            new LayerEncounterTable(4,
                Singles(RustedRevenant, MistArcher, TwinBladeWarped, PolearmCrystal),
                DistinctPairs(RustedRevenant, MistArcher, TwinBladeWarped, PolearmCrystal),
                new[] { Single(ArmoredWarden, standIn: true) }),

            // Layer 5. §9 lists three elites. 不退 — where the three spear dragoons end up — is the
            // boss, so a node's draw never depends on another node's.
            new LayerEncounterTable(5,
                Singles(MistArcher, TwinBladeWarped),
                new[] { Single(ArmoredWarden, standIn: false), Single(PackAlpha, standIn: false) },
                new[] { Single(PolearmUnyielding, standIn: true) }),

            new LayerEncounterTable(6,
                Singles(MistArcher, TwinBladeWarped),
                new[] { Single(PackAlpha, standIn: false), Single(PolearmUnyielding, standIn: false) },
                new[] { Single(AbyssAngler, standIn: false) }),

            new LayerEncounterTable(7,
                Singles(TwinBladeWarped),
                new[] { Single(PackAlpha, standIn: false) },
                new[] { Single(DistortionRoot, standIn: false) }),
        };

        private static Encounter Single(string id, bool standIn) =>
            new Encounter(new[] { new Fight(new[] { id }) }, standIn);

        /// <summary>Normal fights: never stand-ins, since §9 lists every normal per layer.</summary>
        private static Encounter[] Singles(params string[] ids) =>
            ids.Select(id => Single(id, standIn: false)).ToArray();

        /// <summary>Two enemies on the field at once.</summary>
        private static Encounter Pair(bool standIn, string front, string back) =>
            new Encounter(new[] { new Fight(new[] { front, back }) }, standIn);

        /// <summary>A normal fight of several at once, front first, each at <paramref name="hpPercent"/> of its HP.</summary>
        private static Encounter Group(int hpPercent, params string[] ids) => new Encounter(new[] { new Fight(ids, hpPercent) }, isStandIn: false);

        /// <summary>Layer 1's elite: one strong enemy and the lesser ones beside it, front first, all at full HP.</summary>
        private static Encounter Helped(params string[] ids) => new Encounter(new[] { new Fight(ids) }, isStandIn: true);

        /// <summary>Two enemies at once, front first, each at <paramref name="hpPercent"/> of its HP.</summary>
        private static Encounter[] Pairs(bool standIn, int hpPercent, params (string Front, string Back)[] pairs) =>
            pairs.Select(p => new Encounter(new[] { new Fight(new[] { p.Front, p.Back }, hpPercent) }, standIn)).ToArray();

        /// <summary>Every pair of two different enemies, in both orders: n × (n − 1), so one uniform draw picks the pair and the order alike.</summary>
        private static Encounter[] DistinctPairs(params string[] ids) =>
            Pairs(standIn: true, EliteGroupHpPercent, ids.SelectMany(a => ids.Where(b => b != a).Select(b => (a, b))).ToArray());
    }
}
