// #1129: a save written before #898 holds cards swordsman_cards_v4 v4.11 dropped. Each part of the save that names a
// card (the deck, the carried mastery and kinds, the traces, the log, the saved deck strings) reads it as the similar
// card §6 names, and the life resumes.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using DungeonCore;
using Exploration;
using Exploration.Bridge;
using InheritanceCore;
using NUnit.Framework;
using static Trial.Bridge.Tests.LifeTestKit;

namespace Trial.Bridge.Tests
{
    public sealed class DroppedCardsTests
    {
        // Nine kinds that are none of the successors: × 2 with one more kind, a deck of 20 (§8's floor).
        private static readonly string[] Filler =
        {
            "side_sweep", "rend", "throw_blade", "brace", "feint", "boar_rush", "back_leap", "step_out_guard", "wrist_cut",
        };

        private static List<DeckRow> Rows(params string[] ids)
        {
            var seen = new Dictionary<string, int>(StringComparer.Ordinal);
            return ids.Select(id =>
            {
                seen.TryGetValue(id, out int n);
                seen[id] = n + 1;
                return new DeckRow(id + "-" + n, id);
            }).ToList();
        }

        private static string[] Twice(IEnumerable<string> ids) => ids.SelectMany(id => new[] { id, id }).ToArray();

        private static LifeStartData StartWith(List<DeckRow> deck)
        {
            LifeStart ls = Inheritance.StartLife(Inheritance.NewLineage(5));
            JsonObject json = Life.MakeStart(ls, Plain(ls)).ToJson();
            ((JsonObject)json["choice"])["deck"] = deck.Select(r => (object)new List<object> { r.InstanceId, r.DefId }).ToList();
            return LifeStartData.FromJson(Json.Parse(Json.Stringify(json)));
        }

        // ------------------------------------------------------------------ the table

        // swordsman_cards_v4.md §6, the v4.11 entry: 消した札 → 残した似た札 (the first one it names).
        [TestCase("probe_thrust", "overhead")]       // #7 探り突き → #3 大上段
        [TestCase("deep_breath", "iron_block")]      // #15 深い呼吸 → #12 鉄の受け
        [TestCase("spirit_roar", "war_cry")]         // #20 気迫 → #23 鬨の声
        [TestCase("shield_bash", "evade_cut")]       // #51 盾打ち → #76 躱し斬り
        [TestCase("whirlwind", "overhead")]          // #54 旋風斬り → #3 大上段
        [TestCase("hunter_mark", "stone_throw")]     // #56 狩人の印 → #34 石礫
        [TestCase("snap_guard", "iron_block")]       // #59 咄嗟の受け → #12 鉄の受け
        [TestCase("leg_sweep", "body_check")]        // #62 足払い → #33 体当たり
        [TestCase("mist_step", "water_stance")]      // #70 霞み足 → #16 水の構え
        [TestCase("reach_thrust", "kesa_cut")]       // v4.19: #10 伸び突き → #2 袈裟斬り
        [TestCase("step_in_guard", "slide_step")]    // v4.19: #37 足捌き・前 → #27 摺り足
        public void EachDroppedCard_InASavedDeck_ReadsAsItsSuccessor_AndTheLifeBuilds(string dropped, string successor)
        {
            Assert.Throws<KeyNotFoundException>(() => CardCatalog.ById(dropped), "the card table no longer knows it");
            Assert.That(DroppedCards.SuccessorOf(dropped), Is.EqualTo(successor));

            LifeStartData start = StartWith(Rows(Twice(Filler.Append(dropped))));
            Assert.That(start.Choice.Deck.Where(r => r.InstanceId.StartsWith(dropped + "-", StringComparison.Ordinal)).Select(r => r.DefId),
                Is.EqualTo(new[] { successor, successor }), "the instance ids stay, the log names the cards by them");
            Assert.That(start.Choice.Deck, Has.Count.EqualTo(20));

            Expedition raw = null;
            Assert.DoesNotThrow(() => raw = Life.LifeSetup(start).Expedition);
            Assert.That(raw.Deck.Count(c => c.Def.Id == successor), Is.EqualTo(2));
            Assert.That(Json.Stringify(Clone(start).ToJson()), Is.EqualTo(Json.Stringify(start.ToJson())), "read again, nothing changes");
        }

