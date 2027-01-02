using System.Collections.Generic;
using System.Linq;
using BattleCore;
using CommandCore;
using NUnit.Framework;

namespace Depiction.Bridge.Tests
{
    public class ListOrderTests
    {
        private static IReadOnlyList<ListEntry> Shadow()
        {
            var prep = new TechniquePrep("shadow");
            return new[] { CommandRole.Guard, CommandRole.Skill, CommandRole.Attack }.SelectMany(r => prep.InHand(r).Select(t => ListOrder.Of(t, r.ToString()))).ToList();
        }

        private static string[] Names(IEnumerable<ListSection> sections) => sections.SelectMany(s => s.Entries).Select(e => e.Name).ToArray();

        [Test]
        public void EveryNameShown_HasAReading_ThatStandsInARow()
        {
            IEnumerable<string> techniques = CommandCatalog.Basic.Select(c => c.Id).Concat(ChainCatalog.All.Select(c => c.Id)).Concat(CommandCatalog.Learned.Select(c => c.Id));
            Assert.That(techniques.Where(id => ListOrder.RowOf(Readings.OfTechnique(id)) == ""), Is.Empty);
            Assert.That(Enemies.All.Concat(Enemies.LineageBosses).Select(e => e.Id).Where(id => ListOrder.RowOf(Readings.OfEnemy(id)) == ""), Is.Empty);
        }

        [Test]
        public void EachOrder_KeepsEveryEntry_UnderItsHeadings()
        {
            IReadOnlyList<ListEntry> all = Shadow();
            foreach (ListOrderKind kind in new[] { ListOrderKind.Filed, ListOrderKind.Kana, ListOrderKind.Number })
                Assert.That(Names(ListOrder.Arrange(all, kind)), Is.EquivalentTo(all.Select(e => e.Name)), kind.ToString());
            Assert.That(ListOrder.Arrange(all, ListOrderKind.Filed).Select(s => s.Name), Is.EqualTo(new[] { "Guard", "Skill", "Attack" }));
            Assert.That(ListOrder.Arrange(all, ListOrderKind.Number).Select(s => s.Name), Is.EqualTo(new[] { ListOrder.Damage, ListOrder.Guard, ListOrder.Others }));
            foreach (ListSection section in ListOrder.Arrange(all, ListOrderKind.Number)) Assert.That(section.Entries.Select(e => e.Number), Is.Ordered.Descending, section.Name);
        }

        [Test]
        public void ByReading_VoicedAndSmallLettersStandWithThePlainOnes()
        {
            string[] readings = { "がけ", "かげ", "きゃく", "きやき", "くさ", "は", "ぱ" };
            ListEntry[] entries = readings.Reverse().Select(r => new ListEntry { Name = r, Reading = r }).ToArray();
            Assert.That(Names(ListOrder.Arrange(entries, ListOrderKind.Kana)), Is.EqualTo(new[] { "かげ", "がけ", "きやき", "きゃく", "くさ", "は", "ぱ" }));
            Assert.That(ListOrder.Arrange(entries, ListOrderKind.Kana).Select(s => s.Name), Is.EqualTo(new[] { "か行", "は行" }));
        }

        [TestCase("横薙ぎ", "横薙ぎ")]
        [TestCase("ヨコナギ", "横薙ぎ")]
        [TestCase("のきう", "退き受け")]
        [TestCase("ない技", "")]
        public void ASearch_TakesTheNameOrEitherReading(string search, string found) =>
            Assert.That(string.Join(",", Names(ListOrder.Arrange(Shadow(), ListOrderKind.Kana, search))), Is.EqualTo(found));

        [Test]
        public void ASearch_TurnsToTheWords_OnlyWhenNoNameMatches()
        {
            var foes = new[] { ListOrder.OfEnemy("shadow_hound", "瘴牙の走竜", 106, "第1層", new[] { "噛みつき" }), ListOrder.OfEnemy("twig_imp", "枝の小鬼", 40, "第1層", new[] { "小枝突き" }) };
            Assert.That(Names(ListOrder.Arrange(foes, ListOrderKind.Filed, "枝")), Is.EqualTo(new[] { "枝の小鬼" }));
            Assert.That(Names(ListOrder.Arrange(foes, ListOrderKind.Filed, "噛み")), Is.EqualTo(new[] { "瘴牙の走竜" }));
            Assert.That(Names(ListOrder.Arrange(foes, ListOrderKind.Number)), Is.EqualTo(new[] { "瘴牙の走竜", "枝の小鬼" }));
            Assert.That(Names(ListOrder.Arrange(foes, ListOrderKind.Kana)), Is.EqualTo(new[] { "枝の小鬼", "瘴牙の走竜" }));
        }
    }
}
