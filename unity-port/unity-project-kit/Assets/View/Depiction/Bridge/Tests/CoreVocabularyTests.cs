// The demo vocabulary (#188) on screen: what the new core events write, how the eighty cards read,
// and a whole fight with decks drawn from the eighty in which the screen never drifts from the core.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using BattleCore.Tests;
using NUnit.Framework;

namespace Depiction.Bridge.Tests
{
    public class CoreVocabularyTests
    {
        private static readonly IRng NoShuffle = new FixedRng(0.9999999);

        // #1038 took the traits off the starter cards (swordsman_cards_v4 §2.1). The tests that print or play a trait of
        // one of them use a copy that keeps the one the card table lists.
        private static CardDef Listed(CardDef def) =>
            CardCatalog.StarterTableTraits.TryGetValue(def.Id, out BattleCore.Trait trait) ? def with { Trait = trait } : def;

        // ---- the new events, written ----

        [Test]
        public void HpMovedWithoutABlow_IsAnHpChangeCue_WithTheCauseAndTheSign()
        {
            BattleState state = TurnLoop.Start(BattleSetup.Slice(), NoShuffle).State;
            var writer = new CoreScriptWriter(state.EnemyDef);
            writer.Opening(state);
            var events = new List<BattleEvent>
            {
                new TurnStarted(Actor.Player, 1),
                new StatusHpChanged(Actor.Player, StatusKind.Bleed, -4, 46),
                new StatusHpChanged(Actor.Player, StatusKind.Regen, 2, 48),
                new Healed(Actor.Player, 2, 50),
            };
            List<Cue> cues = writer.Write(events, state)[0].Cues.Where(c => c.Kind == CueKind.HpChange).ToList();

            Assert.That(cues.Select(c => (c.Target, c.Text, c.Amount, c.HpAfter)), Is.EqualTo(new[]
            {
                (UnitSide.Player, "出血", -4, 46), (UnitSide.Player, "再生", 2, 48), (UnitSide.Player, "回復", 2, 50),
            }));
            Assert.That(EffectPlan.StepsOf(new DepictionEvent { Kind = DepictionEventKind.EnemyAction, Cues = cues }).Count(s => s.Id == EffectId.HpDrain), Is.EqualTo(3));
        }

        [Test]
        public void AParryReturn_ShieldsThenWounds_TheAttacker()
        {
            BattleState state = TurnLoop.Start(BattleSetup.Slice(), NoShuffle).State;
            var writer = new CoreScriptWriter(state.EnemyDef);
            writer.Opening(state);
            var events = new List<BattleEvent>
            {
                new CardPlayed(Actor.Player, new CardInstance("side_sweep-0", CardCatalog.SideSweep), 0),
                new Reflected(Actor.Enemy, Actor.Player, 5, 2, 3, 0, 47),
            };
            List<Cue> cues = writer.Write(events, state)[0].Cues;

            Assert.That(cues.Select(c => c.Kind), Is.EqualTo(new[] { CueKind.GuardBlock, CueKind.HpChange }));
            Assert.That(cues[1].Text, Is.EqualTo("見切り"));
            Assert.That(cues[1].Amount, Is.EqualTo(-3));
            Assert.That(cues[1].HpAfter, Is.EqualTo(47));
        }

        [Test]
        public void AStance_FiresItsNameOnce_AndJoinsTheListNotTheChips()
        {
            BattleState state = TurnLoop.Start(BattleSetup.Slice(), NoShuffle).State;
            var writer = new CoreScriptWriter(state.EnemyDef);
            writer.Opening(state);
            StanceDef far = CardCatalog.PurgeFlash.Face.Stance;
            var events = new List<BattleEvent>
            {
                new CardPlayed(Actor.Player, new CardInstance("purge_flash-0", CardCatalog.PurgeFlash), 3),
                new StanceSet(Actor.Player, "purge_flash", "遠間の構え", far),
                new StatusApplied(Actor.Player, Actor.Player, StatusKind.Empower, 2, 2, false),
                new StatusConsumed(Actor.Player, StatusKind.Empower, 1),
            };
            DepictionEvent ev = writer.Write(events, state)[0];

            Assert.That(ev.Cues.Where(c => c.Kind == CueKind.TraitFire).Select(c => c.Text), Is.EqualTo(new[] { "構え・遠間の構え" }));
            Assert.That(ev.Cues.Where(c => c.Kind == CueKind.StatusChange).Select(c => (c.Amount, c.StacksAfter)),
                Is.EqualTo(new[] { (2, 2), (-1, 1) }));
            // battle-visual-v1 §4.6 (#605): the stance is on the list at the edge, not among the chips.
            Assert.That(ev.After.Player.Stances.Select(r => r.Name + "×" + r.Count), Is.EqualTo(new[] { "遠間の構え×1" }));
            Assert.That(ev.After.Player.Statuses.Select(c => c.Label + c.Stacks), Is.EqualTo(new[] { "強化1" }));
        }

