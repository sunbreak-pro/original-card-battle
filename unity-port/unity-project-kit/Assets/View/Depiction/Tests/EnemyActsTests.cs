using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Depiction.Tests
{
    public class EnemyActsTests
    {
        private static ActPlayer Player(string id, float restMs = 0f) => new ActPlayer(EnemyActs.Of(id), restMs);

        private static void Run(ActPlayer p, float ms, Action each = null)
        {
            for (float t = 0f; t < ms; t += 5f)
            {
                p.Step(5f, 5f);
                each?.Invoke();
            }
        }

        [Test]
        public void EveryActReadsItsKeys_AndStandsOnASwayAndAHeight()
        {
            Assert.That(EnemyActs.Of("nobody"), Is.Null);
            foreach (string id in EnemyActs.Ids)
            {
                FoeActs foe = EnemyActs.Of(id);
                Assert.That(FigureSway.Of(id), Is.Not.Null, id);
                Assert.That(FigureHeights.Of(id), Is.GreaterThan(0f), id);
                float[] v = foe.Rest();
                foreach (FoeAct act in new[] { foe.Attack, foe.Hit, foe.Fall })
                {
                    Assert.That(act, Is.Not.Null, id);
                    Assert.DoesNotThrow(() => foe.Read(act, 100f, v), id);
                }
                string[] parts = foe.PartNames();
                if (parts.Length > 0) Assert.That(parts, Has.Member(FoeActs.BodyPart), id);
                foreach (ActPiece piece in foe.Pieces)
                    foreach (string bend in piece.Own) Assert.DoesNotThrow(() => foe.ChannelOf(bend), id);
                if (foe.Idle == null) continue;
                float[] end = foe.Rest();
                foe.Read(foe.Idle, 0f, v);
                foe.Read(foe.Idle, foe.Idle.PeriodMs, end);
                for (int c = 0; c < v.Length; c++) Assert.That(Math.IEEERemainder(end[c] - v[c], 360.0), Is.EqualTo(0.0).Within(0.001), id + " " + c);
            }
        }

        [Test]
        public void ABlowIsFurthestIn_WhenItLands()
        {
            foreach (string id in EnemyActs.Ids)
            {
                FoeActs foe = EnemyActs.Of(id);
                float[] v = foe.Rest();
                float most = 0f;
                for (float ms = 0f; ms <= ActPlayer.HoldMs; ms += 5f)
                {
                    foe.Read(foe.Attack, ms, v);
                    most = Math.Max(most, v[FoeActs.Go]);
                }
                foe.Read(foe.Attack, ActPlayer.ContactMs, v);
                Assert.That(v[FoeActs.Go], Is.EqualTo(most).Within(0.001f), id);
                Assert.That(most, Is.InRange(0.5f, 1f), id);
                foe.Read(foe.Attack, ActPlayer.WindUpMs - 60f, v);
                Assert.That(v[FoeActs.Go], Is.LessThan(0.35f), id + " still draws back");
            }
        }

        [Test]
        public void OneMotionTakesOverFromAnother_WithoutAJump()
        {
            foreach (string id in EnemyActs.Ids)
            {
                ActPlayer p = Player(id, 1300f);
                foreach ((ActKind kind, float at, float run) in new[]
                         {
                             (ActKind.Hit, 0f, 130f), (ActKind.Hit, 0f, 600f), (ActKind.Attack, 0f, 200f), (ActKind.Fall, 0f, 1700f),
                         })
                {
                    var before = (float[])p.Values.Clone();
                    p.Start(kind, at, 1.4f);
                    for (int c = 0; c < before.Length; c++)
                    {
                        // The View has already moved the figure by these two.
                        if (c == FoeActs.Go || c == FoeActs.Wind) continue;
                        Assert.That(Math.IEEERemainder(p[c] - before[c], 360.0), Is.EqualTo(0.0).Within(0.01), id + " " + kind + " " + c);
                    }
                    Run(p, run);
                }
                Assert.That(p[FoeActs.Fade], Is.EqualTo(0f), id);
            }
        }

        [Test]
        public void AnAttackHolds_UntilItIsSentHome_ThenNothingOfItIsLeft()
        {
            foreach (string id in EnemyActs.Ids)
            {
                if (EnemyActs.Of(id).Attack.Gone) continue;
                ActPlayer p = Player(id);
                p.Still = true;
                p.Start(ActKind.Attack);
                Run(p, 2000f);
                Assert.That(p.Kind, Is.EqualTo(ActKind.Attack), id);
                Assert.That(p[FoeActs.Go], Is.GreaterThan(0.5f), id);
                p.SendHome(200f);
                Run(p, 230f, () => Assert.That(Math.Abs(p[FoeActs.Roll]), Is.LessThan(1f), id + " does not turn back over"));
                Assert.That(p.Kind, Is.EqualTo(ActKind.Rest), id);
                float[] rest = p.Foe.Rest();
                for (int c = 0; c < rest.Length; c++) Assert.That(p[c], Is.EqualTo(rest[c]).Within(0.001f), id + " " + c);
            }
        }

        [Test]
        public void AStrongHitThrowsItFurther_AndBothEndAtRest()
        {
            foreach (string id in EnemyActs.Ids)
            {
                float Most(float share)
                {
                    ActPlayer p = Player(id);
                    p.Still = true;
                    p.Start(ActKind.Hit, 0f, share);
                    float most = 0f;
                    Run(p, ActPlayer.HitMs + 5f, () => most = Math.Max(most, Math.Abs(p[FoeActs.Wind])));
                    Assert.That(p.Kind, Is.EqualTo(ActKind.Rest), id);
                    Assert.That(p[FoeActs.Wind], Is.EqualTo(0f).Within(0.001f), id);
                    return most;
                }
                Assert.That(EnemyActs.Of(id).StrongShare, Is.GreaterThan(1.2f), id);
                Assert.That(Most(EnemyActs.Of(id).StrongShare), Is.GreaterThan(Most(1f) * 1.1f), id);
            }
        }

        [Test]
        public void TheSeedStaysSwollen_ThenBursts_AndDoesNotComeBackToFall()
        {
            ActPlayer p = Player("forest_pelter");
            p.Start(ActKind.Charge);
            Run(p, 5000f);
            Assert.That(p.Kind, Is.EqualTo(ActKind.Rest));
            Assert.That(p[FoeActs.Big], Is.GreaterThan(1.1f), "swollen until its next turn");
            p.Start(ActKind.Hit);
            Run(p, 600f);
            Assert.That(p[FoeActs.Big], Is.GreaterThan(1.1f), "also after a blow");
            p.Start(ActKind.Attack);
            Run(p, ActPlayer.ContactMs - 20f);
            Assert.That(p[FoeActs.Fade], Is.EqualTo(1f));
            Run(p, 100f);
            Assert.That(p.Gone, Is.True);
            p.SendHome(200f);
            p.Start(ActKind.Fall);
            Run(p, 400f, () => Assert.That(p[FoeActs.Fade], Is.EqualTo(0f)));
            p.Reset();
            Assert.That(p[FoeActs.Fade], Is.EqualTo(1f));
            Assert.That(p[FoeActs.Big], Is.EqualTo(1f));
        }

        [Test]
        public void TheWhirlOfLeaves_NeverStandsStill()
        {
            ActPlayer p = Player("vine_crown_stag_sprout");
            int whirl = p.Foe.LayerChannel;
            float before = p[whirl], turned = 0f;
            Run(p, 6300f, () =>
            {
                float step = (float)Math.IEEERemainder(p[whirl] - before, 360.0);
                Assert.That(step, Is.GreaterThan(0f));
                before = p[whirl];
                turned += step;
            });
            Assert.That(turned, Is.EqualTo(354f).Within(2f));
        }

        // What lies past a bend is turned whole: the two points keep their distance through every act.
        [TestCase("polearm_warped", 270f, 540f, 360f, 480f)]
        [TestCase("shadow_hound", 80f, 300f, 220f, 270f)]
        [TestCase("sprout_stag", 30f, 210f, 90f, 90f)]
        [TestCase("vine_crown_stag", 290f, 420f, 310f, 250f)]
        [TestCase("mushroom_folk", 330f, 180f, 640f, 200f)]
        public void AHeadKeepsItsShape(string id, float ax, float ay, float bx, float by)
        {
            FoeActs foe = EnemyActs.Of(id);
            SwaySpec spec = FigureSway.Of(id);
            SwayGrid grid = FigureSway.GridOf(spec);
            var figure = new ActFigure(foe, spec, grid);
            float whole = Distance(ax, ay, bx, by);
            foreach (FoeAct act in new[] { foe.Attack, foe.Hit, foe.Fall })
                for (float ms = 0f; ms <= 1000f; ms += 50f)
                {
                    float[] v = foe.Rest(), body = new float[2 * grid.PointCount];
                    foe.Read(act, ms, v);
                    figure.Pose(v, body, null, null);
                    SwayPoint a = grid.Moved(new SwayPoint(ax, ay), body), b = grid.Moved(new SwayPoint(bx, by), body);
                    Assert.That(Distance(a.X, a.Y, b.X, b.Y), Is.EqualTo(whole).Within(0.03f * whole), id + " " + ms);
                }
        }

        private static float Distance(float ax, float ay, float bx, float by) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        [Test]
        public void TheSpearsButt_StaysOnTheGround_WhileItSways_AndComesDownTwiceALoop()
        {
            FoeActs foe = EnemyActs.Of("polearm_warped");
            SwaySpec spec = FigureSway.Of("polearm_warped");
            SwayGrid grid = FigureSway.GridOf(spec);
            var figure = new ActFigure(foe, spec, grid);
            var pieces = new[] { new float[2 * grid.PointCount] };
            float Butt(float ms)
            {
                float[] v = foe.Rest(), body = new float[2 * grid.PointCount], layer = new float[8];
                foe.Read(foe.Idle, ms, v);
                grid.At(ms / 1000f, FigureSway.Strength, body);
                figure.Pose(v, body, pieces, layer);
                float x = 95f / spec.ArtWidth, y = 1478f / spec.ArtHeight;
                float Mix(int k) => (layer[k] * (1f - x) + layer[2 + k] * x) * (1f - y) + (layer[4 + k] * (1f - x) + layer[6 + k] * x) * y;
                return Mix(1) * spec.ArtHeight;
            }
            int down = 0;
            bool lifted = false;
            for (float ms = 10f; ms < foe.Idle.PeriodMs; ms += 10f)
            {
                Assert.That(Butt(ms), Is.InRange(-45f, 8f), "it does not go into the ground at " + ms);
                if (lifted && Butt(ms) > -6f) down++;
                lifted = Butt(ms) < -14f || (lifted && Butt(ms) <= -6f);
            }
            Assert.That(down, Is.EqualTo(2));
        }

        [Test]
        public void Particles_AreThrownOnce_AndDieOut()
        {
            foreach (string id in EnemyActs.Ids)
            {
                FoeActs foe = EnemyActs.Of(id);
                var sparks = new ActSparks();
                int most = 0, thrown = 0;
                for (float ms = 0f; ms <= 3000f; ms += 16f)
                {
                    sparks.Follow(ms <= 1600f ? foe.Fall : null, ms, p => { thrown++; return p; });
                    sparks.Step(16f);
                    var dots = new List<AuraDot>();
                    sparks.Fill(dots);
                    most = Math.Max(most, dots.Count);
                    foreach (AuraDot d in dots)
                    {
                        Assert.That(d.Alpha, Is.InRange(0f, 1f), id);
                        Assert.That(d.Shape, Is.InRange(0, FigureAura.Shapes - 1), id);
                        Assert.That(float.IsNaN(d.X + d.Y + d.W + d.H + d.Turn), Is.False, id);
                    }
                }
                int count = 0;
                foreach (ActFx f in foe.Fall.Fx) count += f.Count;
                Assert.That(thrown, Is.EqualTo(count), id);
                Assert.That(most, Is.GreaterThan(count > 0 ? 3 : -1), id);
                Assert.That(sparks.Any, Is.False, id);
            }
        }

        [Test]
        public void AnIdleThrows_EveryLoop()
        {
            FoeActs foe = EnemyActs.Of("polearm_warped");
            var sparks = new ActSparks();
            int thrown = 0, each = 0;
            foreach (ActFx f in foe.Idle.Fx) each += f.Count;
            for (float ms = 0f; ms < 3f * foe.Idle.PeriodMs; ms += 16f) sparks.Follow(foe.Idle, ms % foe.Idle.PeriodMs, p => { thrown++; return p; });
            Assert.That(thrown, Is.EqualTo(3 * each));
        }
    }
}
