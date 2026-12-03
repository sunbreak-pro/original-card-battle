using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Trial.Geometry.Tests
{
    // #792: a box asked for the shadows it already draws keeps its mesh, and the explore beckon's moving glow is drawn
    // by a box of its own under the node's face. These tests pin the comparison and prove that the two boxes make the
    // face's own triangles.
    public class ShadowLayersTests
    {
        // ExploreNodeView's face (explore.css:88), its reachable / jump / boss states, and a strata chamber's corners
        private const string FaceCss = "position: absolute; inset: 0; display: flex; align-items: center; justify-content: center; background: var(--panel-solid); border: 2px solid var(--steel); border-radius: var(--radius-panel); box-shadow: var(--shadow-card); transition: border-color 300ms, box-shadow 300ms, background-color 300ms;";
        private const string ReachableCss = "border-color: var(--amber); animation: ocbg-explore-beckon 2.4s ease-in-out infinite;";
        private const string JumpCss = "border: 2px dashed var(--amber); box-shadow: var(--shadow-reach); animation: ocbg-explore-beckon 2.4s ease-in-out infinite;";
        private const string BossCss = "outline: 2px solid var(--boss); outline-offset: 4px;";
        private const string ChamberCss = "border-radius: 58% 42% 55% 45% / 50% 60% 40% 50%; background: linear-gradient(180deg, #2a3346, #141925); border: 3px solid var(--amber); box-shadow: none;";
        private const string BeckonAnim = "ocbg-explore-beckon 2.4s ease-in-out infinite";

        private static BoxShadow Layer(float blur) => new BoxShadow(0f, 0f, blur, 2f, DsTokens.Amber.MulAlpha(0.38f));

        [Test]
        public void Identical_IsBitForBit()
        {
            BoxShadow a = Layer(18f);
            Assert.That(ShadowLayers.Identical(a, Layer(18f)), Is.True);
            // BoxShadow.Equals lets these pass; a drawn value that close is still a different picture
            BoxShadow near = Layer(18f + 2e-5f);
            Assert.That(a.Equals(near), Is.True);
            Assert.That(ShadowLayers.Identical(a, near), Is.False);
            Assert.That(ShadowLayers.Identical(a, a.WithColor(DsTokens.Amber.MulAlpha(0.3801f))), Is.False);
            Assert.That(ShadowLayers.Identical(a, new BoxShadow(0f, 0f, 18f, 2f, a.Color, inset: true)), Is.False);
        }

        [Test]
        public void SameRange_ComparesTheGivenLayersOnly()
        {
            BoxShadow[] src = { DsTokens.ShadowCard[0], Layer(9f), Layer(18f) };
            Assert.That(ShadowLayers.SameRange(new List<BoxShadow> { src[0] }, src, 0, 1), Is.True);
            Assert.That(ShadowLayers.SameRange(new List<BoxShadow> { src[1], src[2] }, src, 1, 2), Is.True);
            Assert.That(ShadowLayers.SameRange(new List<BoxShadow> { src[1] }, src, 1, 2), Is.False);
            Assert.That(ShadowLayers.SameRange(new List<BoxShadow> { src[2] }, src, 1, 1), Is.False);
            // none drawn and none asked for (null on either side is none)
            Assert.That(ShadowLayers.SameRange(null, src, 3, 0), Is.True);
            Assert.That(ShadowLayers.SameRange(new List<BoxShadow>(), null, 0, 0), Is.True);
            Assert.That(ShadowLayers.SameRange(null, src, 0, 1), Is.False);
        }

        [Test]
        public void SameRange_AllocatesNothing()
        {
            BoxShadow[] src = { DsTokens.ShadowCard[0], Layer(9f) };
            IReadOnlyList<BoxShadow> drawn = new List<BoxShadow> { src[0] };
            IReadOnlyList<BoxShadow> source = src;
            ShadowLayers.SameRange(drawn, source, 0, 1);   // JIT before measuring
            ShadowLayers.SplitAt(source, 1);
            long before = GC.GetAllocatedBytesForCurrentThread();
            bool all = true;
            for (int i = 0; i < 10000; i++)
            {
                all &= ShadowLayers.SameRange(drawn, source, 0, 1);
                all &= ShadowLayers.SplitAt(source, 1) == 1;
            }
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.That(all, Is.True);
            Assert.That(after - before, Is.EqualTo(0L));
        }

        [Test]
        public void SplitAt_KeepsAListWithAnInsetLayerWhole()
        {
            BoxShadow[] outer = { DsTokens.ShadowCard[0], Layer(9f) };
            Assert.That(ShadowLayers.SplitAt(outer, 1), Is.EqualTo(1));
            Assert.That(ShadowLayers.SplitAt(outer, 5), Is.EqualTo(2));
            Assert.That(ShadowLayers.SplitAt(outer, -1), Is.EqualTo(0));
            Assert.That(ShadowLayers.SplitAt(null, 1), Is.EqualTo(0));
            BoxShadow[] withInset = { DsTokens.ShadowCard[0], new BoxShadow(0f, 0f, 4f, 0f, DsTokens.Amber, inset: true) };
            Assert.That(ShadowLayers.SplitAt(withInset, 1), Is.EqualTo(2));
            // an inset layer the box keeps does not stop the split
            BoxShadow[] insetFirst = { withInset[1], Layer(9f) };
            Assert.That(ShadowLayers.SplitAt(insetFirst, 1), Is.EqualTo(1));
        }

        /// <summary>The beckon sampled at every 60 fps frame of one 2.4 s cycle, as CssAnimator samples it.</summary>
        private static List<BoxShadow[]> BeckonFrames()
        {
            CssAnimation a = CssAnimation.Parse(BeckonAnim);
            var frames = new List<BoxShadow[]>();
            for (int f = 0; f <= 144; f++)
            {
                Assert.That(a.TrySample(f * 1000f / 60f, out AnimProps p), Is.True);
                frames.Add(p.BoxShadows);
            }
            return frames;
        }

        [Test]
        public void Beckon_OnlyTheGlowMoves()
        {
            List<BoxShadow[]> frames = BeckonFrames();
            BoxShadow card = frames[0][0];
            Assert.That(card, Is.EqualTo(DsTokens.ShadowCard[0]));
            int glowChanges = 0;
            for (int i = 0; i < frames.Count; i++)
            {
                BoxShadow[] s = frames[i];
                Assert.That(s.Length, Is.EqualTo(2));
                Assert.That(ShadowLayers.SplitAt(s, 1), Is.EqualTo(1));
                // the face's layer repeats bit for bit, so the face is never meshed again while the node beckons
                Assert.That(ShadowLayers.SameRange(new List<BoxShadow> { card }, s, 0, 1), Is.True, "frame " + i);
                if (i > 0 && !ShadowLayers.SameRange(new List<BoxShadow> { frames[i - 1][1] }, s, 1, 1)) glowChanges++;
            }
            // the glow does move (it is meshed again on the frames it changes)
            Assert.That(glowChanges, Is.GreaterThan(100));
            // 2.4 s ease-in-out: at 1.2 s the glow is 0 0 18px 2px amber 38 %
            Assert.That((frames[72][1].Blur, frames[72][1].Spread), Is.EqualTo((18f, 2f)));
            Assert.That(frames[72][1].Color.A, Is.EqualTo(0.38f).Within(1e-5f));
        }

        private static MeshBuilder Build(RectF box, BoxStyle s, float feather)
        {
            var mb = new MeshBuilder();
            BoxMesh.Build(box, s, feather, mb);
            return mb;
        }

        private static void AssertSameMesh(MeshBuilder expected, MeshBuilder actual, string what)
        {
            Assert.That(actual.VertexCount, Is.EqualTo(expected.VertexCount), what + " vertices");
            Assert.That(actual.Idx.Count, Is.EqualTo(expected.Idx.Count), what + " indices");
            for (int i = 0; i < expected.VertexCount; i++)
            {
                Assert.That(actual.Pos[i].X == expected.Pos[i].X && actual.Pos[i].Y == expected.Pos[i].Y, Is.True, what + " position " + i);
                Assert.That(actual.Col[i].Equals(expected.Col[i]), Is.True, what + " colour " + i);
            }
            for (int i = 0; i < expected.Idx.Count; i++) Assert.That(actual.Idx[i], Is.EqualTo(expected.Idx[i]), what + " index " + i);
        }

        [TestCase(FaceCss + ReachableCss, 88f, 88f, TestName = "Split_GivesTheFacesTriangles(reachable node)")]
        [TestCase(FaceCss + JumpCss, 72f, 72f, TestName = "Split_GivesTheFacesTriangles(jump target, smaller map)")]
        [TestCase(FaceCss + ReachableCss + BossCss, 88f, 88f, TestName = "Split_GivesTheFacesTriangles(boss)")]
        [TestCase(ChamberCss + " animation: ocbg-explore-beckon 2.4s ease-in-out infinite;", 170f, 104f, TestName = "Split_GivesTheFacesTriangles(strata chamber)")]
        public void Split_GivesTheFacesTriangles(string css, float w, float h)
        {
            // The face drawing both layers, against the glow box (drawn first, as the face's earlier sibling) followed
            // by the face drawing the card shadow: the same vertices, colours and triangles in the same order.
            var box = new RectF(0f, 0f, w, h);
            BoxStyle face = Css.Box(css);
            List<BoxShadow[]> frames = BeckonFrames();
            foreach (int f in new[] { 0, 1, 7, 30, 59, 72, 101, 143 })
            {
                BoxShadow[] s = frames[f];
                BoxStyle whole = face.Clone();
                whole.Shadows = new List<BoxShadow>(s);
                BoxStyle top = face.Clone();
                top.Shadows = new List<BoxShadow> { s[0] };
                var under = new BoxStyle { Radius = face.Radius, Shadows = new List<BoxShadow> { s[1] } };
                foreach (float feather in new[] { 1f, 1f / 1.04f, 0.5f })
                {
                    MeshBuilder split = Build(box, under, feather);
                    split.Append(Build(box, top, feather));
                    AssertSameMesh(Build(box, whole, feather), split, "frame " + f + " feather " + feather);
                }
            }
        }
    }
}
