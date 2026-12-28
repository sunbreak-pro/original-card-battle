// #192: every enemy of the demo, fought to the end under many seeds with random decks of the
// eighty, driven the way an unattended run is (CoreBattleSource's suggested card, else end the
// turn). A battle still going at the turn limit is a stall. The table of win rates and turns is
// printed for the PR; the balance reading of it is not asserted.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using BattleCore;
using NUnit.Framework;

namespace Depiction.Bridge.Tests
{
    public class SweepTests
    {
        /// <summary>A battle not decided by this turn is a stall (the plan's 60, 2026-09-23).</summary>
        public const int StallTurns = 60;

        public const int Seeds = 20;

        /// <summary>One battle, the way an unattended run plays it. Null when it hit the turn limit.</summary>
        public static CoreBattleSource Fight(EnemyDef enemy, List<CardInstance> deck, int seed)
        {
            var source = new CoreBattleSource(new BattleSetup(enemy, deck, DemoSession.FieldCellsFor(enemy)), seed, suggestCards: true);
            int events = 0;
            while (!source.Finished)
            {
                if (source.State.Turn > StallTurns) return null;
                if (++events > StallTurns * 60) throw new InvalidOperationException("the source stopped moving");
                if (!source.WaitingForPlayer)
                {
                    source.AdvanceAuto();
                    continue;
                }
                string card = source.SuggestedCardId;
                if (card.Length == 0)
                {
                    source.EndTurn();
                    continue;
                }
                CardFace face = DepictionText.Find(source.Frame.Hand, card);
                DepictionEvent played;
                PlayVerdict verdict = source.TryPlay(card, DepictionText.RequiredZone(face.Aim), out played);
                if (verdict != PlayVerdict.Accepted) throw new InvalidOperationException("the suggested card " + card + " was refused: " + verdict);
            }
            return source;
        }

        /// <summary>
        /// Stalls known and waiting on a fix, pinned exactly so that a new one and a fixed one both
        /// fail. Empty since #400. 歪みの根 (#363) stalled seed 3 here: from 段階 2 its omen is
        /// 枯らしの息 every phase, which kept 枯らし 2 and 疲労 1 on the player, so the recovery was
        /// 3 − 2 − 1 = 0 and, once the player's stamina was spent, neither side acted again (19 of 200
        /// seeds on v4.5). Roster v4.14 (#399) floors 枯らし at a recovery of 1, and the core follows.
        /// </summary>
        private static readonly Dictionary<string, int[]> KnownStalls = new Dictionary<string, int[]>();

        [TestCaseSource(nameof(AllIds))]
        public void EveryEnemy_UnderTwentySeeds_EndsWithoutAStall(string id)
        {
            EnemyDef enemy = Enemies.ById(id);
            var stalls = new List<int>();
            for (int seed = 1; seed <= Seeds; seed++)
            {
                List<CardInstance> deck = DeckBuilder.Random(seed * 7919 + id.Length).Build();
                CoreBattleSource source = null;
                Assert.DoesNotThrow(() => source = Fight(enemy, deck, seed), id + " seed " + seed);
                if (source == null) stalls.Add(seed);
            }
            int[] known;
            if (!KnownStalls.TryGetValue(id, out known)) known = new int[0];
            Assert.That(stalls, Is.EqualTo(known), id + ": stalled at seeds " + string.Join(", ", stalls));
        }

        /// <summary>
        /// #205's replay on a fixed deck of 29 with three stance cards, so a change to the random decks
        /// (#206) leaves it alone. Measured 2026-09-26 against 大黒蛇 セルク, seed 21, on the roster v4.4
        /// numbers (#204 cut 瘴気の儀 to 疲労 1 / 再生 1, so those two no longer climb): uncapped, the
        /// 鈍足 of 縛りの言葉 peaked at 11; capped, it stops at 4. The battle is lost at turn 15 either way.
        ///
        /// #51 replaced that 鈍足, which stood in for 呪縛, with 呪縛 itself, which 縛りの言葉 does not
        /// put on again while it remains (roster §4.3). The replay now holds that the words セルク puts
        /// on never grow: 呪縛 stays at 2, 瘴気纏い at 1, and nothing climbs past the cap.
        ///
        /// Since roster v4.15 (#396, #446) セルク's gap-0 branch opens with 鎌首の打ち込み instead of
        /// 払いのけ, so this player is no longer thrown back to gap 2: it fights from gap 1, where every
        /// 縛りの言葉 misses (2〜4), and 呪縛 never lands. The line is held as "2 at most"; that the word
        /// lands with 2 and is not put on again while it remains is pinned in BattleCore.Tests by
        /// Binding_FromTheBindingWord_LastsTheNextPlayerTurnOnly and
        /// TheBindingWord_IsNotTakenWhileBindingRemains_AndComesBackEveryOtherPhase.
        ///
        /// Swordsman cards v4.11 (#898) dropped 深い呼吸, 旋風斬り and 咄嗟の受け; 低い構え, 三日月斬り and 受け太刀
        /// take their places at the same attribute and cost, so the deck stays 29 with the same three stances.
        /// </summary>
        public const string ReplayDeck =
            "overhead:1,flat_strike:1,reach_thrust:1,brace:1,iron_block:2,low_guard:1,first_aid:1,observe:1," +
            "back_leap:1,slide_step:1,stone_throw:2,guard_thrust:1,twist_away:1,abyss_stance:1,line_lash:1,bulwark:2," +
            "crescent_cut:1,riposte_guard:1,deflect:1,pommel_strike:1,keen_eye:1,resolve:1,gale_thrust:2,anchor_stance:1,vital_thrust:1";

