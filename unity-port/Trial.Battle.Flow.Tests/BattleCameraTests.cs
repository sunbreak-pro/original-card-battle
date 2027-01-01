using System.Collections.Generic;
using System.Linq;
using Depiction;
using NUnit.Framework;
using Trial.Battle;

namespace Trial.Battle.Flow.Tests
{
    public class BattleCameraTests
    {
        private static BattleCamera Fight(string id, int layer = 1, int cells = 6) => Several(cells, layer, id);

        private static BattleCamera Several(int cells, int layer, params string[] ids) =>
            BattleCamera.For(layer, false, ids.Select(id => (id, SizeOf(id))), cells);

        private static BattleCamera Boss(int layer = 1) => BattleCamera.For(layer, true, new[] { ("vine_crown_stag", 2) }, 8);

        private static int SizeOf(string id) => id == "shadow_hound" ? 2 : 1;

        [TestCase("polearm_warped", 240f, 180f)]
        [TestCase("shadow_hound", 216f, 168f)]
        [TestCase("sprout_stag", 220.8f, 166f)]
        [TestCase("mushroom_folk", 259.2f, 194f)]
        [TestCase("forest_slime", 259.2f, 194f)]
        public void TheHeroAndTheCells_ComeNearerForASmallEnemy(string id, float hero, float cell)
        {
            BattleCamera c = Fight(id);
            Assert.That(c.HeroHeight, Is.EqualTo(hero).Within(0.01f));
            Assert.That(c.CellWidth, Is.EqualTo(cell).Within(0.01f));
        }

        [Test]
        public void AnEnemyOnTwoCells_FitsInsideThem_AndTheOtherCellsAreAsWide()
        {
            foreach ((BattleCamera c, string id) in new[] { (Fight("shadow_hound", 1, 7), "shadow_hound"), (Several(8, 1, "shadow_hound", "forest_piper"), "shadow_hound"), (Boss(), "vine_crown_stag") })
            {
                float span = ArtStand.BodyOf(id).Span * ArtStand.ScaleOf(id, c.EnemyHeight(id, 2, true));
                Assert.That(2f * c.CellWidth, Is.EqualTo(span + BattleCamera.SpanRoom).Within(1f), id);
                Assert.That(c.TileLeft(2) - c.TileLeft(1), Is.EqualTo(c.CellWidth).Within(0.01f));
            }
        }

        [Test]
        public void ABoss_IsSeenWithTheWholeBackdrop_OnEveryLayer()
        {
            for (int layer = 1; layer <= 7; layer++)
            {
                BattleCamera c = Boss(layer);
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
                        Assert.That(c.CellWidth, Is.GreaterThanOrEqualTo(BattleCamera.MinCell));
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
            BattleCamera both = Several(8, 1, "mushroom_folk", "shadow_hound");
            Assert.That(both.Near, Is.EqualTo(Fight("shadow_hound").Near));
        }

        [TestCase("shadow_hound", "shadow_hound")]
        [TestCase("polearm_warped", "shadow_hound")]
        [TestCase("mushroom_folk", "shadow_hound")]
        [TestCase("sprout_stag", "forest_slime")]
        public void BesideAnother_AnEnemyKeepsItsProportionToTheHero(string id, string other)
        {
            BattleCamera own = Fight(id), both = Several(7, 1, id, other);
            Assert.That(both.EnemyHeight(id, 1, true) / both.HeroHeight, Is.EqualTo(own.EnemyHeight(id, 1, true) / own.HeroHeight).Within(0.001f));
        }

        [Test]
        public void AParasite_RisesAtItsFiledHeightInItsHostsFight()
        {
            Assert.That(Fight("sprout_stag").EnemyHeight("sprout_stag_bud", 1, true), Is.EqualTo(FigureHeights.Of("sprout_stag_bud")).Within(0.01f));
            Assert.That(Boss().EnemyHeight("vine_crown_stag_sprout", 2, true),
                Is.EqualTo(FigureHeights.Of("vine_crown_stag_sprout")));
        }

        // Every group a line of 8 cells holds, but 捕り花 behind another: its flower leans over the one before it, and
        // LayerEncounters puts it in front.
        [TestCase(2)]
        [TestCase(3)]
        public void InAGroup_ABeastsHeadIsClearOfTheHeadBeforeIt_AndNoFigureLeavesTheScreen(int enemies)
        {
            string[] ids = { "polearm_warped", "shadow_hound", "sprout_stag", "mushroom_folk", "forest_slime", "great_moth", "twig_imp", "forest_pelter", "forest_piper" };
            foreach (string before in ids)
                foreach (string id in ids)
                {
                    var group = new List<string> { before };
                    while (group.Count < enemies) group.Add(id);
                    int cells = 5 + group.Sum(SizeOf);
                    if (cells > 8) continue;
                    BattleCamera c = Several(cells, 1, group.ToArray());
                    float h = c.EnemyHeight(id, 1, true), hb = c.EnemyHeight(before, 1, true);
                    float head = c.FeetX(6 + SizeOf(before), SizeOf(id)) + ArtStand.FromFeet(id, h, ArtStand.BodyOf(id).Head.Value).X;
                    float headBefore = c.FeetX(6, SizeOf(before)) + ArtStand.FromFeet(before, hb, ArtStand.BodyOf(before).Head.Value).X;
                    Assert.That(head, Is.GreaterThan(headBefore + 60f), id + " behind " + before);
                    float right = c.FeetX(cells + 1 - SizeOf(id), SizeOf(id)) + ArtStand.FromFeet(id, h, new StagePoint(ArtStand.BodyOf(id).Right, 0f)).X;
                    Assert.That(right, Is.LessThanOrEqualTo(L.W), id + " last of " + enemies);
                }
        }

        [Test]
        public void WithNoFloorOrNoArtId_ThereIsStillACamera()
        {
            Assert.That(BattleCamera.For(1, false, null, 0).HeroHeight, Is.EqualTo(240f).Within(0.01f));
            Assert.That(BattleCamera.For(0, false, new[] { ((string)null, 1) }, 6).Near, Is.EqualTo(1.2f).Within(0.001f));
        }

        [Test]
        public void TenCells_StayOnTheLine_AndKeepTheirShareOfTheHero([Values(1, 2, 3, 5, 7)] int layer)
        {
            BattleCamera camera = BattleCamera.For(layer, false, new[] { ("mushroom_folk", 1), ("twig_imp", 1) }, 10);
            Assert.That(camera.Cells * camera.CellWidth, Is.LessThanOrEqualTo(BattleCamera.MaxLine));
            Assert.That(camera.Near, Is.GreaterThanOrEqualTo(1f));
            Assert.That(camera.CellWidth, Is.GreaterThanOrEqualTo(camera.HeroHeight * BattleCamera.CellOfHero - 1f));
        }
    }
}
