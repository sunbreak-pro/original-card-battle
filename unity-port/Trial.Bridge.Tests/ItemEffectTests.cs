// The 13 tools and consumables from 出立's table to the thing they change (tools_and_consumables_v4.md §2, §3): each is put in the
// pack by its id, carried the way 出立する carries it, and compared with the same run without it. The rules' corner cases are
// the cores' tests (DepartureToolTests, TrialRulesTests); this holds that no item is lost on the way and that the number
// the screen prints is the one that acts.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BattleCore;
using Depiction.Bridge;
using DungeonContent;
using DungeonCore;
using Exploration;
using Exploration.Bridge;
using NUnit.Framework;
using Trial.Geometry;

namespace Trial.Bridge.Tests
{
    public class ItemEffectTests
    {
        private const int LowHp = 10, LowStamina = 2;

        private static Expedition SetOut(params string[] ids)
        {
            var pack = DepartureCarry.NewBuilder();
            foreach (string id in ids)
                Assert.That(ItemCatalogue.Tools.Any(t => t.Id == id) ? pack.AddTool(id) : pack.AddConsumable(id), Is.True, id);
            CarriedSupplies carried = DepartureCarry.Carry(pack.Build(DeckBuilder.Prototype()));
            var start = new RunStart { Seed = 4, Hp = LowHp, Stamina = LowStamina, Loadout = Loadouts.ToRunLoadout(carried.Loadout) };
            return new Expedition(start, null, carried.BattleToolIds, null, null, new ExpeditionOptions { Trial = true });
        }

        private static ExplorationState StateWith(params string[] ids) => SetOut(ids).Session.State;

        private static BattleState BattleWith(params string[] ids) => SetOut(ids).StartEncounter().NextLaunch().CreateSource().State;

        private static ExplorationState Used(string id) => ExplorationReducer.UseConsumable(StateWith(id), 0);

        [Test]
        public void 帰り道の糸_HandsOverInOneDay_OnlyAfterASurvival()
        {
            ExplorationState with = StateWith("kaerimichi_no_ito"), without = StateWith();
            int Days(ExplorationState s, RunPhase end) => s.DaysLeft - s.Calendar.Handover(end, s.Loadout.ShortHandover).DaysLeft;
            Assert.That(Days(with, RunPhase.Survived), Is.EqualTo(ItemCatalogue.Tool("kaerimichi_no_ito").Amount));
            Assert.That(Days(without, RunPhase.Survived), Is.EqualTo(3));
            Assert.That(Days(with, RunPhase.Fallen), Is.EqualTo(Days(without, RunPhase.Fallen)));
            Assert.That(Days(with, RunPhase.Completed), Is.EqualTo(Days(without, RunPhase.Completed)));
        }

        [Test]
        public void 日読みの砂_SavesTheEntrysDay() =>
            Assert.That(StateWith("hiyomi_no_suna").DaysLeft, Is.EqualTo(StateWith().DaysLeft + 1));

        [Test]
        public void 写しの帳_LetsThePlayerChooseTheSurvey()
        {
            Assert.That(StateWith("utsushi_no_tobari").Loadout.ChoosesSurvey, Is.True);
            Assert.That(StateWith().Loadout.ChoosesSurvey, Is.False);
        }

        [Test]
        public void 灯芯の欠片_RaisesTheInterludeByItsAmount()
        {
            int with = ExplorationReducer.InterludePercent(StateWith("toshin_no_kakera")), without = ExplorationReducer.InterludePercent(StateWith());
            Assert.That((without, with), Is.EqualTo((30, 45)), "the note prints both");
            Assert.That(with - without, Is.EqualTo(ItemCatalogue.Tool("toshin_no_kakera").Amount));
        }

        [Test]
        public void 間合いの履_StartsOneCellBack()
        {
            BattleState with = BattleWith("maai_no_kutsu"), without = BattleWith();
            Assert.That(with.Player.Cell, Is.EqualTo(without.Player.Cell - 1));
            Assert.That(with.Gap, Is.EqualTo(without.Gap + 1));
        }

        [Test]
        public void 息継ぎの笛_OpensWithThreeMoreStamina() =>
            Assert.That(BattleWith("ikitsugi_no_fue").Player.Stamina, Is.EqualTo(BattleWith().Player.Stamina + 3));

        [Test]
        public void 竜鱗の欠片_And_竜語の符_AreInTheBattlesTools()
        {
            Assert.That(BattleWith("ryurin_no_kakera").Tools.FirstHitGuard, Is.EqualTo(5));
            Assert.That(BattleWith("ryugo_no_fu").Tools.BossWordWard, Is.EqualTo(1));
            Assert.That(BattleWith().Tools.FirstHitGuard + BattleWith().Tools.BossWordWard, Is.EqualTo(0));
        }

        [Test]
        public void 早駆けの丸薬_FreesTheNextNewNode()
        {
            ExplorationState used = Used("hayagake_no_gan");
            Assert.That(used.NextStepFree, Is.True);
            Assert.That(StateWith().NextStepFree, Is.False);
        }

        [Test]
        public void 薬草_HealsAFifthOfTheMaximum() =>
            Assert.That(Used("yakuso").Hp, Is.EqualTo(LowHp + StateWith().MaxHp * ItemCatalogue.Consumable("yakuso").Amount / 100));

        [Test]
        public void 濃い干し肉_RaisesTheMaximumStamina() =>
            Assert.That(Used("koi_hoshiniku").MaxStamina, Is.EqualTo(StateWith().MaxStamina + 1));

