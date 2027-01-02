using DungeonCore;

namespace DungeonCore.Tests
{
    public class LayerEncountersTests
    {
        // enemy_roster_v4.md §2〜§6 headers: the layers each enemy is placed on.
        private static readonly Dictionary<string, (int From, int To)> RosterLayers = new()
        {
            ["polearm_warped"] = (1, 2),
            ["shadow_hound"] = (1, 2),
            ["rusted_revenant"] = (2, 4),
            ["crossbow_hunter"] = (1, 3),
            ["mist_archer"] = (4, 6),
            ["twin_blade_warped"] = (4, 7),
            ["polearm_crystal"] = (3, 4),
            ["sprout_stag"] = (1, 3),
            ["mushroom_folk"] = (1, 1),
            ["forest_slime"] = (1, 1),
            ["snare_bloom"] = (1, 1),
            ["great_moth"] = (1, 1),
            ["twig_imp"] = (1, 1),
            ["forest_pelter"] = (1, 1),
            ["forest_piper"] = (1, 1),
            ["armored_warden"] = (4, 5),
            ["pack_alpha"] = (5, 7),
            ["polearm_unyielding"] = (5, 6),
            ["vine_crown_stag"] = (1, 1),
            ["miasma_priest"] = (3, 3),
            ["abyss_angler"] = (6, 6),
            ["distortion_root"] = (7, 7),
        };

        // enemy_roster_v4.md §0 「大きさ」, as BattleCore.Enemies sets it.
        private static readonly Dictionary<string, int> Sizes = new()
        {
            ["polearm_warped"] = 1,
            ["shadow_hound"] = 1,
            ["rusted_revenant"] = 1,
            ["crossbow_hunter"] = 1,
            ["mist_archer"] = 1,
            ["twin_blade_warped"] = 1,
            ["polearm_crystal"] = 1,
            ["sprout_stag"] = 1,
            ["mushroom_folk"] = 1,
            ["forest_slime"] = 1,
            ["snare_bloom"] = 1,
            ["great_moth"] = 1,
            ["twig_imp"] = 1,
            ["forest_pelter"] = 1,
            ["forest_piper"] = 1,
            ["armored_warden"] = 2,
            ["pack_alpha"] = 1,
            ["polearm_unyielding"] = 1,
            ["vine_crown_stag"] = 2,
            ["miasma_priest"] = 2,
            ["abyss_angler"] = 2,
            ["distortion_root"] = 2,
        };

        private const string ThePair = "polearm_warped+crossbow_hunter";
        private static readonly int[] PairLayers = { 2, 3 };

        // enemy_roster_v4.md §9, one row per layer, one array per column.
        private static readonly string[][] SectionNineNormal =
        {
            new[] { "polearm_warped", "shadow_hound", "sprout_stag", "mushroom_folk", "forest_slime", "snare_bloom", "great_moth", "crossbow_hunter" },
            new[] { "polearm_warped", "shadow_hound", "rusted_revenant", "crossbow_hunter" },
            new[] { "rusted_revenant", "crossbow_hunter", "polearm_crystal" },
            new[] { "rusted_revenant", "mist_archer", "twin_blade_warped", "polearm_crystal" },
            new[] { "mist_archer", "twin_blade_warped" },
            new[] { "mist_archer", "twin_blade_warped" },
            new[] { "twin_blade_warped" },
        };

        private static readonly string[][] SectionNinePair =
        {
            new[]
            {
                "polearm_warped+forest_piper", "twig_imp+forest_slime", "shadow_hound+forest_piper",
                "twig_imp+twig_imp+mushroom_folk", "snare_bloom+forest_piper", "twig_imp+twig_imp+great_moth",
                "twig_imp+twig_imp+twig_imp", "twig_imp+forest_pelter+forest_pelter", "twig_imp+twig_imp+forest_piper",
                "twig_imp+forest_pelter+forest_piper", "polearm_warped+forest_pelter", "shadow_hound+forest_pelter",
                "forest_slime+forest_pelter", "twig_imp+sprout_stag",
                "twig_imp+mushroom_folk", "snare_bloom+forest_pelter", "twig_imp+great_moth",
                "twig_imp+twig_imp+polearm_warped", "twig_imp+crossbow_hunter",
            },
            new[] { ThePair },
            new[] { ThePair },
            (from a in SectionNineNormal[3] from b in SectionNineNormal[3] where a != b select a + "+" + b).ToArray(),
            Array.Empty<string>(),
            Array.Empty<string>(),
            Array.Empty<string>(),
        };

