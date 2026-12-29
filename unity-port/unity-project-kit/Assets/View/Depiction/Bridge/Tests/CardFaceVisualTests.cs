// #242: the card face of battle-visual-v1 as the script carries it — the lamp for each enemy (§6.3),
// the values and rows (§6.1), the conditional effect (#1039), the hover line (§7.2), the detail (§7.4), and the status
// chips' panel text (§7.3). Runs under `dotnet test` (Depiction.Bridge.Tests.csproj) and in Unity's
// EditMode runner from the same file.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using NUnit.Framework;

namespace Depiction.Bridge.Tests
{
    public class CardFaceVisualTests
    {
        private static readonly IRng NoShuffle = new FixedRng(0.9999999);

        // #1038 took the traits off the starter cards (swordsman_cards_v4 §2.1). These tests read a trait's words and
        // lamp on a copy that keeps the one the card table lists.
        private static CardDef Listed(CardDef def) =>
            CardCatalog.StarterTableTraits.TryGetValue(def.Id, out Trait trait) ? def with { Trait = trait } : def;

        private static readonly CardDef Kesa = Listed(CardCatalog.KesaCut);

        private static readonly CardDef[] Hand =
        {
            Kesa, CardCatalog.BloodDance, Listed(CardCatalog.Brace), CardCatalog.BackLeap, CardCatalog.PurgeFlash,
        };

        /// <summary>Two 瘴牙の走竜 side by side past turn 1's start, the first one <paramref name="gap"/> away.</summary>
        private static BattleState TwoHounds(int gap)
        {
            var setup = new BattleSetup(Enemies.ShadowHound, Cards.BuildDeck(Hand, 1), 8,
                StartGap: gap, MoreEnemies: new[] { Enemies.ShadowHound });
            BattleState state = TurnLoop.Start(setup, NoShuffle).State;
            return TurnLoop.BeginPlayerTurn(state, NoShuffle).State;
        }

        /// <summary>The polearm alone at the given gap, past turn 1's start.</summary>
        private static BattleState Polearm(int gap)
        {
            var setup = new BattleSetup(Enemies.PolearmWarped, Cards.BuildDeck(Hand, 1), BattleSetup.SliceFieldCells, StartGap: gap);
            BattleState state = TurnLoop.Start(setup, NoShuffle).State;
            return TurnLoop.BeginPlayerTurn(state, NoShuffle).State;
        }

        private static string Id(BattleState state, CardDef def)
        {
            return state.Hand.First(c => c.Def == def).InstanceId;
        }

        private static bool Lit(BattleState state, CardDef def, out List<bool> perEnemy)
        {
            return CardFaceText.Lamps(state, Id(state, def), out perEnemy);
        }

        // ---- §6.3 the lamp --------------------------------------------------------------------