        [Test]
        public void TheRootsBreath_StopsTheStanceForATurn_AndTheScreenSaysWhenItStopsAndComesBack()
        {
            // #334 (roster §6.4 root_st): 遠間の構え (Guard at the start of a turn begun at gap 2 or more)
            // placed in turn 1, stopped by the breath in turn 2, back at the start of turn 4. The frame
            // stays; the two lines say what happened.
            var deck = new List<CardInstance> { new CardInstance("purge_flash-0", CardCatalog.PurgeFlash) };
            for (int i = deck.Count; i < Constants.DeckMin; i++) deck.Add(new CardInstance("side_sweep-" + i, CardCatalog.SideSweep));
            BattleState state = TurnLoop.Start(new BattleSetup(Enemies.DistortionRoot, deck, 8, StartGap: 3), NoShuffle).State;
            var writer = new CoreScriptWriter(state.EnemyDef);
            writer.Opening(state);
            var lines = new List<string>();
            void Step(StepResult step)
            {
                foreach (DepictionEvent ev in writer.Write(step.Events, step.State))
                {
                    lines.AddRange(ev.Cues.Where(c => c.Kind == CueKind.TraitFire && c.Target == UnitSide.Player).Select(c => c.Text));
                }
                state = step.State;
            }

            Step(TurnLoop.BeginPlayerTurn(state, NoShuffle));
            Step(TurnLoop.PlayCard(state, "purge_flash-0", NoShuffle));
            for (int turn = 1; turn <= 3; turn++)
            {
                Step(TurnLoop.EndTurn(state, NoShuffle));
                Step(TurnLoop.BeginPlayerTurn(state, NoShuffle));
            }

            Assert.That(lines.Where(t => t.StartsWith("構え")), Is.EqualTo(new[] { "構え・遠間の構え", "構え停止・遠間の構え", "構え復帰・遠間の構え" }));
        }

        [Test]
        public void TheMiasmaShroud_LowersThePlayersPips_AndTheChipNamesTheWord()
        {
            // #51 瘴気纏い (battle_core_v4 §6.2): セルク's 瘴気の儀 takes the top pip off; the screen follows the core.
            var setup = new BattleSetup(Enemies.MiasmaPriest, DeckBuilder.Random(3).Build(), 8);
            BattleState state = TurnLoop.Start(setup, NoShuffle).State;
            var writer = new CoreScriptWriter(state.EnemyDef);
            writer.Opening(state);
            StepResult begin = TurnLoop.BeginPlayerTurn(state, NoShuffle);
            writer.Write(begin.Events, begin.State);
            StepResult end = TurnLoop.EndTurn(begin.State, NoShuffle);
            List<DepictionEvent> written = writer.Write(end.Events, end.State);
            DepictionFrame after = written[written.Count - 1].After;

            Assert.That(end.State.Player.MaxStamina, Is.EqualTo(Constants.BaseMaxStamina - 1));
            Assert.That(after.Player.StaminaMax, Is.EqualTo(end.State.Player.MaxStamina));
            Assert.That(after.Player.Stamina, Is.EqualTo(end.State.Player.Stamina));
            Assert.That(after.Player.Statuses.Select(c => c.Label), Does.Contain("瘴気纏い"));
        }

