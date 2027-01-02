using System.Linq;
using NUnit.Framework;

namespace InheritanceCore.Tests
{
    /// <summary>灰の夢 and 灯の石板 (CAMP_FACILITIES_DESIGN.md §7, dungeon_exploration_v4.md §3.6).</summary>
    public class DreamRecordTests
    {
        private const string Stag = "vine_crown_stag";

        private static CommandRecord Rich(int light = 50, int shards = 50, DreamRecord? dream = null) =>
            new CommandRecord(shards: shards, dream: new DreamRecord(poured: light, lit: dream?.Lit, embers: dream?.Embers));

        private static DreamRecord Lit(int vessel = 0, int bright = 0, int vital = 0, int spirit = 0) => new DreamRecord(lit: new[] { vessel, bright, vital, spirit });

        [Test]
        public void TheLantern_HoldsThree_AndLosesWhatItHasNoRoomFor()
        {
            DreamRecord dream = DreamRecord.Empty.Gain(2).Gain(3);
            Assert.That(dream.Light, Is.EqualTo(3));
            Assert.That(Lit(vessel: 3).Gain(9).Light, Is.EqualTo(7));
            Assert.That(Lit(vessel: 14).Gain(900).Light, Is.EqualTo(900), "the last mark takes the cap away");
            dream = dream.Pour();
            Assert.That((dream.Light, dream.Poured), Is.EqualTo((0, 3)));
            Assert.Throws<InheritanceRuleException>(() => dream.SpendLight());
        }

        [Test]
        public void AMark_TakesTheStonesLightFirst_ThenTheLanterns_AndItsShards()
        {
            CommandRecord r = new CommandRecord(shards: 1, dream: new DreamRecord(light: 3, poured: 2)).LightMark(StoneColumn.Vitality);
            Assert.That((r.Dream.Light, r.Dream.Poured, r.Shards, r.Dream.Lit[2], r.Dream.Powers.MaxHp), Is.EqualTo((3, 0, 1, 1, 5)));
            r = r.LightMark(StoneColumn.Vitality);
            Assert.That((r.Dream.Light, r.Shards, r.Dream.Powers.MaxHp), Is.EqualTo((0, 0, 10)));
            Assert.That(r.Dream.WhyNot(StoneColumn.Vitality, 9), Is.EqualTo(MarkRefusal.NotEnoughLight));
            Assert.Throws<InheritanceRuleException>(() => r.LightMark(StoneColumn.Vitality));
            Assert.That(new DreamRecord(poured: 9, lit: new[] { 1, 0, 0, 0 }).WhyNot(StoneColumn.Vessel, 0), Is.EqualTo(MarkRefusal.NotEnoughShards));
        }

        [Test]
        public void AnEmber_OpensABandOfTheStone_OrIsTakenForAnItem()
        {
            CommandRecord r = Rich();
            for (int i = 0; i < 3; i++) r = r.LightMark(StoneColumn.Spirit);
            Assert.That(r.Dream.WhyNot(StoneColumn.Spirit, r.Shards), Is.EqualTo(MarkRefusal.BandShut));
            r = r.WithDream(r.Dream.Place(Stag));
            Assert.That((r.Dream.RestPercent, r.Dream.OpenBands), Is.EqualTo((DreamRecord.UsualRestPercent, 2)));
            for (int i = 0; i < 3; i++) r = r.LightMark(StoneColumn.Spirit);
            Assert.That(r.Dream.WhyNot(StoneColumn.Spirit, r.Shards), Is.EqualTo(MarkRefusal.BandShut), "the third band waits on the second boss");
            StonePowers p = r.Dream.Powers;
            Assert.That((p.StartGuard, p.WinHeal, p.FirstBlow, p.StartStamina), Is.EqualTo((10, 4, 5, 1)));
            DreamRecord held = r.Dream.Trade(Stag, EmberGift.Fire);
            Assert.That((held.RestPercent, held.Has(EmberGift.Fire), held.Has(EmberGift.Return), held.OpenBands), Is.EqualTo((100, true, false, 2)), "an item opens no band");
            Assert.Throws<InheritanceRuleException>(() => held.Trade("another", EmberGift.Fire), "one of each item");
            DreamRecord whole = held.Place(Stag).Place(Stag).Place(Stag);
            Assert.That((whole.OpenBands, whole.StoneTakesEmber, held.StoneTakesEmber), Is.EqualTo((4, false, true)));
            Assert.Throws<InheritanceRuleException>(() => whole.Place(Stag));
        }