        [Test]
        public void TheIssuesReplay_MiasmaPriestSeed21_PutsWordsThatDoNotGrow()
        {
            // Load gives an empty deck for an id the catalog no longer knows, and an empty deck still
            // passes every line below, so the deck itself is pinned first (#898).
            List<CardInstance> deck = DeckBuilder.Load(ReplayDeck).Build();
            Assert.That(deck, Has.Count.EqualTo(29), "the replay deck reads in full");
            Assert.That(deck.Where(c => Cards.IsStanceCard(c.Def)).Select(c => c.Def.Id).Distinct(),
                Is.EquivalentTo(new[] { "abyss_stance", "keen_eye", "anchor_stance" }), "the replay deck's three stances");

            CoreBattleSource source = Fight(Enemies.MiasmaPriest, deck, 21);
            Assert.That(source, Is.Not.Null, "the replay ends without a stall");

            List<StatusApplied> applied = source.History.OfType<StatusApplied>().ToList();
            int Peak(Actor target, StatusKind kind) =>
                applied.Where(a => a.Target == target && a.Kind == kind).Select(a => a.StacksAfter).DefaultIfEmpty(0).Max();

            Assert.Multiple(() =>
            {
                Assert.That(applied.Where(a => Statuses.DecayOf(a.Kind) == StatusDecay.OnTurn).Max(a => a.StacksAfter),
                    Is.LessThanOrEqualTo(Constants.TurnDecayStackMax), "no turn word climbs past the cap");
                Assert.That(Peak(Actor.Player, StatusKind.Slow), Is.EqualTo(0), "セルク puts no 鈍足 on any more");
                Assert.That(Peak(Actor.Player, StatusKind.Binding), Is.LessThanOrEqualTo(2), "呪縛 2 at most, never put on again while it remains");
                Assert.That(Peak(Actor.Player, StatusKind.MiasmaShroud), Is.InRange(1, Statuses.BossWordStackMax), "瘴気纏い");
                Assert.That(Peak(Actor.Player, StatusKind.Fatigue), Is.LessThanOrEqualTo(Constants.TurnDecayStackMax), "疲労");
                Assert.That(Peak(Actor.Enemy, StatusKind.Regen), Is.LessThanOrEqualTo(Constants.TurnDecayStackMax), "the priest's 再生");
            });
        }

        [Test, Explicit("prints the table for the #192 PR; slow")]
        public void PrintTheTable()
        {
            var text = new StringBuilder();
            text.AppendLine("| 敵 | 階級 | 勝ち | 負け | 詰まり | 勝率 | 平均ターン | 最長 |");
            text.AppendLine("| --- | --- | --: | --: | --: | --: | --: | --: |");
            foreach (EnemyDef enemy in Enemies.All)
            {
                int won = 0, lost = 0, stalled = 0, longest = 0;
                var turns = new List<int>();
                for (int seed = 1; seed <= Seeds; seed++)
                {
                    CoreBattleSource source = Fight(enemy, DeckBuilder.Random(seed * 7919 + enemy.Id.Length).Build(), seed);
                    if (source == null)
                    {
                        stalled++;
                        continue;
                    }
                    if (source.State.Result == GameResult.Won) won++;
                    else lost++;
                    turns.Add(source.State.Turn);
                    longest = Math.Max(longest, source.State.Turn);
                }
                string rank = enemy.Rank == EnemyRank.Boss ? "ボス" : enemy.Rank == EnemyRank.Elite ? "精鋭" : "通常";
                double rate = 100.0 * won / Seeds;
                string average = turns.Count == 0 ? "—" : turns.Average().ToString("0.0", CultureInfo.InvariantCulture);
                text.AppendLine("| " + enemy.Name + " | " + rank + " | " + won + " | " + lost + " | " + stalled + " | "
                    + rate.ToString("0", CultureInfo.InvariantCulture) + "% | " + average + " | " + longest + " |");
            }
            TestContext.Out.WriteLine(text.ToString());
        }

        private static IEnumerable<string> AllIds()
        {
            return Enemies.All.Select(e => e.Id);
        }
    }
}