        private static readonly string[][] SectionNineElite =
        {
            Array.Empty<string>(),
            Array.Empty<string>(),
            Array.Empty<string>(),
            new[] { "armored_warden" },
            new[] { "armored_warden", "pack_alpha", "polearm_unyielding" },
            new[] { "pack_alpha", "polearm_unyielding" },
            new[] { "pack_alpha" },
        };

        // Layer 1's is roster §17's, which stands over §9 until the three regions are added.
        private static readonly string[][] SectionNineBoss =
        {
            new[] { "vine_crown_stag" },
            Array.Empty<string>(),
            new[] { "miasma_priest" },
            Array.Empty<string>(),
            Array.Empty<string>(),
            new[] { "abyss_angler" },
            new[] { "distortion_root" },
        };

        // seven_layers_v4.md §2.4: field cells per node kind.
        private static readonly int[] NormalCells = { 6, 6, 6, 7, 7, 7, 8 };
        private const int BossCells = 8;

        // BattleCore Constants.PlayerStartCell (2) + Constants.StartGap (3), as ChainBattle.FieldCells adds them.
        private const int CellsBeforeTheEnemies = 5;

        private static readonly NodeKind[] CombatKinds = { NodeKind.Battle, NodeKind.Elite, NodeKind.Boss };

        [Test]
        public void ThereIsOneTablePerLayer()
        {
            Assert.That(LayerEncounters.All.Count, Is.EqualTo(Lair.LayerCount));
            for (int layer = 1; layer <= Lair.LayerCount; layer++)
            {
                Assert.That(LayerEncounters.Of(layer).Layer, Is.EqualTo(layer));
            }
        }

