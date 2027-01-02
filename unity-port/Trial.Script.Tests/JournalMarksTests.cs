using System;
using System.Collections.Generic;
using System.Linq;
using CommandCore;
using Exploration.Bridge;
using InheritanceCore;
using Journal;
using NUnit.Framework;
using Trial.Bridge;
using JournalPage = Journal.JournalPage;

namespace Trial.Script.Tests
{
    /// <summary>The bookmarks and the spreads of the journal's book (ui-design-base-v1 §6.4).</summary>
    public class JournalMarksTests
    {
        private static IReadOnlyList<JournalGroup> Base(CommandRecord record = null, Dictionary<string, int> known = null, string school = "shadow")
        {
            var ctx = new JournalCtx
            {
                Commands = true, School = school,
                Lineage = Inheritance.NewLineage(7UL, carryOver: true)
                    .WithCarryover(new Carryover(journal: new InheritanceCore.Journal(known ?? new Dictionary<string, int>()), commands: record ?? CommandRecord.Empty)),
            };
            return JournalMarks.Of(ctx, JournalBookOf.BookOf(ctx));
        }

        private static JournalGroup Group(IReadOnlyList<JournalGroup> groups, string name) => groups.Single(g => g.Name == name);

        private static IEnumerable<string> WordsOf(JournalSpread s) => s.Blocks.Concat((s.Ranks ?? Array.Empty<(string, IReadOnlyList<JournalBlock>)>()).SelectMany(r => r.Item2).Where(b => b != null))
            .Concat(s.Right ?? Array.Empty<JournalBlock>()).SelectMany(b => new[] { b.Name, b.Aside, b.Text, b.Strong });

        [Test]
        public void TheGroups_StandInOneOrder_AndOnlyACommandLifeHasTechniques()
        {
            Assert.That(Base().Select(g => g.Name), Is.EqualTo(new[] { "流派", "基本技", "敵", "出来事", "アイテム", "覚え書き" }));
            var cards = new JournalCtx();
            Assert.That(JournalMarks.Of(cards, JournalBookOf.BookOf(cards)).Select(g => g.Name), Is.EqualTo(new[] { "敵", "出来事", "アイテム", "覚え書き" }));
            Assert.That(Base().SelectMany(g => g.Spreads).Select(s => s.Id), Is.Unique);
        }

        [Test]
        public void AChainIsWhole_OrWantsItsLastStep_OrIsAnEmptyFrame_InThatOrder()
        {
            IReadOnlyList<JournalGroup> groups = Base(CommandRecord.Empty.WithUses(new[] { "c_whirl" }));
            JournalSpread shadow = Group(groups, "流派").Spreads.Single(s => s.Id == JournalMarks.SchoolId("shadow"));
            Assert.That(shadow.Ranks.Select(r => r.Rank), Is.EqualTo(new[] { "派生技", "奥義", "秘技", "神技" }));
            Assert.That(shadow.Ranks.Sum(r => r.Chains.Count), Is.EqualTo(LineageCatalog.Get("shadow").Chains.Count));
            Assert.That(shadow.Ranks[0].Chains[0].Name, Is.EqualTo("旋風"));
            Assert.That(shadow.Ranks[0].Chains[0].Strong, Does.EndWith(" → 旋風").And.Not.Contain("○○"));
            Assert.That(shadow.Ranks[0].Chains.Skip(1).Select(c => c.Aside), Is.All.EqualTo(JournalMarks.Incomplete));
            Assert.That(shadow.Ranks[0].Chains.Select(c => c.Strong), Does.Contain("影踏み ＋ ○○ → 影斬り"));
            Assert.That(shadow.Ranks.Skip(1).SelectMany(r => r.Chains), Is.All.Null);
            Assert.That(shadow.Blocks[0].Aside, Does.Contain(JournalMarks.ChosenSchool).And.Contain("1/9"));

            string all = string.Join("\n", groups.SelectMany(g => g.Spreads).SelectMany(WordsOf));
            foreach (ChainDef chain in ChainCatalog.All.Where(c => ChainCatalog.TierOf(c) > 1)) Assert.That(all, Does.Not.Contain(chain.Name), chain.Id);
        }

        [Test]
        public void ACommonTechniqueNotFoundYet_SaysHowItIsFound()
        {
            JournalSpread common = Group(Base(), "基本技").Spreads.Single(s => s.Id == JournalMarks.BasicId(""));
            foreach (string id in LineageCatalog.Common.Except(LineageCatalog.Start))
                Assert.That(common.Blocks.Single(b => b.Name == CommandCatalog.Get(id).Name).Strong, Is.EqualTo(JournalMarks.HowToFind(Depiction.Bridge.CommandText.ConditionOf(id))));
        }