        [Test]
        public void TheTable_HoldsTheElevenDroppedCards_AndEverySimilarCardIsInTheCatalog()
        {
            Assert.That(DroppedCards.Similar.Keys, Is.EquivalentTo(new[]
            {
                "probe_thrust", "deep_breath", "spirit_roar", "shield_bash", "whirlwind", "hunter_mark", "snap_guard", "leg_sweep", "mist_step",
                "reach_thrust", "step_in_guard",
            }));
            foreach (var pair in DroppedCards.Similar)
            {
                Assert.That(pair.Value, Is.Not.Empty, pair.Key);
                foreach (string id in pair.Value) Assert.DoesNotThrow(() => CardCatalog.ById(id), pair.Key + " → " + id);
            }
            Assert.That(DroppedCards.SuccessorOf("kesa_cut"), Is.EqualTo("kesa_cut"));
        }

        // ------------------------------------------------------------------ the old save (OldMapSaveTests' strings)

        [Test]
        public void TheOldSaveWithTwoShieldBashes_ResumesThroughOpenSave_WithTwoEvadeCuts()
        {
            Lineage lineage = Inheritance.StartLife(Inheritance.NewLineage(11)).Lineage;
            string text = "{\"v\":1,\"lineage\":" + Inheritance.Serialize(lineage)
                + ",\"life\":{\"start\":" + OldMapSaveTests.StartBefore.Trim() + ",\"log\":" + OldMapSaveTests.LogBefore.Trim()
                + ",\"memo\":\"\",\"scribbles\":[],\"before\":" + Inheritance.Serialize(DiedWith(new CardEntry("shield_bash", 2)))
                + "},\"deckSave\":\"kesa_cut:2,shield_bash:2\"}";
            var store = new MemoryKeyValueStore();
            store.Write(Save.SaveKey, text);

            OpenedSave opened = Save.OpenSave(store);
            Assert.That(opened.Unreadable, Is.Null);
            TrialSave save = opened.Save;
            LiveLife live = null;
            Assert.DoesNotThrow(() => live = Life.BeginLife(save.Life.ReadStart(), save.Life.ReadLog(), save.Life.Memo, save.Life.Scribbles, save.Lineage));
            Assert.Multiple(() =>
            {
                Assert.That(live.Start.Choice.Deck.Where(r => r.InstanceId.StartsWith("shield_bash-", StringComparison.Ordinal)).Select(r => r.DefId),
                    Is.EqualTo(new[] { "evade_cut", "evade_cut" }));
                Assert.That(live.Raw.Deck.Count(c => c.Def.Id == "evade_cut"), Is.EqualTo(2));
                Assert.That(live.Log.Count, Is.EqualTo(save.Life.ReadLog().Count), "every call replays");
                Assert.That(save.DeckSave, Is.EqualTo("kesa_cut:2,evade_cut:2"));
                // 「あきらめる」 puts the lineage kept as `before` back (Main.ResumeLife).
                Assert.That(Inheritance.FromJson(save.Life.Before).Traces.Single().Candidates.Select(c => c.Id), Does.Contain("card:evade_cut").And.No.Contain("card:shield_bash"));
            });
        }

        // ------------------------------------------------------------------ the deck's rules

        [Test]
        public void ASuccessorAtThreeCopies_SendsTheRestToTheNextSimilarCard_AndWithNoneLeft_TheRowIsLeftOut()
        {
            // 盾打ち ×2 next to 躱し斬り ×2: one more 躱し斬り (3), then #67 弾き, the card §6 names next.
            List<DeckRow> bash = DroppedCards.Deck(Rows(Twice(Filler.Take(8)).Concat(Twice(new[] { "evade_cut", "shield_bash" })).ToArray()));
            Assert.That(bash, Has.Count.EqualTo(20));
            Assert.That(bash.Count(r => r.DefId == "evade_cut"), Is.EqualTo(3));
            Assert.That(bash.Single(r => r.InstanceId == "shield_bash-1").DefId, Is.EqualTo("deflect"));

            // 足払い ×2 next to 体当たり ×2: §6 names 体当たり only, so the second copy has no seat.
            List<DeckRow> sweep = DroppedCards.Deck(Rows(Twice(Filler.Take(8)).Concat(Twice(new[] { "body_check", "leg_sweep" })).ToArray()));
            Assert.That(sweep, Has.Count.EqualTo(19));
            Assert.That(sweep.Count(r => r.DefId == "body_check"), Is.EqualTo(3));
            Assert.That(sweep.Any(r => r.InstanceId == "leg_sweep-1"), Is.False);
        }

