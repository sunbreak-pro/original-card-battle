// The command battle's record through the save: a life stopped in the middle comes back with the same record, and the next life starts from it.
using System.Linq;
using DungeonCore;
using Exploration;
using Exploration.Bridge;
using InheritanceCore;
using NUnit.Framework;
using static Trial.Bridge.Tests.LifeTestKit;

namespace Trial.Bridge.Tests
{
    public sealed class CommandRecordLifeTests
    {
        private static readonly CommandRecord Grown = new CommandRecord(
            new[] { new ChainUse("c_split", 3), new ChainUse("c_shadow", 1) }, new[] { "c_split" }, new[] { "moon" }, new[] { "c_split", "over", "focus" }, 4);

        private static Lineage Commanding(ulong seed = 7)
        {
            Lineage lineage = Inheritance.NewLineage(seed, carryOver: true);
            return lineage.WithCarryover(lineage.Carryover.WithCommands(Grown));
        }

        private static string Text(CommandRecord record) => Json.Stringify(record.ToJson());

        private static void FightOnce(RecordedExpedition ex)
        {
            RecordedBattle battle = ex.StartEncounter();
            while (!battle.Over)
            {
                RecordedSource source = battle.StartNext(true);
                Fight(source);
                battle.Finish(source);
            }
            ex.Return();
        }

        /// <summary>A life whose first fight the stand-in card player won, so its reward waits.</summary>
        private static (LifeStartData Start, Expedition Raw, RecordedExpedition Ex) AfterAWin()
        {
            for (ulong seed = 1; seed <= 30; seed++)
            {
                LifeStart ls = Inheritance.StartLife(Commanding(seed));
                DepartureChoice choice = Departure(ls);
                choice.Deck = StrongDeck();
                LifeStartData start = Clone(ByTheCalendar(Seasoned(Life.MakeStart(ls, choice, "moon"))));
                Assert.That(Text(start.Commands), Is.EqualTo(Text(Grown)));
                Expedition raw = Life.LifeSetup(start).Expedition;
                RecordedExpedition ex = Recorder.RecordExpedition(raw);
                FightOnce(ex);
                if (raw.Reward != null) return (start, raw, ex);
            }
            throw new AssertionException("no first fight was won");
        }

        [Test]
        public void ALifeStoppedInTheMiddle_ComesBackWithTheSameRecord_AndTheSameRewardWaiting()
        {
            (LifeStartData start, Expedition raw, RecordedExpedition ex) = AfterAWin();
            Expedition waiting = Replayed(start, ex.Log);
            Assert.That((waiting.Reward.Shards, waiting.Reward.ItemId), Is.EqualTo((raw.Reward.Shards, raw.Reward.ItemId)));

            Assert.That(ex.TakeShards(), Is.True);
            Assert.That(ex.ChooseCommands(new[] { "moon" }, new[] { "over", "c_split", "trip", "press" }), Is.True);
            Assert.That(ex.ChooseCommands(new[] { "iron" }, new[] { "over" }), Is.False);
            Expedition back = Replayed(start, ex.Log);
            Assert.That(back.TechniqueRecord.Shards, Is.EqualTo(5));
            Assert.That(Text(back.TechniqueRecord), Is.EqualTo(Text(raw.TechniqueRecord)));
        }

        private static Expedition Replayed(LifeStartData start, LifeLog log)
        {
            Expedition again = Life.LifeSetup(Clone(start)).Expedition;
            Recorder.ReplayLife(again, LifeLog.FromJson(Json.Parse(Json.Stringify(log.ToJson()))));
            return again;
        }

        [Test]
        public void AFall_KeepsTheRecordForTheNextLife()
        {
            LifeStart ls = Inheritance.StartLife(Commanding());
            Expedition raw = Life.LifeSetup(Clone(Life.MakeStart(ls, Plain(ls), "moon"))).Expedition;
            ExplorationState end = Walk(Recorder.RecordExpedition(raw), (open, st) => open[0], new WalkOptions());
            Lineage next = Inheritance.RecordEnd(ls.Lineage, null, Inheritance.PlaceFromState(end), raw.Mastery,
                Names.LifeJournal(raw, ""), Names.EndOptions(raw, end));
            Assert.That(Text(next.Carryover.Commands), Is.EqualTo(Text(raw.TechniqueRecord.AfterFall(0))));
            Assert.That(next.Carryover.Commands.Shards, Is.EqualTo(4));
            Assert.That(Text(Life.MakeStart(Inheritance.StartLife(next), Plain(ls), "moon").Commands), Is.EqualTo(Text(next.Carryover.Commands)));
        }

        [Test]
        public void ABadRecord_IsABadSave()
        {
            LifeStart ls = Inheritance.StartLife(Commanding());
            JsonObject json = Life.MakeStart(ls, Plain(ls), "moon").ToJson();
            ((JsonObject)json["commands"])["Shards"] = -1;
            Assert.Throws<SaveFormatException>(() => LifeStartData.FromJson(json));
        }
    }
}
