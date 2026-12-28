using NUnit.Framework;

namespace Trial.Geometry.Tests
{
    // #790: UiNode.Apply writes only the parts of its pose the RectTransform does not hold already. These tests pin the
    // comparison: every part on its own, bit for bit, and NaN always written.
    public class NodePoseTests
    {
        // A hand card mid-fan: pivot at its centre, 1.04× and tilted 4° clockwise.
        private static NodePose Card(float posX = 312.5f, float rotZ = -4f) =>
            new NodePose(0.5f, 0.5f, 180f, 252f, posX, -830f, 1.04f, 1.04f, 1f, rotZ);

        [Test]
        public void Stale_SamePose_WritesNothing()
        {
            Assert.That(NodePose.Stale(Card(), Card()), Is.EqualTo(PoseParts.None));
        }

        [Test]
        public void Stale_FlagsOnlyThePartThatMoved()
        {
            NodePose held = Card();
            Assert.That(NodePose.Stale(new NodePose(0f, 1f, 180f, 252f, 312.5f, -830f, 1.04f, 1.04f, 1f, -4f), held), Is.EqualTo(PoseParts.Pivot));
            Assert.That(NodePose.Stale(new NodePose(0.5f, 0.5f, 180f, 253f, 312.5f, -830f, 1.04f, 1.04f, 1f, -4f), held), Is.EqualTo(PoseParts.Size));
            Assert.That(NodePose.Stale(new NodePose(0.5f, 0.5f, 180f, 252f, 312.5f, -831f, 1.04f, 1.04f, 1f, -4f), held), Is.EqualTo(PoseParts.Position));
            Assert.That(NodePose.Stale(new NodePose(0.5f, 0.5f, 180f, 252f, 312.5f, -830f, 1.04f, 1f, 1f, -4f), held), Is.EqualTo(PoseParts.Scale));
            Assert.That(NodePose.Stale(new NodePose(0.5f, 0.5f, 180f, 252f, 312.5f, -830f, 1.04f, 1.04f, 0f, -4f), held), Is.EqualTo(PoseParts.Scale));
            Assert.That(NodePose.Stale(Card(rotZ: -4.5f), held), Is.EqualTo(PoseParts.Rotation));
        }

        [Test]
        public void Stale_FlagsEveryPartThatMoved()
        {
            var want = new NodePose(0f, 1f, 10f, 10f, 1f, -1f, 2f, 2f, 1f, 90f);
            Assert.That(NodePose.Stale(want, Card()),
                Is.EqualTo(PoseParts.Pivot | PoseParts.Size | PoseParts.Position | PoseParts.Scale | PoseParts.Rotation));
        }

        [Test]
        public void Stale_IsBitForBit()
        {
            // Unity's Vector2 == takes a move under 1e-5 px as no move; a tween's last frames move that little
            float x = 1f;
            float near = x + 1.2e-7f;   // one float step at 1: far under 1e-5, so an approximate compare would call it no move
            Assert.That(near, Is.Not.EqualTo(x));
            Assert.That(NodePose.Stale(Card(posX: near), Card(posX: x)), Is.EqualTo(PoseParts.Position));
        }

        [Test]
        public void Stale_NegativeZero_IsHeld()
        {
            // -(rot + prop rotate) is -0 for an unrotated node; the RectTransform holds the 0 it was given
            Assert.That(NodePose.Stale(Card(rotZ: -0f), Card(rotZ: 0f)), Is.EqualTo(PoseParts.None));
        }

        [Test]
        public void Stale_NaN_IsAlwaysWritten()
        {
            // UiNode passes NaN as the held rotation when it cannot vouch for it (never written, or written from outside)
            Assert.That(NodePose.Stale(Card(), Card(rotZ: float.NaN)), Is.EqualTo(PoseParts.Rotation));
            Assert.That(NodePose.Stale(Card(rotZ: float.NaN), Card(rotZ: float.NaN)), Is.EqualTo(PoseParts.Rotation));
            Assert.That(NodePose.Stale(Card(posX: float.NaN), Card(posX: float.NaN)), Is.EqualTo(PoseParts.Position));
        }
    }
}