        [Test]
        public void ATurnEndStance_PlaysInsideTheTurnEnd_BeforeReserve()
        {
            // 根渡り at gap 2 with 4 left: Guard 0 → 5 (the stance) → 8 (構え), all in one turn-end event.
            BattleState state = TurnLoop.Start(BattleSetup.Slice(), NoShuffle).State;
            var writer = new CoreScriptWriter(state.EnemyDef);
            writer.Opening(state);
            var events = new List<BattleEvent>
            {
                new StanceFired(Actor.Player, "root_stride", StanceHook.TurnEnd),
                new GuardGained(Actor.Player, 5, 5),
                new ReserveChecked(Actor.Player, 4, 3, 8),
                new HandDiscarded(Actor.Player, 2),
                new TurnEnded(Actor.Player, 1),
            };
            List<DepictionEvent> written = writer.Write(events, state);

            Assert.That(written, Has.Count.EqualTo(1));
            Assert.That(written[0].Kind, Is.EqualTo(DepictionEventKind.TurnEnd));
            Assert.That(written[0].Cues.Select(c => (c.Kind, c.GuardAfter)), Is.EqualTo(new[]
            {
                (CueKind.GuardGain, 5), (CueKind.StanceCue, 8), (CueKind.DiscardHand, Cue.Unchanged),
            }));
        }

        [Test]
        public void ABreak_DrainsThePlayersPips_AndSettlesTheEnemysStaminaQuietly()
        {
            BattleState state = TurnLoop.Start(BattleSetup.Slice(), NoShuffle).State;
            var writer = new CoreScriptWriter(state.EnemyDef);
            writer.Opening(state);
            var events = new List<BattleEvent>
            {
                new CardPlayed(Actor.Player, new CardInstance("flat_strike-0", CardCatalog.FlatStrike), 0),
                new StaminaBroken(Actor.Player, Actor.Enemy, 1, 9),
                new StaminaBroken(Actor.Enemy, Actor.Player, 2, 8),
            };
            DepictionEvent ev = writer.Write(events, state)[0];

            Assert.That(ev.Cues.Where(c => c.Kind == CueKind.StaminaChange).Select(c => (c.Amount, c.StaminaAfter)),
                Is.EqualTo(new[] { (-2, 8) }), "only the player's pips are on screen");
            Assert.That(ev.After.Enemy.Stamina, Is.EqualTo(9));
        }

        // ---- the eighty, as printed ----

