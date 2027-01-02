// The command battle's growth and rewards (command_battle_v1.md §6, §6.1, §7). Runs under `dotnet test` and in Unity's
// EditMode runner. No fight is played: its end is reported with the chains it set off.
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using CommandCore;
using Depiction.Bridge;
using DungeonCore;
using InheritanceCore;
using NUnit.Framework;

namespace Exploration.Bridge.Tests
{
    public class CommandGrowthTests
    {
        private static Expedition New(CommandRecord record = null, IReadOnlyList<string> consumables = null, ulong seed = 5) =>
            TrialTestKit.Trial(seed, consumables: consumables, picksGrowth: true, commands: record ?? CommandRecord.Empty);

        private static IReadOnlyList<BattleEvent> Chains(params string[] ids) =>
            ids.Select(id => (BattleEvent)new ChainSetOff(ChainCatalog.Get(id), 1, 2)).ToList();

        private static BattleReturn Fight(Expedition ex, GameResult result, params string[] chains)
        {
            EncounterBattle battle = ex.StartEncounter();
            while (!battle.Over)
            {
                BattleState state = battle.StartNext().State;
                battle.Finish(state with { Result = result, Player = state.Player with { Hp = result == GameResult.Won ? 30 : 0, Stamina = 1 } },
                    battle.Fought.Count == 0 ? Chains(chains) : Chains());
            }
            return ex.Return();
        }

        /// <summary>A record whose 灯の石板 has opened all twelve places.</summary>
        private static CommandRecord Open => CommandRecord.Empty.WithDream(new DreamRecord(lit: new[] { LanternStone.Depth, 0, 0, 0 }));

        private static CommandRecord Found(params (string Id, int Uses)[] found) => new CommandRecord(found.Select(f => new ChainUse(f.Id, f.Uses)));

        [Test]
        public void AWin_GivesShardsOrAnItem_AndNoCards()
        {
            Expedition ex = New();
            int owned = ex.Owned.Count, stamina = ex.Session.State.Stamina;
            BattleReturn back = Fight(ex, GameResult.Won);
            Assert.That((ex.Offer.Count, ex.Raises.Count, ex.Owned.Count, back.Reward.Consumables.Count), Is.EqualTo((0, 0, owned, 0)));
            Assert.That(ex.Session.State.Stamina, Is.GreaterThanOrEqualTo(stamina), "the fight's own stamina is not the exploration's");
            Assert.That(ex.Reward.Shards, Is.EqualTo(1));
            Assert.That(ex.PendingResult, Is.Not.Null);

            Assert.That(ex.TakeShards(), Is.True);
            Assert.That((ex.TechniqueRecord.Shards, ex.Reward, ex.PendingResult), Is.EqualTo((1, (CommandReward)null, (ResultCard)null)));
            Assert.That(ex.TakeShards() || ex.TakeItem(), Is.False, "one of the two, once");
        }

        [Test]
        public void TheItem_GoesIntoAFreeSlot()
        {
            Expedition ex = New();
            Fight(ex, GameResult.Won);
            string id = ex.Reward.ItemId;
            Assert.That(ex.TakeItem(), Is.True);
            Assert.That(ex.Session.State.Loadout.Consumables.Select(c => c.Id), Is.EqualTo(new[] { id }));
            Assert.That(ex.TechniqueRecord.Shards, Is.Zero);
        }

