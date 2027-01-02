using BattleCore;

namespace CommandCore.Tests
{
    /// <summary>What a battle of several turns, the core's own enemies and the refusals add to <see cref="JsParityTests"/>.</summary>
    public class CommandLoopTests
    {
        private static readonly string[] Nine = { "kesa", "over", "trip", "focus", "shadow", "leap", "iron", "parry", "deflect" };

        [Test]
        public void AtRest_IsWhatALookGives_WithNoConditionMet()
        {
            string[] ids = CommandCatalog.Basic.Concat(CommandCatalog.Learned).Where(c => c.Heft == 0).Select(c => c.Id).ToArray();
            var battle = Boards.Open("wait", 1, 1, ids, ranks: ids.ToDictionary(id => id, _ => 2));
            foreach (string id in ids)
            {
                CommandLook look = CommandLoop.Look(battle, id), rest = CommandLoop.AtRest(id, 2);
                if (!look.Lit) Assert.That((rest.Power, rest.Guard, rest.Focus), Is.EqualTo((look.Power, look.Guard, look.Focus)), id);
            }
        }

        [Test]
        public void StaminaOpensAtFourAndRecoversThreeUpToSix()
        {
            var rng = new SeededRng(1);
            var setup = new BattleSetup(Boards.Target("wait"), Array.Empty<CardInstance>(), FieldCells: 7);
            var battle = CommandLoop.BeginTurn(CommandLoop.Start(setup, Nine, rng).State, rng).State;
            Assert.That(battle.Core.Player.Stamina, Is.EqualTo(4));

            battle = CommandLoop.Use(battle, "focus", rng).State;
            battle = CommandLoop.Use(battle, "shadow", rng).State;
            battle = CommandLoop.BeginTurn(CommandLoop.EndTurn(battle, rng).State, rng).State;
            Assert.That(battle.Core.Player.Stamina, Is.EqualTo(5));

            battle = CommandLoop.BeginTurn(CommandLoop.EndTurn(battle, rng).State, rng).State;
            Assert.That(battle.Core.Player.Stamina, Is.EqualTo(6));
        }

        [Test]
        public void TheLimitsOfATurnAreGoneInTheNext()
        {
            var rng = new SeededRng(1);
            var battle = Boards.Open("wait", 1, 3, Nine);
            battle = CommandLoop.Use(CommandLoop.Use(battle, "shadow", rng).State, "kesa", rng).State;
            Assert.That(battle.SpentChains, Is.EqualTo(new[] { "c_shadow" }));
            Assert.That(CommandLoop.CanUse(battle, "kesa"), Is.EqualTo(CommandRefusal.JustUsed));

            battle = CommandLoop.Use(battle, "leap", rng).State;
            battle = CommandLoop.Use(battle, "shadow", rng).State;
            Assert.That(CommandLoop.Look(battle, "kesa").Chain, Is.Null, "a chain comes once a turn");

            battle = CommandLoop.BeginTurn(CommandLoop.EndTurn(battle, rng).State, rng).State;
            Assert.That(CommandLoop.CanUse(battle, "kesa"), Is.EqualTo(CommandRefusal.None));
            Assert.That(CommandLoop.Look(battle, "kesa").Chain, Is.Null, "last turn's 影踏み does not carry over");
        }

        [Test]
        public void EveryChainIsInALineageAndEveryDeckFits()
        {
            var held = LineageCatalog.All.SelectMany(l => l.Chains).ToList();
            Assert.Multiple(() =>
            {
                Assert.That(held.Distinct(), Is.EquivalentTo(ChainCatalog.All.Select(c => c.Id)));
                Assert.That(held.GroupBy(c => c).Max(g => g.Count()), Is.LessThanOrEqualTo(2));
                Assert.That(LineageCatalog.All.Select(l => l.Stance), Is.Unique);
                foreach (var lineage in LineageCatalog.All)
                {
                    var deck = LineageCatalog.DeckOf(lineage);
                    Assert.That(deck, Has.Count.EqualTo(3 * CommandRules.SlotsPerKind), lineage.Id);
                    Assert.That(CommandRules.OverfullKinds(deck), Is.Empty, lineage.Id);
                    Assert.That(lineage.First, Has.Count.EqualTo(lineage.Id == "shadow" ? 6 : 7).And.SubsetOf(lineage.Commands), lineage.Id);
                    Assert.That(lineage.Commands.Concat(LineageCatalog.Common).Count(), Is.EqualTo(lineage.Id switch { "moon" => 16, "water" => 19, "iron" => 17, _ => 16 }), lineage.Id);
                    var begun = LineageCatalog.DeckOf(lineage, Array.Empty<string>());
                    Assert.That(begun, Is.SupersetOf(lineage.First).And.SubsetOf(lineage.First.Concat(LineageCatalog.Start)), lineage.Id);
                    Assert.That(LineageCatalog.Start.All(id => LineageCatalog.IsHeld(new[] { lineage.Id }, id, Array.Empty<string>())), lineage.Id);
                }
                Assert.That(
                    LineageCatalog.All.SelectMany(l => l.Commands).Concat(LineageCatalog.Common), Is.EquivalentTo(CommandCatalog.Basic.Select(c => c.Id)),
                    "every basic technique belongs to one lineage or to all");
            });
        }