        [Test]
        public void TheCardText_ReadsTheNewWords()
        {
            Assert.Multiple(() =>
            {
                // A card with two traits (none in the catalog since v4.10 dropped #80 背水の陣, #824).
                var twoTraits = new CardDef("two_traits", "二つの特性", BattleAttribute.Attack, 1, new Face(Power: 8, Reach: new Reach(1, 2)),
                    new BattleCore.Trait(BattleCore.TraitCondition.GapAtLeast, BattleCore.TraitEffect.PowerBonus, 5, Threshold: 2),
                    ExtraTrait: new BattleCore.Trait(BattleCore.TraitCondition.Desperate, BattleCore.TraitEffect.PowerBonus, 3));
                Assert.That(CardFaceText.ConditionText(twoTraits), Is.EqualTo("間合いが 2 以上なら、威力 +5。出す前のスタミナが 2 以下なら、威力 +3"));
                Assert.That(CardFaceText.ConditionText(Listed(CardCatalog.WaterStance)), Is.EqualTo("出すとき、このターンに自分が動いた後なら、この札のコスト −1"));
                Assert.That(CardFaceText.ConditionText(CardCatalog.WaterStance), Is.EqualTo(""), "a starter card has no conditional effect (#1038)");
                // 気迫's trait, on a card of its own since v4.11 dropped #20 (#898).
                var roar = new CardDef("roar", "気迫", BattleAttribute.Skill, 1, new Face(Reach: new Reach(0, 2)),
                    new BattleCore.Trait(BattleCore.TraitCondition.FoeHas, BattleCore.TraitEffect.Status, Watch: StatusKind.Bleed,
                        Grant: new StatusGrant(StatusKind.Fragile, 2)));
                Assert.That(CardFaceText.ConditionText(roar), Is.EqualTo("敵に出血が付いていれば、脆化 2 も付ける"));
                Assert.That(CardFaceText.ConditionText(CardCatalog.Resolve), Is.EqualTo("出す前のスタミナが 2 以下なら、再生 +1"));
                Assert.That(CardFaceText.ConditionText(CardCatalog.PurgeFlash), Is.EqualTo("出すとき、敵に脆化が付いていれば、このターンの次の攻撃の威力 +5"), "v4.13 (#999)");
                Assert.That(CardFaceText.ConditionText(CardCatalog.SideSweep), Is.EqualTo(""));
                Assert.That(CoreText.Describe(CardCatalog.Focus.Face, CardCatalog.Focus.Attributes),
                    Is.EqualTo("自分に集中を 2 付与する。自分に強化を 2 付与する。カードを 1 枚引く。"));
                Assert.That(CoreText.Describe(CardCatalog.FlatStrike.Face, CardCatalog.FlatStrike.Attributes), Is.EqualTo("敵に 4 ダメージ。崩し 1。"));
                Assert.That(CoreText.Describe(CardCatalog.FirstAid.Face, CardCatalog.FirstAid.Attributes), Is.EqualTo("HP を 15 回復する。"));
                Assert.That(CoreText.Describe(new Face(Stance: new StanceDef(StanceHook.TurnStart, Guard: 3)), BattleAttribute.Stance), Is.EqualTo("構え: ターン開始 Guard +3。"));
                Assert.That(CoreText.StanceText(CardCatalog.WaterStance.Face.Stance), Is.EqualTo("間合い 2 以上で始まるターンにスタミナ回復 +2"));
                // 霞み足's stance, kept as a bare stance since v4.11 dropped #70 (#898): the one TurnEnd stance with both gains.
                Assert.That(CoreText.StanceText(new StanceDef(StanceHook.TurnEnd, StanceWhen.GapAtLeast, Threshold: 2, Guard: 3, NextRecovery: 2)),
                    Is.EqualTo("間合い 2 以上で終えたターンに Guard +3、次のスタミナ回復 +2"));
                Assert.That(CoreText.StanceText(CardCatalog.PriestPrayer.Face.Stance), Is.EqualTo("被弾のたび（ターン 1 回）スタミナ +1、Guard +3"));
                Assert.That(CoreText.StanceText(CardCatalog.IronWall.Face.Stance), Is.EqualTo("毎ターン 1 回、防御のカードのコスト −1"), "#333: 鉄壁の構え");
                Assert.That(CoreText.Describe(CardCatalog.IronWall.Face, CardCatalog.IronWall.Attributes), Is.EqualTo("構え: 毎ターン 1 回、防御のカードのコスト −1。"));
                Assert.That(CoreText.StanceText(new StanceDef(StanceHook.StatusOnAttack, Status: StatusKind.Bleed, StatusStacks: 1)),
                    Is.EqualTo("アタックのたび敵に出血 1"), "#253: with no condition");
                Assert.That(CoreText.StanceText(CardCatalog.AbyssStance.Face.Stance), Is.EqualTo("移動後の攻撃が当たるたび敵に鈍足 2"),
                    "#903: 変幻の構え waits for a move this turn");
                Assert.That(() => CoreText.StanceText(new StanceDef(StanceHook.StatusOnAttack, StanceWhen.OmenAttack, Status: StatusKind.Bleed, StatusStacks: 1)),
                    Throws.InstanceOf<ArgumentOutOfRangeException>(), "a condition with no words throws instead of printing none");
                Assert.That(CoreText.ValueOf(CardCatalog.FirstAid.Face, CardCatalog.FirstAid.Attributes), Is.EqualTo("15"));
            });
        }

