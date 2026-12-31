using NUnit.Framework;

namespace Trial.Battle.Flow.Tests
{
    public class EnemyNamesTests
    {
        [Test]
        public void EnemiesOfOneName_TakeALetterInTheFramesOrder()
        {
            Assert.That(EnemyNames.Of(new[] { "twig_imp", "snare_bloom", "twig_imp" }), Is.EqualTo(new[] { "枝の小鬼A", "捕り花", "枝の小鬼B" }));
        }

        [Test]
        public void AnEnemyAlone_HasNoLetter()
        {
            Assert.That(EnemyNames.Of(new[] { "twig_imp" }), Is.EqualTo(new[] { "枝の小鬼" }));
        }

        [Test]
        public void IdsOffTheRoster_HaveNoName_AndNoLetter()
        {
            Assert.That(EnemyNames.Of(new[] { null, "no_such_enemy" }), Is.EqualTo(new[] { "", "" }));
            Assert.That(EnemyNames.Of(null), Is.Empty);
        }
    }
}
