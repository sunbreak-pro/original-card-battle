using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using BattleCore;

namespace BattleCore.Tests
{
    /// <summary>
    /// #504: the fifty mastery profiles against swordsman_cards_v4.md's 習熟の段 table (§4.7 in
    /// v4.11, #830, which #898 brought the catalog to) — each card's
    /// kind, its names at steps 1-3, and for 型替え the condition at each step along battle_core_v4
    /// §19.3 S7 as #504 reads it — and 伸び on the five movement-centred cards (§3.2).
    ///
    /// The table test reads that table out of the canon itself, so a row changed on either side alone fails
    /// here. The copy Unity runs (Assets/Tests) has no canon beside it, so there that test is skipped.
    /// </summary>
    public class MasteryProfilesTests
    {
        private const string CanonPath = ".claude/docs/card_document/swordsman_cards_v4.md";

        // ---- The fifty, without the table ----

        [Test]
        public void TheProfiles_AreFiftyCardsOfTheCatalog_InCanonOrder()
        {
            var ids = MasteryProfiles.All.Select(p => p.CardId).ToList();
            var order = ids.Select(id => IndexOf(id)).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(ids.Count, Is.EqualTo(50));
                Assert.That(ids.Distinct().Count(), Is.EqualTo(50));
                Assert.That(order, Is.All.GreaterThanOrEqualTo(0), "every profile is a catalog card");
                Assert.That(order, Is.Ordered, "canon order");
                Assert.That(MasteryProfiles.Find("observe"), Is.SameAs(MasteryProfiles.Observe));
            });
        }

        /// <summary>§4.7's tally: the kinds by column (軽さ never on column 1, §19.3 S5).</summary>
        [TestCase(MasteryKind.Extend, 10, 12, 5)]
        [TestCase(MasteryKind.Lighten, 0, 2, 7)]
        [TestCase(MasteryKind.Reform, 6, 6, 2)]
        public void TheKinds_ByColumn_MatchTheCanonTally(MasteryKind kind, int one, int two, int three)
        {
            var columns = MasteryProfiles.All.Where(p => p.Kind == kind).Select(p => CardCatalog.ById(p.CardId).Column).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(columns.Count(c => c == 1), Is.EqualTo(one));
                Assert.That(columns.Count(c => c == 2), Is.EqualTo(two));
                Assert.That(columns.Count(c => c == 3), Is.EqualTo(three));
            });
        }

        [Test]
        public void EveryReformCard_KeepsItsEffect_AndEndsAtFirstPlay()
        {
            // §19.3 S6: the effect stays, only the condition loosens; #504: every path ends at 初手.
            var reforms = MasteryProfiles.All.Where(p => p.Kind == MasteryKind.Reform).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(reforms.Count, Is.EqualTo(14));
                foreach (var profile in reforms)
                {
                    // #1038 took the trait off the three starter cards (呼吸を整える / 観察 / 鉄壁の構え); their
                    // steps keep the trait they had, so the first step stands in for the card's own.
                    var own = CardCatalog.ById(profile.CardId).Trait ?? profile.RankTraits![0];
                    Assert.That(profile.RankTraits!.Count, Is.EqualTo(3), profile.CardId);
                    foreach (var trait in profile.RankTraits!)
                    {
                        Assert.That(trait.Effect, Is.EqualTo(own.Effect), profile.CardId);
                        Assert.That(trait.Amount, Is.EqualTo(own.Amount), profile.CardId);
                        Assert.That(trait.Grant, Is.EqualTo(own.Grant), profile.CardId);
                        Assert.That(trait.Watch, Is.Null, profile.CardId);
                    }
                    Assert.That(profile.RankTraits![2].Condition, Is.EqualTo(TraitCondition.FirstPlay), profile.CardId);
                }
                foreach (var profile in MasteryProfiles.All.Where(p => p.Kind != MasteryKind.Reform))
                {
                    Assert.That(profile.RankTraits, Is.Null, profile.CardId + " keeps its trait");
                }
            });
        }

        [Test]
        public void TheThreeStarterReformCards_KeepTheirSteps_AndTakeTheTraitAtStepOne()
        {
            // #1038 took the trait off the starter cards (swordsman_cards_v4 §2.1) and left their 型替え steps for #1022:
            // a step still loosens the trait the card had, so the card has none at step 0 and takes one from step 1.
            var brace = MasteryProfiles.Find("brace")!;
            var wall = MasteryProfiles.Find("iron_wall")!;
            Assert.Multiple(() =>
            {
                Assert.That(brace.RankTraits, Is.EqualTo(new[]
                {
                    new Trait(TraitCondition.Reserve, TraitEffect.NextTurnRecovery, 1, Threshold: 4),
                    new Trait(TraitCondition.Reserve, TraitEffect.NextTurnRecovery, 1, Threshold: 2),
                    new Trait(TraitCondition.FirstPlay, TraitEffect.NextTurnRecovery, 1),
                }));
                Assert.That(wall.RankTraits, Is.EqualTo(new[]
                {
                    new Trait(TraitCondition.Reserve, TraitEffect.GuardBonus, 3, Threshold: 4),
                    new Trait(TraitCondition.Reserve, TraitEffect.GuardBonus, 3, Threshold: 2),
                    new Trait(TraitCondition.FirstPlay, TraitEffect.GuardBonus, 3),
                }));
                Assert.That(MasteryProfiles.Observe.RankTraits!.Select(t => t.Condition),
                    Is.EqualTo(new[] { TraitCondition.Finisher, TraitCondition.Combo, TraitCondition.FirstPlay }));

                Assert.That(Mastery.Master(CardCatalog.Brace, 0, brace).Trait, Is.Null);
                Assert.That(Mastery.Master(CardCatalog.Brace, 1, brace).Trait, Is.EqualTo(brace.RankTraits![0]));
                Assert.That(Mastery.Master(CardCatalog.IronWall, 3, wall).Trait, Is.EqualTo(wall.RankTraits![2]));
                Assert.That(Mastery.Master(CardCatalog.Observe, 2, MasteryProfiles.Observe).Trait, Is.EqualTo(MasteryProfiles.Observe.RankTraits![1]));
            });
        }

        // ---- Against the canon's table ----

        [Test]
        public void TheProfiles_MatchTheCanonTable()
        {
            string? path = FindCanon();
            if (path == null) Assert.Ignore("swordsman_cards_v4.md is not beside this copy of the tests (Unity).");

            var rows = ReadTable(path!);
            Assert.That(rows.Count, Is.EqualTo(50), "the table has fifty rows");
            Assert.Multiple(() =>
            {
                foreach (var row in rows)
                {
                    // v4.10 kept the canon numbers and dropped nine, so a row finds its card by name.
                    var card = CardCatalog.All.FirstOrDefault(c => c.Name == row.Name);
                    Assert.That(card, Is.Not.Null, $"#{row.Number} {row.Name} is a catalog card");
                    if (card == null) continue;
                    string at = $"#{row.Number} {row.Name}";
                    var profile = MasteryProfiles.Find(card.Id);

                    Assert.That(card.Name, Is.EqualTo(row.Name), at);
                    Assert.That(card.Column, Is.EqualTo(row.Column), at);
                    Assert.That(profile, Is.Not.Null, at + " has a profile");
                    if (profile == null) continue;

                    Assert.That(KindWord(profile.Kind), Is.EqualTo(row.Kind), at);
                    Assert.That(profile.RankNames, Is.EqualTo(row.Names), at);
                    string conditions = profile.RankTraits == null
                        ? "—"
                        : string.Join(" → ", profile.RankTraits.Select(ConditionWord));
                    Assert.That(conditions, Is.EqualTo(row.Conditions), at);
                }

                var listed = new HashSet<string>(rows.Select(r => r.Name));
                foreach (var profile in MasteryProfiles.All)
                {
                    Assert.That(listed.Contains(CardCatalog.ById(profile.CardId).Name), Is.True, $"{profile.CardId} has a profile, the table has no row for it");
                }
            });
        }

        // ---- 伸び on the movement-centred cards (§3.2, #504) ----

        [TestCase("back_leap")]
        [TestCase("slide_step")]
        public void Extend_OnAMovementCardWithGuard_Grows4_6_9_9(string id)
        {
            AssertGrowth(id, c => c.Face.Guard, new[] { 4, 6, 9, 9 });
        }

        [TestCase("footwork", 3)]
        [TestCase("leap_back", 1)]
        public void Extend_OnACardWithADraw_DrawsOneMoreFromStep2(string id, int draw)
        {
            AssertGrowth(id, c => c.Face.Draw, new[] { draw, draw, draw + 1, draw + 1 });
        }

        [Test]
        public void Extend_OnTheBareDash_GivesASmallGuard_AndNoStamina()
        {
            AssertGrowth("dash_in", c => c.Face.Guard, new[] { 0, 2, 4, 4 });
            Assert.That(Mastery.Master(CardCatalog.DashIn, 3, MasteryProfiles.Find("dash_in")!).Face.StaminaGain, Is.EqualTo(0));
        }

        [Test]
        public void FourOfTheFiveMovementCards_AreExtendOnes()
        {
            // §2.1: five movement-centred cards; 間合い切り (#28) is 型替え, the other four are 伸び.
            var movement = CardCatalog.All.Where(c => AttributeRule.IsMovementCard(c.Attributes, c.Face)).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(movement.Count, Is.EqualTo(5));
                Assert.That(movement.Where(c => MasteryProfiles.Find(c.Id)!.Kind == MasteryKind.Extend).Select(c => c.Id),
                    Is.EqualTo(new[] { "back_leap", "slide_step", "leap_back", "dash_in" }));
                Assert.That(MasteryProfiles.Find("break_off")!.Kind, Is.EqualTo(MasteryKind.Reform));
            });
        }

        // ---- Helpers ----

        private static void AssertGrowth(string id, Func<CardDef, int> read, int[] byRank)
        {
            var card = CardCatalog.ById(id);
            var profile = MasteryProfiles.Find(id)!;
            var steps = Enumerable.Range(0, 4).Select(rank => Mastery.Master(card, rank, profile)).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(profile.Kind, Is.EqualTo(MasteryKind.Extend));
                Assert.That(steps.Select(read), Is.EqualTo(byRank));
                foreach (var step in steps.Skip(1))
                {
                    // Only the extra grows: the move, the column, the cost and the trait stay.
                    Assert.That(step.Face.Move, Is.EqualTo(card.Face.Move), step.Name);
                    Assert.That(step.Column, Is.EqualTo(card.Column), step.Name);
                    Assert.That(step.Cost, Is.EqualTo(1), step.Name);
                    Assert.That(step.Trait, Is.EqualTo(card.Trait), step.Name);
                    Assert.That(step.Face.Power, Is.EqualTo(0), step.Name);
                    Assert.That(FocusStep.Of(step.Attributes, step.Column, step.Face), Is.EqualTo(FocusStep.None),
                        "集中 still does not grow a movement card");
                }
                // The other extras stay where they were.
                Assert.That(steps[3].Face.Guard + steps[3].Face.Draw + steps[3].Face.StaminaGain - read(steps[3]),
                    Is.EqualTo(card.Face.Guard + card.Face.Draw + card.Face.StaminaGain - read(card)));
                Assert.That(steps.Skip(1).Select(c => c.Name), Is.EqualTo(profile.RankNames));
            });
        }

        private static int IndexOf(string id)
        {
            for (int i = 0; i < CardCatalog.All.Count; i++)
            {
                if (CardCatalog.All[i].Id == id) return i;
            }
            return -1;
        }

        private static string KindWord(MasteryKind kind) => kind switch
        {
            MasteryKind.Extend => "伸び",
            MasteryKind.Lighten => "軽さ",
            MasteryKind.Reform => "型替え",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        /// <summary>A condition as the table writes it (§1.2's words).</summary>
        private static string ConditionWord(Trait trait) => trait.Condition switch
        {
            TraitCondition.Broken => "崩し後",
            TraitCondition.FirstPlay => "初手",
            TraitCondition.Finisher => "締め",
            TraitCondition.Chain => "連打",
            TraitCondition.Reserve => $"温存(残 ≥ {trait.Threshold})",
            TraitCondition.OmenIs => $"予兆({OmenWord(trait.Omen)})",
            TraitCondition.Combo => $"連動({AttributeWord(trait.Attribute)})",
            _ => throw new ArgumentOutOfRangeException(nameof(trait), trait.Condition, "The table does not loosen to this condition."),
        };

        private static string OmenWord(OmenKind? omen) => omen switch
        {
            OmenKind.Attack => "攻撃",
            OmenKind.Guard => "防御",
            OmenKind.Move => "移動",
            _ => throw new ArgumentOutOfRangeException(nameof(omen), omen, null),
        };

        private static string AttributeWord(BattleAttribute attribute) => attribute switch
        {
            BattleAttribute.Attack => "A",
            BattleAttribute.Guard => "G",
            BattleAttribute.Skill => "Sk",
            BattleAttribute.Stance => "St",
            _ => throw new ArgumentOutOfRangeException(nameof(attribute), attribute, null),
        };

        private sealed class Row
        {
            public int Number;
            public string Name = "";
            public int Column;
            public string Kind = "";
            public string[] Names = Array.Empty<string>();
            public string Conditions = "";
        }

        private static string? FindCanon()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, CanonPath);
                if (File.Exists(candidate)) return candidate;
                dir = dir.Parent;
            }
            return null;
        }

        /// <summary>
        /// The rows of the 習熟の段 section's first table: # / 名前 / 列 / 型 / 段 1 / 段 2 / 段 3 / 型替えの条件.
        /// Found by its title, not its number: v4.10 put it at §4.7 beside §4.6's record of the v4.9
        /// table (習熟の段の記録), and the cards lane renumbers it to §4.6 once the record goes.
        /// </summary>
        private static List<Row> ReadTable(string path)
        {
            var rows = new List<Row>();
            bool inside = false;
            foreach (string line in File.ReadLines(path))
            {
                if (line.StartsWith("### 4.", StringComparison.Ordinal) && line.Contains(" 習熟の段（")) { inside = true; continue; }
                if (!inside) continue;
                if (line.StartsWith("## ", StringComparison.Ordinal) || line.StartsWith("### ", StringComparison.Ordinal)) break;
                if (!line.StartsWith("|", StringComparison.Ordinal)) continue;

                string[] cells = line.Split('|').Select(c => c.Trim()).ToArray();
                if (cells.Length < 10 || !int.TryParse(cells[1], out int number)) continue;
                rows.Add(new Row
                {
                    Number = number,
                    Name = cells[2],
                    Column = int.Parse(cells[3]),
                    Kind = cells[4],
                    Names = new[] { cells[5], cells[6], cells[7] },
                    Conditions = cells[8],
                });
            }
            return rows;
        }
    }
}