        [Test]
        public void 忘れ水_FillsTheStamina()
        {
            Assert.That(StateWith().Stamina, Is.LessThan(StateWith().MaxStamina));
            Assert.That(Used("wasuremizu").Stamina, Is.EqualTo(StateWith().MaxStamina));
        }

        [Test]
        public void 標の石_JumpsPastTheNeighbours_AndIsSpent()
        {
            ExplorationState state = StateWith("shirube_no_ishi");
            int far = state.Map.Nodes.First(n => !state.HasResolved(n.Id) && !state.Map.Neighbours(state.CurrentNodeId).Contains(n.Id)).Id;
            ExplorationState after = ExplorationReducer.Teleport(state, 0, far);
            Assert.That(after.CurrentNodeId, Is.EqualTo(far));
            Assert.That(after.DaysLeft, Is.EqualTo(state.DaysLeft - 1), "the jump pays its day");
            Assert.That(after.Loadout.Consumables, Is.Empty);
        }

        [Test]
        public void EveryItem_HasAPicture_AndAPictureStandsForAnItem()
        {
            Assert.That(ItemArt.Ids, Is.EqualTo(ItemCatalogue.All.Select(i => i.Id)));
            Assert.That(ItemArt.Keepsakes, Is.EquivalentTo(Exploration.Bridge.Keepsakes.All.Select(k => k.Id)));
            Assert.That(ItemArt.PathOf("yakuso"), Is.EqualTo("ItemIcon/yakuso"));
            foreach (string none in new[] { "page", "", null }) Assert.That(ItemArt.PathOf(none), Is.Null);
        }

        [Test]
        public void EveryEffectLine_PrintsTheAmount_AndIsNoTwoItems()
        {
            // These four say what they do without a number: the amount is a plain 1.
            var wordsOnly = new[] { ItemEffect.EntryDayFree, ItemEffect.ShortHandover, ItemEffect.ChooseSurveyTarget, ItemEffect.RefillStamina };
            foreach (ItemDef item in ItemCatalogue.All.Where(i => !wordsOnly.Contains(i.Effect)))
                Assert.That(item.EffectLine, Does.Contain(item.Amount.ToString(CultureInfo.InvariantCulture)), item.Id);
            Assert.That(ItemCatalogue.All.Select(i => i.EffectLine), Is.Unique);
        }

        [Test]
        public void TheNotes_CarryNothingWrittenForTheTeam()
        {
            foreach (ItemDef item in ItemCatalogue.All)
                Assert.That(item.Note, Does.Not.Contain(".md").And.Not.Contain("凍結").And.Not.Contain("§"), item.Id);
        }

        [Test]
        public void TheReadingPanel_HoldsThePictureTheEffectTheNote_AndTheStartDiagram()
        {
            TableBox c = DepartTable.ReaderContent;
            // full-width characters are 1 em; digits, signs and spaces are counted as 0.62
            float Ems(string s) => s.Sum(ch => ch < 0x80 ? 0.62f : 1f);
            Assert.That(DepartTable.ReaderNameLine + DepartTable.ReaderEffectLine, Is.LessThanOrEqualTo(DepartTable.ReaderPicture));
            foreach (ItemDef item in ItemCatalogue.All)
            {
                Assert.That(Ems(item.EffectLine) * 20f, Is.LessThanOrEqualTo(c.Right - DepartTable.ReaderTextX), item.Id);
                float need = DepartTable.ReaderPicture + DepartTable.ReaderNoteGap + (float)Math.Ceiling(Ems(item.Note) * 20f / c.W) * 30f;
                if (item.Effect == ItemEffect.WiderStart) need += 12f + 22f + DepartTable.LaneH;
                Assert.That(need, Is.LessThanOrEqualTo(c.H), item.Id);
            }
            foreach (float picture in new[] { DepartTable.ShelfPicture, DepartTable.SlotPicture })
                Assert.That(picture, Is.LessThanOrEqualTo(DepartTable.SocketSize));
            // inside the socket's circle: the picture's shape (64 of its 76 units) reaches no corner past the ring
            Assert.That(DepartTable.ShelfPicture * 64f / 76f, Is.LessThan(DepartTable.SocketSize - 6f));
            Assert.That(DepartTable.SlotPicture, Is.LessThan(DepartTable.ToolSlots.H));
        }

        [Test]
        public void AFoundItemsLine_NamesItsPicture()
        {
            foreach (ItemDef item in ItemCatalogue.Consumables)
                Assert.That(ExplorationText.FoundConsumableId(ExplorationText.FoundConsumable(item.Name)), Is.EqualTo(item.Id));
            Assert.That(ExplorationText.FoundConsumableId(ExplorationText.FoundPages(1)), Is.Null);
        }

        [Test]
        public void ALongForecast_BreaksBeforeItsFirstNumber()
        {
            Assert.That(ExplorationText.SplitForecast(ExplorationText.HasteEffect), Is.EqualTo(new[] { "次の新しい場所", "1 つで日が進まない" }));
            Assert.That(ExplorationText.SplitForecast(ExplorationText.MaxStaminaChange(10, 11)), Is.EqualTo(new[] { "最大スタミナ", "10 → 11" }));
            Assert.That(ExplorationText.SplitForecast("変わらない"), Is.EqualTo(new[] { "変わらない" }));
        }
    }
}