        // #769: the face column of swordsman_cards_v4 §3, copied word for word, so the table and the
        // card read the same. #83 竜鱗の構え and v4.10's #84 / #85 are in the table but not in the catalog yet.
        [TestCase("water_stance", "間合い 2 以上で始まるターンにスタミナ回復 +2")]
        [TestCase("iron_wall", "毎ターン 1 回、防御のカードのコスト −1")]
        [TestCase("priest_prayer", "被弾のたび（ターン 1 回）スタミナ +1、Guard +3")]
        [TestCase("purge_flash", "間合い 2 以上で始まるターンに Guard +3")]
        [TestCase("abyss_stance", "移動後の攻撃が当たるたび敵に鈍足 2")]
        [TestCase("root_stride", "間合い 2 以上で終えたターンに Guard +5")]
        [TestCase("root_bind", "敵が自ら動くと崩し 1")]
        [TestCase("spear_wall", "被弾のたび敵に出血 1")]
        [TestCase("keen_eye", "予兆が攻撃のターン開始に Guard +3")]
        [TestCase("anchor_stance", "押す / 引くを受けない")]
        [TestCase("wolf_stance", "出血中の敵へ 威力 +3")]
        [TestCase("backwater", "攻撃の威力 ×3、受けるダメージ ×2")]
        [TestCase("awakening", "以後に出す札の威力 +5、Guard +5、移動 +1")]
        public void EveryStanceCard_ReadsAsTheTableFace(string id, string tableFace)
        {
            Assert.That(CoreText.StanceText(CardCatalog.ById(id).Face.Stance), Is.EqualTo(tableFace));
        }

        [Test]
        public void TheStanceTableCases_CoverEveryStanceCard()
        {
            var stances = new List<string>();
            foreach (CardDef def in CardCatalog.All)
            {
                if (def.Attributes == BattleAttribute.Stance) stances.Add(def.Id);
            }
            Assert.That(stances, Is.EquivalentTo(new[]
            {
                "water_stance", "iron_wall", "priest_prayer", "purge_flash", "abyss_stance",
                "root_stride", "root_bind", "spear_wall", "keen_eye", "anchor_stance", "wolf_stance",
                "backwater", "awakening",
            }));
        }

        private static readonly string[] TraitTerms =
        {
            "間合い", "無防備", "温存", "連動", "移動後", "予兆", "死力", "初手", "締め", "崩し後", "連打", "手薄", "重撃", "転換", "追撃", "特性",
        };

        [Test]
        public void EveryCard_HasTextForEveryFace_AndWordsForItsFiredEffect()
        {
            foreach (CardDef def in CardCatalog.All)
            {
                string text = CoreText.Describe(def.Face, def.Attributes);
                Assert.That(text, Is.Not.Empty, def.Id);
                if (def.Face.Stance != null) Assert.That(text, Does.Contain("構え: "), def.Id);
                foreach (Trait trait in def.AllTraits)
                {
                    FiredEffect fired = CoreText.FiredEffectOf(trait);
                    string line = CoreText.FiredText(trait) + " / " + fired.Side;
                    Assert.That(CoreText.FiredText(trait), Is.Not.Empty, def.Id);
                    Assert.That(fired.Side.Length > 0, Is.EqualTo(fired.Number != FiredNumber.None), def.Id + ": " + line);
                    // #1040: neither the names of the conditions nor those of the effects are said in a battle.
                    foreach (string term in TraitTerms) Assert.That(line, Does.Not.Contain(term), def.Id);
                }
            }
        }

        [Test]
        public void AHandCard_PrintsTheCostTheCoreWouldTake()
        {
            // 水の構え (cost 2, 連動(M): コスト −1) after a move card: the card prints 1.
            CardDef moved = Listed(CardCatalog.WaterStance);
            var deck = new List<CardInstance>
            {
                new CardInstance("dash_in-0", CardCatalog.DashIn),
                new CardInstance("water_stance-0", moved),
            };
            for (int i = 0; i < 18; i++) deck.Add(new CardInstance("filler-" + i, CardCatalog.Brace));
            BattleState state = TurnLoop.Start(new BattleSetup(RulePolearm.Def, deck, BattleSetup.SliceFieldCells), NoShuffle).State;
            state = TurnLoop.BeginPlayerTurn(state, NoShuffle).State;
            CardInstance water = state.Hand.First(c => c.Def == moved);

            Assert.That(CoreText.Face(water, TurnLoop.Preview(state, water.InstanceId)).Cost, Is.EqualTo(2));
            state = TurnLoop.PlayCard(state, "dash_in-0", NoShuffle).State;
            Assert.That(CoreText.Face(water, TurnLoop.Preview(state, water.InstanceId)).Cost, Is.EqualTo(1));
        }

        // ---- a whole fight with the eighty ----

