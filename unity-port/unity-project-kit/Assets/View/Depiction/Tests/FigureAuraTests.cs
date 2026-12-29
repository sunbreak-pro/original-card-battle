using System.Collections.Generic;
using NUnit.Framework;

namespace Depiction.Tests
{
    public class FigureAuraTests
    {
        private static List<AuraDot> Dots(AuraSpec spec, float turn)
        {
            var behind = new List<AuraDot>();
            var front = new List<AuraDot>();
            FigureAura.Fill(spec, turn, p => p, behind, front);
            behind.AddRange(front);
            return behind;
        }

        [Test]
        public void EveryAura_RidesOnASway()
        {
            Assert.That(FigureAura.All.Keys, Is.Not.Empty);
            foreach (string id in FigureAura.All.Keys) Assert.That(FigureSway.Of(id), Is.Not.Null, id);
            Assert.That(FigureAura.Of("polearm_warped"), Is.Null);
            Assert.That(FigureAura.Of(null), Is.Null);
        }

        [Test]
        public void WhereTheLoopCloses_NothingThatShows_Jumps()
        {
            foreach (KeyValuePair<string, AuraSpec> entry in FigureAura.All)
            {
                List<AuraDot> start = Dots(entry.Value, 0f), end = Dots(entry.Value, 0.9999f);
                Assert.That(end.Count, Is.EqualTo(start.Count));
                for (int i = 0; i < start.Count; i++)
                {
                    Assert.That(end[i].Alpha, Is.EqualTo(start[i].Alpha).Within(0.01f), entry.Key + " " + i);
                    if (start[i].Alpha < 0.02f) continue;   // a new wisp is born unseen where the old one ended
                    Assert.That(end[i].X, Is.EqualTo(start[i].X).Within(2f), entry.Key + " " + i);
                    Assert.That(end[i].Y, Is.EqualTo(start[i].Y).Within(2f), entry.Key + " " + i);
                }
            }
        }

        [Test]
        public void ADot_HasASizeAndAnAlphaThatCanBeDrawn([Values(0f, 0.21f, 0.5f, 0.83f)] float turn)
        {
            foreach (AuraSpec spec in FigureAura.All.Values)
                foreach (AuraDot d in Dots(spec, turn))
                {
                    Assert.That(d.Alpha, Is.InRange(0f, 1f));
                    Assert.That(d.W, Is.GreaterThan(0f));
                    Assert.That(d.H, Is.GreaterThan(0f));
                    Assert.That(d.Shape, Is.InRange(0, FigureAura.Shapes - 1));
                }
        }

        [Test]
        public void TheMiasma_LeavesTheMouthWhereTheHeadIsNow()
        {
            AuraSpec hound = FigureAura.Of("shadow_hound");
            var behind = new List<AuraDot>();
            var front = new List<AuraDot>();
            FigureAura.Fill(hound, 0.3f, p => new SwayPoint(p.X + 10f, p.Y - 20f), behind, front);
            List<AuraDot> still = Dots(hound, 0.3f);
            Assert.That(front[0].X - still[0].X, Is.EqualTo(10f).Within(1e-3f));
            Assert.That(front[0].Y - still[0].Y, Is.EqualTo(-20f).Within(1e-3f));
        }

        [Test]
        public void AFloatingBodysShadow_StaysOnTheGround_BehindIt()
        {
            var behind = new List<AuraDot>();
            var front = new List<AuraDot>();
            FigureAura.Fill(FigureAura.Of("vine_crown_stag_sprout"), 0.3f, p => new SwayPoint(p.X + 10f, p.Y - 13f), behind, front);
            Assert.That(behind.Count, Is.EqualTo(2));
            foreach (AuraDot d in behind)
            {
                Assert.That(d.X, Is.EqualTo(356f));
                Assert.That(d.Y, Is.EqualTo(910f));
                Assert.That(d.H, Is.LessThan(d.W / 4f));
            }
            Assert.That(front[0].Y, Is.EqualTo(359f).Within(1e-3f), "the light in the whirl rides on it");
        }

        [Test]
        public void EveryShape_FadesOutBeforeItsEdge()
        {
            for (int shape = 0; shape < FigureAura.Shapes; shape++)
            {
                float most = 0f;
                for (int i = 0; i <= 40; i++)
                {
                    float at = i / 20f - 1f;
                    Assert.That(FigureAura.Density(shape, at, -1f), Is.EqualTo(0f).Within(0.01f));
                    Assert.That(FigureAura.Density(shape, 1f, at), Is.EqualTo(0f).Within(0.01f));
                    for (int j = 0; j <= 40; j++) most = System.Math.Max(most, FigureAura.Density(shape, at, j / 20f - 1f));
                }
                Assert.That(most, Is.InRange(0.5f, 1f), "shape " + shape);
            }
        }
    }
}
