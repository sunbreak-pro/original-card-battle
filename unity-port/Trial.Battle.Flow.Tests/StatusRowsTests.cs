// The rows of a unit's numbers (Battle/Flow/StatusRows.cs, #1081).
using BattleCore;
using Depiction;
using NUnit.Framework;

namespace Trial.Battle.Flow.Tests
{
    public class StatusRowsTests
    {
        [Test]
        public void TheRowsTakeRoomOnlyWhileTheyHoldSomething()
        {
            Assert.That(StatusRows.Height(0, false), Is.EqualTo(26f), "HP, with or without Guard on its bar");
            Assert.That(StatusRows.Height(1, false), Is.EqualTo(60f));
            Assert.That(StatusRows.Height(0, true), Is.EqualTo(52f), "an enemy's name under it");
            Assert.That(StatusRows.Height(1, true), Is.EqualTo(86f));
        }

        [Test]
        public void TheIcons_StayOnOneRow_OverTheThrowLine()
        {
            float Row(int n) => n * StatusRows.ChipH + (n - 1) * StatusRows.ChipGap;
            Assert.That(Row(StatusRows.EnemyChips), Is.LessThanOrEqualTo(StatusPanelLayout.EnemyWidth));
            Assert.That(Row(StatusRows.PlayerChips), Is.LessThanOrEqualTo(StatusPanelLayout.PlayerWidth));
            Assert.That(L.PanelTop + StatusRows.Height(1, true), Is.LessThan(L.Throw.Y));
        }

        [Test]
        public void TheGuard_StandsWithinTheRow_AndClearOfTheBarsRightEnd()
        {
            Assert.That(StatusRows.GuardIcon, Is.LessThanOrEqualTo(StatusRows.RowH));
            // Two digits of the 20 px number are 24 px.
            float badge = StatusRows.GuardInset + StatusRows.GuardIcon + 3f + 24f;
            Assert.That(badge, Is.LessThan(StatusRows.BarW(StatusPanelLayout.EnemyWidth, 180) / 2f));
        }

        [Test]
        public void TheBar_EndsShortOfTheRowsRightEdge([Values(48, 180)] int hpMax)
        {
            float w = StatusPanelLayout.EnemyWidth;
            Assert.That(StatusRows.BarLeft(hpMax) + StatusRows.BarW(w, hpMax), Is.EqualTo(w - StatusRows.EndGap));
        }

        [Test]
        public void OnTheNarrowestLine_TheBarStillShows([Values(48, 180)] int hpMax)
        {
            Assert.That(StatusRows.BarW(StatusPanelLayout.EnemyPanelWidth(8, 1), hpMax), Is.GreaterThanOrEqualTo(40f));
        }

        [Test]
        public void TheCommandBattlesRows_SayHowMuch_AndEndOverTheBoard()
        {
            Assert.That(CommandRows.Hp(50, 0), Is.EqualTo("50"));
            Assert.That(CommandRows.Hp(50, 12), Is.EqualTo("50 → 38"));
            Assert.That(CommandRows.Hp(5, 12), Is.EqualTo("5 → 0"));
            Assert.That(CommandRows.Count(2), Is.EqualTo("2"));
            Assert.That(CommandRows.CountInk(Depiction.ChipKind.OnSelf, "剣気"), Is.Not.EqualTo(CommandRows.CountInk(Depiction.ChipKind.OnFoe, "刃こぼれ")));
            Assert.That(CommandRows.MorningMist, Is.EqualTo(StatusKind.MorningMist.ToLabel()));
            Assert.That(CommandRows.Count(0), Is.Empty);
            Assert.That(CommandRows.Top + CommandRows.RowTop + 2f * CommandRows.RowH, Is.LessThan(CommandLayout.BoardTop));
        }
    }
}
