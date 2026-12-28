// The deck the demo's deck screen builds (#190): §8's limits, the filters and pages, the presets,
// the saved string, and the battle a built deck starts.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using NUnit.Framework;

namespace Depiction.Bridge.Tests
{
    public class DeckBuilderTests
    {
        private static DeckBuilder Filled(int count)
        {
            // Two copies of each kind in canon order, so any count up to 135 is reachable (the stance
            // cards stop at three).
            var deck = new DeckBuilder();
            int i = 0;
            while (deck.Total < count)
            {
                deck.Add(CardCatalog.All[i % CardCatalog.All.Count].Id);
                i++;
            }
            return deck;
        }

        // ---- §8 ----

        [Test]
        public void NineteenCards_CannotFight_TwentyAndFortyCan()
        {
            Assert.Multiple(() =>
            {
                Assert.That(Filled(19).IsValid, Is.False);
                Assert.That(Filled(19).Validate().Errors.Single(), Does.Contain("minimum is 20"));
                Assert.That(Filled(19).StatusText, Is.EqualTo("19 枚です。あと 1 枚入れると戦えます"));
                Assert.That(Filled(20).IsValid, Is.True);
                Assert.That(Filled(40).IsValid, Is.True);
                Assert.That(Filled(40).StatusText, Is.EqualTo("40 枚です。20〜40 枚、1 種 3 枚を満たしています"));
            });
        }

        [Test]
        public void TheFortyFirstCard_IsRefused()
        {
            var deck = Filled(40);
            // Not a stance card: Filled(40) already holds three, and that alone would refuse it.
            string next = CardCatalog.All.First(c => deck.CountOf(c.Id) == 0 && !Cards.IsStanceCard(c)).Id;
            Assert.Multiple(() =>
            {
                Assert.That(deck.CanAdd(next), Is.False);
                Assert.That(deck.Add(next), Is.False);
                Assert.That(deck.Total, Is.EqualTo(40));
            });
        }

        [Test]
        public void TheFourthCopy_IsRefused_AndAnUnknownIdToo()
        {
            var deck = new DeckBuilder();
            for (int i = 0; i < 3; i++) Assert.That(deck.Add("side_sweep"), Is.True);
            Assert.Multiple(() =>
            {
                Assert.That(deck.Add("side_sweep"), Is.False);
                Assert.That(deck.CountOf("side_sweep"), Is.EqualTo(3));
                Assert.That(deck.CountText("side_sweep"), Is.EqualTo("×3"));
                Assert.That(deck.Add("nothing"), Is.False);
                Assert.That(deck.Add(null), Is.False);
            });
        }

        [Test]
        public void StanceCards_HaveNoCap_OnlyTheThreeOfAKindHolds()
        {
            // §4 (v4.4): the three-card cap of §19.6 S15 is gone. Ten stance cards across four kinds go in;
            // a fourth copy of one kind is still refused, and so is the second of the starter's two stances (#1038).
            var deck = new DeckBuilder();
            foreach (string id in new[] { "water_stance", "water_stance", "water_stance", "keen_eye", "keen_eye", "keen_eye", "root_bind", "root_bind", "root_bind", "anchor_stance" })
            {
                Assert.That(deck.Add(id), Is.True, id);
            }
            Assert.Multiple(() =>
            {
                Assert.That(deck.StanceCount, Is.EqualTo(10));
                Assert.That(deck.CanAdd("water_stance"), Is.False, "a fourth copy of one kind");
                Assert.That(deck.CanAdd("iron_wall"), Is.False, "the other starter stance");
                Assert.That(deck.RefusalOf("iron_wall"), Is.EqualTo("スタンスは 1 種だけ入れられます。「水の構え」を外すと入れられます"));
                Assert.That(deck.RefusalOf("water_stance"), Is.EqualTo(""), "a fourth copy has no line to print");
                Assert.That(deck.CanAdd("priest_prayer"), Is.True, "another stance kind");
                Assert.That(deck.CanAdd("side_sweep"), Is.True);
            });
        }

        [Test]
        public void TheRandomPreset_IsAlwaysALegalDeck_AtEverySize()
        {
            foreach (int size in new[] { Constants.DeckMin, DeckBuilder.RandomDefaultSize, Constants.DeckMax })
            {
                for (int seed = 0; seed < 1000; seed++)
                {
                    var deck = DeckBuilder.Random(seed, size);
                    Assert.That(deck.Total, Is.EqualTo(size), "seed " + seed + " size " + size);
                    Assert.That(deck.IsValid, Is.True, "seed " + seed + " size " + size);
                    Assert.That(deck.StanceCount, Is.EqualTo(deck.Build().Count(c => Cards.IsStanceCard(c.Def))), "seed " + seed + " size " + size);
                }
            }
        }