        [TestCase(NodeKind.Boss, true)]
        [TestCase(NodeKind.Boss, false)]
        [TestCase(NodeKind.Battle, true)]
        public void WithEverySlotFull_TheItemAsksForASwap(NodeKind kind, bool swaps)
        {
            Expedition ex = New();
            if (kind == NodeKind.Boss) TrialTestKit.WalkTo(ex, n => n.Kind == NodeKind.Boss);
            while (!ex.Session.State.Loadout.ConsumableSlotsFull) Assert.That(ex.Session.TakeConsumable(RunStart.Consumable("haidama")), Is.True);
            List<string> held = ex.Session.State.Loadout.Consumables.Select(c => c.Id).ToList();
            Fight(ex, GameResult.Won);
            string id = ex.Reward.ItemId;
            Assert.That(ex.TakeItem(), Is.True);
            ScreenCard card = ex.Session.Screen().Card;
            Assert.That(card.Kind, Is.EqualTo(CardKind.Swap));
            Assert.That(card.Buttons.Last().Action, Is.EqualTo(ScreenAction.LeaveFound), "going on without it");

            Assert.That(ex.Session.Act(swaps ? ScreenAction.TakeFound : ScreenAction.LeaveFound, "1"), Is.True);
            if (swaps) held[1] = id;
            Assert.That(ex.Session.State.Loadout.Consumables.Select(c => c.Id), Is.EqualTo(held));
            Assert.That(ex.Session.PendingFound, Is.Empty);
        }

        [TestCase(0)]
        [TestCase(3)]
        public void AnElite_GivesTheShardsTheItemAndAKeepsake(int carried)
        {
            Expedition ex = New();
            TrialTestKit.WalkTo(ex, n => n.Kind == NodeKind.Elite);
            while (ex.Session.State.Loadout.Consumables.Count < carried) ex.Session.TakeConsumable(RunStart.Consumable("haidama"));
            int had = ex.TechniqueRecord.Shards, held = ex.Session.State.Loadout.Consumables.Count;
            Fight(ex, GameResult.Won);
            Assert.That((ex.Reward.Both, ex.Reward.Shards, ex.CanTakeItem), Is.EqualTo((true, 5, false)));
            Keepsake left = ex.Reward.Keepsake;
            Assert.That(ex.HeldKeepsakes, Is.Empty);
            Assert.That(ex.TakeShards(), Is.True);
            Assert.That(ex.TechniqueRecord.Shards, Is.EqualTo(had + 5));
            Assert.That(ex.HeldKeepsakes, Is.EqualTo(new[] { left }));
            bool full = held == RunLoadout.ConsumableSlots;
            Assert.That((ex.Session.State.Loadout.Consumables.Count, ex.Session.PendingFound.Count), Is.EqualTo(full ? (held, 1) : (held + 1, 0)));
        }

        [Test]
        public void EveryEliteOfLayerOne_LeavesAKeepsakeOfItsOwn_WithAPicture()
        {
            List<Keepsake> left = LayerEncounters.Of(1).Elite.Select(e => Keepsakes.Of(e.EnemyIds)).ToList();
            Assert.That(left.Select(k => k.Id), Is.Unique.And.No.Member("keepsake_claw"));
            Assert.That(Keepsakes.All.Select(k => k.Id), Is.Unique);
        }

        [Test]
        public void KeepsakesAddToWhatTheStoneGives_AndCountAgain()
        {
            Keepsake cap = Keepsakes.Of(new[] { "twig_imp", "mushroom_folk", "twig_imp" }), fang = Keepsakes.Of(new[] { "shadow_hound", "forest_piper" });
            Assert.That(Keepsakes.With(null, new Keepsake[0]), Is.Null);
            Assert.That(Keepsakes.With(new CommandCore.BattleBoons(5, 5, 1), new[] { cap, cap, fang }), Is.EqualTo(new CommandCore.BattleBoons(5 + 2 * cap.StartGuard, 5, 1 + fang.StartStamina)));
        }

        [Test]
        public void TheWaterShowsEachOfTheBosssMovesOnce()
        {
            Expedition ex = New();
            string boss = LayerEncounters.Of(1).Boss[0].EnemyIds.First();
            int all = Enemies.ById(boss).Actions.Count;
            for (int i = 0; i < all; i++)
            {
                Assert.That(ex.CanGlimpse(1), Is.True);
                ex.Glimpse(1);
            }
            Assert.That(ex.CanGlimpse(1), Is.False);
            Assert.That(ex.Moves[boss], Is.EquivalentTo(Enemies.ById(boss).Actions.Keys));
        }

