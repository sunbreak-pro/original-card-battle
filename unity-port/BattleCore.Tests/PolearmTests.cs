using System.Linq;
using NUnit.Framework;
using BattleCore;

namespace BattleCore.Tests
{
    /// <summary>
    /// 錆槍の竜兵 (enemy_roster_v4.md §2.1, polearm_warped) as data: the numbers match the roster table,
    /// the tree has three branches (§6.1) that fall through when stamina runs short, and the omen is
    /// one step. The reaches and the gap thresholds are the roster's v4.3 values.
    /// </summary>
    public class PolearmTests
    {
        private static readonly EnemyDef Polearm = Enemies.PolearmWarped;

        // ---- The roster row ----

        [Test]
        public void Header_MatchesTheRoster()
        {
            Assert.Multiple(() =>
            {
                Assert.That(Polearm.Id, Is.EqualTo("polearm_warped"));
                Assert.That(Polearm.Name, Is.EqualTo("錆槍の竜兵"), "#179: the roster name since #128");
                Assert.That(Polearm.MaxHp, Is.EqualTo(66));
                Assert.That(Polearm.MaxStamina, Is.EqualTo(10));
                Assert.That(Polearm.Recovery, Is.EqualTo(2));
                Assert.That(Polearm.Size, Is.EqualTo(1));
            });
        }

        [TestCase("sweep", "払い斬り", 2, 13, 0, 0, 0, "1〜3", "攻撃・1〜3")]
        [TestCase("shove", "柄尻の押し込み", 2, 8, 0, 1, 0, "0〜1", "攻撃・0〜1")]
        [TestCase("reach_thrust", "穂先の斬り下ろし", 1, 6, 0, 0, 0, "0〜2", "攻撃・0〜2")]
        [TestCase("lunge_thrust", "踏み込み斬り下ろし", 2, 9, 0, 0, 1, "2〜4", "攻撃・2〜4")]
        [TestCase("guard_up", "柄で受ける", 1, 0, 3, 0, 0, "", "防御")]
        [TestCase("step_forward", "踏み込み", 1, 0, 2, 0, 1, "", "移動")]
        public void Actions_MatchTheRosterTable(
            string id, string name, int column, int power, int guard, int push, int move, string reach, string omen)
        {
            var action = Polearm.Actions[id];
            var label = EnemyAi.LabelOf(action);
            Assert.Multiple(() =>
            {
                Assert.That(action.Name, Is.EqualTo(name));
                Assert.That(action.Column, Is.EqualTo(column));
                Assert.That(action.Cost, Is.EqualTo(column));
                Assert.That(action.Face.Power, Is.EqualTo(power));
                Assert.That(action.Face.Guard, Is.EqualTo(guard));
                Assert.That(action.Face.Push, Is.EqualTo(push));
                Assert.That(action.Face.Move, Is.EqualTo(move));
                Assert.That(label.Reach == null ? "" : label.Reach.ToText(), Is.EqualTo(reach));
                Assert.That(label.ToText(), Is.EqualTo(omen));
            });
        }

        [Test]
        public void ThereAreExactlySixActions_AndNoneCarriesAStatus()
        {
            Assert.That(Polearm.Actions.Keys, Is.EquivalentTo(new[] { "sweep", "shove", "reach_thrust", "lunge_thrust", "guard_up", "step_forward" }));
            Assert.That(Polearm.Actions.Values.All(a => a.Face.StatusList.Count == 0), Is.True);
        }

        [Test]
        public void Attributes_MatchTheRosterTable()
        {
            Assert.Multiple(() =>
            {
                Assert.That(Polearm.Actions["sweep"].Attributes, Is.EqualTo(BattleAttribute.Attack));
                Assert.That(Polearm.Actions["shove"].Attributes,
                    Is.EqualTo(BattleAttribute.Attack));
                Assert.That(Polearm.Actions["reach_thrust"].Attributes, Is.EqualTo(BattleAttribute.Attack));
                Assert.That(Polearm.Actions["guard_up"].Attributes, Is.EqualTo(BattleAttribute.Guard));
                Assert.That(Polearm.Actions["step_forward"].Attributes, Is.EqualTo(BattleAttribute.Guard));
            });
        }

