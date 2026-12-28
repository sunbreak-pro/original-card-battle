// #288: which picture a figure wears, which way its body faces, and the shapes of the enemy's move
// and of the fall. The View takes every one of these numbers from FigureMotion.cs.
using System;
using NUnit.Framework;

namespace Depiction.Tests
{
    public class FigureMotionTests
    {
        private static readonly StrikeSystem[] Systems = (StrikeSystem[])Enum.GetValues(typeof(StrikeSystem));

        // ---- the art's paths ----

        [Test]
        public void APose_WearsItsOwnPicture_AndNeverASilhouette()
        {
            var names = new[]
            {
                "chr_a_act_thrust_sil", "chr_a_act_thrust", "chr_a_act_sweep", "chr_a_idle_stand_sil", "chr_a_idle_stand", "chr_ab_react_hit",
            };
            Assert.That(CharacterArt.Pick(names, "a", FigurePose.Idle), Is.EqualTo("chr_a_idle_stand"));
            Assert.That(CharacterArt.Pick(names, "a", FigurePose.Act), Is.EqualTo("chr_a_act_sweep"), "the first by name");
            Assert.That(CharacterArt.Pick(names, "a", FigurePose.Hit), Is.Null, "another id's picture is not this one's");
            Assert.That(CharacterArt.Pick(null, "a", FigurePose.Idle), Is.Null);
            Assert.That(CharacterArt.ResourceFolder("a"), Is.EqualTo("Characters/a"));
        }

        [Test]
        public void TheArt_IsFiledUnderTheEnemysId_AsTheIntakeRulesNameIt()
        {
            Assert.That(CharacterArt.PathOf("polearm_warped", FigurePose.Idle),
                Is.EqualTo("Assets/Art/Characters/polearm_warped/chr_polearm_warped_idle_stand.png"));
            Assert.That(CharacterArt.PathOf("polearm_warped", FigurePose.Hit),
                Is.EqualTo("Assets/Art/Characters/polearm_warped/chr_polearm_warped_react_hit.png"));
            Assert.That(CharacterArt.PathOf("polearm_warped", FigurePose.Down),
                Is.EqualTo("Assets/Art/Characters/polearm_warped/chr_polearm_warped_react_down.png"));
            Assert.That(CharacterArt.FileName("polearm_warped", FigurePose.Act), Is.EqualTo("chr_polearm_warped_act_"), "any act_* picture");
            Assert.Throws<ArgumentException>(() => CharacterArt.Folder(""));
        }

        // ---- the frame's width (#302) ----

        private const float RestWidth = 210f;
        private const float FrameHeight = 450f;

        [TestCase(640f, 210f, TestName = "Art640_KeepsTheRestFrame")]
        [TestCase(800f, 234.375f, TestName = "Art800_WidensTo234")]
        [TestCase(900f, 263.671875f, TestName = "Art900_WidensTo264")]
        public void TheFrame_WidensToTheArtsShape_AtTheFrameHeight(float artWidth, float expected)
        {
            Assert.That(FigureFrame.Width(RestWidth, FrameHeight, artWidth, 1536f), Is.EqualTo(expected).Within(1e-3f));
        }

        [TestCase(640f)]
        [TestCase(800f)]
        [TestCase(900f)]
        public void EveryPicture_StandsOnTheFloorLine_AtFullHeight_InItsFrame(float artWidth)
        {
            float width = FigureFrame.Width(RestWidth, FrameHeight, artWidth, 1536f);
            Assert.That(FigureFrame.Lift(width, FrameHeight, artWidth, 1536f), Is.EqualTo(0f).Within(1e-3f));
        }

        [Test]
        public void WithoutTheWidening_TheWideSpearmenWouldFloat_AsTheIssueMeasured()
        {
            Assert.That(FigureFrame.Lift(RestWidth, FrameHeight, 640f, 1536f), Is.EqualTo(0f));
            Assert.That(FigureFrame.Lift(RestWidth, FrameHeight, 800f, 1536f), Is.EqualTo(23.4f).Within(1e-3f));
            Assert.That(FigureFrame.Lift(RestWidth, FrameHeight, 900f, 1536f), Is.EqualTo(45.8f).Within(1e-3f));
        }

        [Test]
        public void APictureWithNoSize_KeepsTheRestFrame()
        {
            Assert.That(FigureFrame.Width(RestWidth, FrameHeight, 0f, 1536f), Is.EqualTo(RestWidth));
            Assert.That(FigureFrame.Width(RestWidth, FrameHeight, 800f, 0f), Is.EqualTo(RestWidth));
        }