        [Test]
        public void TheBoss_GivesTwoShards_AndClosingTheCardGivesThemUp()
        {
            Expedition ex = New();
            TrialTestKit.WalkTo(ex, n => n.Kind == NodeKind.Boss);
            int had = ex.TechniqueRecord.Shards;
            Fight(ex, GameResult.Won);
            Assert.That(ex.Reward.Shards, Is.EqualTo(2));
            ex.CloseResult();
            Assert.That((ex.Reward, ex.TechniqueRecord.Shards), Is.EqualTo(((CommandReward)null, had)));
        }

        [Test]
        public void TheChainsOfAFight_AreCounted_LostOrWon()
        {
            Expedition ex = New(Found(("c_split", 2)));
            EncounterBattle battle = ex.StartEncounter();
            Assert.That(ex.TechniquesDuring(Chains("c_shadow")).Found.Select(f => f.ChainId), Is.EqualTo(new[] { "c_split", "c_shadow" }));
            Assert.That(ex.TechniqueRecord.Found.Count, Is.EqualTo(1), "a look counts nothing");
            ex.Abandon();

            Fight(ex, GameResult.Lost, "c_shadow", "c_split", "c_shadow");
            Assert.That(ex.TechniqueRecord.Found.Select(f => (f.ChainId, f.Uses)), Is.EqualTo(new[] { ("c_split", 3), ("c_shadow", 2) }));
            Assert.That(ex.Reward, Is.Null);
            Assert.That(CommandGrowth.Ready(ex.TechniqueRecord), Is.EqualTo(new[] { "c_split" }));
        }

        [Test]
        public void TheTechniquesUsed_AreCounted_AndRaiseTheNextFight()
        {
            CommandRecord record = CommandGrowth.After(CommandRecord.Empty.WithPractice(Enumerable.Repeat("rise", 9)),
                new BattleEvent[] { new CommandUsed(CommandCatalog.Get("rise"), false), new CommandUsed(CommandCatalog.Get("veil"), false) }, 1);
            Assert.That(record.Practice, Is.EquivalentTo(new Dictionary<string, int> { ["rise"] = 10, ["veil"] = 1 }));
            CommandBattleSource fight = CommandBattleSource.Start(new BattleLaunch { EnemyId = "shadow_hound", StartGap = 1 }.BuildSetup(), CommandGrowth.KitFor(record.WithChoice(new[] { "shadow" }, new[] { "rise", "veil" }), 1), 7);
            Assert.That(fight.Commands.Tiles(-1).Select(t => (t.Id, t.Rank)), Is.EquivalentTo(new[] { ("rise", 1), ("veil", 0) }));
        }

        [Test]
        public void AtARest_OneReadyChainIsLearned_InPlaceOfTheFire()
        {
            Expedition ex = New(Found(("c_split", 3), ("c_crush", 3), ("c_moon", 9), ("c_oni", 2)));
            Assert.That(CommandGrowth.Ready(ex.TechniqueRecord), Is.EqualTo(new[] { "c_split", "c_crush" }), "月落とし is never learned");
            Assert.That(ex.LearnChain("c_split"), Is.False, "not without a rest");
            TrialTestKit.WalkTo(ex, n => n.Kind == NodeKind.Rest, RestChoice.Train);
            Assert.That(ex.LearnChain("c_oni"), Is.False);
            Assert.That(ex.LearnChain("c_split"), Is.True);
            Assert.That(ex.LearnChain("c_crush"), Is.False, "one a rest");
            Assert.That(ex.TechniqueRecord.Learned, Is.EqualTo(new[] { "c_split" }));
        }

