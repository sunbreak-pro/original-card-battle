using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using BattleCore;

namespace BattleCore.Tests
{
    /// <summary>
    /// The swordsman cards (#188) against card_document/swordsman_cards_v4.md v4.15 (the sixty-four of v4.11, #830,
    /// with the traits v4.13 / v4.14 rewrote, #999 / #903; followed by #898): the catalog holds every one of them, its
    /// tallies match the canon's §4 tables, and every card can be played on some board without the loop throwing. The
    /// sixty-four count the two stances #826 added (#84 背水の陣 / #85 覚醒: St, no trait, aiming at nobody, cost 3 / 4).
    /// </summary>
    public class CardCatalogTests
    {
        private const string CanonPath = ".claude/docs/card_document/swordsman_cards_v4.md";

        private static readonly IRng NoShuffle = new FixedRng(0.9999999);

        /// <summary>
        /// §2.1 (#1038): the nine starter cards whose trait came off. The canon's §2 / §3 tables and §4 tallies still list
        /// those traits (#1022 takes them out), so each tally below is the canon's less these nine.
        /// </summary>
        private static readonly string[] StarterTraitsTakenOff =
            { "wrist_cut", "kesa_cut", "observe", "brace", "footwork", "leap_back", "dash_in", "water_stance", "iron_wall" };

        [Test]
        public void TheStarterTableTraits_AreTheNineTheTablesStillList()
        {
            var traits = CardCatalog.StarterTableTraits;
            Assert.Multiple(() =>
            {
                Assert.That(traits.Keys, Is.EquivalentTo(StarterTraitsTakenOff));
                Assert.That(traits["kesa_cut"], Is.EqualTo(new Trait(TraitCondition.GapAtMost, TraitEffect.PowerBonus, 5, Threshold: 0)));
                Assert.That(traits["brace"], Is.EqualTo(new Trait(TraitCondition.Reserve, TraitEffect.NextTurnRecovery, 1, Threshold: 6)));
                Assert.That(traits["iron_wall"], Is.EqualTo(new Trait(TraitCondition.SelfHas, TraitEffect.GuardBonus, 3, Watch: StatusKind.Parry)));
                Assert.That(traits["dash_in"], Is.EqualTo(new Trait(TraitCondition.GapAtLeast, TraitEffect.Draw, 1, Threshold: 2)));
            });
        }

        [Test]
        public void IsPlain_LeavesOutTheStarterCardsWhoseTraitCameOff()
        {
            Assert.Multiple(() =>
            {
                foreach (string id in StarterTraitsTakenOff) Assert.That(CardCatalog.IsPlain(CardCatalog.ById(id)), Is.False, id);
                Assert.That(CardCatalog.IsPlain(CardCatalog.SideSweep), Is.True);
                Assert.That(CardCatalog.IsPlain(CardCatalog.IronBlock), Is.True);
                Assert.That(CardCatalog.IsPlain(CardCatalog.ReachThrust), Is.False, "a card with a trait");
            });
        }

        // ---- The catalog ----

        [Test]
        public void TheCatalog_HoldsSixtyNineKinds_WithUniqueIds()
        {
            Assert.Multiple(() =>
            {
                Assert.That(CardCatalog.All.Count, Is.EqualTo(Constants.OwnedKindsMax), "the canon's 69 (v4.18)");
                Assert.That(CardCatalog.All.Select(c => c.Id).Distinct().Count(), Is.EqualTo(69));
                Assert.That(CardCatalog.Initial.Count, Is.EqualTo(CardCatalog.InitialCount));
                Assert.That(CardCatalog.All.All(c => c != null), Is.True, "a field read before it was set");
                foreach (var card in CardCatalog.All) Assert.That(CardCatalog.ById(card.Id), Is.SameAs(card), card.Id);
            });
        }

        [Test]
        public void TheCanonOrder_StartsWithKesaCut_AndEndsWithKickAway()
        {
            int initial = CardCatalog.InitialCount;
            Assert.Multiple(() =>
            {
                Assert.That(initial, Is.EqualTo(32));
                Assert.That(CardCatalog.All[0].Id, Is.EqualTo("kesa_cut"), "#2: v4.10 dropped #1 突き");
                Assert.That(CardCatalog.All[initial - 1].Id, Is.EqualTo("twist_away"), "#40, the last of the initial thirty-two");
                Assert.That(CardCatalog.All[initial].Id, Is.EqualTo("miasma_blade"), "#41, the first learned card");
                Assert.That(CardCatalog.All[CardCatalog.All.Count - 8].Id, Is.EqualTo("shadow_lunge"), "#79: v4.10 dropped #80 背水の陣");
                Assert.That(CardCatalog.All[CardCatalog.All.Count - 7].Id, Is.EqualTo("backwater"), "#84, after the dragon king's #81〜#83");
                Assert.That(CardCatalog.All[CardCatalog.All.Count - 6].Id, Is.EqualTo("awakening"), "#85");
                Assert.That(CardCatalog.All[CardCatalog.All.Count - 1].Id, Is.EqualTo("kick_away"), "#90 (v4.18)");
                Assert.That(CardCatalog.ByNumber(84), Is.SameAs(CardCatalog.Backwater));
                Assert.That(CardCatalog.ByNumber(85), Is.SameAs(CardCatalog.Awakening));
                Assert.That(CardCatalog.ByNumber(76), Is.SameAs(CardCatalog.EvadeCut));
                Assert.That(CardCatalog.ByNumber(81), Is.Null, "the dragon king's three are not in the core");
                Assert.That(CardCatalog.ByNumber(91), Is.Null);
            });
        }

        [Test]
        public void TheCardsV410AndV411Dropped_AreGone()
        {
            // swordsman_cards_v4 v4.10 (#824): #1 #17 #18 #29 #35 #46 #53 #65 #80; v4.11 (#830): #7 #15 #20 #51 #54 #56 #59 #62 #70.
            var ids = new HashSet<string>(CardCatalog.All.Select(c => c.Id));
            Assert.Multiple(() =>
            {
                foreach (string id in new[]
                {
                    "thrust", "rock_stance", "flow_stance", "lunge", "parry_cut", "haul_step", "fang_rush", "thorn_cut", "last_stand",
                    "probe_thrust", "deep_breath", "spirit_roar", "shield_bash", "whirlwind", "hunter_mark", "snap_guard", "leg_sweep", "mist_step",
                })
                {
                    Assert.That(ids.Contains(id), Is.False, id);
                }
                foreach (int number in new[] { 7, 15, 20, 51, 54, 56, 59, 62, 70 }) Assert.That(CardCatalog.ByNumber(number), Is.Null, "#" + number);
            });
        }

