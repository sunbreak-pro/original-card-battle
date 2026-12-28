using System.Linq;
using NUnit.Framework;
using BattleCore;

namespace BattleCore.Tests
{
    /// <summary>
    /// The ten prototype cards (#71) against card_document/swordsman_cards_v4.md v4.5 (v4.13 for the traits): every
    /// number is the canon's, the deck passes §8, and the selection covers what the slice needs to show. #76 躱し斬り
    /// holds the seat of #51 盾打ち, which v4.11 dropped (#898).
    /// </summary>
    public class PrototypeDeckTests
    {
        // ---- The canon rows ----

        //        id                name            column power guard
        [TestCase("side_sweep",         "横薙ぎ",         3,     23,   0)]
        [TestCase("kesa_cut",       "袈裟斬り",     2,     15,   0)]
        [TestCase("reach_thrust",   "伸び突き",     2,     15,   0)]
        [TestCase("body_check",     "体当たり",     1,     5,    0)]
        [TestCase("brace",          "呼吸を整える", 2,     0,    9)]
        [TestCase("evade_cut",      "躱し斬り",     2,     10,   6)]
        [TestCase("feint",          "牽制",         2,     10,   0)]
        [TestCase("boar_rush",      "猪突猛進",     3,     11,   0)]
        [TestCase("step_in_guard",  "足捌き・前",   3,     0,    12)]
        [TestCase("step_out_guard", "足捌き・後",   3,     0,    12)]
        public void Numbers_MatchTheCanon(string id, string name, int column, int power, int guard)
        {
            var card = CardCatalog.ById(id);
            Assert.Multiple(() =>
            {
                Assert.That(card.Name, Is.EqualTo(name));
                Assert.That(card.Column, Is.EqualTo(column));
                Assert.That(card.Cost, Is.EqualTo(column));
                Assert.That(card.Face.Power, Is.EqualTo(power));
                Assert.That(card.Face.Guard, Is.EqualTo(guard));
            });
        }

        [Test]
        public void Attributes_MatchTheCanon()
        {
            const BattleAttribute A = BattleAttribute.Attack;
            const BattleAttribute G = BattleAttribute.Guard;
            const BattleAttribute Sk = BattleAttribute.Skill;

            Assert.Multiple(() =>
            {
                Assert.That(CardCatalog.SideSweep.Attributes, Is.EqualTo(A));
                Assert.That(CardCatalog.KesaCut.Attributes, Is.EqualTo(A));
                Assert.That(CardCatalog.ReachThrust.Attributes, Is.EqualTo(A));
                Assert.That(CardCatalog.BodyCheck.Attributes, Is.EqualTo(A | Sk));
                Assert.That(CardCatalog.Brace.Attributes, Is.EqualTo(G));
                Assert.That(CardCatalog.EvadeCut.Attributes, Is.EqualTo(A | G));
                Assert.That(CardCatalog.Feint.Attributes, Is.EqualTo(A));
                Assert.That(AttributeRule.HasMovement(CardCatalog.Feint.Face), Is.True, "movement is an effect, not an attribute (v4.4)");
                Assert.That(CardCatalog.BoarRush.Attributes, Is.EqualTo(A));
                Assert.That(CardCatalog.StepInGuard.Attributes, Is.EqualTo(G));
                Assert.That(CardCatalog.StepOutGuard.Attributes, Is.EqualTo(G));
            });
        }

