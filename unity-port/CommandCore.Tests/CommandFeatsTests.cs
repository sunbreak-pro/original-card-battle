// command_battle_v1 §7.3: what a fight teaches by what is done in it. The events are written by hand where a fight would take long to lead there.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using NUnit.Framework;

namespace CommandCore.Tests
{
    public class CommandFeatsTests
    {
        private static BattleEvent Use(string id) => new CommandUsed(CommandCatalog.Get(id), false);

        private static BattleEvent Turn(int n) => new TurnStarted(Actor.Player, n);

        private static BattleEvent Step(bool pushed = false) => new CellsMoved(Actor.Player, 2, 3, pushed);

        private static BattleEvent Hit(int damage, int unit = 0) => new DamageDealt(Actor.Player, Actor.Enemy, damage, 0, damage, 0, 50) { Unit = unit };

        private static BattleEvent Rest(int stamina) => new ReserveChecked(Actor.Player, stamina, 0, 0);

        private static IReadOnlyList<string> Earned(params BattleEvent[] events) => CommandFeats.Earned(events);

        [Test]
        public void Kesa_ComesOfAKillRightAfterAMove()
        {
            var fell = new EnemyDefeated(Actor.Enemy);
            Assert.Multiple(() =>
            {
                Assert.That(Earned(Turn(1), Use("step"), Step(), Use("over"), Hit(5), fell), Is.EqualTo(new[] { "kesa" }));
                Assert.That(Earned(Turn(1), Use("kesa"), Step(), Hit(5), fell), Is.Empty, "the blow's own step is not before it");
                Assert.That(Earned(Turn(1), Use("step"), Step(), Use("press"), Use("over"), fell), Is.Empty, "another technique between");
                Assert.That(Earned(Turn(1), Use("step"), Step(), Turn(2), Use("over"), fell), Is.Empty, "the turn before");
                Assert.That(Earned(Turn(1), Step(pushed: true), Use("over"), fell), Is.Empty, "pushed");
            });
        }

        [Test]
        public void Thrust_ComesOfOneTechniqueTakingTwentyFromOneEnemy()
        {
            Assert.Multiple(() =>
            {
                Assert.That(Earned(Use("over"), Hit(9), Hit(11)), Is.EqualTo(new[] { "thrust" }));
                Assert.That(Earned(Use("over"), Hit(9), Hit(11, unit: 1)), Is.Empty);
                Assert.That(Earned(Use("over"), Hit(9), Use("trip"), Hit(11)), Is.Empty);
                Assert.That(Earned(Use("over"), Hit(9), Rest(1), Hit(30)), Is.Empty, "a riposte is no technique");
            });
        }

        [Test]
        public void Breath_ComesOfThreeTurnsEndedWithoutStamina_AndKnotOfFiveTechniquesInOne()
        {
            Assert.Multiple(() =>
            {
                Assert.That(Earned(Use("over"), Rest(0), Rest(1), Rest(0)), Is.Empty);
                Assert.That(Earned(Use("over"), Rest(0), Rest(1), Rest(0), Rest(0)), Is.EqualTo(new[] { "breath" }));
                BattleEvent[] four = new[] { "over", "trip", "over", "trip" }.Select(Use).ToArray();
                Assert.That(Earned(four.Concat(new[] { Turn(2), Use("over") }).ToArray()), Does.Not.Contain("knot"));
                Assert.That(Earned(four.Append(Use("over")).ToArray()), Is.EqualTo(new[] { "knot", "draw" }));
            });
        }

        [Test]
        public void Focus_ComesOfTwoTurnsEndedWithoutAnAttack()
        {
            Assert.Multiple(() =>
            {
                Assert.That(Earned(Turn(1), Use("press"), Rest(1), Turn(2), Use("over"), Rest(1)), Is.Empty);
                Assert.That(Earned(Turn(1), Use("press"), Rest(1), Turn(2), Use("over"), Rest(0), Turn(3), Rest(1)), Is.EqualTo(new[] { "focus" }));
            });
        }

        private static readonly BattleEvent Whiff = new ActionWhiffed(Actor.Enemy, "bite", 3, new Reach(0, 1));
        private static readonly BattleEvent Fell = new EnemyDefeated(Actor.Enemy);

        private static BattleEvent Strikes() => new ActionExecuted(Actor.Enemy, Enemies.All.SelectMany(e => e.Actions.Values).First(a => a.Attribute == BattleAttribute.Attack), 3);

        private static BattleEvent Blocked(int damage = 0) => new DamageDealt(Actor.Enemy, Actor.Player, 9 + damage, 9, damage, 0, 50);

        private static BattleEvent Walk(int cells) => new CellsMoved(Actor.Player, 2, 2 + cells, false);

        [Test]
        public void TheShadowSchool_AsksForMissedBlowsAndSteps()
        {
            Assert.Multiple(() =>
            {
                Assert.That(Earned(Strikes(), Whiff, Strikes(), Whiff), Does.Not.Contain("sew"));
                Assert.That(Earned(Strikes(), Whiff, Strikes(), Whiff, Strikes(), Whiff), Does.Contain("sew").And.Not.Contain("haze"));
                Assert.That(Earned(Turn(1), Use("shadow"), Walk(3), Use("rise"), Walk(-1)), Is.EqualTo(new[] { "fang" }));
                Assert.That(Earned(Turn(1), Walk(3), Turn(2), Walk(1)), Is.Empty, "over two turns");
                Assert.That(Earned(Turn(1), Use("rise"), Hit(5), Rest(1), Strikes(), Whiff), Is.EqualTo(new[] { "haze" }));
                Assert.That(Earned(Turn(1), Use("rise"), Hit(5), Rest(1), Turn(2), Rest(1), Strikes(), Whiff), Is.Empty, "the turn before");
            });
        }

