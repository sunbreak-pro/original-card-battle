using System;
using System.Linq;
using NUnit.Framework;

namespace Depiction.Tests
{
    /// <summary>command_battle_v1 §5.2.3: the light of a strengthened next attack rises beside the body, not over it, and goes out again.</summary>
    public class StrengthLightTests
    {
        private static readonly Func<int, SwayPoint, SwayPoint> Standing = (_, at) => at;

        private static StrengthLight After(float seconds, float strength, bool gathers = false)
        {
            var light = new StrengthLight();
            for (float t = 0f; t < seconds; t += 1f / 60f) light.Step(1f / 60f, strength, gathers, StrengthTone.Ember, Standing);
            return light;
        }

        [Test]
        public void TheWisps_StandBesideTheBody_OverTheHeadOrAtTheFeet()
        {
            AuraDot[] wisps = After(3f, StrengthLight.Held).Dots.Where(d => d.Shape < FigureAura.Wisps).ToArray();
            Assert.That(wisps.Length, Is.GreaterThan(20));
            Assert.That(wisps.Where(d => d.Y > 500f && d.Y < 1100f).All(d => Math.Abs(d.X - 520f) > 100f), Is.True);
            Assert.That(wisps.All(d => d.Y < 1460f), Is.True, "none under the floor");
        }

        [Test]
        public void TheLight_GoesOut()
        {
            StrengthLight light = After(1f, 1f, true);
            Assert.That(light.Shown, Is.True);
            for (int i = 0; i < 180; i++) light.Step(1f / 60f, 0f, false, StrengthTone.Ember, Standing);
            Assert.That((light.Shown, light.Dots.Count), Is.EqualTo((false, 0)));
        }
    }
}
