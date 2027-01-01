using NUnit.Framework;

namespace Trial.Audio.Synth.Tests
{
    public class MusicRulesTests
    {
        [Test]
        public void TheSlider_RunsFromSilenceToFull()
        {
            Assert.That(MusicRules.Gain(0), Is.EqualTo(0));
            Assert.That(MusicRules.Gain(MusicRules.DefaultVolume), Is.EqualTo(0.156).Within(0.001));
            Assert.That(MusicRules.Gain(1), Is.EqualTo(1));
        }

        [Test]
        public void TheElitePiece_GrowsOnce()
        {
            Assert.That(MusicRules.Swell("bgm_elite", 0), Is.EqualTo(0.2).Within(0.001));
            Assert.That(MusicRules.Swell("bgm_elite", 4), Is.GreaterThan(0.2).And.LessThan(1));
            Assert.That(MusicRules.Swell("bgm_elite", MusicRules.SwellSeconds), Is.EqualTo(1));
            Assert.That(MusicRules.Swell("bgm_elite", 60), Is.EqualTo(1));
            Assert.That(MusicRules.Swell("bgm_mid_strings", 0), Is.EqualTo(1));
        }
    }
}