        /// <summary>
        /// swordsman_cards_v4 §2 and §3 (v4.11, #830): the catalog's cards, number for number, are the rows of the two
        /// tables, with the same id, name and cost. The test reads the tables out of the canon, so a row added or
        /// dropped on one side alone fails here. The copy Unity runs (Assets/Tests) has no canon beside it, so there
        /// it is skipped.
        /// </summary>
        [Test]
        public void TheCatalog_IsTheRowsOfSections2And3()
        {
            string? path = FindCanon();
            if (path == null) Assert.Ignore("swordsman_cards_v4.md is not beside this copy of the tests (Unity).");

            var initial = ReadCardTable(path!, "## 2.");
            var learned = ReadCardTable(path!, "## 3.");
            Assert.Multiple(() =>
            {
                Assert.That(initial, Has.Count.EqualTo(CardCatalog.InitialCount), "§2's rows");
                Assert.That(learned, Has.Count.EqualTo(CardCatalog.All.Count - CardCatalog.InitialCount), "§3's rows");
                Assert.That(initial.Count + learned.Count, Is.EqualTo(Constants.OwnedKindsMax));
                Assert.That(CardCatalog.All.Select(CardCatalog.NumberOf), Is.EqualTo(initial.Concat(learned).Select(r => r.Number)));
                foreach (var row in initial.Concat(learned))
                {
                    var card = CardCatalog.ByNumber(row.Number);
                    Assert.That(card, Is.Not.Null, "#" + row.Number);
                    if (card == null) continue;
                    Assert.That(card.Id, Is.EqualTo(row.Id), "#" + row.Number);
                    Assert.That(card.Name, Is.EqualTo(row.Name), "#" + row.Number);
                    Assert.That(card.Cost, Is.EqualTo(row.Cost), "#" + row.Number);
                    Assert.That(card.Description, Is.EqualTo(row.Description), "#" + row.Number);
                }
                Assert.That(initial.Take(CardCatalog.InitialCount).Select(r => r.Id), Is.EqualTo(CardCatalog.Initial.Select(c => c.Id)));
            });
        }

        /// <summary>
        /// swordsman_cards_v4 v4.13 (#999) rewrote the traits of ten cards and v4.14 (#903) the stance of #45; the
        /// catalog carries the new ones. #4 小手打ち is a starter card and carries none (§2.1).
        /// </summary>
        [Test]
        public void TheV413AndV414Changes_AreInTheCatalog()
        {
            Assert.Multiple(() =>
            {
                Assert.That(CardCatalog.WristCut.Trait, Is.Null, "#4: a starter card (§2.1)");
                Assert.That(CardCatalog.ThrowBlade.Trait, Is.EqualTo(new Trait(TraitCondition.FoeHas, TraitEffect.Draw, 1, Watch: StatusKind.Intimidate)), "#9");
                Assert.That(CardCatalog.ReachThrust.Trait, Is.EqualTo(new Trait(TraitCondition.Combo, TraitEffect.PowerBonus, 5, Attribute: BattleAttribute.Skill)), "#10");
                Assert.That(CardCatalog.GuardThrust.Trait, Is.EqualTo(new Trait(TraitCondition.Combo, TraitEffect.Convert, 0, Attribute: BattleAttribute.Guard)), "#36");
                Assert.That(CardCatalog.PurgeFlash.Trait, Is.EqualTo(new Trait(TraitCondition.FoeHas, TraitEffect.FollowUp, Constants.FollowUpPower, Watch: StatusKind.Fragile)), "#43");
                Assert.That(CardCatalog.ThornShot.Trait, Is.EqualTo(new Trait(TraitCondition.Desperate, TraitEffect.HeavyBlow)), "#48");
                Assert.That(CardCatalog.RisingCut.Trait, Is.EqualTo(new Trait(TraitCondition.SelfHas, TraitEffect.PowerBonus, 3, Watch: StatusKind.Focus)), "#61");
                Assert.That(CardCatalog.GuardWalk.Trait, Is.EqualTo(new Trait(TraitCondition.Chain, TraitEffect.FollowUp, Constants.FollowUpPower)), "#64");
                Assert.That(CardCatalog.KeenEye.Trait, Is.EqualTo(new Trait(TraitCondition.Broken, TraitEffect.Draw, 1)), "#71");
                Assert.That(CardCatalog.ShadowLunge.Trait, Is.EqualTo(new Trait(TraitCondition.Moved, TraitEffect.PowerBonus, 5)), "#79");
                Assert.That(CardCatalog.ShadowLunge.Face.Power, Is.EqualTo(Bands.Dual(2, 2)), "#79: the +2 for the move omen went with it");

                Assert.That(CardCatalog.AbyssStance.Face.Stance, Is.EqualTo(
                    new StanceDef(StanceHook.StatusOnAttack, StanceWhen.MovedThisTurn, Status: StatusKind.Slow, StatusStacks: 2)), "#45 (#903)");
                Assert.That(CardCatalog.AbyssStance.Trait, Is.EqualTo(new Trait(TraitCondition.GapAtMost, TraitEffect.FollowUp, Constants.FollowUpPower, Threshold: 0)),
                    "#45 keeps its trait");
            });
        }

