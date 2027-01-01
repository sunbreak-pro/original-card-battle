using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCore;
using Exploration;
using Exploration.Bridge;
using InheritanceCore;
using Journal;
using NUnit.Framework;
using Trial.Bridge;
using JournalPage = Journal.JournalPage;

namespace Trial.Script.Tests
{
    /// <summary>
    /// The texts the first-use glyph jobs read (#795): each comes from where the screens read it, so a character a
    /// screen prints from these sources is among the job's characters.
    /// </summary>
    public class GlyphSourcesTests
    {
        private static void AssertCovers(IEnumerable<string> texts, IEnumerable<string> shown, string what)
        {
            var have = new HashSet<int>(GlyphWarm.CodePoints(texts));
            foreach (string s in shown.Where(s => !string.IsNullOrEmpty(s)))
            {
                int[] missing = GlyphWarm.CodePoints(new[] { s }).Where(c => !have.Contains(c)).ToArray();
                Assert.That(missing, Is.Empty, $"{what}: 「{s}」 lacks '{new string(missing.Select(c => (char)c).ToArray())}'");
            }
        }

        // ------------------------------------------------------------------ the jobs

        [Test]
        public void TheTitle_HasItsNameMenuNotesAndKeys()
        {
            AssertCovers(GlyphSources.Title(), new[]
            {
                MetaText.GameName, MetaText.NewGame, MetaText.Continue, MetaText.Settings, MetaText.NoSave, MetaText.Unreadable,
                MetaText.TitleKeys,
            }, "title");
        }

        [Test]
        public void TheWords_HoldTheTablesConstantsListsAndTemplates()
        {
            // the numbers and the names a template is given come from the signs and the other jobs
            List<string> words = GlyphSources.Words();
            words.Add(GlyphWarm.Signs);
            AssertCovers(words, new[]
            {
                MetaText.OwnedTitle, MetaText.OwnedKeys, MetaText.JournalKeys, MetaText.RarePagesFate,
                MetaText.OwnedCount(3), MetaText.TicksLine(2, 5), MetaText.TopTaken(""),
                HeaderBand.BaseName, HeaderBand.TableTag, DepartGate.Times(4), DepartTable.ToolsHeading(1, 2),
                AppText.StaleText, JournalBook.Heading, JournalBook.CloseLabel,
            }, "scene texts");
            AssertCovers(words, JournalTerms.Terms.SelectMany(r => new[] { r.Label, r.Text }), "the terms page");
            AssertCovers(words, Enum.GetValues(typeof(NodeKind)).Cast<NodeKind>().Select(ExplorationText.KindLabel), "node kinds");
            AssertCovers(words, Enum.GetValues(typeof(Region)).Cast<Region>().Select(CalendarText.RegionName), "regions");
        }

        [Test]
        public void TheWords_TakeTheBootsExtraTables()
        {
            List<string> words = GlyphSources.Words(new[] { typeof(ExtraTable) });
            AssertCovers(words, new[] { ExtraTable.Only }, "an added table");
        }

        [Test]
        public void TheCards_HaveEveryFaceAndEveryGrownName()
        {
            List<string> cards = GlyphSources.Cards();
            foreach (BattleCore.CardDef def in BattleCore.CardCatalog.All)
            {
                Depiction.CardFace face = Depiction.Bridge.CoreText.FaceOf(def);
                AssertCovers(cards, new[] { face.Name, face.TypeLabel, face.Description, face.ValueText, face.ConditionText, face.HoverLine }
                    .Concat(face.TextLines ?? new List<string>()), def.Id);
            }
            AssertCovers(cards, BattleCore.MasteryProfiles.All.SelectMany(p => p.RankNames ?? Array.Empty<string>()), "grown names");
        }

        [Test]
        public void TheEnemies_HaveEveryNameAndEveryPageRow()
        {
            List<string> enemies = GlyphSources.Enemies();
            AssertCovers(enemies, BattleCore.Enemies.All.Select(d => d.Name), "names");
            Assert.That(EnemyPages.Ids, Is.Not.Empty);
            foreach (string id in EnemyPages.Ids)
            {
                JournalPage page = EnemyPages.Page(id, JournalPage.MaxDisclosure);
                AssertCovers(enemies, new[] { page.Title }.Concat(page.Rows.SelectMany(r => new[] { r.Label, r.Text })), id);
            }
        }

        [Test]
        public void TheItems_AndTheLayers_HaveTheirNames()
        {
            AssertCovers(GlyphSources.Items(), DungeonContent.ItemCatalogue.All.SelectMany(i => new[] { i.Name, i.Note }), "items");
            AssertCovers(GlyphSources.Dungeon(), Lair.Profiles.Select(p => p.Name), "layers");
        }

        [Test]
        public void TheLineage_HasTheHallsViewAndTheBasesRecord()
        {
            Assert.That(GlyphSources.Lineage(null), Is.Empty);
            Lineage lineage = Inheritance.NewLineage(7UL);
            HallView view = Inheritance.HallView(lineage);
            AssertCovers(GlyphSources.Lineage(lineage),
                new[] { view.NextHeirHeading, view.PastLivesHeading, view.Empty }
                    .Concat(DepartGate.LayersOf(lineage).Select(l => l.Text)),
                "lineage");
        }

