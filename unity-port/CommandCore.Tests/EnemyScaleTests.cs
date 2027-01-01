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
        public void FarOffAnEnemyComesFasterAndStrikesFromFurther()
        {
            var imp = EnemyScale.Normal.Apply(Enemies.TwigImp);
            var near = imp.Actions.Values.Single(a => a.Face.Power > 0 && a.Face.Move > 0);
            var far = imp.Switches!.Single().Override(near.Id)!;
            bool At(int gap) => imp.Switches!.Single().Holds(new AdaptationView(1, 10, 10, Array.Empty<string>(), new BattleHistory(), gap));
            Assert.Multiple(() =>
            {
                Assert.That((near.Face.Move, near.Face.Reach), Is.EqualTo((2, new Reach(1, 3))), "near by it is the card battle's");
                Assert.That((far.Face.Move, far.Face.Reach, far.Face.Power), Is.EqualTo((4, new Reach(3, 7), near.Face.Power)));
                Assert.That(far.Description, Does.StartWith("間合い 3〜7 に届く。当ててから前へ 4"));
                Assert.That((At(4), At(5)), Is.EqualTo((false, true)));
            });
        }

        [Test]
        public void TheNumbersSetByHandInThePrototypeStand()
        {
            var hound = EnemyScale.Normal.Apply(Enemies.ShadowHound);
            var spore = EnemyScale.Normal.Apply(Enemies.MushroomFolk).Actions["spore_ball"];
            var (bite, lunge, dash, crouch) = (hound.Actions["bite"], hound.Actions["lunge_in"], hound.Actions["dash"], hound.Actions["crouch"]);
            var far = hound.Switches!.Single();
            var sprint = far.Override("lunge_in")!;
            Assert.Multiple(() =>
            {
                Assert.That((bite.Face.Power, lunge.Face.Power, sprint.Face.Power), Is.EqualTo((25, 15, 10)));
                Assert.That((lunge.Face.Move, lunge.Face.Reach), Is.EqualTo((2, new Reach(1, 3))));
                Assert.That((sprint.Face.Move, sprint.Face.Reach), Is.EqualTo((4, new Reach(2, 6))));
                Assert.That(sprint.Description, Does.StartWith("間合い 2〜6 に届く。当ててから前へ 4"));
                Assert.That((dash.Face.Move, dash.Description, far.Override("dash")!.Face.Move), Is.EqualTo((3, "前へ 3", 3)));
                Assert.That((crouch.Face.Guard, crouch.Description), Is.EqualTo((12, "Guard 12")));
                Assert.That((spore.Face.Power, spore.Face.Reach), Is.EqualTo((16, new Reach(1, 4))));
                Assert.That(spore.Description, Does.StartWith("間合い 1〜4 に届く"));
            });
        }

        [Test]
        public void TheCrossbowKeepsNothingOfTheCardBattlesIntimidateAndReserve()
        {
            var hunter = EnemyScale.Normal.Apply(Enemies.CrossbowHunter);
            var (bolt, back, load, brace) = (hunter.Actions["bolt"], hunter.Actions["backstep"], hunter.Actions["load"], hunter.Actions["brace"]);
            Assert.Multiple(() =>
            {
                Assert.That(hunter.MaxHp, Is.EqualTo(140));
                Assert.That((bolt.Face.Power, bolt.Face.Reach, bolt.Description), Is.EqualTo((30, new Reach(3, 8), "間合い 3〜8 に届く")));
                Assert.That((back.Face.Power, back.Face.Move, back.Face.Reach, back.Description), Is.EqualTo((18, -2, new Reach(1, 3), "間合い 1〜3 に届く。撃ってから後ろへ 2")));
                Assert.That((hunter.Actions["kick_off"].Face.Power, load.Face.Guard, brace.Face.Guard), Is.EqualTo((11, 8, 13)));
                Assert.That(bolt.Face.StatusList, Is.Empty);
                Assert.That(back.Trait, Is.Null);
                Assert.That(bolt.Then, Is.EqualTo("load"));
            });
        }

        [Test]
        public void WhatTheTimeOnALayerAddsIsKeptOnTopOfThem()
        {
            int Bite(EnemyDef def) => EnemyScale.Normal.Apply(def).Actions["bite"].Face.Power;
            Assert.That(Bite(Enemies.ShadowHound.Stronger(100, 5)), Is.EqualTo(Bite(Enemies.ShadowHound) + 9));
        }

        [Test]
        public void EveryFarActionPrintsItsOwnReachAndStep()
        {
            foreach (var def in Enemies.All.Concat(Enemies.LineageBosses).SelectMany(d => d.Parasite == null ? new[] { d } : new[] { d, d.Parasite }).Select(EnemyScale.Normal.Apply))
            {
                foreach (var action in def.Actions.Values.Concat((def.Switches ?? Array.Empty<TreeSwitch>()).SelectMany(s => s.Overrides ?? Array.Empty<EnemyActionDef>())))
                {
                    if (action.Face.Move > 0) Assert.That(action.Description, Does.Contain("前へ " + action.Face.Move), def.Id + " " + action.Id);
                    if (action.Description.Contains("に届く") && action.Face.Reach is { } r && !action.Description.Contains("どの間合い"))
                        Assert.That(action.Description, Does.Contain(r.Min == r.Max ? $"間合い {r.Min} に届く" : $"間合い {r.Min}〜{r.Max} に届く"), def.Id + " " + action.Id);
                }
            }
        }

        [Test]
        public void TheLineIsTenCellsWithRoomBehindThePlayer()
        {
            BattleSetup Line(int foes, int gap = Constants.StartGap) => EnemyScale.Widened(
                new BattleSetup(Enemies.ShadowHound, Array.Empty<CardInstance>(), FieldCells: 8, StartGap: gap, MoreEnemies: Enumerable.Repeat(Enemies.ShadowHound, foes - 1).ToList()));
            Assert.Multiple(() =>
            {
                Assert.That((Line(1).FieldCells, Line(1).PlayerStartCell, Line(1).EnemyStartCell), Is.EqualTo((10, 4, 8)));
                Assert.That(Line(1, gap: 0).EnemyStartCell, Is.EqualTo(5));
                Assert.That((Line(2).PlayerStartCell, Line(2).EnemyStartCells[1] + Enemies.ShadowHound.Size - 1), Is.EqualTo((3, 10)), "two of two cells leave one behind the player less");
            });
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