        [Test]
        public void TheV410Changes_AreInTheCatalog()
        {
            // swordsman_cards_v4 v4.10 (#824): #68 traded its Guard face and 転換 for 15 and 締め: 重撃,
            // and six cards were renamed.
            Assert.Multiple(() =>
            {
                Assert.That(CardCatalog.CrescentCut.Attributes, Is.EqualTo(BattleAttribute.Attack), "#68: attack only");
                Assert.That(CardCatalog.CrescentCut.Face.Power, Is.EqualTo(15), "#68: column 2 at 0〜1, a lone face");
                Assert.That(CardCatalog.CrescentCut.Face.Guard, Is.EqualTo(0));
                Assert.That(CardCatalog.CrescentCut.Trait!.Condition, Is.EqualTo(TraitCondition.Finisher));
                Assert.That(CardCatalog.CrescentCut.Trait!.Effect, Is.EqualTo(TraitEffect.HeavyBlow));
                Assert.That(CardCatalog.Pierce.Name, Is.EqualTo("体幹崩し"));
                Assert.That(CardCatalog.Rend.Name, Is.EqualTo("皮裂き"));
                Assert.That(CardCatalog.PurgeFlash.Name, Is.EqualTo("遠間の構え"));
                Assert.That(CardCatalog.AbyssStance.Name, Is.EqualTo("変幻の構え"));
                Assert.That(CardCatalog.WolfStance.Name, Is.EqualTo("大狼の構え"));
            });
        }

        /// <summary>
        /// §4.1: the attribute patterns of the canon, initial + learned (v4.5: 観察 and 覚悟 moved from Sk
        /// to G+Sk; v4.10: St holds #84 / #85, #826; v4.11 dropped A 3 / G 2 / Sk 1 / St 1 / A+Sk 1 / A+G 1 / Sk+M 1).
        /// "M" is the movement effect in v4.4: it is no attribute, so it is read off the face, not off the declared
        /// flags. The stance cards are stance only since #257, so none of the four stance-and-something patterns is left.
        /// </summary>
        [TestCase("A", 13)]
        [TestCase("G", 5)]
        [TestCase("St", 13)]
        [TestCase("Sk", 5)]
        [TestCase("M", 6)]
        [TestCase("A+M", 8)]
        [TestCase("A+Sk", 7)]
        [TestCase("A+G", 2)]
        [TestCase("A+St", 0)]
        [TestCase("G+M", 4)]
        [TestCase("G+Sk", 5)]
        [TestCase("G+St", 0)]
        [TestCase("Sk+M", 1)]
        [TestCase("Sk+St", 0)]
        [TestCase("St+M", 0)]
        public void TheAttributePatterns_MatchTheCanonTally(string pattern, int count)
        {
            var attributes = BattleAttribute.None;
            bool movement = false;
            foreach (string word in pattern.Split('+'))
            {
                if (word == "M") { movement = true; continue; }
                attributes |= word switch
                {
                    "A" => BattleAttribute.Attack,
                    "G" => BattleAttribute.Guard,
                    "St" => BattleAttribute.Stance,
                    "Sk" => BattleAttribute.Skill,
                    _ => throw new ArgumentException(word),
                };
            }
            Assert.That(CardCatalog.All.Count(c => c.Attributes == attributes && AttributeRule.HasMovement(c.Face) == movement), Is.EqualTo(count));
        }

        [Test]
        public void TheCosts_AreTwentyTwentyNineNineteenOne_AndOnlyAwakeningStartsInColumnFour()
        {
            // §4.4 (v4.18): cost 1 / 2 / 3 / 4 = 20 / 29 / 19 / 1. #85 覚醒 is the one card that starts in
            // column 4 (#826); for every other card column 4 is where 集中 and 習熟 lead (K8).
            Assert.Multiple(() =>
            {
                Assert.That(CardCatalog.All.Count(c => c.Cost == 1), Is.EqualTo(20));
                Assert.That(CardCatalog.All.Count(c => c.Cost == 2), Is.EqualTo(29));
                Assert.That(CardCatalog.All.Count(c => c.Cost == 3), Is.EqualTo(19));
                Assert.That(CardCatalog.All.Count(c => c.Cost == 4), Is.EqualTo(1));
                Assert.That(CardCatalog.All.Where(c => c.Column == 4).Select(c => c.Id), Is.EqualTo(new[] { "awakening" }));
            });
        }

        /// <summary>§4.1 (v4.11): the cost × attribute table (the 計 of 初期 / 習得 / 計); スタンス holds #84 at cost 3 and #85 at 4.</summary>
        [TestCase(BattleAttribute.Attack, 8, 16, 6, 0)]
        [TestCase(BattleAttribute.Guard, 6, 5, 6, 0)]
        [TestCase(BattleAttribute.Skill, 3, 2, 4, 0)]
        [TestCase(BattleAttribute.Stance, 3, 6, 3, 1)]
        public void TheCostsByAttribute_MatchTheCanonTable(BattleAttribute attribute, int one, int two, int three, int four)
        {
            var counted = CardCatalog.All.Where(c => c.Attribute == attribute).ToList();
            Assert.Multiple(() =>
            {
                Assert.That(counted.Count(c => c.Cost == 1), Is.EqualTo(one));
                Assert.That(counted.Count(c => c.Cost == 2), Is.EqualTo(two));
                Assert.That(counted.Count(c => c.Cost == 3), Is.EqualTo(three));
                Assert.That(counted.Count(c => c.Cost == 4), Is.EqualTo(four));
            });
        }

        [Test]
        public void TheCostOneGuardCards_AreTheSixOfV45()
        {
            // §4.1 / §4.4 (v4.5, #352): 観察・後ろ跳び・摺り足・間合い切り and 返しの構え・覚悟.
            Assert.That(CardCatalog.All.Where(c => c.Cost == 1 && c.Attribute == BattleAttribute.Guard).Select(c => c.Id),
                Is.EquivalentTo(new[] { "observe", "back_leap", "slide_step", "break_off", "riposte_stance", "resolve" }));
        }

