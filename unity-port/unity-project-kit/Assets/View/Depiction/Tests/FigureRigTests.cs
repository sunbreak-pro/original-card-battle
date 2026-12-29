// The player's attack and hit motion (FigureRig, #772): where his parts go, that a planted foot stays planted, and that the
// blow lands on the battle's beat.
using System;
using NUnit.Framework;

namespace Depiction.Tests
{
    public class FigureRigTests
    {
        private const float Frame = 1f / 240f;

        private static readonly SwayPoint Tip = new SwayPoint(426f, 98f), FrontSole = new SwayPoint(700f, 1395f), BackSole = new SwayPoint(384f, 1420f);

        /// <summary>`rig` for `seconds`, its clock at `from`; `carried` is the battle's step in at a moment.</summary>
        private static void Run(FigureRig rig, float from, float seconds, Func<float, float> carried = null, Action<float> each = null)
        {
            int n = (int)Math.Round(seconds / Frame);
            for (int i = 1; i <= n; i++)
            {
                float t = from + i * Frame, c = carried != null ? carried(t) : 0f;
                rig.Step(Frame, t, 500f + c, c);
                each?.Invoke(t);
            }
        }

        private static void AssertNear(SwayPoint p, float x, float y, float within, string what)
        {
            Assert.That(p.X, Is.EqualTo(x).Within(within), what + " x");
            Assert.That(p.Y, Is.EqualTo(y).Within(within), what + " y");
        }

        [Test]
        public void OnlyThePlayerIsCutIntoParts()
        {
            Assert.That(FigureRig.Of("swordsman"), Is.Not.Null);
            Assert.That(FigureRig.Of("polearm_warped"), Is.Null);
            Assert.That(FigureRig.Of(null), Is.Null);
            Assert.That(CharacterArt.PartPathOf("swordsman", "sword"), Is.EqualTo("Assets/Art/Characters/swordsman/rig/chr_swordsman_rig_sword.png"));
        }

        // The elbows point a few px further out than they are painted.
        [Test]
        public void StandingStill_EveryPartLiesCloseToWhereItIsPainted()
        {
            // The limbs are a hair longer than painted so that they never lock straight, which bends an elbow or a knee by up to 22 px (6 on the screen).
            const float bent = 22f;
            var rig = new FigureRig();
            for (int part = 0; part < FigureRig.Parts.Count; part++)
            {
                RigPart p = FigureRig.Parts[part];
                var moves = new float[2 * p.PointCount];
                rig.Moves(part, moves);
                for (int i = 0; i < p.PointCount; i++)
                {
                    Assert.That(moves[2 * i] * p.W, Is.EqualTo(0f).Within(bent), p.Name);
                    Assert.That(moves[2 * i + 1] * p.H, Is.EqualTo(0f).Within(bent), p.Name);
                }
            }
        }

        [Test]
        public void EveryBodyPointIsCarriedWhole()
        {
            RigPart p = FigureRig.Parts[FigureRig.Body];
            for (float y = p.Y; y <= p.Y + p.H; y += 7f)
                for (float x = p.X; x <= p.X + p.W; x += 7f)
                {
                    float sum = 0f;
                    foreach (float s in FigureRig.SharesOf(new SwayPoint(x, y))) sum += s;
                    Assert.That(sum, Is.EqualTo(1f).Within(0.001f), x + ", " + y);
                }
        }

        // Read off the sample Koudai-san was shown (player/motion/rig.js).
        [Test]
        public void TheMotionsAreTheSamples()
        {
            var rig = new FigureRig();
            rig.Attack(FigureRig.ContactAt);
            Run(rig, 0f, 0.2f);
            AssertNear(rig.Moved(FigureRig.Sword, Tip), -46.6f, 227f, 2f, "wound back: tip");
            AssertNear(rig.Moved(FigureRig.UpperArmL, new SwayPoint(398f, 748f)), 449.4f, 766.3f, 2f, "wound back: elbow");
            Run(rig, 0.2f, 0.18f);
            AssertNear(rig.Moved(FigureRig.Sword, Tip), 1434.8f, 932f, 2f, "cut: tip");
            AssertNear(rig.Moved(FigureRig.ForearmR, new SwayPoint(660f, 752f)), 885.2f, 745.6f, 2f, "cut: elbow");
            AssertNear(rig.Moved(FigureRig.Head, new SwayPoint(580f, 510f)), 773.6f, 568.8f, 2f, "cut: head");
            AssertNear(rig.Moved(FigureRig.Body, new SwayPoint(640f, 1150f)), 802.4f, 1152.9f, 2f, "cut: knee");
            AssertNear(rig.Moved(FigureRig.Body, new SwayPoint(310f, 1180f)), 254.5f, 1116.8f, 12f, "cut: cape");

            rig = new FigureRig();
            rig.Hit();
            Run(rig, 0f, 0.38f);
            AssertNear(rig.Moved(FigureRig.Sword, Tip), 359.9f, 211.2f, 2f, "braced: tip");
            AssertNear(rig.Moved(FigureRig.Body, new SwayPoint(384f, 1400f)), 288f, 1400f, 2f, "braced: back foot");
            AssertNear(rig.Moved(FigureRig.Body, new SwayPoint(520f, 860f)), 470f, 898f, 2f, "braced: hip");

            rig = new FigureRig();
            rig.Down(FigureRig.DownLength);
            Run(rig, 0f, 0.3f);
            AssertNear(rig.Moved(FigureRig.Sword, Tip), 1154.9f, 658.6f, 2f, "giving way: tip");
            AssertNear(rig.Moved(FigureRig.Body, new SwayPoint(437f, 1180f)), 385f, 1238.2f, 2f, "giving way: knee");
            Run(rig, 0.3f, 1.3f);
            AssertNear(rig.Moved(FigureRig.Head, new SwayPoint(580f, 510f)), 728.5f, 859.8f, 2f, "bowed: head");
            AssertNear(rig.Moved(FigureRig.UpperArmL, new SwayPoint(398f, 748f)), 546.9f, 1000.2f, 2f, "bowed: elbow");
        }