        [Test]
        public void TheIronSchool_AsksForWhatItTook()
        {
            Assert.Multiple(() =>
            {
                BattleEvent Held(int bank) => new StanceCharged(CommandStance.IronWall, bank);
                Assert.That(Earned(Held(9), Use("pommel")), Is.Empty);
                Assert.That(Earned(Held(10), Use("iron"), Use("pommel")), Is.EqualTo(new[] { "drop" }));
                Assert.That(Earned(Held(10), new ChainSetOff(ChainCatalog.All[0], 0, 1), Use("pommel")), Is.Empty, "the chain spent it");
                Assert.That(Earned(Turn(1), Use("brush"), Use("pommel"), Use("brush")), Is.EqualTo(new[] { "draw" }));
                Assert.That(Earned(Turn(1), Use("brush"), Use("pommel"), Turn(2), Use("brush")), Is.Empty);
                Assert.That(Earned(Blocked(), Blocked(), Blocked(1)), Is.Empty);
                Assert.That(Earned(Blocked(), Blocked(), Blocked()), Is.EqualTo(new[] { "root" }));
            });
        }

        [Test]
        public void TheWaterSchool_AsksForDropsDistanceAndTide()
        {
            Assert.Multiple(() =>
            {
                Assert.That(Earned(new DropsBurst()), Is.Empty);
                Assert.That(Earned(new DropsBurst(), new DropsBurst()), Is.EqualTo(new[] { "rain" }));
                Assert.That(Earned(new StanceCharged(CommandStance.Water, 2)), Is.Empty);
                Assert.That(Earned(new StanceCharged(CommandStance.Water, 3)), Is.EqualTo(new[] { "eddy" }));
            });

            foreach ((int gap, bool far) in new[] { (4, false), (5, true) })
            {
                var battle = Boards.Open("near", 1, 1, new[] { "throw", "leap", "calm" }, foeCell: gap + 2);
                Assert.That(CommandFeats.Earned(CommandLoop.Use(battle, "throw", new SeededRng(1)).Events).Contains("ford"), Is.EqualTo(far), $"gap {gap}");
            }
        }

        [Test]
        public void TheWaterSchool_AsksForAWideningGap()
        {
            var rng = new SeededRng(1);
            var battle = Boards.Open("near", 1, 6, new[] { "leap", "divert", "calm" }, foeCell: 7);
            var leap = CommandLoop.Use(battle, "leap", rng);
            Assert.That(CommandFeats.Earned(leap.Events), Does.Not.Contain("wade"), "three cells");
            var push = CommandLoop.Use(leap.State, "divert", rng);
            var turn = leap.Events.Concat(push.Events).ToList();
            Assert.That(CommandFeats.Earned(turn), Does.Contain("wade"), "five cells");
            Assert.That(CommandFeats.Earned(turn), Does.Not.Contain("float"));
            var end = CommandLoop.EndTurn(push.State, rng);
            Assert.That(CommandFeats.Earned(turn.Concat(end.Events).ToList()), Does.Contain("float"), "the blow fell short after a step back");
        }

        [Test]
        public void TheFireSchool_AsksForFocusAndStaminaLeft()
        {
            Assert.Multiple(() =>
            {
                BattleEvent Focus(int after) => new FocusGained(after);
                Assert.That(Earned(Focus(5), Use("over"), Hit(5), Fell), Is.EqualTo(new[] { "scorch" }));
                Assert.That(Earned(Focus(5), Use("trip"), Use("over"), Hit(5), Fell), Is.Empty, "the first attack spent it");
                Assert.That(Earned(Use("over"), Rest(1), Rest(2), Rest(0)), Is.Empty);
                Assert.That(Earned(Use("over"), Rest(1), Rest(2), Rest(0), Rest(1)), Is.EqualTo(new[] { "ember" }));
            });
        }

        [Test]
        public void AFightsOwnEvents_TellTheDryTurnsAndTheMissedBlows()
        {
            var rng = new SeededRng(1);
            var battle = Boards.Open("near", 1, 1, new[] { "iron", "parry", "walk", "brace", "throw", "calm" });
            var all = new List<BattleEvent>();
            for (int turn = 0; turn < 3; turn++)
            {
                battle = battle with { Core = battle.Core with { Player = battle.Core.Player with { Stamina = 1 } } };
                foreach (var step in new Func<CommandStep>[] { () => CommandLoop.Use(battle, "iron", rng), () => CommandLoop.EndTurn(battle, rng), () => CommandLoop.BeginTurn(battle, rng) })
                {
                    var done = step();
                    battle = done.State;
                    all.AddRange(done.Events);
                }
            }
            Assert.That(CommandFeats.Earned(all), Is.EqualTo(new[] { "focus", "breath", "yield", "sew" }));
        }
    }
}