        [Test]
        public void ARest_OffersToTeach_OnlyWithAChainReady_AndWhatItTeachesIsCarried()
        {
            CommandRecord chosen(CommandRecord r) => r.WithChoice(new[] { "moon" }, new[] { "over", "kindle" });
            Expedition ready = New(chosen(Found(("c_split", 3)))), none = New(chosen(Found(("c_split", 2))));
            Assert.That((ready.Session.TechniquesToLearn(), none.Session.TechniquesToLearn()), Is.EqualTo((1, 0)));
            TrialTestKit.WalkTo(ready, n => n.Kind == NodeKind.Rest, RestChoice.Train);
            Assert.That(ready.LearnChain("c_split"), Is.True);
            Assert.That(ready.Commands.Commands, Is.EqualTo(new[] { "over", "kindle", "c_split" }));
            Assert.That(ready.Session.TechniquesToLearn(), Is.Zero);
        }

        [Test]
        public void TheChoice_IsWhatTheNextFightIsEnteredWith()
        {
            Expedition ex = New(Open);
            CommandKit first = ex.HandIn().Commands;
            Assert.That(first.Lineages, Is.EqualTo(new[] { LineageCatalog.All[0].Id }));
            Assert.That(first.Commands, Is.EquivalentTo(BegunWith("shadow")));

            IReadOnlyList<string> fire = LineageCatalog.Get("moon").First;
            Assert.That(ex.ChooseCommands(new[] { "iron" }, fire), Is.False, "another 流派's techniques");
            Assert.That(ex.ChooseCommands(new[] { "moon", "iron" }, fire), Is.False, "one 流派 on layer 1");
            Assert.That(ex.ChooseCommands(new[] { "moon" }, fire.Append("c_split").ToList()), Is.False, "not learned");
            Assert.That(ex.ChooseCommands(new[] { "moon" }, fire.Append("scorch").ToList()), Is.False, "not found");
            Assert.That(ex.ChooseCommands(new[] { "moon" }, fire), Is.True);
            CommandKit chosen = ex.HandIn().Commands;
            Assert.That((chosen.Stance, chosen.Commands.SequenceEqual(fire)), Is.EqualTo((CommandStance.Moon, true)));
        }

        [Test]
        public void TwoLineages_LeaveTheSecondBehind_OnALayerThatAllowsOne()
        {
            var both = new[] { "moon", "iron" };
            var mixed = new[] { "over", "trip", "pommel", "step", "kindle", "iron", "parry" };
            Assert.That(CommandGrowth.MayChoose(Open, both, mixed, CommandRules.TwoLineagesFrom), Is.True);
            CommandRecord record = Open.WithChoice(both, mixed);
            Assert.That(CommandGrowth.KitFor(record, CommandRules.TwoLineagesFrom).Commands, Is.EqualTo(mixed));
            CommandKit one = CommandGrowth.KitFor(record, 1);
            Assert.That(one.Lineages, Is.EqualTo(new[] { "moon" }));
            Assert.That(one.Commands.All(c => LineageCatalog.MayTake(one.Lineages, c)), Is.True);
            Assert.That(CommandRules.OverfullKinds(one.Commands), Is.Empty);
            Assert.That(one.Commands, Is.EquivalentTo(BegunWith("moon")), "the places left are filled with what is in hand");
        }

        [Test]
        public void AnIdThisBuildDoesNotKnow_IsSkipped()
        {
            var old = new CommandRecord(new[] { new ChainUse("c_gone", 5) }, new[] { "c_gone" }, new[] { "gone" }, new[] { "gone", "c_gone" });
            Assert.That(CommandGrowth.Ready(old), Is.Empty);
            Assert.That(CommandGrowth.KitFor(old, 1).Commands, Is.Not.Empty);
        }

