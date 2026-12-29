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
        public void ThePartsStandInOrder_AndTheFirstLineOfTheTextInTheTopTheHandShows()
        {
            const float handShows = 184f, nameLine = 28f;
            float textLine = CardArt.TextSize * CardArt.TextPitch;
            Assert.That(CardArt.NameTop + nameLine, Is.LessThanOrEqualTo(CardArt.ArtH), "the name stands on the picture");
            Assert.That(CardArt.InfoTop, Is.GreaterThanOrEqualTo(CardArt.ArtH), "the reach does not");
            Assert.That(CardArt.TextTop, Is.GreaterThanOrEqualTo(CardArt.InfoTop + CardArt.InfoH));
            Assert.That(CardArt.TextTop + textLine, Is.LessThanOrEqualTo(handShows), "a card at rest shows its damage");
        }
    }
}