        [Test]
        public void Traits_MatchTheRosterTable()
        {
            var shove = Polearm.Actions["shove"].Trait!;

            Assert.Multiple(() =>
            {
                Assert.That(Polearm.Actions["sweep"].Trait, Is.Null);
                Assert.That(shove, Is.EqualTo(new Trait(TraitCondition.Unguarded, TraitEffect.PowerBonus, 3)));
                // roster v4.15 (#396, #446): 柄で受ける's 温存 is gone; it is chosen only at stamina 1.
                Assert.That(Polearm.Actions["guard_up"].Trait, Is.Null);
                Assert.That(Polearm.Actions["reach_thrust"].Trait, Is.Null);
                Assert.That(Polearm.Actions["step_forward"].Trait, Is.Null);
            });
        }

        [Test]
        public void TheSelfActions_ReadNoReach()
        {
            Assert.That(Polearm.Actions["guard_up"].Targets, Is.EqualTo(TargetKind.Self));
            Assert.That(Polearm.Actions["step_forward"].Targets, Is.EqualTo(TargetKind.Self));
            Assert.That(EnemyAi.IsOpponentDirected(
                Polearm.Actions["step_forward"].Attributes, Polearm.Actions["step_forward"].Face, TargetKind.Self), Is.False);
        }

        [Test]
        public void TheCatalogue_FindsThePolearmById_AndRefusesAnUnknownId()
        {
            Assert.That(Enemies.ById("polearm_warped"), Is.SameAs(Polearm));
            Assert.That(Enemies.All[0], Is.SameAs(Polearm), "the roster order starts with §2.1");
            Assert.That(() => Enemies.ById("nobody"), Throws.InstanceOf<System.Collections.Generic.KeyNotFoundException>());
        }

        // ---- The three branches ----

        [Test]
        public void Branches_AreTheRosterOrder()
        {
            Assert.That(Polearm.BranchAtGapZero, Is.EqualTo(new[] { "shove", "guard_up", "reach_thrust" }));
            Assert.That(Polearm.BranchAtGapOneToTwo, Is.EqualTo(new[] { "sweep", "reach_thrust", "guard_up" }));
            Assert.That(Polearm.BranchAtGapThreePlus, Is.EqualTo(new[] { "lunge_thrust", "step_forward", "guard_up" }));
        }

        [TestCase(0, "shove")]
        [TestCase(1, "sweep")]
        [TestCase(2, "sweep")]
        [TestCase(3, "lunge_thrust")]
        [TestCase(5, "lunge_thrust")]
        public void TheBranch_FollowsTheGapBand(int gap, string first)
        {
            Assert.That(EnemyAi.ChooseAction(Polearm, gap, stamina: 10)!.Id, Is.EqualTo(first));
        }

        // ---- Falling through when stamina runs short ----

        [Test]
        public void Adjacent_WithOneStamina_FallsToTheGuard()
        {
            // shove costs 2, so the gap-0 branch falls to its second entry.
            var action = EnemyAi.ChooseAction(Polearm, 0, stamina: 1);
            Assert.That(action!.Id, Is.EqualTo("guard_up"));
        }

        [Test]
        public void AtGapTwo_WithOneStamina_FallsToTheThrust()
        {
            var action = EnemyAi.ChooseAction(Polearm, 2, stamina: 1);
            Assert.That(action!.Id, Is.EqualTo("reach_thrust"));
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(4)]
        public void WithNoStamina_NothingFits_AndTheOmenIsARest(int gap)
        {
            Assert.That(EnemyAi.ChooseAction(Polearm, gap, stamina: 0), Is.Null);

            var omen = EnemyAi.DecideOmen(Polearm, gap, stamina: 0);
            Assert.That(omen.ActionId, Is.EqualTo(EnemyAi.RestActionId));
            Assert.That(omen.Label.ToText(), Is.EqualTo("休み"));
        }

