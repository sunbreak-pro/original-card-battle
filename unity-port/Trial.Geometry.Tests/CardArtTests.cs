using NUnit.Framework;

namespace Trial.Geometry.Tests
{
    public class CardArtTests
    {
        [Test]
        public void ThePartsStandInOrder_AndTheFirstLineOfTheTextInTheTopTheHandShows()
        {
            const float handShows = 184f, nameLine = 28f;
            float textLine = CardArt.TextSize * CardArt.TextPitch;
            Assert.That(CardArt.NameTop + nameLine, Is.LessThanOrEqualTo(CardArt.ArtH), "the name stands on the top part");
            Assert.That(CardArt.InfoTop, Is.GreaterThanOrEqualTo(CardArt.ArtH), "the reach does not");
            Assert.That(CardArt.TextTop, Is.GreaterThanOrEqualTo(CardArt.InfoTop + CardArt.InfoH));
            Assert.That(CardArt.TextTop + textLine, Is.LessThanOrEqualTo(handShows), "a card at rest shows its damage");
        }
    }
}
