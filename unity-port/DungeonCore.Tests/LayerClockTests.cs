using System.Linq;
using NUnit.Framework;

namespace DungeonCore.Tests
{
    public class LayerClockTests
    {
        private static ExplorationState Entered(RunLoadout loadout = null, int hp = 50, int layer = 1)
        {
            LayerProfile profile = Lair.Of(layer);
            return ExplorationReducer.Enter(profile, profile.Map(11UL), loadout ?? RunLoadout.Empty, hp, 50, 10, CalendarState.Fresh,
                trial: true, movesTire: true, dayAndNight: true);
        }

        private static RunLoadout With(ReliefKind kind) => new RunLoadout(new[] { new ReliefItem("tool", kind, 1) }, trial: true);

        private static ExplorationState At(ExplorationState state, int moves) => state.With(clock: new LayerClock(moves));

        private static int Next(ExplorationState state) => state.ReachableUnresolved().First(id => state.Map.Node(id).Kind != NodeKind.Boss);

        [Test]
        public void ADayIsFourMoves_ANightThree_AndThreeDaysAreTheLimit()
        {
            LayerClock clock = LayerClock.Start(false);
            Assert.That((clock.Day, clock.IsNight, clock.Left), Is.EqualTo((1, false, 4)));
            clock = new LayerClock(4);
            Assert.That((clock.Day, clock.IsNight, clock.Left), Is.EqualTo((1, true, 3)));
            clock = new LayerClock(7);
            Assert.That((clock.Day, clock.IsNight, clock.Left), Is.EqualTo((2, false, 4)));
            clock = new LayerClock(20);
            Assert.That((clock.Day, clock.IsLastNight, clock.Left, clock.IsOver), Is.EqualTo((3, true, 1, false)));
            clock = clock.Tick();
            Assert.That((clock.IsOver, clock.Left, clock.Tick().Moves), Is.EqualTo((true, 0, 21)));
        }

        [Test]
        public void TheSandMakesTheFirstDayLonger_OnEveryLayer()
        {
            ExplorationState state = Entered(With(ReliefKind.EntryDay));
            Assert.That((state.Clock.Day, state.Clock.IsNight, state.Clock.Left), Is.EqualTo((1, false, LayerClock.DayMoves + LayerClock.LongerFirstDay)));
        }

        [Test]
        public void ARunByTheClock_LeavesTheCalendarAlone_AndOneWithoutIt_KeepsTheDays()
        {
            ExplorationState state = Entered();
            Assert.That(state.DaysLeft, Is.EqualTo(Calendar.TotalDays));
            Assert.That(ExplorationReducer.Step(state, Next(state), RestChoice.Train).DaysLeft, Is.EqualTo(Calendar.TotalDays));
            LayerProfile layer = Lair.Of(1);
            Assert.That(ExplorationReducer.Enter(layer, layer.Map(11UL), RunLoadout.Empty, 50, 50, 10, CalendarState.Fresh).Clock, Is.Null);
        }

        [Test]
        public void EveryMoveTakesTime_TheThreadSparesTheWayBack_ThePillTheNextNewPlace()
        {
            ExplorationState start = Entered();
            int next = Next(start);
            ExplorationState there = ExplorationReducer.Step(start, next, RestChoice.Train);
            Assert.That(there.Clock.Moves, Is.EqualTo(1));
            Assert.That(ExplorationReducer.Step(there, start.CurrentNodeId).Clock.Moves, Is.EqualTo(2), "walking back counts");

            ExplorationState thread = Entered(With(ReliefKind.Return));
            there = ExplorationReducer.Step(thread, next, RestChoice.Train);
            Assert.That(ExplorationReducer.Step(there, start.CurrentNodeId).Clock.Moves, Is.EqualTo(1));

            there = ExplorationReducer.Step(start.With(nextStepFree: true), next, RestChoice.Train);
            Assert.That((there.Clock.Moves, there.NextStepFree), Is.EqualTo((0, false)));
        }