        [Test]
        public void AskingForALayerOutsideTheLairThrows()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LayerEncounters.Of(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => LayerEncounters.Of(8));
            Assert.Throws<ArgumentOutOfRangeException>(() => LayerEncounters.Pick(NodeKind.Battle, 0, new SeededRng(1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => LayerEncounters.Pick(NodeKind.Battle, 8, new SeededRng(1)));
        }

        [Test]
        public void TheSecondLayerToCome_MatchesTheDesignDoc_AndIsNotDrawnYet()
        {
            // encounters_and_rewards_v4.md §2.1 「二層の新しい表」.
            var table = LayerEncounters.SecondToCome;
            Assert.That(Render(table.Weak), Is.EqualTo("rust_blade_wraith | censer_smoke | jar_lurker | shade_child+shade_child | shade_child+censer_smoke | prayer_flame+jar_lurker"));
            Assert.That(Render(table.Strong), Is.EqualTo("stone_palm | rusted_revenant | crossbow_hunter | polearm_warped | shade_child+shade_child+rust_blade_wraith | shade_child+prayer_flame+shade_child | prayer_flame+rust_blade_wraith | shade_child+jar_lurker"));
            Assert.That(Render(table.Elite), Is.EqualTo("prayer_flame+stone_palm | shade_child+stone_palm | prayer_flame+crossbow_hunter | shade_child+rusted_revenant"));
            Assert.That(Render(table.Boss), Is.EqualTo("rite_keeper"));
            Assert.That(LayerEncounters.Of(2), Is.Not.SameAs(table));

            // No more than half of a pool may refuse a push altogether: ghosts, and 石の手 of size 2.
            var unmoved = new HashSet<string> { "rust_blade_wraith", "prayer_flame", "shade_child", "stone_palm" };
            foreach (var pool in new[] { table.Weak, table.Strong })
                Assert.That(pool.Count(e => e.EnemyIds.All(unmoved.Contains)) * 2, Is.LessThanOrEqualTo(pool.Count));
        }

        [Test]
        public void TheTableMatchesTheDesignDoc()
        {
            // encounters_and_rewards_v4.md §2.1. "+" = on the field together.
            var expected = new[]
            {
                ("polearm_warped | shadow_hound | sprout_stag | mushroom_folk | forest_slime | snare_bloom | great_moth", "polearm_warped+forest_piper | twig_imp+forest_slime | shadow_hound+forest_piper | twig_imp+twig_imp+mushroom_folk | snare_bloom+forest_piper | twig_imp+twig_imp+great_moth | twig_imp+crossbow_hunter", "vine_crown_stag"),
                ("polearm_warped | shadow_hound | rusted_revenant | crossbow_hunter", ThePair, "rusted_revenant"),
                ("rusted_revenant | crossbow_hunter | polearm_crystal", ThePair, "miasma_priest"),
                (
                    "rusted_revenant | mist_archer | twin_blade_warped | polearm_crystal",
                    "rusted_revenant+mist_archer | rusted_revenant+twin_blade_warped | rusted_revenant+polearm_crystal | " +
                    "mist_archer+rusted_revenant | mist_archer+twin_blade_warped | mist_archer+polearm_crystal | " +
                    "twin_blade_warped+rusted_revenant | twin_blade_warped+mist_archer | twin_blade_warped+polearm_crystal | " +
                    "polearm_crystal+rusted_revenant | polearm_crystal+mist_archer | polearm_crystal+twin_blade_warped",
                    "armored_warden"
                ),
                ("mist_archer | twin_blade_warped", "armored_warden | pack_alpha", "polearm_unyielding"),
                ("mist_archer | twin_blade_warped", "pack_alpha | polearm_unyielding", "abyss_angler"),
                ("twin_blade_warped", "pack_alpha", "distortion_root"),
            };

            for (int layer = 1; layer <= Lair.LayerCount; layer++)
            {
                var table = LayerEncounters.Of(layer);
                var (normal, elite, boss) = expected[layer - 1];
                Assert.That(Render(table.Normal), Is.EqualTo(normal), $"layer {layer} normal");
                Assert.That(Render(table.Elite), Is.EqualTo(elite), $"layer {layer} elite");
                Assert.That(Render(table.Boss), Is.EqualTo(boss), $"layer {layer} boss");
            }
        }

        [Test]
        public void EveryCombatPoolHoldsSomething()
        {
            foreach (var table in LayerEncounters.All)
            {
                foreach (var kind in CombatKinds)
                {
                    Assert.That(table.PoolFor(kind), Is.Not.Empty, $"layer {table.Layer} {kind}");
                }
            }
        }

        [Test]
        public void NormalFightsAreNeverStandIns()
        {
            // §9 lists the normals of every layer, so nothing in the normal pools is borrowed.
            foreach (var table in LayerEncounters.All)
            {
                Assert.That(table.Normal.All(e => !e.IsStandIn), Is.True, $"layer {table.Layer}");
                Assert.That(table.Normal.All(e => e.Fights.Count == 1 && e.Fights[0].EnemyIds.Count == 1), Is.True,
                    $"layer {table.Layer}: a normal node is one enemy");
            }
        }

        [Test]
        public void BossesAreRealOnlyOnLayersOneThreeSixAndSeven()
        {
            // §9 places a boss on layers 3, 6 and 7 and §17 one on layer 1; the rest borrow one (§2.2).
            var realBossLayers = new[] { 1, 3, 6, 7 };
            foreach (var table in LayerEncounters.All)
            {
                bool real = realBossLayers.Contains(table.Layer);
                Assert.That(table.Boss.All(e => e.IsStandIn == !real), Is.True, $"layer {table.Layer}");
            }
        }

        [Test]
        public void ElitesAreRealOnlyOnLayersFiveToSeven()
        {
            // Layers 1〜3 have no §9 elite; layer 4's only one (門竜) is moved up to the empty boss
            // slot, so its elite slot is a stand-in too.
            foreach (var table in LayerEncounters.All)
            {
                bool real = table.Layer >= 5;
                Assert.That(table.Elite.All(e => e.IsStandIn == !real), Is.True, $"layer {table.Layer}");
            }
        }

        [Test]
        public void EveryNode_IsOneFight_AndLayersOneToFour_FaceSeveralEnemiesInTheEliteSlot()
        {
            // §2.2: no node fights twice in a row (こうだいさん, 2026-12-30).
            foreach (var table in LayerEncounters.All)
            {
                Assert.That(CombatKinds.SelectMany(table.PoolFor).Concat(table.Groups).All(e => e.Fights.Count == 1), Is.True, $"layer {table.Layer}");
                Assert.That(table.Elite.All(e => table.Layer == 1 ? e.EnemyIds.Count() is 2 or 3 : e.EnemyIds.Count() == (table.Layer <= 4 ? 2 : 1)), Is.True, $"layer {table.Layer} elite");
            }
            foreach (int layer in PairLayers)
            {
                Assert.That(LayerEncounters.Of(layer).Elite.Select(e => e.ToString()), Is.EqualTo(new[] { ThePair }), $"layer {layer}");
            }
        }

        [Test]
        public void TheGroupsOfLayerOne_AreLighter_AndFitTheirLine()
        {
            Assert.That(LayerEncounters.All.Where(t => t.Groups.Count > 0).Select(t => t.Layer), Is.EqualTo(new[] { 1 }));
            var table = LayerEncounters.Of(1);
            Assert.That(table.Groups.Select(e => $"{e}@{e.Fights[0].HpPercent}"), Is.EqualTo(new[]
            {
                "twig_imp+twig_imp@100", "twig_imp+forest_pelter@100", "twig_imp+forest_piper@100",
                "twig_imp+twig_imp+twig_imp@100", "twig_imp+twig_imp+forest_piper@100", "twig_imp+forest_pelter+forest_piper@100",
                "twig_imp+mushroom_folk@70", "twig_imp+great_moth@70", "twig_imp+sprout_stag@70", "forest_slime+forest_pelter@70",
            }));
            Assert.That(table.Elite.Select(e => e.Fights[0].HpPercent), Is.All.EqualTo(100));
            Assert.That(table.Normal.Select(e => e.Fights[0].HpPercent), Is.All.EqualTo(100));
            foreach (var fight in table.Groups.Select(e => e.Fights[0]))
            {
                Assert.That(BattleField.CellsFor(1, NodeKind.Battle, fight.EnemyIds.Sum(id => Sizes[id])), Is.EqualTo(5 + fight.EnemyIds.Count), fight.ToString());
            }
        }

        [Test]
        public void NoFightOfLayerOne_HoldsTwoOfTheEnemiesThatComeAlone()
        {
            // §2.1 (こうだいさん, 2026-12-30): an enemy strong enough alone is never beside another such.
            var table = LayerEncounters.Of(1);
            var strong = table.Weak.Concat(table.Strong).Where(e => e.EnemyIds.Count() == 1).SelectMany(e => e.EnemyIds).ToHashSet();
            Assert.That(strong.Overlaps(new[] { "twig_imp", "forest_pelter", "forest_piper" }), Is.False, "the lesser ones never come alone");
            foreach (var encounter in table.Groups) Assert.That(encounter.EnemyIds.Count(strong.Contains), Is.LessThanOrEqualTo(1), encounter.ToString());
            foreach (var encounter in table.Elite) Assert.That(encounter.EnemyIds.Count(strong.Contains), Is.EqualTo(1), encounter.ToString());
            // 2027-01-02: the ones that cost the most HP alone have others beside them only as an elite.
            var hardest = new[] { "polearm_warped", "shadow_hound", "snare_bloom", "crossbow_hunter" };
            Assert.That(table.Groups.SelectMany(e => e.EnemyIds).Intersect(hardest), Is.Empty);
            Assert.That(table.Weak.SelectMany(e => e.EnemyIds).Intersect(hardest), Is.Empty);
            Assert.That(table.Weak.Concat(table.Strong).Where(e => e.EnemyIds.Count() == 1), Is.EquivalentTo(table.Normal.Concat(table.Strong.Where(e => e.ToString() == "crossbow_hunter"))), "灰弩 only comes where the time counts");
        }

        [Test]
        public void EveryEnemyIsOnARosterLayer()
        {
            // The table never redefines layers: each lone enemy sits inside its roster §2〜§6 range.
            // The pair's 錆槍 on layer 3 is §9's pair column; the test below checks pairs as a whole.
            foreach (var table in LayerEncounters.All)
            {
                foreach (var kind in CombatKinds)
                {
                    foreach (var fight in table.PoolFor(kind).SelectMany(e => e.Fights))
                    {
                        foreach (string id in fight.EnemyIds)
                        {
                            Assert.That(RosterLayers.ContainsKey(id), Is.True, $"unknown enemy id {id}");
                        }

                        if (fight.EnemyIds.Count > 1) continue;

                        string lone = fight.EnemyIds[0];
                        var (from, to) = RosterLayers[lone];
                        Assert.That(table.Layer, Is.InRange(from, to), $"{lone} on layer {table.Layer}");
                    }
                }
            }
        }

        [Test]
        public void EveryEnemyComesFromTheRightSectionNineColumn()
        {
            // A real entry comes from §9's column for its slot: normals from 通常, real elites from
            // 精鋭, real bosses from ボス. A stand-in may borrow from any column of its layer.
            foreach (var table in LayerEncounters.All)
            {
                int row = table.Layer - 1;
                var anyColumn = SectionNineNormal[row]
                    .Concat(SectionNinePair[row])
                    .Concat(SectionNineElite[row])
                    .Concat(SectionNineBoss[row])
                    .ToArray();

                foreach (var kind in CombatKinds)
                {
                    string[] ownColumn = kind switch
                    {
                        NodeKind.Battle => SectionNineNormal[row],
                        NodeKind.Elite => SectionNineElite[row],
                        _ => SectionNineBoss[row],
                    };

                    foreach (var encounter in table.PoolFor(kind))
                    {
                        var allowed = encounter.IsStandIn ? anyColumn : ownColumn;
                        foreach (var fight in encounter.Fights)
                        {
                            Assert.That(allowed, Does.Contain(fight.ToString()),
                                $"layer {table.Layer} {kind}: {fight} (stand-in: {encounter.IsStandIn})");
                        }
                    }
                }
            }
        }

        [Test]
        public void EveryRosterEnemyIsUsedSomewhere()
        {
            var used = LayerEncounters.All
                .SelectMany(t => CombatKinds.SelectMany(t.PoolFor).Concat(t.Groups))
                .SelectMany(e => e.EnemyIds)
                .ToHashSet();
            Assert.That(used, Is.EquivalentTo(RosterLayers.Keys));
        }

        [Test]
        public void EveryFightFitsTheFieldOfItsNode()
        {
            // seven_layers_v4.md §2.4: a fight needs 5 + the enemies' summed size cells, and the
            // node's field must never be narrower than that.
            foreach (var table in LayerEncounters.All)
            {
                foreach (var kind in CombatKinds)
                {
                    int cells = FieldCells(kind, table.Layer);
                    foreach (var fight in table.PoolFor(kind).SelectMany(e => e.Fights))
                    {
                        // Three at once widen the line (BattleField.CellsFor).
                        if (fight.EnemyIds.Count > 2) continue;
                        int needed = CellsBeforeTheEnemies + fight.EnemyIds.Sum(id => Sizes[id]);
                        Assert.That(needed, Is.LessThanOrEqualTo(cells), $"layer {table.Layer} {kind}: {fight}");
                    }
                }
            }
        }

        [Test]
        public void NodesWithoutAFightReturnNull()
        {
            var rng = new SeededRng(5);
            foreach (var kind in new[] { NodeKind.Rest, NodeKind.Survey, NodeKind.Event, NodeKind.Carving, NodeKind.Trace })
            {
                for (int layer = 1; layer <= Lair.LayerCount; layer++)
                {
                    Assert.That(LayerEncounters.Pick(kind, layer, rng), Is.Null, $"layer {layer} {kind}");
                }
            }
        }

        [Test]
        public void PickDrawsFromTheNodesPool()
        {
            var rng = new SeededRng(11);
            for (int layer = 1; layer <= Lair.LayerCount; layer++)
            {
                var table = LayerEncounters.Of(layer);
                foreach (var kind in CombatKinds)
                {
                    for (int i = 0; i < 50; i++)
                    {
                        var picked = LayerEncounters.Pick(kind, layer, rng);
                        Assert.That(picked, Is.Not.Null);
                        Assert.That(table.PoolFor(kind), Does.Contain(picked), $"layer {layer} {kind}");
                    }
                }
            }
        }

        [Test]
        public void PickReachesEveryEntryOfAPool()
        {
            // Layer 4's elite pool is the largest (twelve ordered pairs); a uniform draw should hit them all.
            var rng = new SeededRng(21);
            var pool = LayerEncounters.Of(4).Elite;
            var seen = new HashSet<Encounter>();
            for (int i = 0; i < 300; i++) seen.Add(LayerEncounters.Pick(NodeKind.Elite, 4, rng)!);
            Assert.That(seen.Count, Is.EqualTo(pool.Count));
        }

        [Test]
        public void PickCoversBothEndsOfThePool()
        {
            var pool = LayerEncounters.Of(2).Normal;
            Assert.That(LayerEncounters.Pick(NodeKind.Battle, 2, new FixedRng(0.0)), Is.SameAs(pool[0]));
            Assert.That(LayerEncounters.Pick(NodeKind.Battle, 2, new FixedRng(1.0)), Is.SameAs(pool[pool.Count - 1]));
        }

        [Test]
        public void LayerFourPairsPutEveryEnemyInFrontAndBehindEquallyOften()
        {
            // Who stands in front matters, so the pool lists both orders of every pair.
            var pairs = LayerEncounters.Of(4).Elite.Select(e => e.EnemyIds.ToList()).ToList();
            Assert.That(pairs.Count, Is.EqualTo(12));
            Assert.That(pairs.GroupBy(p => p[0]).Select(g => g.Count()), Is.All.EqualTo(3));
            Assert.That(pairs.GroupBy(p => p[1]).Select(g => g.Count()), Is.All.EqualTo(3));
            Assert.That(pairs.All(p => p[0] != p[1]), Is.True);
        }

        [Test]
        public void PickDrawsOnceForAFightAndNeverForTheRest()
        {
            // Map generation may share this rng: an extra or missing draw would shift every later one.
            for (int layer = 1; layer <= Lair.LayerCount; layer++)
            {
                foreach (var kind in CombatKinds)
                {
                    var rng = new CountingRng(new SeededRng(7));
                    LayerEncounters.Pick(kind, layer, rng);
                    Assert.That(rng.Draws, Is.EqualTo(1), $"layer {layer} {kind}");
                }

                foreach (var kind in new[] { NodeKind.Rest, NodeKind.Survey, NodeKind.Event, NodeKind.Carving, NodeKind.Trace })
                {
                    var rng = new CountingRng(new SeededRng(7));
                    LayerEncounters.Pick(kind, layer, rng);
                    Assert.That(rng.Draws, Is.EqualTo(0), $"layer {layer} {kind}");
                }
            }
        }

        [Test]
        public void EncountersCompareByValue()
        {
            var a = new Encounter(new[] { new Fight(new[] { "polearm_warped", "crossbow_hunter" }) }, isStandIn: true);
            var b = new Encounter(new[] { new Fight(new[] { "polearm_warped", "crossbow_hunter" }) }, isStandIn: true);
            var hound = new Fight(new[] { "shadow_hound" });
            var otherHound = new Fight(new[] { "shadow_hound" });
            Assert.That(hound, Is.EqualTo(otherHound));
            Assert.That(hound.GetHashCode(), Is.EqualTo(otherHound.GetHashCode()));
            Assert.That(a, Is.EqualTo(b));
            Assert.That(a == b, Is.True);
            Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));

