using Depiction;
using NUnit.Framework;
using Trial.Battle;

namespace Trial.Battle.Flow.Tests
{
    public class FigureTwinTests
    {
        [Test]
        public void ImpsSideBySide_WearTheTwoPicturesInTurn()
        {
            Assert.That(FigureTwin.Of("twig_imp", 0), Is.EqualTo("twig_imp"));
            Assert.That(FigureTwin.Of("twig_imp", 1), Is.EqualTo("twig_imp_b"));
            Assert.That(FigureTwin.Of("twig_imp", 2), Is.EqualTo("twig_imp"));
        }

        [Test]
        public void InAList_OnlyTheOnesOfItsKindBeforeItCount()
        {
            var ids = new[] { "snare_bloom", "twig_imp", "forest_slime", "twig_imp" };
            Assert.That(FigureTwin.PictureOf(ids, 1), Is.EqualTo("twig_imp"));
            Assert.That(FigureTwin.PictureOf(ids, 3), Is.EqualTo("twig_imp_b"));
        }

        [Test]
        public void AnEnemyPaintedOnce_KeepsItsPicture()
        {
            Assert.That(FigureTwin.Of("forest_slime", 1), Is.EqualTo("forest_slime"));
            Assert.That(FigureTwin.Of(null, 1), Is.Null);
        }

        [Test]
        public void TheSecondPicture_HasValuesOfItsOwn()
        {
            string twin = FigureTwin.Of("twig_imp", 1);
            Assert.That(FigureSway.Of(twin), Is.Not.Null);
            Assert.That(FigureHeights.Of(twin), Is.GreaterThan(0f));
            Assert.That(ArtStand.BodyOf(twin), Is.Not.Null);
        }
    }
}