        [Test]
        public void TheWholeStone_GivesAHundredHpInTheEnd_AndTenStaminaMoreThanItsStart()
        {
            StonePowers all = Lit(14, 14, 14, 14).Powers;
            Assert.That((all.MaxHp, all.MaxStamina, all.Keeps, all.Sight), Is.EqualTo((50, 4, 2, int.MaxValue)));
            Assert.That(Enumerable.Range(0, LanternStone.Depth).Select(LanternStone.BandOf), Is.EqualTo(new[] { 0, 0, 0, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3 }));
        }

        [Test]
        public void TheVesselsMarks_OpenTheSixLockedPlaces_OneOnTheFirstLayer()
        {
            Assert.That(DreamRecord.Empty.Powers.TechniqueSlots, Is.EqualTo(6));
            Assert.That(Enumerable.Range(1, LanternStone.Depth).Select(n => Lit(vessel: n).Powers.TechniqueSlots),
                Is.EqualTo(new[] { 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 12 }));
        }

        [Test]
        public void TheRecord_ComesBackFromTheSave_AndASaveWithoutADreamIsAnEmptyOne()
        {
            var dream = new DreamRecord(2, 5, new[] { 3, 1, 4, 0 }, new[] { new PlacedEmber(Stag, EmberGift.FightAgain), new PlacedEmber(Stag) }, 1, 0, "shadow_hound", again: new[] { Stag });
            DreamRecord back = DreamRecord.FromJson(Json.Parse(Json.Stringify(dream.ToJson())));
            Assert.That(Json.Stringify(back.ToJson()), Is.EqualTo(Json.Stringify(dream.ToJson())));
            Assert.That((back.Foe, back.Has(EmberGift.FightAgain), back.Reads), Is.EqualTo(("shadow_hound", true, 1)));
            Assert.That((back.OpenBands, back.Again.Single()), Is.EqualTo((2, Stag)));
            string older = Json.Stringify(dream.ToJson()).Replace("\"Use\":\"FightAgain\"", "\"Gift\":\"FightAgain\"");
            Assert.That((older.Contains("Gift"), DreamRecord.FromJson(Json.Parse(older)).Embers.Count), Is.EqualTo((true, 1)), "a 火種 that both opened a band and gave something is in hand again");
            Assert.That(DreamRecord.FromJson(null), Is.SameAs(DreamRecord.Empty));
            Assert.That(Json.Stringify(new CommandRecord(shards: 1).ToJson()), Does.Not.Contain("Dream"), "an older save reads as before");
            Assert.Throws<InheritanceRuleException>(() => new DreamRecord(lit: new[] { 15, 0, 0, 0 }));
        }

        [Test]
        public void AFall_KeepsTheStoneAndTheLight_AndAllowsAVisitsThingsAgain()
        {
            CommandRecord fallen = new CommandRecord(shards: 2, dream: new DreamRecord(2, 5, new[] { 3, 0, 0, 0 }, new[] { new PlacedEmber(Stag, EmberGift.FightAgain) }, reads: 1)).AfterFall(0);
            Assert.That((fallen.Shards, fallen.Dream.Light, fallen.Dream.Poured, fallen.Dream.Lit[0], fallen.Dream.Reads), Is.EqualTo((2, 2, 5, 3, 0)));
        }
    }
}
