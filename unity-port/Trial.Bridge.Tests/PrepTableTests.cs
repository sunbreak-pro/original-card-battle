using System.Collections.Generic;
using System.Linq;
using CommandCore;
using Depiction;
using Depiction.Bridge;
using NUnit.Framework;
using Trial.Bridge;

namespace Trial.Bridge.Tests
{
    /// <summary>The preparation page's fixed places: the board's twelve places stand on the board and apart, and nothing runs off the screen.</summary>
    [TestFixture]
    public class PrepTableTests
    {
        [Test]
        public void TheSeats_StandOnTheBoardAndApart()
        {
            var seats = new List<TableBox>();
            for (int i = 0; i < CommandSeats.Count; i++)
            {
                TableBox b = PrepTable.Seat(i);
                Assert.That(b.X, Is.GreaterThanOrEqualTo(0f), "seat " + i);
                Assert.That(b.Right, Is.LessThanOrEqualTo(PrepTable.BoardW), "seat " + i);
                Assert.That(b.Y, Is.GreaterThanOrEqualTo(PrepTable.BoardHeadY + PrepTable.BoardHeadH), "seat " + i);
                Assert.That(b.Bottom, Is.LessThanOrEqualTo(PrepTable.BoardH), "seat " + i);
                foreach (TableBox other in seats) Assert.That(b.Overlaps(other), Is.False, "seat " + i);
                seats.Add(b);
            }
        }

        [Test]
        public void ThePage_IsOnTheScreenAtOnce_WithEveryTechniqueInHand()
        {
            Assert.That(PrepTable.BoardX + PrepTable.BoardW, Is.LessThanOrEqualTo(1920f));
            Assert.That(PrepTable.BoardY + PrepTable.BoardH, Is.LessThanOrEqualTo(PrepTable.ListY));
            TableBox go = new TableBox(PrepTable.Next.X, PrepTable.Next.Y - PrepTable.Top, PrepTable.Next.W, PrepTable.Next.H);
            foreach (LineageDef lineage in LineageCatalog.All)
            {
                var prep = new TechniquePrep(lineage.Id, found: CommandCatalog.Basic.Concat(CommandCatalog.Learned).Select(c => c.Id));
                for (int column = 0; column < PrepTable.Columns.Count; column++)
                {
                    int count = prep.InHand(PrepTable.Columns[column]).Count;
                    Assert.That(count, Is.GreaterThan(0));
                    for (int i = 0; i < count; i++)
                    {
                        TableBox chip = PrepTable.Row(column, i, count);
                        Assert.That(chip.Overlaps(PrepTable.Panel), Is.False, lineage.Id);
                        Assert.That(chip.Bottom, Is.LessThanOrEqualTo(PrepTable.Page.H), lineage.Id + " " + PrepTable.Columns[column] + " " + count);
                        Assert.That(chip.Overlaps(go), Is.False, lineage.Id);
                        if (column + 1 < PrepTable.Columns.Count) Assert.That(chip.Right, Is.LessThan(PrepTable.ColumnX(column + 1)), lineage.Id);
                    }
                }
            }
        }

        [Test]
        public void ThePanel_StandsOverTheButtonThatMovesOn()
        {
            Assert.That(PrepTable.Panel.X, Is.GreaterThan(PrepTable.ColumnX(2) + PrepTable.ColumnW(2)));
            Assert.That(PrepTable.Panel.Bottom, Is.LessThan(PrepTable.Next.Y - PrepTable.Top));
        }

        [Test]
        public void ThePanel_ShowsOnlyTheScrollsTheJournalHas()
        {
            ChainDef chain = ChainCatalog.Get(LineageCatalog.Get("shadow").Chains[0]);
            string first = chain.Parts[0], last = CommandText.NameOf(chain.Parts.Last());
            Assert.That(new TechniquePrep("shadow", chains: new string[0]).ScrollsFrom(first), Is.Empty);
            string lacking = new TechniquePrep("shadow", chains: new[] { chain.Id }).ScrollsFrom(first).Single();
            Assert.That((lacking.Contains("○○"), lacking.Contains(last)), Is.EqualTo((true, false)), "the missing step is not told");
            var prep = new TechniquePrep("shadow", known: new[] { chain.Id }, chains: new[] { chain.Id });
            Assert.That(prep.ScrollsFrom(first).Single(), Is.EqualTo(CommandText.ScrollOf(chain.Id, true)));
            Assert.That(PrepTable.Facts(prep.Mine(first), prep.ScrollsFrom(first)).Last().Word, Is.EqualTo("伝書"));
        }

        [Test]
        public void TheOrder_IsKeptWithTheSettings()
        {
            var kept = new TrialSettings();
            kept.Apply(new TrialSettings { Order = ListOrderKind.Number }.ToJson());
            Assert.That(kept.Order, Is.EqualTo(ListOrderKind.Number));
        }

        [Test]
        public void TheRefusals_NameTheKind()
        {
            Assert.That(PrepTable.FullToTake(CommandRole.Attack), Is.EqualTo("アタックは4つまでです。先に上の並びで外す技を押すか、この技をつかんで上に置いてください。"));
            Assert.That(PrepTable.FullToStand(CommandRole.Guard), Is.EqualTo("ガードは4つまでです。ガードの技の上に置くと入れ替わります。"));
        }
    }
}
