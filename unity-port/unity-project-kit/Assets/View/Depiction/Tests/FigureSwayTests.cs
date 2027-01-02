using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Depiction.Tests
{
    public class FigureSwayTests
    {
        private const int Columns = 32, Rows = 64;

        private static float[] At(string artId, float seconds, float strength = 1f)
        {
            var grid = new SwayGrid(FigureSway.Of(artId), Columns, Rows);
            var moved = new float[2 * grid.PointCount];
            grid.At(seconds, strength, moved);
            return moved;
        }

        // The largest move, in picture px, of the points inside a box over one loop.
        private static float Reach(string artId, float x0, float y0, float x1, float y1)
        {
            SwaySpec spec = FigureSway.Of(artId);
            float reach = 0f;
            for (int step = 0; step < 24; step++)
            {
                float[] moved = At(artId, spec.LoopSeconds * step / 24f);
                for (int r = 0, i = 0; r <= Rows; r++)
                    for (int c = 0; c <= Columns; c++, i++)
                    {
                        float x = spec.ArtWidth * c / Columns, y = spec.ArtHeight * r / Rows;
                        if (x < x0 || x > x1 || y < y0 || y > y1) continue;
                        float dx = moved[2 * i] * spec.ArtWidth, dy = moved[2 * i + 1] * spec.ArtHeight;
                        reach = Math.Max(reach, (float)Math.Sqrt(dx * dx + dy * dy));
                    }
            }
            return reach;
        }

        [Test]
        public void OnlyAnEnemyWithASpec_Sways()
        {
            Assert.That(FigureSway.Of("polearm_warped"), Is.Not.Null);
            Assert.That(FigureSway.Of("no_such_enemy"), Is.Null);
            Assert.That(FigureSway.Of(""), Is.Null);
            Assert.That(FigureSway.Of(null), Is.Null);
        }

        [Test]
        public void TheLoop_EndsWhereItBegan()
        {
            foreach (string id in FigureSway.All.Keys)
                Assert.That(At(id, FigureSway.Of(id).LoopSeconds), Is.EqualTo(At(id, 0f)).Within(1e-5f), id);
        }

        [Test]
        public void NoStrength_IsTheStillPicture()
        {
            Assert.That(At("polearm_warped", 1.3f, 0f), Is.All.EqualTo(0f));
        }

        [Test]
        public void ThePlantedSpear_LeansWithTheBody_AboutItsFoot_AndStaysStraight()
        {
            SwaySpec spec = FigureSway.Of("polearm_warped");
            var grid = FigureSway.GridOf(spec);
            var moved = new float[2 * grid.PointCount];
            for (int step = 0; step < 24; step++)
            {
                grid.At(spec.LoopSeconds * step / 24f, FigureSway.Strength, moved);
                SwayPoint foot = grid.Moved(new SwayPoint(95f, 1460f), moved), middle = grid.Moved(new SwayPoint(95f, 840f), moved), top = grid.Moved(new SwayPoint(95f, 240f), moved);
                Assert.That(foot.X, Is.EqualTo(95f).Within(0.6f));
                Assert.That((middle.X - 95f) * 2f, Is.EqualTo(top.X - 95f).Within(1.5f), "no bend at the hand");
            }
        }

        [Test]
        public void ARigidPart_KeepsItsShape_AtTheStrengthTheGamePlays()
        {
            foreach (KeyValuePair<string, SwaySpec> entry in FigureSway.All)
            {
                SwaySpec spec = entry.Value;
                var grid = FigureSway.GridOf(spec);
                var moved = new float[2 * grid.PointCount];
                foreach (SwayRigid part in spec.Rigid)
                    for (int step = 0; step < 24; step++)
                    {
                        grid.At(spec.LoopSeconds * step / 24f, FigureSway.Strength, moved);
                        SwayPoint[] line = part.Zone.Line;
                        float cx = 0f, cy = 0f;
                        foreach (SwayPoint p in line) { cx += p.X / line.Length; cy += p.Y / line.Length; }
                        for (int k = 1; k < line.Length; k++)
                        {
                            // two points halfway between the outline and its middle, inside whole cells of the part
                            var a = new SwayPoint((line[k - 1].X + cx) / 2f, (line[k - 1].Y + cy) / 2f);
                            var b = new SwayPoint((line[k].X + cx) / 2f, (line[k].Y + cy) / 2f);
                            if (part.Zone.Weight(a.X, a.Y, out _) < 1f || part.Zone.Weight(b.X, b.Y, out _) < 1f) continue;
                            float before = Far(a, b), after = Far(grid.Moved(a, moved), grid.Moved(b, moved));
                            Assert.That(after, Is.EqualTo(before).Within(before * 0.03f + 0.5f), entry.Key);
                        }
                    }
            }
        }

        private static float Far(SwayPoint a, SwayPoint b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

        [Test]
        public void TheFeet_StayOnTheFloorLine()
        {
            Assert.That(Reach("polearm_warped", 0f, 1440f, 640f, 1536f), Is.LessThan(0.6f));
        }

        [Test]
        public void TheHeadAndTheTail_MoveEnoughToSee()
        {
            // the body stands 320 px tall on the screen, so 4 picture px are about one
            Assert.That(Reach("polearm_warped", 280f, 440f, 420f, 560f), Is.GreaterThan(7f));
            Assert.That(Reach("polearm_warped", 560f, 1200f, 640f, 1350f), Is.GreaterThan(14f));
        }

        [TestCase("shadow_hound", 0f, 590f, 1110f, 630f)]
        [TestCase("sprout_stag", 0f, 855f, 719f, 907f)]
        [TestCase("mushroom_folk", 0f, 775f, 930f, 890f)]
        [TestCase("forest_slime", 0f, 745f, 882f, 850f)]
        [TestCase("sprout_stag_bud", 0f, 700f, 640f, 834f)]
        [TestCase("snare_bloom", 690f, 900f, 960f, 1020f)]
        [TestCase("twig_imp", 200f, 1000f, 390f, 1084f)]
        [TestCase("forest_piper", 620f, 985f, 922f, 1086f)]
        [TestCase("twig_imp_b", 390f, 1030f, 470f, 1080f)]
        [TestCase("vine_crown_stag", 300f, 1320f, 1160f, 1656f)]
        public void ABeastsFeet_StayOnTheFloorLine(string id, float x0, float y0, float x1, float y1)
        {
            Assert.That(Reach(id, x0, y0, x1, y1), Is.LessThan(0.6f));
        }

        [Test]
        public void TwoSeedsSideBySide_DoNotRiseTogether()
        {
            SwaySpec spec = FigureSway.Of("forest_pelter");
            float apart = FigureSway.UnitOffsetSeconds * spec.HoverTurns / spec.LoopSeconds % 1f;
            Assert.That(apart, Is.InRange(0.2f, 0.8f));
        }

        [Test]
        public void TheStagsHeadAndAntlers_MoveAsOnePiece_AndItsLeavesStream()
        {
            SwaySpec spec = FigureSway.Of("vine_crown_stag");
            var grid = FigureSway.GridOf(spec);
            var moved = new float[2 * grid.PointCount];
            for (int step = 0; step < 24; step++)
            {
                grid.At(spec.LoopSeconds * step / 24f, 1.6f, moved);
                SwayPoint tip = grid.Moved(new SwayPoint(160f, 230f), moved), nose = grid.Moved(new SwayPoint(270f, 530f), moved), horn = grid.Moved(new SwayPoint(670f, 200f), moved);
                Assert.That(nose.X - tip.X, Is.EqualTo(110f).Within(0.05f));
                Assert.That(nose.Y - tip.Y, Is.EqualTo(300f).Within(0.05f));
                Assert.That(horn.X - tip.X, Is.EqualTo(510f).Within(0.05f));
                Assert.That(horn.Y - tip.Y, Is.EqualTo(-30f).Within(0.05f));
            }
            Assert.That(Reach("vine_crown_stag", 150f, 120f, 690f, 540f), Is.InRange(14f, 30f));
            Assert.That(Reach("vine_crown_stag", 1400f, 1000f, 1580f, 1400f), Is.GreaterThan(20f));
        }

        [Test]
        public void NeighbouringPoints_NeverCross()
        {
            foreach (KeyValuePair<string, SwaySpec> entry in FigureSway.All)
                for (int step = 0; step < 24; step++)
                {
                    float[] moved = At(entry.Key, entry.Value.LoopSeconds * step / 24f, FigureSway.Strength);
                    for (int r = 0; r <= Rows; r++)
                        for (int c = 0; c <= Columns; c++)
                        {
                            int i = r * (Columns + 1) + c;
                            if (c < Columns) Assert.That(1f / Columns + moved[2 * (i + 1)] - moved[2 * i], Is.GreaterThan(0f), entry.Key + " across");
                            if (r < Rows) Assert.That(1f / Rows + moved[2 * (i + Columns + 1) + 1] - moved[2 * i + 1], Is.GreaterThan(0f), entry.Key + " down");
                        }
                }
        }

        [Test]
        public void AWideBodyWithoutAHeadOrLimbs_SquashesAboutItsFeet()
        {
            var slime = new SwaySpec { ArtWidth = 1536f, ArtHeight = 900f, SquashDown = 0.05f, SquashOut = 0.04f };
            SwayGrid grid = FigureSway.GridOf(slime);
            Assert.That(grid.Columns, Is.GreaterThan(grid.Rows), "the cells follow the picture's shape");
            var moved = new float[2 * grid.PointCount];
            grid.At(FigureSway.LoopSeconds / 8f, 1f, moved);   // the press at its deepest
            int bottomLeft = grid.Rows * (grid.Columns + 1);
            Assert.That(moved[0], Is.EqualTo(-0.02f).Within(1e-5f), "the left edge goes out");
            Assert.That(moved[1], Is.EqualTo(0.05f).Within(1e-5f), "the top comes down");
            Assert.That(moved[2 * bottomLeft + 1], Is.EqualTo(0f).Within(1e-6f), "the foot line stays");
        }

        [Test]
        public void ASoftBody_NarrowsAsItStretches_AndItsSkirtLiesStill()
        {
            SwayGrid grid = FigureSway.GridOf(new SwaySpec
            {
                ArtWidth = 1000f, ArtHeight = 1000f, BreathLift = 20f, BreathTop = 200f, Waist = 800f, BreathOut = -0.04f, BreathMiddle = 500f,
            });
            var moved = new float[2 * grid.PointCount];
            grid.At(FigureSway.LoopSeconds / 8f, 1f, moved);   // the breath at its fullest
            Assert.That(moved[1], Is.EqualTo(-0.02f).Within(1e-5f), "the top rises");
            Assert.That(moved[0], Is.EqualTo(0.02f).Within(1e-5f), "its left edge comes in");
            int foot = grid.Rows * (grid.Columns + 1);
            Assert.That(moved[2 * foot], Is.EqualTo(0f).Within(1e-6f));
            Assert.That(moved[2 * foot + 1], Is.EqualTo(0f).Within(1e-6f));
        }

        [Test]
        public void AFloatingBody_RisesWhole()
        {
            SwayGrid grid = FigureSway.GridOf(new SwaySpec { ArtWidth = 1000f, ArtHeight = 1000f, Hover = 20f });
            var moved = new float[2 * grid.PointCount];
            grid.At(FigureSway.LoopSeconds / 4f, 1f, moved);
            for (int i = 0; i < grid.PointCount; i++)
            {
                Assert.That(moved[2 * i], Is.EqualTo(0f).Within(1e-6f));
                Assert.That(moved[2 * i + 1], Is.EqualTo(-0.02f).Within(1e-6f));
            }
        }

        // The largest change, in picture px, of the distance between two grid points inside a rigid part over one loop.
        private static float Bend(SwaySpec spec, float strength)
        {
            SwayGrid grid = FigureSway.GridOf(spec);
            var moved = new float[2 * grid.PointCount];
            float worst = 0f;
            foreach (SwayRigid part in spec.Rigid)
            {
                var inside = new List<int>();
                for (int i = 0; i < grid.PointCount; i++)
                {
                    float x = spec.ArtWidth * (i % (grid.Columns + 1)) / grid.Columns, y = spec.ArtHeight * (i / (grid.Columns + 1)) / grid.Rows;
                    float still = 0f;
                    foreach (SwayZone z in spec.Still) still = Math.Max(still, z.Weight(x, y, out _));
                    if (still <= 0f && part.Zone.Weight(x, y, out _) >= 1f) inside.Add(i);
                }
                Assert.That(inside.Count, Is.GreaterThan(8), "the part holds enough points to test");
                for (int step = 0; step < 24; step++)
                {
                    grid.At(spec.LoopSeconds * step / 24f, strength, moved);
                    foreach (int a in inside)
                        foreach (int b in inside)
                        {
                            float x = spec.ArtWidth * (a % (grid.Columns + 1) - b % (grid.Columns + 1)) / grid.Columns;
                            float y = spec.ArtHeight * (a / (grid.Columns + 1) - b / (grid.Columns + 1)) / grid.Rows;
                            float mx = x + (moved[2 * a] - moved[2 * b]) * spec.ArtWidth, my = y + (moved[2 * a + 1] - moved[2 * b + 1]) * spec.ArtHeight;
                            worst = Math.Max(worst, (float)Math.Abs(Math.Sqrt(mx * mx + my * my) - Math.Sqrt(x * x + y * y)));
                        }
                }
            }
            return worst;
        }

        [Test]
        public void ARigidPart_KeepsItsShape()
        {
            Assert.That(FigureSway.Of("polearm_warped").Rigid, Is.Not.Empty, "the head is one");
            foreach (SwaySpec spec in FigureSway.All.Values)
                if (spec.Rigid.Length > 0) Assert.That(Bend(spec, 1.6f), Is.LessThan(0.05f));
        }

        [Test]
        public void AnOutlinedZone_IsWholeInside_AndFadesOutside()
        {
            // an L, so the notch at (80, 20) is outside though the box around it is not
            SwayZone zone = SwayZone.Inside(10f, new SwayPoint(0f, 0f), new SwayPoint(40f, 0f), new SwayPoint(40f, 60f), new SwayPoint(100f, 60f),
                new SwayPoint(100f, 100f), new SwayPoint(0f, 100f));
            Assert.That(zone.Weight(20f, 50f, out _), Is.EqualTo(1f));
            Assert.That(zone.Weight(80f, 20f, out _), Is.EqualTo(0f));
            Assert.That(zone.Weight(105f, 80f, out _), Is.EqualTo(0.5f).Within(1e-4f));
        }

        [Test]
        public void ARigidPartWithoutTilt_OnlyMoves()
        {
            var spec = new SwaySpec
            {
                ArtWidth = 1000f, ArtHeight = 1000f,
                Limbs = new[] { new SwayLimb { Zone = new SwayZone(200f, 300f, new SwayPoint(500f, 900f), new SwayPoint(500f, 300f)), Angle = 0.2f } },
                Rigid = new[] { new SwayRigid { Zone = SwayZone.Inside(60f, new SwayPoint(400f, 200f), new SwayPoint(600f, 200f), new SwayPoint(600f, 400f), new SwayPoint(400f, 400f)), Joint = new SwayPoint(500f, 420f), Bone = new SwayPoint(500f, 600f), Tilt = 0f } },
            };
            SwayGrid grid = FigureSway.GridOf(spec);
            var moved = new float[2 * grid.PointCount];
            grid.At(FigureSway.LoopSeconds / 8f, 1f, moved);
            int a = 16 * (grid.Columns + 1) + 28, b = 24 * (grid.Columns + 1) + 36;
            Assert.That(Math.Abs(moved[2 * a]), Is.GreaterThan(0.02f));
            Assert.That(moved[2 * a], Is.EqualTo(moved[2 * b]).Within(1e-6f));
            Assert.That(moved[2 * a + 1], Is.EqualTo(moved[2 * b + 1]).Within(1e-6f));
        }

        [Test]
        public void AClawOnABeatingWing_RidesTheWing_WithoutBending()
        {
            var wing = new SwayLimb { Zone = new SwayZone(150f, 260f, new SwayPoint(500f, 700f), new SwayPoint(900f, 300f)), Angle = 0.3f };
            var claw = new SwayRigid { Zone = new SwayZone(60f, 110f, new SwayPoint(860f, 340f), new SwayPoint(900f, 300f)), Joint = new SwayPoint(850f, 350f), Bone = new SwayPoint(700f, 500f) };
            var spec = new SwaySpec { ArtWidth = 1100f, ArtHeight = 1000f, Limbs = new[] { wing }, Rigid = new[] { claw } };
            Assert.That(Bend(spec, 1f), Is.LessThan(0.05f));

            SwayGrid grid = FigureSway.GridOf(spec);
            var moved = new float[2 * grid.PointCount];
            grid.At(FigureSway.LoopSeconds / 8f, 1f, moved);
            int tip = (int)(0.3f * grid.Rows) * (grid.Columns + 1) + (int)(900f / 1100f * grid.Columns);
            Assert.That(moved[2 * tip + 1] * spec.ArtHeight, Is.GreaterThan(60f), "it still goes up and down with the wing");
        }
    }
}