        [Test]
        public void ALineageCanSetOffAllItsChainsWithItsOwnTechniques()
        {
            foreach (var lineage in LineageCatalog.All)
            {
                var one = new[] { lineage.Id };
                var usable = lineage.Commands.Concat(LineageCatalog.Common);
                foreach (string chain in lineage.Chains.Except(LineageCatalog.Joint))
                {
                    Assert.That(ChainCatalog.Flatten(ChainCatalog.Get(chain)).Except(usable), Is.Empty, chain);
                    Assert.That(LineageCatalog.MaySetOff(one, chain), chain);
                }
            }
        }

        [Test]
        public void ChainsAndTechniquesOfAnotherLineageStayOut()
        {
            var rng = new SeededRng(1);
            var battle = Boards.Open("wait", 1, 3, new[] { "still", "thrust" });
            battle = CommandLoop.Use(battle, "still", rng).State;
            var setup = new BattleSetup(Boards.Target("wait"), Array.Empty<CardInstance>(), FieldCells: 7);
            Assert.Multiple(() =>
            {
                Assert.That(CommandLoop.Look(battle with { Lineages = new[] { "moon" } }, "thrust").Chain, Is.Null);
                Assert.That(CommandLoop.Look(battle with { Lineages = new[] { "moon", "water" } }, "thrust").Chain?.Id, Is.EqualTo("c_flash"));
                Assert.That(LineageCatalog.MaySetOff(new[] { "shadow" }, "g_fall"), Is.False, "a joint chain needs both");
                Assert.That(LineageCatalog.MaySetOff(new[] { "moon", "shadow" }, "g_fall"));
                Assert.That(() => CommandLoop.Start(setup, new[] { "kesa", "over" }, rng, lineages: new[] { "iron" }), Throws.ArgumentException);
                Assert.That(CommandLoop.Start(setup, new[] { "kesa", "pommel" }, rng, lineages: new[] { "iron" }).State.Lineages, Is.EqualTo(new[] { "iron" }));
                Assert.That(new[] { 1, 4, 5, 7 }.Select(CommandRules.LineagesAt), Is.EqualTo(new[] { 1, 1, 2, 2 }));
            });
        }

        [Test]
        public void Refuses()
        {
            var battle = Boards.Open("wait", 1, 1, Nine);
            Assert.Multiple(() =>
            {
                Assert.That(CommandLoop.CanUse(battle, "over"), Is.EqualTo(CommandRefusal.OutOfReach));
                Assert.That(CommandLoop.CanUse(battle, "sweep"), Is.EqualTo(CommandRefusal.NotCarried));
                Assert.That(CommandLoop.CanUse(battle, "focus", target: 1), Is.EqualTo(CommandRefusal.NoSuchTarget));
                Assert.That(
                    CommandLoop.CanUse(battle with { Core = battle.Core with { Player = battle.Core.Player with { Stamina = 0 } } }, "iron"),
                    Is.EqualTo(CommandRefusal.NotEnoughStamina));
                Assert.That(CommandRules.OverfullKinds(Nine.Append("rise").Append("sweep")), Is.EqualTo(new[] { CommandKind.Attack }));
            });
        }

