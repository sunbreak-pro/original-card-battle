// The pick after a won fight (battle_core_v4.md §3.2 「勝ったあとの二択」): one card up a 段 or one new card, never both.
// Runs under `dotnet test` (Exploration.Bridge.Tests.csproj) and in Unity's EditMode runner.
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using Depiction.Bridge;
using DungeonCore;
using InheritanceCore;
using NUnit.Framework;

namespace Exploration.Bridge.Tests
{
    public class GrowthPickTests
    {
        private static readonly MasteryPlay[] Plays =
        {
            new MasteryPlay("kesa_cut", MasteryContext.Gap),
            new MasteryPlay("overhead", MasteryContext.Gap | MasteryContext.Omen),
            new MasteryPlay("overhead", MasteryContext.Omen),
        };

        private static Expedition Fought(GameResult result, bool picks = true, ulong seed = 5)
        {
            Expedition ex = TrialTestKit.Trial(seed, picksGrowth: picks);
            EncounterBattle battle = ex.StartEncounter();
            while (!battle.Over)
            {
                BattleState state = battle.StartNext().State;
                IReadOnlyList<MasteryPlay> plays = Named(ex);
                battle.Finish(state with
                {
                    Result = result,
                    Player = state.Player with { Hp = result == GameResult.Won ? 30 : 0 },
                    PlayerHistory = state.History with { MasteryPlayList = plays },
                }, new BattleEvent[0]);
            }
            ex.Return();
            return ex;
        }

        /// <summary>The plays above on the first two cards of the deck that grow.</summary>
        private static IReadOnlyList<MasteryPlay> Named(Expedition ex)
        {
            string[] ids = Growing(ex);
            return Plays.Select(p => p with { CardId = p.CardId == "overhead" ? ids[1] : ids[0] }).ToList();
        }

        private static string[] Growing(Expedition ex) =>
            ex.Deck.Select(c => c.Def.Id).Distinct().Where(id => MasteryBook.Begin().CanRaise(id)).Take(2).ToArray();

        [Test]
        public void AWin_RaisesNothingByItself_AndOffersTheCardsPlayed_BestFirst_BesideNewCards()
        {
            Expedition ex = Fought(GameResult.Won);
            string[] ids = Growing(ex);
            Assert.That(ids.Select(ex.Mastery.RankOf), Is.All.Zero);
            Assert.That(ids.Select(ex.Mastery.TicksOf), Is.All.Zero);
            Assert.That(ex.Raises, Is.EqualTo(new[] { new RankUp(ids[1], 0, 1), new RankUp(ids[0], 0, 1) }));
            Assert.That(ex.Offer, Is.Not.Empty);
            Assert.That(ex.Offer.Intersect(ex.Owned), Is.Empty);
        }

        [Test]
        public void EverySeed_OffersNewCards_WhateverTheRewardRolled()
        {
            for (ulong seed = 1; seed <= 12; seed++) Assert.That(Fought(GameResult.Won, seed: seed).Offer, Is.Not.Empty, $"seed {seed}");
        }

        [Test]
        public void Raising_GivesUpTheNewCards()
        {
            Expedition ex = Fought(GameResult.Won);
            int owned = ex.Owned.Count;
            string id = ex.Raises[1].CardId;
            Assert.That(ex.MasteryAfterRaise(id).RankOf(id), Is.EqualTo(1));
            Assert.That(ex.Mastery.RankOf(id), Is.Zero, "looking raises nothing");
            Assert.That(ex.Raise(id), Is.True);
            Assert.That(ex.Mastery.RankOf(id), Is.EqualTo(1));
            Assert.That((ex.Raises.Count, ex.Offer.Count, ex.Owned.Count), Is.EqualTo((0, 0, owned)));
            Assert.That(ex.PendingResult, Is.Null);
            Assert.That(ex.Raise(id), Is.False, "one pick a fight");
        }

