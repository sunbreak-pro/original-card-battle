// #858: where a layer's painted backdrop is looked for, when the code-drawn far view gives way to it, and how the
// picture is cropped to fill a screen without stretching.
using NUnit.Framework;

namespace Backdrop.Tests
{
    public class BackdropArtTests
    {
        [Test]
        public void EveryLayer_LooksForItsArt_UnderBackdrops()
        {
            for (int layer = 1; layer <= BackdropSpec.Layers; layer++)
            {
                Assert.That(BackdropArt.HasSlot(layer), Is.True, "layer " + layer);
                Assert.That(BackdropArt.ResourcePath(layer), Is.EqualTo("Backdrops/layer-" + layer), "layer " + layer);
                Assert.That(BackdropArt.BossResourcePath(layer), Is.EqualTo("Backdrops/layer-" + layer + "-boss"), "layer " + layer);
            }
        }

        [Test]
        public void ARoomOrAWrongLayer_HasNoArt_RatherThanAnotherLayers()
        {
            foreach (int layer in new[] { 0, -1, BackdropSpec.Layers + 1, 99 })
            {
                Assert.That(BackdropArt.HasSlot(layer), Is.False, "layer " + layer);
                Assert.That(BackdropArt.ResourcePath(layer), Is.Null, "layer " + layer);
                Assert.That(BackdropArt.BossResourcePath(layer), Is.Null, "layer " + layer);
            }
        }

        [TestCase(1, false, true, "1-night 1")]
        [TestCase(4, true, true, "4-boss-night 4-boss 4-night 4")]
        [TestCase(2, true, false, "2-boss 2")]
        [TestCase(6, false, false, "6-day 6")]
        [TestCase(6, true, true, "6-boss 6")]
        [TestCase(6, true, false, "6-boss-day 6-boss 6-day 6")]
        [TestCase(5, true, true, "5-boss 5")]
        [TestCase(7, false, false, "7")]
        [TestCase(3, true, null, "3-boss 3")]
        [TestCase(0, true, true, "")]
        public void AFight_TakesTheHoursPicture_ButNeverLeavesTheBosssPlaceForIt(int layer, bool boss, bool? night, string expected)
        {
            string[] names = expected.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            Assert.That(BackdropArt.BattlePaths(layer, boss, night), Is.EqualTo(System.Array.ConvertAll(names, n => "Backdrops/layer-" + n)));
        }

        [Test]
        public void DaylightHazes_AlmostLeave_TheNightOfADaylitLayer()
        {
            Assert.That(BackdropArt.HazeShare(1, true, true), Is.LessThan(BackdropArt.HazeShare(1, true, false)));
            Assert.That(BackdropArt.HazeShare(6, true, true), Is.EqualTo(BackdropArt.HazeShare(6, true, null)));
        }

        [Test]
        public void TheFarView_IsDrawn_OnlyWithoutArt()
        {
            Assert.That(BackdropArt.DrawsFarView(false), Is.True);
            Assert.That(BackdropArt.DrawsFarView(true), Is.False);
        }

        [Test]
        public void WithoutArt_TheEarthAndTheHazes_AreTheDesignSystems()
        {
            var earth = BackdropArt.Earth(1, false);
            Assert.That(earth.Count, Is.EqualTo(2));
            Assert.That(new[] { earth[0].At, earth[0].Alpha, earth[1].At, earth[1].Alpha }, Is.EqualTo(new[] { 0f, 0.8f, 1f, 0.92f }).Within(1e-6f));
            Assert.That(BackdropArt.HazeShare(1, false, null), Is.EqualTo(1f));
        }