        [TestCase(null, 10, 4, 6)]
        [TestCase(8, 10, 5, 6)]
        [TestCase(7, 10, 4, 6)]
        [TestCase(4, 10, 4, 6)]
        [TestCase(3, 10, 3, 6)]
        [TestCase(0, 10, 3, 6)]
        [TestCase(12, 12, 5, 8)]
        [TestCase(8, 8, 4, 4)]
        [TestCase(20, 20, 5, 8)]
        [TestCase(11, 11, 5, 7, 1)]
        [TestCase(14, 14, 5, 10, 4)]
        [TestCase(16, 16, 5, 10, 4)]
        [TestCase(12, 12, 5, 8, 4)]
        public void WhatTheMapLeftSetsTheFirstTurnAndTheMaximum(int? left, int mapMax, int first, int most, int grown = 0)
        {
            var rng = new SeededRng(1);
            var setup = new BattleSetup(Enemies.MushroomFolk, Array.Empty<CardInstance>(), FieldCells: 8, PlayerMaxStamina: mapMax, PlayerStartStamina: left) { GrownStamina = grown };
            var player = CommandLoop.BeginTurn(CommandLoop.Start(setup, Nine, rng).State, rng).State.Core.Player;
            Assert.That((player.Stamina, player.MaxStamina), Is.EqualTo((Math.Min(first, most), most)));
        }

        private static CommandBattle WithWords(CommandBattle battle, params (StatusKind Kind, int Stacks)[] words) =>
            battle with { Core = battle.Core with { Player = battle.Core.Player with { Statuses = StatusSet.Of(words) } } };

        [Test]
        public void AWordOnThePlayerRunsDownAsTheirTurnEndsAndNotAsItStarts()
        {
            var rng = new SeededRng(1);
            var battle = WithWords(Boards.Open("wait", 1, 1, new[] { "focus" }), (StatusKind.Bleed, 2), (StatusKind.Slow, 2), (StatusKind.Fatigue, 1));
            int hp = battle.Core.Player.Hp;

            var ended = CommandLoop.EndTurn(battle, rng).State;
            var words = ended.Core.Player.Statuses;
            Assert.That((ended.Core.Player.Hp, words.Stacks(StatusKind.Bleed), words.Stacks(StatusKind.Slow), words.Stacks(StatusKind.Fatigue)), Is.EqualTo((hp - 4, 1, 1, 0)));
            var next = CommandLoop.BeginTurn(ended, rng).State;
            Assert.That((next.Core.Player.Hp, next.Core.Player.Statuses), Is.EqualTo((hp - 4, words)));
        }

        [Test]
        public void BleedingOutEndsTheBattleBeforeTheEnemyActs()
        {
            var battle = WithWords(Boards.Open("hit", 1, 1, new[] { "focus" }), (StatusKind.Bleed, 1));
            battle = battle with { Core = battle.Core with { Player = battle.Core.Player with { Hp = 2 } } };
            var step = CommandLoop.EndTurn(battle, new SeededRng(1));
            Assert.That(step.State.Core.Result, Is.EqualTo(GameResult.Lost));
            Assert.That(step.Events.OfType<ActionExecuted>(), Is.Empty);
        }

        [Test]
        public void AnEnemyBleedsAsThePlayersTurnEndsAndLosesItsWordsAsItsOwnDoes()
        {
            var battle = Boards.Open("step", 1, 1, new[] { "focus" });
            var body = battle.Core.Enemies[0].Body;
            battle = battle with { Core = battle.Core.WithEnemy(0, body with { Statuses = StatusSet.Of((StatusKind.Bleed, 1), (StatusKind.Slow, 1), (StatusKind.MorningMist, 1)) }) };
            var step = CommandLoop.EndTurn(battle, new SeededRng(1));
            var after = step.State.Core.Enemies[0].Body;
            Assert.That((after.Hp, after.Cell, after.Statuses), Is.EqualTo((body.Hp - 2, body.Cell, StatusSet.Empty)), "it was slowed in the phase that ended");
            Assert.That(step.Events.ToList().FindIndex(e => e is StatusHpChanged), Is.LessThan(step.Events.ToList().FindIndex(e => e is TurnEnded)));
        }

        [Test]
        public void EachCutOfAChainIsABlowThatCarriesTheBuff()
        {
            var rng = new SeededRng(1);
            var battle = Boards.Open("wait", 1, 1, new[] { "focus", "shadow", "kesa" });
            foreach (string id in new[] { "focus", "shadow" }) battle = CommandLoop.Use(battle, id, rng).State;

            // 袈裟斬り right after a move 8 + 4, 集中 5; 影斬り 5 in each of two cuts, the second with the 5 again.
            var blows = CommandLoop.Use(battle, "kesa", rng).Events.OfType<DamageDealt>().Select(d => d.Damage);
            Assert.That(blows, Is.EqualTo(new[] { 17, 5, 10 }));
        }