        [Test]
        public void AtTheBase_EveryReadyChainCanBeLearned_ButNotDuringALife()
        {
            Lineage lineage = Inheritance.NewLineage(7, carryOver: true);
            Assert.Throws<InheritanceRuleException>(() => CommandGrowth.LearnAtBase(lineage, "c_split"), "a card battler");
            lineage = lineage.WithCarryover(lineage.Carryover.WithCommands(Found(("c_split", 3), ("c_crush", 4), ("c_oni", 1))));
            Lineage learned = CommandGrowth.LearnAtBase(CommandGrowth.LearnAtBase(lineage, "c_split"), "c_crush");
            Assert.That(learned.Carryover.Commands.Learned, Is.EqualTo(new[] { "c_split", "c_crush" }));
            Assert.Throws<InheritanceRuleException>(() => CommandGrowth.LearnAtBase(learned, "c_oni"));
            Assert.Throws<InheritanceRuleException>(() => CommandGrowth.LearnAtBase(Inheritance.StartLife(lineage, 7).Lineage, "c_split"));

            Lineage chosen = CommandGrowth.ChooseAtBase(learned, new[] { "moon" }, new[] { "c_split", "over" });
            Assert.That(chosen.Carryover.Commands.Carried, Is.EqualTo(new[] { "c_split", "over" }));
            Assert.Throws<InheritanceRuleException>(() => CommandGrowth.ChooseAtBase(learned, new[] { "iron" }, new[] { "c_split" }));
        }

        [Test]
        public void AChest_GivesATechniqueTheLineageLacks_UntilItHoldsAll()
        {
            Expedition ex = New(Open.WithChoice(new[] { "moon" }, LineageCatalog.Get("moon").First));
            var one = new ChestContents(1, 0, 0);
            var names = new List<string>();
            for (int node = 1; node <= 5; node++)
            {
                ChestFind find = ex.TakeChest(1, node, one);
                Assert.That((find.Cards.Count, find.Consumables.Count, find.PileSpent), Is.EqualTo((0, 0, false)));
                names.Add(find.Technique);
            }
            CommandRecord record = ex.TechniqueRecord;
            Assert.That(names, Is.EqualTo(record.Techniques.Select(id => CommandCatalog.Get(id).Name)).And.Unique);
            Assert.That(record.Techniques.All(id => LineageCatalog.MayTake(new[] { "moon" }, id)), Is.True);
            Assert.That(record.Carried.Count, Is.EqualTo(12), "what there is room for is carried at once");
            Assert.That(CommandRules.OverfullKinds(record.Carried), Is.Empty);

            ChestFind none = ex.TakeChest(1, 6, one);
            Assert.That((none.Technique, none.Consumables.Count), Is.EqualTo(((string)null, 1)));
            Assert.That(ex.ChooseCommands(new[] { "moon" }, new[] { "kindle", "kesa" }), Is.True);
        }

        [Test]
        public void WhatIsDoneInAFight_TeachesACommonTechnique_Once()
        {
            Expedition ex = New(Open.WithChoice(new[] { "moon" }, LineageCatalog.Get("moon").First));
            IReadOnlyList<BattleEvent> five = new[] { "close", "over", "press", "trip", "step" }.Select(id => (BattleEvent)new CommandUsed(CommandCatalog.Get(id), false)).ToList();
            EncounterBattle battle = ex.StartEncounter();
            Assert.That(ex.TechniquesDuring(five).Techniques, Is.EqualTo(new[] { "knot" }));
            Assert.That(ex.TechniqueRecord.Techniques, Is.Empty, "a look finds nothing");
            while (!battle.Over)
            {
                BattleState state = battle.StartNext().State;
                battle.Finish(state with { Result = GameResult.Lost, Player = state.Player with { Hp = 0 } }, five);
            }
            ex.Return();
            Assert.That(ex.TechniqueRecord.Techniques, Is.EqualTo(new[] { "knot" }), "a lost fight teaches too");
            Assert.That(ex.TechniqueRecord.Carried, Does.Contain("knot"));
            Assert.That(ex.TaughtByFight, Is.EqualTo(new[] { "結び受け" }));
            Assert.That(CommandGrowth.After(ex.TechniqueRecord, five, 1).Techniques, Has.Count.EqualTo(1));
        }

