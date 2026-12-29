using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCore;
using NUnit.Framework;

namespace Exploration.Tests
{
    [TestFixture]
    public class WildSessionTests
    {
        private static ExplorationSession Enter(ulong seed, bool trial = true)
        {
            var session = new ExplorationSession(new RunStart
            {
                Seed = seed,
                Trial = trial,
                MapFor = (profile, layerSeed) => WildMap.Has(profile.Layer) ? WildMap.Of(profile.Layer, layerSeed) : MapGenerator.Generate(profile.MapSpec, layerSeed),
            });
            session.StartEntryBattle();
            Clear(session);
            return session;
        }

        /// <summary>Wins and answers whatever waits, so the map is live again.</summary>
        private static void Clear(ExplorationSession s)
        {
            for (int i = 0; i < 20 && !s.MapIsLive && !s.State.IsOver; i++)
            {
                if (s.HasPendingBattle) s.Act(ScreenAction.WinBattle);
                else if (s.HasPendingEvent) s.Act(ScreenAction.AcceptEvent);
                else if (s.HasPendingFound) s.Act(ScreenAction.LeaveFound);
                else if (s.HasPendingSurvey) s.Act(ScreenAction.ChooseSurvey, s.SurveyChoices[0]);
                else if (s.TrainingWaiting) s.PutOffTraining();
                else return;
            }
        }

        private static readonly int[] West = { 1, 3, 7, 12, 17 };

        private static IEnumerable<ExplorationSession> Walked(int seeds)
        {
            for (ulong seed = 1; seed <= (ulong)seeds; seed++)
            {
                ExplorationSession s = Enter(seed);
                foreach (int id in West)
                {
                    Assert.That(s.Step(id), Is.True, $"seed {seed} place {id}");
                    if (s.DoorNode == id) Assert.That(s.Step(id), Is.True);
                    Clear(s);
                    yield return s;
                }
            }
        }

        [Test]
        public void AStepShowsWhatThePlaceHolds_AndNothingElse()
        {
            foreach (ExplorationSession s in Walked(20))
            {
                int known = s.State.Map.Nodes.Count(n => n.Kind != NodeKind.Unknown);
                Assert.That(known, Is.EqualTo(s.Walk.Count + 1), "the places walked and the boss");
                Assert.That(s.Walk.Select(w => w.Kind), Has.None.EqualTo(NodeKind.Unknown));
            }
        }

        [Test]
        public void TheSameWalkFindsTheSameThings()
        {
            var first = Walked(8).Select(s => string.Join(",", s.State.Map.Nodes.Select(n => n.Kind))).ToList();
            Assert.That(Walked(8).Select(s => string.Join(",", s.State.Map.Nodes.Select(n => n.Kind))), Is.EqualTo(first));
        }

        [Test]
        public void AFoundRestWaitsAtItsDoorForTheChoice()
        {
            for (ulong seed = 1; seed <= 300; seed++)
            {
                ExplorationSession s = Enter(seed);
                foreach (int id in West)
                {
                    int days = s.State.DaysLeft, at = s.State.CurrentNodeId;
                    s.Step(id);
                    if (s.DoorNode != id) { Clear(s); continue; }
                    Assert.That(s.State.DaysLeft, Is.EqualTo(days), "no day passes at the door");
                    Assert.That(s.State.CurrentNodeId, Is.EqualTo(at));
                    ExplorationScreen screen = s.Screen();
                    Assert.That(screen.Nodes.Where(n => n.Options.Count > 0).Select(n => n.Id), Is.EqualTo(new[] { id }));
                    Assert.That(screen.Node(id).Options.Count, Is.EqualTo(2));
                    Assert.That(screen.Edges.Count(e => e.Lit), Is.EqualTo(1));
                    foreach (int other in s.State.Map.Nodes.Select(n => n.Id).Where(n => n != id)) Assert.That(s.Step(other), Is.False);
                    Assert.That(s.Step(id, RestChoice.Train), Is.True);
                    Assert.That(s.State.CurrentNodeId, Is.EqualTo(id));
                    Assert.That(s.DoorNode, Is.EqualTo(-1));
                    return;
                }
            }
            Assert.Fail("no rest was found");
        }

        [Test]
        public void TheFightMetIsTheFightThePreviewNames()
        {
            foreach (ExplorationSession s in Walked(20))
                foreach (WildStep step in s.Walk.Where(w => w.Kind.IsCombat()))
                    Assert.That(s.EncounterOf(s.State.Map.Node(step.NodeId)).EnemyIds, Is.EqualTo(step.Enemies));
        }

        [Test]
        public void ThePlacesStandOnTheirPaintedLandmarks()
        {
            ExplorationScreen screen = Enter(3).Screen();
            foreach (NodePanel n in screen.Nodes)
            {
                MapPoint at = WildLook.PlaceAt(1, n.Id);
                Assert.That(MapLayout.AreaCentreX + MapLayout.OffsetX(n.X), Is.EqualTo(at.X).Within(0.01f));
                Assert.That(MapLayout.AreaCentreY + MapLayout.OffsetY(n.Y), Is.EqualTo(at.Y).Within(0.01f));
            }
            Assert.That(screen.Edges.Select(e => e.Path), Has.None.Null);
            foreach (WildPlace p in WildMap.Places(1)) Assert.That(() => WildText.MarkName(WildLook.MarkAt(1, p.Id)), Throws.Nothing);
            Assert.That(screen.Art, Is.Not.Null);
        }

        [Test]
        public void NoRoomLiesOverAnother()
        {
            IReadOnlyList<WildPlace> places = WildMap.Places(1);
            float reach = (WildLook.Target(NodeKind.Boss) + WildLook.Target(NodeKind.Unknown)) / 2f;
            foreach (WildPlace a in places)
                foreach (WildPlace b in places.Where(b => b.Id > a.Id))
                {
                    MapPoint p = WildLook.PlaceAt(1, a.Id), q = WildLook.PlaceAt(1, b.Id);
                    Assert.That(Math.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Y - q.Y) * (p.Y - q.Y)), Is.GreaterThan(reach), $"{a.Id} and {b.Id}");
                }
        }

        [Test]
        public void AnUnknownPlaceSaysNoKindAndNoNumberOfItsChances()
        {
            ExplorationScreen screen = Enter(3).Screen();
            NodePanel next = screen.Node(1);
            Assert.That(next.Kind, Is.EqualTo(NodeKind.Unknown));
            Assert.That(next.KindLabel, Is.EqualTo("古い井戸"));
            Assert.That(next.Lines, Is.EqualTo(new[] { "茸が多い。食べ物の匂いがする" }));
            foreach (SignRow row in screen.Signs) Assert.That((row.Text + row.Cause).Any(char.IsDigit), Is.False);
        }

        [TestCase(604f)]
        [TestCase(460f)]
        [TestCase(380f)]
        public void ThePanelKeepsItsLinesInside(float panelH)
        {
            for (int signs = 1; signs <= 5; signs++)
                for (int walk = 1; walk <= 21; walk++)
                {
                    (int s, int w) = WildSheet.Fit(panelH, signs, walk);
                    Assert.That(w, Is.GreaterThanOrEqualTo(1));
                    Assert.That(s, Is.GreaterThanOrEqualTo(1));
                    float used = 2f * MapSheet.Pad + 2f * (MapSheet.HeadingLine + MapSheet.HeadingGap) + 2f * WildSheet.RuleGap + s * WildSheet.SignH + w * WildSheet.WalkRowH;
                    Assert.That(used, Is.LessThanOrEqualTo(panelH));
                }
        }
    }
}
