// The pack (Koudai-san, 2027-01-02): the three frames beside its button, and the page that lists everything carried.
using System.Linq;
using Depiction.Bridge;
using DungeonContent;
using DungeonCore;
using Exploration;
using InheritanceCore;
using NUnit.Framework;

namespace Trial.Bridge.Tests
{
    public sealed class PackContentsTests
    {
        private static ExplorationSession Carrying(params string[] ids)
        {
            var s = new ExplorationSession(new RunStart
            {
                Seed = 6, Trial = true,
                Loadout = new RunLoadout(tools: new[] { TrialItems.Tool(ItemCatalogue.Tools[0].Id) }, consumables: ids.Select(TrialItems.Consumable).ToArray()),
                MapFor = (profile, layerSeed) => WildMap.Of(profile, layerSeed),
            });
            s.StartEntryBattle();
            return s;
        }

        [Test]
        public void TheThreeFramesAlwaysStand_AndAnEmptyOneSaysSo()
        {
            var slots = PackContents.SlotsOf(Carrying("yakuso").Screen(), true);
            Assert.That(slots.Select(s => s.Id), Is.EqualTo(new[] { "yakuso", "", "" }));
            Assert.That(slots[1].Name, Is.EqualTo(PackContents.EmptySlot));
            Assert.That(slots[1].Usable, Is.False);
            Assert.That(PackContents.SlotsOf(null, true).Select(s => s.Id), Is.All.Empty);
        }

        [Test]
        public void AFrameTakesAPressOnlyWhereTheMapDoes()
        {
            ExplorationSession s = Carrying("shirube_no_ishi");
            s.Act(ScreenAction.WinBattle);
            if (s.HasPendingFound) s.Act(ScreenAction.LeaveFound);
            Assert.That(s.MapIsLive, Is.True);
            PackSlot onMap = PackContents.SlotsOf(s.Screen(), true)[0], elsewhere = PackContents.SlotsOf(s.Screen(), false)[0];
            Assert.That(onMap.Usable, Is.True);
            Assert.That(onMap.Lines, Has.Member(PackContents.PressHint(0)));
            Assert.That(elsewhere.Usable, Is.False);
            Assert.That(elsewhere.Lines, Has.No.Member(PackContents.PressHint(0)));
            Assert.That(onMap.Same(elsewhere), Is.False);
            Assert.That(onMap.Same(PackContents.SlotsOf(s.Screen(), true)[0]), Is.True);
        }

        [Test]
        public void ThePageListsToolsAndWhatOpensThingsLater()
        {
            var sections = PackContents.Of(new PackSource
            {
                Screen = Carrying("yakuso", "haidama").Screen(), Record = new CommandRecord(shards: 4), Embers = new[] { "ancient_deer" }, Pages = 2,
            });
            Assert.That(sections.Select(s => s.Name), Is.EqualTo(new[] { "すぐに使う品", "道具", "集めた物" }));
            Assert.That(sections[0].Entries.Select(e => e.Id), Is.EqualTo(new[] { "yakuso", "haidama" }));
            Assert.That(sections[1].Entries.Select(e => e.Id), Is.EqualTo(new[] { ItemCatalogue.Tools[0].Id }));
            Assert.That(sections[2].Entries.Select(e => e.Name), Is.EqualTo(new[] { "石板のかけら", BossProofs.EmberNameOf("ancient_deer"), "希少な頁" }));
            Assert.That(sections[2].Entries.Select(e => e.Count), Is.EqualTo(new[] { "× 4", "", "× 2" }));
            Assert.That(sections.SelectMany(s => s.Entries).Select(e => e.Text), Is.All.Not.Empty);
        }

        [Test]
        public void WithNothingCarried_EverySheetSaysSo()
        {
            foreach (PackSection s in PackContents.Of(new PackSource()))
            {
                Assert.That(s.Entries, Is.Empty, s.Name);
                Assert.That(s.Empty, Is.Not.Empty, s.Name);
            }
        }

        [Test]
        public void InAFight_ThePageListsWhatIsLeftInIt()
        {
            var fight = new[] { new ItemSlot { Id = "haidama", Name = "灰玉", Line = "敵の目をくらます。" } };
            PackSection hand = PackContents.Of(new PackSource { Screen = Carrying("yakuso", "haidama").Screen(), Fight = fight })[0];
            Assert.That(hand.Entries.Select(e => e.Id), Is.EqualTo(new[] { "haidama" }));
        }
    }
}
