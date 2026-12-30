using Depiction;
using NUnit.Framework;
using Trial.Battle;

namespace Trial.Battle.Flow.Tests
{
    public class BattleCameraTests
    {
        private static BattleCamera Fight(string id, int layer = 1, int cells = 6) => BattleCamera.For(layer, false, new[] { id }, cells);

        [TestCase("polearm_warped", 240f, 204f)]
        [TestCase("shadow_hound", 216f, 184f)]
        [TestCase("sprout_stag", 220.8f, 188f)]
        [TestCase("mushroom_folk", 259.2f, 220f)]
        [TestCase("forest_slime", 259.2f, 220f)]
        public void TheHeroAndTheCells_ComeNearerForASmallEnemy(string id, float hero, float cell)
        {
            BattleCamera c = Fight(id);
            Assert.That(c.HeroHeight, Is.EqualTo(hero).Within(0.01f));
            Assert.That(c.CellWidth, Is.EqualTo(cell).Within(0.01f));
        }

        [Test]
        public void ABoss_IsSeenWithTheWholeBackdrop_OnEveryLayer()
        {
            for (int layer = 1; layer <= 7; layer++)
            {
                BattleCamera c = BattleCamera.For(layer, true, new[] { "vine_crown_stag" }, 8);
                Assert.That(c.Near, Is.EqualTo(1f));
                Assert.That(c.HeroHeight, Is.EqualTo(200f));
                Assert.That(c.EnemyHeight("vine_crown_stag", 2, true), Is.EqualTo(FigureHeights.Of("vine_crown_stag")));
            }
        }

        [Test]
        public void ADeeperLayer_IsNeverSeenNearer_AndTheBackdropAlwaysReachesTheEdges()
        {
            foreach (string id in new[] { "polearm_warped", "shadow_hound", "mushroom_folk", "unlisted" })
            {
                float last = float.PositiveInfinity;
                for (int layer = 1; layer <= 7; layer++)
                {
                    float near = Fight(id, layer).Near;
                    Assert.That(near, Is.InRange(1f, last), id + " on layer " + layer);
                    last = near;
                }
            }
        }

        [Test]
        public void TheLine_StaysInsideTheScreen_AndItsCellsWideEnoughForANumberPanel()
        {
            foreach (string id in new[] { "polearm_warped", "shadow_hound", "forest_slime" })
                for (int layer = 1; layer <= 7; layer++)
                    for (int cells = 5; cells <= 8; cells++)
                    {
                        BattleCamera c = Fight(id, layer, cells);
                        Assert.That(c.Left, Is.GreaterThanOrEqualTo(180f));
                        Assert.That(c.Left + c.Right, Is.EqualTo(L.W).Within(0.01f));
                        // 165 px is the narrowest cell the panels were laid out for: 8 cells on the old 1320 px band
                        Assert.That(c.CellWidth, Is.GreaterThanOrEqualTo(FloorSpec.CellWidth(8)));
                        Assert.That(c.TileLeft(cells) + c.TileWidth, Is.EqualTo(c.Right - FloorSpec.Inset).Within(0.01f));
                    }
        }

        [Test]
        public void AnEnemysFiledHeight_IsItsHeightOnLayer1_AndKeepsItsProportionToTheHeroOnOthers()
        {
            BattleCamera one = Fight("polearm_warped"), three = Fight("polearm_warped", 3);
            Assert.That(one.EnemyHeight("polearm_warped", 1, true), Is.EqualTo(FigureHeights.Of("polearm_warped")).Within(0.01f));
            Assert.That(three.EnemyHeight("polearm_warped", 1, true) / three.HeroHeight,
                Is.EqualTo(one.EnemyHeight("polearm_warped", 1, true) / one.HeroHeight).Within(0.001f));
        }

        [Test]
        public void ASilhouette_KeepsItsProportionToTheHero()
        {
            BattleCamera c = Fight("unlisted");
            Assert.That(c.EnemyHeight("polearm_warped", 1, false) / c.HeroHeight, Is.EqualTo(226f / 272f).Within(0.001f));
            Assert.That(c.EnemyHeight("unlisted", 2, true) / c.HeroHeight, Is.EqualTo(264f / 272f).Within(0.001f));
        }

        [Test]
        public void OfSeveralEnemies_TheOneThatWantsMostRoomSetsTheCamera()
        {
            BattleCamera both = BattleCamera.For(1, false, new[] { "mushroom_folk", "shadow_hound" }, 7);
            Assert.That(both.Near, Is.EqualTo(Fight("shadow_hound").Near));
        }

        [Test]
        public void WithNoFloorOrNoArtId_ThereIsStillACamera()
        {
            Assert.That(BattleCamera.For(1, false, null, 0).HeroHeight, Is.EqualTo(240f).Within(0.01f));
            Assert.That(BattleCamera.For(0, false, new string[] { null }, 6).Near, Is.EqualTo(1.2f).Within(0.001f));
        }

        [Test]
        public void DrawnBack_TheHeroShrinks_TheEnemyDoesNot_AndTheCellsStillHoldANumberPanel()
        {
            BattleCamera one = Fight("polearm_warped"), far = one.At(0.6f);
            Assert.That(far.HeroHeight, Is.EqualTo(120f).Within(0.01f));
            Assert.That(far.EnemyHeight("polearm_warped", 1, true), Is.EqualTo(one.EnemyHeight("polearm_warped", 1, true)).Within(0.01f));
            for (int cells = 5; cells <= 8; cells++)
                Assert.That(Fight("polearm_warped", 1, cells).At(0.6f).CellWidth, Is.EqualTo(FloorSpec.CellWidth(8)).Within(0.01f));
        }

        [Test]
        public void ACamera_DrawsBackNoFurtherThanTheWideArtReaches()
        {
            Assert.That(Fight("unlisted").At(0.1f).Near, Is.EqualTo(0.5f));
        }
    }
}
