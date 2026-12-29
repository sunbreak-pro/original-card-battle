// dotnet-only: where a standing picture is laid over a figure (ArtStand, #772).
using NUnit.Framework;
using Trial.Battle;

namespace Trial.Battle.Flow.Tests
{
    public class ArtStandTests
    {
        private const float Eps = 0.01f;

        [Test]
        public void AWiderPosePicture_KeepsTheBodysSizeAndFeet()
        {
            ArtRect stand = ArtStand.Place("polearm_warped", 640f, 1536f, 226f, 70f);
            ArtRect act = ArtStand.PlacePose(stand, 1536f, 1664f, 1536f);
            Assert.That(act.H, Is.EqualTo(stand.H).Within(0.01f));
            Assert.That(act.X + act.W / 2f, Is.EqualTo(70f).Within(0.01f));
            Assert.That(act.W, Is.EqualTo(1664f * 226f / 1536f).Within(0.01f));
            ArtRect tall = ArtStand.PlacePose(stand, 1536f, 640f, 2048f);
            Assert.That(tall.Y + tall.H, Is.EqualTo(226f).Within(0.01f), "the feet stay on the floor line");
            Assert.That(tall.W, Is.EqualTo(stand.W).Within(0.01f), "the body is not shrunk to fit a taller picture");
        }

        [Test]
        public void APictureWithoutMarksSpansTheFigureFromTopToBottom()
        {
            ArtRect r = ArtStand.Place("spearman_x", 400f, 800f, 200f, 60f);
            Assert.That(r.W, Is.EqualTo(100f).Within(Eps));
            Assert.That(r.H, Is.EqualTo(200f).Within(Eps));
            Assert.That(r.X, Is.EqualTo(10f).Within(Eps), "the middle of the picture on the feet");
            Assert.That(r.Y, Is.EqualTo(0f).Within(Eps));
        }

        [Test]
        public void ANullIdIsReadAsAPictureWithoutMarks()
        {
            ArtMarks m = ArtStand.MarksOf(null, 300f, 600f);
            Assert.That(m.Top, Is.EqualTo(0f));
            Assert.That(m.Sole, Is.EqualTo(600f));
            Assert.That(m.CenterX, Is.EqualTo(150f));
        }

        [Test]
        public void TheSwordsmanStandsOnHisSolesWithHisHeadAtTheFigureTop()
        {
            const float height = 272f, footX = 74f;
            ArtRect r = ArtStand.Place("swordsman", 1152f, 1536f, height, footX);
            float k = height / (1434f - 418f);
            Assert.That(r.W, Is.EqualTo(1152f * k).Within(Eps));
            Assert.That(r.H, Is.EqualTo(1536f * k).Within(Eps));
            Assert.That(r.X + 524f * k, Is.EqualTo(footX).Within(Eps), "the body's centre on the feet");
            Assert.That(r.Y + 418f * k, Is.EqualTo(0f).Within(Eps), "the head top on the figure's top");
            Assert.That(r.Y + 1434f * k, Is.EqualTo(height).Within(Eps), "the soles on the feet line");
        }

        [Test]
        public void TheSwordsmansThrust_LiesOnHisStandingPicture()
        {
            ArtRect stand = ArtStand.Place("swordsman", 1152f, 1536f, 272f, 74f);
            ArtRect act = ArtStand.PlacePose(stand, 1536f, 1152f, 1536f);
            Assert.That(act.X, Is.EqualTo(stand.X).Within(Eps));
            Assert.That(act.Y, Is.EqualTo(stand.Y).Within(Eps));
            Assert.That(act.W, Is.EqualTo(stand.W).Within(Eps));
        }

        [Test]
        public void TheSwordsmanImportedSmallerStandsTheSame()
        {
            ArtRect full = ArtStand.Place("swordsman", 1152f, 1536f, 272f, 74f);
            ArtRect half = ArtStand.Place("swordsman", 576f, 768f, 272f, 74f);
            Assert.That(half.X, Is.EqualTo(full.X).Within(Eps));
            Assert.That(half.Y, Is.EqualTo(full.Y).Within(Eps));
            Assert.That(half.W, Is.EqualTo(full.W).Within(Eps));
            Assert.That(half.H, Is.EqualTo(full.H).Within(Eps));
        }

        [Test]
        public void AnEmptyPictureLaysNothing()
        {
            ArtRect r = ArtStand.Place("spearman_x", 0f, 0f, 200f, 60f);
            Assert.That(r.W, Is.EqualTo(0f));
            Assert.That(r.H, Is.EqualTo(0f));
        }
    }
}
