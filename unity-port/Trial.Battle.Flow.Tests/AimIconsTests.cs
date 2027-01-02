using Depiction;
using NUnit.Framework;

namespace Trial.Battle.Flow.Tests
{
    public class AimIconsTests
    {
        [Test]
        public void EveryEnemysFace_FitsOnOneCell([Values(2, 3)] int enemies, [Values(5, 8)] int cells)
        {
            float w = FloorSpec.CellWidth(cells), size = AimIcons.Size(enemies, w), rims = AimIcons.Rim + AimIcons.Edge;
            Assert.That(AimIcons.Left(0, enemies, size, w) - rims, Is.GreaterThanOrEqualTo(0f));
            Assert.That(AimIcons.Left(enemies - 1, enemies, size, w) + size + rims, Is.LessThanOrEqualTo(w));
        }

        [Test]
        public void TheFaces_StandClearOfTheNumbersUnderTheFeet([Values(2, 3)] int enemies)
        {
            float size = AimIcons.Size(enemies, FloorSpec.CellWidth(8));
            float bottom = AimIcons.Top(size) + size + AimIcons.Rim + AimIcons.Edge;
            Assert.That(bottom, Is.LessThan(L.PanelTop));
            Assert.That(bottom, Is.GreaterThan(L.FloorTop + L.FloorH), "they cover the red cell's height");
        }

        [Test]
        public void EveryMeasuredFace_IsASquareMostlyOnItsPicture()
        {
            foreach ((string id, float w, float h) in new[]
            {
                ("shadow_hound", 1308f, 630f), ("sprout_stag", 719f, 907f), ("vine_crown_stag", 1656f, 1656f), ("mushroom_folk", 930f, 890f),
                ("forest_slime", 882f, 850f), ("sprout_stag_bud", 640f, 834f), ("vine_crown_stag_sprout", 714f, 790f), ("snare_bloom", 1106f, 1075f),
                ("great_moth", 1112f, 1060f), ("twig_imp", 777f, 1084f), ("twig_imp_b", 619f, 1080f), ("polearm_warped", 640f, 1536f),
            })
            {
                ArtRect f = ArtStand.FaceOf(id, w, h), half = ArtStand.FaceOf(id, w / 2f, h / 2f);
                Assert.That(f.W * w, Is.EqualTo(f.H * h).Within(0.01f), id);
                Assert.That(f.X + f.W / 2f, Is.InRange(0f, 1f), id);
                Assert.That(f.Y + f.H / 2f, Is.InRange(0f, 1f), id);
                Assert.That(half.W, Is.EqualTo(f.W).Within(0.001f), id + " imported smaller");
            }
        }

        [Test]
        public void APictureNobodyMeasured_ShowsItsHead()
        {
            ArtRect f = ArtStand.FaceOf("no_such_enemy", 600f, 1200f);
            Assert.That(f.Y, Is.EqualTo(0f));
            Assert.That(f.X + f.W / 2f, Is.EqualTo(0.5f).Within(0.001f));
        }
    }
}