        [Test]
        public void Traits_MatchTheCanon()
        {
            Assert.Multiple(() =>
            {
                Assert.That(CardCatalog.SideSweep.Trait, Is.Null, "素直");
                Assert.That(CardCatalog.StepInGuard.Trait, Is.Null, "素直");
                Assert.That(CardCatalog.StepOutGuard.Trait, Is.Null, "素直");

                // The starter cards carry none since #1038 (swordsman_cards_v4 §2.1).
                Assert.That(CardCatalog.KesaCut.Trait, Is.Null, "a starter card");
                Assert.That(CardCatalog.Brace.Trait, Is.Null, "a starter card");

                // v4.3 (#160, settled on the card canon; #179 brought the three slice cards in line). v4.13 (#999)
                // turned the reach thrust's to 連動(Sk), and 躱し斬り's is §3's 予兆(攻撃): 転換.
                Assert.That(CardCatalog.ReachThrust.Trait, Is.EqualTo(
                    new Trait(TraitCondition.Combo, TraitEffect.PowerBonus, 5, Attribute: BattleAttribute.Skill)));
                Assert.That(CardCatalog.BoarRush.Trait, Is.EqualTo(
                    new Trait(TraitCondition.GapAtLeast, TraitEffect.PowerBonus, 6, Threshold: 2)));
                Assert.That(CardCatalog.EvadeCut.Trait, Is.EqualTo(
                    new Trait(TraitCondition.OmenIs, TraitEffect.Convert, 0, Omen: OmenKind.Attack)));
                Assert.That(CardCatalog.BodyCheck.Trait, Is.EqualTo(
                    new Trait(TraitCondition.GapAtMost, TraitEffect.HeavyBlow, 0, Threshold: 0)));
                Assert.That(CardCatalog.Feint.Trait, Is.EqualTo(
                    new Trait(TraitCondition.Reserve, TraitEffect.GuardBonus, 3, Threshold: 4)));
            });
        }

        [Test]
        public void BodyCheck_AppliesTwoStacksOfSlow()
        {
            Assert.That(CardCatalog.BodyCheck.Face.StatusList, Is.EqualTo(new[] { new StatusGrant(StatusKind.Slow, 2) }));
        }

        [Test]
        public void MoveFaces_PointWhereTheCanonSays()
        {
            // 遠間へ → 後ろへ 1, 近間へ → 前へ 1; the boar rush closes two (§21.4's provisional value).
            Assert.Multiple(() =>
            {
                Assert.That(CardCatalog.Feint.Face.Move, Is.EqualTo(-1));
                Assert.That(CardCatalog.StepOutGuard.Face.Move, Is.EqualTo(-1));
                Assert.That(CardCatalog.BoarRush.Face.Move, Is.EqualTo(2));
                Assert.That(CardCatalog.StepInGuard.Face.Move, Is.EqualTo(1));
            });
        }

        [Test]
        public void Reaches_AreTheCanonOnes_AndNoneExceedsTheCommonBand()
        {
            // §7.2: the common N is 0〜3; §2.4: the default reach is 0〜1. v4.5 (#352) widened the
            // sweep to 0〜2 and the boar rush to 1〜3.
            Assert.Multiple(() =>
            {
                Assert.That(CardCatalog.SideSweep.Face.ReachOrDefault, Is.EqualTo(new Reach(0, 2)));
                Assert.That(CardCatalog.KesaCut.Face.ReachOrDefault, Is.EqualTo(Reach.Default));
                Assert.That(CardCatalog.Feint.Face.ReachOrDefault, Is.EqualTo(Reach.Default));
                Assert.That(CardCatalog.ReachThrust.Face.ReachOrDefault, Is.EqualTo(new Reach(1, 2)));
                Assert.That(CardCatalog.BoarRush.Face.ReachOrDefault, Is.EqualTo(new Reach(1, 3)));
                // #179: the body check reaches 0〜1, so its 間合い 0 trait holds only when adjacent.
                Assert.That(CardCatalog.BodyCheck.Face.ReachOrDefault, Is.EqualTo(Reach.Default));
                Assert.That(CardCatalog.EvadeCut.Face.ReachOrDefault, Is.EqualTo(Reach.Default));
                foreach (var card in PrototypeDeck.Kinds) Assert.That(card.Face.ReachOrDefault.Max, Is.LessThanOrEqualTo(3), card.Id);
            });
        }