        [Test]
        public void AChainWithoutItsScroll_DoesNotComeOut()
        {
            var rng = new SeededRng(1);
            var battle = Boards.Open("wait", 1, 1, new[] { "shadow", "kesa" });
            bool ComesOut(CommandBattle b) => CommandLoop.Use(CommandLoop.Use(b, "shadow", rng).State, "kesa", rng).Events.OfType<ChainSetOff>().Any();
            Assert.That(ComesOut(battle), Is.True);
            Assert.That(ComesOut(battle with { Chains = Array.Empty<string>() }), Is.False);
            Assert.That(ComesOut(battle with { Chains = new[] { "c_shadow" } }), Is.True);
        }

        [Test]
        public void OnlyChainsOfTechniquesCanBeLearned()
        {
            Assert.That(CommandCatalog.Learned.Select(c => c.Id), Is.EquivalentTo(ChainCatalog.OfCommands.Select(c => c.Id)));
        }

        [Test]
        public void LookNamesOnlyTheChainsGivenAsKnown()
        {
            var rng = new SeededRng(1);
            var battle = CommandLoop.Use(Boards.Open("wait", 1, 3, Nine.Append("rise").Append("sweep")), "sweep", rng).State;
            battle = CommandLoop.Use(battle, "rise", rng).State;
            Assert.Multiple(() =>
            {
                Assert.That(CommandLoop.Look(battle, "kesa").Chain?.Id, Is.EqualTo("c_moon"));
                Assert.That(CommandLoop.Look(battle, "kesa", known: new[] { "c_arc" }).Chain, Is.Null);
            });
        }

        [Test]
        public void AStalledEnemyOfTwoActionsStillTakesItsSecond()
        {
            var rng = new SeededRng(1);
            var battle = Boards.Open("hit", 1, 4, Nine.Append("kindle"), actionsPerPhase: 2);
            foreach (string id in new[] { "trip", "kindle", "over" }) battle = CommandLoop.Use(battle, id, rng).State;
            Assert.That(TurnLoop.PreviewOmen(battle.Core, 0)!.Rests, Is.True);

            var step = CommandLoop.EndTurn(battle, rng);
            Assert.Multiple(() =>
            {
                Assert.That(step.Events.OfType<ActionStalled>().Count(), Is.EqualTo(1));
                Assert.That(step.Events.OfType<ActionExecuted>().Select(e => e.Action.Id), Is.EqualTo(new[] { "wait" }));
                Assert.That(step.State.Core.Player.Hp, Is.EqualTo(Constants.PlayerMaxHp));
                Assert.That(step.State.Core.Enemies[0].Body.Stalled, Is.False);
            });
        }

        [Test]
        public void TheOmenShownIsWhatADulledAttackDoes()
        {
            var rng = new SeededRng(1);
            var battle = CommandLoop.Use(Boards.Open("hit", 1, 4, Nine), "deflect", rng).State;
            Assert.That(TurnLoop.PreviewOmen(battle.Core, 0)!.RawPower, Is.EqualTo(7));

            var after = CommandLoop.EndTurn(battle, rng).State;
            Assert.That(after.Core.Enemies[0].Body.Dulled, Is.Zero);
        }

        [Test]
        public void TheOmenShownAndTheAimedCellsFollowASewnEnemy()
        {
            var rng = new SeededRng(1);
            var battle = Boards.Open("near", 1, 2, new[] { "sew", "throw" });
            Assert.That(TurnLoop.PreviewOmen(battle.Core, 0)!.Lands);

            battle = CommandLoop.Use(battle, "sew", rng).State;
            var enemy = battle.Core.Enemies[0];
            Assert.Multiple(() =>
            {
                Assert.That(TurnLoop.PreviewOmen(battle.Core, 0)!.Lands, Is.False);
                Assert.That(EnemyAi.TargetCells(enemy.Omen!.Label, enemy.Body), Is.EqualTo(new[] { 3, 4 }));
            });

            battle = CommandLoop.EndTurn(battle with { Stance = CommandStance.Shifting }, rng).State;
            Assert.Multiple(() =>
            {
                Assert.That(battle.Core.Player.Hp, Is.EqualTo(Constants.PlayerMaxHp));
                Assert.That(battle.Echo, Is.EqualTo(1));
                Assert.That(battle.Core.Enemies[0].Body.ReachCut, Is.Zero);
            });
        }

