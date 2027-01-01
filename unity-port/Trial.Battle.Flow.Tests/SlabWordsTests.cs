using NUnit.Framework;

namespace Trial.Battle.Tests
{
    public class SlabWordsTests
    {
        private static SlabWords.Words At(int seat) => new SlabWords.Words("t" + seat, null, CommandLayout.Seat(seat));

        private static StagePoint On(int seat)
        {
            StageBox b = CommandLayout.Seat(seat);
            return new StagePoint(b.X + b.W / 2f, b.Y + b.H / 2f);
        }

        [Test]
        public void TheSlab_StandsOverTheBoard_OrOverTheUpperRowForALowerButton()
        {
            foreach (int seat in new[] { 0, 1, 4, 5, 8, 9 })
                Assert.That(CommandLayout.Slab(CommandLayout.Seat(seat), false).Foot, Is.EqualTo(CommandLayout.SlabFoot).And.LessThan(CommandLayout.BoardTop), seat.ToString());
            foreach (int seat in new[] { 2, 3, 6, 7, 10, 11 })
                Assert.That(CommandLayout.Slab(CommandLayout.Seat(seat), false).Foot, Is.EqualTo(CommandLayout.Seat(seat).Y - 13f), seat.ToString());
            Assert.That(CommandLayout.Low(CommandLayout.Found(1)[0]), Is.True);
            Assert.That(CommandLayout.Slab(new StageBox(CommandLayout.ItemX, CommandLayout.ItemY, 72f, 72f), true).Foot, Is.EqualTo(CommandLayout.SlabFoot));
        }

        [Test]
        public void TheSlab_StaysOnTheScreen_ClearOfTheButtonThatFires_AndPointsAtItsButton()
        {
            for (int seat = 0; seat < 12; seat++)
                foreach (bool armed in new[] { false, true })
                {
                    StageBox b = CommandLayout.Seat(seat);
                    (float x, _, float nose) = CommandLayout.Slab(b, armed);
                    Assert.That(x, Is.GreaterThanOrEqualTo(16f));
                    Assert.That(x + CommandLayout.SlabW, Is.LessThanOrEqualTo(armed ? CommandLayout.Fire.X - 16f : L.W - 16f));
                    Assert.That(x + nose, Is.InRange(b.X, b.X + b.W));
                }
        }

        [Test]
        public void TheWords_StayAMomentBetweenTwoButtons()
        {
            var words = new SlabWords();
            words.Hover(At(0), 0f, false);
            Assert.That(words.Shown.Id, Is.EqualTo("t0"));
            words.Hover(null, 100f, false);
            words.Due(200f);
            Assert.That(words.Shown.Id, Is.EqualTo("t0"));
            words.Hover(At(1), 210f, false);
            words.Due(300f);
            Assert.That(words.Shown.Id, Is.EqualTo("t1"));
            words.Hover(null, 400f, false);
            words.Due(560f);
            Assert.That(words.Shown, Is.Null);
        }

        [Test]
        public void AnUpperTechniqueChosenLast_KeepsItsWords_AndAHoverGoesBeforeIt()
        {
            var words = new SlabWords();
            words.Move(On(0), 0f, true);
            words.Choose(At(0), 0f, true);
            words.Move(On(6), 10f, true);
            Assert.That(words.Shown.Id, Is.EqualTo("t0"));
            words.Hover(At(1), 20f, false);
            Assert.That(words.Shown.Id, Is.EqualTo("t1"));
            words.Hover(null, 30f, false);
            Assert.That(words.Shown.Id, Is.EqualTo("t0"));
        }

        [Test]
        public void ALowerTechniqueOnTheLine_SpeaksOnlyWhenTheLineRestsOnIt_AndGoesAsThePointerLeaves()
        {
            var words = new SlabWords();
            words.Move(On(0), 0f, true);
            words.Choose(At(0), 0f, true);
            words.Move(On(6), 10f, true);
            words.Choose(At(6), 10f, true);
            Assert.That(words.Shown, Is.Null);
            words.Due(200f);
            Assert.That(words.Shown, Is.Null);
            words.Due(260f);
            Assert.That(words.Shown.Id, Is.EqualTo("t6"));
            words.Move(On(1), 300f, true);
            Assert.That(words.Shown, Is.Null);
        }
    }
}
