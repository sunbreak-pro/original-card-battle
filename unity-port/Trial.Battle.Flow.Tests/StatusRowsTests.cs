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
            Assert.That(StatusRows.Height(false, 0), Is.EqualTo(30f), "HP alone");
            Assert.That(StatusRows.Height(true, 0), Is.EqualTo(64f), "with Guard");
            Assert.That(StatusRows.Height(false, 1), Is.EqualTo(64f), "the chips move up into the empty Guard row");
            Assert.That(StatusRows.Height(true, 1), Is.EqualTo(98f));
            Assert.That(StatusRows.Height(true, 2), Is.EqualTo(133f));
        }

        [Test]
        public void OneRowOfChips_EndsOverTheThrowLine()
        {
            Assert.That(L.PanelTop + StatusRows.Height(true, 1), Is.LessThan(L.Throw.Y));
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
