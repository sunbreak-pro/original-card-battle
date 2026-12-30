// The trial's entry battle waits on the player's press (#1104): a layer entered opens on its map, not on its battle, and
// only the entry can be pressed. The rule is the core's as before: the entry is resolved on arrival, its day is spent,
// and its battle is pending; only the screen waits. Outside trial the old screen still opens on the stand-in battle
// (ExplorationScreenTests.TheEntryBattleCoversTheMapUntilItIsReported).
using System.Linq;
using DungeonCore;
using Exploration;
using NUnit.Framework;
using static Exploration.Tests.TrialTestKit;

namespace Exploration.Tests
{
    public class EntryWaitTests
    {
        [Test]
        public void ALifeOpensOnTheMap_WithOnlyTheEntryToPress()
        {
            var s = Trial(7);
            Assert.That(s.HasPendingBattle, Is.True, "the core reaches the entry and its battle waits, as before");
            Assert.That(s.State.HasResolved(s.State.CurrentNodeId), Is.True, "the entry is resolved on arrival");
            Assert.That(s.State.DaysLeft, Is.EqualTo(Calendar.TotalDays - 1), "its day is spent at once");
            Assert.That(s.AwaitsEntryBattle, Is.True);

            var screen = s.Screen();
            Assert.That(screen.AwaitsEntryBattle, Is.True);
            Assert.That(screen.Card.IsShown, Is.False, "no card covers the map");
            Assert.That(screen.MapIsLive, Is.True);
            Assert.That(screen.Hint, Is.EqualTo(ExplorationScreenBuilder.EntryBattleHint));

            var entry = screen.Node(screen.CurrentNodeId);
            Assert.That(entry.Options.Count, Is.EqualTo(1));
            Assert.That(entry.Options[0].StartsBattle, Is.True);
            Assert.That(entry.Options[0].Label, Is.EqualTo(ExplorationScreenBuilder.EntryBattleLabel));
            Assert.That(entry.Options[0].NeedsConfirm, Is.False);
            Assert.That(entry.Note, Is.EqualTo(ExplorationScreenBuilder.EntryBattleNote));
            Assert.That(entry.Lines, Is.Not.Empty, "what waits there can be read");

            var others = screen.Nodes.Where(n => n.Id != entry.Id).ToList();
            Assert.That(others.All(n => n.Options.Count == 0), Is.True, "no other node can be walked to yet");
            Assert.That(screen.Nodes.Where(n => n.Beckons).Select(n => n.Id), Is.EqualTo(new[] { entry.Id }), "only the entry beckons");
            Assert.That(screen.Edges.Any(e => e.Lit), Is.False, "no way out of the entry is lit");

            var next = others.Where(n => n.Standing == NodeStanding.Reachable).ToList();
            Assert.That(next, Is.Not.Empty);
            Assert.That(next.All(n => n.Lines.Count > 0), Is.True, "the rooms next door show what they hold");
            Assert.That(s.Step(next[0].Id), Is.False, "the session refuses a step while the battle waits");
        }

        [Test]
        public void ThePress_StartsTheBattle_OnceOnly()
        {
            var s = Trial(7);
            Assert.That(s.StartEntryBattle(), Is.True);
            Assert.That(s.AwaitsEntryBattle, Is.False);
            Assert.That(s.HasPendingBattle, Is.True, "the same battle, now begun");
            Assert.That(s.StartEntryBattle(), Is.False);

            var screen = s.Screen();
            Assert.That(screen.AwaitsEntryBattle, Is.False);
            Assert.That(screen.Card.Kind, Is.EqualTo(CardKind.Battle), "without a battle scene, the stand-in card follows (§6.8)");
            Assert.That(screen.Hint, Is.Empty);
            Assert.That(screen.Nodes.All(n => n.Options.Count == 0), Is.True);
            Assert.That(screen.Nodes.Any(n => n.Standing == NodeStanding.Reachable && n.Lines.Count > 0), Is.True, "the map read during the battle (battle-visual-v1 §4.12) still shows what lies next door");

            Win(s);
            var after = s.Screen();
            Assert.That(after.MapIsLive, Is.True);
            Assert.That(after.AwaitsEntryBattle, Is.False);
            Assert.That(after.Hint, Is.Not.EqualTo(ExplorationScreenBuilder.EntryBattleHint));
            Assert.That(after.Nodes.Where(n => n.Beckons).Select(n => n.Id),
                Is.EqualTo(after.Nodes.Where(n => n.Standing == NodeStanding.Reachable).Select(n => n.Id)), "the rooms to walk to beckon again");
        }

