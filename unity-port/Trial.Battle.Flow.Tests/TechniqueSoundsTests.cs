// dotnet-only: what the command battle sounds like (the prototype's sound.js).
using System.Collections.Generic;
using System.Linq;
using CommandCore;
using Depiction;
using NUnit.Framework;

namespace Trial.Battle.Flow.Tests
{
    public class TechniqueSoundsTests
    {
        private static Cue Blow(int unit = -1) => new Cue { Kind = CueKind.Slash, Source = UnitSide.Player, Target = UnitSide.Enemy, Unit = unit };

        private static TechniqueVoice Chain(string id, params Cue[] cues) =>
            TechniqueVoice.Of(new DepictionEvent { Kind = DepictionEventKind.Chain, ChainId = id, Cues = cues.ToList() });

        [TestCaseSource(nameof(Every))]
        public void EveryTechniqueAndChain_HasItsOwnSound(string id) =>
            Assert.That(TechniqueSounds.Of(id, SoundPart.Blow).Name, Does.StartWith("tech_"));

        private static IEnumerable<string> Every() => CommandCatalog.Basic.Concat(CommandCatalog.Learned).Select(c => c.Id).Concat(ChainCatalog.All.Select(c => c.Id)).Distinct();

        [Test]
        public void TheLastBlow_SoundsUnlikeTheOnesBeforeIt()
        {
            TechniqueVoice voice = Chain("c_shadow", Blow(), Blow());
            Assert.That(voice.NextBlow(StrikeSystem.Slash, false).Name, Is.EqualTo("tech_c_shadow_hit"));
            Assert.That(voice.NextBlow(StrikeSystem.Slash, false).Name, Is.EqualTo("tech_c_shadow"));
        }

        [Test]
        public void EarlyBlowsWithoutARecording_SoundAsTheWeapon()
        {
            TechniqueVoice voice = Chain("c_flash", Blow(), Blow());
            Assert.That(voice.NextBlow(StrikeSystem.Thrust, false).Name, Is.EqualTo("thrust"));
            Assert.That(voice.NextBlow(StrikeSystem.Thrust, false).Name, Is.EqualTo("tech_c_flash"));
        }

        [Test]
        public void OneBlowOnSeveralEnemies_IsTheLastBlowOnEach()
        {
            TechniqueVoice voice = Chain("g_blaze", Blow(0), Blow(1));
            Assert.That(voice.NextBlow(StrikeSystem.Slash, true).Name, Is.EqualTo("tech_g_blaze"));
            Assert.That(voice.NextBlow(StrikeSystem.Slash, true).Name, Is.EqualTo("tech_g_blaze"));
        }

        [Test]
        public void ATechniqueThatStrikesNoOne_TellsOfItself()
        {
            TechniqueVoice voice = TechniqueVoice.Of(new DepictionEvent { Kind = DepictionEventKind.PlayCard, Technique = true, CardId = "iron", Cues = new List<Cue>() });
            Assert.That(voice.Tells);
            Assert.That(voice.Settled().Name, Is.EqualTo("tech_iron"));
        }
    }
}
