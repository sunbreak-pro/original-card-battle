using System.Linq;
using NUnit.Framework;

namespace Trial.Geometry.Tests
{
    public class CardArtTests
    {
        [Test]
        public void SeventeenCards_HaveAPicture_AndTheRestHaveNone()
        {
            Assert.That(CardArt.Ids.Distinct().Count(), Is.EqualTo(17));
            Assert.That(CardArt.PathOf("kesa_cut"), Is.EqualTo("CardArt/kesa_cut"));
            Assert.That(CardArt.PathOf("war_cry"), Is.Null);
            Assert.That(CardArt.PathOf(null), Is.Null);
        }

        [Test]
        public void ThePartsStandInOrder_AndTheNameAndValuesInTheTopTheHandShows()
        {
            const float handShows = 184f, nameLine = 28f, valueRow = 34f + 14f;
            Assert.That(CardArt.NameTop + nameLine, Is.LessThanOrEqualTo(CardArt.ArtH), "the name stands on the picture");
            Assert.That(CardArt.ValuesTop, Is.GreaterThan(CardArt.ArtH));
            Assert.That(CardArt.ValuesTop + valueRow, Is.LessThanOrEqualTo(handShows));
            Assert.That(CardArt.TextTop, Is.GreaterThanOrEqualTo(CardArt.ValuesTop + valueRow));
        }
    }
}