        [Test]
        public void WhileItWaits_TheJournalCardsAndSettingsOpen_AndTheyShutOnceItBegins()
        {
            var s = Trial(7);
            var waiting = s.Screen();
            Assert.That(waiting.CanOpenCards, Is.True);
            Assert.That(waiting.CanOpenSettings, Is.True);
            Assert.That(s.CanOpen(Overlay.Journal), Is.True);
            Assert.That(s.CanEndLife, Is.False, "the battle is still the core's pending one");

            s.StartEntryBattle();
            var fighting = s.Screen();
            Assert.That(fighting.CanOpenCards, Is.False, "a begun battle shuts them, as any battle does (§6.2)");
            Assert.That(fighting.CanOpenSettings, Is.False);
            Assert.That(s.CanOpen(Overlay.Journal), Is.True);
        }

        [Test]
        public void SettingsOpenedFromTheSession_CoverTheMap_AndTheEntryWaitsUnderThem()
        {
            var s = Trial(7);
            Assert.That(s.Toggle(Overlay.Settings), Is.True);
            var covered = s.Screen();
            Assert.That(covered.AwaitsEntryBattle, Is.False, "nothing on the map takes a press under the settings");
            Assert.That(covered.Hint, Is.Empty);
            Assert.That(covered.Nodes.All(n => n.Options.Count == 0), Is.True);
            Assert.That(s.AwaitsEntryBattle, Is.True, "the battle still waits on the press");

            Assert.That(s.Toggle(Overlay.Settings), Is.True);
            Assert.That(s.Screen().AwaitsEntryBattle, Is.True);
        }

        [Test]
        public void EveryLayerEntered_WaitsAgain()
        {
            var below = Trial(7);
            WalkTo(below, n => n.Kind == NodeKind.Boss);
            Win(below);
            ClearChoices(below);
            Assert.That(below.Act(ScreenAction.GoToInterlude), Is.True);
            Assert.That(below.Act(ScreenAction.Descend), Is.True);
            Assert.That(below.State.Profile.Layer, Is.EqualTo(2));
            Assert.That(below.AwaitsEntryBattle, Is.True, "the next layer opens on its map");
            Assert.That(below.Screen().Hint, Is.EqualTo(ExplorationScreenBuilder.EntryBattleHint));
        }

        [Test]
        public void ANewLife_WaitsAgain()
        {
            var s = Trial(7);
            s.StartEntryBattle();
            Assert.That(s.ReportBattle(0, 0), Is.True);
            Assert.That(s.State.IsOver, Is.True);
            Assert.That(s.Act(ScreenAction.NewLife), Is.True);
            Assert.That(s.AwaitsEntryBattle, Is.True);
        }

        [Test]
        public void ABattleReportedWithoutThePress_LeavesNoHoldForTheNextBattle()
        {
            // The unattended paths (the test walks, a replay) start the encounter without the press.
            var s = Trial(7);
            Win(s);
            Assert.That(s.AwaitsEntryBattle, Is.False);
            WalkTo(s, n => n.Kind.IsCombat());
            Assert.That(s.HasPendingBattle, Is.True);
            Assert.That(s.AwaitsEntryBattle, Is.False, "a combat node past the entry starts its battle as it is reached");
            Assert.That(s.Screen().Card.Kind, Is.EqualTo(CardKind.Battle));
        }

        [Test]
        public void AFreshSessionFromTheSameStart_WaitsAgain()
        {
            // A reload replays the life onto a new session; nothing records the press, so the map waits on it again.
            var s = Trial(7);
            s.StartEntryBattle();
            Assert.That(Trial(7).AwaitsEntryBattle, Is.True);
        }

        [Test]
        public void OutsideTrial_TheEntryBattleStartsAtOnce()
        {
            var s = new ExplorationSession(new RunStart { Seed = 7 });
            Assert.That(s.HasPendingBattle, Is.True);
            Assert.That(s.AwaitsEntryBattle, Is.False);
            Assert.That(s.StartEntryBattle(), Is.False);
            var screen = s.Screen();
            Assert.That(screen.AwaitsEntryBattle, Is.False);
            Assert.That(screen.Card.Kind, Is.EqualTo(CardKind.Battle));
            Assert.That(screen.Nodes.Where(n => n.Beckons).Select(n => n.Id),
                Is.EqualTo(screen.Nodes.Where(n => n.Standing == NodeStanding.Reachable).Select(n => n.Id)));
        }
    }
}
