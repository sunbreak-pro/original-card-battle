using System.Linq;
using NUnit.Framework;

namespace BattleCore.Tests
{
    /// <summary>roster §2.4 灰弩の竜兵: a shot has to be followed by つがえ直す (<see cref="EnemyActionDef.Then"/>).</summary>
    public class FollowingActionTests
    {
        private static readonly IRng NoShuffle = new FixedRng(0.9999999);

        private static BattleState Begin()
        {
            var filler = Fixtures.Card("filler", face: new Face(Guard: 1), attributes: BattleAttribute.Guard, targets: TargetKind.Self);
            var deck = Enumerable.Range(0, 10).Select(i => new CardInstance("filler-" + i, filler)).ToList();
            return TurnLoop.BeginPlayerTurn(TurnLoop.Start(new BattleSetup(Enemies.CrossbowHunter, deck, 6), NoShuffle).State, NoShuffle).State;
        }

        private static BattleState Round(BattleState state) => TurnLoop.BeginPlayerTurn(TurnLoop.EndTurn(state, NoShuffle).State, NoShuffle).State;

        private static BattleState Beside(BattleState state) => state.WithEnemy(0, state.Enemies[0].Body with { Cell = state.Player.Cell + 1 });

        [Test]
        public void AfterAShot_TheBowIsLoaded_BeforeTheNext()
        {
            var state = Begin();
            Assert.That(state.Enemies[0].Omen!.ActionId, Is.EqualTo("bolt"));
            state = Round(state);
            Assert.That(state.Enemies[0].Omen!.ActionId, Is.EqualTo("load"));
            state = Round(state);
            Assert.That(state.Enemies[0].Omen!.ActionId, Is.EqualTo("bolt"));
        }

        [Test]
        public void ALoadThatWasStalled_IsStillOwed_AtAnyGap()
        {
            var state = Beside(Round(Begin()));
            state = Round(state.WithEnemy(0, state.Enemies[0].Body with { Stalled = true }));
            Assert.That(state.Enemies[0].ExecutedActions, Is.EqualTo(new[] { "bolt" }));
            Assert.That(state.Enemies[0].Omen!.ActionId, Is.EqualTo("load"));
            state = Round(state);
            Assert.That(state.Enemies[0].Omen!.ActionId, Is.EqualTo("kick_off"), "loaded, it does what the gap asks for");
        }
    }
}
