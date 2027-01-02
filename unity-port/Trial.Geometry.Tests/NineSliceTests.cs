using System.Linq;
using NUnit.Framework;

namespace Trial.Geometry.Tests
{
    public class NineSliceTests
    {
        [Test]
        public void WithoutABorder_ThePictureIsStretchedWhole()
        {
            var cells = NineSlice.Cells(960f, 360f);
            Assert.That(cells, Has.Count.EqualTo(1));
            Assert.That(cells[0].Box, Is.EqualTo(new RectF(0f, 0f, 960f, 360f)));
            Assert.That(cells[0].Uv, Is.EqualTo(new RectF(0f, 0f, 1f, 1f)));
        }

        [Test]
        public void Mirrored_ThePictureRunsFromItsRightEdge()
        {
            var uv = NineSlice.Cells(10f, 10f, mirror: true)[0].Uv;
            Assert.That(uv, Is.EqualTo(new RectF(1f, 0f, -1f, 1f)));
        }

        [Test]
        public void WithABorder_TheCornersKeepTheirSize_AndTheCellsFillTheBox()
        {
            var cells = NineSlice.Cells(262f, 64f, 22f, 0.25f);
            Assert.That(cells, Has.Count.EqualTo(9));
            foreach (int corner in new[] { 0, 2, 6, 8 })
            {
                Assert.That(cells[corner].Box.W, Is.EqualTo(22f).Within(1e-3f));
                Assert.That(cells[corner].Box.H, Is.EqualTo(22f).Within(1e-3f));
                Assert.That(cells[corner].Uv.W, Is.EqualTo(0.25f).Within(1e-6f));
            }
            Assert.That(cells.Sum(c => c.Box.W * c.Box.H), Is.EqualTo(262f * 64f).Within(0.1f));
            Assert.That(cells.Sum(c => c.Uv.W * c.Uv.H), Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void AnOblongPicture_IsCutByItsOwnHeight()
        {
            // the stone plate: 54 px of a 528 x 168 picture on every side
            var corner = NineSlice.Cells(200f, 54f, 18f, 54f / 528f, sliceV: 54f / 168f)[0];
            Assert.That(corner.Box.W, Is.EqualTo(corner.Box.H));
            Assert.That(corner.Uv.W * 528f, Is.EqualTo(54f).Within(1e-3f));
            Assert.That(corner.Uv.H * 168f, Is.EqualTo(54f).Within(1e-3f));
        }

        [Test]
        public void ABoxSmallerThanItsCorners_ShrinksThem_AndAnEmptyOneDrawsNothing()
        {
            var cells = NineSlice.Cells(20f, 60f, 22f, 0.25f);
            Assert.That(cells.Max(c => c.Box.X + c.Box.W), Is.EqualTo(20f).Within(1e-3f));
            Assert.That(cells.Sum(c => c.Box.W * c.Box.H), Is.EqualTo(1200f).Within(0.1f));
            Assert.That(NineSlice.Cells(0f, 60f, 22f, 0.25f), Is.Empty);
        }

        [Test]
        public void HalvesOfThePicture_MeetInTheMiddle_OfALowBox()
        {
            var cells = NineSlice.Cells(200f, 60f, 30f, 60f / 540f, sliceV: 0.5f);
            Assert.That(cells.Count, Is.EqualTo(6));
            Assert.That(cells.All(c => c.Uv.H == 0.5f && c.Box.H == 30f), Is.True);
        }
    }
}