        [Test]
        public void ExactlyTwoStamina_StillPaysForTheColumnTwoAction()
        {
            Assert.That(EnemyAi.ChooseAction(Polearm, 2, stamina: 2)!.Id, Is.EqualTo("sweep"));
        }

        // ---- The one-step omen ----

        [Test]
        public void TheOmen_IsTheNextActionsLabel()
        {
            Assert.Multiple(() =>
            {
                Assert.That(EnemyAi.DecideOmen(Polearm, 2, 10),
                    Is.EqualTo(new Omen("sweep", new OmenLabel(OmenKind.Attack, new Reach(1, 3)))));
                Assert.That(EnemyAi.DecideOmen(Polearm, 0, 10),
                    Is.EqualTo(new Omen("shove", new OmenLabel(OmenKind.Attack, Reach.Default))));
                Assert.That(EnemyAi.DecideOmen(Polearm, 2, 1).Label.ToText(), Is.EqualTo("攻撃・0〜2"));
                Assert.That(EnemyAi.DecideOmen(Polearm, 0, 1).Label.ToText(), Is.EqualTo("防御"));
                Assert.That(EnemyAi.DecideOmen(Polearm, 3, 1).Label.ToText(), Is.EqualTo("移動"));
            });
        }

        [Test]
        public void TheAimedCells_AreCountedFromTheEnemysNearEdge()
        {
            // The polearm on cell 5: the sweep (1〜3) aims at cells 1 to 3, the shove (0〜1) at 3 and 4.
            var enemy = Fixtures.Combatant(hp: 60, cell: 5);
            Assert.That(EnemyAi.TargetCells(EnemyAi.LabelOf(Polearm.Actions["sweep"]), enemy), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(EnemyAi.TargetCells(EnemyAi.LabelOf(Polearm.Actions["shove"]), enemy), Is.EqualTo(new[] { 3, 4 }));
            Assert.That(EnemyAi.TargetCells(EnemyAi.LabelOf(Polearm.Actions["guard_up"]), enemy), Is.Empty);
            // On cell 3 the sweep's far cells would be 0 and −1: off the line, so only cell 1 remains.
            Assert.That(EnemyAi.TargetCells(EnemyAi.LabelOf(Polearm.Actions["sweep"]), enemy with { Cell = 3 }), Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void TheOmenIsACommitment_AnUnpayableOmenBecomesARest_NotACheaperAction()
        {
            var omen = EnemyAi.DecideOmen(Polearm, 2, 10);

            Assert.That(EnemyAi.ActionToExecute(Polearm, omen, stamina: 2)!.Id, Is.EqualTo("sweep"));
            // Drained below the cost in between: the sweep is not swapped for the 1-cost thrust.
            Assert.That(EnemyAi.ActionToExecute(Polearm, omen, stamina: 1), Is.Null);
        }

        [Test]
        public void TheOmenIsACommitment_ItDoesNotFollowThePlayerAcrossTheLine()
        {
            // Declared at gap 2; the player then steps in to 0. The sweep still comes — and whiffs
            // there (§6), which the turn loop tests cover.
            var omen = EnemyAi.DecideOmen(Polearm, 2, 10);
            Assert.That(EnemyAi.ActionToExecute(Polearm, omen, 10)!.Id, Is.EqualTo("sweep"));
        }

        [Test]
        public void ANegativeGap_IsRefused()
        {
            Assert.That(() => EnemyAi.BranchFor(Polearm, -1), Throws.InstanceOf<System.ArgumentOutOfRangeException>());
        }

        // ---- The push and pull this enemy exists to teach (roster §2.1) ----

        [Test]
        public void StayingAtGapTwo_EatsTheSweep_EveryTurn()
        {
            for (int turn = 0; turn < 3; turn++)
            {
                var action = EnemyAi.ChooseAction(Polearm, 2, stamina: 10)!;
                Assert.That(action.Id, Is.EqualTo("sweep"));
                Assert.That(RawPower(action, gap: 2, guard: 0, staminaBefore: 10), Is.EqualTo(13));
            }
        }

        [Test]
        public void OneCellEitherWay_FromGapTwo_IsStillInsideTheSweep()
        {
            Reach reach = Polearm.Actions["sweep"].Face.Reach!;
            Assert.That(new[] { 0, 1, 2, 3, 4 }.Where(reach.Contains), Is.EqualTo(new[] { 1, 2, 3 }), "only stepping adjacent, or two cells off, dodges it");
        }

        [Test]
        public void SteppingAdjacent_GetsShovedBackOne_AndTheNextOmenIsTheSweep()
        {
            var shove = EnemyAi.ChooseAction(Polearm, 0, stamina: 10)!;
            Assert.That(shove.Id, Is.EqualTo("shove"));
            Assert.That(RawPower(shove, gap: 0, guard: 0, staminaBefore: 10), Is.EqualTo(11), "8 + 3 against Guard 0");
            Assert.That(shove.Face.Push, Is.EqualTo(1));

            // After a one-cell push the gap is 1, and the next omen is the sweep.
            var next = EnemyAi.DecideOmen(Polearm, 1, stamina: 10);
            Assert.That(next.ActionId, Is.EqualTo("sweep"));
            Assert.That(next.Label.ToText(), Is.EqualTo("攻撃・1〜3"));
        }

        [Test]
        public void TheShove_IsEightAgainstAGuard_ButStillPushes()
        {
            var shove = Polearm.Actions["shove"];

            int raw = RawPower(shove, gap: 0, guard: 4, staminaBefore: 10);
            var (damage, guardAfter, _) = Combat.ApplyGuard(raw, 4);

            Assert.Multiple(() =>
            {
                Assert.That(raw, Is.EqualTo(8));
                Assert.That(damage, Is.EqualTo(4));
                Assert.That(guardAfter, Is.EqualTo(0));
                Assert.That(shove.Face.Push, Is.EqualTo(1), "Guard soaks the damage, not the push (§2.4)");
            });
        }

        [Test]
        public void GuardUp_LeavesNoRecoveryBonus_HoweverMuchIsLeft()
        {
            // roster v4.15 (#396): the 温存 (残 4 以上で次の回復 +1) never held — 柄で受ける is chosen only
            // when a fatigued recovery brings back 1, and paying it leaves 0 — so it was taken off.
            var guardUp = Polearm.Actions["guard_up"];
            var rich = Traits.Evaluate(guardUp.Trait, new TraitContext(StaminaAfterUse: 10 - guardUp.Cost));

            Assert.Multiple(() =>
            {
                Assert.That(rich.Triggered, Is.False);
                Assert.That(rich.NextTurnRecoveryBonus, Is.EqualTo(0));
                Assert.That(guardUp.Description, Is.EqualTo("Guard 3"));
            });
        }

        [Test]
        public void Slow_ShortensTheShove_ToNothing()
        {
            // §5 (v4.3): 鈍足 on the polearm takes one cell off the push it lands (§21.3).
            var slowed = StatusSet.Of((StatusKind.Slow, 2));
            Assert.That(Combat.CellsAfterSlow(Polearm.Actions["shove"].Face.Push, slowed), Is.EqualTo(0));
            Assert.That(Combat.CellsAfterSlow(Polearm.Actions["step_forward"].Face.Move, slowed), Is.EqualTo(0));
        }

        /// <summary>Trait first, then the attack face (§2.2) — the same two calls the turn loop makes.</summary>
        private static int RawPower(EnemyActionDef action, int gap, int guard, int staminaBefore)
        {
            var outcome = Traits.Evaluate(action.Trait, new TraitContext(
                Gap: gap,
                OpponentGuard: guard,
                StaminaAfterUse: staminaBefore - action.Cost));
            return Combat.ComputeRawPower(action.Face.Power, outcome.PowerBonus);
        }
    }
}