        [Test]
        public void TheV45Changes_AreInTheCatalog()
        {
            // swordsman_cards_v4 v4.5 (#352): a handful of the changes, read straight off the tables.
            Assert.Multiple(() =>
            {
                Assert.That(CardCatalog.KesaCut.Face.Power, Is.EqualTo(15), "#2: column 2 at 0〜1");
                Assert.That(CardCatalog.BoarRush.Face.Power, Is.EqualTo(11), "#31: two faces at 1〜3");
                Assert.That(CardCatalog.BoarRush.Face.ReachOrDefault, Is.EqualTo(new Reach(1, 3)));
                Assert.That(CardCatalog.ThrowBlade.Face.Power, Is.EqualTo(8), "#9: column 2 at 0〜3");
                Assert.That(CardCatalog.ThrowBlade.Face.ReachOrDefault, Is.EqualTo(new Reach(0, 3)));
                Assert.That(CardCatalog.GaleThrust.Face.Power, Is.EqualTo(14), "#73: two faces at 2〜3");

                Assert.That(CardCatalog.Observe.Attribute, Is.EqualTo(BattleAttribute.Guard), "#22 is 防御 now");
                Assert.That(CardCatalog.Observe.Face.Guard, Is.EqualTo(3));
                Assert.That(CardCatalog.Observe.Face.Draw, Is.EqualTo(1));
                Assert.That(CardCatalog.BreakOff.Attribute, Is.EqualTo(BattleAttribute.Guard), "#28 is 防御 now");
                Assert.That(CardCatalog.BreakOff.Face.Guard, Is.EqualTo(4));
                Assert.That(CardCatalog.BreakOff.Face.StaminaGain, Is.EqualTo(0), "the Guard replaced スタミナ +1");
                Assert.That(CardCatalog.BreakOff.Trait!.Effect, Is.EqualTo(TraitEffect.StaminaGain), "the trait 締め: スタミナ +1 stays");
                Assert.That(CardCatalog.Resolve.Attribute, Is.EqualTo(BattleAttribute.Guard), "#72 is 防御 now");
                Assert.That(CardCatalog.Resolve.Face.Guard, Is.EqualTo(3));
                Assert.That(CardCatalog.Resolve.Face.StatusList.Single(), Is.EqualTo(new StatusGrant(StatusKind.Empower, 2, OnSelf: true)));

                Assert.That(CardCatalog.IronWall.Cost, Is.EqualTo(2), "#39: column 3 → 2 (#257)");
                Assert.That(CardCatalog.IronWall.Face.Stance, Is.EqualTo(new StanceDef(StanceHook.CostDiscount, Attribute: BattleAttribute.Guard)));
            });
        }

        [Test]
        public void TheV46SideSweep_ReachesTwo_AtTwentyThree()
        {
            // swordsman_cards_v4 v4.6 (#401, followed by #402): #5 横薙ぎ widened from 0〜1 to 0〜2 and
            // dropped from 26 to 23 (column 3 at width 3 is 21, plus 素直 +2), so the stacked desk blow
            // (23 + 9 + 5) × 1.5 rounds to 56, under §13 基準 15's 57. Nothing else on the card moved.
            var card = CardCatalog.SideSweep;
            Assert.Multiple(() =>
            {
                Assert.That(card.Face.Power, Is.EqualTo(23), "#5: 21 at 0〜2 plus 素直 +2");
                Assert.That(card.Face.ReachOrDefault, Is.EqualTo(new Reach(0, 2)));
                Assert.That(card.Cost, Is.EqualTo(3));
                Assert.That(card.Attributes, Is.EqualTo(BattleAttribute.Attack), "a lone attack face");
                Assert.That(card.Trait, Is.Null, "素直");
                Assert.That(card.Targets, Is.EqualTo(TargetKind.One));
            });
        }

        [Test]
        public void TheAttackPowers_AddUpToTheCanonTotal()
        {
            // §4.5: 「攻撃の値の合計は、…v4.10 で 312、v4.11 で 269、v4.13 で 267 になりました（初期 150、習得 117）」,
            // over the attack cards' faces. v4.11 dropped four attack cards (43), v4.13 took #79's +2, v4.18 added five (44).
            var attacks = CardCatalog.All.Where(c => c.Attribute == BattleAttribute.Attack).ToList();
            Assert.Multiple(() =>
            {
                Assert.That(attacks.Count, Is.EqualTo(30));
                Assert.That(attacks.Sum(c => c.Face.Power), Is.EqualTo(311));
                Assert.That(CardCatalog.Initial.Where(c => c.Attribute == BattleAttribute.Attack).Sum(c => c.Face.Power), Is.EqualTo(150));
                Assert.That(CardCatalog.All.Skip(CardCatalog.InitialCount).Where(c => c.Attribute == BattleAttribute.Attack).Sum(c => c.Face.Power), Is.EqualTo(161));
            });
        }

        [Test]
        public void EveryAttackFace_ReadsTheBandTable()
        {
            // §1.4 (v4.5): every attack card's power is the band value for its column and reach width —
            // the single row for a lone attack face, the two-face row beside a second face or a
            // movement (§1.1) — plus what the canon adds outside the table: 素直 +2 (#79's +2, #208, left in v4.13). A
            // starter card whose trait came off (§2.1) is no 素直 card and has no +2.
            var off = new List<string>();
            foreach (var card in CardCatalog.All.Where(c => c.Attribute == BattleAttribute.Attack))
            {
                bool single = card.Attributes == BattleAttribute.Attack && !AttributeRule.HasMovement(card.Face);
                // v4.18: a card that hits every enemy in reach pays one more step of width.
                int width = Bands.Width(card.Face.ReachOrDefault) + (card.Targets == TargetKind.All ? 1 : 0);
                int band = single ? Bands.Single(width, card.Column) : Bands.Dual(width, card.Column);
                bool plain = card.Trait == null && !StarterTraitsTakenOff.Contains(card.Id);
                int extra = plain ? 2 : 0;
                int expected = band + extra;
                if (card.Face.Power != expected) off.Add(card.Id + ": " + card.Face.Power + ", the table says " + expected);
            }
            Assert.That(off, Is.Empty);
        }

        [Test]
        public void TheTraits_MatchTheCanonTally()
        {
            // §4.2 / §4.4 (v4.18): 62 cards carry a trait; the five plain ones (素直) and the stances #84 /
            // #85 none, and no card has a second since #80 背水の陣 left. Less the starter's nine (§2.1): 53 and 16.
            Assert.Multiple(() =>
            {
                Assert.That(CardCatalog.All.Count(c => c.Trait != null), Is.EqualTo(62 - StarterTraitsTakenOff.Length));
                Assert.That(CardCatalog.All.Count(c => c.Trait == null), Is.EqualTo(7 + StarterTraitsTakenOff.Length));
                Assert.That(StarterTraitsTakenOff.Where(id => CardCatalog.ById(id).Trait != null), Is.Empty);
                Assert.That(CardCatalog.All.Count(c => c.ExtraTrait != null), Is.EqualTo(0));
                Assert.That(CardCatalog.All.Where(c => c.Trait != null).Any(c => c.Trait!.Condition == TraitCondition.Unguarded),
                    Is.False, "無防備 is the enemy-side word (§17.6 F1)");
            });
        }