        [Test]
        public void ACardAimedAtOne_Lights_WhenAnyEnemyInReachSatisfiesIt_AndKeepsEachEnemysVerdict()
        {
            BattleState state = TwoHounds(0);
            Assert.That(new[] { state.GapTo(0), state.GapTo(1) }, Is.EqualTo(new[] { 0, 1 }));

            // 袈裟斬り (0〜1, 間合い 0 → +5): both hounds are in reach, only the first stands adjacent.
            bool lit = Lit(state, Kesa, out List<bool> perEnemy);

            Assert.That(lit, Is.True);
            Assert.That(perEnemy, Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void TheFramedEnemy_ReLightsTheLamp_FromTheVerdictTheScriptCarries()
        {
            BattleState state = TwoHounds(1);
            Assert.That(new[] { state.GapTo(0), state.GapTo(1) }, Is.EqualTo(new[] { 1, 2 }));
            CardInstance card = state.Hand.First(c => c.Def == CardCatalog.BloodDance);
            CardFace face = CoreText.Face(card, TurnLoop.Preview(state, card.InstanceId), false);
            face.TraitLit = CardFaceText.Lamps(state, card.InstanceId, out face.LitOn);

            // 血の舞 (0〜2, 間合い 2 以上 → 出血 +1; 伸び突き read 連動(Sk) from v4.13, #999): lit in the hand because the
            // second hound stands at 2.
            Assert.That(face.TraitLit, Is.True);
            Assert.That(face.LitFor(0), Is.False, "framing the hound at 1 puts the lamp out");
            Assert.That(face.LitFor(1), Is.True);
        }

        [Test]
        public void ACardThatHoldsOnlyOutOfReach_StaysDark()
        {
            // 血の舞 at a gap of 3: 間合い 2 以上 holds, but 0〜2 does not reach the polearm.
            BattleState state = Polearm(3);
            CardInstance card = state.Hand.First(c => c.Def == CardCatalog.BloodDance);
            Assert.That(TurnLoop.Preview(state, card.InstanceId)!.TraitHolds, Is.True, "the condition itself holds");

            Assert.That(Lit(state, CardCatalog.BloodDance, out List<bool> perEnemy), Is.False);
            Assert.That(perEnemy, Is.EqualTo(new[] { false }));
        }

        [Test]
        public void ASelfCard_ReadsTheNearestEnemy_AndCarriesNoVerdictPerEnemy()
        {
            BattleState state = TwoHounds(0);
            var attack = new Omen("bite", new OmenLabel(OmenKind.Attack));
            var guard = new Omen("crouch", new OmenLabel(OmenKind.Guard));

            // 後ろ跳び (予兆が攻撃 → Guard +3) reads the nearest hound, the first one.
            BattleState nearAttacks = state.WithOmen(0, attack).WithOmen(1, guard);
            BattleState farAttacks = state.WithOmen(0, guard).WithOmen(1, attack);

            Assert.That(Lit(nearAttacks, CardCatalog.BackLeap, out List<bool> perEnemy), Is.True);
            Assert.That(perEnemy, Is.Empty, "a card aimed at nobody has one lamp everywhere");
            Assert.That(Lit(farAttacks, CardCatalog.BackLeap, out _), Is.False, "the far hound's attack is not read");
        }

        [Test]
        public void ACardWithNoTrait_IsNeverLit()
        {
            var setup = new BattleSetup(Enemies.PolearmWarped, Cards.BuildDeck(new[] { CardCatalog.SideSweep, CardCatalog.KesaCut }, 3),
                BattleSetup.SliceFieldCells, StartGap: 0);
            BattleState state = TurnLoop.BeginPlayerTurn(TurnLoop.Start(setup, NoShuffle).State, NoShuffle).State;

            Assert.That(Lit(state, CardCatalog.SideSweep, out List<bool> perEnemy), Is.False);
            Assert.That(perEnemy, Is.Empty);
        }

        [Test]
        public void TheWritersHand_CarriesTheAggregatedLamp()
        {
            var setup = new BattleSetup(Enemies.ShadowHound, Cards.BuildDeck(Hand, 1), 8,
                StartGap: 1, MoreEnemies: new[] { Enemies.ShadowHound });
            BattleState state = TurnLoop.Start(setup, NoShuffle).State;
            var writer = new CoreScriptWriter(setup.Enemy);
            writer.Opening(state);
            StepResult begin = TurnLoop.BeginPlayerTurn(state, NoShuffle);
            DepictionFrame frame = writer.Write(begin.Events, begin.State)[0].After;

            CardFace thrust = frame.Hand.First(c => c.Name == "血の舞");
            Assert.That(thrust.TraitLit, Is.True, "the hound at 2 satisfies it");
            Assert.That(thrust.LitOn, Is.EqualTo(new[] { false, true }));
        }

        // ---- §6.1 / §9 the face -----------------------------------------------------------------

        [Test]
        public void ACardWithoutAConditionalEffect_PrintsNoneAndHasNoHoverLine(
            [Values("side_sweep", "iron_block", "wrist_cut", "kesa_cut", "observe", "brace", "footwork", "leap_back", "dash_in", "water_stance", "iron_wall")] string id)
        {
            CardFace face = CoreText.FaceOf(CardCatalog.ById(id));

            Assert.That(face.ConditionText, Is.Empty);
            Assert.That(face.HoverLine, Is.Empty);
        }

        /// <summary>#1039: the names the conditional effects had. The sentence says the condition itself, so none of them is left.</summary>
        private static readonly string[] TraitWords =
        {
            "特性", "素直", "初手", "温存", "連打", "連動", "手薄", "無防備", "死力", "締め", "崩し後", "重撃", "転換", "追撃", "ランプ",
        };

        [Test]
        public void NoCardText_NamesATrait()
        {
            var named = new List<string>();
            IEnumerable<CardDef> all = CardCatalog.All.Concat(CardCatalog.All.Select(Listed));
            foreach (CardDef def in all)
            {
                CardFace face = CoreText.FaceOf(def);
                var texts = new List<string> { face.Name, face.Description, face.ConditionText, face.HoverLine, face.Detail.Body, face.Detail.KindLine };
                texts.AddRange(face.TextLines);
                texts.AddRange(face.Detail.Terms.SelectMany(t => new[] { t.Word, t.Meaning }));
                texts.AddRange(DeckBuilder.DetailOf(def).Take(DeckBuilder.DetailOf(def).Count - 1)); // the last line is the flavour text
                foreach (string word in TraitWords)
                    if (texts.Any(t => t.Contains(word))) named.Add(def.Id + " 「" + texts.First(t => t.Contains(word)) + "」 " + word);
            }
            foreach (KeyValuePair<string, string> term in CardFaceText.Glossary)
                foreach (string word in TraitWords)
                    if (term.Key.Contains(word) || term.Value.Contains(word)) named.Add("the glossary's " + term.Key);
            Assert.That(named, Is.Empty);
        }

        [TestCase("kesa_cut", "間合いが 0 なら、威力 +5", "間合いが 0 なら、この札の威力 15 → 20")]
        [TestCase("reach_thrust", "間合いが 2 以上なら、威力 +5", "間合いが 2 以上なら、この札の威力 15 → 20")]
        [TestCase("brace", "出した後のスタミナが 6 以上なら、次のターンの回復 +1", "出した後のスタミナが 6 以上なら、次ターンの回復 3 → 4")]
        [TestCase("keen_eye", "出すとき、敵の予兆が攻撃なら、ドロー +1", "出すとき、敵の予兆が攻撃なら、さらに 1 枚引く")]
        [TestCase("war_cry", "直前に出した札もスキルの札なら、脆化 2 も付ける", "直前に出した札もスキルの札なら、敵に脆化 2 も付ける")]
        [TestCase("back_leap", "敵の予兆が攻撃なら、Guard +3", "敵の予兆が攻撃なら、この札の Guard 4 → 7")]
        [TestCase("body_check", "間合いが 0 なら、威力 +6。その場合、次のターンの回復が 1 減る", "間合いが 0 なら、威力 5 → 11。ただし次ターンの回復 3 → 2")]
        [TestCase("stone_throw", "間合いが 2 以上なら、この札のコスト −1", "間合いが 2 以上なら、この札のコスト 2 → 1")]
        [TestCase("observe", "出した後の手札が 2 枚以下なら、ドロー +1", "出した後の手札が 2 枚以下なら、さらに 1 枚引く")]
        public void TheConditionalEffect_IsOneSentence_AndTheHoverLineGivesTheNumbers(string id, string sentence, string hover)
        {
            CardFace face = CoreText.FaceOf(AsSection9(Listed(CardCatalog.ById(id))));

            Assert.That(face.ConditionText, Is.EqualTo(sentence));
            Assert.That(face.HoverLine, Is.EqualTo(hover));
        }

        /// <summary>
        /// battle-visual-v1 §9's samples were written on the v4.12 traits. swordsman_cards_v4 v4.13 (#999) gave 伸び突き
        /// 連動(Sk) and 見切りの目 崩し後, so these two samples read on a copy that keeps the trait §9 shows.
        /// </summary>
        private static CardDef AsSection9(CardDef def) => def.Id switch
        {
            "reach_thrust" => def with { Trait = new Trait(BattleCore.TraitCondition.GapAtLeast, BattleCore.TraitEffect.PowerBonus, 5, Threshold: 2) },
            "keen_eye" => def with { Trait = new Trait(BattleCore.TraitCondition.OmenIs, BattleCore.TraitEffect.Draw, 1, Omen: OmenKind.Attack) },
            _ => def,
        };

        [TestCase("reach_thrust", "このターンに先にスキルの札を出していれば、威力 +5")]
        [TestCase("keen_eye", "出すとき、敵のスタミナが 3 未満なら、ドロー +1")]
        [TestCase("guard_thrust", "このターンに先に防御の札を出していれば、この札の Guard の半分（切り上げ）を威力に足す")]
        [TestCase("rising_cut", "自分に集中が付いていれば、威力 +3")]
        public void TheCardsV413Rewrote_ReadTheirNewCondition(string id, string sentence)
        {
            Assert.That(CoreText.FaceOf(CardCatalog.ById(id)).ConditionText, Is.EqualTo(sentence));
        }

        [Test]
        public void OnlyTheHeavyBlow_CutsTheNextRecovery()
        {
            foreach (CardDef def in CardCatalog.All)
                Assert.That(CoreText.FaceOf(def).CutsRecovery, Is.EqualTo(def.AllTraits.Any(t => t.Effect == TraitEffect.HeavyBlow)), def.Id);
        }

        [Test]
        public void TheCardWithTwoConditionalEffects_SaysOneSentenceEach()
        {
            // No catalog card carries two traits since v4.10 dropped #80 背水の陣 (#824); the core still can.
            var twoTraits = new CardDef("two_traits", "二つの特性", BattleAttribute.Attack, 1, new Face(Power: 8, Reach: new Reach(1, 2)),
                new BattleCore.Trait(BattleCore.TraitCondition.GapAtLeast, BattleCore.TraitEffect.PowerBonus, 5, Threshold: 2),
                ExtraTrait: new BattleCore.Trait(BattleCore.TraitCondition.Desperate, BattleCore.TraitEffect.PowerBonus, 3));
            CardFace face = CoreText.FaceOf(twoTraits);

            Assert.That(face.ConditionText, Is.EqualTo("間合いが 2 以上なら、威力 +5。出す前のスタミナが 2 以下なら、威力 +3"));
            Assert.That(face.HoverLine, Does.Contain("。"), "two sentences, one per trait");
        }

        [Test]
        public void StatusesLeadTheRows_AndAreNeverAValueColumn()
        {
            CardFace body = CoreText.FaceOf(CardCatalog.ById("body_check"));
            CardFace stone = CoreText.FaceOf(CardCatalog.ById("stone_throw"));
            CardFace cry = CoreText.FaceOf(CardCatalog.ById("war_cry"));

            Assert.That(body.TextLines.First(), Is.EqualTo("敵に 鈍足 2"));
            Assert.That(stone.TextLines.First(), Is.EqualTo("敵に 脆化 2・威圧 2"));
            Assert.That(cry.TextLines, Is.EqualTo(new[] { "敵に 威圧 2", "自分に 強化 2" }));
            Assert.That(body.Values.Select(v => v.Kind), Is.EqualTo(new[] { CardValueKind.Power }));
        }

        [Test]
        public void AMoveIsAValueColumn_WithItsWord()
        {
            CardFace leap = CoreText.FaceOf(CardCatalog.BackLeap);

            Assert.That(leap.Values.Select(v => v.Kind), Is.EqualTo(new[] { CardValueKind.Back, CardValueKind.Guard }));
            Assert.That(leap.Values.Select(v => v.Word + " " + v.Number), Is.EqualTo(new[] { "離れる 2", "Guard 4" }));
        }

        [Test]
        public void AStanceCard_HasNoValues_AndItsRowsAreLasting()
        {
            CardFace face = CoreText.FaceOf(CardCatalog.PurgeFlash);

            Assert.That(face.Values, Is.Empty);
            Assert.That(face.Lasting, Is.True);
            Assert.That(face.TextLines, Is.EqualTo(new[] { "間合い 2 以上で始まるターンに Guard +3" }));
        }

        [Test]
        public void EveryCatalogCard_KeepsToTheFacesLimits()
        {
            var misfits = new List<string>();
            foreach (CardDef def in CardCatalog.All)
            {
                CardFace face = CoreText.FaceOf(def);
                if (face.Values.Count > CardFaceText.MaxValues) misfits.Add(def.Name + ": " + face.Values.Count + " values");
                int rows = face.Lasting ? CardFaceText.MaxLastingLines : CardFaceText.MaxTextLines;
                if (face.TextLines.Count > rows) misfits.Add(def.Name + ": " + face.TextLines.Count + " rows");
                bool conditional = def.AllTraits.Count > 0;
                if ((face.ConditionText.Length > 0) != conditional) misfits.Add(def.Name + ": 「" + face.ConditionText + "」");
                if ((face.HoverLine.Length > 0) != conditional) misfits.Add(def.Name + ": hover 「" + face.HoverLine + "」");
                if (face.PrintedCost != def.Cost) misfits.Add(def.Name + ": printed cost " + face.PrintedCost);
                if (face.Detail == null || face.Detail.Body.Length == 0) misfits.Add(def.Name + ": no detail");
            }
            Assert.That(misfits, Is.Empty);
        }

        [Test]
        public void TheDiscountedCost_IsMarked()
        {
            BattleState state = Polearm(2);
            var setup = new BattleSetup(Enemies.PolearmWarped, Cards.BuildDeck(new[] { CardCatalog.ById("stone_throw") }, 6),
                BattleSetup.SliceFieldCells, StartGap: 2);
            state = TurnLoop.BeginPlayerTurn(TurnLoop.Start(setup, NoShuffle).State, NoShuffle).State;
            CardInstance card = state.Hand.First();
            CardFace face = CoreText.Face(card, TurnLoop.Preview(state, card.InstanceId), false);

            Assert.That(face.PrintedCost, Is.EqualTo(2));
            Assert.That(face.Cost, Is.EqualTo(1), "石礫 costs one less from a gap of 2");
            Assert.That(face.CostDrop, Is.EqualTo(1));
        }

        // ---- §7.4 the detail ---------------------------------------------------------------------

        [Test]
        public void TheDetail_NamesOneAttribute_TheTargetAndTheReach()
        {
            CardDetail kesa = CoreText.FaceOf(Kesa).Detail;
            CardDetail brace = CoreText.FaceOf(Listed(CardCatalog.Brace)).Detail;

            Assert.That(kesa.Name, Is.EqualTo("袈裟斬り"));
            Assert.That(kesa.KindLine, Is.EqualTo("攻撃 ・ 敵 1 体 ・ 間合い 0〜1"));
            Assert.That(kesa.Body, Does.Contain("間合いが 0 なら、この札の威力 15 → 20"));
            Assert.That(brace.KindLine, Is.EqualTo("防御 ・ 自分"));
            Assert.That(brace.Body, Does.StartWith("Guard 9 を得る。"));
        }

        [Test]
        public void TheDetail_ListsTheTermsTheCardUses_WithTheirMeaning()
        {
            CardDetail body = CoreText.FaceOf(CardCatalog.ById("body_check")).Detail;

            Assert.That(body.Terms.Select(t => t.Word), Is.EqualTo(new[] { "間合い" }));
            Assert.That(body.Terms[0].Meaning, Is.EqualTo("自分と相手のあいだの空きマスの数。0 は隣り合っている"));
        }

        // ---- §7.3 the status chips ----------------------------------------------------------------

        [Test]
        public void AWordPutOnTheOpponent_IsASquareChip_WithItsEffectAndDecay()
        {
            StatusChip bleed = StatusChipText.Chip(StatusKind.Bleed, 2);

            Assert.That(bleed.Kind, Is.EqualTo(ChipKind.OnFoe));
            Assert.That(bleed.Title, Is.EqualTo("出血 2"));
            Assert.That(bleed.Group, Is.EqualTo("相手に付ける系"));
            Assert.That(bleed.Effect, Is.EqualTo("ターン開始に HP −2×スタック（いまは −4）"));
            Assert.That(bleed.Decay, Is.EqualTo("ターンごとに 1 減る"));
        }

        [Test]
        public void TheStatusTable_WritesEachPanel()
        {
            Assert.Multiple(() =>
            {
                Assert.That(StatusChipText.Chip(StatusKind.Fragile, 1).Effect, Is.EqualTo("次に受ける攻撃の威力が 1.5 倍（Guard で引く前の値）"));
                Assert.That(StatusChipText.Chip(StatusKind.Fragile, 1).Decay, Is.EqualTo("効くと 1 減る"));
                Assert.That(StatusChipText.Chip(StatusKind.Intimidate, 2).Effect, Is.EqualTo("次の行動の威力と Guard が −3"));
                Assert.That(StatusChipText.Chip(StatusKind.Fatigue, 2).Effect, Is.EqualTo("次のターン開始のスタミナ回復が −1"));
                Assert.That(StatusChipText.Chip(StatusKind.Empower, 2).Effect, Is.EqualTo("次の攻撃の威力が 1.5 倍"));
                Assert.That(StatusChipText.Chip(StatusKind.Regen, 3).Effect, Is.EqualTo("ターン開始に HP +2×スタック（いまは +6）"));
                Assert.That(StatusChipText.Chip(StatusKind.Parry, 1).Decay, Is.EqualTo("効くと 1 減る（Guard 0 で受けたときは減らない）"));
                Assert.That(StatusChipText.Chip(StatusKind.Regen, 3).Kind, Is.EqualTo(ChipKind.OnSelf));
                Assert.That(StatusChipText.Chip(StatusKind.Regen, 3).Group, Is.EqualTo("自分に付ける系"));
                Assert.That(StatusChipText.Chip(StatusKind.Binding, 1).Kind, Is.EqualTo(ChipKind.Boss));
            });
        }

        [Test]
        public void EveryStatusWord_HasAPanel()
        {
            foreach (StatusKind kind in Enum.GetValues(typeof(StatusKind)))
            {
                StatusChip chip = StatusChipText.Chip(kind, 1);
                Assert.That(chip.Effect, Is.Not.Empty, kind.ToString());
                Assert.That(chip.Decay, Is.Not.Empty, kind.ToString());
                Assert.That(chip.Group, Is.Not.Empty, kind.ToString());
            }
        }

        [Test]
        public void TheSameStanceTwice_IsOneRow_WhosePanelSaysItWorksTwice()
        {
            // §4.6 / §7.3 永続の状態 (#605): the stance frame's row carries the panel text.
            List<StanceRow> rows = StatusChipText.StanceRows(new[] { "遠間の構え", "遠間の構え" });

            Assert.That(rows, Has.Count.EqualTo(1));
            Assert.That(rows[0].Count, Is.EqualTo(2));
            Assert.That(StanceList.PanelTitle(rows[0]), Is.EqualTo("遠間の構え ×2"));
            Assert.That(rows[0].Effect, Does.StartWith("間合い 2 以上で始まるターンに Guard +3"));
            Assert.That(rows[0].Effect, Does.EndWith("（2 枚ぶん、2 倍効く）"));
            Assert.That(rows[0].Decay, Is.EqualTo("減らない（永続）"));
            Assert.That(StatusChipText.StanceChip("遠間の構え", 2).Title, Is.EqualTo("遠間の構え ×2"), "the bridge's own title agrees");
            List<StanceRow> once = StatusChipText.StanceRows(new[] { "遠間の構え" });
            Assert.That(StanceList.PanelTitle(once[0]), Is.EqualTo("遠間の構え"), "once prints no ×1");
            Assert.That(once[0].Effect, Does.Not.Contain("倍効く"));
        }

        [Test]
        public void TheWritersUnits_CarryThePanelText()
        {
            BattleState state = Polearm(1);
            state = state with { Player = state.Player with { Statuses = StatusSet.Of((StatusKind.Regen, 2)) } };
            var writer = new CoreScriptWriter(state.EnemyDef);

            DepictionFrame frame = writer.Opening(state);

            StatusChip regen = frame.Player.Statuses.Single(c => c.Label == "再生");
            Assert.That(regen.Effect, Is.EqualTo("ターン開始に HP +2×スタック（いまは +4）"));
            Assert.That(regen.Kind, Is.EqualTo(ChipKind.OnSelf));
        }
    }
}
