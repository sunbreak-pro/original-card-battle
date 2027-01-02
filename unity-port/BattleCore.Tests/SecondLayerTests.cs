using System.Linq;
using NUnit.Framework;

namespace BattleCore.Tests
{
    /// <summary>roster §18: the enemies of layer 2, which wait for their art outside <see cref="Enemies.All"/>.</summary>
    public class SecondLayerTests
    {
        [Test]
        public void TheyAreFoundById_AndStayOutOfTheGamesList()
        {
            Assert.That(Enemies.SecondLayer.Select(e => e.Id), Is.EqualTo(new[]
            {
                "rust_blade_wraith", "censer_smoke", "jar_lurker", "stone_palm", "prayer_flame", "shade_child", "rite_keeper",
            }));
            Assert.That(Enemies.All.Intersect(Enemies.SecondLayer), Is.Empty);
            foreach (var each in Enemies.SecondLayer) Assert.That(Enemies.ById(each.Id), Is.SameAs(each));
        }

        [Test]
        public void TheGhosts_ActOnePhaseLate_AndTheSmokeAndTheStoneDoNot()
        {
            Assert.That(Enemies.SecondLayer.Where(e => e.DelaysOmen).Select(e => e.Id), Is.EqualTo(new[] { "rust_blade_wraith", "prayer_flame", "shade_child", "rite_keeper" }));
        }

        [TestCase("jar_lurker", "jar_hide", "jar_bite")]
        [TestCase("stone_palm", "palm_raise", "palm_slam")]
        [TestCase("stone_palm", "palm_slam", "palm_flick")]
        public void WhatComesNext_IsShownByWhatCameBefore(string enemy, string action, string next)
        {
            Assert.That(Enemies.ById(enemy).Actions[action].Then, Is.EqualTo(next));
        }

        [Test]
        public void TheKeepersTwoLights_LeaveNoGapBetweenThem_AndNoneThatBothReach()
        {
            var near = Enemies.RiteKeeper.Actions["light_near"].Face.Reach!;
            var far = Enemies.RiteKeeper.Actions["light_far"].Face.Reach!;
            Assert.That(far.Min, Is.EqualTo(near.Max + 1));
        }
    }
}
