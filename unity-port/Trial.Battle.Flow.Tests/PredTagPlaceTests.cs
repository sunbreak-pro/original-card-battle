// The prediction tag and the held card (Battle/Flow/PredTagPlace.cs, #1039).
using NUnit.Framework;

namespace Trial.Battle.Flow.Tests
{
    public class PredTagPlaceTests
    {
        private const float Half = L.PredTagH / 2f;
        private const float X = 1200f;
        private const float TagW = 150f;
        /// <summary>A 216 × 304 card at Hand.cs OverEnemyScale.</summary>
        private const float CardW = 216f * 0.83f, CardH = 304f * 0.83f;

        private static StageBox Card(float top) =>
            new StageBox(X - CardW / 2f, top, CardW, CardH);

        [Test]
        public void WithoutACardOverIt_TheTagStaysOnTheFramesTopEdge()
        {
            Assert.That(PredTagPlace.Rise(408f, X, TagW, null, PredTagPlace.EnemyMinY), Is.Zero);
            Assert.That(PredTagPlace.Rise(408f, X, TagW, Card(408f + Half + PredTagPlace.Gap), PredTagPlace.EnemyMinY), Is.Zero, "the card is under it");
            Assert.That(PredTagPlace.Rise(408f, X + 400f, TagW, Card(400f), PredTagPlace.EnemyMinY), Is.Zero, "the card is over another enemy");
        }

        [Test]
        public void ACardDrawnOntoAnEnemy_NeverStandsUnderTheTag(
            [Values(220f, 260f, 320f, 400f, 560f, 700f)] float enemyHeight,
            [Values(0f, 40f, 90f, 150f, 260f)] float aboveTheTag)
        {
            float home = L.FeetY - enemyHeight - L.MarkPad.Top;
            float top = System.Math.Max(PredTagPlace.CardMinTop, home + Half - aboveTheTag);
            float mid = home - PredTagPlace.Rise(home, X, TagW, Card(top), PredTagPlace.EnemyMinY);
            Assert.That(mid + Half, Is.LessThanOrEqualTo(top - PredTagPlace.Gap));
        }

        [Test]
        public void TheHighestTag_LeavesItsEnemysOmenRoomUnderTheHeader()
        {
            float omenFoot = OmenPlace.MinTop + L.Omen.H + OmenPlace.StripRise;
            Assert.That(PredTagPlace.EnemyMinY - Half, Is.EqualTo(omenFoot + L.TagLiftGap));
        }
    }
}
