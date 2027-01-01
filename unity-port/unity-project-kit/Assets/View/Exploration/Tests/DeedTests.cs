// The events of a life that fights with techniques: each asks what to do (encounters_and_rewards_v4.md §5).
using System.Linq;
using DungeonCore;
using NUnit.Framework;
using static Exploration.Tests.TrialTestKit;

namespace Exploration.Tests
{
    public class DeedTests
    {
        private static (ExplorationSession Session, TrialKeeper Keeper) At(EventKind kind)
        {
            (ulong seed, int node) = SeedWithEvent(kind);
            ExplorationSession s = Trial(seed, hp: 40);
            var keeper = (TrialKeeper)s.Keeper;
            keeper.FightsWithCommands = true;
            Win(s, 30, 9);
            ClearChoices(s);
            WalkTo(s, n => n.Id == node);
            Assert.That(s.PendingEvent.Kind, Is.EqualTo(kind));
            return (s, keeper);
        }

        private static ScreenAction[] Actions(ExplorationSession s) => s.Screen().Card.Buttons.Select(b => b.Action).ToArray();

        [Test]
        public void ASpring_HealsOrShowsTheJournalSomething()
        {
            (ExplorationSession s, TrialKeeper keeper) = At(EventKind.Spring);
            Assert.That(Actions(s), Is.EqualTo(new[] { ScreenAction.AcceptEvent, ScreenAction.LookIntoWater, ScreenAction.DeclineEvent }));
            int hp = s.State.Hp;
            Assert.That(s.Act(ScreenAction.LookIntoWater), Is.True);
            Assert.That(s.State.Hp, Is.EqualTo(hp), "looking does not heal");
            Assert.That(keeper.Glimpsed, Is.EqualTo(new[] { 1 }));
            Assert.That(s.Events.Last().Accepted, Is.True);
            Assert.That(s.HasPendingEvent, Is.False);
            Assert.That(s.Act(ScreenAction.LookIntoWater), Is.False, "once");
        }

        [Test]
        public void ASpring_HasNothingToShow_OnceTheJournalHasItAll()
        {
            (ExplorationSession s, TrialKeeper keeper) = At(EventKind.Spring);
            keeper.Glimpsed.Add(1);
            Assert.That(Actions(s), Has.No.Member(ScreenAction.LookIntoWater));
            Assert.That(s.Act(ScreenAction.LookIntoWater), Is.False);
            Assert.That(s.Act(ScreenAction.AcceptEvent), Is.True);
        }

        [Test]
        public void AChestOpenedWithAnItem_IsQuiet()
        {
            (ExplorationSession s, _) = At(EventKind.HeavyChest);
            while (s.State.Loadout.Consumables.Count < 1) s.TakeConsumable(TrialItems.Consumable("ryushi"));
            Assert.That(s.Act(ScreenAction.OfferItem, "0"), Is.True);
            Assert.That(s.Events.Last().Quiet, Is.True);

            (ExplorationSession loud, _) = At(EventKind.HeavyChest);
            Assert.That(loud.Act(ScreenAction.AcceptEvent), Is.True);
            Assert.That(loud.Events.Last().Quiet, Is.False);
        }

        [Test]
        public void WithCards_ASpringStillHealsOnArrival()
        {
            (ulong seed, int node) = SeedWithEvent(EventKind.Spring);
            ExplorationSession s = Trial(seed, hp: 40);
            Win(s, 30, 9);
            ClearChoices(s);
            WalkTo(s, n => n.Id == node);
            Assert.That((s.HasPendingEvent, s.Events.Last().Kind), Is.EqualTo((false, EventKind.Spring)));
        }
    }
}