        [Test]
        public void AnAttackGuardTookWholeLosesPowerForGood()
        {
            var rng = new SeededRng(1);
            var battle = Boards.Open("hit", 1, 4, Nine, CommandStance.IronWall);
            var lost = new List<int>();
            for (int turn = 0; turn < 5; turn++)
            {
                var step = CommandLoop.EndTurn(CommandLoop.Use(battle, "iron", rng).State, rng);
                lost.AddRange(step.Events.OfType<AttackBlunted>().Select(e => e.Amount));
                battle = CommandLoop.BeginTurn(step.State, rng).State;
            }
            Assert.That(lost, Is.EqualTo(new[] { 3, 6, 9 }));
            Assert.That(TurnLoop.PreviewOmen(battle.Core, 0)!.RawPower, Is.EqualTo(1));
        }

        [Test]
        public void EnoughCutsBurstPastGuardAndSpendNoStatus()
        {
            var rng = new SeededRng(1);
            var battle = Boards.Open("wait", 1, 1, new[] { "skip", "throw" }, CommandStance.Water, foeGuard: 200);
            battle = battle with { Core = battle.Core with { Player = battle.Core.Player with { Statuses = StatusSet.Of((StatusKind.Empower, 9)) } } };
            battle = CommandLoop.Use(battle, "skip", rng).State;
            Assert.That(battle.Core.Enemies[0].Body.Drops, Is.EqualTo(4));

            var step = CommandLoop.Use(battle, "throw", rng);
            Assert.Multiple(() =>
            {
                Assert.That(step.Events.OfType<DropsBurst>().Count(), Is.EqualTo(1));
                Assert.That(step.State.Core.Enemies[0].Body.Hp, Is.EqualTo(500 - CommandRules.BurstPower));
                Assert.That(step.State.Core.Enemies[0].Body.Drops, Is.Zero);
                Assert.That(step.State.Core.Player.Statuses.Stacks(StatusKind.Empower), Is.EqualTo(7));
            });
        }

        [Test]
        public void TheFireStanceKeepsWhatStaminaIsLeftAsFocus()
        {
            var rng = new SeededRng(1);
            int After(CommandStance stance, int stamina, int focus)
            {
                var battle = Boards.Open("wait", 1, 3, Nine, stance) with { Focus = focus };
                battle = battle with { Core = battle.Core with { Player = battle.Core.Player with { Stamina = stamina } } };
                return CommandLoop.EndTurn(battle, rng).State.Focus;
            }
            Assert.Multiple(() =>
            {
                Assert.That(After(CommandStance.Moon, 1, 0), Is.EqualTo(5));
                Assert.That(After(CommandStance.Moon, 6, 8), Is.EqualTo(13), "it adds up, and no more for more stamina");
                Assert.That(After(CommandStance.Moon, 1, 22), Is.EqualTo(CommandRules.PileMax));
                Assert.That(After(CommandStance.Moon, 0, 8), Is.EqualTo(8));
                Assert.That(After(CommandStance.Water, 3, 8), Is.EqualTo(8));
            });
        }

        [Test]
        public void ALineageIsGivenOnlyWhatItLacks()
        {
            var one = new[] { "moon" };
            var lacking = LineageCatalog.Lacking(one, Array.Empty<string>());
            Assert.Multiple(() =>
            {
                Assert.That(lacking, Has.Count.EqualTo(5));
                Assert.That(lacking, Does.Contain("scorch").And.Contain("thrust").And.Not.Contains("kesa").And.Not.Contains("over").And.Not.Contains("rain"));
                Assert.That(LineageCatalog.Lacking(one, lacking), Is.Empty);
                Assert.That(LineageCatalog.IsHeld(one, "rain", new[] { "rain" }), Is.False, "another lineage's");
                Assert.That(LineageCatalog.DeckOf(LineageCatalog.Get("moon"), new[] { "scorch" }), Does.Contain("scorch"));
            });
        }

        [Test]
        public void ATechniqueGrowsByItsUsesInTheMiddleOfABattle()
        {
            var rng = new SeededRng(1);
            var setup = new BattleSetup(Boards.Target("wait"), Array.Empty<CardInstance>(), FieldCells: 7);
            var uses = new Dictionary<string, int> { ["iron"] = 9, ["parry"] = 30 };
            var battle = CommandLoop.BeginTurn(CommandLoop.Start(setup, Nine, rng, uses: uses).State, rng).State;
            Assert.That(CommandLoop.Look(battle, "iron").Guard, Is.EqualTo(8));
            Assert.That(CommandLoop.Look(battle, "parry").Guard, Is.EqualTo(6));

            var step = CommandLoop.Use(battle, "iron", rng);
            Assert.Multiple(() =>
            {
                Assert.That(step.Events.OfType<TechniqueGrown>().Single(), Is.EqualTo(new TechniqueGrown("iron", 1)));
                Assert.That(CommandLoop.Look(step.State, "iron").Guard, Is.EqualTo(9));
                Assert.That(step.State.Uses!["iron"], Is.EqualTo(10));
                Assert.That(new[] { 0, 9, 10, 30, 69, 70, 500 }.Select(CommandRules.RankAt), Is.EqualTo(new[] { 0, 0, 1, 2, 2, 3, 3 }));
            });
        }

