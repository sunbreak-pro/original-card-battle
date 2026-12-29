// #625: the rest of a won encounter's reward (encounters_and_rewards_v4.md §4.2 / §4.3) — three cards
// from the layer's pile to pick one from, consumables and pages — drawn from the exploration's seed.
// Runs under `dotnet test` (Exploration.Bridge.Tests.csproj) and in Unity's EditMode runner.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using DungeonContent;
using DungeonCore;
using NUnit.Framework;

namespace Exploration.Bridge.Tests
{
    public class RewardTests
    {
        private const int Draws = 4000;

        // ---- 通常戦闘 ----

        [Test]
        public void ANormalBattle_DropsOneOfCardConsumableOrPage_AtTheLayersChances()
        {
            for (int layer = 1; layer <= 6; layer++)
            {
                (int card, int consumable, int page) = BattleRewards.NormalChances(layer);
                Assert.That(card + consumable + page, Is.EqualTo(100), $"layer {layer}");
                int cards = 0, consumables = 0, pages = 0;
                var rng = new DungeonCore.SeededRng((ulong)layer);
                for (int i = 0; i < Draws; i++)
                {
                    BattleReward reward = Roll(NodeKind.Battle, layer, Normal(), rng);
                    int parts = (reward.CardChoices.Count > 0 ? 1 : 0) + reward.Consumables.Count + reward.Pages;
                    Assert.That(parts, Is.EqualTo(1), $"layer {layer}: one of the three");
                    if (reward.CardChoices.Count > 0) cards++;
                    if (reward.Consumables.Count > 0) consumables++;
                    if (reward.Pages > 0) pages++;
                }
                Assert.Multiple(() =>
                {
                    Assert.That(Percent(cards), Is.EqualTo(card).Within(3), $"layer {layer}: card");
                    Assert.That(Percent(consumables), Is.EqualTo(consumable).Within(3), $"layer {layer}: consumable");
                    Assert.That(Percent(pages), Is.EqualTo(page).Within(3), $"layer {layer}: page");
                });
            }
        }

        [Test]
        public void ANormalBattlesRoll_SplitsAtTheTablesEdges()
        {
            // Layer 2 is 35 / 60 / 5: a roll of 34 is a card, 35 a consumable, 94 a consumable, 95 a page.
            Assert.Multiple(() =>
            {
                Assert.That(Roll(NodeKind.Battle, 2, Normal(), new Fixed(0.34)).CardChoices, Is.Not.Empty);
                Assert.That(Roll(NodeKind.Battle, 2, Normal(), new Fixed(0.35)).Consumables, Is.Not.Empty);
                Assert.That(Roll(NodeKind.Battle, 2, Normal(), new Fixed(0.94)).Consumables, Is.Not.Empty);
                Assert.That(Roll(NodeKind.Battle, 2, Normal(), new Fixed(0.95)).Pages, Is.EqualTo(1));
                Assert.That(Roll(NodeKind.Battle, 1, Normal(), new Fixed(0.999)).Pages, Is.EqualTo(0), "layer 1 drops no page");
            });
        }

        [Test]
        public void TheLastLayersBattle_AlwaysDropsAPage_AndACardHalfTheTime()
        {
            int cards = 0;
            var rng = new DungeonCore.SeededRng(7UL);
            for (int i = 0; i < Draws; i++)
            {
                BattleReward reward = Roll(NodeKind.Battle, 7, Normal(), rng);
                Assert.That(reward.Pages, Is.EqualTo(1));
                Assert.That(reward.Consumables, Is.Empty, "layer 7 drops no consumable");
                if (reward.CardChoices.Count > 0) cards++;
            }
            Assert.That(Percent(cards), Is.EqualTo(BattleRewards.LastLayerCardPercent).Within(3));
        }

        [Test]
        public void TheSameSeed_DrawsTheSameReward()
        {
            BattleReward a = Roll(NodeKind.Battle, 5, Normal(), new DungeonCore.SeededRng(42UL));
            BattleReward b = Roll(NodeKind.Battle, 5, Normal(), new DungeonCore.SeededRng(42UL));
            Assert.That(b.CardChoices, Is.EqualTo(a.CardChoices));
            Assert.That(b.Consumables, Is.EqualTo(a.Consumables));
            Assert.That(b.Pages, Is.EqualTo(a.Pages));
        }

        // ---- 精鋭 ----

