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
                else if (s.HasPendingEvent && !s.Act(ScreenAction.AcceptEvent)) s.Act(ScreenAction.DeclineEvent); // a shrine with nothing to offer
                else if (s.HasPendingFound) s.Act(ScreenAction.LeaveFound);
                else if (s.HasPendingSurvey) s.Act(ScreenAction.ChooseSurvey, s.SurveyChoices[0]);
                else if (s.TrainingWaiting) s.PutOffTraining();
                else return;
            }
        }

        /// <summary>A neighbour not entered yet and not the boss, or the way back when there is none.</summary>
        private static int Onward(ExplorationSession s)
        {
            LayerMap map = s.State.Map;
            IReadOnlyList<int> next = map.Neighbours(s.State.CurrentNodeId);
            foreach (int id in next)
                if (!s.State.HasResolved(id) && map.Node(id).Kind != NodeKind.Boss) return id;
            return next[0];
        }

        private static ExplorationSession Again(ulong seed, WoodRecord record)
        {
            var s = new ExplorationSession(new RunStart
            {
                Seed = seed, Trial = true,
                MapFor = (profile, layerSeed) => WildMap.Has(profile.Layer) ? WildMap.Of(profile.Layer, layerSeed, record) : MapGenerator.Generate(profile.MapSpec, layerSeed),
            });
            s.StartEntryBattle();
            Clear(s);
            return s;
        }

        internal static IEnumerable<ExplorationSession> Walked(int seeds)
        {
            for (ulong seed = 1; seed <= (ulong)seeds; seed++)
            {
                ExplorationSession s = Enter(seed);
                for (int n = 0; n < 5; n++)
                {
                    int id = Onward(s);
                    Assert.That(s.Step(id), Is.True, $"seed {seed} place {id}");
                    if (s.DoorNode >= 0) Assert.That(s.Step(s.DoorNode), Is.True);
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
                for (int n = 0; n < 5; n++)
                {
                    int id = Onward(s);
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
        public void TheShrineTakesAnOfferForACardOrAPage_OrNothing()
        {
            var given = new HashSet<string>();
            for (ulong seed = 1; seed <= 40 && given.Count < 2; seed++)
            {
                ExplorationSession s = Enter(seed);
                int shrine = s.State.Map.Wood.Places.First(p => p.Scene == EventKind.Shrine).Id;
                while (!s.HasPendingEvent || s.PendingEvent.Kind != EventKind.Shrine)
                {
                    if (s.HasPendingEvent || s.HasPendingBattle) Clear(s);
                    int next = TowardOf(s.State.Map, s.State.CurrentNodeId, shrine);
                    Assert.That(s.Step(next), Is.True);
                    if (s.DoorNode >= 0) s.Step(s.DoorNode);
                    if (s.HasPendingBattle) Clear(s);
                }
                string id = seed % 2 == 0 ? "haidama" : "koi_hoshiniku";
                int slot = s.State.Loadout.Consumables.Count;
                if (slot == RunLoadout.ConsumableSlots) continue;
                Assert.That(s.Act(ScreenAction.AcceptEvent), Is.False);
                s.TakeConsumable(TrialItems.Consumable(id));
                ScreenCard card = s.Screen().Card;
                Assert.That(card.Buttons.Last().Action, Is.EqualTo(ScreenAction.DeclineEvent));
                int days = s.State.DaysLeft, stamina = s.State.MaxStamina;
                Assert.That(s.Act(ScreenAction.OfferItem, slot.ToString()), Is.True);
                Assert.That((s.State.DaysLeft, s.State.MaxStamina), Is.EqualTo((days, stamina)));
                Assert.That(s.State.Loadout.Consumables.Count, Is.EqualTo(slot));
                Assert.That(s.Events.Last().Record[0], Is.EqualTo(ExplorationText.ItemName(id) + "を供えた"));
                given.Add(id);
            }
            Assert.That(given, Is.SupersetOf(new[] { "haidama", "koi_hoshiniku" }));
        }

        private static int TowardOf(LayerMap map, int from, int to)
        {
            var back = new Dictionary<int, int> { [to] = to };
            var open = new Queue<int>(back.Keys);
            while (open.Count > 0)
            {
                int at = open.Dequeue();
                foreach (int n in map.Neighbours(at)) if (!back.ContainsKey(n)) { back[n] = at; open.Enqueue(n); }
            }
            return back[from];
        }

        [Test]
        public void TheFightMetIsTheFightThePreviewNames()
        {
            foreach (ExplorationSession s in Walked(20))
                foreach (WildStep step in s.Walk.Where(w => w.Kind.IsCombat()))
                    Assert.That(s.EncounterOf(s.State.Map.Node(step.NodeId)).EnemyIds, Is.EqualTo(step.Enemies));
        }

        [Test]
        public void TheFirstWalkSeesTheGateTheScenesAndTheWaysOn()
        {
            for (ulong seed = 1; seed <= 40; seed++)
            {
                ExplorationSession s = Enter(seed);
                ExplorationScreen screen = s.Screen();
                int[] scenes = s.State.Map.Wood.Places.Where(p => p.Scene != null).Select(p => p.Id).ToArray();
                Assert.That(screen.Nodes.Where(n => n.Seen).Select(n => n.Id), Is.EqualTo(new[] { 0 }.Concat(scenes)));
                NodePanel near = screen.Nodes.Single(n => n.Seen && n.Standing == NodeStanding.Reachable && s.State.Map.Neighbours(0).Contains(n.Id));
                foreach (NodePanel cut in screen.Nodes.Where(n => n.Seen && n.Standing == NodeStanding.Reachable && n != near))
                    Assert.That((scenes.Contains(cut.Id), cut.Beckons, cut.Note), Is.EqualTo((true, true, WildText.SceneCutNote)));
                WildWay toScene = s.State.Map.Wood.WayTo(0, near.Id);
                Assert.That(near.Beckons && near.Options.Count == 1, Is.True);
                Assert.That(near.KindLabel, Does.StartWith(WildText.WayName(toScene) + "の").And.EndWith("へ"));
                foreach (int id in scenes)
                {
                    Assert.That(screen.Node(id).Kind, Is.EqualTo(NodeKind.Unknown));
                    Assert.That(string.Concat(screen.Node(id).Detail), Does.Not.Contain("宝箱").And.Not.Contain("食事"), "what is hidden there is not told");
                }
                NodePanel[] ways = screen.Nodes.Where(n => n.Way.HasValue).ToArray();
                Assert.That(ways.Select(n => n.Way.Value), Is.EquivalentTo(Enum.GetValues(typeof(WildWay)).Cast<WildWay>().Where(w => w != toScene)));
                Assert.That(ways.All(n => n.Beckons && n.Options.Count > 0), Is.True);
                Assert.That(ways.Select(n => n.KindLabel), Has.All.Matches<string>(t => t.Length == 2 && t[1] == 'へ'));
                Assert.That(screen.Edges.Where(e => e.Shown).Select(e => e.To), Is.EquivalentTo(s.State.Map.Reach(0).Where(scenes.Contains)), "only the ways to the scenes near by");
                Assert.That(screen.Nodes.All(n => n.Branches.Count == 0), Is.True, "nobody strays out of the gate");
                Assert.That(screen.Blocks, Is.Empty);
                Assert.That(screen.ShowsDepths, Is.False);
                Assert.That(screen.Art, Is.Not.Null);
            }
        }

        [Test]
        public void APlaceComesOnTheMapWhenItIsEntered()
        {
            foreach (ExplorationSession s in Walked(20))
            {
                ExplorationScreen screen = s.Screen();
                Assert.That(screen.Nodes.Where(n => n.Seen && !s.IsScene(n.Id)).Select(n => n.Id), Is.EquivalentTo(s.Walk.Select(w => w.NodeId)));
                Assert.That(screen.Nodes.Where(n => n.Seen).Any(n => n.Way.HasValue || n.Remembered), Is.False);
                NodePanel here = screen.Node(s.State.CurrentNodeId);
                foreach (NodePanel n in screen.Nodes.Where(n => n.Way.HasValue))
                {
                    float dx = n.SpotX - here.X, dy = n.SpotY - here.Y;
                    Assert.That(n.Way.Value, Is.EqualTo(Math.Abs(dx) > Math.Abs(dy) * 0.5f ? dx > 0 ? WildWay.East : WildWay.West : dy > 0 ? WildWay.North : WildWay.South));
                }
                foreach (EdgeLine e in screen.Edges) Assert.That(e.Shown, Is.EqualTo(screen.Node(e.From).Seen && screen.Node(e.To).Seen && new[] { e.From, e.To }.All(id => s.IsKnown(id) || e.From == here.Id || e.To == here.Id)));
            }
        }

        [Test]
        public void ASceneEnteredForTheFirstTimeHoldsItsOwnEvent_AndIsDrawnAnewOnTheNextWalk()
        {
            var later = new HashSet<NodeKind>();
            for (ulong seed = 1; seed <= 40; seed++)
            {
                ExplorationSession s = Enter(seed);
                WildPlace scene = s.State.Map.Wood.Places.First(p => p.Scene != null);
                Assert.That(s.Step(scene.Id), Is.True);
                Clear(s);
                Assert.That(s.Walk.Last().Event, Is.EqualTo(scene.Scene));
                Assert.That(s.IsScene(scene.Id), Is.False);

                ExplorationSession next = Again(seed + 1000, new WoodRecord(s.Wood.Seed, s.Wood.Seen));
                Assert.That(next.IsRemembered(scene.Id), Is.True);
                next.Step(scene.Id);
                later.Add(next.State.Map.Node(scene.Id).Kind);
            }
            Assert.That(later, Has.Member(NodeKind.Battle));
        }

        [Test]
        public void EveryEventFitsTheLandmarkItIsMetAt()
        {
            var fits = new Dictionary<EventKind, string[]>
            {
                [EventKind.Spring] = new[] { "古い井戸", "屋根つきの井戸", "獣の口の水場", "岩に囲まれた池", "小さな泉", "木立の泉", "葦の池", "小川", "曲がった小川" },
                [EventKind.HeavyChest] = new[] { "割れた大岩", "壊れた荷車", "岩の洞", "苔の岩", "低い崖", "倒れた木" },
                [EventKind.StrangeMeal] = new[] { "茸の生えた切り株", "茸の輪", "茸の生えた倒木", "草地", "シダの茂み" },
                [EventKind.Shrine] = new[] { "古い祠" },
            };
            int landmarks = 0;
            foreach (ExplorationSession s in Walked(60))
                foreach (WildStep step in s.Walk.Where(w => w.Kind == NodeKind.Event))
                {
                    WildPlace place = s.State.Map.Wood.Place(step.NodeId);
                    Assert.That(fits[step.Event.Value], Has.Member(WildText.MarkName(WildLook.MarkOf(place))));
                    if (place.Scene == null) landmarks++;
                }
            Assert.That(landmarks, Is.Positive, "events are met at landmarks too, not only at scenes");
        }

        [Test]
        public void NothingOnTheMapLiesOverAnotherOrLeavesThePaper()
        {
            for (ulong seed = 0; seed < 300; seed++)
            {
                Wood wood = Wood.Grow(seed);
                var at = wood.Places.Select(WildLook.PlaceAt).ToList();
                for (int a = 0; a < at.Count; a++)
                {
                    float half = WildLook.Target(NodeKind.Boss) / 2f;
                    Assert.That(at[a].X, Is.InRange(half, StrataLayout.DetailLeft - WildLook.Target(NodeKind.Unknown) / 2f + 16f));
                    Assert.That(at[a].Y, Is.InRange(StrataLayout.StageTop + WildLook.WalkerUp + 20f, StrataLayout.StageBottom - half));
                    for (int b = a + 1; b < at.Count; b++)
                        Assert.That(Math.Max(Math.Abs(at[a].X - at[b].X), Math.Abs(at[a].Y - at[b].Y)), Is.GreaterThan((WildLook.Target(NodeKind.Boss) + WildLook.Target(NodeKind.Unknown)) / 2f), $"seed {seed}: {a} and {b}");
                    Assert.That(() => WildText.MarkName(WildLook.MarkOf(wood.Places[a])), Throws.Nothing);
                }
            }
        }

        [Test]
        public void AnUnknownPlaceSaysNoKindAndNoNumberOfItsChances()
        {
            ExplorationScreen screen = Enter(3).Screen();
            foreach (NodePanel next in screen.Nodes.Where(n => n.Way.HasValue))
            {
                Assert.That(next.Kind, Is.EqualTo(NodeKind.Unknown));
                Assert.That(next.Lines.Count, Is.EqualTo(1), "a path that ends there is not told");
                Assert.That(next.Note, Is.EqualTo(WildText.WayNote));
            }
            Assert.That(screen.Signs[0].Text, Does.StartWith("大きな気配が、入口の門から見て"));
            foreach (SignRow row in screen.Signs) Assert.That((row.Text + row.Cause).Any(char.IsDigit), Is.False);
        }

        [TestCase(0, 3, "西")]
        [TestCase(6, 1, "東")]
        [TestCase(5, 0, "北東")]
        [TestCase(3, 4, "南")]
        [TestCase(1, 4, "南西")]
        public void TheSignNamesTheWayOfTheBoss(int x, int y, string way)
        {
            Wood wood = Enumerable.Range(0, 5000).Select(i => Wood.Grow((ulong)i)).First(w => w.Places[WoodPlan.First.PlaceCount - 1].CellX == x && w.Places[WoodPlan.First.PlaceCount - 1].CellY == y);
            Assert.That(WildText.BossSign(wood).Text, Does.Contain("見て" + way + "のほう"));
        }

        [Test]
        public void AHeavyChestAndAFallenEliteShutAPath_AndTheMapSaysSo()
        {
            var blocks = new HashSet<WildBlock>();
            foreach (ExplorationSession s in Walked(60))
            {
                int causes = s.Walk.Count(w => w.Kind == NodeKind.Elite || (w.Event == EventKind.HeavyChest && w.Accepted));
                Assert.That(s.ShutNow.Count, Is.LessThanOrEqualTo(causes));
                Assert.That(s.State.Map.Record.Shut.Count, Is.EqualTo(s.ShutNow.Count));
                if (s.ShutNow.Count == 0) continue;
                ExplorationScreen screen = s.Screen();
                Assert.That(screen.Signs.Take(2).Any(x => x.Text.Contains("ふさがれた")), Is.True);
                Assert.That(screen.Blocks.Count, Is.EqualTo(s.ShutNow.Count));
                foreach (BlockPanel b in screen.Blocks)
                {
                    blocks.Add(b.Shut.Block);
                    Assert.That(screen.Edges.Any(e => e.From == b.Shut.Path.From && e.To == b.Shut.Path.To), Is.False);
                }
            }
            Assert.That(blocks, Is.EquivalentTo(Enum.GetValues(typeof(WildBlock))));
        }

        [Test]
        public void TheWalkSaysWhoWon()
        {
            var said = new List<string>();
            for (ulong seed = 1; seed <= 40; seed++)
            {
                ExplorationSession s = Enter(seed);
                Assert.That(s.Screen().Walk[0].Text, Does.EndWith("を倒した"));
                s.Step(Onward(s));
                if (!s.HasPendingBattle) continue;
                Assert.That(s.Screen().Walk.Last().Text, Does.EndWith("が待っている"));
                s.Act(ScreenAction.FallInBattle);
                IReadOnlyList<WalkRow> walk = s.Screen().Walk;
                Assert.That(walk.Last().Text, Does.EndWith("に倒された"));
                Assert.That(walk[0].Text, Does.EndWith("を倒した"));
                said.Add(walk.Last().Text);
            }
            Assert.That(said, Is.Not.Empty);
        }

        [Test]
        public void AHoundThatWonIsNotToldAsDown()
        {
            const string Down = "獣を狩る走竜を倒した";
            int told = 0;
            for (ulong seed = 1; seed <= 20; seed++)
            {
                ExplorationSession Gate() => new ExplorationSession(new RunStart
                {
                    Seed = seed, Trial = true,
                    MapFor = (profile, layerSeed) => WildMap.Has(profile.Layer) ? WildMap.Of(profile.Layer, layerSeed) : MapGenerator.Generate(profile.MapSpec, layerSeed),
                });
                ExplorationSession lost = Gate(), won = Gate();
                foreach (ExplorationSession s in new[] { lost, won })
                {
                    s.StartEntryBattle();
                    Assert.That(s.Screen().Signs.Select(x => x.Cause), Has.None.EqualTo(Down), "the fight still waits");
                    s.Act(s == lost ? ScreenAction.FallInBattle : ScreenAction.WinBattle);
                }
                Assert.That(lost.Screen().Signs.Select(x => x.Cause), Has.None.EqualTo(Down));
                if (won.Screen().Signs.Any(x => x.Cause == Down)) told++;
            }
            Assert.That(told, Is.GreaterThan(0));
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

        [Test]
        public void AnAimedStoneShowsThePlacesNearby_AndHidesThemAgainWhenPutAway()
        {
            var s = new ExplorationSession(new RunStart
            {
                Seed = 6, Trial = true, Loadout = new RunLoadout(consumables: new[] { TrialItems.Consumable("shirube_no_ishi") }),
                MapFor = (profile, layerSeed) => WildMap.Has(profile.Layer) ? WildMap.Of(profile.Layer, layerSeed) : MapGenerator.Generate(profile.MapSpec, layerSeed),
            });
            s.StartEntryBattle();
            Clear(s);
            Assert.That(s.UseConsumable(0), Is.True);
            NodePanel[] near = s.Screen().Nodes.Where(n => n.Options.Any(o => o.Jump)).ToArray();
            Assert.That(near.Length, Is.GreaterThan(4));
            Assert.That(near.All(n => n.Seen && n.Way == null && n.Kind == NodeKind.Unknown), Is.True);
            foreach (NodePanel n in near)
            {
                WildPlace p = s.State.Map.Wood.Place(n.Id), here = s.State.Map.Wood.Place(0);
                Assert.That(Math.Abs(p.CellX - here.CellX) + Math.Abs(p.CellY - here.CellY), Is.LessThanOrEqualTo(2));
            }
            Assert.That(s.Escape(), Is.True);
            Assert.That(s.Screen().Nodes.Count(n => n.Seen && !s.IsScene(n.Id)), Is.EqualTo(1));
            Assert.That(s.UseConsumable(0), Is.True);
            Assert.That(s.Jump(near[near.Length - 1].Id), Is.True);
            Assert.That(s.IsSeen(near[near.Length - 1].Id), Is.True);
        }

        [Test]
        public void AStoneNeverFindsTheBossUnseen()
        {
            int near = 0;
            for (ulong seed = 1; seed <= 40; seed++)
            {
                ExplorationSession s = Enter(seed);
                int boss = s.State.Map.Nodes.Count - 1;
                WildPlace a = s.State.Map.Wood.Place(0), b = s.State.Map.Wood.Place(boss);
                if (Math.Abs(a.CellX - b.CellX) + Math.Abs(a.CellY - b.CellY) <= 2) near++;
                Assert.That(s.CanLand(boss), Is.False);
            }
            Assert.That(near, Is.Positive);
        }

        [Test]
        public void ALifeThatCameBackWalksTheSameWoodWithWhatItWrote()
        {
            foreach (ExplorationSession s in Walked(20).Where((_, i) => i % 5 == 4))
            {
                WoodRecord record = s.Wood;
                Assert.That(record.Seen.Select(w => (w.NodeId, w.Kind)), Is.EquivalentTo(s.Walk.Select(w => (w.NodeId, w.Kind))));
                ExplorationSession next = Again(900, record);
                ExplorationScreen screen = next.Screen();
                Assert.That(next.State.Map.Wood.Places, Is.EqualTo(s.State.Map.Wood.Places));
                Assert.That(next.State.Map.Record.Shut, Is.EqualTo(record.Shut));
                Assert.That(next.ShutNow, Is.Empty);
                foreach (WildSeen seen in record.Seen.Where(w => w.NodeId != 0))
                {
                    NodePanel panel = screen.Node(seen.NodeId);
                    Assert.That(panel.Seen && panel.Remembered, Is.True);
                    Assert.That(panel.Kind, Is.EqualTo(seen.Kind == NodeKind.Rest ? NodeKind.Rest : NodeKind.Unknown));
                    Assert.That(panel.Note, Is.EqualTo(WildText.RememberedNote(seen.Kind)));
                }
            }
        }

        [Test]
        public void AStrayIsToldBeforeAndAfter_AndCanBeWalkedBack()
        {
            int steps = 0, strays = 0, pulled = 0;
            for (ulong seed = 1; seed <= 200; seed++)
            {
                ExplorationSession s = Enter(seed);
                for (int n = 0; n < 6; n++)
                {
                    int from = s.State.CurrentNodeId, days = s.State.DaysLeft, id = Onward(s);
                    if (s.State.HasResolved(id)) break;
                    NodePanel aimed = s.Screen().Node(id);
                    WildDrift drift = s.DriftTo(id);
                    Assert.That(aimed.Branches.Count, Is.EqualTo(drift.Aside.Count));
                    Assert.That(aimed.Lines.Count(l => l.Contains("道をそれ")), Is.EqualTo(drift.Aside.Count > 0 ? 1 : 0));
                    Assert.That(string.Concat(aimed.Lines).Any(char.IsDigit), Is.False);
                    Assert.That(s.Step(id), Is.True);
                    if (s.DoorNode >= 0) s.Step(s.DoorNode);
                    steps++;
                    Assert.That(s.State.DaysLeft, Is.EqualTo(days - 1), "straying costs no more than the step");
                    if (s.Strayed == null)
                    {
                        Assert.That(s.State.CurrentNodeId, Is.EqualTo(id));
                        Clear(s);
                        continue;
                    }
                    strays++;
                    if (s.Strayed.Pulled) pulled++;
                    Assert.That((s.Strayed.From, s.Strayed.Meant, s.Strayed.Landed), Is.EqualTo((from, id, s.State.CurrentNodeId)));
                    Assert.That(drift.Aside, Has.Member(s.State.CurrentNodeId));
                    Clear(s);
                    if (s.State.IsOver) break;
                    ExplorationScreen screen = s.Screen();
                    Assert.That(screen.Signs[0].Text, Does.Contain("へ進むつもりが、"));
                    Assert.That(screen.Node(from).Options.Count, Is.EqualTo(1), "the way back");
                    Assert.That(screen.Nodes.All(p => p.Branches.Count == 0), Is.True, "never twice running");
                }
            }
            TestContext.Out.WriteLine($"{strays} strays ({pulled} drawn by a scene) in {steps} steps");
            Assert.That(strays / (double)steps, Is.InRange(0.06, 0.25));
            Assert.That(pulled, Is.InRange(1, strays - 1));
        }

        [Test]
        public void AKnownRestIsChosenBeforeTheStep()
        {
            ExplorationSession s = Again(4, new WoodRecord(4, new[] { new WildSeen(1, NodeKind.Rest) }));
            Assert.That(s.Screen().Node(1).Options.Count, Is.EqualTo(2));
            Assert.That(s.Step(1), Is.True);
            Assert.That(s.State.CurrentNodeId, Is.EqualTo(1));
            Assert.That(s.DoorNode, Is.EqualTo(-1));
        }
    }
}
