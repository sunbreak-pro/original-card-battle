// A host's fall written as the script (battle_core_v4 §7.5, roster §2.8 / §17.1): the host falls, its parasite
// comes out on a beat of its own, and only then does the parasite's omen show. Runs under `dotnet test`
// (Depiction.Bridge.Tests.csproj) and in Unity's EditMode runner from the same file.
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using NUnit.Framework;

namespace Depiction.Bridge.Tests
{
    public class ParasiteScriptTests
    {
        private static readonly IRng NoShuffle = new FixedRng(0.9999999);

        private static IEnumerable<EnemyDef> Hosts()
        {
            return Enemies.All.Where(e => e.Parasite != null);
        }

        /// <summary>The player beside a host with 1 HP left, 袈裟斬り in hand, on turn 1.</summary>
        private static (BattleState State, CoreScriptWriter Writer) AboutToFall(EnemyDef host)
        {
            var setup = new BattleSetup(host, Cards.BuildDeck(new[] { CardCatalog.KesaCut, CardCatalog.Brace }, 5), 8, StartGap: 0);
            BattleState state = TurnLoop.Start(setup, NoShuffle).State;
            state = state.WithEnemy(0, state.Enemy with { Hp = 1 });
            var writer = new CoreScriptWriter(host);
            writer.Opening(state);
            StepResult begin = TurnLoop.BeginPlayerTurn(state, NoShuffle);
            writer.Write(begin.Events, begin.State);
            return (begin.State, writer);
        }

        [TestCaseSource(nameof(Hosts))]
        public void TheHostFalls_ThenTheParasiteComesOut_ThenItsOmenShows(EnemyDef host)
        {
            var (state, writer) = AboutToFall(host);
            StepResult hit = TurnLoop.PlayCard(state, state.Hand.First(c => c.Def.Id == "kesa_cut").InstanceId, NoShuffle);
            List<DepictionEvent> events = writer.Write(hit.Events, hit.State);

            int fall = events.FindIndex(e => e.Kind == DepictionEventKind.Defeat);
            int emerge = events.FindIndex(e => e.Kind == DepictionEventKind.Emerge);
            Assert.That(fall, Is.GreaterThanOrEqualTo(0), "the host's fall is a beat");
            Assert.That(emerge, Is.EqualTo(fall + 1), "and the parasite comes out next");
            UnitFrame fallen = events[fall].After.Enemy;
            UnitFrame up = events[emerge].After.Enemy;
            DepictionFrame last = events.Last().After;
            Assert.Multiple(() =>
            {
                Assert.That((fallen.ArtId, fallen.Down, fallen.Hp), Is.EqualTo((host.Id, true, 0)), "still the host's figure while it falls");
                Assert.That(events[fall].After.Omen.Visible, Is.False);
                Assert.That(events[fall].After.Hand.SelectMany(face => face.ReachOn), Has.None.True, "no card is offered on a fallen enemy");
                Assert.That(events[fall].After.Outcome, Is.EqualTo(BattleOutcome.Ongoing));

                Assert.That(events[fall].After.Enemies.Count, Is.EqualTo(1), "nobody shows before it comes out");
                Assert.That(events[emerge].After.Enemies.Select(e => (e.Unit.ArtId, e.Unit.Down)), Is.EqualTo(Enumerable.Repeat((host.Parasite.Id, false), host.ParasiteCount)));
                Assert.That(events[emerge].Title, Is.EqualTo(host.Parasite.Name + "が抜け出す"));
                Assert.That((up.ArtId, up.Down, up.Hp, up.HpMax), Is.EqualTo((host.Parasite.Id, false, host.Parasite.MaxHp, host.Parasite.MaxHp)));
                Assert.That(events[emerge].After.Omen.Visible, Is.False, "the omen has a beat of its own");
                Assert.That((events[emerge].After.Enemies[0].Cell, events[emerge].After.Enemies[0].Size), Is.EqualTo((hit.State.Enemy.Cell, 1)));

                Assert.That(last.Omen.Visible, Is.True);
                Assert.That(last.Omen.KindLabel, Is.EqualTo(CoreText.OmenOf(hit.State.Enemies[0].Omen, host.Parasite).KindLabel));
                Assert.That(last.Hand.Any(face => face.ReachOn.Contains(true)), Is.True, "the parasite can be aimed at");
            });
        }

        [TestCaseSource(nameof(Hosts))]
        public void AHostThatBleedsOutInItsOwnTurn_IsWrittenTheSameWay(EnemyDef host)
        {
            var (state, writer) = AboutToFall(host);
            state = state.WithEnemy(0, state.Enemy with { Statuses = StatusSet.Of((StatusKind.Bleed, 2)) });
            StepResult end = TurnLoop.EndTurn(state, NoShuffle);
            List<DepictionEvent> events = writer.Write(end.Events, end.State);

            Assert.That(end.Events.OfType<ParasiteEmerged>().Count(), Is.EqualTo(host.ParasiteCount));
            Assert.That(events.Select(e => e.Kind).Where(k => k == DepictionEventKind.Defeat || k == DepictionEventKind.Emerge),
                Is.EqualTo(new[] { DepictionEventKind.Defeat, DepictionEventKind.Emerge }));
            Assert.That(events.Last().After.Enemy.ArtId, Is.EqualTo(host.Parasite.Id));
        }

        [TestCaseSource(nameof(Hosts))]
        public void AWholeFight_FallsTwice_AndIsWonOnTheSecond(EnemyDef host)
        {
            int won = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var source = new CoreBattleSource(new BattleSetup(host, PrototypeDeck.Build(), 8, PlayerMaxHp: 150), seed, suggestCards: true);
                var kinds = new List<DepictionEventKind>();
                int guard = 0;
                while (!source.Finished && guard++ < 1000)
                {
                    DepictionEvent ev;
                    CardFace face = source.WaitingForPlayer ? DepictionText.Find(source.Frame.Hand, source.SuggestedCardId) : null;
                    if (!source.WaitingForPlayer) ev = source.AdvanceAuto();
                    else if (face != null) source.TryPlay(source.SuggestedCardId, DepictionText.RequiredZone(face.Aim), out ev);
                    else ev = source.EndTurn();
                    kinds.Add(ev.Kind);
                }
                if (source.State.Result != GameResult.Won) continue;
                won++;
                Assert.That(kinds.Count(k => k == DepictionEventKind.Emerge), Is.EqualTo(1), "seed " + seed);
                Assert.That(source.Frame.Enemy.ArtId, Is.EqualTo(host.Parasite.Id), "seed " + seed);
                Assert.That(source.Frame.Enemy.Down, Is.True, "seed " + seed);
            }
            Assert.That(won, Is.GreaterThan(0));
        }
    }
}