        [Test]
        public void ARealElite_GivesItsOfferAndAConsumable_NotAPileCard()
        {
            var elite = Single("pack_alpha", standIn: false);
            UniqueCardReward unique = UniqueCards.For(NodeKind.Elite, elite, new HashSet<string>());
            BattleReward reward = BattleRewards.Roll(NodeKind.Elite, 7, elite, unique, new HashSet<string>(), new DungeonCore.SeededRng(1UL));
            Assert.Multiple(() =>
            {
                Assert.That(unique.Offered, Is.EqualTo(UniqueCards.OfElite("pack_alpha")));
                Assert.That(reward.CardChoices, Is.Empty, "the elite's two cards are the card");
                Assert.That(reward.Consumables.Count, Is.EqualTo(1));
                Assert.That(reward.Pages, Is.EqualTo(1), "layer 7's elite always drops a page");
            });
        }

        [Test]
        public void AStandInElite_OrARealOneWhoseCardsAreOwned_GivesThreeCardsFromThePile()
        {
            var owned = new HashSet<string>(UniqueCards.OfElite("polearm_unyielding"));
            var real = Single("polearm_unyielding", standIn: false);
            BattleReward fromReal = BattleRewards.Roll(
                NodeKind.Elite, 5, real, UniqueCards.For(NodeKind.Elite, real, owned), owned, new DungeonCore.SeededRng(1UL));
            BattleReward fromStandIn = Roll(NodeKind.Elite, 1, Chain("polearm_warped", "shadow_hound"), new DungeonCore.SeededRng(1UL));
            Assert.Multiple(() =>
            {
                // Layer 5's pile holds two since v4.11 dropped #70 (#898); layer 4's pile fills the third.
                Assert.That(fromReal.CardChoices.Take(2), Is.EquivalentTo(CardPile.Of(5)));
                Assert.That(fromReal.CardChoices.Count, Is.EqualTo(CardPile.Choices));
                Assert.That(CardPile.Of(4), Does.Contain(fromReal.CardChoices[2]));
                Assert.That(fromReal.Consumables.Count, Is.EqualTo(1));
                Assert.That(fromStandIn.CardChoices, Is.SubsetOf(CardPile.Of(1)).And.Count.EqualTo(CardPile.Choices));
                Assert.That(fromStandIn.Consumables.Count, Is.EqualTo(1));
                Assert.That(fromStandIn.Pages, Is.EqualTo(0), "layer 1's elite drops no page");
            });
        }

        // ---- 階層ボス ----

        [Test]
        public void TheBosses_AddWhatTheirRowOfTheTableSays()
        {
            BattleReward real = Roll(NodeKind.Boss, 3, Single("miasma_priest", standIn: false), new DungeonCore.SeededRng(1UL));
            BattleReward eliteStandIn = Roll(NodeKind.Boss, 4, Single("armored_warden", standIn: true), new DungeonCore.SeededRng(1UL));
            // 蔓冠の大鹿 has no cards of its own yet, so it pays the row its stand-in did.
            Assert.That(Roll(NodeKind.Boss, 1, Single("vine_crown_stag", standIn: false), new Fixed(0.0)).CardChoices, Is.SubsetOf(CardPile.Of(1)).And.Count.EqualTo(CardPile.Choices));
            BattleReward normalStandIn = Roll(NodeKind.Boss, 1, Single("shadow_hound", standIn: true), new Fixed(0.0));
            Assert.Multiple(() =>
            {
                Assert.That(real.CardChoices, Is.Empty);
                Assert.That(real.Consumables, Is.Empty);
                Assert.That(real.Pages, Is.EqualTo(1), "a real boss: its three cards and a rare page");

                Assert.That(eliteStandIn.CardChoices, Is.Empty, "it teaches the elite's cards instead");
                Assert.That(eliteStandIn.Consumables.Count, Is.EqualTo(1));
                Assert.That(eliteStandIn.Pages, Is.EqualTo(1));

                Assert.That(normalStandIn.CardChoices, Is.SubsetOf(CardPile.Of(1)).And.Count.EqualTo(CardPile.Choices));
                Assert.That(normalStandIn.Consumables.Count, Is.EqualTo(1));
                Assert.That(normalStandIn.Pages, Is.EqualTo(1), "a 50% page that the roll 0 lands");
            });
        }

        // ---- 札の山 ----

        [Test]
        public void ThePile_FollowsTheCardTable()
        {
            Assert.Multiple(() =>
            {
                Assert.That(CardPile.Of(1), Is.EqualTo(new[] { CardCatalog.ShieldPush.Id, CardCatalog.LeapBack.Id, CardCatalog.MowDown.Id, CardCatalog.BloodGale.Id, CardCatalog.WashBack.Id, CardCatalog.ThrustAway.Id }), "#58 / #60 / #86〜#89");
                Assert.That(CardPile.Of(7).Last(), Is.EqualTo(CardCatalog.ShadowLunge.Id), "#79");
                Assert.That(Enumerable.Range(1, 7).SelectMany(CardPile.Of).Count(), Is.EqualTo(23), "#58〜#79 less #59 / #62 / #65 / #70, and #86〜#90");
            });
        }

