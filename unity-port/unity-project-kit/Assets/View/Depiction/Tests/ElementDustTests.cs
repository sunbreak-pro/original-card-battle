using System.Linq;
using NUnit.Framework;

namespace Depiction.Tests
{
    /// <summary>command_battle_v1 §5.2.4: each technique throws up what its 流派's element is, and it is gone soon after.</summary>
    public class ElementDustTests
    {
        [Test]
        public void EveryMotion_ThrowsOnlyWhatElementDustKnows()
        {
            foreach (string id in TechniqueMotions.Ids)
                foreach (ElementBurst burst in TechniqueMotions.ThrownBy(id)) Assert.That(ElementDust.Kinds, Does.Contain(burst.Kind), id);
            string[] Of(string id) => TechniqueMotions.ThrownBy(id).Select(b => b.Kind).Distinct().ToArray();
            Assert.That(Of("haze"), Is.EquivalentTo(new[] { "haze", "mist" }));
            Assert.That(Of("step"), Does.Contain("blaze"));
            Assert.That(Of("calm"), Is.EquivalentTo(new[] { "drop", "ring" }));
            Assert.That(Of("iron"), Does.Contain("stone"));
        }

        [Test]
        public void EveryKind_IsDrawn_AndGoesOut()
        {
            foreach (string kind in ElementDust.Kinds)
            {
                var dust = new ElementDust();
                dust.Throw(new ElementBurst(0f, kind, 300f), (_, at) => at, 0.5f);
                dust.Step(1f / 60f, 0f);
                dust.Step(0.1f, 0f);
                Assert.That(dust.Front.Count + dust.Behind.Count, Is.GreaterThan(0), kind);
                Assert.That(dust.Front.Concat(dust.Behind).All(d => d.Alpha >= 0f && d.Alpha <= 1f && !float.IsNaN(d.X + d.Y + d.W + d.H)), Is.True, kind);
                for (int i = 0; i < 180; i++) dust.Step(1f / 60f, 0f);
                Assert.That((dust.Any, dust.Front.Count, dust.Behind.Count), Is.EqualTo((false, 0, 0)), kind);
            }
        }

        [Test]
        public void TheRig_GivesEachBurstOnce()
        {
            var rig = new FigureRig();
            rig.Act("calm");
            for (int i = 0; i < 120; i++) rig.Step(1f / 60f, 0f, 0f, 0f);
            Assert.That(rig.Thrown.Select(b => b.Kind), Is.EqualTo(new[] { "drop", "ring" }));
        }
    }
}