        [Test]
        public void AFoundTechnique_IsSaved_AndStaysWithAnOldSave()
        {
            CommandRecord record = CommandGrowth.FindTechnique(CommandRecord.Empty.WithPractice(new[] { "kesa" }), 1, new DungeonCore.SeededRng(3));
            CommandRecord back = CommandRecord.FromJson(record.WithShards(2).WithUses(new[] { "c_split" }).ToJson());
            Assert.That(back.Techniques, Is.EqualTo(record.Techniques).And.Count.EqualTo(1));
            Assert.That(CommandGrowth.MayChoose(back, new[] { "shadow" }, back.Techniques, 1), Is.True);

            JsonObject old = CommandRecord.Empty.ToJson();
            old.Remove("Techniques");
            Assert.That(CommandRecord.FromJson(old).Techniques, Is.Empty);
        }

        private static IReadOnlyList<string> BegunWith(string lineage) => LineageCatalog.DeckOf(LineageCatalog.Get(lineage), System.Array.Empty<string>());

        [Test]
        public void ACommonTechniqueEveryLifeBeginsWith_IsNeitherFoundNorLost()
        {
            CommandRecord old = Holding("kesa", "knot").AfterFall(0);
            Assert.That(old.Lapsed, Is.EqualTo(new[] { "kesa", "knot" }), "found before it was given to every life");
            Assert.That(CommandGrowth.MayChoose(old, new[] { "iron" }, new[] { "kesa", "sweep", "focus", "yield" }, 1), Is.True);
            TechniquePrep prep = CommandGrowth.PrepFor(old, "shadow", null);
            Assert.That(prep.OutOfUse(Depiction.CommandRole.Attack), Is.Empty);
            Assert.That(prep.Common.Where(t => t.Held).Select(t => t.Id), Is.EquivalentTo(LineageCatalog.Start));
            var calm = Enumerable.Repeat((BattleEvent)new ReserveChecked(Actor.Player, 1, 0, 0), CommandFeats.FocusTurns).ToList();
            Assert.That(CommandGrowth.After(CommandRecord.Empty, calm, 1).Techniques, Does.Not.Contain("focus"));
        }

        [Test]
        public void AFightHoldsTheOpenPlaces_AndTheTechniquesBeyondThemStayBehind()
        {
            CommandRecord begun = CommandRecord.Empty;
            Assert.That(CommandGrowth.SlotsOf(begun), Is.EqualTo(CommandRules.FirstSlots));
            foreach (LineageDef l in LineageCatalog.All)
            {
                CommandKit kit = CommandGrowth.KitFor(begun.WithChoice(new[] { l.Id }, new string[0]), 1);
                Assert.That(kit.Commands, Is.EquivalentTo(l.Six), l.Id);
                Assert.That(CommandGrowth.MayChoose(begun, new[] { l.Id }, l.Six, 1), Is.True, l.Id);
            }
            LineageDef moon = LineageCatalog.Get("moon");
            Assert.That(CommandGrowth.MayChoose(begun, new[] { "moon" }, moon.First, 1), Is.False, "seven in six places");

            // A life that carried twelve before places were shut: the ones on the lower row are left behind.
            CommandRecord grown = Open.WithTechnique("scorch", false).WithTechnique("knot", false).WithChoice(new[] { "moon" }, new string[0]);
            IReadOnlyList<string> twelve = CommandGrowth.KitFor(grown, 1).Commands;
            Assert.That(twelve, Has.Count.EqualTo(12));
            string[] seats = TechniquePrep.SeatsOf(null, twelve);
            CommandKit cut = CommandGrowth.KitFor(grown.WithDream(DreamRecord.Empty).WithChoice(new[] { "moon" }, twelve), 1, seats);
            Assert.That(cut.Commands, Is.EquivalentTo(seats.Where((id, i) => id != null && Depiction.CommandSeats.IsOpen(i, 6))));
            Assert.That(cut.Seats.Where((id, i) => !Depiction.CommandSeats.IsOpen(i, 6)), Is.All.Null);

            CommandRecord found = CommandGrowth.FindTechnique(begun.WithChoice(new[] { "moon" }, moon.Six), 1, new DungeonCore.SeededRng(3));
            Assert.That((found.Techniques.Count, found.Carried.Count), Is.EqualTo((1, 6)), "found all the same");
        }

