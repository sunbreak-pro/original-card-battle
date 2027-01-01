using System.Collections.Generic;
using Depiction;
using NUnit.Framework;
using Trial.Bridge;

namespace Trial.Bridge.Tests
{
    /// <summary>The preparation page's fixed places: the board's twelve places stand on the board and apart, clear of its heading and its hint.</summary>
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
        public void TheBoard_LeavesRoomForTheListUnderIt()
        {
            Assert.That(PrepTable.BoardX + PrepTable.BoardW, Is.LessThanOrEqualTo(1920f));
            Assert.That(PrepTable.BoardH, Is.LessThan(PrepTable.Page.H / 2f));
        }

        [Test]
        public void TheRefusals_NameTheKind()
        {
            Assert.That(PrepTable.FullToTake(CommandRole.Attack), Is.EqualTo("アタックは4つまでです。先に上の並びで外す技を押すか、この技をつかんで上に置いてください。"));
            Assert.That(PrepTable.FullToStand(CommandRole.Guard), Is.EqualTo("ガードは4つまでです。ガードの技の上に置くと入れ替わります。"));
        }
    }
}
