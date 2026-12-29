// The painted frame's places against the layout it holds, and what it needs before it shows.
using System.Linq;
using Backdrop;
using Depiction;
using NUnit.Framework;

namespace Trial.Battle.Tests
{
    public class BattleFrameArtTests
    {
        [Test]
        public void EveryLayer_NeedsItsOwnThree_AndTheSameSharedOnes()
        {
            var shared = BattleFrameArt.PathsOf(1).Skip(3).ToArray();
            for (int layer = 1; layer <= BackdropSpec.Layers; layer++)
            {
                var paths = BattleFrameArt.PathsOf(layer);
                Assert.That(paths.Take(3), Is.EqualTo(new[]
                {
                    "BattleFrame/layer-" + layer + "-altar-left", "BattleFrame/layer-" + layer + "-altar-right", "BattleFrame/layer-" + layer + "-lintel",
                }));
                Assert.That(paths.Skip(3), Is.EqualTo(shared), "layer " + layer);
                Assert.That(paths, Is.Unique);
            }
        }

        [Test]
        public void WhatIsNoLayer_HasNoFrame([Values(0, -1, 8)] int layer)
        {
            Assert.That(BattleFrameArt.PathsOf(layer), Is.Empty);
            Assert.That(BattleFrameArt.AltarLeftPath(layer), Is.Null);
        }

        [Test]
        public void TheAltarAndTheLintel_ReachBothEdges_WithoutAGap()
        {
            Assert.That(BattleFrameArt.AltarLeft.X, Is.EqualTo(0f));
            Assert.That(BattleFrameArt.AltarRight.X, Is.EqualTo(BattleFrameArt.AltarLeft.X + BattleFrameArt.AltarLeft.W));
            Assert.That(BattleFrameArt.AltarRight.X + BattleFrameArt.AltarRight.W, Is.EqualTo(L.W));
            Assert.That(BattleFrameArt.AltarLeft.Y + BattleFrameArt.AltarLeft.H, Is.EqualTo(L.H));
            Assert.That(BattleFrameArt.LintelRight.X, Is.LessThan(BattleFrameArt.LintelLeft.X + BattleFrameArt.LintelLeft.W));
            Assert.That(BattleFrameArt.LintelRight.X + BattleFrameArt.LintelRight.W, Is.EqualTo(L.W));
        }

        [Test]
        public void ThePartsSetIntoTheStone_LieInsideTheAltar()
        {
            Assert.That(L.Stamina.Y, Is.GreaterThan(BattleFrameArt.AltarLeft.Y));
            Assert.That(PileLayout.Top, Is.GreaterThan(BattleFrameArt.AltarLeft.Y));
            Assert.That(PlayedLayout.Top, Is.GreaterThan(BattleFrameArt.AltarRight.Y));
            Assert.That(L.EndTurn.X, Is.GreaterThan(BattleFrameArt.AltarRight.X));
        }

        [Test]
        public void APanelsGroove_SaysItsState_BeforeItsSide()
        {
            Assert.That(BattleFrameArt.PanelPlate(false, false, false, false), Is.EqualTo(FramePlate.Amber));
            Assert.That(BattleFrameArt.PanelPlate(true, false, false, false), Is.EqualTo(FramePlate.Violet));
            Assert.That(BattleFrameArt.PanelPlate(true, true, false, false), Is.EqualTo(FramePlate.Phosphor));
            Assert.That(BattleFrameArt.PanelPlate(true, true, true, false), Is.EqualTo(FramePlate.Amber));
            Assert.That(BattleFrameArt.PanelPlate(true, true, true, true), Is.EqualTo(FramePlate.Steel));
        }

        [Test]
        public void AStanceSlotsGroove_IsBareIron_WhileItIsEmpty()
        {
            Assert.That(BattleFrameArt.StancePlate(false, true), Is.EqualTo(FramePlate.Steel));
            Assert.That(BattleFrameArt.StancePlate(false, false), Is.EqualTo(FramePlate.Crimson));
            Assert.That(BattleFrameArt.StancePlate(true, false), Is.EqualTo(FramePlate.Violet));
        }
    }
}