        /// <summary>
        /// §4.2 (v4.13): the condition tally, less the starter's nine (§2.1, #1038): 連動 7 → 6 (跳び退り), 移動後 2 → 1
        /// (水の構え), 温存 2 → 1 (呼吸を整える), 初手 2 → 1 (足運び), 手薄 2 → 1 (観察), 相手の状態 9 → 8 (小手打ち),
        /// 自分の状態 7 → 6 (鉄壁の構え). v4.18 added 連動 2, 移動後 2 and 死力 1. 間合い is <see cref="TheGapConditions_AreTen"/>.
        /// </summary>
        [TestCase(TraitCondition.Combo, 8)]
        [TestCase(TraitCondition.Moved, 3)]
        [TestCase(TraitCondition.OmenIs, 4)]
        [TestCase(TraitCondition.Reserve, 1)]
        [TestCase(TraitCondition.Desperate, 3)]
        [TestCase(TraitCondition.FirstPlay, 1)]
        [TestCase(TraitCondition.Finisher, 3)]
        [TestCase(TraitCondition.Broken, 3)]
        [TestCase(TraitCondition.Chain, 4)]
        [TestCase(TraitCondition.Thin, 1)]
        [TestCase(TraitCondition.FoeHas, 8)]
        [TestCase(TraitCondition.SelfHas, 6)]
        public void TheConditions_MatchTheCanonTally(TraitCondition condition, int count)
        {
            Assert.That(CardCatalog.All.Count(c => c.Trait != null && c.Trait.Condition == condition), Is.EqualTo(count));
        }

        /// <summary>The 間合い cards of §4.4 whose trait came off with the starter's (§2.1, #1038).</summary>
        private static readonly string[] StarterGapCards = { "kesa_cut", "dash_in" };

        [Test]
        public void TheGapConditions_AreTen()
        {
            // §4.2 / §4.4 (v4.13): 間合い counts 10; two of them are starter cards and carry none since #1038.
            Assert.That(CardCatalog.All.Count(c => c.Trait != null
                && (c.Trait.Condition == TraitCondition.GapAtMost || c.Trait.Condition == TraitCondition.GapAtLeast)),
                Is.EqualTo(Constants.PositionTraitCards - StarterGapCards.Length));
        }

        /// <summary>
        /// §4.3 (v4.13): the effect tally. #51 brought the traits of 変幻の構え (間合い 0: 追撃), 根縛り
        /// (相手の状態(鈍足): ドロー +1) and 大狼の構え (自分の状態(強化): 追撃) to v4.4 (#257); v4.10
        /// turned #68's 転換 into 重撃, and v4.13 #36's 威力 +3 into 転換 and #64's Guard +3 into 追撃. Less the starter's
        /// nine (§2.1, #1038): スタミナ 8 → 5 (小手打ち・足運び・跳び退り), 威力 8 → 7 (袈裟斬り), Guard 11 → 10 (鉄壁の構え),
        /// ドロー 7 → 5 (観察・駆け込み), コスト 3 → 2 (水の構え), 次ターン回復 2 → 1 (呼吸を整える). v4.18 added
        /// 威力 2, Guard 1, ドロー 1 and 状態 1.
        /// </summary>
        [TestCase(TraitEffect.StaminaGain, 5)]
        [TestCase(TraitEffect.PowerBonus, 9)]
        [TestCase(TraitEffect.GuardBonus, 11)]
        [TestCase(TraitEffect.Draw, 6)]
        [TestCase(TraitEffect.Status, 5)]
        [TestCase(TraitEffect.CostDown, 2)]
        [TestCase(TraitEffect.NextTurnRecovery, 1)]
        [TestCase(TraitEffect.HeavyBlow, 7)]
        [TestCase(TraitEffect.Convert, 2)]
        [TestCase(TraitEffect.FollowUp, 5)]
        public void TheEffects_MatchTheCanonTally(TraitEffect effect, int count)
        {
            Assert.That(CardCatalog.All.Count(c => c.Trait != null && c.Trait.Effect == effect), Is.EqualTo(count));
        }

        // ---- §1.2 / §4.4: the two rules over the whole table (#51) ----

        /// <summary>
        /// §1.2: 「同じ「条件 + 効果」の組は 3 枚までしか重ねません（条件は括弧の中身と境目の数まで含めて
        /// 同じもの、効果は種類が同じものを数えます）」. A condition is its word with what is in its
        /// brackets — the gap of 間合い, the bar of 温存, the attribute of 連動, the kind of 予兆, the word
        /// of 相手の状態 / 自分の状態; an effect is its kind, whatever its amount or word.
        /// </summary>
        private static string PairOf(Trait trait)
        {
            string bracket = trait.Condition switch
            {
                TraitCondition.GapAtMost or TraitCondition.GapAtLeast or TraitCondition.Reserve => trait.Threshold.ToString(),
                TraitCondition.Combo => trait.Attribute.ToString(),
                TraitCondition.OmenIs => trait.Omen?.ToString() ?? "",
                TraitCondition.FoeHas or TraitCondition.SelfHas => trait.Watch?.ToString() ?? "",
                _ => "",
            };
            return trait.Condition + "(" + bracket + ") : " + trait.Effect;
        }