        [Test]
        public void AMistStepNextToTheOtherStarterStance_ReadsAsTheNextSimilarStance()
        {
            string ironWall = CardCatalog.StarterStances.Single(s => s.Id != "water_stance").Id;
            List<DeckRow> deck = DroppedCards.Deck(Rows(Twice(Filler.Take(8).Concat(new[] { ironWall, "mist_step" })).ToArray()));
            Assert.That(deck.Where(r => r.InstanceId.StartsWith("mist_step-", StringComparison.Ordinal)).Select(r => r.DefId),
                Is.EqualTo(new[] { "purge_flash", "purge_flash" }), "a deck holds one of the starter's two stances (#1038)");
        }

        [Test]
        public void ADeckFallingUnderTheFloor_DoesNotBuild_SoTheLifeGoesTheWayOfOneThatDoesNotResume()
        {
            LifeStartData start = StartWith(Rows(Twice(Filler.Take(8).Concat(new[] { "body_check", "leg_sweep" })).ToArray()));
            Assert.That(start.Choice.Deck, Has.Count.EqualTo(19));
            Assert.Throws<ArgumentException>(() => Life.LifeSetup(start));
        }

        [Test]
        public void ASavedDeckString_ReadsTheSameWay_InTheCatalogsOrder_AndOtherTextIsLeftAlone()
        {
            Assert.That(DroppedCards.DeckText("evade_cut:2,shield_bash:2"), Is.EqualTo("deflect:1,evade_cut:3"));
            Assert.That(DroppedCards.DeckText("kesa_cut:2,leg_sweep:3,body_check:1"), Is.EqualTo("kesa_cut:2,body_check:3"));
            Assert.That(DroppedCards.DeckText("kesa_cut:2,feint:1"), Is.EqualTo("kesa_cut:2,feint:1"));
            Assert.That(DroppedCards.DeckText("shield_bash:x"), Is.EqualTo("shield_bash:x"), "DeckBuilder says why it does not read");
            Assert.That(DroppedCards.DeckText(null), Is.Null);

            var store = new MemoryKeyValueStore();
            store.Write(DepartureDraft.Key, "{\"id\":\"d\",\"deck\":\"mist_step:2\",\"tools\":[],\"consumables\":[]}");
            Assert.That(DepartureDraft.Read(store, "d").Deck, Is.EqualTo("water_stance:2"));
        }

        // ------------------------------------------------------------------ mastery and kinds

        [Test]
        public void TheCarriedMasteryAndKindsInAStart_MoveToTheSuccessor_KeepingTheHigherRankAndTicks()
        {
            LifeStartData start = StartWith(Rows(Twice(Filler.Append("overhead"))));
            JsonObject json = start.ToJson();
            json["mastery"] = new List<object>
            {
                new JsonObject { ["cardId"] = "evade_cut", ["ticks"] = 3, ["rank"] = 1 },
                new JsonObject { ["cardId"] = "shield_bash", ["ticks"] = 9, ["rank"] = 2 },
                new JsonObject { ["cardId"] = "leg_sweep", ["ticks"] = 4, ["rank"] = 1 },
            };
            json["owned"] = new List<object> { "shield_bash", "evade_cut", "mist_step" };
            LifeStartData back = LifeStartData.FromJson(Json.Parse(Json.Stringify(json)));
            Assert.That(back.Mastery, Is.EqualTo(new[] { new CardMastery("evade_cut", 9, 2), new CardMastery("body_check", 4, 1) }));
            Assert.That(back.Owned, Is.EqualTo(new[] { "evade_cut", "water_stance" }));

            Expedition raw = Life.LifeSetup(back).Expedition;
            Assert.That(raw.Mastery.RankOf("evade_cut"), Is.EqualTo(2));
            Assert.That(raw.Owned, Does.Contain("water_stance"));
        }

        // ------------------------------------------------------------------ the lineage

        /// <summary>Generation 1 died on layer 3 with these cards grown; the trace waits for generation 2.</summary>
        private static Lineage DiedWith(params CardEntry[] cards)
        {
            Lineage l = Inheritance.NewLineage(77);
            LifeStart s = Inheritance.StartLife(l, 1);
            return Inheritance.RecordDeath(s.Lineage, s.Life, new LifePlace(3, 4, NodeKind.Battle, RunPhase.Fallen), cards.ToList(),
                new InheritanceCore.Journal(), Names.EndOptions(null, null));
        }

        private static TrialSave Opened(Lineage lineage)
        {
            var store = new MemoryKeyValueStore();
            store.Write(Save.SaveKey, "{\"v\":1,\"lineage\":" + Inheritance.Serialize(lineage) + ",\"life\":null,\"deckSave\":null}");
            OpenedSave opened = Save.OpenSave(store);
            Assert.That(opened.Unreadable, Is.Null, () => opened.Unreadable.Error.ToString());
            return opened.Save;
        }

