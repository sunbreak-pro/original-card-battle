// The trial's entry battle waits on the player's press (#1104), seen from the game's side: the shared header offers its
// buttons while the map waits, the press goes into no save (a reload waits on it again), and the paths no player presses
// (the walks, a replay) still start the encounter without it.
using Exploration;
using Exploration.Bridge;
using InheritanceCore;
using NUnit.Framework;
using static Trial.Bridge.Tests.LifeTestKit;

namespace Trial.Bridge.Tests
{
    public sealed class EntryWaitTests
    {
        [SetUp]
        public void ResetShared() => ReplayTable.ResetShared();

        [TearDown]
        public void ResetSharedAfter() => ReplayTable.ResetShared();

        private static Expedition TrialLife(ulong seed)
        {
            LifeStart ls = Inheritance.StartLife(Inheritance.NewLineage(seed));
            return Life.LifeSetup(Clone(Life.MakeStart(ls, Departure(ls)))).Expedition;
        }

        // The explore scene's band: HeaderContent.ForExplore from the screen (ExploreScene.Band's HeaderOf).
        private static HeaderContent HeaderOf(ExplorationScreen s, int deck) => HeaderContent.ForExplore(s.LayerTitle,
            HeaderCalendar.Of(s.DaysLeft, s.CalendarFrozen, s.CalendarNote), s.Hp, s.MaxHp, s.Stamina, s.MaxStamina, deck,
            s.CanOpenCards, s.CanOpenSettings);

        [Test]
        public void WhileTheEntryWaits_TheHeadersCardsJournalAndSettingsTakeAPress()
        {
            Expedition raw = TrialLife(31);
            RecordedExpedition ex = Recorder.RecordExpedition(raw);
            Assert.That(ex.Session.Trial, Is.True);
            Assert.That(ex.Session.AwaitsEntryBattle, Is.True);

            HeaderContent waiting = HeaderOf(ex.Session.Screen(), ex.Deck.Count);
            Assert.That(waiting.OwnedCards.Pressable, Is.True);
            Assert.That(waiting.Journal.Pressable, Is.True);
            Assert.That(waiting.Settings.Pressable, Is.True);

            Assert.That(ex.Session.StartEntryBattle(), Is.True);
            HeaderContent fighting = HeaderOf(ex.Session.Screen(), ex.Deck.Count);
            Assert.That(fighting.OwnedCards.Pressable, Is.False, "a begun battle shuts the cards (§6.2)");
            Assert.That(fighting.Settings.Pressable, Is.False);
            Assert.That(fighting.Journal.Pressable, Is.True);
        }

        [Test]
        public void ThePress_IsNotLogged_AndAReplayWaitsOnItAgain()
        {
            Expedition raw = TrialLife(31);
            RecordedExpedition ex = Recorder.RecordExpedition(raw);
            Assert.That(ex.Session.Toggle(Overlay.Journal), Is.True);
            int calls = ex.Log.Calls;
            Assert.That(ex.Session.StartEntryBattle(), Is.True);
            Assert.That(ex.Log.Calls, Is.EqualTo(calls), "the press is the screen's only");
            Assert.That(ex.Session.AwaitsEntryBattle, Is.False);

            Expedition again = TrialLife(31);
            Recorder.Replay(again, Saved(ex.Log));
            Assert.That(again.Session.OpenOverlay, Is.EqualTo(Overlay.Journal), "the logged call replayed");
            Assert.That(again.Session.AwaitsEntryBattle, Is.True, "the reload comes back to the map waiting on the press");
        }

        // The explore scene's Proceed lets the reload wait only while no encounter is under way: a replayed encounter
        // (a reload in the middle of a run of fights) has Battle set and the session still waiting, which is when the scene
        // lets the wait go and fights on at once.
        [Test]
        public void AReplayedLog_KeepsTheEncounterItBegan_AndTheWaitThatTheSceneLetsGo()
        {
            RecordedExpedition ex = Recorder.RecordExpedition(TrialLife(31));
            LifeLog beforeThePress = Saved(ex.Log);
            Assert.That(ex.Session.StartEntryBattle(), Is.True);
            Assert.That(ex.StartEncounter(), Is.Not.Null);

            Expedition waiting = TrialLife(31);
            Recorder.Replay(waiting, beforeThePress);
            Assert.That(waiting.Battle, Is.Null, "no encounter was begun before the press");
            Assert.That(waiting.Session.AwaitsEntryBattle, Is.True, "so the map waits on the press");

            Expedition begun = TrialLife(31);
            Recorder.Replay(begun, Saved(ex.Log));
            Assert.That(begun.Battle, Is.Not.Null, "the replay brings the begun encounter back");
            Assert.That(begun.Session.AwaitsEntryBattle, Is.True, "the press was not logged, so the scene finds both and fights on");
        }

        [Test]
        public void TheUnattendedPaths_StartTheEncounter_WithoutThePress()
        {
            RecordedExpedition ex = Recorder.RecordExpedition(TrialLife(31));
            Assert.That(ex.Session.AwaitsEntryBattle, Is.True);
            RecordedBattle battle = ex.StartEncounter();
            Assert.That(battle, Is.Not.Null, "the encounter starts whether or not the entry was pressed");
            EndEveryFightWon(battle);
            ex.Return();
            Assert.That(ex.Session.HasPendingBattle, Is.False);
            Assert.That(ex.Session.AwaitsEntryBattle, Is.False);
        }

        private static void EndEveryFightWon(RecordedBattle battle)
        {
            while (!battle.Over)
            {
                RecordedSource src = battle.StartNext(true);
                Fight(src);
                battle.Finish(src);
            }
        }
    }
}