        [Test]
        public void TheBattlesStepIn_DoesNotSlideAPlantedFoot()
        {
            var rig = new FigureRig();
            const float contact = 0.3f, stepIn = 170f;
            float Carried(float t) => t < contact ? stepIn * t / contact : t < 0.7f ? stepIn : Math.Max(0f, stepIn * (1f - (t - 0.7f) / 0.12f));
            float least = float.MaxValue, most = float.MinValue, backLeast = float.MaxValue, backMost = float.MinValue;
            rig.Attack(contact);
            Run(rig, 0f, 0.7f, Carried, t =>
            {
                float back = rig.Moved(FigureRig.Body, BackSole).X + Carried(t), front = rig.Moved(FigureRig.Body, FrontSole).X + Carried(t);
                if (t < 0.2f) { backLeast = Math.Min(backLeast, back); backMost = Math.Max(backMost, back); }
                if (t > contact + 0.02f) { least = Math.Min(least, front); most = Math.Max(most, front); }
            });
            Assert.That(backMost - backLeast, Is.LessThan(2f), "the back foot while the front one flies");
            Assert.That(most - least, Is.LessThan(2f), "the front foot once it has landed");
            Assert.That(least, Is.GreaterThan(FrontSole.X + 150f), "it strode in");

            rig.SendHome();
            Run(rig, 0.7f, 0.6f, Carried);
            Assert.That(rig.Moving, Is.False);
            AssertNear(rig.Moved(FigureRig.Body, FrontSole), FrontSole.X, FrontSole.Y, 1f, "home again");
        }

        [Test]
        public void ABlowThatLandsOnHim_KeepsTheFrontFootOnItsSpot()
        {
            var rig = new FigureRig();
            float most = 0f;
            rig.Hit();
            Run(rig, 0f, FigureRig.HitLength, null, _ => most = Math.Max(most, Math.Abs(rig.Moved(FigureRig.Body, new SwayPoint(652f, 1370f)).X - 652f)));
            Assert.That(most, Is.LessThan(9f), "the ankle turns over a foot that stays");
        }

        [Test]
        public void TheBladeMeetsTheEnemyWhenTheStepInEnds_AndHeHoldsUntilSentHome()
        {
            foreach (float contact in new[] { 0.1f, 0.3f, 0.6f })
            {
                var rig = new FigureRig();
                rig.Attack(contact);
                Run(rig, 0f, contact);
                Assert.That(rig.Moved(FigureRig.Sword, Tip).X, Is.GreaterThan(1300f), "level at " + contact);
                Assert.That(rig.Trail, Is.Not.Empty);
                Run(rig, contact, 1.5f);
                Assert.That(rig.Moving, Is.True);
                Assert.That(rig.Trail, Is.Empty);
                SwayPoint held = rig.Moved(FigureRig.Sword, Tip);
                Assert.That(held.Y, Is.GreaterThan(1000f), "the blade stays down");
                rig.SendHome();
                Run(rig, contact + 1.5f, 0.6f);
                Assert.That(rig.Moving, Is.False);
            }
        }

        [Test]
        public void OneMotionTakesOverFromAnotherWithoutAJump()
        {
            var rig = new FigureRig();
            rig.Attack(0.3f);
            Run(rig, 0f, 0.5f, _ => 170f);
            SwayPoint before = rig.Moved(FigureRig.Sword, new SwayPoint(530f, 715f));
            rig.Hit();
            rig.Step(Frame, 0.5f, 670f, 0f);
            SwayPoint after = rig.Moved(FigureRig.Sword, new SwayPoint(530f, 715f));
            AssertNear(after, before.X, before.Y, 6f, "the grip");
        }

