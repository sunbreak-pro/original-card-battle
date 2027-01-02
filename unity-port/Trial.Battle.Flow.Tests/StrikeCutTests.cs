// dotnet-only: the light of a blow (StrikeCut): pointed, on the blow's own side of the reach, landing on time and soon gone.
using System.Linq;
using Depiction;
using NUnit.Framework;

namespace Trial.Battle.Flow.Tests
{
    public class StrikeCutTests
    {
        private const float Lands = 60f, Near = 220f, Far = 148f;
        private static readonly StagePoint Chest = new StagePoint(200f, 200f);
        private static readonly StrikeSystem[] Systems = { StrikeSystem.Slash, StrikeSystem.Thrust, StrikeSystem.Sweep, StrikeSystem.Strike };

        private static CutMesh At(StrikeSystem system, float ms, bool towardLeft = false, float near = Near, float far = Far)
        {
            var mesh = new CutMesh();
            new StrikeCut(system, Chest, towardLeft, near, far, 380f, 12f, Lands).Build(ms, mesh);
            return mesh;
        }

        [Test]
        public void EveryTriangleIsWhole_AndNoNumberIsLost([ValueSource(nameof(Systems))] StrikeSystem system)
        {
            for (float ms = 0f; ms <= 300f; ms += 5f)
            {
                CutMesh m = At(system, ms);
                Assert.That(m.Triangles.Count % 3, Is.EqualTo(0));
                Assert.That(m.Triangles.All(i => i >= 0 && i < m.Vertices.Count), Is.True);
                Assert.That(m.Vertices.All(v => !float.IsNaN(v.X + v.Y + v.White + v.Alpha) && v.Alpha >= 0f && v.Alpha <= 1f), Is.True, "at " + ms);
            }
        }

        [Test]
        public void TheLightGrowsUntilItLands_ThenThrowsSparks_AndIsGone([ValueSource(nameof(Systems))] StrikeSystem system)
        {
            int before = At(system, Lands - 1f).Vertices.Count;
            Assert.That(before, Is.GreaterThan(0));
            Assert.That(At(system, Lands + 1f).Vertices.Count, Is.GreaterThan(before), "the flash and the sparks");
            float total = new StrikeCut(system, Chest, false, Near, Far, 380f, 12f, Lands).TotalMs;
            Assert.That(total - Lands, Is.LessThanOrEqualTo(250f));
            Assert.That(At(system, total).Vertices, Is.Empty);
        }

        [Test]
        public void AnEnemysBlowIsTheMirrorOfThePlayers([ValueSource(nameof(Systems))] StrikeSystem system)
        {
            // Before it lands: the sparks are thrown by one table, so they are not mirrored.
            CutMesh right = At(system, 40f), left = At(system, 40f, true);
            Assert.That(left.Vertices.Count, Is.EqualTo(right.Vertices.Count));
            Assert.That(left.Vertices.Min(v => v.X), Is.EqualTo(400f - right.Vertices.Max(v => v.X)).Within(1.5f));
            Assert.That(left.Vertices.Max(v => v.X), Is.EqualTo(400f - right.Vertices.Min(v => v.X)).Within(1.5f));
            Assert.That(left.Vertices.Min(v => v.Y), Is.EqualTo(right.Vertices.Min(v => v.Y)).Within(1.5f));
        }

        [TestCase(StrikeSystem.Slash)]
        [TestCase(StrikeSystem.Thrust)]
        [TestCase(StrikeSystem.Sweep)]
        public void TheCutKeepsToItsReach_BesideAnotherFigure(StrikeSystem system)
        {
            CutMesh m = At(system, Lands - 1f, false, 90f, 70f);
            float left = m.Vertices.Where(v => v.Alpha > 0.5f).Min(v => v.X), right = m.Vertices.Where(v => v.Alpha > 0.5f).Max(v => v.X);
            Assert.That(left, Is.GreaterThan(Chest.X - 90f - 4f));
            Assert.That(right, Is.LessThan(Chest.X + 70f + 4f));
        }

        [Test]
        public void ABlowThatHasLanded_FlashesAtOnce()
        {
            var mesh = new CutMesh();
            var wall = new StrikeCut(StrikeSystem.Strike, Chest, false, Near, Far, 380f, 12f, 0f);
            wall.Build(2f, mesh);
            Assert.That(mesh.Vertices.Max(v => v.White), Is.EqualTo(1f));
            Assert.That(wall.TotalMs, Is.LessThan(250f));
        }

        [Test]
        public void ABrokenGuardThrowsItsShardsOut_AndTheyGo()
        {
            var early = new CutMesh();
            var late = new CutMesh();
            StrikeCut.BuildShards(Chest, false, 10f, early);
            StrikeCut.BuildShards(Chest, false, 300f, late);
            Assert.That(late.Vertices.Max(v => v.X), Is.GreaterThan(early.Vertices.Max(v => v.X) + 40f));
            StrikeCut.BuildShards(Chest, false, StrikeCut.ShardMs, late);
            Assert.That(late.Vertices, Is.Empty);
        }

        [Test]
        public void TheSplash_RisesFromTheFloor_AndIsGoneAtItsEnd()
        {
            var mesh = new CutMesh();
            var feet = new StagePoint(StrikeCut.SplashW / 2f, StrikeCut.SplashH);
            for (float ms = 20f; ms < StrikeCut.SplashMs; ms += 20f)
            {
                StrikeCut.BuildSplash(feet, ms, mesh);
                Assert.That(mesh.Vertices.All(v => v.X > 0f && v.X < StrikeCut.SplashW && v.Y > 0f && v.Y < StrikeCut.SplashH + 24f), Is.True, ms + " ms");
                if (ms < 300f) Assert.That(mesh.Vertices, Is.Not.Empty);
            }
            StrikeCut.BuildSplash(feet, StrikeCut.SplashMs, mesh);
            Assert.That(mesh.Vertices, Is.Empty);
        }
    }
}
