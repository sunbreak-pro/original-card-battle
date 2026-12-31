using BattleCore;

namespace CommandCore.Tests
{
    public class EnemyScaleTests
    {
        private static readonly EnemyScale Double = new EnemyScale(200, 200, 300);

        [Test]
        public void EveryNumberOfAnActionGrowsAndItsTextWithIt()
        {
            var spear = Enemies.PolearmWarped;
            var scaled = Double.Apply(spear);
            var push = scaled.Actions.Values.First(a => a.Trait?.Effect == TraitEffect.PowerBonus);
            var before = spear.Actions[push.Id];
            var guard = scaled.Actions["guard_up"];
            Assert.Multiple(() =>
            {
                Assert.That(scaled.MaxHp, Is.EqualTo(spear.MaxHp * 2));
                Assert.That(push.Face.Power, Is.EqualTo(before.Face.Power * 2));
                Assert.That(push.Trait!.Amount, Is.EqualTo(before.Trait!.Amount * 2));
                Assert.That(push.Description, Does.Contain("Guard が 0 なら威力 +" + push.Trait.Amount));
                Assert.That(guard.Face.Guard, Is.EqualTo(9));
                Assert.That(guard.Description, Is.EqualTo("Guard 9"));
                Assert.That(spear.Actions["guard_up"].Face.Guard, Is.EqualTo(3), "the card battle's enemy is left alone");
            });
        }

        [Test]
        public void AStanceAndAParasiteGrowToo()
        {
            Assert.That(Double.Apply(Enemies.RustedRevenant).Actions["iron_body"].Face.Stance!.Guard, Is.EqualTo(9));
            Assert.That(Double.Apply(Enemies.VineCrownStag).Parasite!.MaxHp, Is.EqualTo(Enemies.VineCrownStag.Parasite!.MaxHp * 2));
        }

        [Test]
        public void AStageStillTurnsAtTheSameShareOfHp()
        {
            var hero = Enemies.UnreturnedHero;
            var stage = Double.Apply(hero).Switches!.Single(s => s.Id == "stage_2");
            bool At(int hp) => stage.Holds(new AdaptationView(1, hp, hero.MaxHp * 2, Array.Empty<string>(), new BattleHistory()));
            Assert.That(At(171), Is.False);
            Assert.That(At(170), Is.True);
        }

        [Test]
        public void TheMushroomHitsLessHardThanTheOthers()
        {
            int Power(string action) => EnemyScale.Normal.Apply(Enemies.MushroomFolk).Actions[action].Face.Power;
            Assert.That(new[] { Power("spore_ball"), Power("spore_shower"), Power("hop_away") }, Is.EqualTo(new[] { 16, 10, 12 }));
        }

        [Test]
        public void EnemiesOfTwoActionsTakeTheStrongScale()
        {
            foreach (var def in Enemies.All.Concat(Enemies.LineageBosses))
            {
                Assert.That(EnemyScale.For(def.Rank), Is.EqualTo(def.ActionsPerPhase == 1 ? EnemyScale.Normal : EnemyScale.Strong), def.Id);
            }
        }
    }
}
