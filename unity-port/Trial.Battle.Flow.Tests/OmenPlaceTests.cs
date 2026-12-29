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
        public void OverAFrameWithATag_TheOmenClearsTheTag([Values] bool strip, [Values(430f, 485f)] float omenOver)
        {
            const float top = 430f;
            float foot = OmenPlace.Top(omenOver, strip, OmenPlace.Lift(top, omenOver, strip)) + L.Omen.H + (strip ? OmenPlace.StripRise : 0f);
            Assert.That(foot, Is.LessThanOrEqualTo(top - L.MarkPad.Top - L.PredTagH / 2f - L.TagLiftGap + 0.01f));
        }

        [Test]
        public void AnOmenWhollyUnderTheTag_DoesNotRise()
        {
            Assert.That(OmenPlace.Lift(106f, 323f, true), Is.EqualTo(0f));
        }

        [Test]
        public void TwoEnemiesOnNeighbouringCells_KeepTheirOmensApart()
        {
            Assert.That(L.Omen.W, Is.LessThan(Depiction.FloorSpec.CellWidth(8)), "the narrowest line has 8 cells");
        }

        [Test]
        public void TheDetail_StandsOnTheHerosSide_AndOffTheNumbersUnderTheFeet()
        {
            var omen = new StageBox(1300f, 460f, L.Omen.W, L.Omen.H);
            Assert.That(OmenPlace.DetailLeft(omen) + OmenPlace.DetailW, Is.LessThan(omen.X));
            Assert.That(OmenPlace.DetailTop(omen, 200f, 560f, 700f, 480f), Is.EqualTo(460f));
            Assert.That(OmenPlace.DetailTop(omen, 400f, 560f, 700f, 480f) + 400f, Is.LessThan(L.PanelTop));
            Assert.That(OmenPlace.DetailLeft(new StageBox(300f, 460f, L.Omen.W, L.Omen.H)), Is.GreaterThan(300f + L.Omen.W));
        }

        [TestCase(80f)]
        [TestCase(130f)]
        [TestCase(300f)]
        public void TheDetail_EndsAboveTheHero_WhenTheEnemyStandsNear(float height)
        {
            var omen = new StageBox(1040f, 460f, L.Omen.W, L.Omen.H);
            Assert.That(OmenPlace.DetailLeft(omen), Is.LessThan(700f), "the panel is over the hero's cell");
            float top = OmenPlace.DetailTop(omen, height, 560f, 700f, 480f);
            Assert.That(top + height, Is.LessThan(480f));
            Assert.That(top, Is.GreaterThanOrEqualTo(OmenPlace.MinTop));
        }
    }
}
