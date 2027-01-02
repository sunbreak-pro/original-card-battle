// The landmarks with an event of their own (encounters_and_rewards_v4.md §5.1), walked to on real woods. No fight is played.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using CommandCore;
using Depiction.Bridge;
using DungeonCore;
using InheritanceCore;
using NUnit.Framework;

namespace Exploration.Bridge.Tests
{
    public class LandmarkTests
    {
        private static Expedition New(ulong seed, int lettersRead = 0, int falls = 0)
        {
            CommandRecord record = CommandRecord.Empty.WithDream(new DreamRecord(light: 4));
            var start = new RunStart
            {
                Seed = seed, PicksGrowth = true, DayAndNight = true, LettersRead = lettersRead, Lantern = CommandGrowth.LanternOf(record),
                MapFor = (profile, layerSeed) =>
                    WildMap.Of(profile, layerSeed, Enumerable.Range(1, falls).Aggregate(new WoodRecord(layerSeed), (wood, fall) => wood.AfterFall(layerSeed + (ulong)fall))),
            };
            return new Expedition(start, PrototypeDeck.Build(), null, null, null, new ExpeditionOptions { Trial = true, StartCommands = record });
        }

        private static void Settle(Expedition ex)
        {
            ExplorationSession s = ex.Session;
            s.StartEntryBattle();
            for (int i = 0; i < 20 && !s.MapIsLive && !s.State.IsOver; i++)
            {
                if (s.InDream) ex.Wake();
                else if (s.HasPendingBattle) { TrialTestKit.Win(ex); ex.CloseResult(); }
                else TrialTestKit.ClearChoices(s);
                ex.CloseResult();
            }
        }

        /// <summary>Walks a wood until <paramref name="met"/> holds or the boss's turn comes; false when it never did.</summary>
        private static bool Walk(Expedition ex, Func<ExplorationSession, bool> met)
        {
            ExplorationSession s = ex.Session;
            Settle(ex);
            for (int i = 0; i < 40 && s.MapIsLive && !ExplorationReducer.BossComes(s.State, s.State.Map.EntryId); i++)
            {
                LayerMap map = s.State.Map;
                int next = s.DoorNode >= 0 ? s.DoorNode
                    : s.State.ReachableUnresolved().Where(id => id != map.BossId).DefaultIfEmpty(map.Neighbours(s.State.CurrentNodeId)[i % map.Neighbours(s.State.CurrentNodeId).Count]).First();
                if (next == map.BossId || !s.Step(next)) return false;
                if (met(s)) return true;
                Settle(ex);
            }
            return false;
        }

        private static Expedition At(EventKind kind, int lettersRead = 0, Func<ExplorationSession, bool> also = null, int falls = 0)
        {
            for (ulong seed = 1; seed < 400; seed++)
            {
                Expedition ex = New(seed, lettersRead, falls);
                if (Walk(ex, s => s.PendingEvent?.Kind == kind && (also == null || also(s)))) return ex;
            }
            throw new AssertionException($"no wood led to {kind}");
        }

        private static IReadOnlyList<string> Deeds(Expedition ex) => ex.Session.Screen().Card.Buttons.Select(b => b.Arg).Where(a => a != null).ToList();

        private static void Do(Expedition ex, string deed)
        {
            Assert.That(Deeds(ex), Has.Member(deed));
            Assert.That(ex.Session.Act(ScreenAction.DoDeed, deed), Is.True);
            Assert.That(ex.Session.HasPendingEvent, Is.False);
            Assert.That(ex.PendingResult?.Kind, Is.EqualTo(ResultCardKind.Event), "what it did is told");
        }

        [Test]
        public void TheSword_TeachesATechniqueForStamina()
        {
            Expedition ex = At(EventKind.StuckSword, also: s => s.State.Stamina >= LandmarkEvents.SwordStamina);
            int stamina = ex.Session.State.Stamina, known = ex.TechniqueRecord.Techniques.Count;
            Do(ex, LandmarkDeeds.Learn);
            Assert.That((ex.Session.State.Stamina, ex.TechniqueRecord.Techniques.Count), Is.EqualTo((stamina - LandmarkEvents.SwordStamina, known + 1)));
        }

        [Test]
        public void APrayerAtTheSword_GuardsTheNextFightAlone()
        {
            Expedition ex = At(EventKind.StuckSword, also: s => s.State.Clock.Moves < 6);
            int light = ex.LanternLight, guard = ex.Commands.Boons?.Guard ?? 0;
            Do(ex, LandmarkDeeds.Pray);
            Assert.That((ex.LanternLight, ex.Commands.Boons.Guard), Is.EqualTo((light - LandmarkEvents.PrayerLight, guard + LandmarkEvents.PrayerGuard)));
            ex.CloseResult();
            Assert.That(Walk(ex, s => s.HasPendingBattle), Is.True);
            TrialTestKit.Win(ex);
            Assert.That(ex.Commands.Boons?.Guard ?? 0, Is.EqualTo(guard));
        }

