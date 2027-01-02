using System.Linq;
using DungeonCore;
using NUnit.Framework;
using static Exploration.Tests.TrialTestKit;

namespace Exploration.Tests
{
    public class ClockTextTests
    {
        private static ExplorationSession Session(bool dayAndNight)
        {
            var s = new ExplorationSession(new RunStart { Seed = 1, Loadout = RunStart.TrialLoadout(), Trial = true, DayAndNight = dayAndNight });
            s.Act(ScreenAction.WinBattle);
            return s;
        }

        [Test]
        public void TheTime_ReadsAsDayAndNight_AndSaysWhatItRunsTo()
        {
            Assert.That(ClockText.Label(new LayerClock(0)), Is.EqualTo("1 日目の昼"));
            Assert.That(ClockText.Left(new LayerClock(2)), Is.EqualTo("夜まであと 2 回"));
            Assert.That(ClockText.Label(new LayerClock(11)), Is.EqualTo("2 日目の夜"));
            Assert.That(ClockText.Left(new LayerClock(11)), Is.EqualTo("朝まであと 3 回"));
            Assert.That(ClockText.Left(new LayerClock(16)), Is.EqualTo("ボスが来るまであと 2 回"));
            Assert.That(ClockText.Left(new LayerClock(18)), Is.EqualTo(ClockText.Over));
            Assert.That(ClockText.Label(new LayerClock(18)), Is.EqualTo("3 日目の夜"));
            Assert.That(ClockText.ForecastLine(new LayerClock(1), new LayerClock(2)), Is.EqualTo("時間 夜まで 3 → 2 回"));
            Assert.That(ClockText.ForecastLine(new LayerClock(3), new LayerClock(4)), Is.EqualTo("時間 1 日目の昼 → 1 日目の夜"));
        }

        [Test]
        public void WhereNoDayComes_NoMorningIsPromised_AndWhereTimeStands_NothingIsCounted()
        {
            Assert.That(ClockText.Label(new LayerClock(0, 5)), Is.EqualTo("1 日目の夜"));
            Assert.That(ClockText.Left(new LayerClock(4, 5)), Is.EqualTo("次の日まであと 2 回"));
            Assert.That(ClockText.Left(new LayerClock(16, 5)), Is.EqualTo("ボスが来るまであと 2 回"));
            Assert.That(ClockText.ForecastLine(new LayerClock(17, 5), new LayerClock(18, 5)), Is.EqualTo("時間 3 日目が終わる"));
            Assert.That(ClockText.SleepLine(15, 30, "", 2, new LayerClock(3, 5)), Does.EndWith("次の日になる"));
            Assert.That(ClockText.Signs(new LayerClock(3, 5), "森").Concat(ClockText.Signs(new LayerClock(13, 5), "森")).Select(s => s.Text + s.Cause).Where(t => t.Contains("朝になる") || t.Contains("夜になる")), Is.Empty);
            Assert.That(new[] { 4, 5, 6, 7 }.Select(ClockText.DescendNote).Distinct().Count(), Is.EqualTo(3));
            Assert.That(ClockText.Signs(new LayerClock(0, 7), "森").Count(), Is.EqualTo(1));
        }

        [Test]
        public void UnderTheTimeLimit_NobodyTurnsBack_AndNoDayIsNamed()
        {
            ExplorationSession s = Session(true);
            ExplorationScreen screen = s.Screen();
            Assert.That(screen.ShowsEndLife, Is.False);
            Assert.That(s.CanEndLife, Is.False);
            Assert.That(s.Act(ScreenAction.AskEndLife), Is.False);
            Assert.That(screen.DaysLabel, Is.EqualTo("1 日目の昼"));
            var words = screen.Nodes.SelectMany(n => n.Lines.Concat(n.Options.Where(o => o.Forecast != null).SelectMany(o => o.Forecast.Lines)))
                .Concat(new[] { screen.Hint });
            Assert.That(words.Where(w => w.Contains("暦") || w.Contains("日数") || w.Contains("残り")), Is.Empty);

            ExplorationScreen old = Session(false).Screen();
            Assert.That(old.ShowsEndLife, Is.True, "a run by the calendar can still be ended");
            Assert.That(old.Clock, Is.Null);
        }
    }
}
