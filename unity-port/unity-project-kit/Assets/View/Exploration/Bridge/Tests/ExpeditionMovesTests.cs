// The expedition's journal of the enemies' actions (2026-12-29 Koudai-san: written one by one, as they are seen). Runs
// under `dotnet test` (Exploration.Bridge.Tests.csproj) and in Unity's EditMode runner from the same file.
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using NUnit.Framework;
using static Exploration.Bridge.Tests.TrialTestKit;

namespace Exploration.Bridge.Tests
{
    public class ExpeditionMovesTests
    {
        /// <summary>Fights the waiting battle to its end, the first enemy of each fight doing these actions in it.</summary>
        private static BattleReturn Fight(Expedition ex, GameResult result, System.Func<EnemyDef, IEnumerable<EnemyActionDef>> does)
        {
            EncounterBattle battle = ex.StartEncounter();
            while (!battle.Over)
            {
                Depiction.Bridge.CoreBattleSource source = battle.StartNext();
                EnemyDef foe = source.State.Enemies[0].Def;
                var events = new List<BattleEvent>(source.History);
                events.AddRange(does(foe).Select(a => (BattleEvent)new ActionExecuted(Actor.Enemy, a, 1)));
                CombatantState player = source.State.Player;
                battle.Finish(Ended(source, result, result == GameResult.Won ? player.Hp : 0, player.Stamina), events);
            }
            return ex.Return();
        }

        [Test]
        public void OneActionSeen_IsWritten_NamedOnTheResult_AndTheEnemyStaysAtOne()
        {
            Expedition ex = Trial(11);
            string id = ex.HandIn().Encounter.Fights[0].EnemyIds[0];
            Fight(ex, GameResult.Won, foe => foe.Actions.Values.Take(1));
            EnemyActionDef first = Enemies.ById(id).Actions.Values.First();
            Assert.That(ex.Moves[id], Is.EqualTo(new[] { first.Id }));
            Assert.That(ex.DisclosureOf(id), Is.EqualTo(1));
            LearnedMoves learned = ex.PendingResult.Moves.Single(m => m.EnemyId == id);
            Assert.That(learned.Names, Is.EqualTo(new[] { first.Name }));
        }

        [Test]
        public void EveryActionSeen_ReadsTheEnemyWhole()
        {
            Expedition ex = Trial(11);
            string id = ex.HandIn().Encounter.Fights[0].EnemyIds[0];
            Fight(ex, GameResult.Won, foe => foe.Actions.Values);
            Assert.That(ex.DisclosureOf(id), Is.EqualTo(2));
        }

        [Test]
        public void ALostBattle_IsWrittenToo()
        {
            Expedition ex = Trial(11);
            string id = ex.HandIn().Encounter.Fights[0].EnemyIds[0];
            Fight(ex, GameResult.Lost, foe => foe.Actions.Values.Take(1));
            Assert.That(ex.Moves[id], Has.Count.EqualTo(1));
        }

        [Test]
        public void TheStartingJournal_RidesToTheBattle_AndIsNotNamedAgain()
        {
            string id = Trial(11).HandIn().Encounter.Fights[0].EnemyIds[0];
            string first = Enemies.ById(id).Actions.Keys.First();
            var known = new Dictionary<string, IReadOnlyList<string>> { [id] = new[] { first } };
            var ex = new Expedition(new RunStart { Seed = 11 }, PrototypeDeck.Build(), null, null, null,
                new ExpeditionOptions { Trial = true, StartMoves = known });
            Assert.That(ex.HandIn().Moves[id], Is.EqualTo(new[] { first }));
            Fight(ex, GameResult.Won, foe => foe.Actions.Values.Take(1));
            Assert.That(ex.PendingResult.Moves.Where(m => m.EnemyId == id), Is.Empty);
        }

        [Test]
        public void AnEnemySinceRemoved_LeavesTheStartingJournal_AndTheBattleIsStillWritten()
        {
            // A save made before 霧吐きの大蛙 was removed names it.
            string id = Trial(11).HandIn().Encounter.Fights[0].EnemyIds[0];
            var known = new Dictionary<string, IReadOnlyList<string>> { ["forest_hexer"] = new[] { "mire_breath" } };
            var ex = new Expedition(new RunStart { Seed = 11 }, PrototypeDeck.Build(), null, null, null,
                new ExpeditionOptions { Trial = true, StartMoves = known });
            Fight(ex, GameResult.Won, foe => foe.Actions.Values.Take(1));
            Assert.That(ex.Moves.Keys, Is.EqualTo(new[] { id }));
        }

        [Test]
        public void OutsideTheTrial_TheBattleReadsLevelsOnly()
        {
            var ex = new Expedition(new RunStart { Seed = 11 });
            Assert.That(ex.HandIn().Moves, Is.Null);
        }
    }
}
