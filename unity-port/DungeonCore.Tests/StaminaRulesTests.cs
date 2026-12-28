using DungeonCore;

namespace DungeonCore.Tests
{
    /// <summary>Max stamina on the exploration side, now that the 瘴気 gauge no longer lowers it (#888).</summary>
    public class StaminaRulesTests
    {
        [Test]
        public void TheBaseIsTen()
        {
            Assert.That(StaminaRules.MaxStamina(0), Is.EqualTo(10));
            Assert.That(StaminaRules.BaseMaxStamina, Is.EqualTo(10));
            Assert.That(StaminaRules.FieldRecovery, Is.EqualTo(3));
        }

        [Test]
        public void TheCeilingIsTwenty_AndTheTemporariesReachIt()
        {
            // #901: the exploration's ceiling matches the battle's 20, and the upper stop of +10 lets rests and meals get there.
            Assert.That(StaminaRules.MaxStaminaCeil, Is.EqualTo(20));
            Assert.That(StaminaRules.TempModClamp, Is.EqualTo(10));
            Assert.That(StaminaRules.TempModFloor, Is.EqualTo(-4));
            Assert.That(StaminaRules.MaxStamina(StaminaRules.TempModClamp), Is.EqualTo(StaminaRules.MaxStaminaCeil));
        }

        [TestCase(1, 11)]
        [TestCase(-2, 8)]
        [TestCase(4, 14)]
        [TestCase(5, 15)]
        [TestCase(9, 19)]
        [TestCase(10, 20)]
        [TestCase(11, 20)]
        [TestCase(30, 20)]
        public void RaisingModifiersStopAtPlusTen(int temp, int expected)
        {
            Assert.That(StaminaRules.MaxStamina(temp), Is.EqualTo(expected));
        }

        [TestCase(-4, 6)]
        [TestCase(-5, 6)]
        [TestCase(-9, 6)]
        public void LoweringModifiersStillStopAtMinusFour(int temp, int expected)
        {
            Assert.That(StaminaRules.MaxStamina(temp), Is.EqualTo(expected));
        }

        [Test]
        public void MaxStaminaStaysInsideItsBand()
        {
            for (int temp = -30; temp <= 30; temp++)
            {
                Assert.That(StaminaRules.MaxStamina(temp), Is.InRange(StaminaRules.MaxStaminaFloor, StaminaRules.MaxStaminaCeil));
                Assert.That(StaminaRules.ClampTemp(temp), Is.InRange(StaminaRules.TempModFloor, StaminaRules.TempModClamp));
            }
        }
    }
}
