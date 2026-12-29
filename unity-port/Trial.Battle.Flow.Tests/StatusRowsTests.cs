// The rows of a unit's numbers (Battle/Flow/StatusRows.cs, #1081).
using Depiction;
using NUnit.Framework;

namespace Trial.Battle.Flow.Tests
{
    public class StatusRowsTests
    {
        [Test]
        public void TheRowsTakeRoomOnlyWhileTheyHoldSomething()
        {
            Assert.That(StatusRows.Height(0), Is.EqualTo(26f), "HP, with or without Guard on its bar");
            Assert.That(StatusRows.Height(1), Is.EqualTo(60f));
        }

        [Test]
        public void TheIcons_StayOnOneRow_OverTheThrowLine()
        {
            float Row(int n) => n * StatusRows.ChipH + (n - 1) * StatusRows.ChipGap;
            Assert.That(Row(StatusRows.EnemyChips), Is.LessThanOrEqualTo(StatusPanelLayout.EnemyWidth));
            Assert.That(Row(StatusRows.PlayerChips), Is.LessThanOrEqualTo(StatusPanelLayout.PlayerWidth));
            Assert.That(L.PanelTop + StatusRows.Height(1), Is.LessThan(L.Throw.Y));
        }

        [Test]
        public void TheGuard_StandsWithinTheRow_AndClearOfTheBarsRightEnd()
        {
            Assert.That(StatusRows.GuardIcon, Is.LessThanOrEqualTo(StatusRows.RowH));
            // Two digits of the 20 px number are 24 px.
            float badge = StatusRows.GuardInset + StatusRows.GuardIcon + 3f + 24f;
            Assert.That(badge, Is.LessThan(StatusRows.BarW(StatusPanelLayout.EnemyWidth, true, 180) / 2f));
        }

        [Test]
        public void TheBar_EndsShortOfTheRowsRightEdge([Values] bool swatch, [Values(48, 180)] int hpMax)
        {
            float w = StatusPanelLayout.EnemyWidth;
            Assert.That(StatusRows.BarLeft(swatch, hpMax) + StatusRows.BarW(w, swatch, hpMax), Is.EqualTo(w - StatusRows.EndGap));
        }

        [Test]
        public void OnTheNarrowestLine_TheBarStillShows([Values(48, 180)] int hpMax)
        {
            Assert.That(StatusRows.BarW(StatusPanelLayout.EnemyPanelWidth(8, 1), true, hpMax), Is.GreaterThanOrEqualTo(40f));
        }
    }
}