        [Test]
        public void OverArt_TheEarthOpensAtTheHorizon_AndIsAsDarkAsBefore_UnderTheHand([Range(1, 7)] int layer)
        {
            var earth = BackdropArt.Earth(layer, true);
            Assert.That(earth[0].At, Is.EqualTo(0f));
            Assert.That(earth[0].Alpha, Is.LessThan(0.2f), "the painted ground shows under the feet");
            for (int i = 1; i < earth.Count; i++)
            {
                Assert.That(earth[i].At, Is.GreaterThan(earth[i - 1].At), "stop " + i);
                Assert.That(earth[i].Alpha, Is.GreaterThan(earth[i - 1].Alpha), "stop " + i);
            }
            Assert.That(earth[earth.Count - 1].At, Is.EqualTo(1f));
            Assert.That(earth[earth.Count - 1].Alpha, Is.EqualTo(0.92f).Within(1e-6f));
            Assert.That(BackdropArt.HazeShare(layer, true, null), Is.GreaterThan(0f).And.LessThan(1f));
        }

        [Test]
        public void OverALakesArt_TheWaterUnderTheFeet_StaysInSight([Values(5, 7)] int layer)
        {
            Assert.That(BackdropArt.Earth(layer, true)[1].Alpha, Is.LessThan(0.3f));
            Assert.That(BackdropArt.Earth(layer, false), Is.EqualTo(BackdropArt.Earth(1, false)), "only while the layer has art");
        }

        [Test]
        public void AStagePicture_FillsTheStageWhole()
        {
            AssertCrop(BackdropArt.Cover(1920f, 1080f, 1920f, 1080f), 0f, 0f, 1f, 1f);
            AssertCrop(BackdropArt.Cover(3840f, 2160f, 1920f, 1080f), 0f, 0f, 1f, 1f);
        }

        [Test]
        public void AWiderPicture_LosesItsSides_Evenly()
        {
            // 4:1 into 16:9: 16/9 ÷ 4 of the width shows, centred
            float w = (1920f / 1080f) / 4f;
            AssertCrop(BackdropArt.Cover(4000f, 1000f, 1920f, 1080f), (1f - w) / 2f, 0f, w, 1f);
        }

        [Test]
        public void ATallerPicture_LosesItsTopAndBottom_Evenly()
        {
            // a square into 16:9: 9/16 of the height shows, centred
            AssertCrop(BackdropArt.Cover(1000f, 1000f, 1920f, 1080f), 0f, (1f - 0.5625f) / 2f, 1f, 0.5625f);
        }

        [Test]
        public void TheSkyStrip_ShowsTheMiddleBandOfAStagePicture()
        {
            // a 600 × 120 strip (5:1) shows the full width and 16:9 ÷ 5 of the height
            float h = (1920f / 1080f) / 5f;
            AssertCrop(BackdropArt.Cover(1920f, 1080f, 600f, 120f), 0f, (1f - h) / 2f, 1f, h);
        }

        [Test]
        public void ASizeThatIsNotPositive_ShowsTheWholePicture()
        {
            AssertCrop(BackdropArt.Cover(0f, 1080f, 1920f, 1080f), 0f, 0f, 1f, 1f);
            AssertCrop(BackdropArt.Cover(1920f, 1080f, 0f, 0f), 0f, 0f, 1f, 1f);
            AssertCrop(BackdropArt.Cover(float.NaN, 1080f, 1920f, 1080f), 0f, 0f, 1f, 1f);
        }

        private static void AssertCrop(ArtCrop c, float x, float y, float w, float h)
        {
            Assert.That(new[] { c.X, c.Y, c.W, c.H }, Is.EqualTo(new[] { x, y, w, h }).Within(1e-6f));
        }

        [Test]
        public void ANearerCamera_ShowsLess_AndTheGroundUnderTheFeetStaysWhereItWas()
        {
            const float feet = 750f / 1080f;
            ArtCrop c = BackdropArt.Nearer(ArtCrop.Whole, 1.25f, feet);
            Assert.That(c.W, Is.EqualTo(0.8f).Within(1e-4f));
            Assert.That(c.X + c.W / 2f, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(c.Y + c.H * (1f - feet), Is.EqualTo(1f - feet).Within(1e-4f), "v runs from the bottom");
            Assert.That(c.Y, Is.GreaterThanOrEqualTo(0f));
            Assert.That(c.Y + c.H, Is.LessThanOrEqualTo(1f));
            ArtCrop same = BackdropArt.Nearer(ArtCrop.Whole, 1f, feet);
            Assert.That(same.W, Is.EqualTo(1f));
        }
    }
}
