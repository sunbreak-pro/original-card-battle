using NUnit.Framework;

namespace Trial.Battle.Flow.Tests
{
    public class ChainShotTests
    {
        private static float At(float blowMs, float ms)
        {
            var shot = new ChainShot();
            shot.Start(blowMs);
            for (float t = 0f; t < ms; t += 10f) shot.Step(10f);
            return shot.Zoom;
        }

        [Test]
        public void ALongWindUp_IsSeenFromNear_AndFromTheUsualDistanceAsTheBladeLands()
        {
            Assert.That(At(900f, 220f), Is.EqualTo(ChainShot.Near).Within(1e-4));
            Assert.That(At(900f, 750f), Is.EqualTo(ChainShot.Near).Within(1e-4));
            Assert.That(At(900f, 900f), Is.EqualTo(1f).Within(1e-4));
        }

        [Test]
        public void AShortWindUp_LandsNear_AndDrawsBackAfterTheBlow()
        {
            Assert.That(At(240f, 240f), Is.EqualTo(ChainShot.Near).Within(1e-4));
            Assert.That(At(240f, 380f), Is.EqualTo(1f).Within(1e-4));
        }

        [Test]
        public void Stopped_TheBattleIsSeenAsBefore()
        {
            var shot = new ChainShot();
            shot.Start(300f);
            shot.Step(150f);
            shot.Stop();
            Assert.That((shot.Zoom, shot.Shift, shot.Amount), Is.EqualTo((1f, 0f, 0f)));
        }

        [Test]
        public void AtTheNearest_AFiguresNumberStandsWhereTheFigureIsSeen()
        {
            var shot = new ChainShot();
            var at = new StagePoint(1400f, 500f);
            Assert.That((shot.Seen(at).X, shot.Seen(at).Y), Is.EqualTo((at.X, at.Y)));
            shot.Start(600f);
            shot.Step(300f);
            Assert.That(shot.Seen(at).X, Is.EqualTo(ChainShot.CentreX + (at.X - ChainShot.CentreX) * ChainShot.Near).Within(0.01f));
        }
    }
}