        [Test]
        public void AScroll_MakesItsChainComeOut_AndAHigherOneIsHiddenUntilItsFirstChainIsKnownWell()
        {
            CommandRecord begun = CommandRecord.Empty.WithChoice(new[] { "shadow" }, LineageCatalog.Get("shadow").Six);
            ChainDef high = ChainCatalog.All.First(c => ChainCatalog.TierOf(c) == 2 && LineageCatalog.MaySetOff(new[] { "shadow" }, c.Id));
            Assert.That(CommandGrowth.ChainsOf(begun), Does.Contain("c_shadow").And.Not.Contain(high.Id));
            Assert.That(CommandGrowth.ChainsOf(begun.WithHint(high.Id)), Does.Contain(high.Id));
            Assert.That(CommandGrowth.ChainsOf(begun.WithScroll(high.Id)), Does.Contain(high.Id));
            Assert.That(CommandGrowth.ChainsOf(begun.WithUses(Enumerable.Repeat(high.Parts[0], Scrolls.HintAt - 1))), Does.Not.Contain(high.Id));
            Assert.That(CommandGrowth.ChainsOf(begun.WithUses(Enumerable.Repeat(high.Parts[0], Scrolls.HintAt))), Does.Contain(high.Id));
            Assert.That(CommandGrowth.KitFor(begun, 1).Chains, Is.EquivalentTo(CommandGrowth.ChainsOf(begun)));
        }

        [Test]
        public void ScrollsAndTheirParts_AreFoundOnTheRoad_UntilNoneIsLacking()
        {
            CommandRecord record = CommandRecord.Empty.WithChoice(new[] { "iron" }, LineageCatalog.Get("iron").Six);
            var rng = new DungeonCore.SeededRng(3);
            ScrollFind first = CommandGrowth.FindScrollPart(record, 1, rng);
            Assert.That((first.Whole, first.Record.UsesOf(first.ChainId), ChainCatalog.TierOf(ChainCatalog.Get(first.ChainId))), Is.EqualTo((true, 0, 1)), "one part makes a 派生技's whole");
            Assert.That(first.Words, Does.EndWith("→ " + ChainCatalog.Get(first.ChainId).Name).And.Not.Contain("○○"));

            int finds = 0;
            while (CommandGrowth.LacksScroll(record, 1))
            {
                ScrollFind find = CommandGrowth.FindScrollPart(record, 1, rng);
                if (!find.Whole) Assert.That(find.Words, Does.Contain("○○"));
                record = CommandRecord.FromJson(find.Record.ToJson());
                finds++;
            }
            IReadOnlyList<string> own = LineageCatalog.Get("iron").Chains;
            Assert.That(record.Found.Select(f => f.ChainId), Is.EquivalentTo(own));
            Assert.That((record.Hints.Count, finds), Is.EqualTo((0, own.Sum(id => Scrolls.PartsOf(ChainCatalog.Get(id))))));
            Assert.That((CommandGrowth.FindScroll(record, 1, rng), CommandGrowth.FindScrollPart(record, 1, rng)), Is.EqualTo(((ScrollFind)null, (ScrollFind)null)));
            Assert.That(record.AfterFall(0).Found.Count, Is.EqualTo(own.Count), "a fall leaves them");
        }

        private static CommandRecord Holding(params string[] ids) =>
            ids.Aggregate(Open.WithChoice(new[] { "shadow" }, LineageCatalog.Get("shadow").First), (r, id) => r.WithTechnique(id, true));

