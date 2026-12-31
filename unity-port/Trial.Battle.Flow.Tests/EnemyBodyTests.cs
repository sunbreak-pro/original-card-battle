using System;
using Depiction;
using NUnit.Framework;
using Trial.Battle;

namespace Trial.Battle.Flow.Tests
{
    public class EnemyBodyTests
    {
        private static readonly StrikeSystem[] Steps = { StrikeSystem.Thrust, StrikeSystem.Sweep, StrikeSystem.Strike };

        [Test]
        public void AMotion_DrawsBackFirst_ThenEndsUprightAtItsReach()
        {
            foreach (StrikeSystem s in Steps)
            {
                float reach = EnemyBody.Reach(s);
                Assert.That(reach, Is.GreaterThan(EnemyMotionShape.Reach(s)));
                EnemyBody.Shift start = EnemyBody.Motion(s, reach, 0f), wound = EnemyBody.Motion(s, reach, EnemyBody.WindShare), end = EnemyBody.Motion(s, reach, 1f);
                Assert.That(start.Toward, Is.EqualTo(0f).Within(0.001f));
                Assert.That(wound.Toward, Is.EqualTo(-EnemyBody.WindPx).Within(0.01f));
                Assert.That(wound.Lean, Is.LessThan(-10f));
                Assert.That(end.Toward, Is.EqualTo(reach).Within(0.01f));
                Assert.That(end.Lean, Is.EqualTo(0f).Within(0.01f));
            }
        }

        [Test]
        public void AMoveHasNoJump()
        {
            for (int i = 1; i <= 200; i++)
            {
                float a = (i - 1) / 200f, b = i / 200f;
                foreach (StrikeSystem s in (StrikeSystem[])Enum.GetValues(typeof(StrikeSystem)))
                    Near(EnemyBody.Motion(s, EnemyBody.Reach(s), a), EnemyBody.Motion(s, EnemyBody.Reach(s), b));
                Near(EnemyBody.Walk(2, 1, a), EnemyBody.Walk(2, 1, b));
                Near(EnemyBody.Fall(a), EnemyBody.Fall(b));
            }
        }

        private static void Near(EnemyBody.Shift a, EnemyBody.Shift b)
        {
            Assert.That(b.Toward, Is.EqualTo(a.Toward).Within(6f));
            Assert.That(b.Up, Is.EqualTo(a.Up).Within(3f));
            Assert.That(b.Lean, Is.EqualTo(a.Lean).Within(3f));
        }

        [Test]
        public void AStruckBody_IsThrownBackFurtherWhenStrong_AndComesBack()
        {
            Assert.That(EnemyBody.Struck(true, 0.25f).Toward, Is.LessThan(EnemyBody.Struck(false, 0.25f).Toward));
            Assert.That(EnemyBody.Struck(false, 0.25f).Lean, Is.LessThan(-14f));
            foreach (bool strong in new[] { true, false })
            {
                Assert.That(EnemyBody.Struck(strong, 1f).Toward, Is.EqualTo(0f).Within(0.01f));
                Assert.That(EnemyBody.Struck(strong, 1f).Lean, Is.EqualTo(0f).Within(0.01f));
            }
        }

        [TestCase(204f)]
        [TestCase(150f)]
        [TestCase(900f)]
        public void TheStepsIn_StopShortOfTheHero_ButNeverShorterThanTheJs(float apart)
        {
            foreach (StrikeSystem s in Steps)
            {
                float js = EnemyMotionShape.Reach(s), first = EnemyBody.StopShort(EnemyBody.Reach(s), js, apart);
                float both = first + EnemyBody.StopShort(EnemyBody.LungePx, L.LungePx, apart - first);
                Assert.That(first, Is.GreaterThanOrEqualTo(js));
                Assert.That(both, Is.LessThanOrEqualTo(Math.Max(js + L.LungePx, Math.Max(first + L.LungePx, apart - EnemyBody.HeroClear)) + 0.01f));
            }
            if (apart > 500f) Assert.That(EnemyBody.StopShort(EnemyBody.LungePx, L.LungePx, apart), Is.EqualTo(EnemyBody.LungePx));
        }

        [Test]
        public void AnOwnAttack_StepsInAsFarAsTheJsDid_AndStopsAtItsWeaponsLength()
        {
            Assert.That(EnemyBody.OwnReach(306f, 0f), Is.EqualTo(306f - EnemyBody.HeroClear));
            Assert.That(EnemyBody.OwnReach(150f, 0f), Is.EqualTo(EnemyMotionShape.Reach(StrikeSystem.Thrust) + L.LungePx));
            Assert.That(EnemyBody.OwnReach(306f, 175f), Is.EqualTo(131f), "the spear's tip reaches him from there");
            Assert.That(EnemyBody.OwnReach(900f, 175f), Is.EqualTo(230f));
        }

        [Test]
        public void ATallOrWideBody_LeansLess()
        {
            Assert.That(EnemyBody.AngleShare(175f, 128f), Is.EqualTo(1f));
            Assert.That(EnemyBody.AngleShare(215f, 461f), Is.InRange(0.5f, 0.6f));
            Assert.That(EnemyBody.AngleShare(644f, 765f), Is.InRange(0.3f, 0.5f));
        }
    }
}