        // swordsman_cards_v4.md §3 (v4.11, #830): 探索の発見 — layers 1〜5 took three cards each in number order
        // and layer 6 four; v4.10 dropped #65 (layer 3) and #80 (layer 7), v4.11 #59 (layer 1), #62 (layer 2) and #70
        // (layer 5), and #84 背水の陣 joins layer 7 with #826.
        // v4.18 added #86〜#90, and v4.19 put all but #90 (layer 2) in layer 1. Written out by card, so a layer's pile that moves in BattleRewards fails here.
        [Test]
        public void ThePile_HoldsTheCardsOfEveryLayer()
        {
            Assert.Multiple(() =>
            {
                Assert.That(CardPile.Of(1), Is.EqualTo(new[] { CardCatalog.ShieldPush.Id, CardCatalog.LeapBack.Id, CardCatalog.MowDown.Id, CardCatalog.BloodGale.Id, CardCatalog.WashBack.Id, CardCatalog.ThrustAway.Id }), "layer 1: #58 / #60 / #86〜#89");
                Assert.That(CardPile.Of(2), Is.EqualTo(new[] { CardCatalog.RisingCut.Id, CardCatalog.DashIn.Id, CardCatalog.KickAway.Id }), "layer 2: #61 / #63 / #90");
                Assert.That(CardPile.Of(3), Is.EqualTo(new[] { CardCatalog.GuardWalk.Id, CardCatalog.CalmGuard.Id }), "layer 3: #64 / #66");
                Assert.That(CardPile.Of(4), Is.EqualTo(new[] { CardCatalog.Deflect.Id, CardCatalog.CrescentCut.Id, CardCatalog.PommelStrike.Id }), "layer 4: #67〜#69");
                Assert.That(CardPile.Of(5), Is.EqualTo(new[] { CardCatalog.KeenEye.Id, CardCatalog.Resolve.Id }), "layer 5: #71 / #72");
                Assert.That(CardPile.Of(6), Is.EqualTo(new[] { CardCatalog.GaleThrust.Id, CardCatalog.AnchorStance.Id, CardCatalog.VitalThrust.Id, CardCatalog.EvadeCut.Id }), "layer 6: #73〜#76");
                Assert.That(CardPile.Of(7), Is.EqualTo(new[] { CardCatalog.BloodDance.Id, CardCatalog.WolfStance.Id, CardCatalog.ShadowLunge.Id }), "layer 7: #77〜#79");
            });
        }

        [Test]
        public void ThePile_DealsTheLayersOwnCardsFirst_ThenTheShallowerLayers()
        {
            // Layer 4 holds three cards; all but the last are owned.
            var owned = new HashSet<string>(CardPile.Of(4).Take(2));
            IReadOnlyList<string> dealt = CardPile.Deal(4, owned, new DungeonCore.SeededRng(9UL));
            Assert.That(dealt.Count, Is.EqualTo(CardPile.Choices));
            Assert.That(dealt[0], Is.EqualTo(CardPile.Of(4)[2]), "the one card layer 4 has left");
            Assert.That(dealt.Skip(1).All(CardPile.Of(3).Contains), Is.True, "layer 3 fills the rest");
            Assert.That(dealt.Distinct().Count(), Is.EqualTo(dealt.Count));
        }

        [Test]
        public void Layer1sChest_TeachesEightCardsTheFirstBundleLacks_AndNoFightDealsTheThreeOfItsOwn()
        {
            string[] own =
            {
                CardCatalog.ByNumber(19)!.Id, CardCatalog.ByNumber(30)!.Id,
                CardCatalog.ByNumber(31)!.Id,
            };
            var starter = new HashSet<string>(Expedition.InitialKinds);
            var chest = new HashSet<string>();
            var fight = new HashSet<string>();
            for (ulong seed = 1; seed <= 200; seed++)
            {
                IReadOnlyList<string> dealt = CardPile.DealChest(1, starter, new DungeonCore.SeededRng(seed));
                Assert.That(dealt.Distinct().Count(), Is.EqualTo(CardPile.Choices));
                chest.UnionWith(dealt);
                fight.UnionWith(CardPile.Deal(1, starter, new DungeonCore.SeededRng(seed)));
            }
            string[] pile = { CardCatalog.ShieldPush.Id, CardCatalog.MowDown.Id, CardCatalog.BloodGale.Id, CardCatalog.WashBack.Id, CardCatalog.ThrustAway.Id };
            Assert.That(chest, Is.EquivalentTo(own.Concat(pile)));
            Assert.That(fight, Is.EquivalentTo(pile));
            Assert.That(Enumerable.Range(1, 7).SelectMany(CardPile.Of).Intersect(own), Is.Empty);
        }

