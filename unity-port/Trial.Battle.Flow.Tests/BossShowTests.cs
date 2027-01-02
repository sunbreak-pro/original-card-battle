using System.Linq;
using BattleCore;
using Depiction;
using Depiction.Bridge;
using NUnit.Framework;
using Trial.Battle.Flow.Tests.Fakes;

namespace Trial.Battle.Flow.Tests
{
    public sealed class BossShowTests
    {
        private static Rig Stag(BattleNodeKind kind = BattleNodeKind.Boss, bool practice = false, BattleSettings settings = null, BattleAuto auto = null)
        {
            var rig = new Rig(new BattleLaunch { EnemyId = BossShow.BossId, Seed = BattleLaunch.DefaultSeed, FieldCells = 8, PlayerMaxHp = 2000, EnemyHpPercent = 20 }.CreateSource(), auto, kind: kind, settings: settings);
            if (practice) rig.Ctx.Fall = new FallTold { Light = true };
            return rig;
        }

        [Test]
        public void AWinNamesTheBoss_NotWhatRoseFromIt()
        {
            Assert.That(BossShow.Beaten("vine_crown_stag_sprout"), Is.EqualTo(BossShow.BossId));
            Assert.That(BossShow.Beaten("shadow_hound"), Is.EqualTo("shadow_hound"));
        }

        [Test]
        public void TheStagOfTheBossRoom_ComesOutOfTheMist_WithItsName()
        {
            Rig rig = Stag();
            rig.Start();
            Assert.That(rig.Hud.BossOpenings, Is.EqualTo(new[] { "蔓冠の大鹿" }));
            Assert.That(rig.Player.SkipOpening(), Is.True);
            Assert.That(rig.Hud.BossHurried, Is.EqualTo(1));
            rig.Run(BossShow.OpenMs + 50f);
            Assert.That(rig.Player.SkipOpening(), Is.False, "the fight has begun");
            Assert.That(rig.Audio.Plays.Count(p => p.Name == BossShow.NameSound), Is.EqualTo(1));
        }

        [Test]
        public void PracticeAndShortEffects_HaveNoOpening()
        {
            foreach (Rig rig in new[] { Stag(practice: true), Stag(settings: new BattleSettings { ShortFx = true }), Stag(BattleNodeKind.Battle) })
            {
                rig.Start();
                Assert.That(rig.Hud.BossOpenings, Is.Empty);
            }
        }

        [TestCase("大鹿の火種を手に入れた")]
        [TestCase(null)]
        public void OnceItIsDown_TheMistGoes_BeforeTheResult(string words)
        {
            Rig rig = Stag(auto: GreedyAuto.Make());
            rig.Ctx.EmberWords = () => words;
            rig.Start();
            Assert.That(rig.RunUntil(() => rig.Hud.BossClosings.Count > 0), Is.True);
            Assert.That(rig.Hud.ResultUpAt, Is.LessThan(0));
            Assert.That(rig.Hud.BossClosings, Is.EqualTo(new[] { words }));
            Assert.That(rig.Field.AirCleared, Is.EqualTo(new[] { BossShow.ClearMs }));
            Assert.That(rig.RunUntil(() => rig.Hud.ResultUpAt >= 0), Is.True);
        }

        [Test]
        public void TheLightsStand_BeforeTheName_AndEverythingIsGoneAtTheEnd()
        {
            int buds = FigureAura.Of(BossShow.BossId).Lights.Buds.Length;
            Assert.That(BossShow.LightsDone(buds), Is.LessThanOrEqualTo(BossShow.NameFrom + 250f));
            BossOpeningLook first = BossShow.OpeningAt(0f), last = BossShow.OpeningAt(BossShow.OpenMs);
            Assert.That((first.Mist, first.Shadow, first.Name), Is.EqualTo((1f, 0f, 0f)));
            Assert.That((last.Mist, last.Shadow, last.Name, BossShow.LightAt(buds - 1, BossShow.OpenMs)), Is.EqualTo((0f, 0f, 0f, 0f)));
            BossClosingLook end = BossShow.ClosingAt(BossShow.CloseMs);
            Assert.That((end.Flame, end.FlameAt, end.Flash, end.Words), Is.EqualTo((0f, 1f, 0f, 0f)));
        }

        [Test]
        public void OnTheLastNight_OnlyTheLightsColourChanges()
        {
            AuraSpec plain = FigureAura.Of(BossShow.BossId), raging = FigureAura.Raging(BossShow.BossId);
            Assert.That(raging.Lights.Count, Is.EqualTo(plain.Lights.Count));
            Assert.That(raging.Haze, Is.SameAs(plain.Haze));
            Assert.That(raging.Lights.Color.G, Is.LessThan(plain.Lights.Color.G));
            Assert.That(FigureAura.Raging("polearm_warped"), Is.SameAs(FigureAura.Of("polearm_warped")));
        }
    }
}
