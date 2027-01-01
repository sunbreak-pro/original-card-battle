// #1105: the journal's 遊び方 pages. Every number the text writes is checked against the core that owns the rule, so a
// rule that moves fails here until the text follows; the text carries no trait word and no word for a life or a
// generation; and the drawer's book has the tab in battle and while exploring, with a battle row that stays at 5 tabs.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using Depiction;
using DungeonContent;
using DungeonCore;
using Exploration;
using Exploration.Bridge;
using Journal;
using NUnit.Framework;
using Calendar = DungeonCore.Calendar;

namespace Trial.Script.Tests
{
    public class PlayGuideTests
    {
        private static JournalPage PageOf(string id) => PlayGuide.Pages().Single(p => p.Id == id);

        private static string Row(string pageId, string label) => PageOf(pageId).Rows.Single(r => r.Label == label).Text;

        private static string AllText =>
            string.Join("\n", PlayGuide.Pages().SelectMany(p => new[] { p.Title }.Concat(p.Rows.SelectMany(r => new[] { r.Label, r.Text }))));

        // ------------------------------------------------------------------ the pages

        [Test]
        public void ThreePages_UnderTheGuideTab_InTheirOrder_EveryRowReadable()
        {
            IReadOnlyList<JournalPage> pages = PlayGuide.Pages();
            Assert.That(pages.Select(p => (p.Id, p.Title)), Is.EqualTo(new[]
            {
                (PlayGuide.BattlePageId, "戦い方"), (PlayGuide.CarryPageId, "戦闘をまたいで変わるもの"), (PlayGuide.GrowthPageId, "札の成長"),
            }));
            Assert.That(pages.Select(p => p.Tab), Is.All.EqualTo(JournalTab.Guide));
            foreach (JournalPage page in pages)
            {
                Assert.That(page.Rows, Is.Not.Empty, page.Id);
                Assert.That(page.Rows.Any(page.IsHidden), Is.False, page.Id + ": no row waits on a 開示度");
                Assert.That(page.Rows.All(r => r.Label.Length > 0 && r.Text.Length > 0), Is.True, page.Id + ": every row is a label over its text");
                Assert.That(page.DisclosureLabel, Is.Empty);
            }
            Assert.That(JournalBook.TabLabel(JournalTab.Guide), Is.EqualTo("遊び方"));
        }

        [Test]
        public void TheText_HasNoTraitWord_NoWordForALifeOrAGeneration()
        {
            // #1022 / #1039 take the trait words off the screens; the carry-over has one explorer (#1025), so no 生 / 代.
            string[] traitWords =
            {
                "特性", "素直な札", "初手", "温存", "連打", "連動", "手薄", "締め", "崩し後", "移動後", "死力", "重撃", "転換", "追撃",
            };
            string text = AllText;
            foreach (string word in traitWords) Assert.That(text, Does.Not.Contain(word), word);
            Assert.That(text, Does.Not.Contain("生"));
            Assert.That(text, Does.Not.Contain("代"));
        }

        // ------------------------------------------------------------------ 戦い方: the numbers against BattleCore

        [Test]
        public void ATurnsSteps_AreTheCores()
        {
            string turn = Row(PlayGuide.BattlePageId, "1 ターンの流れ");
            Assert.That(turn, Does.Contain("Guard が 0 に戻る"));
            Assert.That(turn, Does.Contain($"スタミナが {Constants.StaminaRecovery} 戻る"));
            Assert.That(turn, Does.Contain($"山札から {Constants.HandDraw} 枚引く"));
            Assert.That(Combat.DrawCount(), Is.EqualTo(Constants.HandDraw), "a turn with no modifier draws HandDraw");
            Assert.That(turn, Does.Contain($"スタミナが {Constants.ReserveThreshold} 以上残っていれば、Guard が {Constants.ReserveGuard} 増える"));
            Assert.That(Combat.ReserveGuard(Constants.ReserveThreshold), Is.EqualTo(Constants.ReserveGuard));
            Assert.That(Combat.ReserveGuard(Constants.ReserveThreshold - 1), Is.Zero, "below the threshold: none");
            Assert.That(turn, Does.Contain("X キー"), "the battle's X ends the turn (BattleInput)");
            Assert.That(turn.IndexOf("Guard が 0", StringComparison.Ordinal), Is.LessThan(turn.IndexOf("スタミナが", StringComparison.Ordinal)),
                "§9: Guard to 0, then the recovery, then the draw");

            Assert.That(Row(PlayGuide.BattlePageId, "札の出し方"), Does.Contain($"1〜{Constants.HandLimit}"), "a digit picks a card of the hand");
        }

