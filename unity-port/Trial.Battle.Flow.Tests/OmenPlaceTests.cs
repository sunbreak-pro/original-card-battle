// Where an omen stands over its enemy (Battle/Flow/OmenPlace.cs, #1081).
using NUnit.Framework;

namespace Trial.Battle.Flow.Tests
{
    public class OmenPlaceTests
    {
        [Test]
        public void AnOmensFoot_Stands14OverItsHead_WithTheStripOrWithout()
        {
            Assert.That(OmenPlace.Top(430f, false) + L.Omen.H, Is.EqualTo(430f - 14f));
            Assert.That(OmenPlace.Top(430f, true) + L.Omen.H + OmenPlace.StripRise, Is.EqualTo(430f - 14f));
        }

        [Test]
        public void ALift_RaisesIt()
        {
            Assert.That(OmenPlace.Top(430f, false, 42f), Is.EqualTo(OmenPlace.Top(430f, false) - 42f));
        }

        [Test]
        public void OverAHeadAtTheTopOfTheScreen_TheOmenStaysUnderTheHeader([Values(-100f, 80f, 200f)] float headTop, [Values] bool strip)
        {
            Assert.That(OmenPlace.Top(headTop, strip), Is.EqualTo(OmenPlace.MinTop));
            Assert.That(OmenPlace.Top(headTop, strip, 80f), Is.EqualTo(OmenPlace.MinTop), "a lift does not push it under the header");
        }

        [Test]
        public void TwoEnemiesOnNeighbouringCells_KeepTheirOmensApart()
        {
            Assert.That(L.Omen.W, Is.LessThan(Depiction.FloorSpec.CellWidth(8)), "the narrowest line has 8 cells");
        }
    }
}