        // ---- the height on screen (battle-visual-v1 §4.3, #455) ----

        [Test]
        public void AFigure_Stands226Tall_AndATwoCellElite264()
        {
            Assert.That(FigureFrame.HeightFor(1), Is.EqualTo(226f));
            Assert.That(FigureFrame.HeightFor(2), Is.EqualTo(264f));
            Assert.That(FigureFrame.StandardHeight / 300f, Is.EqualTo(0.75f).Within(0.01f), "about 75% of battle_ui_ux_v2's 300 px");
        }

        // ---- an enemy's own height (§4.3 大型の敵, #843) ----

        [TestCase(1, 226f)]
        [TestCase(2, 264f)]
        [TestCase(3, 264f)]
        public void AFigureWithNoHeightOfItsOwn_KeepsTheHeightItsCellsGive(int cells, float expected)
        {
            Assert.That(FigureFrame.HeightFor(cells, 0f), Is.EqualTo(expected));
            Assert.That(FigureFrame.HeightFor(cells, -5f), Is.EqualTo(expected), "a height below zero is no height");
            Assert.That(FigureFrame.HeightOf(null, cells), Is.EqualTo(expected), "no art id");
            Assert.That(FigureFrame.HeightOf("", cells), Is.EqualTo(expected), "an empty art id");
            Assert.That(FigureFrame.HeightOf("no_such_enemy_843", cells), Is.EqualTo(expected), "an id off the list");
        }

        [TestCase(1, 520f)]
        [TestCase(3, 520f)]
        [TestCase(1, 640f)]
        [TestCase(2, 200f)]
        public void AFigureWithAHeightOfItsOwn_StandsThatTall_WhateverItsCells(int cells, float own)
        {
            // Past 570 px the head leaves the top of the screen: §4.3 lets it, so nothing caps the height.
            Assert.That(FigureFrame.HeightFor(cells, own), Is.EqualTo(own));
            float scale = FigureFrame.ScaleFor(FigureFrame.HeightFor(cells, own), FrameHeight);
            Assert.That(FrameHeight * scale, Is.EqualTo(own).Within(1e-3f), "the 450 frame is drawn at that height about its feet");
        }

        [Test]
        public void EveryHeightOnTheList_IsFiledUnderAnArtId_AndIsAHeight()
        {
            foreach (var entry in FigureHeights.All)
            {
                Assert.That(entry.Key, Is.Not.Null.And.Not.Empty);
                Assert.That(entry.Value, Is.GreaterThan(0f), entry.Key);
                Assert.That(FigureHeights.Of(entry.Key), Is.EqualTo(entry.Value), entry.Key);
                Assert.That(FigureFrame.HeightOf(entry.Key, 1), Is.EqualTo(entry.Value), entry.Key + " stands at its own height");
            }
        }

        [TestCase(226f, false)]
        [TestCase(400f, false)]
        [TestCase(400.5f, true)]
        [TestCase(520f, true)]
        public void PastFourHundredPixels_AFigureIsTall(float height, bool tall)
        {
            Assert.That(FigureFrame.IsTall(height), Is.EqualTo(tall));
        }

        [Test]
        public void The450Frame_IsDrawnAtTheHeightOnScreen()
        {
            float scale = FigureFrame.ScaleFor(FigureFrame.StandardHeight, FrameHeight);
            Assert.That(FrameHeight * scale, Is.EqualTo(226f).Within(1e-3f));
            Assert.That(FigureFrame.ScaleFor(226f, 0f), Is.EqualTo(1f), "a frame with no height is left as it is");
        }

        [TestCase(0.5022f)]
        [TestCase(0.5867f)]
        [TestCase(1f)]
        public void ACountedChild_KeepsItsScreenPixels_UnderAScaledFigure(float figureScale)
        {
            // The target brackets: a 26 px hook drawn inside a figure at figureScale is still 26 px on screen.
            Assert.That(26f * FigureFrame.Counter(figureScale) * figureScale, Is.EqualTo(26f).Within(1e-3f));
            Assert.That(FigureFrame.Counter(-figureScale), Is.EqualTo(FigureFrame.Counter(figureScale)), "a mirrored parent counts the same");
        }

        [Test]
        public void ACountedChild_UnderNoScale_IsLeftAsItIs()
        {
            Assert.That(FigureFrame.Counter(0f), Is.EqualTo(1f));
        }