        [Test]
        public void TheOmen_ShowsMoreAsTheJournalReadsTheEnemy()
        {
            string seen = Row(PlayGuide.BattlePageId, "予兆がどこまで見えるか");
            Assert.That(seen, Does.Contain($"開示度 {OmenDisclosure.Unread}〜{OmenDisclosure.Full}"));
            Assert.That(OmenDisclosure.ShowsNumbers(OmenDisclosure.Full), Is.True, "every action seen (開示度 2): the numbers");
            Assert.That(OmenDisclosure.ShowsNumbers(OmenDisclosure.Partial), Is.False, "fought once (開示度 1): no numbers yet");
            Assert.That(OmenDisclosure.Partial, Is.EqualTo(1));
        }

        // ------------------------------------------------------------------ the command battle's pages

        [Test]
        public void WithCommands_TheSamePagesTellOfTechniques_AndNotOfCards()
        {
            IReadOnlyList<JournalPage> pages = PlayGuide.Pages(commands: true);
            Assert.That(pages.Select(p => p.Id), Is.EqualTo(PlayGuide.Pages().Select(p => p.Id)), "the first fight opens on the same page");
            string text = string.Join("\n", pages.SelectMany(p => new[] { p.Title }.Concat(p.Rows.SelectMany(r => new[] { r.Label, r.Text }))));
            foreach (string word in new[] { "札", "手札", "カード", "デッキ", "観察", "代" }) Assert.That(text, Does.Not.Contain(word), word);
            Assert.That(pages.SelectMany(p => p.Rows).All(r => r.Label.Length > 0 && r.Text.Length > 0), Is.True);
        }

        [Test]
        public void TheCommandPages_Numbers_AreCommandCores()
        {
            string Text(string page, string label) => PlayGuide.Pages(commands: true).Single(p => p.Id == page).Rows.Single(r => r.Label == label).Text;
            string turn = Text(PlayGuide.BattlePageId, "1 ターンの流れ");
            Assert.That(turn, Does.Contain($"スタミナが {Constants.StaminaRecovery} 戻る。最大は {CommandCore.CommandRules.MaxStamina} で、戦いは {CommandCore.CommandRules.FirstTurnStamina} から"));
            Assert.That(turn, Does.Contain($"技はどれもスタミナを {CommandCore.CommandRules.CommandCost} 使う"));
            Assert.That(turn, Does.Contain($"{Constants.ReserveThreshold} 以上残っていれば、Guard が {Constants.ReserveGuard} 増える"));
            Assert.That(Text(PlayGuide.CarryPageId, "戦闘の初めに戻るもの"), Does.Contain($"ふだん {CommandCore.CommandRules.FirstTurnStamina} から")
                .And.Contain($"{CommandCore.CommandRules.FreshFrom} 以上なら {CommandCore.CommandRules.FirstTurnFor(CommandCore.CommandRules.FreshFrom)}、{CommandCore.CommandRules.TiredTo} 以下なら {CommandCore.CommandRules.FirstTurnFor(CommandCore.CommandRules.TiredTo)} から")
                .And.Contain($"その探索だけの増減は {CommandCore.CommandRules.RunSwing} まで").And.Contain($"いちばん多くて {CommandCore.CommandRules.GrownMaxStamina}"));
            int[] uses = { 10, 30, 70 };
            Assert.That(uses.Select(n => (CommandCore.CommandRules.RankAt(n - 1), CommandCore.CommandRules.RankAt(n))), Is.EqualTo(new[] { (0, 1), (1, 2), (2, 3) }));
            Assert.That(Text(PlayGuide.GrowthPageId, "使うほど育つ"), Does.Contain("10 回・30 回・70 回"));
            Assert.That(Text(PlayGuide.GrowthPageId, "派生技を覚える"), Does.Contain($"派生技を {CommandCore.CommandRules.UsesToLearn} 回出す"));
        }

