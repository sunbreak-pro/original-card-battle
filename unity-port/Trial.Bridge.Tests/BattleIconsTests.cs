using System;
using System.Linq;
using BattleCore;
using Depiction.Bridge;
using NUnit.Framework;
using Trial.Geometry;

namespace Trial.Bridge.Tests
{
    public class BattleIconsTests
    {
        [Test]
        public void EveryOmenIcon_HasAPicture()
        {
            foreach (string icon in new[] { "sword", "shield", "star", "flag", "rest", "seal", "back", "forward" })
                Assert.That(BattleIcons.IdOf(icon), Is.Not.Null, icon);
            Assert.That(BattleIcons.IdOf("back"), Is.EqualTo(BattleIcons.IdOf("forward")), "the one pair of boots");
            Assert.That(BattleIcons.Mirrored("back"), Is.True);
            Assert.That(BattleIcons.Mirrored("forward"), Is.False);
            Assert.That(BattleIcons.IdOf("heart"), Is.Null);
            Assert.That(BattleIcons.IdOf(null), Is.Null);
        }

        [Test]
        public void EveryBossWordOfTheCore_HasAPicture()
        {
            foreach (StatusKind kind in Enum.GetValues(typeof(StatusKind)))
            {
                bool boss = StatusChipText.KindOf(kind) == Depiction.ChipKind.Boss;
                Assert.That(BattleIcons.BossWordId(kind.ToLabel()) != null, Is.EqualTo(boss), kind.ToString());
            }
        }

        [Test]
        public void TheIds_AreOnceEach_AndNameTheirFiles()
        {
            Assert.That(BattleIcons.Ids.Count, Is.EqualTo(36));
            Assert.That(BattleIcons.Ids.Distinct().Count(), Is.EqualTo(36));
            Assert.That(BattleIcons.PathOf("bleed"), Is.EqualTo("BattleIcon/bleed"));
            Assert.That(BattleIcons.PathOf("bleed", miss: true), Is.EqualTo("BattleIcon/bleed-grey"));
        }

        [Test]
        public void EveryWordOnlyTheCommandBattlePutsOnABody_HasAPicture()
        {
            foreach (string word in new[] { Depiction.Bridge.CommandChips.Focus, Depiction.Bridge.CommandChips.Stalled, Depiction.Bridge.CommandChips.Rest, Depiction.Bridge.CommandChips.Cracks, Depiction.Bridge.CommandChips.Drops,
                         Depiction.Bridge.CommandChips.Blunted, Depiction.Bridge.CommandChips.Sewn })
                Assert.That(BattleIcons.Ids, Has.Member(BattleIcons.CommandWordId(word) ?? BattleIcons.BossWordId(word)), word);
        }

        [Test]
        public void EveryStanceOfA流派_HasThe流派sOwnMark()
        {
            foreach (CommandCore.LineageDef l in CommandCore.LineageCatalog.All)
                Assert.That(BattleIcons.MarkOfStance(Depiction.Bridge.CommandText.StanceName(l.Stance)), Is.EqualTo(Trial.Bridge.PrepTable.MarkOf(l.Id)), l.Id);
            Assert.That(BattleIcons.MarkOfStance("剣気"), Is.Null);
        }
    }
}