        [Test]
        public void TheLineage_HasTheEndingOfTheLastLife()
        {
            Lineage lineage = Inheritance.NewLineage(7UL);
            LifeStart s = Inheritance.StartLife(lineage, 1UL);
            lineage = Inheritance.RecordDeath(s.Lineage, s.Life, new LifePlace(4, 3, null, RunPhase.Fallen),
                new[] { new CardEntry("tsuki", 2) },
                InheritanceCore.Journal.WithPageCount(0, new[] { new KeyValuePair<string, int>("sabiyari", 1) }, ""));
            EndingView view = Inheritance.EndingView(lineage);
            AssertCovers(GlyphSources.Lineage(lineage), new[] { view.HeirLine, view.NextLine }.Concat(view.Lines), "ending");
        }

        [Test]
        public void TheMap_HasItsViewModel()
        {
            Assert.That(GlyphSources.Explore(null), Is.Empty);
            var ex = new Expedition(new RunStart { Seed = 4 }, intel: new NoEnemyIntel());
            ExplorationScreen screen = ex.Session.Screen();
            AssertCovers(GlyphSources.Explore(screen),
                new[] { screen.LayerTitle, screen.DaysLabel, screen.HpLabel, screen.StaminaLabel }
                    .Concat(screen.Nodes.SelectMany(n => new[] { n.Glyph, n.KindLabel, n.Note, n.Title })),
                "map");
        }

        [Test]
        public void TheJournal_HasEveryPageOfTheBookTheMapOpens()
        {
            Assert.That(GlyphSources.Journal(null, null), Is.Empty);
            var ex = new Expedition(new RunStart { Seed = 4 }, intel: new NoEnemyIntel(),
                journal: new Dictionary<string, int> { ["polearm_warped"] = 1, ["shadow_hound"] = 2 });
            JournalBook book = JournalBookOf.BookOf(new JournalCtx
            {
                Mode = JournalCtx.Explore, Expedition = ex, HasEnemyPage = EnemyPages.Has, EnemyPage = EnemyPages.Page,
            });
            List<string> texts = GlyphSources.Journal(ex, null);
            foreach (JournalPage page in book.Pages)
                AssertCovers(texts, new[] { page.Title }.Concat(page.Rows.SelectMany(r => new[] { r.Label, r.Text })), page.Id);
            AssertCovers(texts, new[] { JournalMarks.EventsName, JournalMarks.ItemsName, JournalMarks.MemoTitle }, "bookmarks");
        }

        // ------------------------------------------------------------------ the walk and the tables

        private sealed class Node
        {
            public string Word = "根";
            public Node Next;
            public List<object> Items { get; } = new List<object>();
            public Dictionary<string, string> Map = new Dictionary<string, string> { ["key"] = "値" };
            public int Number = 3;
            public Func<string> Hidden = () => "関数";
        }

        private sealed record Rec(string Name, IReadOnlyList<string> More);

        [Test]
        public void TheWalk_ReadsFieldsPropertiesListsAndDictionaryValues_AndSurvivesACycle()
        {
            var root = new Node();
            root.Next = new Node { Word = "枝" };
            root.Next.Next = root;
            root.Items.Add(new Rec("記録", new[] { "葉" }));
            root.Items.Add(42);
            List<string> texts = GlyphSources.Walk(root);
            Assert.That(texts, Is.SupersetOf(new[] { "根", "枝", "記録", "葉", "値" }));
            Assert.That(texts, Does.Not.Contain("関数").And.Not.Contain("key"));
        }

        [Test]
        public void TheWalk_StopsAtItsDepth()
        {
            var root = new Node { Word = "一" };
            root.Next = new Node { Word = "二" };
            root.Next.Next = new Node { Word = "三" };
            Assert.That(GlyphSources.Walk(root, 2), Is.SupersetOf(new[] { "一", "二" }).And.Not.Contain("三"));
        }

        private static class ExtraTable
        {
            public const string Only = "追加の表";
        }

        public static class SampleTable
        {
            public const string Constant = "定数";
            public static readonly IReadOnlyList<string> List = new[] { "一覧" };
            public static string Property => "属性";
            public static string Count(int n) => n + " 枚";
            public static string Flag(bool on) => on ? "入" : "切";
            public static string Sky(Weather w) => w == Weather.Rain ? "雨" : "雪";
            public static string Refuses(string id) => id.Length == 0 ? throw new ArgumentException("no id") : "拒";
            public static string NotStandable(Exception e) => "例外";
            public static int NotAString(int n) => n;

            public enum Weather { Rain, Snow }
        }

        [Test]
        public void TheTables_GiveConstantsListsPropertiesAndMethodsCalledWithStandIns()
        {
            List<string> texts = GlyphSources.Tables(new[] { typeof(SampleTable) });
            AssertCovers(texts, new[] { "定数", "一覧", "属性", "枚", "入", "切" }, "sample");
            Assert.That(texts, Does.Not.Contain("例外"), "a method taking what cannot be stood in is not called");
            Assert.That(texts, Does.Not.Contain("拒"), "a method that refuses its stand-ins gives nothing");
        }

        [Test]
        public void TheTables_CallAnEnumMethodWithEveryValue()
        {
            List<string> texts = GlyphSources.Tables(new[] { typeof(SampleTable) });
            Assert.That(texts, Does.Contain("雨").And.Contain("雪"));
        }
    }
}