        [Test]
        public void AFall_PutsTheFoundTechniquesOutOfUse_AndAConditionGivesOneBack()
        {
            CommandRecord fallen = Holding("fang", "knot", "root").AfterFall(0);
            Assert.That(fallen.Techniques, Is.Empty);
            Assert.That(fallen.Lapsed, Is.EqualTo(new[] { "fang", "knot", "root" }));
            Assert.That(CommandGrowth.KitFor(fallen, 1).Commands, Is.EquivalentTo(BegunWith("shadow")));

            TechniquePrep prep = CommandGrowth.PrepFor(fallen, "shadow", null);
            TechniqueEntry fang = prep.OutOfUse(Depiction.CommandRole.Attack).Single(t => t.Id == "fang");
            Assert.That((fang.Held, fang.Condition), Is.EqualTo((false, CommandText.ConditionOf("fang"))));

            var five = Enumerable.Repeat((BattleEvent)new CommandUsed(CommandCatalog.Get("veil"), false), 5);
            var blocks = Enumerable.Repeat((BattleEvent)new DamageDealt(Actor.Enemy, Actor.Player, 9, 9, 0, 0, 50), 3);
            CommandRecord back = CommandGrowth.After(fallen, five.Concat(blocks).Append(new CellsMoved(Actor.Player, 1, 5, false)).ToList(), 1);
            Assert.That(back.Techniques, Is.EquivalentTo(new[] { "knot", "fang" }), "root is of a 流派 not in use");
            Assert.That(back.Lapsed, Is.EqualTo(new[] { "root" }));
            Assert.That(CommandGrowth.KitFor(back, 1).Commands, Does.Contain("fang"));
            Assert.That(CommandGrowth.After(CommandRecord.Empty, new BattleEvent[] { new CellsMoved(Actor.Player, 1, 5, false) }, 1).Techniques, Is.Empty, "one never found is not given by its condition");
        }

        [Test]
        public void AnEvent_GivesALapsedTechnique_OnlyWhenNoneIsUnseen()
        {
            CommandRecord record = Holding("fang").AfterFall(0);
            var rng = new DungeonCore.SeededRng(4);
            for (int i = 0; i < 5; i++) record = CommandGrowth.FindTechnique(record, 1, rng);
            Assert.That(record.Lapsed, Is.EqualTo(new[] { "fang" }));
            record = CommandGrowth.FindTechnique(record, 1, rng);
            Assert.That((record.Lapsed.Count, record.Techniques.Last()), Is.EqualTo((0, "fang")));
            Assert.That(CommandGrowth.FindTechnique(record, 1, rng), Is.Null);
        }

        [Test]
        public void TheTablet_LetsSomeThrough_ChosenOnlyWhenThereAreMore()
        {
            CommandRecord held = Holding("fang", "knot", "root");
            Assert.That(held.AfterFall(3).Techniques, Is.EqualTo(held.Techniques));
            CommandRecord fallen = held.AfterFall(2);
            Assert.That(fallen.Techniques, Is.Empty);
            CommandRecord kept = CommandRecord.FromJson(fallen.Keeping(new[] { "fang" }, 2).Keeping(new[] { "root", "knot" }, 2).ToJson());
            Assert.That(kept.Techniques, Is.EqualTo(new[] { "root", "knot" }));
            Assert.That(kept.Lapsed, Is.EqualTo(new[] { "fang" }));
            Assert.Throws<InheritanceRuleException>(() => fallen.Keeping(held.Techniques, 2));
            Assert.Throws<InheritanceRuleException>(() => kept.AfterFall(0).Keeping(new[] { "fang" }, 2), "it was not in hand in the last life");
            Assert.That(kept.AfterReturn().Techniques, Is.EqualTo(kept.Techniques), "a return keeps them all");
        }

        [Test]
        public void WithoutTheOption_TheCardsPlayAsBefore()
        {
            Expedition ex = TrialTestKit.Trial(5, picksGrowth: true);
            Assert.That(ex.HandIn().Commands, Is.Null);
            TrialTestKit.Win(ex);
            Assert.That((ex.TechniqueRecord, ex.Reward, ex.TakeShards(), ex.TakeItem(), ex.Offer.Count > 0), Is.EqualTo(((CommandRecord)null, (CommandReward)null, false, false, true)));
        }
    }
}
