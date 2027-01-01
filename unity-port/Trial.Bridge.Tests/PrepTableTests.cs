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
                Assert.That(b.Bottom, Is.LessThanOrEqualTo(PrepTable.HintY), "seat " + i);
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
                        TableBox chip = PrepTable.Chip(column, i, count);
                        Assert.That(chip.Right, Is.LessThanOrEqualTo(PrepTable.Left + PrepTable.Width), lineage.Id);
                        Assert.That(chip.Bottom, Is.LessThanOrEqualTo(PrepTable.Page.H), lineage.Id + " " + PrepTable.Columns[column] + " " + count);
                        Assert.That(chip.Overlaps(go), Is.False, lineage.Id);
                        if (column + 1 < PrepTable.Columns.Count) Assert.That(chip.Right, Is.LessThan(PrepTable.ColumnX(column + 1)), lineage.Id);
                    }
                }
            }
        }

        [Test]
        public void TheRefusals_NameTheKind()
        {
            Assert.That(PrepTable.FullToTake(CommandRole.Attack), Is.EqualTo("アタックは4つまでです。先に上の並びで外す技を押すか、この技をつかんで上に置いてください。"));
            Assert.That(PrepTable.FullToStand(CommandRole.Guard), Is.EqualTo("ガードは4つまでです。ガードの技の上に置くと入れ替わります。"));
        }
    }
}