        [Test]
        public void TheNumbers_SitOnTheBandTable_AndTheRulers()
        {
            // swordsman_cards_v4 §1.4 (v4.5): an attack face reads the band table by column and reach
            // width; 素直 adds 2. Guard faces read the §3.1 rulers, single or dual. The width-3 row of
            // the band table is the v4.4 attack row that §5 keeps as 集中's base (Columns.SingleAttackPower,
            // #364, #451), not §3.1's attack row, which is the width-2 row. A card that drifts off them is a typo.
            Assert.Multiple(() =>
            {
                Assert.That(CardCatalog.SideSweep.Face.Power, Is.EqualTo(Columns.Value(Columns.SingleAttackPower, 3) + 2), "width 3 is 集中's base row");
                Assert.That(CardCatalog.SideSweep.Face.Power, Is.EqualTo(Bands.Single(3, 3) + 2));
                Assert.That(CardCatalog.KesaCut.Face.Power, Is.EqualTo(Bands.Single(2, 2)));
                Assert.That(CardCatalog.ReachThrust.Face.Power, Is.EqualTo(Bands.Single(2, 2)));
                Assert.That(CardCatalog.Brace.Face.Guard, Is.EqualTo(Columns.Value(Columns.SingleGuard, 2)));
                Assert.That(CardCatalog.BodyCheck.Face.Power, Is.EqualTo(Bands.Dual(2, 1)));
                Assert.That(CardCatalog.Feint.Face.Power, Is.EqualTo(Bands.Dual(2, 2)));
                Assert.That(CardCatalog.BoarRush.Face.Power, Is.EqualTo(Bands.Dual(4, 3)));
                Assert.That(CardCatalog.EvadeCut.Face.Power, Is.EqualTo(Bands.Dual(2, 2)));
                Assert.That(CardCatalog.EvadeCut.Face.Guard, Is.EqualTo(Columns.Value(Columns.DualGuard, 2)));
                Assert.That(CardCatalog.StepInGuard.Face.Guard, Is.EqualTo(Columns.Value(Columns.DualGuard, 3) + 2));
            });
        }

        // ---- What the selection has to cover (#71) ----