        [Test]
        public void ATraceOfferingADroppedCard_OffersItsSuccessorOnce_AndTheTakeJoinsTheHeirsLife()
        {
            Lineage died = DiedWith(new CardEntry("shield_bash", 2), new CardEntry("evade_cut", 1), new CardEntry("snap_guard", 1));
            Assert.That(died.Traces.Single().Candidates.Select(c => c.Id), Does.Contain("card:shield_bash"), "the old build's trace");

            Trace trace = Opened(died).Lineage.Traces.Single();
            List<Candidate> cards = trace.Candidates.Where(c => c.Kind == CandidateKind.Card).ToList();
            Assert.That(cards.Select(c => (c.Id, c.CardId, c.Rank)), Is.EqualTo(new[] { ("card:evade_cut", "evade_cut", (int?)2), ("card:iron_block", "iron_block", (int?)1) }));
            Assert.That(cards[0].Name, Is.EqualTo(Names.CardName("evade_cut", 2)));

            LifeStart heir = Inheritance.StartLife(Opened(died).Lineage, 2);
            TakeResult taken = Inheritance.TakeTrace(heir.Lineage, trace.Id, new[] { "card:evade_cut", "card:iron_block" }, 3);
            Expedition raw = Life.LifeSetup(Clone(Life.MakeStart(heir, Plain(heir)))).Expedition;
            Assert.DoesNotThrow(() => raw.Inherit(taken.Taken));
            Assert.That(raw.Mastery.RankOf("evade_cut"), Is.EqualTo(2));
        }

        [Test]
        public void TheCarryover_ReadsItsDroppedCardsAndKindsAsTheSuccessors()
        {
            JsonObject json = Inheritance.ToJson(Inheritance.NewLineage(7, carryOver: true));
            json["Carryover"] = new JsonObject
            {
                ["Cards"] = new List<object>
                {
                    new JsonObject { ["CardId"] = "evade_cut", ["Rank"] = 1, ["Ticks"] = 3 },
                    new JsonObject { ["CardId"] = "shield_bash", ["Rank"] = 2, ["Ticks"] = 9 },
                },
                ["Owned"] = new List<object> { "evade_cut", "shield_bash", "hunter_mark" },
                ["Journal"] = null,
            };
            Lineage old = Inheritance.FromJson(Json.Parse(Json.Stringify(json)));

            Carryover carried = Opened(old).Lineage.Carryover;
            Assert.That(carried.Cards.Select(c => (c.CardId, c.Rank, c.Ticks)), Is.EqualTo(new[] { ("evade_cut", 2, 9) }));
            Assert.That(carried.Owned, Is.EquivalentTo(new[] { "evade_cut", "stone_throw" }));
        }

        // ------------------------------------------------------------------ the log

        [Test]
        public void ALoggedTakeLearnAndTraining_NameTheSuccessor_AndTheTakeReplays()
        {
            var take = new TakenLegacy("trace-9", new[] { new TakenCard("shield_bash", 1, 3, "盾打ち") }, new InheritanceCore.Journal(), 0);
            var log = new LifeLog();
            log.Add(new LogEntry("E", "Inherit", new object[] { take.ToJson() }));
            log.Add(new LogEntry("E", "Learn", new object[] { "whirlwind" }));
            log.Add(new LogEntry("E", "Train", new object[] { "deep_breath" }));
            LifeLog saved = Saved(log);
            Assert.That(((List<object>)((JsonObject)saved[0].Args[0])["Cards"]).Cast<JsonObject>().Select(c => c["CardId"]), Is.EqualTo(new[] { "evade_cut" }));
            Assert.That(saved[1].Args[0], Is.EqualTo("overhead"));
            Assert.That(saved[2].Args[0], Is.EqualTo("iron_block"));

            LifeStart ls = Inheritance.StartLife(Inheritance.NewLineage(31));
            Expedition raw = Life.LifeSetup(Clone(Life.MakeStart(ls, Departure(ls)))).Expedition;
            Assert.Throws<KeyNotFoundException>(() => raw.Inherit(take), "the Expedition itself still refuses the dropped id");
            Expedition again = Life.LifeSetup(Clone(Life.MakeStart(ls, Departure(ls)))).Expedition;
            Assert.DoesNotThrow(() => Recorder.ReplayLife(again, new LifeLog(saved.Take(1))));
            Assert.That(again.Mastery.RankOf("evade_cut"), Is.EqualTo(1));
        }
    }
}
