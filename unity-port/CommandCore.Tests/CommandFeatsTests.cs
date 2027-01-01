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
                Assert.That(Earned(Rest(0), Rest(1), Rest(0)), Is.Empty);
                Assert.That(Earned(Rest(0), Rest(1), Rest(0), Rest(0)), Is.EqualTo(new[] { "breath" }));
                BattleEvent[] four = new[] { "over", "trip", "over", "trip" }.Select(Use).ToArray();
                Assert.That(Earned(four.Concat(new[] { Turn(2), Use("over") }).ToArray()), Is.Empty);
                Assert.That(Earned(four.Append(Use("over")).ToArray()), Is.EqualTo(new[] { "knot" }));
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
            Assert.That(CommandFeats.Earned(all), Is.EqualTo(new[] { "breath", "yield" }));
        }
    }
}