        [Test]
        public void ThereAreTenKinds_WithUniqueIds()
        {
            Assert.That(PrototypeDeck.Kinds.Count, Is.EqualTo(10));
            Assert.That(PrototypeDeck.Kinds.Select(c => c.Id).Distinct().Count(), Is.EqualTo(10));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void EveryCostHasAnAttack(int column)
        {
            Assert.That(
                PrototypeDeck.Kinds.Any(c => c.Column == column && c.Attributes.HasFlag(BattleAttribute.Attack)),
                Is.True);
        }

        [Test]
        public void TheSelection_CoversGuard_BothDirections_AndSlow()
        {
            var all = PrototypeDeck.Kinds;
            Assert.Multiple(() =>
            {
                Assert.That(all.Count(c => c.Face.Guard > 0), Is.GreaterThanOrEqualTo(2));
                Assert.That(all.Count(c => c.Face.Move > 0), Is.GreaterThanOrEqualTo(1));
                Assert.That(all.Count(c => c.Face.Move < 0), Is.GreaterThanOrEqualTo(1));
                Assert.That(all.Count(c => c.Face.StatusList.Any(g => g.Kind == StatusKind.Slow)), Is.InRange(1, 2));
            });
        }

        [Test]
        public void NoCardUsesAnEnemyOnlyWord_AndNoneOfTheTenPushes()
        {
            // 無防備 is enemy-only (§2.3). Push / pull may sit on a card since v4.3 (§7.3); none of the
            // ten does (盾押し and 手繰りの歩み are among the eighty, not the ten).
            foreach (var card in PrototypeDeck.Kinds)
            {
                Assert.That(card.Face.Push, Is.EqualTo(0), card.Id);
                if (card.Trait == null) continue;
                Assert.That(card.Trait.Condition, Is.Not.EqualTo(TraitCondition.Unguarded), card.Id);
            }
        }

        [Test]
        public void ById_FindsACard_AndRefusesAnUnknownId()
        {
            Assert.That(CardCatalog.ById("feint"), Is.SameAs(CardCatalog.Feint));
            Assert.That(() => CardCatalog.ById("nothing"),
                Throws.InstanceOf<System.Collections.Generic.KeyNotFoundException>());
        }

        // ---- The deck (§8) ----

        [Test]
        public void TheDeck_IsTenKindsTimesTwo_AndPassesTheDeckRules()
        {
            var deck = PrototypeDeck.Build();
            var validation = Cards.Validate(deck);

            Assert.Multiple(() =>
            {
                Assert.That(deck, Has.Count.EqualTo(20));
                Assert.That(deck.GroupBy(c => c.Def.Id).All(g => g.Count() == 2), Is.True);
                Assert.That(validation.Ok, Is.True, string.Join(" / ", validation.Errors));
            });
        }

        [Test]
        public void AHandWithNoSwitchCard_IsRarerThanOneInFour()
        {
            // §13 / R102: the chance that a hand of six (Constants.HandDraw, #351) holds no move face
            // stays at or under 25%. Hypergeometric: C(nonMovers, 6) / C(deck, 6) = 924 / 38760 ≈ 2.4%.
            var deck = PrototypeDeck.Build();
            int movers = deck.Count(c => AttributeRule.HasMovement(c.Def.Face));
            double chance = Choose(deck.Count - movers, Constants.HandDraw) / Choose(deck.Count, Constants.HandDraw);

            Assert.That(movers, Is.EqualTo(8));
            Assert.That(chance, Is.LessThanOrEqualTo(0.25));
        }

        // ---- The new words this deck brought in ----

        [Test]
        public void HeavyBlow_AddsSixNow_AndTakesOneRecoveryNextTurn()
        {
            var near = Traits.Evaluate(CardCatalog.BodyCheck.Trait, new TraitContext(Gap: 0));
            var far = Traits.Evaluate(CardCatalog.BodyCheck.Trait, new TraitContext(Gap: 1));

            Assert.Multiple(() =>
            {
                Assert.That(near.PowerBonus, Is.EqualTo(6));
                Assert.That(near.NextTurnRecoveryBonus, Is.EqualTo(-1));
                Assert.That(Combat.RecoverStamina(4, 10, Constants.StaminaRecovery, near.NextTurnRecoveryBonus), Is.EqualTo(6));
                Assert.That(far.Triggered, Is.False);
            });
        }

        [Test]
        public void AMove_GoesAsFarAsTheLineAllows_AndStaysPutAtTheEdge()
        {
            // Player on 2, enemy on 5 (gap 2): the feint steps back to 1; from 1 it cannot step back
            // at all; the boar rush closes two to 4; a plain sweep moves nobody.
            var state = TurnLoop.Start(BattleSetup.Slice(), new FixedRng(0.5)).State;
            Assert.Multiple(() =>
            {
                Assert.That(Field.Move(state, Actor.Player, CardCatalog.Feint.Face.Move), Is.EqualTo(new Shift(2, 1, 0)));
                var atEdge = state with { Player = state.Player with { Cell = 1 } };
                Assert.That(Field.Move(atEdge, Actor.Player, CardCatalog.Feint.Face.Move), Is.EqualTo(new Shift(1, 1, 1)));
                Assert.That(Field.Move(state, Actor.Player, CardCatalog.BoarRush.Face.Move), Is.EqualTo(new Shift(2, 4, 0)));
                Assert.That(Field.Move(state, Actor.Player, CardCatalog.SideSweep.Face.Move), Is.EqualTo(new Shift(2, 2, 0)));
            });
        }

        [Test]
        public void BoarRush_ReadsTheGapFromBeforeTheMove()
        {
            // §2.2: played at gap 2 or 3 it is 11 + 6, and only then does the player close in
            // (swordsman_cards_v4 §5 の 10: 「間合い 3 から 17 を当てて間合い 1 まで詰められます」).
            foreach (int gap in new[] { 2, 3 })
            {
                var outcome = Traits.Evaluate(CardCatalog.BoarRush.Trait, new TraitContext(Gap: gap));
                Assert.That(Combat.ComputeRawPower(CardCatalog.BoarRush.Face.Power, outcome.PowerBonus), Is.EqualTo(17), "gap " + gap);
            }
        }

        private static double Choose(int n, int k)
        {
            if (k > n) return 0;
            double result = 1;
            for (int i = 1; i <= k; i++) result = result * (n - k + i) / i;
            return result;
        }
    }
}
