using BattleCore;

namespace CommandCore.Tests
{
    /// <summary>What a battle of several turns, the core's own enemies and the refusals add to <see cref="JsParityTests"/>.</summary>
    public class CommandLoopTests
    {
        private static readonly string[] Nine = { "kesa", "over", "trip", "focus", "shadow", "leap", "iron", "parry", "deflect" };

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
                    Assert.That(lineage.Deck, Has.Count.EqualTo(3 * CommandRules.SlotsPerKind), lineage.Id);
                    Assert.That(CommandRules.OverfullKinds(lineage.Deck), Is.Empty, lineage.Id);
                }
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

        [Test]
        public void EachCutOfAChainIsABlowThatCarriesTheBuff()
        {
            var rng = new SeededRng(1);
            var battle = Boards.Open("wait", 1, 1, new[] { "focus", "shadow", "kesa" });
            foreach (string id in new[] { "focus", "shadow" }) battle = CommandLoop.Use(battle, id, rng).State;

            // 袈裟斬り right after a move 8 + 4, 集中 on an enemy that does not attack 8; 影斬り 9 in two cuts, the second with the 8 again.
            var blows = CommandLoop.Use(battle, "kesa", rng).Events.OfType<DamageDealt>().Select(d => d.Damage);
            Assert.That(blows, Is.EqualTo(new[] { 20, 4, 13 }));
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
            var battle = CommandLoop.Use(Boards.Open("wait", 1, 3, Nine.Append("rise")), "trip", rng).State;
            battle = CommandLoop.Use(battle, "rise", rng).State;
            Assert.Multiple(() =>
            {
                Assert.That(CommandLoop.Look(battle, "over").Chain?.Id, Is.EqualTo("c_moon"));
                Assert.That(CommandLoop.Look(battle, "over", known: new[] { "c_arc" }).Chain, Is.Null);
            });
        }

        [Test]
        public void AStalledEnemyOfTwoActionsStillTakesItsSecond()
        {
            var rng = new SeededRng(1);
            var battle = Boards.Open("hit", 1, 4, Nine.Append("pommel"), actionsPerPhase: 2);
            foreach (string id in new[] { "trip", "pommel", "over" }) battle = CommandLoop.Use(battle, id, rng).State;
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
            var battle = CommandLoop.Use(Boards.Open("hit", 1, 4, Nine), "trip", rng).State;
            Assert.That(TurnLoop.PreviewOmen(battle.Core, 0)!.RawPower, Is.EqualTo(8));

            var after = CommandLoop.EndTurn(battle, rng).State;
            Assert.That(after.Core.Enemies[0].Body.Dulled, Is.Zero);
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
                Assert.That(unit.Body.Dulled, Is.Zero);
                Assert.That(unit.Body.Hp, Is.EqualTo(unit.Body.MaxHp));
            });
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