        [Test]
        public void TheCarvedStone_IsPractisedForATurnOfTheClock()
        {
            Expedition ex = At(EventKind.CarvedStone);
            IReadOnlyList<string> deeds = Deeds(ex);
            Assert.That(deeds, Has.Count.EqualTo(LandmarkEvents.CarvingChoices).And.Unique);
            Assert.That(deeds[0], Is.EqualTo(LandmarkDeeds.Scroll));
            string id = deeds[1].Substring(LandmarkDeeds.Follow.Length);
            ex.TechniqueRecord.Practice.TryGetValue(id, out int had);
            int moves = ex.Session.State.Clock.Moves;
            Do(ex, deeds[1]);
            Assert.That((ex.TechniqueRecord.Practice[id], ex.Session.State.Clock.Moves), Is.EqualTo((had + LandmarkEvents.CarvingUses, moves + 1)));
        }

        private static int ScrollsOf(Expedition ex) => ex.TechniqueRecord.Found.Count + ex.TechniqueRecord.Hints.Count;

        [Test]
        public void TheCarvedStone_GivesAPartOfAScroll_ForATurnOfTheClock()
        {
            Expedition ex = At(EventKind.CarvedStone);
            int had = ScrollsOf(ex), moves = ex.Session.State.Clock.Moves;
            Do(ex, LandmarkDeeds.Scroll);
            Assert.That((ScrollsOf(ex), ex.Session.State.Clock.Moves), Is.EqualTo((had + 1, moves + 1)));
            Assert.That(ex.Session.Events.Last().Lines.Single(), Does.Contain("伝書「").And.Contain("→"));
        }

        [Test]
        public void TheHeavyChest_HoldsAWholeScroll_BesideItsTechnique()
        {
            Expedition ex = At(EventKind.HeavyChest);
            Assert.That(ex.Session.Screen().Card.Lines, Has.Some.Contains("伝書 1 つ"));
            int had = ex.TechniqueRecord.Found.Count, known = ex.TechniqueRecord.Techniques.Count;
            Assert.That(ex.Session.Act(ScreenAction.AcceptEvent), Is.True);
            Assert.That((ex.TechniqueRecord.Found.Count, ex.TechniqueRecord.Techniques.Count), Is.EqualTo((had + 1, known + 1)));
            Assert.That(ex.Session.Events.Last().Lines, Has.Some.StartsWith("伝書「"));
        }

        [Test]
        public void TheTentsBags_HoldAPartOfAScroll()
        {
            Expedition ex = At(EventKind.LeftTent);
            int had = ScrollsOf(ex);
            Do(ex, LandmarkDeeds.Search);
            Assert.That(ScrollsOf(ex), Is.EqualTo(had + 1));
        }

        [Test]
        public void TheWolf_PutsAnEliteOnTheMap_WhichIsTheOneMetThere()
        {
            Expedition ex = At(EventKind.WolfStatue, also: s => s.Screen().Card.Buttons.Any(b => b.Arg == LandmarkDeeds.Gaze));
            ExplorationSession s = ex.Session;
            var known = s.State.Map.Nodes.Where(n => s.IsKnown(n.Id)).Select(n => n.Id).ToList();
            Do(ex, LandmarkDeeds.Gaze);
            MapNode elite = s.State.Map.Nodes.Single(n => s.IsKnown(n.Id) && !known.Contains(n.Id));
            Assert.That((elite.Kind, s.IsRemembered(elite.Id)), Is.EqualTo((NodeKind.Elite, false)));
            Assert.That(s.EncounterOf(elite), Is.Not.Null);
            Assert.That(s.Screen().Node(elite.Id).Seen, Is.True);
        }

        [Test]
        public void LeavingTheWolfQuietly_MeetsNoEnemyAtTheNextNewPlace([Range(1, 12)] int nth)
        {
            int left = nth;
            Expedition ex = At(EventKind.WolfStatue, also: s => NewNext(s).Count > 0 && --left <= 0);
            Do(ex, LandmarkDeeds.TurnAway);
            ex.CloseResult();
            ExplorationSession s = ex.Session;
            s.Step(NewNext(s)[0]);
            Assert.That(s.HasPendingBattle, Is.False);
        }

        private static List<int> NewNext(ExplorationSession s) =>
            s.State.ReachableUnresolved().Where(id => s.State.Map.Node(id).Kind == NodeKind.Unknown && !ExplorationReducer.BossComes(s.State, id)).ToList();