        [Test]
        public void Learning_GivesUpTheRaise_AndSoDoesTurningBothDown()
        {
            Expedition learned = Fought(GameResult.Won);
            string id = learned.Raises[0].CardId;
            Assert.That(learned.Learn(learned.Offer[0]), Is.True);
            Assert.That((learned.Raises.Count, learned.Raise(id), learned.Mastery.RankOf(id)), Is.EqualTo((0, false, 0)));

            Expedition refused = Fought(GameResult.Won);
            refused.CloseResult();
            Assert.That((refused.Raises.Count, refused.Offer.Count), Is.EqualTo((0, 0)));
        }

        [Test]
        public void TheStagsFirstDefeat_LeavesItsProof_AndTheNextLeavesNone()
        {
            Expedition Beaten(params string[] held)
            {
                Expedition ex = TrialTestKit.Trial(5, picksGrowth: true, proofs: held);
                TrialTestKit.WalkTo(ex, n => n.Kind == NodeKind.Boss);
                Assert.That(ex.ProofsWon, Is.Empty, "no other fight leaves one");
                TrialTestKit.Win(ex);
                return ex;
            }
            Expedition first = Beaten();
            Assert.That((first.ProofsWon.Single(), first.PendingResult.Proof), Is.EqualTo(("vine_crown_stag", "vine_crown_stag")));
            Expedition again = Beaten("vine_crown_stag");
            Assert.That((again.ProofsWon.Count, again.PendingResult.Proof), Is.EqualTo((0, (string)null)));
        }

        [TestCase(ProofOffer.MaxHpArg, 5, 0, ProofUse.MaxHp)]
        [TestCase(ProofOffer.MaxStaminaArg, 0, 1, ProofUse.MaxStamina)]
        public void UnderTheTimeLimit_TheProofIsExchangedAtTheRestAfterTheBoss(string arg, int hp, int stamina, ProofUse use)
        {
            Expedition ex = TrialTestKit.Trial(5, picksGrowth: true, dayAndNight: true);
            TrialTestKit.WalkTo(ex, n => n.Kind == NodeKind.Boss);
            TrialTestKit.Win(ex);
            ExplorationSession s = ex.Session;
            Assert.That(s.Act(ScreenAction.ExchangeProof, arg), Is.False, "not before the rest");
            if (ex.Offer.Count > 0) ex.Learn(ex.Offer[0]);
            else ex.CloseResult();
            Assert.That(s.Act(ScreenAction.GoToInterlude), Is.True);
            Assert.That(s.Screen().Card.Buttons.Select(b => b.Arg), Is.EqualTo(new[] { ProofOffer.MaxHpArg, ProofOffer.MaxStaminaArg }));
            (int hpBefore, int staminaBefore) = (s.State.MaxHp, s.State.MaxStamina);
            Assert.That(s.Act(ScreenAction.ExchangeProof, "other"), Is.False);
            Assert.That(s.Act(ScreenAction.ExchangeProof, arg), Is.True);
            Assert.That((s.State.MaxHp - hpBefore, s.State.MaxStamina - staminaBefore), Is.EqualTo((hp, stamina)));
            Assert.That(ex.ProofUses["vine_crown_stag"], Is.EqualTo(use));
            Assert.That(s.Act(ScreenAction.ExchangeProof, arg), Is.False, "once only");
            Assert.That(s.Screen().Card.Buttons.Select(b => b.Action), Is.EqualTo(new[] { ScreenAction.Descend }), "then the way down, and none back");
            Assert.That(s.Act(ScreenAction.Descend), Is.True);
            Assert.That((s.State.MaxHp - hpBefore, s.State.BaseMaxStamina - StaminaRules.BaseMaxStamina), Is.EqualTo((hp, stamina)));
        }

        [Test]
        public void ALoss_OffersNothing()
        {
            Expedition ex = Fought(GameResult.Lost);
            Assert.That((ex.Raises.Count, ex.Offer.Count), Is.EqualTo((0, 0)));
        }

        [Test]
        public void WithoutTheRule_TheTicksRaiseAsBefore()
        {
            Expedition ex = Fought(GameResult.Won, picks: false);
            Assert.That(ex.Raises, Is.Empty);
            Assert.That(ex.Mastery.TicksOf(Growing(ex)[1]), Is.GreaterThanOrEqualTo(3));
        }
    }
}
