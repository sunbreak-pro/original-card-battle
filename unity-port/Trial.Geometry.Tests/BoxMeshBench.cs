using System;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;

namespace Trial.Geometry.Tests
{
    // #792: the cost of meshing the explore beckon's glow box and a node's face box. Run by hand (it times, it does
    // not check): dotnet test unity-port/Trial.Geometry.Tests --filter "FullyQualifiedName~BoxMeshBench"
    [Explicit("timing, run by hand")]
    public class BoxMeshBench
    {
        private const string FaceCss = "position: absolute; inset: 0; display: flex; align-items: center; justify-content: center; background: var(--panel-solid); border: 2px solid var(--amber); border-radius: var(--radius-panel); box-shadow: var(--shadow-card);";

        private static void Time(string what, BoxStyle s, RectF box)
        {
            var mb = new MeshBuilder();
            for (int i = 0; i < 400; i++) { mb.Clear(); BoxMesh.Build(box, s, 1f, mb); }
            // the machine may be busy: the fastest of 20 batches of 50 builds
            const int Batches = 20, N = 50;
            double best = double.MaxValue;
            GC.Collect();
            long a0 = GC.GetAllocatedBytesForCurrentThread();
            for (int k = 0; k < Batches; k++)
            {
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < N; i++) { mb.Clear(); BoxMesh.Build(box, s, 1f, mb); }
                sw.Stop();
                best = Math.Min(best, sw.Elapsed.TotalMilliseconds * 1000.0 / N);
            }
            long a1 = GC.GetAllocatedBytesForCurrentThread();
            TestContext.Out.WriteLine($"{what}: {best:0.0} us, {(a1 - a0) / (double)(Batches * N) / 1024.0:0.0} KB per build, {mb.VertexCount} vertices, {mb.TriangleCount} triangles");
        }

        [Test]
        public void GlowAndFace()
        {
            var box = new RectF(0f, 0f, 88f, 88f);
            BoxShadow mid = new BoxShadow(0f, 0f, 9f, 1f, DsTokens.Amber.MulAlpha(0.19f));
            BoxShadow peak = new BoxShadow(0f, 0f, 18f, 2f, DsTokens.Amber.MulAlpha(0.38f));
            BoxStyle face = Css.Box(FaceCss);
            Time("glow mid (9px 1px)", new BoxStyle { Radius = face.Radius, Shadows = new List<BoxShadow> { mid } }, box);
            Time("glow peak (18px 2px)", new BoxStyle { Radius = face.Radius, Shadows = new List<BoxShadow> { peak } }, box);
            BoxStyle chamber = Css.Box("border-radius: 58% 42% 55% 45% / 50% 60% 40% 50%;");
            Time("glow mid, chamber 170x104", new BoxStyle { Radius = chamber.Radius, Shadows = new List<BoxShadow> { mid } }, new RectF(0f, 0f, 170f, 104f));
            BoxStyle whole = face.Clone();
            whole.Shadows = new List<BoxShadow>(DsTokens.ShadowCard) { mid };
            Time("face with both layers (before the split)", whole, box);
            Time("face, card shadow only", face, box);
        }
    }
}