        [Test]
        public void TheTentsLetters_GoOnFromLifeToLife_AndEnd()
        {
            for (int read = 0; read < LandmarkDeeds.Letters.Count; read++)
            {
                Expedition ex = At(EventKind.LeftTent, read);
                Do(ex, LandmarkDeeds.Read);
                EventOutcome done = ex.Session.Events.Last();
                Assert.That(done.Lines, Is.EqualTo(new[] { LandmarkDeeds.LetterRead(read + 1), LandmarkDeeds.Letters[read] }));
                Assert.That(LandmarkDeeds.IsLetter(done.Name, done.Summary), Is.True);
            }
            Assert.That(Deeds(At(EventKind.LeftTent, LandmarkDeeds.Letters.Count)), Is.EqualTo(new[] { LandmarkDeeds.Search }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SearchingTheTent_FindsAnItem_AndMayBringAFight(bool fight)
        {
            for (ulong seed = 1; seed < 400; seed++)
            {
                Expedition ex = New(seed);
                ExplorationSession s = ex.Session;
                if (!Walk(ex, x => x.PendingEvent?.Kind == EventKind.LeftTent)) continue;
                int node = s.PendingEvent.NodeId, held = s.State.Loadout.Consumables.Count;
                Do(ex, LandmarkDeeds.Search);
                if (s.HasPendingBattle != fight) continue;
                Assert.That(s.State.Loadout.Consumables.Count + s.PendingFound.Count, Is.EqualTo(held + 1));
                Assert.That(s.State.Map.Record.KindAt(node), Is.EqualTo(NodeKind.Event), "the tent is there after a fall");
                if (!fight) return;
                Assert.That(ex.HandIn().Kind, Is.EqualTo(NodeKind.Battle));
                TrialTestKit.Win(ex);
                Assert.That((s.HasPendingBattle, ex.Reward != null), Is.EqualTo((false, true)));
                return;
            }
            Assert.Fail("no such tent");
        }

        [Test]
        public void TheOwl_ShowsTheBosssPlace_ByNightOnly()
        {
            Expedition ex = At(EventKind.OwlStatue);
            ExplorationSession s = ex.Session;
            int boss = s.State.Map.BossId, light = ex.LanternLight;
            Assert.That(s.IsKnown(boss), Is.False);
            Do(ex, LandmarkDeeds.Wake);
            Assert.That((s.IsKnown(boss), ex.LanternLight), Is.EqualTo((true, light - LandmarkEvents.OwlLight)));
            WildPlace owl = s.State.Map.Wood.Places.First(p => p.Mark == 14);
            Assert.That((LandmarkEvents.At(owl, night: false), LandmarkEvents.At(owl, night: true)), Is.EqualTo(((EventKind?)null, (EventKind?)EventKind.OwlStatue)));
        }

        [Test]
        public void EveryLandmarkEventCanBeLeft_AndHasItsWords([Range(0, 2)] int falls)
        {
            foreach (EventKind kind in Enum.GetValues(typeof(EventKind)).Cast<EventKind>().Where(LandmarkEvents.IsOne))
            {
                Expedition ex = At(kind, falls: falls);
                Assert.That(ex.Session.State.Map.Wood.Shifts, Is.EqualTo(falls));
                Assert.That(ex.Session.Act(ScreenAction.AcceptEvent), Is.False);
                Assert.That(ex.Session.Act(ScreenAction.DoDeed, "nothing"), Is.False);
                ScreenCard card = ex.Session.Screen().Card;
                Assert.That((card.Title, card.Buttons.Last().Action), Is.EqualTo((ExplorationText.EventName(kind), ScreenAction.DeclineEvent)));
                Assert.That(ex.Session.Act(ScreenAction.DeclineEvent), Is.True);
                Assert.That(ex.Session.Events.Last().Accepted, Is.False);
                Assert.That(ex.Session.Screen().Node(ex.Session.State.CurrentNodeId).Lines, Is.Not.Empty);
            }
        }

        [Test, Explicit("prints how often each is met")]
        public void HowOften()
        {
            var met = new Dictionary<EventKind, int>();
            for (ulong seed = 1; seed <= 400; seed++)
            {
                Walk(New(seed), s => { if (s.PendingEvent != null) met[s.PendingEvent.Kind] = met.TryGetValue(s.PendingEvent.Kind, out int n) ? n + 1 : 1; return false; });
            }
            TestContext.Out.WriteLine(string.Join(" ", met.OrderBy(m => m.Key).Select(m => $"{m.Key} {m.Value / 400f:0.00}")));
        }
    }
}