        [Test]
        public void ASpentPile_TurnsTheCardIntoAConsumable()
        {
            var owned = new HashSet<string>(Enumerable.Range(1, 2).SelectMany(CardPile.Of));
            Assert.That(CardPile.Deal(2, owned, new DungeonCore.SeededRng(1UL)), Is.Empty);

            BattleReward reward = BattleRewards.Roll(NodeKind.Battle, 2, Normal(), UniqueCardReward.None, owned, new Fixed(0.0));
            Assert.That(reward.CardChoices, Is.Empty);
            Assert.That(reward.Consumables.Count, Is.EqualTo(1));
        }

        // ---- 消耗品 ----

        [Test]
        public void TheConsumables_FollowTheLayersWeights()
        {
            for (int layer = 1; layer <= 7; layer++)
            {
                Assert.That(BattleRewards.ConsumableIds.Sum(id => BattleRewards.WeightOf(id, layer)), Is.EqualTo(100), $"layer {layer}");
                var counts = BattleRewards.ConsumableIds.ToDictionary(id => id, _ => 0);
                var rng = new DungeonCore.SeededRng((ulong)(100 + layer));
                for (int i = 0; i < Draws; i++) counts[BattleRewards.DrawConsumable(layer, rng)]++;
                foreach (string id in BattleRewards.ConsumableIds)
                {
                    Assert.That(Percent(counts[id]), Is.EqualTo(BattleRewards.WeightOf(id, layer)).Within(3), $"layer {layer}: {id}");
                }
            }
            Assert.That(BattleRewards.WeightOf("shirube_no_ishi", 7), Is.EqualTo(0), "§4.3: no 標の石 on layer 7");
        }

        [Test]
        public void EveryConsumableTheTableNames_IsInTheCatalogue()
        {
            Assert.That(BattleRewards.ConsumableIds, Is.EquivalentTo(ItemCatalogue.Consumables.Select(c => c.Id)));
        }

        // ---- which kinds pay (#723): NodeKind.IsCombat decides, in one place ----

        [Test]
        public void EveryKindThatHoldsAFight_HasARewardRow()
        {
            foreach (NodeKind kind in Enum.GetValues(typeof(NodeKind)).Cast<NodeKind>().Where(k => k.IsCombat()))
            {
                Assert.DoesNotThrow(() => Roll(kind, 2, Normal(), new DungeonCore.SeededRng(1UL)), kind.ToString());
            }
        }

        [Test]
        public void AKindThatHoldsNoFight_PaysNothing_AndDrawsNothing()
        {
            foreach (NodeKind kind in Enum.GetValues(typeof(NodeKind)).Cast<NodeKind>().Where(k => !k.IsCombat()))
            {
                var owned = new HashSet<string>();
                BattleReward reward = BattleRewards.Roll(kind, 2, Normal(), UniqueCardReward.None, owned, new NoDraw());
                Assert.That(reward, Is.SameAs(BattleReward.None), kind.ToString());
            }
        }

        [Test]
        public void AFightOnAKindWithNoRewardRow_Throws()
        {
            var owned = new HashSet<string>();
            Assert.Throws<InvalidOperationException>(() =>
                BattleRewards.RollCombat(NodeKind.Trace, 2, Normal(), UniqueCardReward.None, owned, new DungeonCore.SeededRng(1UL)));
        }

        // ---- helpers ----

        private static double Percent(int count) => count * 100.0 / Draws;

        private static Encounter Normal() => Single("polearm_warped", standIn: false);

        private static Encounter Single(string id, bool standIn) => new Encounter(new[] { new Fight(new[] { id }) }, standIn);

        private static Encounter Chain(params string[] ids) => new Encounter(ids.Select(id => new Fight(new[] { id })).ToList(), isStandIn: true);

        private static BattleReward Roll(NodeKind kind, int layer, Encounter encounter, DungeonCore.IRng rng)
        {
            var owned = new HashSet<string>();
            return BattleRewards.Roll(kind, layer, encounter, UniqueCards.For(kind, encounter, owned), owned, rng);
        }

        /// <summary>Fails the test if anything is drawn from it.</summary>
        private sealed class NoDraw : DungeonCore.IRng
        {
            public double NextDouble() => throw new InvalidOperationException("nothing should be drawn");
        }

        /// <summary>Always draws the same value, to land a roll on a table's edge.</summary>
        private sealed class Fixed : DungeonCore.IRng
        {
            private readonly double _value;

            public Fixed(double value) => _value = value;

            public double NextDouble() => _value;
        }
    }
}