        [Test]
        public void NoConditionAndEffectPair_SitsOnMoreThanThreeCards()
        {
            var pairs = CardCatalog.All.SelectMany(c => c.AllTraits.Select(t => (Pair: PairOf(t), Card: c.Id)))
                .GroupBy(p => p.Pair)
                .ToDictionary(g => g.Key, g => g.Select(p => p.Card).ToList());
            var over = pairs.Where(p => p.Value.Count > Constants.SameTraitMax)
                .Select(p => p.Key + " on " + string.Join(", ", p.Value)).ToList();
            var atTheCap = pairs.Where(p => p.Value.Count == Constants.SameTraitMax).Select(p => p.Key).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(over, Is.Empty, "§1.2: three cards at most share a pair");
                // §4.4 (v4.13) 「最大重複 2。…いまの束（64 種と §3.1 の 3 枚）で 2 枚の組は 6 組です」. #83 竜鱗の構え is not
                // in the core, so 初手 + ドロー is focus alone, and 連動(A) + スタミナ lost 跳び退り with the starter's traits
                // (§2.1, #1038). v4.13 left 間合い 2 以上 + 威力 to 猪突猛進 alone.
                Assert.That(atTheCap, Is.Empty);
                Assert.That(pairs.Where(p => p.Value.Count == 2).Select(p => p.Key), Is.EquivalentTo(new[]
                {
                    "Broken() : HeavyBlow", "OmenIs(Attack) : GuardBonus", "Finisher() : StaminaGain", "SelfHas(Empower) : FollowUp",
                    "Moved() : PowerBonus", // #79 / #89 (v4.18)
                }));
                Assert.That(pairs["Combo(Attack) : StaminaGain"], Is.EqualTo(new[] { "twist_away" }));
                Assert.That(pairs["FirstPlay() : Draw"], Is.EqualTo(new[] { "focus" }));
                Assert.That(pairs["GapAtLeast(2) : PowerBonus"], Is.EqualTo(new[] { "boar_rush" }));
                Assert.That(pairs["OmenIs(Attack) : GuardBonus"], Is.EquivalentTo(new[] { "back_leap", "bulwark" }));
            });
        }

        /// <summary>
        /// §1.2: the effects split in two when the four cells of 間合い are counted — 攻撃 is 威力 +n /
        /// 重撃 / 転換 / 追撃 / a status on the opponent, 防御 is Guard +n / スタミナ +1 / ドロー +1 /
        /// コスト −1 / 次ターン回復 +1 / a status on oneself.
        /// </summary>
        private static bool AttackEffect(Trait trait) => trait.Effect switch
        {
            TraitEffect.PowerBonus or TraitEffect.HeavyBlow or TraitEffect.Convert or TraitEffect.FollowUp => true,
            TraitEffect.Status => trait.Grant != null && !trait.Grant.OnSelf,
            _ => false,
        };

        [TestCase(true, true, new[] { "body_check", "abyss_stance" }, new[] { 1, 3 })]
        [TestCase(true, false, new[] { "blood_dance", "boar_rush" }, new[] { 2, 3 })]
        [TestCase(false, true, new[] { "deflect", "low_guard" }, new[] { 2, 3 })]
        [TestCase(false, false, new[] { "stone_throw", "gale_thrust" }, new[] { 2, 3 })]
        public void TheTenGapCards_FillTheFourCells_OneCardAColumn(bool attack, bool close, string[] cards, int[] columns)
        {
            // §4.4 (v4.13) 「攻撃 × 詰めて得 3 / 攻撃 × 離れて得 2 / 防御 × 詰めて得 2 / 防御 × 離れて得 3」, 「各マスの
            // 列 1 / 列 2 / 列 3 に 1 枚ずつまで」 (§1.3 の 2). 詰めて得 is 間合い n 以下, 離れて得 間合い n 以上 (K6). The ids
            // are §4.4's table, column 1 first, less the two starter cards whose trait came off (§2.1, #1038): 袈裟斬り
            // (攻撃 × 詰めて得) and 駆け込み (防御 × 離れて得).
            var gapCards = CardCatalog.All.Where(c => c.Trait != null
                && (c.Trait.Condition == TraitCondition.GapAtMost || c.Trait.Condition == TraitCondition.GapAtLeast)).ToList();
            var cell = gapCards.Where(c => AttackEffect(c.Trait!) == attack && (c.Trait!.Condition == TraitCondition.GapAtMost) == close)
                .OrderBy(c => c.Column).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(gapCards, Has.Count.EqualTo(Constants.PositionTraitCards - StarterGapCards.Length));
                Assert.That(cell.Select(c => c.Id), Is.EquivalentTo(cards));
                Assert.That(cell.Select(c => c.Column), Is.EqualTo(columns));
            });
        }

        [Test]
        public void TheReaches_MatchTheCanonTable()
        {
            // §4.5 (v4.18): 0 → 4, 0〜1 → 15, 1〜2 → 2, 0〜2 → 9, 2〜3 → 1, 1〜3 → 1, 0〜3 → 3, and 34 aim
            // at nobody (#84 / #85 came with #826). The N they reach add up to 82 (31 / 30 /
            // 16 / 5 at N 0 / 1 / 2 / 3).
            var directed = CardCatalog.All.Where(c => EnemyAi.IsOpponentDirected(c.Attributes, c.Face, c.Targets)).ToList();
            int Count(int min, int max) => directed.Count(c => c.Face.ReachOrDefault.Equals(new Reach(min, max)));
            int At(int gap) => directed.Count(c => c.Face.ReachOrDefault.Contains(gap));
            Assert.Multiple(() =>
            {
                Assert.That(directed, Has.Count.EqualTo(35));
                Assert.That(CardCatalog.All.Count(c => c.Targets == TargetKind.Self), Is.EqualTo(34));
                Assert.That(Count(0, 0), Is.EqualTo(4));
                Assert.That(Count(0, 1), Is.EqualTo(15));
                Assert.That(Count(1, 2), Is.EqualTo(2));
                Assert.That(Count(0, 2), Is.EqualTo(9));
                Assert.That(Count(2, 3), Is.EqualTo(1));
                Assert.That(Count(1, 3), Is.EqualTo(1));
                Assert.That(Count(0, 3), Is.EqualTo(3));
                Assert.That(At(0), Is.EqualTo(31));
                Assert.That(At(1), Is.EqualTo(30));
                Assert.That(At(2), Is.EqualTo(16));
                Assert.That(At(3), Is.EqualTo(5), "§4.5: five reach gap 3");
                Assert.That(directed.Where(c => c.Face.ReachOrDefault.Contains(3)).Select(c => c.Id),
                    Is.EquivalentTo(new[] { "throw_blade", "boar_rush", "stone_throw", "thorn_shot", "gale_thrust" }));
            });
        }

        [Test]
        public void TheStanceCards_AreThirteen_AndEachSetsAStance()
        {
            // §4.1 (v4.11): the two that were stance only from the start, nine of the ten #257 rewrote (A+St 3 /
            // G+St 3 / Sk+St 2 / St+M 2 before it; v4.11 dropped #70 霞み足), and #84 / #85 (#826).
            var stances = CardCatalog.All.Where(c => c.Attributes.HasFlag(BattleAttribute.Stance)).ToList();
            Assert.Multiple(() =>
            {
                Assert.That(stances, Has.Count.EqualTo(13));
                foreach (var card in stances) Assert.That(card.Face.Stance, Is.Not.Null, card.Id);
                Assert.That(CardCatalog.All.Where(c => !c.Attributes.HasFlag(BattleAttribute.Stance)).All(c => c.Face.Stance == null), Is.True);
            });
        }

        [Test]
        public void TheFaces_KeepToTheCellLimits_AndTheStatusWordsPointTheCanonWay()
        {
            Assert.Multiple(() =>
            {
                foreach (var card in CardCatalog.All)
                {
                    Assert.That(Math.Abs(card.Face.Move), Is.LessThanOrEqualTo(Constants.MoveStepMax), card.Id);
                    Assert.That(Math.Abs(card.Face.Push), Is.LessThanOrEqualTo(Constants.MoveStepMax), card.Id);
                    foreach (var grant in card.Face.StatusList)
                    {
                        // §5 向き: 強化 / 集中 / 見切り / 再生 are the holder's own, the rest are put on the opponent.
                        Assert.That(grant.OnSelf, Is.EqualTo(Statuses.IsOwn(grant.Kind)), card.Id + " " + grant.Kind);
                        Assert.That(grant.Stacks, Is.InRange(1, 4), card.Id);
                    }
                }
                // §1.1 / §4.4 (v4.18): the four cards that move the opponent (押す 4 / 引く 0).
                Assert.That(CardCatalog.All.Where(c => c.Face.Push != 0).Select(c => c.Id), Is.EquivalentTo(new[] { "shield_push", "wash_back", "thrust_away", "kick_away" }));
                Assert.That(CardCatalog.All.Where(c => c.Targets == TargetKind.All).Select(c => c.Id), Is.EqualTo(new[] { "mow_down", "blood_gale", "wash_back" }));
            });
        }

        [Test]
        public void EveryCard_KeepsTheMultiHitRule()
        {
            // §2.4 hits (#253): no card whose attack face strikes twice or more gives the opponent a status.
            Assert.That(CardCatalog.All.Where(c => !Cards.MultiHitCarriesNoFoeStatus(c)).Select(c => c.Id), Is.Empty);
        }

        [Test]
        public void TheStarter_IsTheElevenOfSection21_WithNoTrait()
        {
            // swordsman_cards_v4 §2.1 (v4.15, #1035): #4 / #2 / #5, #22 / #11 / #12, #25 / #60 / #63, and the stances #16 / #39.
            Assert.Multiple(() =>
            {
                Assert.That(CardCatalog.Starter.Select(CardCatalog.NumberOf), Is.EqualTo(new[] { 4, 2, 5, 22, 11, 12, 25, 60, 63, 16, 39 }));
                Assert.That(CardCatalog.Starter.Select(c => c.Id), Is.EqualTo(new[]
                {
                    "wrist_cut", "kesa_cut", "side_sweep", "observe", "brace", "iron_block",
                    "footwork", "leap_back", "dash_in", "water_stance", "iron_wall",
                }));
                Assert.That(CardCatalog.Starter.Where(c => c.Trait != null || c.ExtraTrait != null).Select(c => c.Id), Is.Empty,
                    "§2.1: the starter carries no trait");
                Assert.That(CardCatalog.Starter.Select(c => c.Id).Except(new[] { "side_sweep", "iron_block" }),
                    Is.EquivalentTo(StarterTraitsTakenOff), "the two 素直 cards had none to take off");
                Assert.That(CardCatalog.StarterStances, Is.EqualTo(new[] { CardCatalog.WaterStance, CardCatalog.IronWall }));
                Assert.That(CardCatalog.Starter.Where(c => c.Attribute == BattleAttribute.Stance), Is.EqualTo(CardCatalog.StarterStances));
                // The attacks and the guards are one each of cost 1, 2 and 3 (§2.1).
                Assert.That(CardCatalog.Starter.Where(c => c.Attribute == BattleAttribute.Attack).Select(c => c.Cost), Is.EqualTo(new[] { 1, 2, 3 }));
                Assert.That(CardCatalog.Starter.Where(c => c.Attribute == BattleAttribute.Guard).Select(c => c.Cost), Is.EqualTo(new[] { 1, 2, 3 }));
            });
        }

        [Test]
        public void ThePrototypeDeck_StillNamesTheTenSliceCards()
        {
            Assert.That(PrototypeDeck.Kinds.Select(c => c.Id), Is.EqualTo(new[]
            {
                "side_sweep", "kesa_cut", "reach_thrust", "brace", "feint",
                "boar_rush", "body_check", "step_in_guard", "step_out_guard", "evade_cut",
            }));
        }

        // ---- Every card, played ----

        /// <summary>
        /// §2 / §3: each card, dealt first into a hand of fillers at every opening gap 0〜3,
        /// is played wherever the core lets it, and the battle then runs three more turns. Nothing
        /// may throw, and every card has a gap it can be played from.
        /// </summary>
        [Test]
        public void EveryCard_CanBePlayedOnSomeBoard_AndNothingThrows()
        {
            var neverPlayed = new List<string>();
            foreach (var card in CardCatalog.All)
            {
                bool played = false;
                foreach (int gap in new[] { 0, 1, 2, 3 })
                {
                    var deck = new List<CardInstance> { new CardInstance(card.Id + "-0", card) };
                    for (int i = 0; i < 19; i++) deck.Add(new CardInstance("filler-" + i, CardCatalog.Brace));
                    var setup = new BattleSetup(Enemies.PolearmWarped, deck, BattleSetup.SliceFieldCells, StartGap: gap);
                    var state = TurnLoop.Start(setup, NoShuffle).State;
                    state = TurnLoop.BeginPlayerTurn(state, NoShuffle).State;
                    if (TurnLoop.CanPlay(state, card.Id + "-0") != PlayRefusal.None) continue;

                    played = true;
                    string where = card.Id + " at gap " + gap;
                    Assert.DoesNotThrow(() =>
                    {
                        var after = TurnLoop.PlayCard(state, card.Id + "-0", NoShuffle).State;
                        for (int turn = 0; turn < 3 && after.Result == GameResult.Ongoing; turn++)
                        {
                            after = TurnLoop.EndTurn(after, NoShuffle).State;
                            if (after.Result != GameResult.Ongoing) break;
                            after = TurnLoop.BeginPlayerTurn(after, NoShuffle).State;
                        }
                    }, where);
                }
                if (!played) neverPlayed.Add(card.Id);
            }
            Assert.That(neverPlayed, Is.Empty, "cards no opening gap lets the player release");
        }

        /// <summary>
        /// The whole catalog in play: random legal decks from the eighty fight the polearm to the end
        /// with the leftmost payable card each time (the auto-player the screen's unattended run
        /// uses). The full sweep over every enemy and many seeds is #192's; this holds the line that
        /// the eighty alone never break the loop.
        /// </summary>
        [Test]
        public void RandomDecksOfTheEighty_FightThePolearmToTheEnd()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                var rng = new SeededRng(seed);
                var deck = RandomDeck(rng, 20 + (seed % 21));
                Assert.That(Cards.Validate(deck).Ok, Is.True);

                var state = TurnLoop.Start(new BattleSetup(Enemies.PolearmWarped, deck, BattleSetup.SliceFieldCells), rng).State;
                int turns = 0;
                Assert.DoesNotThrow(() =>
                {
                    while (state.Result == GameResult.Ongoing && turns < 60)
                    {
                        state = TurnLoop.BeginPlayerTurn(state, rng).State;
                        turns++;
                        while (state.Result == GameResult.Ongoing)
                        {
                            var next = state.Hand.FirstOrDefault(c => TurnLoop.CanPlay(state, c.InstanceId) == PlayRefusal.None);
                            if (next == null) break;
                            state = TurnLoop.PlayCard(state, next.InstanceId, rng).State;
                        }
                        if (state.Result == GameResult.Ongoing) state = TurnLoop.EndTurn(state, rng).State;
                    }
                }, "seed " + seed);
                Assert.That(state.Result, Is.Not.EqualTo(GameResult.Ongoing), "seed " + seed + " did not end in 60 turns");

                // The piles plus the exile pile always hold the whole deck (§4, §8).
                int cards = state.Hand.Count + state.DrawPile.Count + state.DiscardPile.Count + state.Exiled.Count;
                Assert.That(cards, Is.EqualTo(deck.Count), "seed " + seed);
            }
        }

        /// <summary>A legal deck (§8): at most three of a kind (no cap on stance cards since v4.4), drawn from the eighty with the given RNG.</summary>
        private static List<CardInstance> RandomDeck(IRng rng, int size)
        {
            var counts = new Dictionary<string, int>();
            var deck = new List<CardInstance>();
            while (deck.Count < size)
            {
                var def = CardCatalog.All[(int)(rng.NextDouble() * CardCatalog.All.Count) % CardCatalog.All.Count];
                counts.TryGetValue(def.Id, out int held);
                if (held >= Constants.CopiesMax) continue;
                counts[def.Id] = held + 1;
                deck.Add(new CardInstance(def.Id + "-" + held, def));
            }
            return deck;
        }

        // ---- The canon's §2 / §3 tables ----

        private sealed record CardRow(int Number, string Id, string Name, int Cost, string Description);

        private static string? FindCanon()
        {
            var dir = new System.IO.DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null)
            {
                string candidate = System.IO.Path.Combine(dir.FullName, CanonPath);
                if (System.IO.File.Exists(candidate)) return candidate;
                dir = dir.Parent;
            }
            return null;
        }

        /// <summary>
        /// The rows of the first table under the heading that starts with <paramref name="heading"/> ("## 2." or "## 3."),
        /// up to the next heading: §2.1's starter table and §3.1's dragon king are left out. The columns are found by
        /// their titles (# / id / 名前 / コスト / 説明), so the 系統 / 柱 / 役割 columns #999 added do not move them.
        /// </summary>
        private static List<CardRow> ReadCardTable(string path, string heading)
        {
            var rows = new List<CardRow>();
            bool inside = false;
            string[]? titles = null;
            foreach (string line in System.IO.File.ReadLines(path))
            {
                if (line.StartsWith(heading, StringComparison.Ordinal)) { inside = true; continue; }
                if (!inside) continue;
                if (line.StartsWith("#", StringComparison.Ordinal)) break;
                if (!line.StartsWith("|", StringComparison.Ordinal)) continue;

                string[] cells = line.Split('|').Select(c => c.Trim()).ToArray();
                if (titles == null) { titles = cells; continue; }
                if (!int.TryParse(cells[1], out int number)) continue;
                string Cell(string title) => cells[Array.IndexOf(titles, title)];
                rows.Add(new CardRow(number, Cell("id").Trim('`'), Cell("名前"), int.Parse(Cell("コスト")), Cell("説明")));
            }
            return rows;
        }
    }

    /// <summary>
    /// swordsman_cards_v4 §1.4 (v4.5, #352): the band table of attack power by reach width and
    /// column, written out from the canon. The core keeps no copy: the catalog's numbers are the
    /// canon's, and these tests read them back against it.
    /// </summary>
    internal static class Bands
    {
        // Rows are widths 1 to 5, entries columns 1 to 4.
        private static readonly int[][] SingleRows =
        {
            new[] { 8, 17, 27, 36 },
            new[] { 7, 15, 24, 33 },
            new[] { 6, 13, 21, 30 },
            new[] { 5, 10, 17, 26 },
            new[] { 4, 8, 13, 22 },
        };

        private static readonly int[][] DualRows =
        {
            new[] { 5, 11, 18, 24 },
            new[] { 5, 10, 16, 22 },
            new[] { 4, 8, 14, 20 },
            new[] { 3, 7, 11, 17 },
            new[] { 2, 5, 8, 14 },
        };

        /// <summary>A lone attack face (単独の攻撃面).</summary>
        public static int Single(int width, int column) => SingleRows[width - 1][column - 1];

        /// <summary>The attack face of a card with two faces (面を 2 つ持つ札の攻撃面).</summary>
        public static int Dual(int width, int column) => DualRows[width - 1][column - 1];

        /// <summary>§1.4: the number of gaps a reach covers, one more when it reaches 3.</summary>
        public static int Width(Reach reach) => reach.Max - reach.Min + 1 + (reach.Contains(3) ? 1 : 0);
    }
}
