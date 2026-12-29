// #1105: the journal's 「戦い方」 page opens by itself once, at the start of the first fight, and the fight waits for it;
// the save keeps "guideRead" so neither a chain's second fight, a reload nor the next descent opens it again, and an
// old save without the key still loads.
using Depiction;
using NUnit.Framework;
using static Trial.Bridge.Tests.SaveTestKit;

namespace Trial.Bridge.Tests
{
    public class PlayGuideGateTests
    {
        [SetUp]
        public void ResetQueue() => Microtasks.Reset();

        private static TrialSave Reloaded(TrialSave save)
        {
            var store = new MemoryKeyValueStore();
            Assert.That(Save.WriteSave(store, save), Is.True);
            OpenedSave opened = Save.OpenSave(store);
            Assert.That(opened.Unreadable, Is.Null);
            return opened.Save;
        }

        [Test]
        public void TheFirstFight_OpensThePage_MarksTheSave_AndWaitsUntilItCloses()
        {
            var gate = new PlayGuideGate();
            var save = new TrialSave(NewLineage(3));
            Assert.That(gate.FightMayStart, Is.True);

            Assert.That(gate.OpenAtFightStart(save, fightStart: true), Is.True);
            Assert.That(save.GuideRead, Is.True, "marked as it opens, so a reload while it is open finds it read");
            Assert.That(gate.Holding, Is.True);
            Assert.That(gate.FightMayStart, Is.False, "the fight does not start while the page is open");

            Assert.That(gate.Close(), Is.True, "it held a fight");
            Assert.That(gate.FightMayStart, Is.True, "closing the page lets the fight start");
            Assert.That(gate.Close(), Is.False, "nothing is held any more");
        }

        [Test]
        public void TheChainsSecondFight_AndEveryLaterOne_DoNotOpenIt()
        {
            var gate = new PlayGuideGate();
            var save = new TrialSave(NewLineage(3));
            Assert.That(gate.OpenAtFightStart(save, true), Is.True);
            gate.Close();
            Assert.That(gate.OpenAtFightStart(save, true), Is.False, "the chain's second fight");
            Assert.That(gate.FightMayStart, Is.True, "and it starts at once");
            Assert.That(new PlayGuideGate().OpenAtFightStart(save, true), Is.False, "the next descent, with the same save");
        }

        [Test]
        public void AReload_AfterThePageOpened_DoesNotOpenItAgain()
        {
            var save = new TrialSave(NewLineage(3));
            Assert.That(new PlayGuideGate().OpenAtFightStart(save, true), Is.True);
            TrialSave back = Reloaded(save);
            Assert.That(back.GuideRead, Is.True);
            Assert.That(new PlayGuideGate().OpenAtFightStart(back, true), Is.False);
        }

        [Test]
        public void AFightResumedFromAReload_IsUnderWay_AndDoesNotOpenIt()
        {
            var gate = new PlayGuideGate();
            var save = new TrialSave(NewLineage(3));
            Assert.That(PlayGuideGate.OpensAt(save, fightStart: false), Is.False);
            Assert.That(gate.OpenAtFightStart(save, fightStart: false), Is.False);
            Assert.That(save.GuideRead, Is.False, "nothing is marked: the next fresh fight opens it");
            Assert.That(gate.FightMayStart, Is.True);
            Assert.That(gate.OpenAtFightStart(save, fightStart: true), Is.True);
        }

        [Test]
        public void NoSave_NothingOpens()
        {
            Assert.That(PlayGuideGate.OpensAt(null, true), Is.False);
            Assert.That(new PlayGuideGate().OpenAtFightStart(null, true), Is.False);
        }

        [Test]
        public void AnOldSaveWithoutTheKey_Loads_ReadsAsNotRead_AndWritesBackAsItWas()
        {
            var lineage = NewLineage(3);
            string lin = Serialize(lineage);
            // The JS's text, and this build's before #1105: no "guideRead".
            string old = "{\"v\":1,\"rev\":4,\"tab\":\"t\",\"lineage\":" + lin + ",\"life\":null,\"deckSave\":\"side_sweep:2\"}";
            var store = new MemoryKeyValueStore();
            store.Write(Save.SaveKey, old);

            OpenedSave opened = Save.OpenSave(store);
            Assert.That(opened.Unreadable, Is.Null, "an old save does not break");
            Assert.That(opened.Save, Is.Not.Null);
            Assert.That(opened.Save.GuideRead, Is.False);
            Assert.That(opened.Save.DeckSave, Is.EqualTo("side_sweep:2"));
            Assert.That(Save.SaveText(opened.Save, new Stamp(4, "t")), Is.EqualTo(old), "written back byte for byte");
            Assert.That(PlayGuideGate.OpensAt(opened.Save, true), Is.True, "the player of an old save sees the page once");
        }

        [Test]
        public void TheKey_IsWrittenLast_AndOnlyWhenSet_AndOnlyTrueReadsAsRead()
        {
            var lineage = NewLineage(3);
            string lin = Serialize(lineage);
            var save = new TrialSave(lineage) { GuideRead = true };
            Assert.That(Save.SaveText(save),
                Is.EqualTo("{\"v\":1,\"lineage\":" + lin + ",\"life\":null,\"deckSave\":null,\"guideRead\":true}"));
            Assert.That(Save.SaveText(new TrialSave(lineage)), Does.Not.Contain("guideRead"));

            foreach (string odd in new[] { "false", "1", "\"true\"", "null" })
            {
                var store = new MemoryKeyValueStore();
                store.Write(Save.SaveKey, "{\"v\":1,\"lineage\":" + lin + ",\"life\":null,\"deckSave\":null,\"guideRead\":" + odd + "}");
                OpenedSave opened = Save.OpenSave(store);
                Assert.That(opened.Unreadable, Is.Null, odd);
                Assert.That(opened.Save.GuideRead, Is.False, odd);
            }
        }

        [Test]
        public void ANewLineage_KeepsWhatTheDeviceHasShown()
        {
            var read = new TrialSave(NewLineage(3)) { GuideRead = true };
            TrialSave anew = TrialSave.Fresh(NewLineage(4), read);
            Assert.That(anew.GuideRead, Is.True, "はじめから does not hand the same player the guide again");
            Assert.That(anew.Lineage.Seed, Is.Not.EqualTo(read.Lineage.Seed));
            Assert.That(anew.Life, Is.Null);
            Assert.That(anew.DeckSave, Is.Null);
            Assert.That(TrialSave.Fresh(NewLineage(4), new TrialSave(NewLineage(3))).GuideRead, Is.False);
            Assert.That(TrialSave.Fresh(NewLineage(4), null).GuideRead, Is.False, "no save before (or one that did not load)");
        }
    }
}
