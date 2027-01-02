using System;
using System.Collections.Generic;
using System.Linq;
using CommandCore;
using Depiction;
using Depiction.Bridge;
using Exploration.Bridge;
using InheritanceCore;
using NUnit.Framework;
using Trial.Bridge;
using static Trial.Bridge.Tests.LifeTestKit;

namespace Trial.Bridge.Tests
{
    public class CommandPrepLifeTests
    {
        private static LifeStart Start(CommandRecord record = null)
        {
            Lineage lineage = Inheritance.NewLineage(5UL, carryOver: true);
            if (record != null) lineage = lineage.WithCarryover((lineage.Carryover ?? new Carryover(null, null, null)).WithCommands(record));
            return Inheritance.StartLife(lineage);
        }

        private static LifeStartData Depart(LifeStart ls, string lineage, out TechniquePrep prep)
        {
            prep = CommandGrowth.PrepFor(Life.RecordOf(ls), lineage, null);
            return Clone(Life.MakeStart(ls, Plain(ls), prep.Lineage, prep.Seats));
        }

        [Test]
        public void TheFirstLife_SetsOutWithWhatItsSchoolBegins_AndARecord()
        {
            LifeStartData start = Depart(Start(), "moon", out TechniquePrep prep);
            Assert.That(prep.Techniques, Is.EquivalentTo(LineageCatalog.DeckOf(LineageCatalog.Get("moon"), System.Array.Empty<string>())));
            Expedition raw = Life.LifeSetup(start).Expedition;
            Assert.That(raw.FightsWithCommands, Is.True);
            Assert.That(raw.Commands.Lineages, Is.EqualTo(new[] { "moon" }));
            Assert.That(raw.Commands.Seats, Is.EqualTo(prep.Seats));
        }

        [Test]
        public void WhatWasFoundAndLearned_IsOfferedAtTheNextPreparation_AndReadBackFromTheSave()
        {
            CommandRecord record = new CommandRecord(new[] { new ChainUse("c_split", 3) }, techniques: new[] { "kindle" });
            Assert.That(Life.RecordOf(Start(record)).Learned, Is.Empty, "a ready one waits at 剣の輪");
            LifeStart ls = Start(record.WithLearned("c_split"));
            TechniquePrep prep = CommandGrowth.PrepFor(Life.RecordOf(ls), "moon", null);
            SchoolEntry moon = prep.Schools.Single(s => s.Id == "moon");
            Assert.That(prep.InHand(CommandRole.Attack).Concat(prep.InHand(CommandRole.Skill)).Select(t => t.Id), Does.Contain("kindle").And.Contain("c_split"));
            Assert.That(moon.Found, Is.EqualTo(1));
            if (!prep.Has("c_split"))
            {
                prep.Toggle(prep.Techniques.Last(id => CommandCatalog.Get(id).Kind == CommandKind.Attack));
                Assert.That(prep.Toggle("c_split"), Is.True);
            }
            Expedition raw = Life.LifeSetup(Clone(Life.MakeStart(ls, Plain(ls), prep.Lineage, prep.Seats))).Expedition;
            Assert.That(raw.Commands.Commands, Is.EquivalentTo(prep.Techniques));
            Assert.That(raw.Commands.Known, Does.Contain("c_split"));
        }

        [Test]
        public void WhatIsChosenOnTheRoad_StandsWhereItWasPut_AndReplaysFromTheLog()
        {
            LifeStartData start = Depart(Start(new CommandRecord(techniques: new[] { "kindle" })), "moon", out _);
            var log = new LifeLog();
            RecordedExpedition ex = Recorder.RecordExpedition(Life.LifeSetup(start).Expedition, log);
            TechniquePrep prep = ex.Raw.PrepareNext();
            Assert.That(prep.Seats, Is.EqualTo(ex.Raw.Commands.Seats), "the page opens with what the last fight had");
            Assert.That(ex.ChooseCommands(new[] { prep.Lineage }, prep.Techniques, prep.Seats), Is.True, "left as it is");

            int last = Enumerable.Range(0, prep.Seats.Count).Last(i => prep.Seats[i] != null), empty = Enumerable.Range(0, prep.Seats.Count).First(i => prep.Seats[i] == null);
            string moved = prep.Seats[last];
            Assert.That(prep.Stand(moved, empty), Is.True);
            Assert.That(ex.ChooseCommands(new[] { prep.Lineage }, prep.Techniques, prep.Seats), Is.True);
            Assert.That(ex.Raw.Commands.Seats, Is.EqualTo(prep.Seats));
            Assert.That(ex.Raw.PrepareNext().Seats[empty], Is.EqualTo(moved));

            Expedition again = Life.LifeSetup(Clone(start)).Expedition;
            Recorder.Replay(again, log);
            Assert.That(again.Commands.Seats, Is.EqualTo(prep.Seats));
            Assert.That(again.Commands.Commands, Is.EquivalentTo(prep.Techniques));
        }

        [Test]
        public void AnotherSchoolOnTheRoad_BringsItsOwnTechniquesAndStance()
        {
            Expedition raw = Life.LifeSetup(Depart(Start(), "moon", out _)).Expedition;
            TechniquePrep prep = raw.PrepareNext();
            Assert.That(prep.Choose("water"), Is.True);
            Assert.That(raw.ChooseCommands(new[] { prep.Lineage }, prep.Techniques, prep.Seats), Is.True);
            Assert.That(raw.Commands.Lineages, Is.EqualTo(new[] { "water" }));
            Assert.That(raw.Commands.Commands, Is.EquivalentTo(LineageCatalog.DeckOf(LineageCatalog.Get("water"), System.Array.Empty<string>())));
        }

        [Test]
        public void ALifeOfCards_KeepsNoRecordOfItsOwn()
        {
            LifeStart ls = Start(new CommandRecord(shards: 2));
            Assert.That(Life.LifeSetup(Clone(Life.MakeStart(ls, Plain(ls)))).Expedition.FightsWithCommands, Is.False);
        }
    }
}
