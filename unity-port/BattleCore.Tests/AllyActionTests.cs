using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using BattleCore;

namespace BattleCore.Tests
{
    /// <summary>roster §2.15 柳の巫: what one enemy does for another (<see cref="EnemyActionDef.ForAlly"/>).</summary>
    public class AllyActionTests
    {
        private static readonly IRng NoShuffle = new FixedRng(0.9999999);

        private static BattleState Begin(params EnemyDef[] line)
        {
            var filler = Fixtures.Card("filler", face: new Face(Guard: 1), attributes: BattleAttribute.Guard, targets: TargetKind.Self);
            var deck = Enumerable.Range(0, 10).Select(i => new CardInstance("filler-" + i, filler)).ToList();
            var setup = new BattleSetup(line[0], deck, 5 + line.Sum(e => e.Size), MoreEnemies: line.Skip(1).ToList());
            return TurnLoop.BeginPlayerTurn(TurnLoop.Start(setup, NoShuffle).State, NoShuffle).State;
        }

        private static StepResult Act(BattleState state, int unit, string action)
        {
            var enemy = state.Enemies[unit];
            return TurnLoop.EndTurn(state.WithUnit(unit, enemy with { Omen = new Omen(action, EnemyAi.LabelOf(enemy.Def.Actions[action])) }), NoShuffle);
        }

        private static readonly EnemyDef[] Trio = { Enemies.TwigImp, Enemies.PolearmWarped, Enemies.ForestPiper };

        [Test]
        public void TheSong_StrengthensTheOneWithTheMostHp_NotTheSinger()
        {
            var end = Act(Begin(Trio), 2, "willow_song");
            Assert.Multiple(() =>
            {
                Assert.That(end.State.Enemies.Select(e => e.Body.Statuses.Stacks(StatusKind.Empower)), Is.EqualTo(new[] { 0, 1, 0 }));
                Assert.That(end.Events.OfType<StatusApplied>().Single(e => e.Kind == StatusKind.Empower).Unit, Is.EqualTo(1), "the screen puts it on the one that got it");
            });
        }

        [Test]
        public void TheVeil_GuardsTheAlly_ThroughThePlayersNextTurn()
        {
            var plain = TurnLoop.EndTurn(Begin(Trio), NoShuffle).State;
            var end = Act(Begin(Trio), 2, "willow_veil");
            Assert.Multiple(() =>
            {
                Assert.That(end.State.Enemies[1].Body.Guard - plain.Enemies[1].Body.Guard, Is.EqualTo(5));
                Assert.That(end.Events.OfType<GuardGained>().Last(e => e.Amount == 5).Unit, Is.EqualTo(1));
            });
        }

        [Test]
        public void WithTheOthersFallen_AShownSongDoesNothing_AndTheNextOmenIsItsOwn()
        {
            var state = Begin(Trio);
            foreach (int gone in new[] { 0, 1 }) state = state.WithEnemy(gone, state.Enemies[gone].Body with { Hp = 0 });
            var end = Act(state, 2, "willow_song");
            Assert.Multiple(() =>
            {
                Assert.That(end.Events.OfType<StatusApplied>().Where(e => e.Kind == StatusKind.Empower), Is.Empty);
                Assert.That(end.State.Enemies[2].Omen!.ActionId, Is.EqualTo("branch_brush").Or.EqualTo("willow_drift"));
            });
        }
    }
}