        // ------------------------------------------------------------------ 戦闘をまたいで変わるもの

        [Test]
        public void TheMaximum_AndTheLayersTime_AreTheCores()
        {
            Assert.That(Row(PlayGuide.CarryPageId, "持ち越すもの"), Does.Contain($"スタミナの最大は、ふだん {Constants.BaseMaxStamina}"));
            Assert.That(StaminaRules.BaseMaxStamina, Is.EqualTo(Constants.BaseMaxStamina), "the exploration's maximum is the battle's");

            string days = Row(PlayGuide.CarryPageId, "探索で減るもの");
            Assert.That(days, Does.Contain($"{LayerClock.Days} 日目の夜までいられる。昼は {LayerClock.DayMoves} 回、夜は {LayerClock.NightMoves} 回動くと終わり"));
        }

        [Test]
        public void EveryMove_TakesTheTime_AndStamina_AWinGivesItBack()
        {
            const int maxHp = 50;
            LayerProfile profile = Lair.Of(1, Region.Dragon);
            ExplorationState entered = ExplorationReducer.Enter(profile, profile.Map(11UL), RunLoadout.Empty, maxHp, maxHp, 5, CalendarState.Fresh, movesTire: true, dayAndNight: true);
            int entry = entered.CurrentNodeId;
            int next = entered.ReachableUnresolved().First();
            ExplorationState stepped = ExplorationReducer.Step(entered, next, RestChoice.Train);
            Assert.That(stepped.Clock.Moves, Is.EqualTo(entered.Clock.Moves + 1));
            Assert.That(stepped.Stamina, Is.EqualTo(entered.Stamina - StaminaRules.MoveCost));
            ExplorationState back = ExplorationReducer.Step(stepped, entry);
            Assert.That((back.Clock.Moves, back.Stamina), Is.EqualTo((stepped.Clock.Moves + 1, stepped.Stamina - StaminaRules.MoveCost)), "walking back counts too");
            Assert.That(Row(PlayGuide.CarryPageId, "探索で減るもの"), Does.Contain($"1 回移動するたびに、スタミナが {StaminaRules.MoveCost} 減る。通ったノードへ戻るときも減る"));
            Assert.That(ExplorationReducer.ReportBattle(back, maxHp, 2).Stamina, Is.EqualTo(2 + StaminaRules.WinRecovery));
            Assert.That(Row(PlayGuide.CarryPageId, "回復する手段"), Does.Contain($"戦闘に勝つたびに、スタミナが {StaminaRules.WinRecovery} 戻る"));
        }

        [Test]
        public void TheWaysToRecover_AreTheCores()
        {
            string heal = Row(PlayGuide.CarryPageId, "回復する手段");
            Assert.That(heal, Does.Contain($"HP も最大の {ExplorationReducer.SleepHpPercent}% 戻り、朝になる。休むか眠ると、最大スタミナも {ExplorationReducer.RestMaxStaminaBonus} 増える"));
            ItemDef wick = ItemCatalogue.Tool("toshin_no_kakera");
            Assert.That(wick.Effect, Is.EqualTo(ItemEffect.InterludeHeal));
            const int maxHp = 50;
            LayerProfile layer = Lair.Of(1, Region.Dragon);
            ExplorationState Entered(RunLoadout loadout) =>
                ExplorationReducer.Enter(layer, layer.Map(11UL), loadout, maxHp, maxHp, 10, CalendarState.Fresh, trial: true);
            int plain = ExplorationReducer.InterludePercent(Entered(new RunLoadout(trial: true)));
            int withWick = ExplorationReducer.InterludePercent(Entered(
                new RunLoadout(new[] { new ReliefItem(wick.Id, ReliefKind.Interlude, wick.Amount) }, trial: true)));
            Assert.That(plain, Is.EqualTo(ExplorationReducer.InterludeHpPercent));
            Assert.That(heal, Does.Contain($"階層間の休憩で、HP が最大の {plain}% 戻る（{wick.Name}を持っていれば {withWick}%）"));
            int first = LayerEvents.SpringPercent(1), second = LayerEvents.SpringPercent(2), third = LayerEvents.SpringPercent(3);
            int deepest = Enumerable.Range(1, Lair.LayerCount).Max(LayerEvents.SpringPercent);
            Assert.That(heal, Does.Contain($"泉では、HP が最大の {first}〜{deepest}% 戻る（第 1 層は {first}%、第 3 層からは {third}%）。2 日目からは、1 日ごとに {new LayerClock(LayerClock.DayMoves + LayerClock.NightMoves).SpringBonus}% 多く戻る"));
            Assert.That(Enumerable.Range(3, Lair.LayerCount - 2).Select(LayerEvents.SpringPercent), Is.All.EqualTo(third), "from layer 3 on, one share");
            Assert.That(second, Is.GreaterThan(first).And.LessThan(third), "layer 2 lies between, so the text leaves it out");

            ItemDef herb = ItemCatalogue.Consumable("yakuso");
            Assert.That(herb.Effect, Is.EqualTo(ItemEffect.HealHp));
            Assert.That(heal, Does.Contain($"{herb.Name}で HP が最大の {herb.Amount}%"));
            ItemDef water = ItemCatalogue.Consumable("wasuremizu");
            Assert.That(water.Effect, Is.EqualTo(ItemEffect.RefillStamina));
            Assert.That(heal, Does.Contain($"{water.Name}でスタミナが最大まで戻る"));
        }

