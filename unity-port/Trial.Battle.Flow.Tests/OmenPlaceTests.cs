// Where an omen stands over its enemy (Battle/Flow/OmenPlace.cs, #1081).
using NUnit.Framework;

namespace Trial.Battle.Flow.Tests
{
    public class OmenPlaceTests
    {
        [Test]
        public void AnOmensFoot_Stands14OverItsHead_WithTheStripOrWithout()
        {
            Assert.That(OmenPlace.Top(430f, false, false) + L.Omen.H, Is.EqualTo(430f - 14f));
            Assert.That(OmenPlace.Top(430f, true, false) + L.Omen.H + OmenPlace.StripRise, Is.EqualTo(430f - 14f));
        }

        [Test]
        public void ALift_RaisesIt()
        {
            Assert.That(OmenPlace.Top(430f, false, false, 42f), Is.EqualTo(OmenPlace.Top(430f, false, false) - 42f));
        }

        [Test]
        public void OverAHeadAtTheTopOfTheScreen_TheOmenAndTheNextOneStayUnderTheHeader([Values(-100f, 80f, 200f)] float headTop, [Values] bool strip)
        {
            Assert.That(OmenPlace.Top(headTop, strip, false), Is.EqualTo(OmenPlace.MinTop));
            Assert.That(OmenPlace.Top(headTop, strip, true) - OmenPlace.PlanRise, Is.EqualTo(OmenPlace.MinTop));
            Assert.That(OmenPlace.Top(headTop, strip, true, 80f) - OmenPlace.PlanRise, Is.EqualTo(OmenPlace.MinTop), "a lift does not push it under the header");
        }

        [Test]
        public void TwoEnemiesOnNeighbouringCells_KeepTheirOmensApart()
        {
            Assert.That(L.Omen.W, Is.LessThan(Depiction.FloorSpec.CellWidth(8)), "the narrowest line has 8 cells");
        }
    }
}