        [Test]
        public void TheTechniquesInHand_AreNamed_TheRestOnlyCounted_AndALapsedOneSaysHowItComesBack()
        {
            LineageDef shadow = LineageCatalog.Get("shadow");
            string extra = shadow.Commands.First(id => !shadow.First.Contains(id));
            JournalSpread Of(CommandRecord record) => Group(Base(record), "基本技").Spreads.Single(s => s.Id == JournalMarks.BasicId("shadow"));

            JournalSpread fresh = Of(CommandRecord.Empty);
            Assert.That(fresh.Blocks.Where(b => b.Kind == JournalBlockKind.Entry).Select(b => b.Name), Is.EquivalentTo(shadow.First.Select(id => CommandCatalog.Get(id).Name)));
            Assert.That(WordsOf(fresh), Does.Contain(JournalMarks.Unfound(shadow.Commands.Count - shadow.First.Count)).And.None.Contains(CommandCatalog.Get(extra).Name));

            CommandRecord found = CommandRecord.Empty.WithTechnique(extra, false);
            Assert.That(WordsOf(Of(found)), Does.Contain(CommandCatalog.Get(extra).Name));
            JournalBlock lapsed = Of(found.AfterFall(0)).Blocks.Single(b => b.Name == CommandCatalog.Get(extra).Name);
            Assert.That(lapsed.Strong, Does.StartWith(JournalMarks.OutOfUse("")));
        }

        [Test]
        public void TheEnemiesMet_HaveASlipEach_UntilTheyAreTooMany_ThenOnePerLayer()
        {
            List<string> ids = EnemyPages.Ids.ToList();
            JournalGroup few = Group(Base(known: ids.Take(JournalMarks.MostSlips).ToDictionary(id => id, _ => 1)), "敵");
            Assert.That(few.Slips.Count(), Is.EqualTo(JournalMarks.MostSlips));
            Assert.That(few.Spreads.All(s => s.Under.Length == 0), Is.True);

            JournalGroup all = Group(Base(known: ids.ToDictionary(id => id, _ => 1)), "敵");
            Assert.That(all.Spreads.Count(s => s.Under.Length > 0), Is.EqualTo(ids.Count));
            Assert.That(all.Slips.Count(), Is.LessThanOrEqualTo(JournalMarks.MostSlips + 1));
            Assert.That(all.Slips.First().Name, Is.EqualTo(JournalMarks.LayerName(1)));
            List<string> links = all.Slips.SelectMany(s => s.Blocks).Where(b => b.Kind == JournalBlockKind.Link).Select(b => b.Target).ToList();
            Assert.That(links, Is.EquivalentTo(all.Spreads.Where(s => s.Under.Length > 0).Select(s => s.Id)), "every enemy is opened from its layer");

            Assert.That(Group(Base(), "敵").Spreads.Single().Blocks.Any(b => b.Text == JournalMarks.NoEnemies), Is.True);
        }

        [Test]
        public void AnEnemysMoves_TellWhatTheyLookLike_ApartFromWhatTheyDo()
        {
            JournalSpread hound = Group(Base(known: new Dictionary<string, int> { ["shadow_hound"] = 2 }), "敵").Spreads.Single();
            Assert.That(hound.Blocks[1].Text, Is.EqualTo("HP 106"));
            JournalBlock bite = hound.Blocks.Single(b => b.Name == "噛みつき");
            Assert.That(bite.Text, Is.EqualTo("首を低く伸ばし、牙で噛みつく。"));
            Assert.That(bite.Strong, Is.Not.Empty.And.Not.Contain(bite.Text));
        }

        [Test]
        public void InBattle_TheFightsEnemiesComeWithTheTechniquesAndTheItems_ButNotTheEventsAndTheMemo()
        {
            var ctx = new JournalCtx { Mode = JournalCtx.Battle, Commands = true, EnemyIds = new[] { "shadow_hound" }, HasEnemyPage = EnemyPages.Has, EnemyPage = EnemyPages.Page, DisclosureOf = _ => 0, Memo = "x" };
            IReadOnlyList<JournalGroup> groups = JournalMarks.Of(ctx, JournalBookOf.BookOf(ctx));
            Assert.That(groups.Select(g => g.Name), Is.EqualTo(new[] { "流派", "基本技", "敵", "アイテム", "覚え書き" }));
            Assert.That(Group(groups, "敵").Spreads.Single().Id, Is.EqualTo("enemy-shadow_hound"));
            Assert.That(Group(groups, "覚え書き").Spreads.First().Id, Is.Not.EqualTo("memo"));
            Assert.That(groups.SelectMany(g => g.Spreads).Any(s => s.Id == PlayGuide.BattlePageId), Is.True, "the first fight opens on it");
        }

        [Test]
        public void NoGroup_HangsMoreSlipsThanTheBookHasRoomFor_AndEveryItemIsThere()
        {
            IReadOnlyList<JournalGroup> groups = Base();
            Assert.That(groups.Max(g => g.Slips.Count()), Is.LessThanOrEqualTo(JournalMarks.MostSlips));
            Assert.That(Group(groups, "アイテム").Spreads.SelectMany(s => s.Blocks).Where(b => b.Kind == JournalBlockKind.Entry).Select(b => b.Name),
                Is.EqualTo(DungeonContent.ItemCatalogue.All.Select(i => i.Name)));
        }
    }
}