        // ------------------------------------------------------------------ 札の成長: the numbers against Mastery

        [Test]
        public void ThePickAfterAWin_AndTheSteps_AreTheCores()
        {
            string ticks = Row(PlayGuide.GrowthPageId, "勝ったあとの二択");
            Assert.That(ticks, Does.Contain($"出したあともスタミナが {Constants.ReserveThreshold} 以上残っている（出す前が {Constants.DesperateThreshold} 以下のときも数える）"));
            Assert.That(Mastery.Answer(OmenKind.Attack), Is.EqualTo(BattleAttribute.Guard));
            Assert.That(Mastery.Answer(OmenKind.Guard), Is.EqualTo(BattleAttribute.Skill));
            Assert.That(Mastery.Answer(OmenKind.Move), Is.EqualTo(BattleAttribute.Attack));
            Assert.That(ticks, Does.Contain("予兆が攻撃なら防御の札、防御ならスキルの札、それ以外なら攻撃の札"));
            Assert.That(Mastery.CountOf(MasteryContext.Gap | MasteryContext.Omen | MasteryContext.Trait | MasteryContext.Zone), Is.EqualTo(4),
                "four conditions, one tick each");
            Assert.That(ticks.Split('\n').Count(l => l.StartsWith("・", StringComparison.Ordinal)), Is.EqualTo(4));

            Assert.That(ticks, Does.Contain($"うまく使えた {Expedition.RaiseChoices} 種まで"));
            Assert.That(Row(PlayGuide.GrowthPageId, "訓練"), Does.Contain("選んだ 1 枚を 1 段上げられる"));

            string up = Row(PlayGuide.GrowthPageId, "段が上がると");
            Assert.That(up, Does.Contain($"{Mastery.TopRank} 段目まで上がれるのは {Constants.MasteryTopRankCards} 枚だけ"));
            Assert.That(up, Does.Contain($"ほかの札は {Mastery.TopRank - 1} 段目で止まる"));
            Assert.That(up, Does.Contain("コストが 1 下がる"));
            CardDef water = CardCatalog.WaterStance;
            MasteryProfile lighten = MasteryProfiles.Find(water.Id);
            Assert.That(lighten.Kind, Is.EqualTo(MasteryKind.Lighten));
            Assert.That(Mastery.Master(water, 1, lighten).Cost, Is.EqualTo(Math.Max(0, water.Cost - 1)), "軽さ: 1 down a step");
        }

        // ------------------------------------------------------------------ the drawer's book

        private static Expedition LifeWith(ulong seed) => new Expedition(new RunStart { Seed = seed }, intel: new NoEnemyIntel());