        [Test]
        public void ASavedDeckWithManyStanceCards_LoadsWholeNow()
        {
            // Four stance cards in a saved deck were refused while the cap stood (§19.6 S15); now they load.
            Assert.That(DeckBuilder.Load("water_stance:2,keen_eye:2").Total, Is.EqualTo(4));
        }

        [Test]
        public void Removing_TakesOneCopy_AndNothingFromAnEmptyKind()
        {
            var deck = new DeckBuilder();
            deck.Add("side_sweep");
            deck.Add("side_sweep");
            Assert.Multiple(() =>
            {
                Assert.That(deck.Remove("side_sweep"), Is.True);
                Assert.That(deck.CountOf("side_sweep"), Is.EqualTo(1));
                Assert.That(deck.Remove("kesa_cut"), Is.False);
                Assert.That(deck.Remove("side_sweep"), Is.True);
                Assert.That(deck.CountText("side_sweep"), Is.EqualTo(""));
            });
        }

        [Test]
        public void TheBuiltDeck_IsInCanonOrder_WithUniqueInstanceIds()
        {
            var deck = new DeckBuilder();
            deck.Add("kesa_cut");
            deck.Add("side_sweep");
            deck.Add("kesa_cut");
            Assert.That(deck.Build().Select(c => c.InstanceId), Is.EqualTo(new[] { "kesa_cut-0", "kesa_cut-1", "side_sweep-0" }));
            Assert.That(deck.DeckLines(), Is.EqualTo(new[] { "袈裟斬り ×2", "横薙ぎ ×1" }));
        }

        // ---- filters and pages ----

        [TestCase(BattleAttribute.None, 0, 64)]
        [TestCase(BattleAttribute.Attack, 0, 25)]
        [TestCase(BattleAttribute.Guard, 0, 17)]
        [TestCase(BattleAttribute.Skill, 0, 9)]
        [TestCase(BattleAttribute.Stance, 0, 13)]
        [TestCase(BattleAttribute.None, 1, 19)]
        [TestCase(BattleAttribute.None, 2, 26)]
        [TestCase(BattleAttribute.None, 3, 18)]
        public void AFilter_KeepsTheCardsCountedAsTheAttribute_AndTheCost(BattleAttribute attribute, int cost, int kept)
        {
            // swordsman_cards_v4 v4.11 §4.1 / §4.4, folded by battle_core_v4 §2.1: 攻撃 25 / 防御 17 / スキル 9 /
            // スタンス 13, costs 19 / 26 / 18 (and #85 覚醒 at 4).
            var filter = new DeckFilter { Attribute = attribute, Cost = cost };
            List<CardDef> cards = new DeckBuilder().Filter(filter);
            Assert.That(cards, Has.Count.EqualTo(kept));
            Assert.That(cards.All(filter.Keeps), Is.True);
        }

