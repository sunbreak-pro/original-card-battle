// dotnet-only: a painted picture's flash (PictureFlash, #772).
using NUnit.Framework;
using Trial.Battle;

namespace Trial.Battle.Flow.Tests
{
    public class PictureFlashTests
    {
        [Test]
        public void TheFlatColour_CoversTheBlow_AndIsGoneBeforeTheLight()
        {
            Assert.That(PictureFlash.Fill(1f), Is.EqualTo(0.9f).Within(1e-4f));
            Assert.That(PictureFlash.Fill(0.3f), Is.EqualTo(0f));
            Assert.That(PictureFlash.Bright(0.3f), Is.GreaterThan(1.4f));
        }

        [Test]
        public void WhenTheFlashIsOver_ThePaintIsAsItWas()
        {
            Assert.That(PictureFlash.Fill(0f), Is.EqualTo(0f));
            Assert.That(PictureFlash.Bright(0f), Is.EqualTo(1f));
        }
    }
}
