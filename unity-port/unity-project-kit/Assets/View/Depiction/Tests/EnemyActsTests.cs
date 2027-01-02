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
                foreach (FoeAct act in new[] { foe.Attack, foe.Kick })
                {
                    if (act == null || !act.Moves(FoeActs.Go)) continue;
                    float[] v = foe.Rest();
                    float most = 0f;
                    for (float ms = 0f; ms <= ActPlayer.HoldMs; ms += 5f)
                    {
                        foe.Read(act, ms, v);
                        most = Math.Max(most, v[FoeActs.Go]);
                    }
                    foe.Read(act, ActPlayer.ContactMs, v);
                    Assert.That(v[FoeActs.Go], Is.EqualTo(most).Within(0.001f), id);
                    Assert.That(most, Is.InRange(0.25f, 1f), id);
                    foe.Read(act, ActPlayer.WindUpMs - 60f, v);
                    Assert.That(v[FoeActs.Go], Is.LessThan(0.35f), id + " still draws back");
                }
            }
        }

        private static readonly string[] SecondLayer = { "rust_blade_wraith", "stone_palm", "censer_smoke", "shade_child" };

        [Test]
        public void AnActionWithAMotionOfItsOwn_PlaysIt_AndTheNextOnePlaysItsOwnAgain()
        {
            ActPlayer p = Player("stone_palm");
            ActMove flick = p.Foe.MoveOf("palm_flick");
            p.Choose(flick.Act);
            p.Start(flick.Kind);
            Assert.That(p.Act, Is.SameAs(flick.Act).And.Not.SameAs(p.Foe.Attack));
            p.Choose(p.Foe.MoveOf("palm_slam").Act);
            Assert.That(p.Act, Is.SameAs(flick.Act), "the one that runs is not changed");
            p.Start(ActKind.Attack);
            Assert.That(p.Act, Is.SameAs(p.Foe.Attack));
            Assert.That(p.Foe.MoveOf("palm_raise").Kind, Is.EqualTo(ActKind.Cast));
            Assert.That(p.Foe.MoveOf("no_such_action"), Is.Null);
            Assert.That(p.Foe.MoveOf(null), Is.Null);
        }

        [Test]
        public void EveryAttackOfTheSecondLayer_ReadsItsKeys_AndIsFurthestInWhenItLands()
        {
            foreach (string id in SecondLayer)
                foreach (ActMove move in EnemyActs.Of(id).Moves)
                {
                    FoeActs foe = EnemyActs.Of(id);
                    Assert.That(move.Kind == ActKind.Cast ? foe.Cast : foe.Attack, Is.Not.Null, id + " " + move.Action);
                    if (move.Act == null) continue;
                    float[] v = foe.Rest();
                    foe.Read(move.Act, ActPlayer.ContactMs, v);
                    float landed = v[FoeActs.Go];
                    for (float ms = 0f; ms <= ActPlayer.HoldMs; ms += 5f)
                    {
                        foe.Read(move.Act, ms, v);
                        Assert.That(v[FoeActs.Go], Is.LessThanOrEqualTo(landed + 0.001f), id + " " + move.Action + " " + ms);
                    }
                }
        }

        [Test]
        public void AGhostThatIsGone_LeavesItsThingsOnTheGround()
        {
            foreach ((string id, int left) in new[] { ("rust_blade_wraith", 3), ("censer_smoke", 3), ("shade_child", 1) })
            {
                ActPlayer p = Player(id);
                p.Start(ActKind.Fall);
                Run(p, 1400f);
                Assert.That(p[FoeActs.Bare], Is.EqualTo(0f), id);
                Assert.That(p[FoeActs.Fade], Is.GreaterThan(0.9f), id);
                string[] parts = p.Foe.PartNames();
                Assert.That(Array.FindAll(parts, part => p.Foe.OpacityOf(part, p.Values) == 1f).Length, Is.EqualTo(left), id);
                Assert.That(p.Foe.OpacityOf(FoeActs.BodyPart, p.Values), Is.EqualTo(0f), id);
            }
        }

        [Test]
        public void TheMiasmaOfABody_DoesNotFallWithItsSword()
        {
            FoeActs foe = EnemyActs.Of("rust_blade_wraith");
            SwaySpec spec = FigureSway.Of("rust_blade_wraith");
            SwayGrid grid = FigureSway.GridOf(spec);
            var figure = new ActFigure(foe, spec, grid);
            float[] v = foe.Rest(), body = new float[2 * grid.PointCount];
            v[foe.ChannelOf("swordY")] = -400f;
            figure.Pose(v, body, null, null);
            var at = new SwayPoint(300f, 900f);
            Assert.That(figure.Moved(at, v).Y, Is.EqualTo(900f).Within(0.01f));
            Assert.That(figure.Moved(at, v, "w_sword").Y, Is.EqualTo(1300f).Within(0.01f));
        }

        [Test]
        public void OneMotionTakesOverFromAnother_WithoutAJump()
        {
            foreach (string id in EnemyActs.Ids)
            {
                ActPlayer p = Player(id, 1300f);
                foreach ((ActKind kind, float at, float run) in new[]
                         {
                             (ActKind.Hit, 0f, 130f), (ActKind.Hit, 0f, 600f), (ActKind.Attack, 0f, 200f), (ActKind.Fall, 0f, 3700f),
                         })
                {
                    var before = (float[])p.Values.Clone();
                    p.Start(kind, at);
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
                if (p.Foe.Attack.Moves(FoeActs.Go)) Assert.That(p[FoeActs.Go], Is.GreaterThan(0.25f), id);
                p.SendHome(200f);
                Run(p, 230f, () => Assert.That(Math.Abs(p[FoeActs.Roll]), Is.LessThan(1f), id + " does not turn back over"));
                Assert.That(p.Kind, Is.EqualTo(ActKind.Rest), id);
                float[] rest = p.Foe.Rest();
                for (int c = 0; c < rest.Length; c++) Assert.That(p[c], Is.EqualTo(rest[c]).Within(0.001f), id + " " + c);
            }
        }

        [Test]
        public void AHit_EndsAtRest()
        {
            foreach (string id in EnemyActs.Ids)
            {
                ActPlayer p = Player(id);
                p.Still = true;
                p.Start(ActKind.Hit);
                Run(p, ActPlayer.HitMs + 5f);
                Assert.That(p.Kind, Is.EqualTo(ActKind.Rest), id);
                Assert.That(p[FoeActs.Wind], Is.EqualTo(0f).Within(0.001f), id);
            }
        }

        [Test]
        public void ACast_GoesHomeByItself()
        {
            ActPlayer p = Player("mushroom_folk");
            p.Start(ActKind.Cast);
            Run(p, 500f);
            Assert.That(p.Kind, Is.EqualTo(ActKind.Cast));
            Run(p, ActPlayer.HoldMs - 500f + ActPlayer.HomeMs + 10f);
            Assert.That(p.Kind, Is.EqualTo(ActKind.Rest));
        }

        [Test]
        public void TheStagsKick_IsHeldAndSentHome_AsItsOtherAttack()
        {
            ActPlayer p = Player("vine_crown_stag");
            p.Start(ActKind.Kick);
            Run(p, 1500f);
            Assert.That(p.Striking, Is.True);
            p.SendHome(200f);
            Assert.That(p.Striking, Is.False);
            Run(p, 230f);
            Assert.That(p.Kind, Is.EqualTo(ActKind.Rest));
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
        public void TheLeavesRoundTheSprout_NeverStandStill_AndPassBothBehindAndBeforeIt()
        {
            ActPlayer p = Player("vine_crown_stag_sprout");
            int whirl = p.Foe.OrbitChannel;
            float before = p[whirl], turned = 0f;
            Run(p, 6300f, () =>
            {
                float step = (float)Math.IEEERemainder(p[whirl] - before, 360.0);
                Assert.That(step, Is.GreaterThan(0f));
                before = p[whirl];
                turned += step;
            });
            Assert.That(turned, Is.EqualTo(354f).Within(2f));
            List<AuraDot> behind = new List<AuraDot>(), front = new List<AuraDot>();
            p.Foe.Orbit.Fill(p[whirl], 0f, 1f, false, behind, front);
            Assert.That(behind.Count + front.Count, Is.EqualTo(p.Foe.Orbit.Count));
            Assert.That(behind.Count, Is.GreaterThan(2));
            Assert.That(front.Count, Is.GreaterThan(2));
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
                    var pieces = new float[foe.Pieces.Length][];
                    for (int k = 0; k < pieces.Length; k++) pieces[k] = new float[body.Length];
                    figure.Pose(v, body, pieces, null);
                    int head = Array.FindIndex(foe.Pieces, piece => Array.IndexOf(piece.Own, "head") >= 0);
                    float[] on = head >= 0 ? pieces[head] : body;
                    SwayPoint a = grid.Moved(new SwayPoint(ax, ay), on), b = grid.Moved(new SwayPoint(bx, by), on);
                    Assert.That(Distance(a.X, a.Y, b.X, b.Y), Is.EqualTo(whole).Within(0.03f * whole), id + " " + ms);
                }
        }

        private static float Distance(float ax, float ay, float bx, float by) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        [Test]
        public void TheSproutsLeaves_AreItsOwnPicture_WhereThereIsOne()
        {
            FoeActs foe = EnemyActs.Of("vine_crown_stag_sprout");
            List<AuraDot> behind = new List<AuraDot>(), front = new List<AuraDot>(), plain = new List<AuraDot>(), painted = new List<AuraDot>();
            foe.Orbit.Fill(0f, 0f, 1f, true, behind, front);
            behind.AddRange(front);
            var sparks = new ActSparks();
            sparks.Follow(foe.Hit, 10f, (p, ride) => p, default);
            sparks.Follow(foe.Hit, 30f, (p, ride) => p, default);
            sparks.Step(60f);
            sparks.Fill(plain, painted);
            Assert.That(painted.Count, Is.GreaterThan(0));
            Assert.That(plain, Is.Empty);
            behind.AddRange(painted);
            foreach (AuraDot d in behind) Assert.That(d.Shape, Is.InRange(0, foe.Orbit.Painted - 1));
            sparks.Fill(plain);
            Assert.That(plain[0].Shape, Is.EqualTo((int)ActFxKind.Leaf), "without the picture");
        }

        [Test]
        public void TheSpearsButt_StaysOnTheGround_WhileItSways_AndComesDownOnceALoop()
        {
            FoeActs foe = EnemyActs.Of("polearm_warped");
            SwaySpec spec = FigureSway.Of("polearm_warped");
            SwayGrid grid = FigureSway.GridOf(spec);
            var figure = new ActFigure(foe, spec, grid);
            var pieces = new float[foe.Pieces.Length][];
            for (int k = 0; k < pieces.Length; k++) pieces[k] = new float[2 * grid.PointCount];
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
                Assert.That(Butt(ms), Is.InRange(-60f, 8f), "it does not go into the ground at " + ms);
                if (lifted && Butt(ms) > -6f) down++;
                lifted = Butt(ms) < -14f || (lifted && Butt(ms) <= -6f);
            }
            Assert.That(down, Is.EqualTo(1));
        }

        // The angles of both arms are worked out beforehand from where the hands hold the spear; neither hand may slip off it.
        [Test]
        public void TheSoldiersTwoHands_StayOnTheShaft_WhileItStrikes()
        {
            FoeActs foe = EnemyActs.Of("polearm_warped");
            SwaySpec spec = FigureSway.Of("polearm_warped");
            SwayGrid grid = FigureSway.GridOf(spec);
            var figure = new ActFigure(foe, spec, grid);
            float[] v = foe.Rest(), body = new float[2 * grid.PointCount], layer = new float[8];
            var pieces = new float[foe.Pieces.Length][];
            for (int k = 0; k < pieces.Length; k++) pieces[k] = new float[body.Length];
            int rear = Array.FindIndex(foe.Pieces, p => p.Name == "soldier_rfist"), lead = Array.FindIndex(foe.Pieces, p => p.Name == "soldier_fist");
            for (float ms = 0f; ms <= ActPlayer.HoldMs; ms += 10f)
            {
                foe.Read(foe.Attack, ms, v);
                figure.Pose(v, body, pieces, layer);
                SwayPoint On(float x, float y)
                {
                    float fx = x / spec.ArtWidth, fy = y / spec.ArtHeight;
                    float Mix(int k) => (layer[k] * (1f - fx) + layer[2 + k] * fx) * (1f - fy) + (layer[4 + k] * (1f - fx) + layer[6 + k] * fx) * fy;
                    return new SwayPoint(x + Mix(0) * spec.ArtWidth, y + Mix(1) * spec.ArtHeight);
                }
                SwayPoint a = On(95f, 180f), b = On(95f, 1478f), hand = grid.Moved(new SwayPoint(95f, 812f), pieces[lead]), other = grid.Moved(new SwayPoint(458f, 1046f), pieces[rear]);
                float Off(SwayPoint p) => Math.Abs((b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X)) / Distance(a.X, a.Y, b.X, b.Y);
                Assert.That(Off(hand), Is.LessThan(6f), "lead hand at " + ms);
                if (ms >= 220f) Assert.That(Off(other), Is.LessThan(12f), "rear hand at " + ms);
            }
        }

        // Turned about the feet, the figure takes the ground it stands on along, and the ground looks steep.
        [Test]
        public void NoFall_TurnsTheWholeFigureAboutItsFeet()
        {
            foreach (string id in EnemyActs.Ids)
                if (id != "vine_crown_stag") Assert.That(EnemyActs.Of(id).Fall.Moves(FoeActs.Rot), Is.False, id);
        }

        // Its near leg is painted from the front; bent at the knee, its toes would point at the player.
        [Test]
        public void TheSoldiersNearLeg_IsSeenFromTheSide_OnlyWhileItKneels()
        {
            FoeActs foe = EnemyActs.Of("polearm_warped");
            float[] v = foe.Rest();
            void Sees(FoeAct act, float ms, bool side)
            {
                foe.Read(act, ms, v);
                Assert.That(foe.Shows("soldier_near", v), Is.EqualTo(!side), "front at " + ms);
                Assert.That(foe.Shows("soldier_kneel", v), Is.EqualTo(side), "side at " + ms);
                Assert.That(foe.Shows("soldier_knee", v), Is.EqualTo(side), "knee at " + ms);
                Assert.That(foe.Shows(FoeActs.BodyPart, v), Is.True);
            }
            for (float ms = 0f; ms <= ActPlayer.HoldMs; ms += 50f) Sees(foe.Attack, ms, false);
            Sees(foe.Idle, 1300f, false);
            Sees(foe.Hit, 90f, false);
            Sees(foe.Fall, 100f, false);
            Sees(foe.Fall, 400f, true);
            Sees(foe.Fall, foe.Fall.LengthMs, true);
        }

        [Test]
        public void TheSoldierKneels_WithItsFrontFootFlat_AndItsArmsUnbent()
        {
            FoeActs foe = EnemyActs.Of("polearm_warped");
            SwaySpec spec = FigureSway.Of("polearm_warped");
            SwayGrid grid = FigureSway.GridOf(spec);
            var figure = new ActFigure(foe, spec, grid);
            float[] v = foe.Rest(), body = new float[2 * grid.PointCount], layer = new float[8];
            var pieces = new float[foe.Pieces.Length][];
            for (int k = 0; k < pieces.Length; k++) pieces[k] = new float[body.Length];
            SwayPoint On(string piece, float x, float y) => grid.Moved(new SwayPoint(x, y), pieces[Array.FindIndex(foe.Pieces, p => p.Name == piece)]);
            for (float ms = 700f; ms <= foe.Fall.LengthMs; ms += 100f)
            {
                foe.Read(foe.Fall, ms, v);
                Array.Clear(body, 0, body.Length);
                figure.Pose(v, body, pieces, layer);
                SwayPoint toe = On("soldier_leg", 150f, 1485f), heel = On("soldier_leg", 280f, 1475f);
                Assert.That(toe.Y - heel.Y, Is.EqualTo(10f).Within(8f), "foot at " + ms);
                // The rear hand hangs below the waist, where the trunk itself bends.
                SwayPoint wrist = On("soldier_rfist", 475f, 1006f), knuckles = On("soldier_rfist", 458f, 1070f);
                Assert.That(Distance(wrist.X, wrist.Y, knuckles.X, knuckles.Y), Is.EqualTo(Distance(475f, 1006f, 458f, 1070f)).Within(1f), "hand at " + ms);
            }
        }

        [Test]
        public void Particles_AreThrownOnce_AndDieOut()
        {
            foreach (string id in EnemyActs.Ids)
            {
                FoeActs foe = EnemyActs.Of(id);
                var sparks = new ActSparks();
                int most = 0, thrown = 0;
                for (float ms = 0f; ms <= 6400f; ms += 16f)
                {
                    sparks.Follow(ms <= 3700f ? foe.Fall : null, ms, (p, ride) => { thrown++; return p; }, default);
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
            for (float ms = 0f; ms < 3f * foe.Idle.PeriodMs; ms += 16f) sparks.Follow(foe.Idle, ms % foe.Idle.PeriodMs, (p, ride) => { thrown++; return p; }, default);
            Assert.That(thrown, Is.EqualTo(3 * each));
        }

        [Test]
        public void SporesReachTheHero_WhereverHeStands()
        {
            FoeActs foe = EnemyActs.Of("mushroom_folk");
            foreach (float far in new[] { -200f, -700f })
            {
                var sparks = new ActSparks();
                int near = 0;
                for (float ms = 0f; ms <= 700f; ms += 10f)
                {
                    sparks.Follow(foe.Attack, ms, (p, ride) => new SwayPoint(0f, 500f), new SwayPoint(far, 750f));
                    sparks.Step(10f);
                    var dots = new List<AuraDot>();
                    sparks.Fill(dots);
                    int now = 0;
                    foreach (AuraDot d in dots)
                        if (Math.Abs(d.X - far) < 130f && d.Alpha > 0.1f) now++;
                    near = Math.Max(near, now);
                }
                Assert.That(near, Is.GreaterThan(20), far.ToString());
            }
        }

        // What flies off a part starts on the part, not where the body behind it is.
        [Test]
        public void ALooseMotesPlace_FollowsThePartItIsPaintedOn()
        {
            FoeActs foe = EnemyActs.Of("mushroom_folk");
            SwaySpec spec = FigureSway.Of("mushroom_folk");
            SwayGrid grid = FigureSway.GridOf(spec);
            var figure = new ActFigure(foe, spec, grid);
            float[] v = foe.Rest(), body = new float[2 * grid.PointCount];
            var pieces = new[] { new float[body.Length] };
            foe.Read(foe.Attack, 280f, v);
            figure.Pose(v, body, pieces, null);
            var tip = new SwayPoint(60f, 80f);
            SwayPoint seen = grid.Moved(tip, pieces[0]), told = figure.Moved(tip, v, foe.Pieces[0].Name);
            Assert.That(Distance(seen.X, seen.Y, told.X, told.Y), Is.LessThan(4f));
            Assert.That(Distance(tip.X, tip.Y, told.X, told.Y), Is.GreaterThan(150f));
        }
    }
}
