// The enemies' actions seen one by one (2026-12-29 Koudai-san), and the omens that read them. Runs under `dotnet test`
// (Depiction.Bridge.Tests.csproj) and in Unity's EditMode runner from the same file.
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using NUnit.Framework;

namespace Depiction.Bridge.Tests
{
    public class MoveSightTests
    {
        private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Nothing = new Dictionary<string, IReadOnlyList<string>>();
        private static readonly EnemyDef Foe = Enemies.PolearmWarped;
        private static readonly string[] Moves = Foe.Actions.Keys.ToArray();

        private static OmenSet Shows(string action) =>
            new OmenSet(Actor.Enemy, new Omen(action, new OmenLabel(OmenKind.Attack)), true);

        [Test]
        public void AnActionDone_IsWrittenOnce_AndAnOmenAloneIsNot()
        {
            var sight = new MoveSight(new[] { Foe.Id });
            sight.Read(Shows(Moves[0]));
            Assert.That(sight.Known, Is.Empty, "an omen says what kind comes, not what it is");
            sight.Read(new ActionExecuted(Actor.Enemy, Foe.Actions[Moves[0]], 1));
            sight.Read(new ActionExecuted(Actor.Enemy, Foe.Actions[Moves[0]], 1));
            Assert.That(sight.Known[Foe.Id], Is.EqualTo(new[] { Moves[0] }));
        }

        [Test]
        public void Observe_WritesTheOmenThatStands_AndARestIsNoAction()
        {
            var observe = new CardPlayed(Actor.Player, new CardInstance("observe-0", CardCatalog.Observe), 3);
            var sight = new MoveSight(new[] { Foe.Id });
            sight.Read(Shows(EnemyAi.RestActionId));
            sight.Read(observe);
            Assert.That(sight.Known, Is.Empty);
            sight.Read(Shows(Moves[1]));
            sight.Read(observe);
            Assert.That(sight.Known[Foe.Id], Is.EqualTo(new[] { Moves[1] }));
        }

        [Test]
        public void WhatTheJournalHeld_StaysFirst_AndIsNotChangedInPlace()
        {
            var held = new Dictionary<string, IReadOnlyList<string>> { [Foe.Id] = new[] { Moves[1] } };
            var sight = new MoveSight(new[] { Foe.Id }, held);
            sight.Read(new ActionExecuted(Actor.Enemy, Foe.Actions[Moves[0]], 1));
            Assert.That(sight.Known[Foe.Id], Is.EqualTo(new[] { Moves[1], Moves[0] }));
            Assert.That(held[Foe.Id], Is.EqualTo(new[] { Moves[1] }));
            Assert.That(MoveSight.KnowsAll(Foe.Id, Moves), Is.True);
            Assert.That(MoveSight.KnowsAll(Foe.Id, new[] { Moves[0] }), Is.False);
        }

        [Test]
        public void ThroughABattle_AnOmenShowsWhole_ExactlyWhenItsActionWasSeen()
        {
            var launch = new BattleLaunch
            {
                EnemyId = Foe.Id, FieldCells = 8, Seed = 7, StartHp = 500, PlayerMaxHp = 500,
                Disclosure = OmenDisclosure.Partial, Moves = Nothing,
            };
            CoreBattleSource source = launch.CreateSource();
            int hidden = 0, shown = 0;
            for (int turn = 0; turn < 12 && !source.Finished; turn++)
            {
                while (!source.WaitingForPlayer && !source.Finished) source.AdvanceAuto();
                if (source.Finished) break;
                OmenFrame omen = source.Frame.Enemies[0].Omen;
                if (Foe.Actions.ContainsKey(omen.ActionId))
                {
                    bool seen = source.History.OfType<ActionExecuted>().Any(a => a.Actor == Actor.Enemy && a.Action.Id == omen.ActionId);
                    Assert.That(omen.Disclosure, Is.EqualTo(seen ? OmenDisclosure.Full : OmenDisclosure.Partial), $"turn {turn}: {omen.ActionId}");
                    Assert.That(omen.DetailLines.SequenceEqual(new[] { OmenDisclosure.UnknownLine }), Is.EqualTo(!seen), $"turn {turn}: {omen.ActionId}");
                    if (seen) shown++; else hidden++;
                }
                source.EndTurn();
            }
            Assert.That(hidden, Is.GreaterThan(0));
            Assert.That(shown, Is.GreaterThan(0));
        }

        [Test]
        public void AKnownFirstAction_ShowsItsNumber_BesideAPlanStillUnknown()
        {
            OmenFrame Frame() => new OmenFrame
            {
                Visible = true, KindLabel = "攻撃", ValueText = "8", DetailTitle = "突き", DetailLines = new List<string> { "8" },
                PlanVisible = true, PlanKindLabel = "防御", PlanValueText = "5", PlanDetailTitle = "構え", PlanDetailLines = new List<string> { "5" },
            };
            OmenFrame omen = OmenDisclosure.Apply(Frame(), OmenDisclosure.Partial, true, false);
            Assert.That((omen.ValueText, omen.DetailTitle), Is.EqualTo(("8", "突き")));
            Assert.That((omen.PlanValueText, omen.PlanDetailTitle), Is.EqualTo(("", "防御")));
            omen = OmenDisclosure.Apply(Frame(), OmenDisclosure.Partial, false, true);
            Assert.That((omen.ValueText, omen.PlanValueText), Is.EqualTo(("", "5")));
        }
    }
}
