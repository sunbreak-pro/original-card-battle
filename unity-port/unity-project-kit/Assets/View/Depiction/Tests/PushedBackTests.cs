using System.Linq;
using NUnit.Framework;

namespace Depiction.Tests
{
    public class PushedBackTests
    {
        [Test]
        public void TheEnemyThatCannotBePushed_HoldsOnItsBlade_ThenHeGoesBack()
        {
            foreach (string motion in PushedBack.Motions)
            {
                Assert.That(TechniqueMotions.Ids, Does.Contain(motion));
                Assert.That(PushedBack.MeetsAt(motion), Is.EqualTo(TechniqueMotions.BlowAt(motion)).Within(.001f), motion);
                float held = (PushedBack.SlidesAt(motion) - PushedBack.MeetsAt(motion)) * 1000f;
                Assert.That(held, Is.InRange(350f, 450f), "about 0.4 s");
                Assert.That(PushedBack.Lean(motion, 0f), Is.EqualTo(0f).Within(.01f));
                Assert.That(PushedBack.Lean(motion, held), Is.EqualTo(20f).Within(.01f));
                Assert.That(PushedBack.Lean(motion, held + PushedBack.LeanBackMs), Is.EqualTo(0f).Within(.01f));
                string[] kinds = TechniqueMotions.ThrownBy(motion).Select(b => b.Kind).ToArray();
                Assert.That(kinds.Count(k => k == "break"), Is.EqualTo(3), motion);
                Assert.That(TechniqueMotions.ThrownBy(motion).Select(b => b.At), Is.Ordered, motion);
            }
            Assert.That(PushedBack.Is("divert") || PushedBack.Is(null), Is.False);
        }
    }
}