        [Test]
        public void EveryEventsFrame_AgreesWithTheCore_ForDecksDrawnFromTheEighty()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var deck = RandomDeck(new SeededRng(seed * 7919), 20 + (seed % 21));
                var source = new CoreBattleSource(new BattleSetup(RulePolearm.Def, deck, BattleSetup.SliceFieldCells), seed, suggestCards: true);
                int guard = 0;
                while (!source.Finished && guard++ < 2000)
                {
                    if (source.WaitingForPlayer)
                    {
                        string id = source.SuggestedCardId;
                        if (id.Length > 0)
                        {
                            CardFace face = DepictionText.Find(source.Frame.Hand, id);
                            DepictionEvent played;
                            Assert.That(source.TryPlay(id, DepictionText.RequiredZone(face.Aim), out played), Is.EqualTo(PlayVerdict.Accepted), "seed " + seed + " " + id);
                        }
                        else
                        {
                            source.EndTurn();
                        }
                    }
                    else
                    {
                        source.AdvanceAuto();
                    }

                    if (!source.WaitingForPlayer && !source.Finished) continue;
                    BattleState state = source.State;
                    DepictionFrame frame = source.Frame;
                    string at = "seed " + seed + " turn " + state.Turn;
                    Assert.That(frame.Player.Hp, Is.EqualTo(state.Player.Hp), at);
                    Assert.That(frame.Player.Guard, Is.EqualTo(state.Player.Guard), at);
                    Assert.That(frame.Player.Stamina, Is.EqualTo(state.Player.Stamina), at);
                    Assert.That(frame.Enemy.Hp, Is.EqualTo(state.Enemy.Hp), at);
                    Assert.That(frame.Enemy.Guard, Is.EqualTo(state.Enemy.Guard), at);
                    Assert.That(frame.Enemy.Stamina, Is.EqualTo(state.Enemy.Stamina), at);
                    Assert.That(frame.Player.RangeGlyph, Is.EqualTo(state.Gap.ToString()), at);
                    Assert.That(frame.Player.Statuses.Select(c => c.Label + c.Stacks),
                        Is.EqualTo(CoreText.Chips(state.Player.Statuses).Select(c => c.Label + c.Stacks)), at);
                    // #605: the stances held are the list's rows, one per name with its count.
                    List<string> held = state.Player.StanceList.Select(e => NameOf(e.Source)).Where(n => n.Length > 0).ToList();
                    Assert.That(frame.Player.Stances.Sum(r => r.Count), Is.EqualTo(held.Count), at);
                    Assert.That(frame.Player.Stances.Select(r => r.Name), Is.EquivalentTo(held.Distinct()), at);
                    Assert.That(frame.Enemy.Statuses.Select(c => c.Label + c.Stacks),
                        Is.EqualTo(CoreText.Chips(state.Enemy.Statuses).Select(c => c.Label + c.Stacks)), at);
                    Assert.That(frame.Hand.Select(c => c.Id), Is.EqualTo(state.Hand.Select(c => c.InstanceId)), at);
                    foreach (CardFace face in frame.Hand)
                    {
                        CardInstance card = state.Hand.First(c => c.InstanceId == face.Id);
                        Assert.That(face.Cost, Is.EqualTo(TurnLoop.CostNow(state, card.Def)), at + " " + face.Id);
                    }
                }
                Assert.That(source.Finished, Is.True, "seed " + seed + " ends one way or the other");
            }
        }

        private static string NameOf(string cardId)
        {
            return string.IsNullOrEmpty(cardId) ? "" : CardCatalog.ById(cardId).Name;
        }

        /// <summary>A legal deck (§8): at most three of a kind, drawn from the eighty. Stance cards have no cap (§4, v4.4).</summary>
        private static List<CardInstance> RandomDeck(IRng rng, int size)
        {
            var counts = new Dictionary<string, int>();
            var deck = new List<CardInstance>();
            while (deck.Count < size)
            {
                CardDef def = CardCatalog.All[(int)(rng.NextDouble() * CardCatalog.All.Count) % CardCatalog.All.Count];
                int held;
                counts.TryGetValue(def.Id, out held);
                if (held >= Constants.CopiesMax) continue;
                counts[def.Id] = held + 1;
                deck.Add(new CardInstance(def.Id + "-" + held, def));
            }
            return deck;
        }
    }
}