            var reversed = new Encounter(new[] { new Fight(new[] { "crossbow_hunter", "polearm_warped" }) }, isStandIn: true);
            var real = new Encounter(new[] { new Fight(new[] { "polearm_warped", "crossbow_hunter" }) }, isStandIn: false);
            Assert.That(a, Is.Not.EqualTo(reversed));
            Assert.That(a, Is.Not.EqualTo(real));

            // The layer-3 boss drawn from the table equals one built from scratch.
            var serk = new Encounter(new[] { new Fight(new[] { "miasma_priest" }) }, isStandIn: false);
            Assert.That(LayerEncounters.Pick(NodeKind.Boss, 3, new SeededRng(1)), Is.EqualTo(serk));
        }

        [Test]
        public void TheTablesCannotBeReplacedFromOutside()
        {
            var all = (IList<LayerEncounterTable>)LayerEncounters.All;
            Assert.Throws<NotSupportedException>(() => all[0] = LayerEncounters.Of(2));
            Assert.That(LayerEncounters.All, Is.Not.InstanceOf<LayerEncounterTable[]>());
        }

        [Test]
        public void SameSeed_SamePicks()
        {
            var first = PickSequence(42UL);
            var second = PickSequence(42UL);
            Assert.That(second, Is.EqualTo(first));
        }