        [Test]
        public void HeGoesDownOnAKnee_WithFeetAndSwordOnTheGround()
        {
            const float ground = 1434f;
            SwayPoint knee = new SwayPoint(437f, 1180f), ankle = new SwayPoint(652f, 1370f);
            var rig = new FigureRig();
            rig.Down(FigureRig.DownLength);
            float slid = 0f, tipMoved = 0f, lowest = 0f;
            var moves = new float[2 * FigureRig.Parts[FigureRig.Body].PointCount];
            RigPart body = FigureRig.Parts[FigureRig.Body];
            Run(rig, 0f, FigureRig.DownLength + 0.5f, null, t =>
            {
                slid = Math.Max(slid, Math.Abs(rig.Moved(FigureRig.Body, ankle).X - ankle.X));
                if (t <= 0.57f) return;
                SwayPoint tip = rig.Moved(FigureRig.Sword, Tip);
                tipMoved = Math.Max(tipMoved, Math.Abs(tip.X - 1010f) + Math.Abs(tip.Y - 1428f));
                rig.Moves(FigureRig.Body, moves);
                for (int c = 0, i = 0; c <= body.Rows; c++)
                    for (int k = 0; k <= body.Columns; k++, i++)
                    {
                        float y = body.Y + body.H * c / body.Rows;
                        if (y < 1215f) lowest = Math.Max(lowest, y + moves[2 * i + 1] * body.H);
                    }
            });
            Assert.That(slid, Is.LessThan(2f), "the front foot");
            Assert.That(tipMoved, Is.LessThan(1f), "the sword's tip, once in the ground");
            Assert.That(lowest, Is.LessThan(ground + 1f), "the cloth lies on the ground");
            Assert.That(rig.Moved(FigureRig.Body, knee).Y, Is.InRange(ground - 50f, ground), "the back knee");
            Assert.That(rig.Moving, Is.True, "he stays down");
            Assert.That(rig.Shown(FigureRig.HeadHit), Is.True);
            rig.Rest();
            AssertNear(rig.Moved(FigureRig.Body, FrontSole), FrontSole.X, FrontSole.Y, 1f, "up again for the next battle");
        }

        [Test]
        public void TheFallTakesAsLongAsItIsGiven_AndFollowsABlowWithoutAJump()
        {
            var rig = new FigureRig();
            rig.Hit();
            Run(rig, 0f, 0.3f);
            SwayPoint before = rig.Moved(FigureRig.Sword, new SwayPoint(530f, 715f));
            rig.Down(1f);
            rig.Step(Frame, 0.3f, 500f, 0f);
            AssertNear(rig.Moved(FigureRig.Sword, new SwayPoint(530f, 715f)), before.X, before.Y, 6f, "the grip");
            Run(rig, 0.3f, 0.33f);
            Assert.That(rig.Moved(FigureRig.Sword, Tip).Y, Is.EqualTo(1428f).Within(1f), "down in a third of the length");
        }

        [Test]
        public void HeIsSeenKneelingBeforeHeFades()
        {
            Assert.That(KneelShape.Alpha(0.7f), Is.EqualTo(1f));
            Assert.That(KneelShape.Brightness(0.5f), Is.EqualTo(1f));
            Assert.That(KneelShape.Alpha(1f), Is.EqualTo(0f).Within(0.001f));
            Assert.That(KneelShape.Brightness(1f), Is.EqualTo(KneelShape.DarkTo).Within(0.001f));
        }

        [Test]
        public void TheHurtFaceIsWornOnlyWhileTheBlowHurts()
        {
            var rig = new FigureRig();
            Assert.That(rig.Shown(FigureRig.Head), Is.True);
            Assert.That(rig.Shown(FigureRig.HeadHit), Is.False);
            rig.Hit();
            Run(rig, 0f, 0.2f);
            Assert.That(rig.Shown(FigureRig.Head), Is.False);
            Assert.That(rig.Shown(FigureRig.HeadHit), Is.True);
            rig.Rest();
            Assert.That(rig.Shown(FigureRig.HeadHit), Is.False);
            Assert.That(rig.Moving, Is.False);
        }

        [Test]
        public void ALongFrame_DoesNotThrowTheCapeAbout()
        {
            var rig = new FigureRig();
            rig.Attack(0.3f);
            for (int i = 0; i < 40; i++) rig.Step(1.5f, i * 1.5f, i % 2 * 900f, 0f);
            SwayPoint cape = rig.Moved(FigureRig.Body, new SwayPoint(310f, 1180f));
            Assert.That(Math.Abs(cape.X - 310f), Is.LessThan(500f));
            Assert.That(float.IsNaN(cape.Y), Is.False);
        }
    }
}
