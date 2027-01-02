// The omen's hover text (Bridge/OmenText.cs, battle-visual-v1 §4.4).
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using NUnit.Framework;

namespace Depiction.Bridge.Tests
{
    public class OmenTextTests
    {
        private static IEnumerable<EnemyActionDef> EveryAction() =>
            Enemies.All.SelectMany(e => e.Actions.Values.Concat(
                (e.Switches ?? new TreeSwitch[0]).SelectMany(s => s.Overrides ?? new EnemyActionDef[0])));

        [Test]
        public void EveryEnemyAction_HasLines()
        {
            foreach (EnemyActionDef action in EveryAction())
            {
                List<string> lines = OmenText.Lines(action, null);
                Assert.That(lines, Is.Not.Empty, action.Id);
                Assert.That(OmenText.Lines(action, null, atTurnEnd: true).Select(l => l.Replace("−", "+")), Has.None.Contains("+"), action.Id + ": a command battle's amounts have no sign");
                Assert.That(lines.Select(l => l.Replace("この敵", "")), Has.None.Contains("敵"), action.Id + ": the player is あなた here");
            }
        }

        [Test]
        public void AnAttack_SaysItsReach_ItsPowerNow_AndWhatRaisesIt()
        {
            var action = new EnemyActionDef("a", "a", BattleAttribute.Attack, 1, new Face(Power: 5, Reach: new Reach(1, 2)),
                new Trait(BattleCore.TraitCondition.GapAtLeast, TraitEffect.PowerBonus, 3, Threshold: 2));
            Assert.That(OmenText.Lines(action, new OmenPreview(8, 8, Lands: true, Rests: false)), Is.EqualTo(new[]
            {
                "間合い 1〜2 に届く攻撃。威力 8（もとは 5）",
                "間合いが 2 以上なら、威力が 3 増える",
            }));
            Assert.That(OmenText.Lines(action, new OmenPreview(5, 0, Lands: false, Rests: false)), Does.Contain(OmenText.OutOfReachLine));
        }

        [Test]
        public void TwoBlows_SayBoth()
        {
            var action = new EnemyActionDef("a", "a", BattleAttribute.Attack, 1, new Face(Power: 8, Hits: 2, Reach: Reach.Only(0)));
            Assert.That(OmenText.Lines(action, null)[0], Is.EqualTo("間合い 0 に届く攻撃。威力 16（8 を 2 回）"));
        }

        [Test]
        public void TheSeed_SaysTheBlastIsNext_ThenThatItFallsWithIt()
        {
            Assert.That(OmenText.Lines(Enemies.ForestPelter.Actions["seed_swell"], null), Is.EqualTo(new[] { "前へ 1 マス動く", OmenText.FuseLine }));
            Assert.That(OmenText.Lines(Enemies.ForestPelter.Actions["seed_burst"], null), Is.EqualTo(new[] { "間合い 0〜4 に届く攻撃。威力 14", OmenText.SelfDestructLine }));
        }

        [Test]
        public void TheBolt_SaysTheNextTurnIsForLoading()
        {
            Assert.That(OmenText.Lines(Enemies.CrossbowHunter.Actions["bolt"], null).Last(), Is.EqualTo(OmenText.ReloadLine));
            Assert.That(OmenText.Lines(Enemies.CrossbowHunter.Actions["load"], null), Is.EqualTo(new[] { "Guard を 3 得る" }));
        }

        [Test]
        public void ARest_SaysNothingComes()
        {
            Assert.That(OmenText.Lines(null, null), Is.EqualTo(new[] { OmenText.RestLine }));
        }
    }
}