        [Test]
        public void ABoundPlayerStrikesWithoutTheStep()
        {
            var rng = new SeededRng(1);
            var battle = Boards.Open("wait", 1, 3, Nine);
            battle = battle with { Core = battle.Core with { Player = battle.Core.Player with { Statuses = StatusSet.Of((StatusKind.Binding, 1)) } } };
            battle = CommandLoop.Use(battle, "kesa", rng).State;
            Assert.That(battle.Core.Player.Cell, Is.EqualTo(3));
            Assert.That(battle.Core.Enemies[0].Body.Hp, Is.EqualTo(492));
        }

        [Test]
        public void WhatABlowLeavesDoesNotGoOnTheParasiteThatComesOut()
        {
            var rng = new SeededRng(1);
            var host = Enemies.All.First(e => e.Parasite != null);
            var setup = new BattleSetup(host, Array.Empty<CardInstance>(), FieldCells: 8, StartGap: 0);
            var battle = CommandLoop.BeginTurn(CommandLoop.Start(setup, Nine, rng).State, rng).State;
            battle = battle with { Core = battle.Core.WithEnemy(0, battle.Core.Enemies[0].Body with { Hp = 1, Guard = 0 }) };

            battle = CommandLoop.Use(battle, "trip", rng).State;
            var unit = battle.Core.Enemies[0];
            Assert.Multiple(() =>
            {
                Assert.That(unit.Def.Id, Is.EqualTo(host.Parasite!.Id));
                Assert.That(unit.Body.Cracks, Is.Zero);
                Assert.That(unit.Body.Hp, Is.EqualTo(unit.Body.MaxHp));
            });
        }

        [TestCase("divert")]
        [TestCase("surge")]
        public void AnEnemyThatCannotBePushedDrivesTheUserBack(string id)
        {
            foreach ((int size, int foeCell, int cell) in new[] { (1, 7, 4), (2, 5, 2) })
            {
                var open = Boards.Open("wait", 1, 4, new[] { id });
                var foe = open.Core.Enemies[0].Body;
                var step = CommandLoop.Use(open with { Core = open.Core.WithEnemy(0, foe with { Size = size }) }, id, new SeededRng(1));
                Assert.Multiple(() =>
                {
                    Assert.That(step.State.Core.Enemies[0].Body.Cell, Is.EqualTo(foeCell), $"size {size}: enemy");
                    Assert.That(step.State.Core.Player.Cell, Is.EqualTo(cell), $"size {size}: user");
                    Assert.That(step.State.Core.Player.Stamina, Is.EqualTo(CommandRules.MaxStamina - 1), "it costs nothing more");
                    Assert.That(step.State.JustMoved, Is.False, "not a step of the user's own");
                });
            }
        }

        [Test]
        public void EveryEnemyOfTheRosterCanBeFoughtToTheEnd()
        {
            var commands = new[] { "kesa", "over", "c_flash", "focus", "shadow", "leap", "iron", "parry", "walk" };
            foreach (var enemy in Enemies.All)
            {
                var rng = new SeededRng(7);
                var pick = new Random(7);
                var battle = CommandLoop.Start(new BattleSetup(enemy, Array.Empty<CardInstance>(), FieldCells: 8), commands, rng, CommandStance.Shifting).State;
                for (int turn = 0; turn < 200 && battle.Core.Result == GameResult.Ongoing; turn++)
                {
                    battle = CommandLoop.BeginTurn(battle, rng).State;
                    while (battle.Core.Result == GameResult.Ongoing)
                    {
                        var ready = commands.Where(c => CommandLoop.CanUse(battle, c) == CommandRefusal.None).ToList();
                        if (ready.Count == 0) break;
                        battle = CommandLoop.Use(battle, ready[pick.Next(ready.Count)], rng).State;
                    }
                    if (battle.Core.Result == GameResult.Ongoing) battle = CommandLoop.EndTurn(battle, rng).State;
                }
                Assert.That(battle.Core.Result, Is.Not.EqualTo(GameResult.Ongoing), enemy.Id);
            }
        }
    }
}
