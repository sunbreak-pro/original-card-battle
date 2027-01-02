using System.Linq;
using BattleCore;
using Depiction.Bridge;
using DungeonCore;
using NUnit.Framework;
using Trial.Battle.Flow.Tests.Fakes;

namespace Trial.Battle.Flow.Tests
{
    public class EliteFightTests
    {
        [Test]
        public void EveryEliteCompanyOfLayerOne_IsNamedByItsEnemies()
        {
            string[] names = LayerEncounters.Of(1).Elite.Select(e => EliteFight.NameOf(e.EnemyIds)).ToArray();
            Assert.That(names, Is.Unique);
            Assert.That(names, Has.All.Contains("と"));
        }

        [Test]
        public void AnotherCompany_GoesByItsEnemiesNames() =>
            Assert.That(EliteFight.NameOf(new[] { Enemies.PolearmWarpedId, Enemies.PolearmWarpedId }), Is.EqualTo(BattleLayout.EnemyNameOf(Enemies.PolearmWarpedId)));

        [Test]
        public void TheStrongOne_HasTheMostHp()
        {
            Assert.That(EliteFight.StrongOf(new[] { 20, 45, 45 }), Is.EqualTo(1));
            Assert.That(EliteFight.StrongOf(new int[0]), Is.EqualTo(-1));
        }

        [Test]
        public void AnEliteIsAnnounced_AndACommonFightIsNot()
        {
            var rig = new Rig(Rig.Launch(Enemies.PolearmWarpedId, BattleLaunch.DefaultSeed, more: new[] { "forest_piper" }, cells: 8), kind: BattleNodeKind.Elite);
            rig.Start();
            Assert.That(rig.Hud.EliteBanners, Is.EqualTo(new[] { EliteFight.NameOf(new[] { Enemies.PolearmWarpedId, "forest_piper" }) }));
            var common = new Rig(Rig.Launch(Enemies.PolearmWarpedId, BattleLaunch.DefaultSeed));
            common.Start();
            Assert.That(common.Hud.EliteBanners, Is.Empty);
        }
    }
}
