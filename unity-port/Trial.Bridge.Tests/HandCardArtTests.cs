using BattleCore;
using Depiction;
using Depiction.Bridge;
using NUnit.Framework;
using Trial.Geometry;

namespace Trial.Bridge.Tests
{
    public class HandCardArtTests
    {
        // A dealt card's own id carries its copy's number, which no picture is named after.
        [Test]
        public void EveryDealtCopy_FindsItsPicture()
        {
            CardDef[] defs = { CardCatalog.KesaCut, CardCatalog.Brace };
            foreach (CardInstance card in Cards.BuildDeck(defs, 2))
            {
                CardFace face = CoreText.Face(card, null);
                Assert.That(CardArt.PathOf(face.ArtId), Is.EqualTo(CardArt.Prefix + card.Def.Id), card.InstanceId);
            }
        }
    }
}