        [TestCase(226f)]
        [TestCase(264f)]
        public void TheSilhouettesEdgeLight_Is2PxOnScreen_AtEitherHeight(float height)
        {
            // battle-visual-v1 §4.3: 縁に 2 px の光, whatever the figure is scaled to.
            float scale = FigureFrame.ScaleFor(height, FrameHeight);
            Assert.That(FigureFrame.EdgeLightOffset(scale) * scale, Is.EqualTo(2f).Within(1e-3f));
            Assert.That(FigureFrame.EdgeLightOffset(-scale), Is.EqualTo(FigureFrame.EdgeLightOffset(scale)), "the mirrored enemy counts the same");
        }

        // ---- facing ----

        [Test]
        public void Art_IsNeverMirrored_OnlyTheEnemysPlaceholderIs()
        {
            Assert.That(FigureFacing.HomeScaleX(UnitSide.Enemy, wearsArt: true), Is.EqualTo(1f), "enemy art is drawn facing left");
            Assert.That(FigureFacing.HomeScaleX(UnitSide.Player, wearsArt: true), Is.EqualTo(1f), "player art is drawn facing right");
            Assert.That(FigureFacing.HomeScaleX(UnitSide.Enemy, wearsArt: false), Is.EqualTo(-1f), "the silhouette is drawn facing right");
            Assert.That(FigureFacing.HomeScaleX(UnitSide.Player, wearsArt: false), Is.EqualTo(1f));
        }

        [Test]
        public void TheEnemysMove_KeepsItsFacing_ThroughTheMove_AndEndsBackAtRest()
        {
            // The bug #288 names: the move set the scale to plain positive numbers and ended at
            // Vector3.one, so a mirrored enemy turned its back after every action.
            foreach (float home in new[] { -1f, 1f })
            foreach (StrikeSystem system in Systems)
            {
                for (int i = 0; i <= 20; i++)
                {
                    float bell = (float)Math.Sin(i / 20.0 * Math.PI);
                    (float x, float y) = FigureFacing.During(home, system, bell);
                    Assert.That(Math.Sign(x), Is.EqualTo(Math.Sign(home)), system + " at step " + i);
                    Assert.That(y, Is.GreaterThan(0f), system + " at step " + i);
                }
                (float endX, float endY) = FigureFacing.During(home, system, 0f);
                Assert.That(endX, Is.EqualTo(home), system + ": back at rest");
                Assert.That(endY, Is.EqualTo(1f), system + ": back at rest");
            }
        }

        [Test]
        public void TheFourActions_ReadApart_ByHowFarTheyReach()
        {
            Assert.That(EnemyMotionShape.Reach(StrikeSystem.Thrust), Is.GreaterThan(EnemyMotionShape.Reach(StrikeSystem.Strike)));
            Assert.That(EnemyMotionShape.Reach(StrikeSystem.Strike), Is.GreaterThan(EnemyMotionShape.Reach(StrikeSystem.Sweep)));
            Assert.That(EnemyMotionShape.Reach(StrikeSystem.Shield), Is.EqualTo(0f), "a guard stands its ground");
        }

        // ---- the fall ----

        [Test]
        public void TheFall_TiltsAwayFromTheOtherSide_Sinks_Darkens_ThenFadesOut()
        {
            Assert.That(DefeatShape.Tilt(UnitSide.Enemy, 0f), Is.EqualTo(0f));
            Assert.That(DefeatShape.Tilt(UnitSide.Enemy, 1f), Is.LessThan(0f), "the enemy falls back to the right");
            Assert.That(DefeatShape.Tilt(UnitSide.Player, 1f), Is.GreaterThan(0f), "the player falls back to the left");
            Assert.That(DefeatShape.Sink(1f), Is.LessThan(0f));
            Assert.That(DefeatShape.Brightness(0f), Is.EqualTo(1f));
            Assert.That(DefeatShape.Brightness(1f), Is.EqualTo(DefeatShape.DarkTo).Within(1e-5f));

            Assert.That(DefeatShape.Alpha(0f), Is.EqualTo(1f));
            Assert.That(DefeatShape.Alpha(DefeatShape.FadeFrom), Is.EqualTo(1f), "it falls first, then fades");
            Assert.That(DefeatShape.Alpha(1f), Is.EqualTo(0f), "gone at the end, so the cell is empty");

            float last = 2f;
            for (int i = 0; i <= 20; i++)
            {
                float alpha = DefeatShape.Alpha(i / 20f);
                Assert.That(alpha, Is.LessThanOrEqualTo(last));
                last = alpha;
            }
        }
    }
}
