using System.Linq;
using NUnit.Framework;

namespace BattleCore.Tests
{
    /// <summary>roster §2.14 はじけ種: an enemy that falls to its own blast (<see cref="EnemyActionDef.SelfDestruct"/>).</summary>
    public class SelfDestructTests
    {
        private static readonly IRng NoShuffle = new FixedRng(0.9999999);

        private static BattleState Begin(params EnemyDef[] line)
        {
            var filler = Fixtures.Card("filler", face: new Face(Guard: 1), attributes: BattleAttribute.Guard, targets: TargetKind.Self);
            var deck = Enumerable.Range(0, 10).Select(i => new CardInstance("filler-" + i, filler)).ToList();
            var setup = new BattleSetup(line[0], deck, 5 + line.Sum(e => e.Size), MoreEnemies: line.Skip(1).ToList());
            return TurnLoop.BeginPlayerTurn(TurnLoop.Start(setup, NoShuffle).State, NoShuffle).State;
        }

        private static StepResult Burst(BattleState state, int unit) =>
            TurnLoop.EndTurn(state.WithUnit(unit, state.Enemies[unit] with { Omen = EnemyAi.OmenOf(Enemies.ForestPelter.Actions["seed_burst"]) }), NoShuffle);

        [Test]
        public void TheSeed_SwellsInTheFirstPhase_AndBlowsUpInTheSecond()
        {
            var first = TurnLoop.EndTurn(Begin(Enemies.PolearmWarped, Enemies.ForestPelter), NoShuffle);
            Assert.That(first.Events.OfType<ActionExecuted>().Single(e => e.Unit == 1).Action.Id, Is.EqualTo("seed_swell"));
            Assert.That(first.State.Enemies[1].Omen!.ActionId, Is.EqualTo("seed_burst"), "shown a turn ahead");

            var second = TurnLoop.EndTurn(TurnLoop.BeginPlayerTurn(first.State, NoShuffle).State, NoShuffle);
            var events = second.Events.ToList();
            Assert.Multiple(() =>
            {
                Assert.That(events.OfType<ActionExecuted>().Single(e => e.Unit == 1).Action.Id, Is.EqualTo("seed_burst"));
                Assert.That(events.OfType<DamageDealt>().Single(e => e.Unit == 1).Raw, Is.EqualTo(14));
                Assert.That(events.FindIndex(e => e is EnemyDefeated && e.Unit == 1), Is.EqualTo(events.FindIndex(e => e is SelfDestructed) + 1));
                Assert.That(second.State.Enemies.Select(e => e.Alive), Is.EqualTo(new[] { true, false }));
                Assert.That(second.State.Enemies[1].Omen, Is.Null);
                Assert.That(second.State.Result, Is.EqualTo(GameResult.Ongoing));
            });
        }

        [Test]
        public void OutOfReach_TheBlastMisses_AndTheSeedFallsAllTheSame()
        {
            var state = Begin(Enemies.PolearmWarped, Enemies.ForestPelter);
            state = state.WithEnemy(1, state.Enemies[1].Body with { Cell = state.Player.Cell + 6 });
            Assert.That(state.GapTo(1), Is.EqualTo(5));
            var end = Burst(state, 1);
            Assert.Multiple(() =>
            {
                Assert.That(end.Events.OfType<ActionWhiffed>().Count(e => e.Unit == 1), Is.EqualTo(1));
                Assert.That(end.Events.OfType<DamageDealt>().Where(e => e.Unit == 1), Is.Empty);
                Assert.That(end.State.Enemies[1].Alive, Is.False);
            });
        }

        [Test]
        public void FelledFirst_TheSeedDoesNotBlowUp()
        {
            var state = Begin(Enemies.PolearmWarped, Enemies.ForestPelter);
            state = state.WithEnemy(1, state.Enemies[1].Body with { Hp = 0 });
            var end = TurnLoop.EndTurn(state, NoShuffle);
            Assert.That(end.Events.Where(e => e is SelfDestructed || (e is ActionExecuted && e.Unit == 1)), Is.Empty);
        }

        [Test]
        public void TheLastEnemy_BlowingItselfUp_IsAWin()
        {
            var end = Burst(Begin(Enemies.ForestPelter), 0);
            Assert.Multiple(() =>
            {
                Assert.That(end.State.Result, Is.EqualTo(GameResult.Won));
                Assert.That(end.Events.OfType<BattleEnded>().Count(), Is.EqualTo(1));
                Assert.That(end.Events.OfType<EnemyDefeated>(), Is.Empty, "as for any last enemy");
            });
        }

        [Test]
        public void ABlastThatTakesThePlayersLastHp_IsALoss()
        {
            var state = Begin(Enemies.ForestPelter);
            var end = Burst(state with { Player = state.Player with { Hp = 5, Guard = 0 } }, 0);
            Assert.That(end.State.Result, Is.EqualTo(GameResult.Lost));
            Assert.That(end.Events.OfType<SelfDestructed>(), Is.Empty);
        }

        [Test]
        public void EveryFuse_IsFollowedByItsBlast_AtEveryGap()
        {
            foreach (var def in Enemies.All.Where(d => d.Actions.Values.Any(a => a.Fuse)))
            {
                foreach (int gap in Enumerable.Range(0, 8))
                {
                    var skip = EnemyAi.RanBefore(def, def.Actions.Values.Where(a => a.Fuse).Select(a => a.Id).ToList());
                    Assert.That(EnemyAi.ChooseAction(def, gap, def.MaxStamina, skip)!.SelfDestruct, Is.True, def.Id + " at " + gap);
                }
            }
        }
    }
}