        [Test]
        public void TheBook_EndsOnTheGuide_WhileExploring_AndInBattle_WhereItOpens()
        {
            Expedition ex = LifeWith(4);
            JournalBook explore = JournalBookOf.BookOf(new JournalCtx { Mode = JournalCtx.Explore, Expedition = ex });
            Assert.That(explore.Pages.Where(p => p.Tab == JournalTab.Guide).Select(p => p.Id),
                Is.EqualTo(new[] { PlayGuide.BattlePageId, PlayGuide.CarryPageId, PlayGuide.GrowthPageId }));
            Assert.That(explore.Pages.Last().Id, Is.EqualTo(PlayGuide.GrowthPageId));
            Assert.That(explore.First.Tab, Is.Not.EqualTo(JournalTab.Guide), "the drawer does not open on the guide by itself");
            Assert.That(JournalBookOf.TabsOf(explore, explore.First).Select(t => (t.Label, t.Open)), Is.EqualTo(new[]
            {
                ("敵", true), ("ダンジョン", true), ("メモ", true), ("用語", true), ("遊び方", true),
            }));

            JournalBook battle = JournalBookOf.BookOf(new JournalCtx
            {
                Mode = JournalCtx.Battle, Expedition = ex, EnemyIds = new[] { "shadow_hound" }, DisclosureOf = ex.DisclosureOf,
            });
            JournalPage guide = battle.Find(PlayGuide.BattlePageId);
            Assert.That(guide.Id, Is.EqualTo(PlayGuide.BattlePageId), "the first fight opens on 戦い方");
            Assert.That(battle.Pages.Where(p => p.Tab == JournalTab.Guide).All(battle.CanOpen), Is.True);
            Assert.That(battle.First.Tab, Is.EqualTo(JournalTab.Enemy), "J in battle still opens on the enemy");

            // A book handed in that already holds the guide keeps its own pages.
            var own = new JournalPage("guide-own", JournalTab.Guide, "x", new[] { new JournalRow("a", "b") });
            JournalBook handed = JournalBookOf.BookOf(new JournalCtx { Mode = JournalCtx.Explore, Pages = new[] { own } });
            Assert.That(handed.Pages.Where(p => p.Tab == JournalTab.Guide).Select(p => p.Id), Is.EqualTo(new[] { "guide-own" }));
        }

        [Test]
        public void InBattle_TheRowLeavesOutTheShutTabs_AndHoldsFiveAtMost()
        {
            Expedition ex = LifeWith(4);
            JournalBook Battle(params string[] ids) => JournalBookOf.BookOf(new JournalCtx
            {
                Mode = JournalCtx.Battle, Expedition = ex, EnemyIds = ids, DisclosureOf = ex.DisclosureOf,
            });

            JournalBook three = Battle("shadow_hound", "polearm_warped", "miasma_priest");
            IReadOnlyList<JournalTabEntry> tabs = JournalBookOf.TabsOf(three, three.Find(PlayGuide.BattlePageId));
            Assert.That(tabs.Select(t => t.Label), Is.EqualTo(new[]
            {
                BattleCore.Enemies.ById("shadow_hound").Name, BattleCore.Enemies.ById("polearm_warped").Name, BattleCore.Enemies.ById("miasma_priest").Name,
                "用語", "遊び方",
            }), "no ダンジョン, no メモ");
            Assert.That(tabs.All(t => t.Open), Is.True);
            Assert.That(tabs.Single(t => t.On).Label, Is.EqualTo("遊び方"));
            Assert.That(tabs.Count, Is.EqualTo(JournalBookOf.MaxBattleTabs));
            Assert.That(JournalBookOf.MaxBattleTabs, Is.EqualTo(Constants.EnemiesMax + 2), "every enemy a fight may hold, 用語 and 遊び方");

            Assert.That(JournalBookOf.TabsOf(Battle("shadow_hound"), null).Count, Is.EqualTo(3));
            Assert.That(JournalBookOf.TabsOf(Battle("polearm_warped", "crossbow_hunter"), null).Count, Is.EqualTo(4));
            Assert.That(JournalBookOf.DropsShutTabs(three), Is.True);
            Assert.That(JournalBookOf.DropsShutTabs(JournalBookOf.BookOf(new JournalCtx { Mode = JournalCtx.Explore, Expedition = ex })), Is.False);
        }
    }
}
