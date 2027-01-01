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
    }
}