        [Test]
        public void ThePages_CoverTheFilteredList_AndClampTheIndex()
        {
            var deck = new DeckBuilder();
            DeckPage first = deck.Page(DeckFilter.All, 0, 20);
            DeckPage last = deck.Page(DeckFilter.All, 99, 20);
            DeckPage before = deck.Page(DeckFilter.All, -3, 20);
            var all = Enumerable.Range(0, 4).SelectMany(p => deck.Page(DeckFilter.All, p, 20).Cards).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(first.Count, Is.EqualTo(4));
                Assert.That(first.Text, Is.EqualTo("1 / 4 ページ（64 種）"));
                Assert.That(last.Index, Is.EqualTo(3));
                Assert.That(before.Index, Is.EqualTo(0));
                Assert.That(all, Is.EqualTo(CardCatalog.All));
                Assert.That(deck.Page(new DeckFilter { Attribute = BattleAttribute.Stance }, 0, 20).Text, Is.EqualTo("1 / 1 ページ（13 種）"));
            });
        }

        [Test]
        public void TheCardText_IsTheBridgesWords()
        {
            // #1038 took the traits off the starter cards; the trait's line is read on a copy that keeps the one the table lists.
            List<string> lines = DeckBuilder.DetailOf(CardCatalog.KesaCut with { Trait = CardCatalog.StarterTableTraits["kesa_cut"] });
            Assert.Multiple(() =>
            {
                Assert.That(DeckBuilder.LineOf(CardCatalog.BoarRush), Is.EqualTo("猪突猛進　コスト 3　攻撃"));
                Assert.That(lines, Is.EqualTo(new[]
                {
                    "袈裟斬り", "コスト 2　攻撃　届く間合い 0〜1", "敵に 15 ダメージ。", "特性: 間合い0 +5", "「肩口から斬り下ろす」",
                }));
                Assert.That(DeckBuilder.DetailOf(CardCatalog.SideSweep)[3], Is.EqualTo("特性: なし（素直な札）"));
                Assert.That(DeckBuilder.DetailOf(CardCatalog.KesaCut)[3], Is.EqualTo("特性: なし"), "a starter card, not a 素直 one");
                Assert.That(DeckBuilder.DetailOf(CardCatalog.Brace)[1], Is.EqualTo("コスト 2　防御　自分向き"));
                Assert.That(CardCatalog.All.All(c => DeckBuilder.DetailOf(c).All(l => l.Length > 0)), Is.True);
            });
        }

        // ---- presets ----

        [Test]
        public void ThePrototypePreset_IsTheSlicesTenKindsTimesTwo()
        {
            var deck = DeckBuilder.Prototype();
            Assert.That(deck.Total, Is.EqualTo(20));
            Assert.That(deck.IsValid, Is.True);
            Assert.That(deck.Build().Select(c => c.Def.Id).Distinct(), Is.EquivalentTo(PrototypeDeck.Kinds.Select(k => k.Id)));
        }

        [Test]
        public void TheStarterPreset_IsTheStarterDeck_AndOpensWholeOnTheStartersKinds()
        {
            // #1038: the first expedition's default deck, on a builder that owns only the starter's eleven.
            List<string> owned = DeckBuilder.WithStarterKinds(CardCatalog.Starter.Select(d => d.Id));
            DeckBuilder deck = DeckBuilder.Starter().WithOwned(owned);
            Assert.Multiple(() =>
            {
                Assert.That(owned, Is.EqualTo(CardCatalog.Starter.Select(d => d.Id)), "the starter deck adds no kind of its own");
                Assert.That(DeckBuilder.WithStarterKinds(null), Is.EqualTo(StarterDeck.Kinds.Select(d => d.Id)));
                Assert.That(deck.Total, Is.EqualTo(20));
                Assert.That(deck.IsValid, Is.True, string.Join(" / ", deck.Validate().Errors));
                Assert.That(deck.Build().Select(c => c.InstanceId), Is.EquivalentTo(StarterDeck.Build().Select(c => c.InstanceId)));
                Assert.That(DeckBuilder.Starter(DeckLimits.Default.With(deckMax: 45)).Limits.DeckMax, Is.EqualTo(45), "the builder's limits");
            });
        }

        [Test]
        public void TheRandomPreset_AlwaysPasses_AndCanAlwaysClose()
        {
            // #196: every random deck holds a card that closes from gap 3 and three that step forward.
            for (int seed = 0; seed < 300; seed++)
            {
                var deck = DeckBuilder.Random(seed);
                string at = "seed " + seed;
                Assert.That(deck.Total, Is.EqualTo(DeckBuilder.RandomDefaultSize), at);
                Assert.That(deck.IsValid, Is.True, at + ": " + string.Join(" / ", deck.Validate().Errors));
                Assert.That(deck.CountIn(DeckBuilder.Closers), Is.GreaterThanOrEqualTo(1), at);
                Assert.That(deck.CountIn(DeckBuilder.Forward), Is.GreaterThanOrEqualTo(DeckBuilder.RandomForwardMin), at);
            }
            Assert.That(DeckBuilder.Random(7).Save(), Is.EqualTo(DeckBuilder.Random(7).Save()), "the seed fixes it");
            Assert.That(DeckBuilder.Random(1, 5).Total, Is.EqualTo(20), "clamped to §8");
            Assert.That(DeckBuilder.Random(1, 99).Total, Is.EqualTo(40));
            // v4.5 (#352): 猪突猛進 reaches 1〜3 and moves 前へ 2, so it closes from gap 3 too.
            Assert.That(DeckBuilder.Closers.Select(c => c.Id), Is.EquivalentTo(new[] { "boar_rush", "dash_in", "gale_thrust" }));
        }

        // ---- the saved string ----

        [Test]
        public void TheSavedString_RoundTrips()
        {
            var deck = DeckBuilder.Random(42, 33);
            string saved = deck.Save();
            var loaded = DeckBuilder.Load(saved);
            Assert.Multiple(() =>
            {
                Assert.That(loaded.Save(), Is.EqualTo(saved));
                Assert.That(loaded.Build().Select(c => c.InstanceId), Is.EqualTo(deck.Build().Select(c => c.InstanceId)));
                Assert.That(DeckBuilder.Prototype().Save(), Does.StartWith("kesa_cut:2,side_sweep:2,"));
            });
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("side_sweep:2,nothing:1")]
        [TestCase("side_sweep:4")]
        [TestCase("side_sweep:0")]
        [TestCase("side_sweep:-1")]
        [TestCase("side_sweep")]
        [TestCase("side_sweep:2:1")]
        [TestCase("side_sweep:2,side_sweep:1")]
        [TestCase("side_sweep:two")]
        [TestCase("<garbage>")]
        [TestCase("side_sweep:2,,kesa_cut:1")]
        public void ABrokenString_GivesAnEmptyDeck(string saved)
        {
            Assert.That(DeckBuilder.Load(saved).Total, Is.EqualTo(0));
        }

        [Test]
        public void TheScreenOpensOnThePrototype_OnlyWhenNothingWasSaved()
        {
            Assert.Multiple(() =>
            {
                Assert.That(DeckBuilder.LoadOrPrototype(false, "").Save(), Is.EqualTo(DeckBuilder.Prototype().Save()), "the first Play");
                Assert.That(DeckBuilder.LoadOrPrototype(true, "").Total, Is.EqualTo(0), "the player emptied it");
                Assert.That(DeckBuilder.LoadOrPrototype(true, "side_sweep:9").Total, Is.EqualTo(0), "a broken string starts empty");
                Assert.That(DeckBuilder.LoadOrPrototype(true, "side_sweep:2").CountOf("side_sweep"), Is.EqualTo(2));
            });
        }

        [TestCase("side_sweep")]
        [TestCase("side_sweep:0")]
        [TestCase("side_sweep:two")]
        [TestCase("side_sweep:2:1")]
        [TestCase("side_sweep:2,side_sweep:1")]
        [TestCase("side_sweep:2,,kesa_cut:1")]
        [TestCase("<garbage>")]
        [TestCase(":2")]
        // Stray text shaped like "id:count" is not named as a card: only an entry that reads is.
        [TestCase("<garbage>:1")]
        [TestCase("old_thrust:abc")]
        [TestCase("{\"side_sweep\":2}")]
        public void AnUnreadableSavedString_IsSaidInOneLine(string saved)
        {
            // #211: the deck still starts empty rather than a guess, and the screen now says why.
            DeckBuilder deck = DeckBuilder.LoadOrPrototype(true, saved, out string notice);
            Assert.That(deck.Total, Is.EqualTo(0));
            Assert.That(notice, Is.EqualTo("保存したデッキを読めなかったため、空のデッキから始めます"));
        }

        [Test]
        public void ARenamedCard_IsNamedInTheLine()
        {
            DeckBuilder deck = DeckBuilder.LoadOrPrototype(true, "side_sweep:2,old_thrust:1", out string notice);
            Assert.That(deck.Total, Is.EqualTo(0));
            Assert.That(notice, Is.EqualTo("保存したデッキに知らないカード「old_thrust」があったため、空のデッキから始めます"));
        }

        [TestCase("side_sweep:4")]
        [TestCase("side_sweep:9")]
        // Forty-two cards, like AStringPastFortyCards_GivesAnEmptyDeck: the first fourteen kinds, three each.
        [TestCase("kesa_cut:3,overhead:3,wrist_cut:3,side_sweep:3,flat_strike:3,pierce:3,"
            + "throw_blade:3,reach_thrust:3,brace:3,iron_block:3,low_guard:3,riposte_guard:3,water_stance:3,first_aid:3")]
        public void ASavedDeckPastTheRules_IsSaidWithoutNamingTheRule(string saved)
        {
            // Every entry reads, but Add refuses a card on the way. The line names no rule, so it stays
            // true whichever rule refused it.
            DeckBuilder deck = DeckBuilder.LoadOrPrototype(true, saved, out string notice);
            Assert.That(deck.Total, Is.EqualTo(0));
            Assert.That(notice, Is.EqualTo("保存したデッキがデッキの決まりに合わないため、空のデッキから始めます"));
        }

        [Test]
        public void NothingIsSaid_WhenNothingWasSaved_TheDeckWasEmptied_OrTheStringReads()
        {
            DeckBuilder.LoadOrPrototype(false, "", out string firstPlay);
            DeckBuilder.LoadOrPrototype(true, "", out string emptied);
            DeckBuilder clean = DeckBuilder.LoadOrPrototype(true, DeckBuilder.Random(3).Save(), out string read);
            DeckBuilder building = DeckBuilder.LoadOrPrototype(true, "side_sweep:2", out string underTwenty);
            Assert.Multiple(() =>
            {
                Assert.That(firstPlay, Is.Empty, "the first Play");
                Assert.That(emptied, Is.Empty, "the player emptied it");
                Assert.That(read, Is.Empty, "a clean string");
                Assert.That(clean.Save(), Is.EqualTo(DeckBuilder.Random(3).Save()));
                Assert.That(underTwenty, Is.Empty, "a deck short of 20 reads: it is being built, not broken");
                Assert.That(building.Total, Is.EqualTo(2));
            });
        }

        [Test]
        public void TheTitleAndTheFilterChoices_AreTheBridges()
        {
            Assert.Multiple(() =>
            {
                Assert.That(DeckBuilder.Title, Is.EqualTo("デッキを組む（64 種から 20〜40 枚、1 種 3 枚まで）"));
                Assert.That(DeckBuilder.AttributeOptions.Select(o => o.Key), Is.EqualTo(new[] { "全て", "攻撃", "防御", "スキル", "スタンス" }), "#575: battle-visual-v1 decision 15");
                Assert.That(DeckBuilder.AttributeOptions.First().Value, Is.EqualTo(BattleAttribute.None));
                // #823: COST_MAX is 4, so the filter offers コスト 4 as well.
                Assert.That(DeckBuilder.CostOptions.Select(o => o.Key), Is.EqualTo(new[] { "全コスト", "コスト 1", "コスト 2", "コスト 3", "コスト 4" }));
                Assert.That(DeckBuilder.CostOptions.Select(o => o.Value), Is.EqualTo(new[] { 0, 1, 2, 3, 4 }));
            });
        }

        [Test]
        public void AStringPastFortyCards_GivesAnEmptyDeck()
        {
            string fortyTwo = string.Join(",", CardCatalog.All.Take(14).Select(c => c.Id + ":3"));
            Assert.That(DeckBuilder.Load(fortyTwo).Total, Is.EqualTo(0));
        }

        // ---- into the battle ----

        [Test]
        public void ABuiltDeck_IsTheDeckTheBattleIsFoughtWith()
        {
            var deck = DeckBuilder.Random(5);
            var launch = new BattleLaunch { Deck = deck.Build() };
            BattleSetup setup = launch.BuildSetup();
            CoreBattleSource source = launch.CreateSource();

            Assert.Multiple(() =>
            {
                Assert.That(setup.Deck.Select(c => c.InstanceId), Is.EquivalentTo(deck.Build().Select(c => c.InstanceId)));
                BattleState state = source.State;
                var all = state.Hand.Concat(state.DrawPile).Concat(state.DiscardPile).Select(c => c.InstanceId);
                Assert.That(all, Is.EquivalentTo(deck.Build().Select(c => c.InstanceId)));
            });

            source.AdvanceAuto();
            Assert.That(source.Frame.Hand, Has.Count.EqualTo(6));
            Assert.That(source.Frame.Hand.All(f => deck.Build().Any(c => c.InstanceId == f.Id)), Is.True, "the hand is dealt from the built deck");
        }

        [Test]
        public void ADeckThatBreaksTheRules_IsRefusedAtLaunch()
        {
            var launch = new BattleLaunch { Deck = Filled(19).Build() };
            var error = Assert.Throws<ArgumentException>(() => launch.BuildSetup());
            Assert.That(error.Message, Does.Contain("minimum is 20"));
        }

        [Test]
        public void ADeckWithFourStanceCards_LaunchesNow_ThereIsNoCap()
        {
            // v4.4: the stance cap of §19.6 S15 is gone, so the launch check lets four stance cards through.
            var plain = CardCatalog.All.Where(c => !Cards.IsStanceCard(c)).Take(8).ToList();
            var deck = Cards.BuildDeck(plain, 2).Concat(Cards.BuildDeck(new[] { CardCatalog.WaterStance, CardCatalog.PurgeFlash }, 2)).ToList();
            Assert.DoesNotThrow(() => new BattleLaunch { Deck = deck }.BuildSetup());
        }

        [Test]
        public void NoDeck_StillMeansThePrototypeDeck()
        {
            Assert.That(new BattleLaunch().BuildSetup().Deck.Select(c => c.InstanceId), Is.EqualTo(PrototypeDeck.Build().Select(c => c.InstanceId)));
        }
    }
}
