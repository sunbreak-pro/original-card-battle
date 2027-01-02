using System.Linq;
using CommandCore;
using Depiction.Bridge;
using Exploration.Bridge;
using InheritanceCore;
using NUnit.Framework;
using static Trial.Bridge.Tests.LifeTestKit;

namespace Trial.Bridge.Tests
{
    public class CommandLifeTests
    {
        [Test]
        public void ALifeOfTechniques_FightsWithThem_KeepsTheExplorationsStamina_AndReplays()
        {
            LifeStart ls = Inheritance.StartLife(Inheritance.NewLineage(8, carryOver: true));
            LifeStartData start = Clone(Life.MakeStart(ls, Plain(ls), "shadow"));
            Assert.That(start.Lineage, Is.EqualTo("shadow"));

            Expedition raw = Life.LifeSetup(start).Expedition;
            RecordedExpedition rec = Recorder.RecordExpedition(raw);
            Walk(rec, (open, st) => open[0], new WalkOptions());
            Assert.That(rec.Log.Count(e => e.Method == "TryPlay"), Is.GreaterThan(0));
            Assert.That(rec.Log.Where(e => e.Method == "TryPlay").All(e => CommandCatalog.Basic.Any(c => c.Id == (string)e.Args[0])), Is.True);

            Expedition again = Life.LifeSetup(Clone(start)).Expedition;
            Recorder.ReplayLife(again, rec.Log);
            Assert.That(again.Session.State.Hp, Is.EqualTo(raw.Session.State.Hp));
            Assert.That(again.Session.State.Stamina, Is.EqualTo(raw.Session.State.Stamina));
            Assert.That(again.Commands.Known, Is.EquivalentTo(raw.Commands.Known));
        }

        [Test]
        public void AStartWithAnUnknownLineageDoesNotLoad()
        {
            LifeStart ls = Inheritance.StartLife(Inheritance.NewLineage(8));
            JsonObject json = Life.MakeStart(ls, Plain(ls), "shadow").ToJson();
            json["lineage"] = "thunder";
            Assert.Throws<SaveFormatException>(() => LifeStartData.FromJson(json));
            Assert.That(Life.MakeStart(ls, Plain(ls)).ToJson().ContainsKey("lineage"), Is.False);
        }

        [Test]
        public void TheTechniquesChosenForTheDescent_AreFoughtWith_AndThoseOfAnotherSchoolDoNotLoad()
        {
            LifeStart ls = Inheritance.StartLife(Inheritance.NewLineage(8));
            var few = new string[12];
            (few[0], few[5], few[6], few[11]) = ("trip", "over", "kindle", "press");
            LifeStartData start = Clone(Life.MakeStart(ls, Plain(ls), "moon", few));
            Assert.That(Life.LifeSetup(start).Expedition.Commands.Commands, Is.EqualTo(new[] { "trip", "over", "kindle", "press" }));
            JsonObject json = start.ToJson();
            json["lineage"] = "water";
            Assert.Throws<SaveFormatException>(() => LifeStartData.FromJson(json));
        }

        [Test]
        public void TheBoardsPlacesAreKeptWithTheSettings()
        {
            var prep = new TechniquePrep("water");
            prep.Toggle(prep.Techniques[0]);
            var store = new MemoryKeyValueStore();
            prep.Open(2);
            Save.WriteSettings(store, new TrialSettings { Seats = prep.Kept, SeatSets = prep.SetsInUse });
            TrialSettings read = TrialSettings.Load(store);
            var again = new TechniquePrep("water", read.Seats, sets: read.SeatSets);
            Assert.That((again.Set, again.Seats), Is.EqualTo((2, prep.Seats)));
        }

        [Test]
        public void AnEncountersNextFight_KnowsTheChainsTheLastOneFound()
        {
            CommandKit kit = CommandKit.Of("shadow").After(new[] { new ChainSetOff(ChainCatalog.Get("c_shadow"), 1, 2) });
            Assert.That(kit.Known, Is.EqualTo(new[] { "c_shadow" }));
        }
    }
}