        [Test]
        public void DifferentSeeds_GiveDifferentPicks()
        {
            Assert.That(PickSequence(42UL), Is.Not.EqualTo(PickSequence(43UL)));
        }

        [Test]
        public void PickNeedsAnRng()
        {
            Assert.Throws<ArgumentNullException>(() => LayerEncounters.Pick(NodeKind.Battle, 1, null!));
        }

        [Test]
        public void EncountersRejectEmptyShapes()
        {
            Assert.Throws<ArgumentException>(() => new Fight(Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => new Fight(new[] { "" }));
            Assert.Throws<ArgumentException>(() => new Encounter(Array.Empty<Fight>(), isStandIn: false));
        }

        private static int FieldCells(NodeKind kind, int layer) => kind switch
        {
            NodeKind.Battle => NormalCells[layer - 1],
            NodeKind.Elite => Math.Min(NormalCells[layer - 1] + 1, BossCells),
            NodeKind.Boss => BossCells,
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        private static string Render(IReadOnlyList<Encounter> pool) => string.Join(" | ", pool.Select(e => e.ToString()));

        /// <summary>Counts how often the wrapped rng is drawn from.</summary>
        private sealed class CountingRng : IRng
        {
            private readonly IRng _inner;

            public CountingRng(IRng inner)
            {
                _inner = inner;
            }

            public int Draws { get; private set; }

            public double NextDouble()
            {
                Draws++;
                return _inner.NextDouble();
            }
        }

        /// <summary>Over 100 draws across every layer and combat kind, rendered so sequences compare by value.</summary>
        private static List<string> PickSequence(ulong seed)
        {
            var rng = new SeededRng(seed);
            var picks = new List<string>();
            for (int i = 0; i < 120; i++)
            {
                int layer = 1 + i % Lair.LayerCount;
                var kind = CombatKinds[i % CombatKinds.Length];
                picks.Add(LayerEncounters.Pick(kind, layer, rng)!.ToString());
            }
            return picks;
        }
    }
}