        [Test]
        public void TheMoveThatUsesUpTheTime_EndsAtTheBoss_WhereverItWasMeantToGo()
        {
            ExplorationState start = Entered();
            int next = Next(start);
            Assert.That(ExplorationReducer.BossComes(At(start, 19), next), Is.False);
            ExplorationState last = At(start, 20);
            Assert.That(ExplorationReducer.BossComes(last, next), Is.True);
            ExplorationState met = ExplorationReducer.Step(last, next);
            Assert.That(met.CurrentNodeId, Is.EqualTo(met.Map.BossId));
            Assert.That(met.HasResolved(next), Is.False);
            EnemyStrength boss = ExplorationReducer.StrengthOn(met, met.CurrentNodeId);
            Assert.That((boss.HpPercent, boss.Attack), Is.EqualTo((150, 5)));
        }

        [Test]
        public void EnemiesGrowWithTheTime_TheEntrysIsWeaker_AndTheBossStaysUntilTheTimeIsUp()
        {
            ExplorationState start = Entered();
            Assert.That(ExplorationReducer.StrengthOn(start, start.Map.EntryId).HpPercent, Is.EqualTo(70));
            (int, int) Of(int moves, NodeKind kind = NodeKind.Battle)
            {
                EnemyStrength s = new LayerClock(moves).StrengthOf(kind, false);
                return (s.HpPercent, s.Attack);
            }
            Assert.That(new[] { Of(0), Of(4), Of(7), Of(11), Of(14), Of(18) },
                Is.EqualTo(new[] { (100, 0), (105, 0), (110, 1), (115, 1), (120, 2), (125, 2) }));
            Assert.That(Of(18, NodeKind.Boss), Is.EqualTo((100, 0)));
        }

        [Test]
        public void ARestByDayGivesNoHp_ByNightItGivesThirtyPercent_AndItIsMorning()
        {
            ExplorationState state = null;
            int rest = -1;
            for (ulong seed = 1; seed < 60 && rest < 0; seed++)
            {
                LayerProfile profile = Lair.Of(1);
                state = ExplorationReducer.Enter(profile, profile.Map(seed), RunLoadout.Empty, 20, 50, 3, CalendarState.Fresh, trial: true, dayAndNight: true);
                rest = state.Map.Nodes.Where(n => n.Kind == NodeKind.Rest).Select(n => n.Id).DefaultIfEmpty(-1).First();
            }
            state = state.With(currentNodeId: state.Map.Neighbours(rest).First());
            ExplorationState day = ExplorationReducer.Step(state, rest, RestChoice.Rest);
            Assert.That((day.Hp, day.Stamina, day.Clock.Moves), Is.EqualTo((20, day.MaxStamina, 1)));
            ExplorationState night = ExplorationReducer.Step(At(state, 5), rest, RestChoice.Train);
            Assert.That((night.Hp, night.Stamina, night.Clock.Moves, night.TrainingMarks), Is.EqualTo((35, night.MaxStamina, 7, 0)), "by night nobody trains");
        }

        [Test]
        public void ByNightFightsComeMoreOften_AndEventsWithTheTime()
        {
            WildPlace place = WildMap.Of(1, 5UL).Wood.Places.OrderByDescending(p => p.Row).First();
            var none = new WildStep[0];
            var day = WildRules.KindWeights(1, place, none, clock: new LayerClock(0));
            var night = WildRules.KindWeights(1, place, none, clock: new LayerClock(4));
            var late = WildRules.KindWeights(1, place, none, clock: new LayerClock(14));
            Assert.That(day, Is.EqualTo(WildRules.KindWeights(1, place, none)), "the first day is the map's own");
            Assert.That(night[NodeKind.Battle], Is.GreaterThan(day[NodeKind.Battle]));
            Assert.That(night[NodeKind.Elite], Is.GreaterThan(day[NodeKind.Elite]));
            Assert.That(late[NodeKind.Event], Is.EqualTo(day[NodeKind.Event] * 180 / 100));
            Encounter pair = LayerEncounters.Of(1).Groups.First();
            Assert.That(WildRules.FightWeight(pair, place, none, night: true), Is.GreaterThan(WildRules.FightWeight(pair, place, none)));
        }

        [Test]
        public void TheNextLayer_StartsOnItsFirstDay()
        {
            ExplorationState done = At(Entered(), 12).With(phase: RunPhase.Interlude);
            LayerProfile below = Lair.Of(2);
            ExplorationState down = ExplorationReducer.Descend(done, below, below.Map(3UL));
            Assert.That((down.Clock.Day, down.Clock.Moves, down.DaysLeft), Is.EqualTo((1, 0, done.DaysLeft)));
        }
    }
}
