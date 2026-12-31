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
            Assert.That(act.W, Is.EqualTo(1664f * 226f / (1534f - 202f)).Within(0.01f));
            ArtRect tall = ArtStand.PlacePose(stand, 1536f, 640f, 2048f);
            Assert.That(tall.Y + tall.H, Is.EqualTo(stand.Y + stand.H).Within(0.01f), "the feet stay on the floor line");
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
        public void TheSwordsmanImportedSmallerStandsTheSame()
        {
            ArtRect full = ArtStand.Place("swordsman", 1152f, 1536f, 272f, 74f);
            ArtRect half = ArtStand.Place("swordsman", 576f, 768f, 272f, 74f);
            Assert.That(half.X, Is.EqualTo(full.X).Within(Eps));
            Assert.That(half.Y, Is.EqualTo(full.Y).Within(Eps));
            Assert.That(half.W, Is.EqualTo(full.W).Within(Eps));
            Assert.That(half.H, Is.EqualTo(full.H).Within(Eps));
        }

        // Each beast's face, and the omen's box over it (with the strip), in screen px round the feet at (0, 0), y up.
        [TestCase("shadow_hound", 50f, 170f, 400f, 385f)]
        [TestCase("sprout_stag", 0f, 8f, 231f, 285f)]
        [TestCase("vine_crown_stag", 150f, 120f, 690f, 545f)]
        [TestCase("mushroom_folk", 163f, 45f, 752f, 395f)]
        [TestCase("forest_slime", 202f, 4f, 712f, 660f)]
        [TestCase("sprout_stag_bud", 166f, 3f, 486f, 290f)]
        [TestCase("vine_crown_stag_sprout", 48f, 3f, 711f, 610f)]
        [TestCase("polearm_warped", 200f, 433f, 405f, 620f)]
        [TestCase("snare_bloom", 415f, 2f, 925f, 458f)]
        [TestCase("twig_imp", 40f, 5f, 530f, 435f)]
        [TestCase("twig_imp_b", 50f, 4f, 500f, 375f)]
        [TestCase("forest_pelter", 5f, 5f, 795f, 780f)]
        [TestCase("forest_piper", 334f, 5f, 700f, 310f)]
        // the moth's head and feelers, then each of its wings
        [TestCase("great_moth", 11f, 430f, 585f, 850f)]
        [TestCase("great_moth", 50f, 95f, 330f, 560f)]
        [TestCase("great_moth", 760f, 5f, 1107f, 600f)]
        public void AnOmen_StandsClearOfTheFaceAndTheHorns(string id, float left, float top, float right, float bottom)
        {
            float height = Depiction.FigureHeights.Of(id);
            StagePoint omen = ArtStand.FromFeet(id, height, ArtStand.BodyOf(id).Omen.Value);
            StagePoint a = ArtStand.FromFeet(id, height, new StagePoint(left, top)), b = ArtStand.FromFeet(id, height, new StagePoint(right, bottom));
            float headTop = L.FeetY - omen.Y, y0 = OmenPlace.Top(headTop), y1 = y0 + L.Omen.H;
            Assert.That(y1, Is.LessThanOrEqualTo(headTop - L.Omen.OverHead + 0.01f), "the header does not push it down");
            bool beside = omen.X - L.Omen.W / 2f >= b.X || omen.X + L.Omen.W / 2f <= a.X, over = y1 <= L.FeetY - a.Y;
            Assert.That(beside || over, Is.True, "omen at x " + omen.X + ", y " + y0 + "-" + y1);
        }

        [Test]
        public void APictureTheHeightOfTheSample_StandsAsItDid()
        {
            // 1920 x 1080 sample: 0.462 screen px per picture px for the stag; the hound and the risen sprout at the sizes Koudai-san set
            Assert.That(ArtStand.ScaleOf("vine_crown_stag", Depiction.FigureHeights.Of("vine_crown_stag")), Is.EqualTo(0.462f).Within(0.001f));
            Assert.That(ArtStand.ScaleOf("shadow_hound", Depiction.FigureHeights.Of("shadow_hound")), Is.EqualTo(0.352f).Within(0.001f));
            Assert.That(ArtStand.ScaleOf("sprout_stag", Depiction.FigureHeights.Of("sprout_stag")), Is.EqualTo(0.305f).Within(0.001f));
            Assert.That(ArtStand.ScaleOf("mushroom_folk", Depiction.FigureHeights.Of("mushroom_folk")), Is.EqualTo(0.293f).Within(0.001f));
            Assert.That(ArtStand.ScaleOf("forest_slime", Depiction.FigureHeights.Of("forest_slime")), Is.EqualTo(0.285f).Within(0.001f));
            Assert.That(ArtStand.ScaleOf("sprout_stag_bud", Depiction.FigureHeights.Of("sprout_stag_bud")), Is.EqualTo(0.315f).Within(0.001f));
            Assert.That(ArtStand.ScaleOf("vine_crown_stag_sprout", Depiction.FigureHeights.Of("vine_crown_stag_sprout")), Is.EqualTo(0.2585f).Within(0.001f));
            // chosen beside a hero of 272 px at 0.325, 0.33 and 0.187; the fight's hero is 240 px
            Assert.That(ArtStand.ScaleOf("snare_bloom", Depiction.FigureHeights.Of("snare_bloom")), Is.EqualTo(0.325f * 240f / 272f).Within(0.001f));
            Assert.That(ArtStand.ScaleOf("great_moth", Depiction.FigureHeights.Of("great_moth")), Is.EqualTo(0.33f * 240f / 272f).Within(0.001f));
            Assert.That(ArtStand.ScaleOf("twig_imp", Depiction.FigureHeights.Of("twig_imp")), Is.EqualTo(0.187f * 240f / 272f).Within(0.001f));
            Assert.That(ArtStand.ScaleOf("twig_imp_b", Depiction.FigureHeights.Of("twig_imp_b")), Is.EqualTo(0.187f * 240f / 272f).Within(0.001f));
            Assert.That(ArtStand.ScaleOf("forest_pelter", Depiction.FigureHeights.Of("forest_pelter")), Is.EqualTo(0.157f * 240f / 272f).Within(0.001f));
            Assert.That(ArtStand.ScaleOf("forest_piper", Depiction.FigureHeights.Of("forest_piper")), Is.EqualTo(0.242f * 240f / 272f).Within(0.001f));
            Assert.That(ArtStand.ScaleOf("no_such_enemy", 226f), Is.EqualTo(0f));
            Assert.That(ArtStand.BodyOf(null), Is.Null);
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
