// What the red seal on the journal counts (Koudai-san, 2027-01-02), and the page that took over the map's panel.
using System.Collections.Generic;
using System.Linq;
using DungeonCore;
using Exploration;
using NUnit.Framework;

namespace Trial.Script.Tests
{
    public sealed class JournalNewsTests
    {
        private static JournalBlock Note(string name, string text = "", string aside = "") => new JournalBlock { Kind = JournalBlockKind.Entry, Name = name, Text = text, Aside = aside };

        private static JournalSpread Page(string id, params JournalBlock[] blocks) => new JournalSpread { Id = id, Name = id, Blocks = blocks };

        private static IReadOnlyList<JournalGroup> Book(params JournalSpread[] pages) => new[] { new JournalGroup { Name = "x", Spreads = pages } };

        [Test]
        public void TheFirstLookIsRead_ThenEachNewOrChangedNoteCountsOne()
        {
            var news = new JournalNews();
            Assert.That(news.Of(Book(Page("a", Note("one"), Note("two", "old")))), Is.Empty);
            var later = Book(Page("a", Note("one"), Note("two", "new"), Note("three")), Page("b", Note("x"), Note("y")));
            IReadOnlyDictionary<string, int> found = news.Of(later);
            Assert.That(found["a"], Is.EqualTo(2));
            Assert.That(found["b"], Is.EqualTo(1), "a page never seen counts one, however much is on it");
            news.Read(later);
            Assert.That(news.Of(later), Is.Empty);
        }

        [Test]
        public void ProseAndTheCountBesideANoteAreNoNews()
        {
            var news = new JournalNews();
            news.Of(Book(Page("a", Note("one", aside: "あと 3 回"))));
            Assert.That(news.Of(Book(Page("a", Note("one", aside: "あと 2 回"), new JournalBlock { Kind = JournalBlockKind.Text, Text = "まだ 5 つ" }))), Is.Empty);
        }

        [Test]
        public void APageLeftOutOfAFightsBookStaysUnread()
        {
            var news = new JournalNews();
            news.Of(Book(Page("enemy", Note("one")), Page("event", Note("one"))));
            news.Read(Book(Page("enemy", Note("one"))));
            Assert.That(news.Of(Book(Page("enemy", Note("one")), Page("event", Note("one"), Note("two")))).Keys, Is.EqualTo(new[] { "event" }));
            news.Forget();
            Assert.That(news.Of(Book(Page("event", Note("three")))), Is.Empty);
        }

        [Test]
        public void TheRoad_TellsTheWalkNewestFirst_AndTheSignsOnTheRight()
        {
            var s = new ExplorationSession(new RunStart { Seed = 6, Trial = true, MapFor = (profile, layerSeed) => WildMap.Of(profile, layerSeed) });
            s.StartEntryBattle();
            s.Act(ScreenAction.WinBattle);
            ExplorationScreen screen = s.Screen();
            JournalSpread road = JournalMarks.Road(screen);
            Assert.That(screen.Walk, Is.Not.Empty);
            Assert.That(road.Blocks[0].Name, Is.EqualTo("ここまでの道"));
            Assert.That(road.Blocks.Count(b => b.Kind == JournalBlockKind.Entry), Is.EqualTo(screen.Walk.Count));
            Assert.That(road.Blocks[road.Blocks.Count - 1].Name, Does.StartWith("1　"));
            Assert.That(road.Right[0].Name, Is.EqualTo("この先の様子"));
            Assert.That(road.Right.Skip(1).Select(b => b.Name), Is.EqualTo(screen.Signs.Select(x => x.Text)));
            Assert.That(JournalMarks.Road(null), Is.Null);
        }
    }
}
