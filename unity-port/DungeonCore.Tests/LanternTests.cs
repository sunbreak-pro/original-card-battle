using System.Linq;
using NUnit.Framework;

namespace DungeonCore.Tests
{
    /// <summary>The lantern by night and the visits to 灰の夢 (dungeon_exploration_v4.md §3.6, CAMP_FACILITIES_DESIGN.md §7).</summary>
    public class LanternTests
    {
        private static ExplorationState Night(Lantern lantern, int hp = 20)
        {
            LayerProfile profile = Lair.Of(1);
            return ExplorationReducer.Enter(profile, profile.Map(11UL), RunLoadout.Empty, hp, 50, 10, CalendarState.Fresh, trial: true, movesTire: true, dayAndNight: true)
                .With(clock: new LayerClock(LayerHours.Of(1).Day), lantern: lantern);
        }

        [Test]
        public void ALight_BurnsAsLongAsTheStoneMakesIt_AndOnlyByNight()
        {
            ExplorationState state = Night(new Lantern(Sight: 1, Lasts: 2));
            Assert.That(ExplorationReducer.IsUnlit(state), Is.True);
            Assert.That(ExplorationReducer.Shows(state, l => l.Sight > 0), Is.False);
            state = ExplorationReducer.LightLantern(state);
            Assert.That((state.Lantern.Lit, ExplorationReducer.Shows(state, l => l.Sight > 0), ExplorationReducer.Shows(state, l => l.DeadEnds)), Is.EqualTo((2, true, false)));
            Assert.Throws<ExplorationRuleException>(() => ExplorationReducer.LightLantern(state), "one at a time");
            state = ExplorationReducer.Step(state, state.ReachableUnresolved().First(id => state.Map.Node(id).Kind != NodeKind.Boss), RestChoice.Rest);
            Assert.That(state.Lantern.Lit, Is.EqualTo(1));
            ExplorationState day = Night(new Lantern()).With(clock: LayerClock.Start(1, false));
            Assert.That((ExplorationReducer.CanLight(day), ExplorationReducer.Shows(day, _ => false)), Is.EqualTo((false, true)));
            Assert.That(ExplorationReducer.IsDark(Night(null)), Is.False, "a run without a lantern has no dark nights");
        }

        [Test]
        public void TheFire_HealsItsShare_AndBringsTheMorning()
        {
            ExplorationState asleep = Night(new Lantern()).With(dream: new DreamVisit(DreamCause.Night), stamina: 1);
            Assert.Throws<ExplorationRuleException>(() => ExplorationReducer.Wake(asleep));
            ExplorationState rested = ExplorationReducer.RestInDream(asleep, 30);
            Assert.That((rested.Hp, rested.Clock.IsNight, rested.Clock.Day), Is.EqualTo((35, false, 2)));
            Assert.That(rested.Stamina, Is.EqualTo(rested.MaxStamina));
            Assert.That(ExplorationReducer.CanPullSword(rested, 2), Is.False, "the fire or the swords");
            Assert.That(ExplorationReducer.Wake(rested).Dream, Is.Null);
        }

        [Test]
        public void OnceADay_AWayBackToAnyPlaceReached_TakesNoStamina_AndTreadsNoPath()
        {
            ExplorationState state = Night(new Lantern(Returns: true)).With(clock: LayerClock.Start(1, false));
            int entry = state.CurrentNodeId;
            while (state.Reach().Contains(entry) || state.CurrentNodeId == entry)
                state = ExplorationReducer.Step(state, state.ReachableUnresolved().First(id => state.Map.Node(id).Kind != NodeKind.Boss));
            ExplorationState back = ExplorationReducer.Step(state, entry);
            Assert.That((back.CurrentNodeId, back.Stamina, back.Clock.Moves, back.Map), Is.EqualTo((entry, state.Stamina, state.Clock.Moves + 1, state.Map)));
            int far = state.CurrentNodeId;
            Assert.That(ExplorationReducer.CanStep(back, far), Is.False, "once a day");
            Assert.That(ExplorationReducer.CanStep(back.With(clock: new LayerClock(7)), far), Is.True, "the next day again");
            Assert.That(ExplorationReducer.CanStep(state.With(lantern: new Lantern()), entry), Is.False, "only with the 火種");
        }

        [Test]
        public void ASwordPulled_LeavesTheBodyAndTheNightAsTheyAre()
        {
            ExplorationState asleep = Night(new Lantern()).With(dream: new DreamVisit(DreamCause.Night), stamina: 1);
            ExplorationState pulled = ExplorationReducer.PullSword(asleep, 1);
            Assert.That(ExplorationReducer.CanPullSword(pulled, 1), Is.False);
            Assert.That(ExplorationReducer.CanPullSword(pulled, 2), Is.True, "the limit is the caller's");
            Assert.That(ExplorationReducer.CanRestInDream(pulled), Is.False);
            ExplorationState awake = ExplorationReducer.Wake(pulled);
            Assert.That((awake.Hp, awake.Stamina, awake.Clock.IsNight, awake.Dream), Is.EqualTo((20, 1, true, (DreamVisit)null)));
        }
    }
}
