using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using BattleCore;

namespace BattleCore.Tests
{
    /// <summary>
    /// The demo vocabulary (#188): the status words (§5 / §5.1 / §19.5 S13), the trait
    /// conditions and effects (§2.3), heal and 崩し, and the stance slot with its exile pile (§4).
    ///
    /// Every scenario runs through the real TurnLoop (Start → BeginPlayerTurn → PlayCard → EndTurn).
    /// A state is hand-set only where a test needs a status, a number or a stance the opening does
    /// not give. The deck is dealt in order (FixedRng(0.999…) makes the shuffle a no-op) on an
    /// 8-cell line with the player on cell 2, so a start gap of n puts the first enemy on cell 3 + n.
    /// </summary>
    public class VocabularyTests
    {
        private const int Cells = 8;

        private static readonly IRng NoRng = new FixedRng(0.9999999);

        // ---- Fixtures ----

        private static readonly EnemyActionDef Wait =
            Fixtures.EnemyAction("wait", face: new Face(), attributes: BattleAttribute.Guard, targets: TargetKind.Self);

        /// <summary>An enemy that never touches the player: every branch is a Guard action with no Guard. HP 60, stamina 10, recovery 2.</summary>
        private static readonly EnemyDef Idle = Fixtures.Enemy("idle", atZero: Wait, atOneToTwo: Wait, atThreePlus: Wait);

        /// <summary>A fixture enemy whose 1〜2 branch is a cost-3 blow, so one point of 崩し decides whether it can pay.</summary>
        private static EnemyDef Brute() =>
            Fixtures.Enemy("brute", atOneToTwo: Fixtures.EnemyAction("heavy", column: 3, face: new Face(Power: 9, Reach: new Reach(1, 2))));

        private static readonly CardDef Filler =
            Fixtures.Card("filler", 1, new Face(Guard: 1), BattleAttribute.Guard, targets: TargetKind.Self);

        private static readonly CardDef Block =
            Fixtures.Card("block", 1, new Face(Guard: 4), BattleAttribute.Guard, targets: TargetKind.Self);

        private static readonly CardDef StepIn =
            Fixtures.Card("step_in", 1, new Face(Move: 1), BattleAttribute.None, targets: TargetKind.Self);

        private static readonly CardDef StepOut =
            Fixtures.Card("step_out", 1, new Face(Move: -1), BattleAttribute.None, targets: TargetKind.Self);

        private static readonly CardDef Breathe =
            Fixtures.Card("breathe", 1, new Face(StaminaGain: 1), BattleAttribute.Skill, targets: TargetKind.Self);

        // #1038 took the traits off the starter cards (swordsman_cards_v4 §2.1). The tests that pinned a §2.3 effect on
        // one of them play a copy that keeps the trait the card table lists, so the effect is still held.
        private static CardDef Listed(CardDef def) => def with { Trait = CardCatalog.StarterTableTraits[def.Id] };

        private static readonly CardDef MovedWaterStance = Listed(CardCatalog.WaterStance);

        private static readonly CardDef ThinObserve = Listed(CardCatalog.Observe);

        private static readonly CardDef FirstPlayFootwork = Listed(CardCatalog.Footwork);

        private static readonly CardDef ReserveBrace = Listed(CardCatalog.Brace);

        /// <summary>A single attack of the given power at reach 0〜1.</summary>
        private static CardDef Jab(int power, int column = 1) => Fixtures.Card("jab" + power, column, new Face(Power: power));

        /// <summary>An attack of two blows of the given power at reach 0〜1 (§2.4 hits).</summary>
        private static CardDef TwoHits(int power) => Fixtures.Card("two_hits" + power, 1, new Face(Power: power, Hits: 2));

        // ---- Helpers ----

        /// <summary>The cards in this order, padded with fillers to one full hand.</summary>
        private static List<CardInstance> Deck(IReadOnlyList<CardDef> cards)
        {
            var deck = new List<CardInstance>();
            for (int i = 0; i < cards.Count; i++) deck.Add(new CardInstance(cards[i].Id + "-" + i, cards[i]));
            for (int i = deck.Count; i < Constants.HandDraw; i++) deck.Add(new CardInstance(Filler.Id + "-" + i, Filler));
            return deck;
        }

        private static BattleState Started(int gap, EnemyDef enemy, params CardDef[] cards) =>
            TurnLoop.Start(new BattleSetup(enemy, Deck(cards), Cells, StartGap: gap), NoRng).State;

        /// <summary>A battle on turn 1, waiting for the player's first card.</summary>
        private static BattleState Opened(int gap, EnemyDef enemy, params CardDef[] cards) =>
            TurnLoop.BeginPlayerTurn(Started(gap, enemy, cards), NoRng).State;

        /// <summary>Two fixture enemies side by side: "a" adjacent (a 5-power hit at 0〜1), "b" at gap 1 (a 4-power hit at 1〜2).</summary>
        private static BattleState OpenedAgainstTwo(params CardDef[] cards)
        {
            var setup = new BattleSetup(
                Fixtures.Enemy("a"), Deck(cards), Cells, StartGap: 0, MoreEnemies: new[] { Fixtures.Enemy("b") });
            return TurnLoop.BeginPlayerTurn(TurnLoop.Start(setup, NoRng).State, NoRng).State;
        }

        private static string InHand(BattleState s, string cardId) => s.Hand.First(c => c.Def.Id == cardId).InstanceId;

        private static StepResult Play(BattleState s, string cardId) => TurnLoop.PlayCard(s, InHand(s, cardId), NoRng);

        private static StepResult Begin(BattleState s) => TurnLoop.BeginPlayerTurn(s, NoRng);

        private static StepResult End(BattleState s) => TurnLoop.EndTurn(s, NoRng);

        private static BattleState WithPlayerStatuses(BattleState s, params (StatusKind Kind, int Stacks)[] entries) =>
            s with { Player = s.Player with { Statuses = StatusSet.Of(entries) } };

        private static BattleState WithEnemyStatuses(BattleState s, params (StatusKind Kind, int Stacks)[] entries) =>
            s.WithEnemy(s.Enemy with { Statuses = StatusSet.Of(entries) });

        /// <summary>Asserts that <paramref name="expected"/> appears in <paramref name="actual"/> in this order (gaps allowed).</summary>
        private static void AssertInOrder(IReadOnlyList<BattleEvent> actual, params Type[] expected)
        {
            int cursor = 0;
            foreach (var type in expected)
            {
                int found = -1;
                for (int i = cursor; i < actual.Count; i++)
                {
                    if (actual[i].GetType() == type) { found = i; break; }
                }
                Assert.That(found, Is.GreaterThanOrEqualTo(0),
                    $"{type.Name} is missing after index {cursor} in: {string.Join(", ", actual.Select(e => e.GetType().Name))}");
                cursor = found + 1;
            }
        }

        // ---- §5: the two decay types and the two sides ----

        [TestCase(StatusKind.Slow, StatusDecay.OnTurn, false)]
        [TestCase(StatusKind.Swift, StatusDecay.OnTurn, true)]
        [TestCase(StatusKind.Bleed, StatusDecay.OnTurn, false)]
        [TestCase(StatusKind.Fatigue, StatusDecay.OnTurn, false)]
        [TestCase(StatusKind.Regen, StatusDecay.OnTurn, true)]
        [TestCase(StatusKind.Fragile, StatusDecay.OnUse, false)]
        [TestCase(StatusKind.Intimidate, StatusDecay.OnUse, false)]
        [TestCase(StatusKind.Empower, StatusDecay.OnUse, true)]
        [TestCase(StatusKind.Focus, StatusDecay.OnUse, true)]
        [TestCase(StatusKind.Parry, StatusDecay.OnUse, true)]
        public void EachWord_HasItsDecayType_AndItsSide(StatusKind kind, StatusDecay decay, bool own)
        {
            // §5 の表: 減り方 (ターンで減る / 使うと減る) and 向き (自分に = own).
            Assert.That(Statuses.DecayOf(kind), Is.EqualTo(decay));
            Assert.That(Statuses.IsOwn(kind), Is.EqualTo(own));
        }

        [Test]
        public void TheTurnStartTick_TakesAStackOffTheTurnWords_AndLeavesTheUseWords()
        {
            // §5: ターンで減る型 lose one stack at the holder's turn start; 使うと減る型 wait to be used. All ten words (俊敏 since #48),
            // and the six boss-only words (#51) follow them: 呪縛 is a turn word, 鉤爪 a use word, the other four last the battle.
            // The five words of the lineage bosses (#962) and the two of 蔓冠の大鹿 are turn words.
            var kinds = Enum.GetValues(typeof(StatusKind)).Cast<StatusKind>().ToList();
            var ticked = StatusSet.Of(kinds.Select(k => (k, 2)).ToArray()).TickTurnStart();

            Assert.Multiple(() =>
            {
                Assert.That(kinds, Has.Count.EqualTo(10 + 6 + 5 + 2));
                foreach (var kind in kinds)
                {
                    int expected = Statuses.DecayOf(kind) == StatusDecay.OnTurn ? 1 : 2;
                    Assert.That(ticked.Stacks(kind), Is.EqualTo(expected), kind.ToToken());
                }
            });
        }

        // ---- §5 出血 ----

        [Test]
        public void Bleed_TakesTwoPerStack_AtTheHoldersTurnStart_ThenLosesAStack()
        {
            // §5 出血 / §9 step 3: HP −2 × the stacks held before the tick, then one stack goes (2 → −4, then −2, then gone).
            var s = WithPlayerStatuses(Started(1, Idle), (StatusKind.Bleed, 2));

            var t1 = Begin(s);
            var t2 = Begin(End(t1.State).State);
            var t3 = Begin(End(t2.State).State);

            Assert.Multiple(() =>
            {
                Assert.That(t1.Events.OfType<StatusHpChanged>().Single(), Is.EqualTo(new StatusHpChanged(Actor.Player, StatusKind.Bleed, -4, 46)));
                Assert.That(t1.Events.OfType<StatusTicked>().Single(), Is.EqualTo(new StatusTicked(Actor.Player, StatusKind.Bleed, 1)));
                AssertInOrder(t1.Events, typeof(GuardCleared), typeof(StaminaRecovered), typeof(StatusHpChanged), typeof(StatusTicked), typeof(Drawn));
                Assert.That(t1.State.Player.Hp, Is.EqualTo(46));

                Assert.That(t2.Events.OfType<StatusHpChanged>().Single(), Is.EqualTo(new StatusHpChanged(Actor.Player, StatusKind.Bleed, -2, 44)));
                Assert.That(t2.Events.OfType<StatusTicked>().Single(), Is.EqualTo(new StatusTicked(Actor.Player, StatusKind.Bleed, 0)));
                Assert.That(t2.State.Player.Statuses.Has(StatusKind.Bleed), Is.False);

                Assert.That(t3.Events.OfType<StatusHpChanged>(), Is.Empty);
                Assert.That(t3.State.Player.Hp, Is.EqualTo(44));
            });
        }

        [Test]
        public void Bleed_OnAnEnemy_TicksAtItsOwnTurnStart_BeforeItActs()
        {
            // §5 出血 / §9 step 9: the enemy's own turn start is where its bleed takes HP.
            var s = WithEnemyStatuses(Opened(1, Idle), (StatusKind.Bleed, 2));

            var first = End(s);
            var second = End(Begin(first.State).State);

            Assert.Multiple(() =>
            {
                Assert.That(first.Events.OfType<StatusHpChanged>().Single(), Is.EqualTo(new StatusHpChanged(Actor.Enemy, StatusKind.Bleed, -4, 56)));
                Assert.That(first.Events.OfType<StatusTicked>().Single(), Is.EqualTo(new StatusTicked(Actor.Enemy, StatusKind.Bleed, 1)));
                AssertInOrder(first.Events, typeof(GuardCleared), typeof(StatusHpChanged), typeof(ActionExecuted));
                Assert.That(first.State.Enemy.Hp, Is.EqualTo(56));

                Assert.That(second.Events.OfType<StatusHpChanged>().Single(), Is.EqualTo(new StatusHpChanged(Actor.Enemy, StatusKind.Bleed, -2, 54)));
                Assert.That(second.State.Enemy.Statuses.Has(StatusKind.Bleed), Is.False);
            });
        }

        [Test]
        public void Bleed_CanEndTheBattle_AtThePlayersTurnStart_BeforeAnyDraw()
        {
            // §17.6 F9: HP 0 from the bleed tick is a loss on the spot; step 4 (the draw) never comes.
            var s = Started(1, Idle);
            s = s with { Player = s.Player with { Hp = 3, Statuses = StatusSet.Of((StatusKind.Bleed, 2)) } };

            var begin = Begin(s);

            Assert.Multiple(() =>
            {
                Assert.That(begin.Events.OfType<StatusHpChanged>().Single(), Is.EqualTo(new StatusHpChanged(Actor.Player, StatusKind.Bleed, -3, 0)));
                Assert.That(begin.State.Player.Hp, Is.EqualTo(0));
                Assert.That(begin.State.Result, Is.EqualTo(GameResult.Lost));
                Assert.That(begin.State.Phase, Is.EqualTo(BattlePhase.Finished));
                Assert.That(begin.Events.OfType<Drawn>(), Is.Empty);
                Assert.That(begin.Events.OfType<OmenSet>(), Is.Empty);
                Assert.That(begin.State.Hand, Is.Empty);
                Assert.That(begin.State.DrawPile, Has.Count.EqualTo(Constants.HandDraw));
                Assert.That(begin.Events.Last(), Is.EqualTo(new BattleEnded(Actor.Enemy, GameResult.Lost)));
            });
        }

        [Test]
        public void Bleed_KillingALoneEnemy_AtItsTurnStart_WinsBeforeItActs()
        {
            // §17.6 F9 / §9 step 9: the polearm bleeds out before its sweep, so it never acts.
            var s = Opened(2, RulePolearm.Def);
            Assert.That(s.Omen!.ActionId, Is.EqualTo("sweep"));
            s = s.WithEnemy(s.Enemy with { Hp = 3, Statuses = StatusSet.Of((StatusKind.Bleed, 2)) });

            var end = End(s);

            Assert.Multiple(() =>
            {
                Assert.That(end.Events.OfType<StatusHpChanged>().Single(), Is.EqualTo(new StatusHpChanged(Actor.Enemy, StatusKind.Bleed, -3, 0)));
                Assert.That(end.Events.OfType<ActionExecuted>(), Is.Empty);
                Assert.That(end.Events.OfType<Rested>(), Is.Empty);
                Assert.That(end.Events.OfType<OmenSet>(), Is.Empty);
                Assert.That(end.State.Player.Hp, Is.EqualTo(50));
                Assert.That(end.State.Result, Is.EqualTo(GameResult.Won));
                Assert.That(end.State.Phase, Is.EqualTo(BattlePhase.Finished));
                Assert.That(end.Events.Last(), Is.EqualTo(new BattleEnded(Actor.Player, GameResult.Won)));
            });
        }

        [Test]
        public void Bleed_KillingOneOfTwoEnemies_SkipsItsAction_AndTheOtherStillActs()
        {
            // §7.4 / §17.6 F9: the one that bled out leaves the line without acting; the battle goes on.
            var s = OpenedAgainstTwo();
            s = s.WithEnemy(0, s.Enemies[0].Body with { Hp = 3, Statuses = StatusSet.Of((StatusKind.Bleed, 2)) });

            var end = End(s);

            Assert.Multiple(() =>
            {
                Assert.That(end.Events.OfType<EnemyDefeated>().Single().Unit, Is.EqualTo(0));
                Assert.That(end.Events.OfType<ActionExecuted>().Select(e => e.Unit), Is.EqualTo(new[] { 1 }));
                Assert.That(end.State.Enemies[0].Alive, Is.False);
                Assert.That(end.State.Enemies[0].Omen, Is.Null);
                Assert.That(end.State.Result, Is.EqualTo(GameResult.Ongoing));
            });
        }

        // ---- §5 再生 / 疲労 ----

        [Test]
        public void Regen_GivesTwoPerStack_AtTheHoldersTurnStart_CappedAtMaxHp()
        {
            // §5 再生: HP +2 × stacks at the holder's turn start, never past the maximum.
            var s = Started(1, Idle);
            s = s with { Player = s.Player with { Hp = 40, Statuses = StatusSet.Of((StatusKind.Regen, 3)) } };

            var t1 = Begin(s);
            var between = End(t1.State).State;
            between = between with { Player = between.Player with { Hp = 48 } };
            var t2 = Begin(between);

            Assert.Multiple(() =>
            {
                Assert.That(t1.Events.OfType<StatusHpChanged>().Single(), Is.EqualTo(new StatusHpChanged(Actor.Player, StatusKind.Regen, 6, 46)));
                Assert.That(t1.Events.OfType<StatusTicked>().Single(), Is.EqualTo(new StatusTicked(Actor.Player, StatusKind.Regen, 2)));
                Assert.That(t1.State.Player.Hp, Is.EqualTo(46));

                // Regen 2 would give 4; the maximum lets 2 through.
                Assert.That(t2.Events.OfType<StatusHpChanged>().Single(), Is.EqualTo(new StatusHpChanged(Actor.Player, StatusKind.Regen, 2, 50)));
                Assert.That(t2.State.Player.Hp, Is.EqualTo(50));
                Assert.That(t2.State.Player.Statuses.Stacks(StatusKind.Regen), Is.EqualTo(1));
            });
        }

        [Test]
        public void Fatigue_TakesOneOffTheHoldersRecovery_HoweverManyStacks()
        {
            // §5 疲労 / §9 steps 2 and 9: the recovery is 1 less while it is held — flat, not per stack.
            var s = Started(1, Idle);
            s = s with { Player = s.Player with { Stamina = 2, Statuses = StatusSet.Of((StatusKind.Fatigue, 3)) } };

            var begin = Begin(s);
            var tired = begin.State.WithEnemy(begin.State.Enemy with { Stamina = 4, Statuses = StatusSet.Of((StatusKind.Fatigue, 2)) });
            var end = End(tired);

            Assert.Multiple(() =>
            {
                Assert.That(begin.Events.OfType<StaminaRecovered>().Single(), Is.EqualTo(new StaminaRecovered(Actor.Player, 2, 4, 10)));
                Assert.That(begin.Events.OfType<StatusTicked>().Single(), Is.EqualTo(new StatusTicked(Actor.Player, StatusKind.Fatigue, 2)));
                Assert.That(begin.State.Player.Stamina, Is.EqualTo(4));

                Assert.That(end.Events.OfType<StaminaRecovered>().Single(), Is.EqualTo(new StaminaRecovered(Actor.Enemy, 1, 5, 10)));
                Assert.That(end.Events.OfType<StatusTicked>().Single(), Is.EqualTo(new StatusTicked(Actor.Enemy, StatusKind.Fatigue, 1)));
            });
        }

        // ---- §5 強化 / 脆化 (§5.1, §19.5 S13) ----

        [Test]
        public void Empower_MakesTheNextAttackFaceOneAndAHalf_RoundedAwayFromZero_AndIsSpentOnce()
        {
            // §5 強化 / §5.1: ×1.5 then AwayFromZero (5 → 7.5 → 8); a card with no attack face leaves it alone.
            var s = WithPlayerStatuses(Opened(1, Idle, Block, Jab(5), Jab(5)), (StatusKind.Empower, 1));

            var guard = Play(s, "block");
            var preview = TurnLoop.Preview(guard.State, InHand(guard.State, "jab5"))!;
            var first = Play(guard.State, "jab5");
            var second = Play(first.State, "jab5");

            Assert.Multiple(() =>
            {
                Assert.That(guard.Events.OfType<StatusConsumed>(), Is.Empty);
                Assert.That(guard.State.Player.Statuses.Stacks(StatusKind.Empower), Is.EqualTo(1));

                Assert.That(preview.RawPower, Is.EqualTo(8));
                Assert.That(first.Events.OfType<DamageDealt>().Single(), Is.EqualTo(new DamageDealt(Actor.Player, Actor.Enemy, 8, 0, 8, 0, 52) { Multiplier = StatusKind.Empower }));
                Assert.That(first.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Player, StatusKind.Empower, 0)));
                Assert.That(first.State.Player.Statuses.Has(StatusKind.Empower), Is.False);

                Assert.That(second.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(5));
            });
        }

        [Test]
        public void Fragile_MakesTheHoldersNextReceivedHitOneAndAHalf_AndIsSpent()
        {
            // §5 脆化: the next attack the holder takes is ×1.5, and one stack goes with it.
            var s = WithEnemyStatuses(Opened(1, Idle, Jab(10), Jab(10)), (StatusKind.Fragile, 1));

            var first = Play(s, "jab10");
            var second = Play(first.State, "jab10");

            Assert.Multiple(() =>
            {
                Assert.That(first.Events.OfType<DamageDealt>().Single(), Is.EqualTo(new DamageDealt(Actor.Player, Actor.Enemy, 15, 0, 15, 0, 45) { Multiplier = StatusKind.Fragile }));
                Assert.That(first.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Enemy, StatusKind.Fragile, 0)));
                Assert.That(first.State.Enemy.Statuses.Has(StatusKind.Fragile), Is.False);
                Assert.That(second.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(10));
            });
        }

        [Test]
        public void Fragile_OnThePlayer_MakesTheEnemysBlowOneAndAHalf()
        {
            // §5 脆化 works on whoever holds it: the fixture enemy's 5 becomes 7.5 → 8.
            var s = Opened(0, Fixtures.Enemy());
            s = s with { Player = s.Player with { Stamina = 0, Statuses = StatusSet.Of((StatusKind.Fragile, 2)) } };

            var end = End(s);

            Assert.Multiple(() =>
            {
                Assert.That(end.Events.OfType<DamageDealt>().Single(), Is.EqualTo(new DamageDealt(Actor.Enemy, Actor.Player, 8, 0, 8, 0, 42) { Multiplier = StatusKind.Fragile }));
                Assert.That(end.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Player, StatusKind.Fragile, 1)));
                Assert.That(end.State.Player.Statuses.Stacks(StatusKind.Fragile), Is.EqualTo(1));
            });
        }

        [Test]
        public void FragileAndEmpower_OnOneBlow_OnlyFragileApplies_AndEmpowerWaitsForTheNext()
        {
            // §19.5 S13: one multiplier per blow, 脆化 first; 強化 is not spent and goes to the next blow.
            var s = Opened(1, Idle, Jab(10), Jab(10));
            s = WithPlayerStatuses(s, (StatusKind.Empower, 1));
            s = WithEnemyStatuses(s, (StatusKind.Fragile, 1));

            var preview = TurnLoop.Preview(s, InHand(s, "jab10"))!;
            var first = Play(s, "jab10");
            var second = Play(first.State, "jab10");

            Assert.Multiple(() =>
            {
                Assert.That(preview.RawPower, Is.EqualTo(15));
                Assert.That(first.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(15), "not 10 × 2.25 = 23");
                Assert.That(first.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Enemy, StatusKind.Fragile, 0)));
                Assert.That(first.State.Player.Statuses.Stacks(StatusKind.Empower), Is.EqualTo(1));

                Assert.That(second.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(15));
                Assert.That(second.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Player, StatusKind.Empower, 0)));
            });
        }

        // ---- §5 威圧 ----

        [Test]
        public void Intimidate_TakesThreeOffPowerAndGuard_OfTheNextActionWithEither_OneStackEach()
        {
            // §5 威圧: −3 on power and on Guard (floor 0), spent only by an action that has one of them.
            var s = WithPlayerStatuses(
                Opened(1, Idle, Breathe, CardCatalog.EvadeCut, Jab(2), Filler), (StatusKind.Intimidate, 3));

            var skill = Play(s, "breathe");
            var preview = TurnLoop.Preview(skill.State, InHand(skill.State, "evade_cut"))!;
            var bash = Play(skill.State, "evade_cut");
            var tiny = Play(bash.State, "jab2");
            var guard = Play(tiny.State, "filler");

            Assert.Multiple(() =>
            {
                // A card with neither power nor Guard leaves it.
                Assert.That(skill.Events.OfType<StatusConsumed>(), Is.Empty);
                Assert.That(skill.State.Player.Statuses.Stacks(StatusKind.Intimidate), Is.EqualTo(3));

                // 躱し斬り (6 / 6): both faces lose 3, and one stack goes for the card.
                Assert.That(preview.RawPower, Is.EqualTo(3));
                Assert.That(preview.GuardGain, Is.EqualTo(3));
                Assert.That(bash.Events.OfType<DamageDealt>().Single(), Is.EqualTo(new DamageDealt(Actor.Player, Actor.Enemy, 3, 0, 3, 0, 57)));
                Assert.That(bash.Events.OfType<GuardGained>().Single(), Is.EqualTo(new GuardGained(Actor.Player, 3, 3)));
                Assert.That(bash.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Player, StatusKind.Intimidate, 2)));

                // Floor 0 on the power and on the Guard.
                Assert.That(tiny.Events.OfType<DamageDealt>().Single(), Is.EqualTo(new DamageDealt(Actor.Player, Actor.Enemy, 0, 0, 0, 0, 57)));
                Assert.That(tiny.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Player, StatusKind.Intimidate, 1)));
                Assert.That(guard.Events.OfType<GuardGained>(), Is.Empty);
                Assert.That(guard.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Player, StatusKind.Intimidate, 0)));
                Assert.That(guard.State.Player.Statuses.Has(StatusKind.Intimidate), Is.False);
            });
        }

        [Test]
        public void Intimidate_OnTheEnemy_WeakensItsNextBlow()
        {
            // §5 威圧 (相手に): the fixture enemy's 5-power hit lands as 2, and one stack goes.
            var s = Opened(0, Fixtures.Enemy());
            s = s with { Player = s.Player with { Stamina = 0 } };
            s = WithEnemyStatuses(s, (StatusKind.Intimidate, 2));

            var end = End(s);

            Assert.Multiple(() =>
            {
                Assert.That(end.Events.OfType<DamageDealt>().Single(), Is.EqualTo(new DamageDealt(Actor.Enemy, Actor.Player, 2, 0, 2, 0, 48)));
                Assert.That(end.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Enemy, StatusKind.Intimidate, 1)));
            });
        }

        [Test]
        public void Intimidate_Stays_WhenAnEnemyBlowWhiffs_WithNoGuard_AndWeakensItsNextAction()
        {
            // §5 威圧 (境目): a blow that whiffs with no Guard leaves it, and so does the enemy's 構え; the next blow that lands (mid_hit 4) takes the −3.
            var enemy = Fixtures.Enemy("close", atZero: Fixtures.EnemyAction("close_hit", face: new Face(Power: 5, Reach: Reach.Only(0))));
            var s = WithEnemyStatuses(Opened(0, enemy, StepOut), (StatusKind.Intimidate, 2));

            var turn1 = End(Play(s, "step_out").State);
            var turn2 = End(Begin(turn1.State).State);

            Assert.Multiple(() =>
            {
                Assert.That(turn1.Events.OfType<ActionWhiffed>().Single().SourceId, Is.EqualTo("close_hit"));
                Assert.That(turn1.Events.OfType<DamageDealt>(), Is.Empty);
                Assert.That(turn1.Events.OfType<StatusConsumed>(), Is.Empty);
                Assert.That(turn1.Events.OfType<ReserveChecked>().Last(), Is.EqualTo(new ReserveChecked(Actor.Enemy, 9, 3, 3)));
                Assert.That(turn1.State.Enemy.Statuses.Stacks(StatusKind.Intimidate), Is.EqualTo(2));
                Assert.That(turn1.State.Omen!.ActionId, Is.EqualTo("mid_hit"));

                Assert.That(turn2.Events.OfType<DamageDealt>().Single(), Is.EqualTo(new DamageDealt(Actor.Enemy, Actor.Player, 1, 1, 0, 2, 50)));
                Assert.That(turn2.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Enemy, StatusKind.Intimidate, 1)));
            });
        }

        [Test]
        public void Intimidate_IsSpent_ByAWhiffedEnemyAction_ThatStillHasAGuard()
        {
            // §5 威圧 (境目): the blow whiffs, but the action's Guard takes the −3 (4 → 1), so one stack goes.
            var braced = Fixtures.EnemyAction("braced_hit", face: new Face(Power: 5, Guard: 4, Reach: Reach.Only(0)),
                attributes: BattleAttribute.Attack | BattleAttribute.Guard);
            var s = WithEnemyStatuses(Opened(0, Fixtures.Enemy("braced", atZero: braced), StepOut), (StatusKind.Intimidate, 2));

            var turn1 = End(Play(s, "step_out").State);

            Assert.Multiple(() =>
            {
                Assert.That(turn1.Events.OfType<ActionWhiffed>().Single().SourceId, Is.EqualTo("braced_hit"));
                Assert.That(turn1.Events.OfType<DamageDealt>(), Is.Empty);
                Assert.That(turn1.Events.OfType<GuardGained>().Single(), Is.EqualTo(new GuardGained(Actor.Enemy, 1, 1)));
                Assert.That(turn1.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Enemy, StatusKind.Intimidate, 1)));
                AssertInOrder(turn1.Events, typeof(ActionWhiffed), typeof(StatusConsumed), typeof(GuardGained));
            });
        }

        [Test]
        public void Intimidate_IsSpentOnce_ByAMultiHitFace_AndTakesThreeOffEveryBlow()
        {
            // §5 威圧 (境目) / §2.4 hits: one stack for the whole face, and −3 on each blow (5 → 2, twice).
            var s = WithPlayerStatuses(Opened(1, Idle, TwoHits(5)), (StatusKind.Intimidate, 2));

            var preview = TurnLoop.Preview(s, InHand(s, "two_hits5"))!;
            var play = Play(s, "two_hits5");

            Assert.Multiple(() =>
            {
                Assert.That(preview.RawPower, Is.EqualTo(4), "#248: both blows, as one sum");
                Assert.That(play.Events.OfType<DamageDealt>(), Is.EqualTo(new[]
                {
                    new DamageDealt(Actor.Player, Actor.Enemy, 2, 0, 2, 0, 58),
                    new DamageDealt(Actor.Player, Actor.Enemy, 2, 0, 2, 0, 56),
                }));
                Assert.That(play.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Player, StatusKind.Intimidate, 1)));
            });
        }

        // ---- §5 集中 (the demo reading, #188) ----

        [Test]
        public void Focus_AddsTheColumnStep_ToASingleAttack()
        {
            // §5 集中 (demo: one column right = the scale's step added): a column-2 single attack 13 hits as 13 + 6.
            var s = WithPlayerStatuses(Opened(1, Idle, Jab(13, column: 2)), (StatusKind.Focus, 2));

            var preview = TurnLoop.Preview(s, InHand(s, "jab13"))!;
            var play = Play(s, "jab13");

            Assert.Multiple(() =>
            {
                Assert.That(preview.RawPower, Is.EqualTo(19));
                Assert.That(play.Events.OfType<DamageDealt>().Single(), Is.EqualTo(new DamageDealt(Actor.Player, Actor.Enemy, 19, 0, 19, 0, 41)));
                Assert.That(play.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Player, StatusKind.Focus, 1)));
            });
        }

        [Test]
        public void Focus_AddsTheColumnStep_ToADualGuard()
        {
            // §5 集中 / §3.1 二属性のガード面: a column-3 dual Guard 10 becomes 14.
            var guardSkill = Fixtures.Card("guard_skill", 3, new Face(Guard: 10), BattleAttribute.Guard | BattleAttribute.Skill, targets: TargetKind.Self);
            var s = WithPlayerStatuses(Opened(1, Idle, guardSkill), (StatusKind.Focus, 1));

            var preview = TurnLoop.Preview(s, InHand(s, "guard_skill"))!;
            var play = Play(s, "guard_skill");

            Assert.Multiple(() =>
            {
                Assert.That(preview.GuardGain, Is.EqualTo(14));
                Assert.That(play.Events.OfType<GuardGained>().Single(), Is.EqualTo(new GuardGained(Actor.Player, 14, 14)));
                Assert.That(play.State.Player.Statuses.Has(StatusKind.Focus), Is.False);
            });
        }

        [Test]
        public void Focus_AddsTheColumnStep_ToAHeal()
        {
            // §5 集中 / §3.1 単属性の回復: 応急処置 (column 3, heal 15) gains the step to column 4, +6.
            var s = Opened(1, Idle, CardCatalog.FirstAid);
            s = s with { Player = s.Player with { Hp = 20, Statuses = StatusSet.Of((StatusKind.Focus, 1)) } };

            var play = Play(s, "first_aid");

            Assert.Multiple(() =>
            {
                Assert.That(play.Events.OfType<Healed>().Single(), Is.EqualTo(new Healed(Actor.Player, 21, 41)));
                Assert.That(play.State.Player.Hp, Is.EqualTo(41));
                Assert.That(play.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Player, StatusKind.Focus, 0)));
            });
        }

        [Test]
        public void Focus_IsSpentByAnyNextCard_EvenOneWithNothingToGrow()
        {
            // §5 集中: 次の札 is whatever card comes next; a one-cell move stays one cell.
            var s = WithPlayerStatuses(Opened(1, Idle, StepIn), (StatusKind.Focus, 1));

            var play = Play(s, "step_in");

            Assert.Multiple(() =>
            {
                Assert.That(play.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Player, StatusKind.Focus, 0)));
                Assert.That(play.Events.OfType<CellsMoved>().Single(), Is.EqualTo(new CellsMoved(Actor.Player, 2, 3, Pushed: false)));
                Assert.That(play.State.Player.Statuses.Has(StatusKind.Focus), Is.False);
            });
        }

        [Test]
        public void Focus_GivesNothingAtColumnFour_OrToAFaceItsAttributeDoesNotOwn()
        {
            // §5 集中 (列 4 は超えない): column 4 does not grow, and a move card's small Guard does not either.
            var s = WithPlayerStatuses(Opened(1, Idle, Jab(30, column: 4)), (StatusKind.Focus, 1));
            var play = Play(s, "jab30");

            Assert.Multiple(() =>
            {
                Assert.That(FocusStep.Of(BattleAttribute.Attack, 4, new Face(Power: 30)), Is.EqualTo(FocusStep.None));
                Assert.That(FocusStep.Of(BattleAttribute.None, 1, new Face(Move: -2, Guard: 4)), Is.EqualTo(FocusStep.None));
                Assert.That(FocusStep.Of(BattleAttribute.Attack | BattleAttribute.Guard, 2, new Face(Power: 8, Guard: 6)),
                    Is.EqualTo(new FocusStep(4, 4, 0)), "a dual card reads the dual scales");

                Assert.That(play.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(30));
                Assert.That(play.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Player, StatusKind.Focus, 0)));
            });
        }

        // ---- §5 見切り ----

        [Test]
        public void Parry_ReturnsHalfOfWhatTheGuardAbsorbed_RoundedUp_ThroughTheAttackersGuard()
        {
            // §5 見切り: the enemy's Guard soaks 5, so 3 (5 / 2 up) goes back; the player's own Guard 1 takes part of it.
            var s = Opened(1, Idle, Jab(10));
            s = s with { Player = s.Player with { Guard = 1 } };
            s = s.WithEnemy(s.Enemy with { Guard = 5, Statuses = StatusSet.Of((StatusKind.Parry, 2)) });

            var play = Play(s, "jab10");

            Assert.Multiple(() =>
            {
                Assert.That(play.Events.OfType<DamageDealt>().Single(), Is.EqualTo(new DamageDealt(Actor.Player, Actor.Enemy, 10, 5, 5, 0, 55)));
                Assert.That(play.Events.OfType<Reflected>().Single(), Is.EqualTo(new Reflected(Actor.Enemy, Actor.Player, 3, 1, 2, 0, 48)));
                Assert.That(play.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Enemy, StatusKind.Parry, 1)));
                AssertInOrder(play.Events, typeof(DamageDealt), typeof(StatusConsumed), typeof(Reflected));
                Assert.That(play.State.Player.Hp, Is.EqualTo(48));
                Assert.That(play.State.Player.Guard, Is.EqualTo(0));
            });
        }

        [Test]
        public void Parry_Stays_WhenTheGuardAbsorbedNothing()
        {
            // §5 見切り: it is spent only when there is something to return.
            var s = WithEnemyStatuses(Opened(1, Idle, Jab(10)), (StatusKind.Parry, 2));

            var play = Play(s, "jab10");

            Assert.Multiple(() =>
            {
                Assert.That(play.Events.OfType<Reflected>(), Is.Empty);
                Assert.That(play.Events.OfType<StatusConsumed>(), Is.Empty);
                Assert.That(play.State.Enemy.Statuses.Stacks(StatusKind.Parry), Is.EqualTo(2));
                Assert.That(play.State.Player.Hp, Is.EqualTo(50));
            });
        }

        [Test]
        public void Parry_Stays_OnThePlayer_WhenAnEnemyBlowMeetsNoGuard()
        {
            // §5 見切り (境目): the player takes the blow on Guard 0 (no 構え), so nothing goes back and the stack stays.
            var s = Opened(0, Fixtures.Enemy());
            s = s with { Player = s.Player with { Stamina = 0, Statuses = StatusSet.Of((StatusKind.Parry, 1)) } };

            var end = End(s);

            Assert.Multiple(() =>
            {
                Assert.That(end.Events.OfType<DamageDealt>().Single(), Is.EqualTo(new DamageDealt(Actor.Enemy, Actor.Player, 5, 0, 5, 0, 45)));
                Assert.That(end.Events.OfType<Reflected>(), Is.Empty);
                Assert.That(end.Events.OfType<StatusConsumed>(), Is.Empty);
                Assert.That(end.State.Player.Statuses.Stacks(StatusKind.Parry), Is.EqualTo(1));
            });
        }

        [Test]
        public void Parry_IsSpentByTheBlowItsGuardTakesWhole_AndNotByTheNextBlowThatMeetsNoGuard()
        {
            // §5 見切り (境目): judged blow by blow. Guard 5 takes the first blow whole (3 goes back); the second meets Guard 0 and leaves the last stack.
            var s = Opened(1, Idle, TwoHits(5));
            s = s.WithEnemy(s.Enemy with { Guard = 5, Statuses = StatusSet.Of((StatusKind.Parry, 2)) });

            var play = Play(s, "two_hits5");

            Assert.Multiple(() =>
            {
                Assert.That(play.Events.OfType<DamageDealt>(), Is.EqualTo(new[]
                {
                    new DamageDealt(Actor.Player, Actor.Enemy, 5, 5, 0, 0, 60),
                    new DamageDealt(Actor.Player, Actor.Enemy, 5, 0, 5, 0, 55),
                }));
                Assert.That(play.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Enemy, StatusKind.Parry, 1)));
                Assert.That(play.Events.OfType<Reflected>().Single(), Is.EqualTo(new Reflected(Actor.Enemy, Actor.Player, 3, 0, 3, 0, 47)));
                AssertInOrder(play.Events, typeof(DamageDealt), typeof(StatusConsumed), typeof(Reflected), typeof(DamageDealt));
                Assert.That(play.State.Enemy.Statuses.Stacks(StatusKind.Parry), Is.EqualTo(1));
            });
        }

        [Test]
        public void Parry_ReturnsOnEveryBlowItsGuardAbsorbs_WhileStacksLast()
        {
            // §5 見切り (境目): Guard 10 takes both blows. With 2 stacks each blow returns 3 and spends one;
            // with 1 the first blow spends the last, and the second blow goes back to nobody.
            var s = Opened(1, Idle, TwoHits(5));
            var two = Play(s.WithEnemy(s.Enemy with { Guard = 10, Statuses = StatusSet.Of((StatusKind.Parry, 2)) }), "two_hits5");
            var one = Play(s.WithEnemy(s.Enemy with { Guard = 10, Statuses = StatusSet.Of((StatusKind.Parry, 1)) }), "two_hits5");

            Assert.Multiple(() =>
            {
                Assert.That(two.Events.OfType<StatusConsumed>(), Is.EqualTo(new[]
                {
                    new StatusConsumed(Actor.Enemy, StatusKind.Parry, 1),
                    new StatusConsumed(Actor.Enemy, StatusKind.Parry, 0),
                }));
                Assert.That(two.Events.OfType<Reflected>().Select(r => r.Damage), Is.EqualTo(new[] { 3, 3 }));
                Assert.That(two.State.Player.Hp, Is.EqualTo(44));
                Assert.That(two.State.Enemy.Statuses.Has(StatusKind.Parry), Is.False);

                Assert.That(one.Events.OfType<DamageDealt>().Select(d => d.Absorbed), Is.EqualTo(new[] { 5, 5 }));
                Assert.That(one.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Enemy, StatusKind.Parry, 0)));
                Assert.That(one.Events.OfType<Reflected>().Single(), Is.EqualTo(new Reflected(Actor.Enemy, Actor.Player, 3, 0, 3, 0, 47)));
                Assert.That(one.State.Player.Hp, Is.EqualTo(47));
            });
        }

        [Test]
        public void Parry_Stays_WhenItsGuardTakesWallDamage()
        {
            // §5 見切り (境目) / §7.3: the wall is not a blow. A push of 2 moves the player one cell to the
            // edge; the other is 3 wall damage, which Guard 5 takes whole, and 見切り neither returns nor goes.
            var shove = Fixtures.EnemyAction("shove", face: new Face(Push: 2, Reach: Reach.Only(0)), attributes: BattleAttribute.None);
            var s = Opened(0, Fixtures.Enemy("shover", atZero: shove));
            s = s with { Player = s.Player with { Stamina = 0, Guard = 5, Statuses = StatusSet.Of((StatusKind.Parry, 1)) } };

            var end = End(s);

            Assert.Multiple(() =>
            {
                Assert.That(end.Events.OfType<ActionExecuted>().Single().Action.Id, Is.EqualTo("shove"));
                Assert.That(end.Events.OfType<CellsMoved>().Single(), Is.EqualTo(new CellsMoved(Actor.Player, 2, 1, Pushed: true)));
                Assert.That(end.Events.OfType<WallHit>().Single(), Is.EqualTo(new WallHit(Actor.Player, 1, 3, 3, 0, 2, 50)));
                Assert.That(end.Events.OfType<Reflected>(), Is.Empty);
                Assert.That(end.Events.OfType<StatusConsumed>(), Is.Empty);
                Assert.That(end.State.Player.Statuses.Stacks(StatusKind.Parry), Is.EqualTo(1));
            });
        }

        [Test]
        public void Parry_CanTakeTheAttackingEnemyDown_AndALoneEnemyLoses()
        {
            // §5 見切り / §17.6 F9: HP 0 from a return is a fall like any other.
            var s = Opened(0, Fixtures.Enemy());
            s = s with { Player = s.Player with { Stamina = 0, Guard = 10, Statuses = StatusSet.Of((StatusKind.Parry, 1)) } };
            s = s.WithEnemy(s.Enemy with { Hp = 2 });

            var end = End(s);

            Assert.Multiple(() =>
            {
                Assert.That(end.Events.OfType<DamageDealt>().Single(), Is.EqualTo(new DamageDealt(Actor.Enemy, Actor.Player, 5, 5, 0, 5, 50)));
                Assert.That(end.Events.OfType<Reflected>().Single(), Is.EqualTo(new Reflected(Actor.Player, Actor.Enemy, 3, 0, 3, 0, 0)));
                Assert.That(end.State.Result, Is.EqualTo(GameResult.Won));
                Assert.That(end.Events.OfType<OmenSet>(), Is.Empty);
                Assert.That(end.Events.Last(), Is.EqualTo(new BattleEnded(Actor.Player, GameResult.Won)));
            });
        }

        // ---- §5 上限 ----

        [Test]
        public void ThePlayer_RefusesASeventhKind_ButKeepsStackingAHeldOne()
        {
            // §5 上限 (6 kinds): 覚悟 at 死力 gives 強化 (a seventh kind: refused) and 再生 (already held: stacked).
            // 俊敏 rather than 威圧 among the six: 覚悟 carries a Guard since v4.5 (#352), which would
            // spend a held 威圧 and free a slot before 強化 lands.
            var six = StatusSet.Of(
                (StatusKind.Slow, 1), (StatusKind.Bleed, 1), (StatusKind.Fragile, 1),
                (StatusKind.Swift, 1), (StatusKind.Fatigue, 1), (StatusKind.Regen, 2));
            var s = Opened(1, Idle, CardCatalog.Resolve);
            s = s with { Player = s.Player with { Stamina = 2, Statuses = six } };

            var play = Play(s, "resolve");

            Assert.Multiple(() =>
            {
                Assert.That(play.Events.OfType<StatusApplied>(), Is.EqualTo(new[]
                {
                    new StatusApplied(Actor.Player, Actor.Player, StatusKind.Empower, 2, 0, Refused: true),
                    new StatusApplied(Actor.Player, Actor.Player, StatusKind.Regen, 1, 3, Refused: false),
                }));
                Assert.That(play.State.Player.Statuses.KindCount, Is.EqualTo(6));
                Assert.That(play.State.Player.Statuses.Has(StatusKind.Empower), Is.False);
                Assert.That(play.State.Player.Statuses.Stacks(StatusKind.Regen), Is.EqualTo(3));
            });
        }

        [Test]
        public void AnEnemy_TakesAnyNumberOfKinds()
        {
            // §5 上限 (敵は種類を数えない): 翻し足 lands three more words on an enemy already holding six.
            var s = Opened(1, Idle, CardCatalog.TwistAway);
            s = WithEnemyStatuses(s,
                (StatusKind.Bleed, 1), (StatusKind.Fragile, 1), (StatusKind.Empower, 1),
                (StatusKind.Focus, 1), (StatusKind.Parry, 1), (StatusKind.Regen, 1));

            var play = Play(s, "twist_away");

            Assert.Multiple(() =>
            {
                Assert.That(play.Events.OfType<StatusApplied>(), Is.EqualTo(new[]
                {
                    new StatusApplied(Actor.Player, Actor.Enemy, StatusKind.Slow, 2, 2, Refused: false),
                    new StatusApplied(Actor.Player, Actor.Enemy, StatusKind.Fatigue, 2, 2, Refused: false),
                    new StatusApplied(Actor.Player, Actor.Enemy, StatusKind.Intimidate, 2, 2, Refused: false),
                }));
                Assert.That(play.State.Enemy.Statuses.KindCount, Is.EqualTo(9));
            });
        }

        [Test]
        public void SecondWind_OnRegenThree_LandsOne_AndDropsTwo()
        {
            // §5 上限 (#205): a ターンで減る型 word stops at four; 3 + 3 lands one and drops two.
            var s = Opened(1, Idle, CardCatalog.SecondWind);
            s = s with { Player = s.Player with { Stamina = 10, Statuses = StatusSet.Of((StatusKind.Regen, 3)) } };

            var play = Play(s, "second_wind");

            Assert.Multiple(() =>
            {
                Assert.That(play.Events.OfType<StatusApplied>(), Is.EqualTo(new[]
                {
                    new StatusApplied(Actor.Player, Actor.Player, StatusKind.Regen, 3, 4, Refused: false) { Dropped = 2 },
                }));
                Assert.That(play.Events.OfType<StatusApplied>().Single().Landed, Is.EqualTo(1));
                Assert.That(play.State.Player.Statuses.Stacks(StatusKind.Regen), Is.EqualTo(Constants.TurnDecayStackMax));
            });
        }

        [Test]
        public void SecondWind_OnAFullRegen_LandsNothing_IsNotRefused_AndItsTraitStillFires()
        {
            // §5 上限 (#205): putting more on a word at the cap is not refused like a seventh kind; the
            // card resolves as usual and 自分の状態(再生) still holds.
            var s = Opened(1, Idle, CardCatalog.SecondWind);
            s = s with { Player = s.Player with { Stamina = 5, Statuses = StatusSet.Of((StatusKind.Regen, 4)) } };

            var play = Play(s, "second_wind");

            Assert.Multiple(() =>
            {
                Assert.That(play.Events.OfType<StatusApplied>(), Is.EqualTo(new[]
                {
                    new StatusApplied(Actor.Player, Actor.Player, StatusKind.Regen, 3, 4, Refused: false) { Dropped = 3 },
                }));
                Assert.That(play.Events.OfType<StatusApplied>().Single().Landed, Is.EqualTo(0));
                Assert.That(play.State.Player.Statuses.Stacks(StatusKind.Regen), Is.EqualTo(4));
                Assert.That(play.State.Player.Stamina, Is.EqualTo(5 - 3 + 1 + 1), "the face's +1 and the trait's +1");
            });
        }

        [Test]
        public void Rend_IntoAFoeOnBleedThree_StopsAtFour_AndDropsTheTraitsStack()
        {
            // §5 上限 (#205) holds for an enemy too. The face's 出血 1 goes on first (3 → 4), so the
            // trait's 出血 +1 finds the word full.
            var s = WithEnemyStatuses(Opened(1, Idle, CardCatalog.Rend), (StatusKind.Bleed, 3));

            var play = Play(s, "rend");

            Assert.Multiple(() =>
            {
                Assert.That(play.Events.OfType<StatusApplied>(), Is.EqualTo(new[]
                {
                    new StatusApplied(Actor.Player, Actor.Enemy, StatusKind.Bleed, 1, 4, Refused: false),
                    new StatusApplied(Actor.Player, Actor.Enemy, StatusKind.Bleed, 1, 4, Refused: false) { Dropped = 1 },
                }));
                Assert.That(play.State.Enemy.Statuses.Stacks(StatusKind.Bleed), Is.EqualTo(Constants.TurnDecayStackMax));
            });
        }

        [Test]
        public void AnEliteThatBindsTwiceAPhase_NeverPushesATurnDecayWordPastTheCap_InSixtyTurns()
        {
            // #205: an elite whose two actions a phase each put 疲労 2 and 鈍足 2 on the player and 再生 2
            // on itself. The words gain four a phase and lose one a turn, so uncapped they would climb by
            // three a turn. It never attacks, so a player who only ends turns is never hit and the battle
            // runs on. A test enemy rather than a roster one, so retuning the roster (#204 cut 大黒蛇 セルク's
            // 瘴気の儀 to 疲労 1 / 再生 1) leaves the rule's test alone.
            var grants = new[]
            {
                new StatusGrant(StatusKind.Fatigue, 2),
                new StatusGrant(StatusKind.Slow, 2),
                new StatusGrant(StatusKind.Regen, 2, OnSelf: true),
            };
            var bind = Fixtures.EnemyAction("bind", face: new Face(Reach: new Reach(0, 3), Statuses: grants), attributes: BattleAttribute.Skill);
            var hex = Fixtures.EnemyAction("hex", face: new Face(Reach: new Reach(0, 3), Statuses: grants), attributes: BattleAttribute.Skill);
            var both = new[] { bind.Id, hex.Id };
            var enemy = new EnemyDef(
                "binder", "binder", MaxHp: 60, MaxStamina: 10, Recovery: 2, Size: 1,
                BranchAtGapZero: both, BranchAtGapOneToTwo: both, BranchAtGapThreePlus: both,
                Actions: new Dictionary<string, EnemyActionDef> { [bind.Id] = bind, [hex.Id] = hex },
                Rank: EnemyRank.Elite, ActionsPerPhase: Constants.EliteActions);
            var setup = new BattleSetup(enemy, PrototypeDeck.Build(), Constants.PlayerStartCell + Constants.StartGap + enemy.Size);
            var s = TurnLoop.Start(setup, NoRng).State;
            int peakPlayer = 0, peakEnemy = 0;
            for (int turn = 0; turn < 60 && s.Result == GameResult.Ongoing; turn++)
            {
                var begin = Begin(s);
                var end = End(begin.State);
                foreach (var applied in begin.Events.Concat(end.Events).OfType<StatusApplied>())
                {
                    if (Statuses.DecayOf(applied.Kind) != StatusDecay.OnTurn) continue;
                    if (applied.Target == Actor.Player) peakPlayer = Math.Max(peakPlayer, applied.StacksAfter);
                    else peakEnemy = Math.Max(peakEnemy, applied.StacksAfter);
                }
                s = end.State;
            }

            Assert.Multiple(() =>
            {
                Assert.That(s.Result, Is.EqualTo(GameResult.Ongoing));
                Assert.That(s.Turn, Is.EqualTo(60), "the passive player is never hit and the battle runs on");
                Assert.That(peakPlayer, Is.EqualTo(Constants.TurnDecayStackMax), "疲労 / 鈍足 reach the cap and stop");
                Assert.That(peakEnemy, Is.EqualTo(Constants.TurnDecayStackMax), "再生 reaches the cap and stops");
            });
        }

        // ---- §2.3 conditions ----

        private static TestCaseData Edge(string name, Trait trait, TraitContext context, bool holds) =>
            new TestCaseData(trait, context, holds).SetName("TraitCondition_" + name);

        private static IEnumerable<TestCaseData> ConditionEdges()
        {
            var none = Array.Empty<BattleAttribute>();

            var combo = new Trait(TraitCondition.Combo, TraitEffect.PowerBonus, 1, Attribute: BattleAttribute.Skill);
            yield return Edge("Combo_Holds_AfterACardCountedAsTheAttribute", combo,
                new TraitContext(Played: new[] { BattleAttribute.Attack, BattleAttribute.Skill }), true);
            yield return Edge("Combo_Fails_WhenOnlyOtherAttributesWerePlayed", combo,
                new TraitContext(Played: new[] { BattleAttribute.Attack, BattleAttribute.Guard }), false);
            yield return Edge("Combo_Fails_WithNothingPlayed", combo, new TraitContext(Played: none), false);

            // v4.4: 連動(ムーブ) became 移動後, read off the holder's own cell rather than off a played attribute.
            var moved = new Trait(TraitCondition.Moved, TraitEffect.PowerBonus, 1);
            yield return Edge("Moved_Holds_WhenTheHoldersCellChangedThisTurn", moved, new TraitContext(Moved: true), true);
            yield return Edge("Moved_Fails_WhenItDidNot", moved, new TraitContext(Moved: false), false);
            yield return Edge("Moved_Fails_EvenAfterAnAttackWasPlayed", moved,
                new TraitContext(Played: new[] { BattleAttribute.Attack }), false);

            var omen = new Trait(TraitCondition.OmenIs, TraitEffect.PowerBonus, 1, Omen: OmenKind.Attack);
            yield return Edge("OmenIs_Holds_OnTheNamedKind", omen, new TraitContext(OpponentOmen: OmenKind.Attack), true);
            yield return Edge("OmenIs_Fails_OnAnotherKind", omen, new TraitContext(OpponentOmen: OmenKind.Guard), false);
            yield return Edge("OmenIs_Fails_WithNoOmen", omen, new TraitContext(OpponentOmen: null), false);

            var desperate = new Trait(TraitCondition.Desperate, TraitEffect.PowerBonus, 1);
            yield return Edge("Desperate_Holds_AtTwoStaminaBeforePaying", desperate, new TraitContext(StaminaBefore: 2), true);
            yield return Edge("Desperate_Fails_AtThree", desperate, new TraitContext(StaminaBefore: 3), false);

            var first = new Trait(TraitCondition.FirstPlay, TraitEffect.PowerBonus, 1);
            yield return Edge("FirstPlay_Holds_WithNothingPlayed", first, new TraitContext(Played: none), true);
            yield return Edge("FirstPlay_Fails_AfterOnePlay", first, new TraitContext(Played: new[] { BattleAttribute.Skill }), false);

            var finisher = new Trait(TraitCondition.Finisher, TraitEffect.PowerBonus, 1);
            yield return Edge("Finisher_Holds_OnTheThirdPlay", finisher,
                new TraitContext(Played: new[] { BattleAttribute.Attack, BattleAttribute.Guard }), true);
            yield return Edge("Finisher_Fails_OnTheSecondPlay", finisher, new TraitContext(Played: new[] { BattleAttribute.Attack }), false);

            var broken = new Trait(TraitCondition.Broken, TraitEffect.PowerBonus, 1);
            yield return Edge("Broken_Holds_BelowThreeOpponentStamina", broken, new TraitContext(OpponentStamina: 2), true);
            yield return Edge("Broken_Fails_AtThree", broken, new TraitContext(OpponentStamina: 3), false);

            var chain = new Trait(TraitCondition.Chain, TraitEffect.PowerBonus, 1);
            yield return Edge("Chain_Holds_WhenThePreviousPlaySharesAnAttribute", chain,
                new TraitContext(Played: new[] { BattleAttribute.Guard, BattleAttribute.Attack }, Attributes: BattleAttribute.Attack), true);
            yield return Edge("Chain_ReadsOnlyThePreviousPlay", chain,
                new TraitContext(Played: new[] { BattleAttribute.Attack, BattleAttribute.Guard }, Attributes: BattleAttribute.Attack), false);
            yield return Edge("Chain_Fails_OnTheFirstPlay", chain, new TraitContext(Played: none, Attributes: BattleAttribute.Attack), false);

            var thin = new Trait(TraitCondition.Thin, TraitEffect.Draw, 1);
            yield return Edge("Thin_Holds_WithTwoCardsLeftAfterThePlay", thin, new TraitContext(HandAfterPlay: 2), true);
            yield return Edge("Thin_Fails_WithThree", thin, new TraitContext(HandAfterPlay: 3), false);

            var foeHas = new Trait(TraitCondition.FoeHas, TraitEffect.PowerBonus, 1, Watch: StatusKind.Bleed);
            yield return Edge("FoeHas_Holds_WhileTheOpponentHoldsTheWord", foeHas,
                new TraitContext(OpponentStatuses: StatusSet.Of((StatusKind.Bleed, 1))), true);
            yield return Edge("FoeHas_Fails_OnAnotherWord", foeHas,
                new TraitContext(OpponentStatuses: StatusSet.Of((StatusKind.Slow, 2))), false);
            yield return Edge("FoeHas_IgnoresTheOnePlayingsOwnWords", foeHas,
                new TraitContext(SelfStatuses: StatusSet.Of((StatusKind.Bleed, 1))), false);

            var selfHas = new Trait(TraitCondition.SelfHas, TraitEffect.GuardBonus, 3, Watch: StatusKind.Parry);
            yield return Edge("SelfHas_Holds_WhileTheOnePlayingHoldsTheWord", selfHas,
                new TraitContext(SelfStatuses: StatusSet.Of((StatusKind.Parry, 1))), true);
            yield return Edge("SelfHas_Fails_OnAnotherWord", selfHas,
                new TraitContext(SelfStatuses: StatusSet.Of((StatusKind.Empower, 2))), false);
            yield return Edge("SelfHas_IgnoresTheOpponentsWords", selfHas,
                new TraitContext(OpponentStatuses: StatusSet.Of((StatusKind.Parry, 1))), false);
        }

        [TestCaseSource(nameof(ConditionEdges))]
        public void TraitCondition_HoldsAndFailsAtItsEdge(Trait trait, TraitContext context, bool holds)
        {
            // §2.3 条件の表 (手薄 = 2 or fewer left after the play, decided 2026-09-23 #193): Holds and Evaluate agree.
            Assert.That(Traits.Holds(trait, context), Is.EqualTo(holds));
            Assert.That(Traits.Evaluate(trait, context).Triggered, Is.EqualTo(holds));
        }

        // ---- §2.3 effects ----

        [Test]
        public void EachEffect_FillsItsOwnOutcomeField()
        {
            // §2.3 効果の表: スタミナ / ドロー / 状態 / コスト −1 / 転換 / 追撃, and 崩し +n for enemy actions (roster §1.6).
            var holds = new TraitContext(Played: Array.Empty<BattleAttribute>());
            var grant = new StatusGrant(StatusKind.Fragile, 2);
            TraitOutcome On(TraitEffect effect, int amount = 0, StatusGrant? g = null) =>
                Traits.Evaluate(new Trait(TraitCondition.FirstPlay, effect, amount, Grant: g), holds);

            Assert.Multiple(() =>
            {
                Assert.That(On(TraitEffect.StaminaGain, 1), Is.EqualTo(new TraitOutcome(true, StaminaGain: 1)));
                Assert.That(On(TraitEffect.Draw, 1), Is.EqualTo(new TraitOutcome(true, Draw: 1)));
                Assert.That(On(TraitEffect.Status, g: grant).Triggered, Is.True);
                Assert.That(On(TraitEffect.Status, g: grant).GrantList, Is.EqualTo(new[] { grant }));
                Assert.That(On(TraitEffect.CostDown, 1), Is.EqualTo(new TraitOutcome(true, CostDown: 1)));
                Assert.That(On(TraitEffect.Convert), Is.EqualTo(new TraitOutcome(true, Convert: true)));
                Assert.That(On(TraitEffect.FollowUp, Constants.FollowUpPower), Is.EqualTo(new TraitOutcome(true, FollowUp: 5)));
                Assert.That(On(TraitEffect.BreakBonus, 1), Is.EqualTo(new TraitOutcome(true, BreakBonus: 1)));

                var unmet = new TraitContext(Played: new[] { BattleAttribute.Attack });
                Assert.That(Traits.Evaluate(new Trait(TraitCondition.FirstPlay, TraitEffect.Draw, 1), unmet), Is.EqualTo(TraitOutcome.None));
            });
        }

        [Test]
        public void TwoOutcomes_AddUp_FieldByField()
        {
            // §2.3 (CardDef.ExtraTrait): two traits judged at once add their bonuses.
            var bleed = new StatusGrant(StatusKind.Bleed, 1);
            var regen = new StatusGrant(StatusKind.Regen, 1, OnSelf: true);
            var a = new TraitOutcome(true, PowerBonus: 5, StaminaGain: 1, Grants: new[] { bleed }, FollowUp: 5);
            var b = new TraitOutcome(false, PowerBonus: 3, GuardBonus: 2, NextTurnRecoveryBonus: -1, Draw: 1,
                Grants: new[] { regen }, CostDown: 1, Convert: true, BreakBonus: 1);

            var sum = a.Plus(b);

            Assert.Multiple(() =>
            {
                Assert.That(sum.Triggered, Is.True);
                Assert.That(sum.PowerBonus, Is.EqualTo(8));
                Assert.That(sum.GuardBonus, Is.EqualTo(2));
                Assert.That(sum.NextTurnRecoveryBonus, Is.EqualTo(-1));
                Assert.That(sum.StaminaGain, Is.EqualTo(1));
                Assert.That(sum.Draw, Is.EqualTo(1));
                Assert.That(sum.GrantList, Is.EqualTo(new[] { bleed, regen }));
                Assert.That(sum.CostDown, Is.EqualTo(1));
                Assert.That(sum.Convert, Is.True);
                Assert.That(sum.FollowUp, Is.EqualTo(5));
                Assert.That(sum.BreakBonus, Is.EqualTo(1));
                Assert.That(TraitOutcome.None.Plus(TraitOutcome.None), Is.EqualTo(TraitOutcome.None));
            });
        }

        [TestCase(2, 2, 8)]
        [TestCase(2, 3, 5)]
        [TestCase(1, 2, 3)]
        [TestCase(1, 3, 0)]
        public void ACardWithTwoTraits_JudgesBoth_AndAddsThem(int gap, int staminaBefore, int bonus)
        {
            // §2.3, on the shape of the v4.9 #80 (間合い 2 以上 +5 and 死力 +3): both judged on the same board.
            var outcome = Traits.EvaluateAll(Fixtures.TwoTraitAttack.AllTraits, new TraitContext(Gap: gap, StaminaBefore: staminaBefore));

            Assert.Multiple(() =>
            {
                Assert.That(Fixtures.TwoTraitAttack.AllTraits, Has.Count.EqualTo(2));
                Assert.That(outcome.PowerBonus, Is.EqualTo(bonus));
                Assert.That(outcome.Triggered, Is.EqualTo(bonus > 0));
            });
        }

        // ---- §2.3 effects in the loop ----

        [Test]
        public void CostDown_MakesAnUnpayableCardPlayable_AndTheLoweredCostIsWhatIsPaid()
        {
            // §2.3 コスト −1: 水の構え (2) costs 1 after a move; CanPlay, CostNow and Preview agree, and 1 is spent.
            var s = Opened(1, Idle, MovedWaterStance, StepOut);
            var poor = s with { Player = s.Player with { Stamina = 1 } };
            var moved = Play(s with { Player = s.Player with { Stamina = 2 } }, "step_out").State;
            string water = InHand(moved, "water_stance");

            var play = TurnLoop.PlayCard(moved, water, NoRng);

            Assert.Multiple(() =>
            {
                Assert.That(TurnLoop.CanPlay(poor, InHand(poor, "water_stance")), Is.EqualTo(PlayRefusal.NotEnoughStamina));
                Assert.That(TurnLoop.CostNow(poor, MovedWaterStance), Is.EqualTo(2));
                Assert.That(TurnLoop.Preview(poor, InHand(poor, "water_stance"))!.Cost, Is.EqualTo(2));

                Assert.That(moved.Player.Stamina, Is.EqualTo(1));
                Assert.That(TurnLoop.CanPlay(moved, water), Is.EqualTo(PlayRefusal.None));
                Assert.That(TurnLoop.CostNow(moved, MovedWaterStance), Is.EqualTo(1));
                Assert.That(TurnLoop.Preview(moved, water)!.Cost, Is.EqualTo(1));
                Assert.That(TurnLoop.Preview(moved, water)!.TraitHolds, Is.True);

                Assert.That(play.Events.OfType<StaminaSpent>().Single(), Is.EqualTo(new StaminaSpent(Actor.Player, 1, 0)));
                Assert.That(play.State.Player.Stamina, Is.EqualTo(0));
            });
        }

        [Test]
        public void FollowUp_FromPackHowl_LandsOnTheNextAttackFace_ThenIsGone()
        {
            // §2.3 追撃 / §5.1: 群れの咆哮 with 強化 held waits +5 for the next attack face; added first, then ×1.5.
            var s = WithPlayerStatuses(Opened(1, Idle, CardCatalog.PackHowl, Jab(10), Jab(10)), (StatusKind.Empower, 1));

            var howl = Play(s, "pack_howl");
            var preview = TurnLoop.Preview(howl.State, InHand(howl.State, "jab10"))!;
            var first = Play(howl.State, "jab10");
            var second = Play(first.State, "jab10");

            Assert.Multiple(() =>
            {
                Assert.That(howl.Events.OfType<TraitEvaluated>().Single().Outcome.FollowUp, Is.EqualTo(5));
                Assert.That(howl.Events.OfType<DamageDealt>(), Is.Empty);
                Assert.That(howl.State.Player.FollowUp, Is.EqualTo(5));
                Assert.That(howl.State.Player.Statuses.Stacks(StatusKind.Empower), Is.EqualTo(3), "1 held + 2 from the howl");

                Assert.That(preview.RawPower, Is.EqualTo(23));
                Assert.That(first.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(23), "(10 + 5) × 1.5 = 22.5 → 23");
                Assert.That(first.State.Player.FollowUp, Is.EqualTo(0));

                Assert.That(second.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(15), "10 × 1.5, no follow-up left");
            });
        }

        [Test]
        public void FollowUp_WaitsForTheNextAttackFace_NotTheCardsOwn()
        {
            // §2.3 追撃 (このターンの次のアタック面): 変幻の構え put down at gap 0 hands +5 on. It is a stance card since v4.4
            // (#257, #333), so it has no attack face of its own to spend it.
            var s = Opened(0, Fixtures.Enemy(), CardCatalog.AbyssStance, Jab(10));

            var flash = Play(s, "abyss_stance");
            var jab = Play(flash.State, "jab10");

            Assert.Multiple(() =>
            {
                Assert.That(flash.Events.OfType<DamageDealt>(), Is.Empty);
                Assert.That(flash.State.Player.FollowUp, Is.EqualTo(5));
                Assert.That(jab.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(15));
                Assert.That(jab.State.Player.FollowUp, Is.EqualTo(0));
            });
        }

        [Test]
        public void AnUnusedFollowUp_IsGoneAtTurnEnd()
        {
            // §17.6 F7: 追撃 lasts until the end of the holder's turn.
            var s = WithPlayerStatuses(Opened(1, Idle, CardCatalog.PackHowl), (StatusKind.Empower, 1));

            var howl = Play(s, "pack_howl");
            var end = End(howl.State);
            var next = Begin(end.State);

            Assert.Multiple(() =>
            {
                Assert.That(howl.State.Player.FollowUp, Is.EqualTo(5));
                Assert.That(end.State.Player.FollowUp, Is.EqualTo(0));
                Assert.That(next.State.Player.FollowUp, Is.EqualTo(0));
            });
        }

        [Test]
        public void Convert_OnAFinisher_AsTheThirdPlay_AddsHalfItsGuardToItsPower()
        {
            // §2.3 締め → 転換: 10 + ceil(6 / 2) = 13 as the third play, a plain 10 as the first; the Guard face still lands.
            // The shape is the v4.9 #68 三日月斬り's; v4.10 made it attack only with 締め: 重撃 (#824).
            var finisher = Fixtures.Card("finisher_convert", column: 2, face: new Face(Power: 10, Guard: 6),
                attributes: BattleAttribute.Attack | BattleAttribute.Guard, trait: new Trait(TraitCondition.Finisher, TraitEffect.Convert));
            var s = Opened(1, Idle, Block, Block, finisher);

            var first = Play(s, "finisher_convert");
            var third = Play(Play(Play(s, "block").State, "block").State, "finisher_convert");

            Assert.Multiple(() =>
            {
                Assert.That(first.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(10));
                Assert.That(third.Events.OfType<TraitEvaluated>().Single().Outcome.Convert, Is.True);
                Assert.That(third.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(13));
                Assert.That(third.Events.OfType<GuardGained>().Single(), Is.EqualTo(new GuardGained(Actor.Player, 6, 14)));
            });
        }

        [Test]
        public void HeavyBlow_OnCrescentCut_AsTheThirdPlay_AddsSix()
        {
            // swordsman_cards_v4 v4.10 #68 (#824): 9 alone, 締め: 重撃 adds 6 from the third play on.
            var s = Opened(1, Idle, Block, Block, CardCatalog.CrescentCut);

            var first = Play(s, "crescent_cut");
            var third = Play(Play(Play(s, "block").State, "block").State, "crescent_cut");

            Assert.Multiple(() =>
            {
                Assert.That(first.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(9));
                Assert.That(third.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(9 + Constants.HeavyBlowPower));
                Assert.That(third.Events.OfType<GuardGained>(), Is.Empty, "no Guard face any more");
            });
        }

        [Test]
        public void Draw_OnObserve_WithAThinHand_DrawsTwo()
        {
            // §2.3 手薄 → ドロー +1 (#193: 2 or fewer left): 観察 draws 1 behind its Guard 3 (v4.5, #352),
            // or 2 when it leaves the hand thin.
            // With six cards a turn (#351) the hand is thin only from the fourth card on: three blocks first.
            var s = Opened(1, Idle, ThinObserve, Block, Block, Block, Filler, Filler, Jab(5), Jab(6), Jab(7));

            var full = Play(s, "observe");
            var thinned = Play(Play(Play(s, "block").State, "block").State, "block").State;
            var thin = Play(thinned, "observe");

            Assert.Multiple(() =>
            {
                Assert.That(full.Events.OfType<TraitEvaluated>().Single().Outcome.Triggered, Is.False);
                Assert.That(full.Events.OfType<Drawn>().Count(), Is.EqualTo(1));
                Assert.That(full.Events.OfType<GuardGained>().Single(), Is.EqualTo(new GuardGained(Actor.Player, 3, 3)));

                Assert.That(thinned.Hand, Has.Count.EqualTo(3));
                Assert.That(thin.Events.OfType<TraitEvaluated>().Single().Outcome.Draw, Is.EqualTo(1));
                Assert.That(thin.Events.OfType<Drawn>().Select(d => d.Card.Def.Id), Is.EqualTo(new[] { "jab5", "jab6" }));
                Assert.That(thin.State.Hand, Has.Count.EqualTo(4));
            });
        }

        [Test]
        public void StaminaGain_OnFootwork_AsTheFirstPlay_GivesOneBack()
        {
            // §2.3 初手 → スタミナ +1: 足運び pays 1 and gets 1 back as the turn's first card, not later.
            var s = Opened(1, Idle, FirstPlayFootwork, Block);
            s = s with { Player = s.Player with { Stamina = 5 } };

            var first = Play(s, "footwork");
            var later = Play(Play(s, "block").State, "footwork");

            Assert.Multiple(() =>
            {
                Assert.That(first.Events.OfType<StaminaGained>().Single(), Is.EqualTo(new StaminaGained(Actor.Player, 1, 5)));
                Assert.That(first.State.Player.Stamina, Is.EqualTo(5));
                Assert.That(later.Events.OfType<StaminaGained>(), Is.Empty);
                Assert.That(later.State.Player.Stamina, Is.EqualTo(3));
            });
        }

        // ---- Heal and 崩し (#188) ----

        [Test]
        public void Heal_RestoresHp_CappedAtTheMaximum()
        {
            // §3.1 単属性の回復 (#188 heal face): 応急処置 heals 15, never past max HP.
            var s = Opened(1, Idle, CardCatalog.FirstAid);

            var hurt = Play(s with { Player = s.Player with { Hp = 30 } }, "first_aid");
            var scratched = Play(s with { Player = s.Player with { Hp = 40 } }, "first_aid");

            Assert.Multiple(() =>
            {
                Assert.That(hurt.Events.OfType<Healed>().Single(), Is.EqualTo(new Healed(Actor.Player, 15, 45)));
                Assert.That(hurt.State.Player.Hp, Is.EqualTo(45));
                Assert.That(scratched.Events.OfType<Healed>().Single(), Is.EqualTo(new Healed(Actor.Player, 10, 50)));
                Assert.That(scratched.State.Player.Hp, Is.EqualTo(50));
            });
        }

        [Test]
        public void Break_TakesStaminaOffTheEnemy_NeverBelowZero()
        {
            // §3.1 崩し (相手のスタミナ −n): 峰打ち takes 1 off whoever it hits, after the damage, floor 0.
            var s = Opened(1, Brute(), CardCatalog.FlatStrike);

            var full = Play(s, "flat_strike");
            var empty = Play(s.WithEnemy(s.Enemy with { Stamina = 0 }), "flat_strike");

            Assert.Multiple(() =>
            {
                Assert.That(full.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(4));
                Assert.That(full.Events.OfType<StaminaBroken>().Single(), Is.EqualTo(new StaminaBroken(Actor.Player, Actor.Enemy, 1, 9)));
                AssertInOrder(full.Events, typeof(DamageDealt), typeof(StaminaBroken));
                Assert.That(full.State.Enemy.Stamina, Is.EqualTo(9));

                Assert.That(empty.Events.OfType<StaminaBroken>().Single(), Is.EqualTo(new StaminaBroken(Actor.Player, Actor.Enemy, 0, 0)));
                Assert.That(empty.State.Enemy.Stamina, Is.EqualTo(0));
            });
        }

        [Test]
        public void Break_CanTurnTheStandingOmenIntoARest()
        {
            // §6 / §3 (払えない予兆は休み): after 峰打ち, 1 → 0 stamina recovers only to 2, short of the declared cost-3 blow.
            var s = Opened(1, Brute(), CardCatalog.FlatStrike);
            Assert.That(s.Omen!.ActionId, Is.EqualTo("heavy"));
            s = s.WithEnemy(s.Enemy with { Stamina = 1 });

            var unbroken = End(s);
            var broken = End(Play(s, "flat_strike").State);

            Assert.Multiple(() =>
            {
                Assert.That(unbroken.Events.OfType<ActionExecuted>().Single().Action.Id, Is.EqualTo("heavy"));
                Assert.That(broken.Events.OfType<ActionExecuted>(), Is.Empty);
                Assert.That(broken.Events.OfType<Rested>().Single().Declared.ActionId, Is.EqualTo("heavy"));
            });
        }

        // ---- §4 stance ----

        [Test]
        public void APlayedStance_TakesItsCopiesOutOfThePiles_AndTheOneLeftInTheHandGoesWithTheTurn()
        {
            // §4 (v4.9): 「使った構えと同じ名前の札は、山札と捨札からも除外する」.
            CardInstance Copy(string id) => new CardInstance(id, CardCatalog.WaterStance);
            var s = Opened(1, Idle, CardCatalog.WaterStance, CardCatalog.WaterStance, CardCatalog.Brace);
            s = s with { DrawPile = s.DrawPile.Append(Copy("draw-copy")).ToList(), DiscardPile = s.DiscardPile.Append(Copy("discard-copy")).ToList() };
            int cards = s.Hand.Count + s.DrawPile.Count + s.DiscardPile.Count;

            var played = Play(s, "water_stance");
            var end = End(played.State);

            Assert.Multiple(() =>
            {
                Assert.That(played.State.DrawPile.Concat(played.State.DiscardPile).Any(c => c.Def.Id == "water_stance"), Is.False);
                Assert.That(played.State.Hand.Count(c => c.Def.Id == "water_stance"), Is.EqualTo(1), "the copy in the hand can still be played this turn");
                Assert.That(played.State.Exiled, Has.Count.EqualTo(3));
                Assert.That(end.State.Exiled, Has.Count.EqualTo(4));
                Assert.That(end.State.DiscardPile.Select(c => c.Def.Id), Has.None.EqualTo("water_stance"));
                Assert.That(end.State.Hand.Count + end.State.DrawPile.Count + end.State.DiscardPile.Count + end.State.Exiled.Count, Is.EqualTo(cards));
                Assert.That(played.State.Player.Stamina, Is.EqualTo(s.Player.Stamina - CardCatalog.WaterStance.Cost));
            });
        }

        [Test]
        public void AStanceFace_JoinsTheList_ASecondJoinsToo_AndBothCardsAreExiled()
        {
            // §4 (v4.4): a stance joins the list of permanent effects and nothing ends; a stance card goes to the exile pile, never the discard pile.
            var s = Opened(1, Idle, Fixtures.TurnGuardStance, CardCatalog.WaterStance);

            var rock = Play(s, "turn_guard_stance");
            var water = Play(rock.State, "water_stance");
            var end = End(water.State);
            var next = Begin(end.State);

            Assert.Multiple(() =>
            {
                Assert.That(rock.Events.OfType<StanceSet>().Single(), Is.EqualTo(new StanceSet(
                    Actor.Player, "turn_guard_stance", Fixtures.TurnGuardStance.Name, Fixtures.TurnGuardStance.Face.Stance!)));
                Assert.That(rock.State.Player.StanceList.Select(e => (e.Def, e.Source)),
                    Is.EqualTo(new[] { (Fixtures.TurnGuardStance.Face.Stance!, "turn_guard_stance") }));
                Assert.That(rock.Events.OfType<CardExiled>().Single().Card.Def.Id, Is.EqualTo("turn_guard_stance"));
                Assert.That(rock.State.Exiled.Select(c => c.Def.Id), Is.EqualTo(new[] { "turn_guard_stance" }));
                Assert.That(rock.State.DiscardPile, Is.Empty);

                Assert.That(water.Events.OfType<StanceSet>().Single(), Is.EqualTo(new StanceSet(
                    Actor.Player, "water_stance", CardCatalog.WaterStance.Name, CardCatalog.WaterStance.Face.Stance!)));
                Assert.That(water.State.Player.StanceList.Select(e => (e.Def, e.Source)), Is.EqualTo(new[]
                {
                    (Fixtures.TurnGuardStance.Face.Stance!, "turn_guard_stance"),
                    (CardCatalog.WaterStance.Face.Stance!, "water_stance"),
                }), "the first is not pushed out");
                Assert.That(water.State.Exiled.Select(c => c.Def.Id), Is.EqualTo(new[] { "turn_guard_stance", "water_stance" }));

                // The rest of the hand goes to the discard pile; the stance cards stay out of the deck.
                Assert.That(end.State.DiscardPile.Select(c => c.Def.Id), Is.All.EqualTo("filler"));
                Assert.That(end.State.DiscardPile, Has.Count.EqualTo(Constants.HandDraw - 2));
                Assert.That(end.State.Exiled, Has.Count.EqualTo(2));
                Assert.That(next.State.Hand.Select(c => c.Def.Id), Is.All.EqualTo("filler"));
                Assert.That(next.State.Hand, Has.Count.EqualTo(Constants.HandDraw - 2));
            });
        }

        [Test]
        public void TheSameStanceTwice_WorksTwice_AndNoCopyComesBack()
        {
            // §4 (v4.4): stacking. Two turn-start guard stances give Guard +3 twice at the next turn start. A copy left
            // in the hand is exiled as the turn ends, so a played stance is never drawn again.
            var s = Opened(1, Idle, Fixtures.TurnGuardStance, Fixtures.TurnGuardStance, Fixtures.TurnGuardStance);

            var first = Play(s, "turn_guard_stance");
            var second = Play(first.State, "turn_guard_stance");
            var end = End(second.State);
            var next = Begin(end.State);

            Assert.Multiple(() =>
            {
                Assert.That(first.State.Player.StanceList, Has.Count.EqualTo(1));
                Assert.That(first.State.Hand.Count(c => c.Def.Id == "turn_guard_stance"), Is.EqualTo(2), "the other copies are still in the hand");
                Assert.That(first.State.Exiled.Select(c => c.InstanceId), Is.EqualTo(new[] { "turn_guard_stance-0" }));
                Assert.That(second.State.Player.StanceList.Select(e => e.Source), Is.EqualTo(new[] { "turn_guard_stance", "turn_guard_stance" }));
                Assert.That(second.State.Exiled, Has.Count.EqualTo(2));
                Assert.That(end.State.DiscardPile.Any(c => c.Def.Id == "turn_guard_stance"), Is.False);
                Assert.That(end.State.Exiled, Has.Count.EqualTo(3), "the unplayed third copy goes too");
                Assert.That(next.Events.OfType<StanceFired>().Count(), Is.EqualTo(2));
                Assert.That(next.Events.OfType<GuardGained>().Select(g => g.Amount), Is.EqualTo(new[] { 3, 3 }));
                Assert.That(next.State.Player.Guard, Is.EqualTo(6), "two entries, two times the effect");
            });
        }

        [Test]
        public void ThereIsNoCapOnTheList_AndItEmptiesWhenTheNextBattleStarts()
        {
            var s = Opened(1, Idle, Fixtures.TurnGuardStance, CardCatalog.WaterStance, Fixtures.MovedPowerStance);
            s = s with { Player = s.Player with { Stamina = 10 } };
            for (int i = 0; i < 3; i++)
            {
                s = Play(s, new[] { "turn_guard_stance", "water_stance", "moved_power_stance" }[i]).State;
            }
            var again = TurnLoop.Start(new BattleSetup(Idle, Deck(new[] { Filler }), Cells, StartGap: 1), NoRng).State;

            Assert.Multiple(() =>
            {
                Assert.That(s.Player.StanceList, Has.Count.EqualTo(3));
                Assert.That(again.Player.StanceList, Is.Empty);
            });
        }

        // ---- §2.3 移動後 (v4.4): 連動(ムーブ) is read off the holder's own cell ----

        private static CardDef MovedJab() =>
            Fixtures.Card("moved_jab", 1, new Face(Power: 4), trait: new Trait(TraitCondition.Moved, TraitEffect.PowerBonus, 5));

        [Test]
        public void MovedAfter_HoldsOnlyOnceTheHoldersCellHasChanged_InTheSameTurn()
        {
            var s = Opened(2, Idle, StepIn, MovedJab());

            var cold = Play(Opened(1, Idle, StepIn, MovedJab()), "moved_jab");
            var stepped = Play(s, "step_in");
            var warm = Play(stepped.State, "moved_jab");

            Assert.Multiple(() =>
            {
                Assert.That(cold.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(4), "no move yet: the trait fails");
                Assert.That(stepped.State.Player.Moved, Is.True);
                Assert.That(warm.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(9), "moved first: 4 + 5");
                Assert.That(warm.Events.OfType<TraitEvaluated>().Single().Outcome.Triggered, Is.True);
            });
        }

        [Test]
        public void MovedAfter_DoesNotCountAMoveThatWentNowhere_NorTheNextTurn()
        {
            // Adjacent already: 前へ 1 has nowhere to go, so the cell did not change and 移動後 stays false.
            var s = Opened(0, Idle, StepIn, MovedJab());

            var blocked = Play(s, "step_in");
            var after = Play(blocked.State, "moved_jab");

            // A move that did happen lasts the turn and is cleared with the turn (§2.3).
            var s2 = Opened(2, Idle, StepIn, MovedJab());
            var moved = Play(s2, "step_in");
            var nextTurn = Begin(End(moved.State).State);

            Assert.Multiple(() =>
            {
                Assert.That(blocked.State.Player.Moved, Is.False);
                Assert.That(after.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(4));
                Assert.That(moved.State.Player.Moved, Is.True);
                Assert.That(nextTurn.State.Player.Moved, Is.False, "cleared with the turn");
            });
        }

        [Test]
        public void MovedAfter_IsNotSetByBeingPushed()
        {
            // 押された動きは相手の番に起きるので数えない: the player's cell changes, the flag does not.
            var shove = Fixtures.EnemyAction("shove", face: new Face(Push: 1, Reach: Reach.Only(0)), attributes: BattleAttribute.None);
            var pusher = Fixtures.Enemy("pusher", atZero: shove, atOneToTwo: shove, atThreePlus: shove);
            var s = Opened(0, pusher, Filler);

            var end = End(s);

            Assert.Multiple(() =>
            {
                Assert.That(end.Events.OfType<CellsMoved>().Any(m => m.Actor == Actor.Player && m.Pushed), Is.True, "the player was pushed");
                Assert.That(end.State.Player.Moved, Is.False);
            });
        }

        [Test]
        public void ATurnStartGuardStance_GivesThreeGuard_AtTheNextTurnStart_AfterTheGuardIsCleared()
        {
            // §4 ターン開始付与 / §9 steps 1-3: Guard goes to 0 first, then the stance's +3.
            var s = Opened(1, Idle, Fixtures.TurnGuardStance);

            var end = End(Play(s, "turn_guard_stance").State);
            var next = Begin(end.State);

            Assert.Multiple(() =>
            {
                Assert.That(end.State.Player.Guard, Is.EqualTo(3), "構え");
                Assert.That(next.Events.OfType<GuardCleared>().Single(), Is.EqualTo(new GuardCleared(Actor.Player, 3)));
                Assert.That(next.Events.OfType<StanceFired>().Single(), Is.EqualTo(new StanceFired(Actor.Player, "turn_guard_stance", StanceHook.TurnStart)));
                Assert.That(next.Events.OfType<GuardGained>().Single(), Is.EqualTo(new GuardGained(Actor.Player, 3, 3)));
                AssertInOrder(next.Events, typeof(GuardCleared), typeof(StanceFired), typeof(GuardGained), typeof(Drawn));
                Assert.That(next.State.Player.Guard, Is.EqualTo(3));
            });
        }

        [TestCase(2, true, 5)]
        [TestCase(3, true, 5)]
        [TestCase(1, false, 3)]
        public void WaterStance_AddsTwoRecovery_OnlyWhenTheNearestEnemyIsTwoOrMoreAway(int gap, bool fires, int recovered)
        {
            // §4 when (いちばん近い敵との間合いが 2 以上のターン開始だけ): 水の構え adds +2 to step 2.
            var s = Opened(gap, Idle, CardCatalog.WaterStance);
            s = s with { Player = s.Player with { Stamina = 2 } };

            var next = Begin(End(Play(s, "water_stance").State).State);

            Assert.Multiple(() =>
            {
                Assert.That(next.Events.OfType<StaminaRecovered>().Single(), Is.EqualTo(new StaminaRecovered(Actor.Player, recovered, recovered, 10)));
                Assert.That(next.Events.OfType<StanceFired>().Any(e => e.Hook == StanceHook.TurnStart), Is.EqualTo(fires));
            });
        }

        [TestCase(2, true, 8)]
        [TestCase(1, false, 3)]
        public void RootStride_GivesFiveGuard_AtTurnEnd_WhenTheGapIsTwoOrMore_BeforeReserve(int startGap, bool fires, int guardAfterReserve)
        {
            // §4 (turn-end stance) / §9 step 7: at turn end 根渡り gives +5 if N ≥ 2, then 構え. It is a
            // stance card only since v4.4 (#257, #333): it no longer steps back.
            var s = Opened(startGap, Idle, CardCatalog.RootStride);

            var played = Play(s, "root_stride").State;
            var end = End(played);

            Assert.Multiple(() =>
            {
                Assert.That(played.Gap, Is.EqualTo(startGap));
                Assert.That(end.Events.OfType<StanceFired>().Any(e => e.Actor == Actor.Player && e.Hook == StanceHook.TurnEnd), Is.EqualTo(fires));
                Assert.That(end.Events.OfType<ReserveChecked>().First(), Is.EqualTo(new ReserveChecked(Actor.Player, 7, 3, guardAfterReserve)));
                if (fires)
                {
                    Assert.That(end.Events.OfType<GuardGained>().First(), Is.EqualTo(new GuardGained(Actor.Player, 5, 5)));
                    AssertInOrder(end.Events, typeof(StanceFired), typeof(GuardGained), typeof(ReserveChecked), typeof(HandDiscarded));
                }
                else
                {
                    Assert.That(end.Events.OfType<GuardGained>().Where(e => e.Actor == Actor.Player), Is.Empty);
                }
            });
        }

        [Test]
        public void AMovedStance_AddsFive_OnlyAfterAMoveCardThisTurn()
        {
            // §4 条件付き加算 (when = a move was played earlier this turn; the v4.9 流れの構え's shape).
            var s = Opened(1, Idle, Fixtures.MovedPowerStance, Jab(10), StepIn, Jab(10));

            var flow = Play(s, "moved_power_stance");
            var still = Play(flow.State, "jab10");
            var stepped = Play(still.State, "step_in");
            var preview = TurnLoop.Preview(stepped.State, InHand(stepped.State, "jab10"))!;
            var moved = Play(stepped.State, "jab10");

            Assert.Multiple(() =>
            {
                Assert.That(still.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(10));
                Assert.That(still.Events.OfType<StanceFired>(), Is.Empty);
                Assert.That(preview.RawPower, Is.EqualTo(15));
                Assert.That(moved.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(15));
                Assert.That(moved.Events.OfType<StanceFired>().Single(), Is.EqualTo(new StanceFired(Actor.Player, "moved_power_stance", StanceHook.AttackBonus)));
            });
        }

        [Test]
        public void WolfStance_AddsThree_OnlyAgainstABleedingTarget()
        {
            // §4 条件付き加算 (狼の構え: the foe hit holds 出血). 裂き斬り's own blow comes before its bleed.
            // 狼の構え is a stance card only since v4.4 (#257, #333): it strikes nothing itself.
            var s = Opened(1, Idle, CardCatalog.WolfStance, Jab(10), CardCatalog.Rend, Jab(10));

            var wolf = Play(s, "wolf_stance");
            var dry = Play(wolf.State, "jab10");
            var rend = Play(dry.State, "rend");
            var bleeding = Play(rend.State, "jab10");

            Assert.Multiple(() =>
            {
                Assert.That(wolf.Events.OfType<DamageDealt>(), Is.Empty);
                Assert.That(dry.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(10));
                Assert.That(rend.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(3));
                Assert.That(rend.Events.OfType<StatusApplied>().Single(), Is.EqualTo(new StatusApplied(Actor.Player, Actor.Enemy, StatusKind.Bleed, 1, 1, false)));
                Assert.That(bleeding.Events.OfType<DamageDealt>().Single().Raw, Is.EqualTo(13));
                Assert.That(bleeding.Events.OfType<StanceFired>().Single(), Is.EqualTo(new StanceFired(Actor.Player, "wolf_stance", StanceHook.AttackBonus)));
            });
        }

        [Test]
        public void PriestPrayer_ReactsToTheFirstHitOfATurn_Only()
        {
            // §4 被弾時の反応 (司祭の祈り: stamina +1 and Guard +3, once a turn).
            var s = OpenedAgainstTwo(CardCatalog.PriestPrayer);

            var turn1 = End(Play(s, "priest_prayer").State);
            var turn2 = End(Begin(turn1.State).State);

            Assert.Multiple(() =>
            {
                Assert.That(turn1.Events.OfType<DamageDealt>().Select(d => d.Unit), Is.EqualTo(new[] { 0, 1 }), "both enemies hit");
                Assert.That(turn1.Events.OfType<StanceFired>().Single(),
                    Is.EqualTo(new StanceFired(Actor.Player, "priest_prayer", StanceHook.OnHit) { Unit = 0 }));
                Assert.That(turn1.Events.OfType<StaminaGained>().Single(), Is.EqualTo(new StaminaGained(Actor.Player, 1, 9) { Unit = 0 }));
                Assert.That(turn1.Events.OfType<GuardGained>().Where(e => e.Actor == Actor.Player).Single(),
                    Is.EqualTo(new GuardGained(Actor.Player, 3, 3) { Unit = 0 }));
                // 構え 3 soaks 3 of the 5 (2 through), the prayer's 3 soaks 3 of the 4 (1 through).
                Assert.That(turn1.State.Player.Hp, Is.EqualTo(47));
                Assert.That(turn1.State.Player.Stamina, Is.EqualTo(9));

                Assert.That(turn2.Events.OfType<StanceFired>().Select(e => e.Unit), Is.EqualTo(new[] { 0 }), "a new turn, one reaction again");
            });
        }

        [Test]
        public void SpearWall_BleedsEveryAttacker_OnEveryHit()
        {
            // §4 被弾時の反応 (槍衾: 出血 1 on the attacker for each hit taken).
            var s = OpenedAgainstTwo(CardCatalog.SpearWall);

            var end = End(Play(s, "spear_wall").State);

            Assert.Multiple(() =>
            {
                Assert.That(end.Events.OfType<StanceFired>().Select(e => e.Unit), Is.EqualTo(new[] { 0, 1 }));
                Assert.That(end.Events.OfType<StatusApplied>(), Is.EqualTo(new[]
                {
                    new StatusApplied(Actor.Player, Actor.Enemy, StatusKind.Bleed, 1, 1, false) { Unit = 0 },
                    new StatusApplied(Actor.Player, Actor.Enemy, StatusKind.Bleed, 1, 1, false) { Unit = 1 },
                }));
                Assert.That(end.State.Enemies.Select(e => e.Body.Statuses.Stacks(StatusKind.Bleed)), Is.EqualTo(new[] { 1, 1 }));
            });
        }

        // ---- §4 コストの割引 (鉄壁の構え, #333) ----

        /// <summary>A column-2 Guard card: cost 2, 2 − 1 = 1 under 鉄壁の構え.</summary>
        private static readonly CardDef Wall2 =
            Fixtures.Card("wall2", 2, new Face(Guard: 9), BattleAttribute.Guard, targets: TargetKind.Self);

        private static int Spent(StepResult step) => step.Events.OfType<StaminaSpent>().Single().Amount;

        private static bool Discounted(StepResult step) =>
            step.Events.OfType<StanceFired>().Any(e => e.Hook == StanceHook.CostDiscount);

        [Test]
        public void IronWall_TakesOneOffOneGuardCard_OnceATurn_AndAgainNextTurn()
        {
            // battle_core_v4 §4 「毎ターン 1 回、<属性> のカードのコスト −1」: 鉄壁の構え discounts 防御.
            var s = Opened(1, Idle, CardCatalog.IronWall, Wall2, Wall2, Jab(10, column: 2));
            var walled = Play(s, "iron_wall");
            var w = walled.State;
            var previewFirst = TurnLoop.Preview(w, InHand(w, "wall2"))!;
            var first = Play(w, "wall2");
            var previewSecond = TurnLoop.Preview(first.State, InHand(first.State, "wall2"))!;
            var second = Play(first.State, "wall2");
            var next = Begin(End(second.State).State).State;

            Assert.Multiple(() =>
            {
                Assert.That(TurnLoop.CostNow(s, Wall2), Is.EqualTo(2), "no stance yet");
                Assert.That(walled.Events.OfType<StanceSet>().Single().Stance,
                    Is.EqualTo(new StanceDef(StanceHook.CostDiscount, Attribute: BattleAttribute.Guard)));

                // The first Guard card of the turn costs 1; the preview, CostNow and the payment agree.
                Assert.That(TurnLoop.CostNow(w, Wall2), Is.EqualTo(1));
                Assert.That(previewFirst.Cost, Is.EqualTo(1));
                Assert.That(Spent(first), Is.EqualTo(previewFirst.Cost));
                Assert.That(first.Events.OfType<StanceFired>().Single(),
                    Is.EqualTo(new StanceFired(Actor.Player, "iron_wall", StanceHook.CostDiscount)));
                AssertInOrder(first.Events, typeof(CardPlayed), typeof(StanceFired), typeof(StaminaSpent));
                Assert.That(first.State.Player.Stamina, Is.EqualTo(10 - 2 - 1));

                // The second pays its column: the one discount of the turn is spent.
                Assert.That(previewSecond.Cost, Is.EqualTo(2));
                Assert.That(Spent(second), Is.EqualTo(2));
                Assert.That(Discounted(second), Is.False);

                // The next turn has a discount again.
                Assert.That(next.Turn, Is.EqualTo(2));
                Assert.That(TurnLoop.CostNow(next, Wall2), Is.EqualTo(1));
            });
        }

        [Test]
        public void IronWall_LetsAGuardCardBePaidForWithOneStaminaLess()
        {
            // CanPlay reads the discounted cost: 1 stamina pays for a column-2 Guard card.
            var s = Opened(1, Idle, CardCatalog.IronWall, Wall2);
            var walled = Play(s, "iron_wall").State;
            var poor = walled with { Player = walled.Player with { Stamina = 1 } };
            var bare = s with { Player = s.Player with { Stamina = 1 } };

            Assert.Multiple(() =>
            {
                Assert.That(TurnLoop.CanPlay(bare, InHand(bare, "wall2")), Is.EqualTo(PlayRefusal.NotEnoughStamina));
                Assert.That(TurnLoop.CanPlay(poor, InHand(poor, "wall2")), Is.EqualTo(PlayRefusal.None));
                Assert.That(Play(poor, "wall2").State.Player.Stamina, Is.EqualTo(0));
            });
        }

        [Test]
        public void TwoIronWalls_DiscountTwoCardsATurn_OneEach()
        {
            // §4: two entries work twice a turn — on two cards, never 2 off the same card.
            var s = Opened(1, Idle, CardCatalog.IronWall, CardCatalog.IronWall, Wall2, Wall2, Wall2);
            var walled = Play(Play(s, "iron_wall").State, "iron_wall").State;
            var first = Play(walled, "wall2");
            var second = Play(first.State, "wall2");
            var third = Play(second.State, "wall2");

            Assert.Multiple(() =>
            {
                Assert.That(walled.Player.StanceList.Count(e => e.Def.Hook == StanceHook.CostDiscount), Is.EqualTo(2));
                Assert.That(TurnLoop.CostNow(walled, Wall2), Is.EqualTo(1), "one entry a card");
                Assert.That(Spent(first), Is.EqualTo(1));
                Assert.That(Spent(second), Is.EqualTo(1));
                Assert.That(Spent(third), Is.EqualTo(2));
                Assert.That(first.Events.OfType<StanceFired>().Concat(second.Events.OfType<StanceFired>()).Count(), Is.EqualTo(2));
                Assert.That(Discounted(third), Is.False);
                Assert.That(third.State.Player.StanceList.All(e => e.ReactedTurn == 1), Is.True);
            });
        }

        [Test]
        public void IronWall_DiscountsOnlyCardsThatCountAsGuard()
        {
            // §2.1: the folded attribute decides. 観察 (G + Sk) and 後ろ跳び (movement with a Guard) count
            // as 防御; 躱し斬り (A + G) counts as 攻撃; 集中 is スキル and 水の構え スタンス.
            var walled = Play(Opened(0, Idle, CardCatalog.IronWall), "iron_wall").State;

            Assert.Multiple(() =>
            {
                Assert.That(TurnLoop.CostNow(walled, CardCatalog.Observe), Is.EqualTo(0));
                Assert.That(TurnLoop.CostNow(walled, CardCatalog.BackLeap), Is.EqualTo(0));
                Assert.That(TurnLoop.CostNow(walled, CardCatalog.Brace), Is.EqualTo(1));
                Assert.That(TurnLoop.CostNow(walled, CardCatalog.EvadeCut), Is.EqualTo(2));
                Assert.That(TurnLoop.CostNow(walled, CardCatalog.Focus), Is.EqualTo(3));
                Assert.That(TurnLoop.CostNow(walled, CardCatalog.WaterStance), Is.EqualTo(2));
                Assert.That(TurnLoop.CostNow(walled, CardCatalog.IronWall), Is.EqualTo(2));
            });
        }

        [Test]
        public void IronWall_StopsAtZero_AndIsNotSpentOnACardAlreadyFree()
        {
            // Floor 0, after the card's own コスト −1: a Guard card its trait already makes free keeps the
            // turn's discount for the next Guard card, which then costs 0.
            var freeBlock = Fixtures.Card("free_block", 1, new Face(Guard: 4), BattleAttribute.Guard,
                new Trait(TraitCondition.Combo, TraitEffect.CostDown, 1, Attribute: BattleAttribute.Stance), TargetKind.Self);
            var walled = Play(Opened(1, Idle, CardCatalog.IronWall, freeBlock, Block, Block), "iron_wall").State;
            var free = Play(walled, "free_block");
            var block = Play(free.State, "block");

            Assert.Multiple(() =>
            {
                Assert.That(TurnLoop.CostNow(walled, freeBlock), Is.EqualTo(0));
                Assert.That(Spent(free), Is.EqualTo(0));
                Assert.That(Discounted(free), Is.False, "nothing to save");
                Assert.That(TurnLoop.CostNow(free.State, Block), Is.EqualTo(0), "1 − 1, not below 0");
                Assert.That(Spent(block), Is.EqualTo(0));
                Assert.That(Discounted(block), Is.True);
                Assert.That(TurnLoop.CostNow(block.State, Block), Is.EqualTo(1));
            });
        }

        [Test]
        public void IronWall_Reserve_CountsTheStaminaLeftAfterTheDiscountedCost()
        {
            // §2.3 温存 「使用後の残スタミナ ≥ n」: #11 呼吸を整える (G, cost 2, 温存(残 ≥ 6)) at 7 stamina
            // pays 1 under 鉄壁の構え and keeps 6; without the stance it pays 2 and keeps 5.
            var s = Opened(1, Idle, CardCatalog.IronWall, ReserveBrace);
            var walled = Play(s, "iron_wall").State;
            var seven = walled with { Player = walled.Player with { Stamina = 7 } };
            var bare = s with { Player = s.Player with { Stamina = 7 } };
            var braced = Play(seven, "brace");

            Assert.Multiple(() =>
            {
                Assert.That(TurnLoop.Preview(seven, InHand(seven, "brace"))!.TraitHolds, Is.True);
                Assert.That(TurnLoop.Preview(bare, InHand(bare, "brace"))!.TraitHolds, Is.False);
                Assert.That(Spent(braced), Is.EqualTo(1));
                Assert.That(braced.State.Player.NextTurnRecoveryBonus, Is.EqualTo(1));
                Assert.That(Play(bare, "brace").State.Player.NextTurnRecoveryBonus, Is.EqualTo(0));
            });
        }

        // ---- #253: a stance that gives a status on every attack ----

        /// <summary>A stance card whose stance gives the foe each blow lands on the word × stacks (#253).</summary>
        private static CardDef StingStance(StatusKind kind, int stacks, StanceWhen when = StanceWhen.Always, int threshold = 0) =>
            Fixtures.Card("sting_stance", 1,
                new Face(Stance: new StanceDef(StanceHook.StatusOnAttack, when, threshold, Status: kind, StatusStacks: stacks)),
                BattleAttribute.Stance, targets: TargetKind.Self);

        [Test]
        public void StatusOnAttack_GivesItsWordOnEveryBlow_AndTheSecondBlowTakesTheFragileTheFirstLeft()
        {
            // #253 (§2.4 hits / §4): 脆化 1 after each blow. 6, then 6 × 1.5 = 9 spending it, and one more left for the next attack.
            var s = Play(Opened(1, Idle, StingStance(StatusKind.Fragile, 1), TwoHits(6)), "sting_stance").State;

            var play = Play(s, "two_hits6");
            var fired = new StanceFired(Actor.Player, "sting_stance", StanceHook.StatusOnAttack);
            var applied = new StatusApplied(Actor.Player, Actor.Enemy, StatusKind.Fragile, 1, 1, false);

            Assert.Multiple(() =>
            {
                Assert.That(play.Events.OfType<DamageDealt>(), Is.EqualTo(new[]
                {
                    new DamageDealt(Actor.Player, Actor.Enemy, 6, 0, 6, 0, 54),
                    new DamageDealt(Actor.Player, Actor.Enemy, 9, 0, 9, 0, 45) { Multiplier = StatusKind.Fragile },
                }));
                Assert.That(play.Events.OfType<StanceFired>(), Is.EqualTo(new[] { fired, fired }));
                Assert.That(play.Events.OfType<StatusApplied>(), Is.EqualTo(new[] { applied, applied }));
                Assert.That(play.Events.OfType<StatusConsumed>().Single(), Is.EqualTo(new StatusConsumed(Actor.Enemy, StatusKind.Fragile, 0)));
                AssertInOrder(play.Events, typeof(DamageDealt), typeof(StanceFired), typeof(StatusApplied),
                    typeof(StatusConsumed), typeof(DamageDealt), typeof(StanceFired), typeof(StatusApplied));
                Assert.That(play.State.Enemy.Statuses.Stacks(StatusKind.Fragile), Is.EqualTo(1), "left for the next attack");
            });
        }

        [TestCase(0, true)]
        [TestCase(1, false)]
        public void StatusOnAttack_GivesItsWordOnce_ForASingleBlow_OnlyWhereItsConditionHolds(int gap, bool fires)
        {
            // #253 / §4 when: 出血 1 on attacks at a foe at gap 0.
            var s = Play(Opened(gap, Idle, StingStance(StatusKind.Bleed, 1, StanceWhen.GapAtMost, 0), Jab(10)), "sting_stance").State;

            var play = Play(s, "jab10");

            Assert.Multiple(() =>
            {
                Assert.That(play.Events.OfType<StanceFired>().Count(), Is.EqualTo(fires ? 1 : 0));
                Assert.That(play.Events.OfType<StatusApplied>().Count(), Is.EqualTo(fires ? 1 : 0));
                Assert.That(play.State.Enemy.Statuses.Stacks(StatusKind.Bleed), Is.EqualTo(fires ? 1 : 0));
            });
        }

        [Test]
        public void AbyssStance_SlowsTheFoe2_OnlyWithABlowThatLandsAfterAMoveThisTurn()
        {
            // swordsman_cards_v4 #45 (v4.14, #903): 移動後の攻撃が当たるたび敵に鈍足 2. 移動後 is the holder's own cell having
            // changed earlier this turn (§2.3), so a card's own move, which resolves after its blow, does not count for it.
            var lunge = Fixtures.Card("lunge", 1, new Face(Power: 10, Move: 1));
            var stance = Play(Opened(1, Idle, CardCatalog.AbyssStance, StepIn, Jab(10), lunge), "abyss_stance").State;
            var slowed = new StatusApplied(Actor.Player, Actor.Enemy, StatusKind.Slow, 2, 2, false);

            var still = Play(stance, "jab10");
            var ownMove = Play(stance, "lunge");
            var stepped = Play(Play(stance, "step_in").State, "jab10");
            var afterOwnMove = Play(ownMove.State, "jab10");

            Assert.Multiple(() =>
            {
                Assert.That(CardCatalog.AbyssStance.Face.Stance, Is.EqualTo(
                    new StanceDef(StanceHook.StatusOnAttack, StanceWhen.MovedThisTurn, Status: StatusKind.Slow, StatusStacks: 2)));

                Assert.That(still.Events.OfType<StanceFired>(), Is.Empty, "no move yet this turn");
                Assert.That(still.State.Enemy.Statuses.Has(StatusKind.Slow), Is.False);
                Assert.That(ownMove.Events.OfType<StanceFired>(), Is.Empty, "the lunge's own step comes after its blow");

                Assert.That(stepped.Events.OfType<StanceFired>().Single(), Is.EqualTo(new StanceFired(Actor.Player, "abyss_stance", StanceHook.StatusOnAttack)));
                Assert.That(stepped.Events.OfType<StatusApplied>().Single(), Is.EqualTo(slowed));
                Assert.That(stepped.State.Enemy.Statuses.Stacks(StatusKind.Slow), Is.EqualTo(2));
                Assert.That(afterOwnMove.State.Enemy.Statuses.Stacks(StatusKind.Slow), Is.EqualTo(2), "the lunge's step counts for the next blow");
            });
        }

        [Test]
        public void StatusOnAttack_GivesNothing_ToAFoeTheBlowTookDown()
        {
            // #253: "a" falls to the first blow; the fight goes on against "b", and nothing lands on "a".
            var s = Play(OpenedAgainstTwo(StingStance(StatusKind.Bleed, 1), TwoHits(6)), "sting_stance").State;
            s = s.WithEnemy(0, s.Enemies[0].Body with { Hp = 5 });

            var play = Play(s, "two_hits6");

            Assert.Multiple(() =>
            {
                Assert.That(play.Events.OfType<DamageDealt>().Single().TargetHpAfter, Is.EqualTo(0));
                Assert.That(play.Events.OfType<StanceFired>(), Is.Empty);
                Assert.That(play.Events.OfType<StatusApplied>(), Is.Empty);
                Assert.That(play.State.Result, Is.EqualTo(GameResult.Ongoing));
            });
        }

        [Test]
        public void StatusOnAttack_WorksTheSameForAnEnemy_AndGivesNothingOnAWhiff()
        {
            // #253: an enemy in the stance puts 脆化 1 on the player after each of its two blows (6, then 9);
            // stepped out of its reach, the action whiffs and the stance does not fire.
            var twin = Fixtures.EnemyAction("twin", face: new Face(Power: 6, Hits: 2, Reach: Reach.Only(0)));
            var s = Opened(0, Fixtures.Enemy("twin_fixture", atZero: twin), StepOut);
            s = s.WithEnemy(s.Enemy.WithStance(new StanceDef(StanceHook.StatusOnAttack, Status: StatusKind.Fragile, StatusStacks: 1), "enemy_stance"));

            var hit = End(s with { Player = s.Player with { Stamina = 0, Guard = 0 } });
            var whiff = End(Play(s, "step_out").State);
            var fired = new StanceFired(Actor.Enemy, "enemy_stance", StanceHook.StatusOnAttack);

            Assert.Multiple(() =>
            {
                Assert.That(hit.Events.OfType<DamageDealt>().Select(d => d.Raw), Is.EqualTo(new[] { 6, 9 }));
                Assert.That(hit.Events.OfType<StanceFired>(), Is.EqualTo(new[] { fired, fired }));
                Assert.That(hit.Events.OfType<StatusApplied>(), Is.EqualTo(new[]
                {
                    new StatusApplied(Actor.Enemy, Actor.Player, StatusKind.Fragile, 1, 1, false),
                    new StatusApplied(Actor.Enemy, Actor.Player, StatusKind.Fragile, 1, 1, false),
                }));
                Assert.That(hit.State.Player.Hp, Is.EqualTo(Constants.PlayerMaxHp - 15));
                Assert.That(hit.State.Player.Statuses.Stacks(StatusKind.Fragile), Is.EqualTo(1));

                Assert.That(whiff.Events.OfType<ActionWhiffed>().Single().SourceId, Is.EqualTo("twin"));
                Assert.That(whiff.Events.OfType<StanceFired>(), Is.Empty);
                Assert.That(whiff.State.Player.Statuses.Has(StatusKind.Fragile), Is.False);
            });
        }

        [Test]
        public void AnchorStance_RefusesThePolearmsShove()
        {
            // §4 (錨の構え) / §7.3: push and pull no longer move the holder, so there is no wall either.
            var s = Opened(0, RulePolearm.Def, CardCatalog.AnchorStance);
            Assert.That(s.Omen!.ActionId, Is.EqualTo("shove"));

            var end = End(Play(s, "anchor_stance").State);

            Assert.Multiple(() =>
            {
                // 構え 3 (錨の構え gives no Guard of its own since v4.4, #333): the shove loses its 無防備 +3
                // and the Guard soaks 3 of its 6.
                Assert.That(end.Events.OfType<DamageDealt>().Single(), Is.EqualTo(new DamageDealt(Actor.Enemy, Actor.Player, 6, 3, 3, 0, 47)));
                Assert.That(end.Events.OfType<StanceFired>().Single(), Is.EqualTo(new StanceFired(Actor.Player, "anchor_stance", StanceHook.PushImmune)));
                Assert.That(end.Events.OfType<PushRefused>().Single(), Is.EqualTo(new PushRefused(Actor.Player, 1) { ByStance = true }));
                Assert.That(end.Events.OfType<CellsMoved>(), Is.Empty);
                Assert.That(end.Events.OfType<WallHit>(), Is.Empty);
                Assert.That(end.State.Player.Cell, Is.EqualTo(2));
                Assert.That(end.State.Gap, Is.EqualTo(0));
            });
        }

        [Test]
        public void RootBind_BreaksOneStamina_WhenAnEnemyMovesItself()
        {
            // §4 (根縛り) : the polearm's own 踏み込み costs it 1 stamina; the player's own move and a whiff do not.
            var s = Opened(2, RulePolearm.Def, CardCatalog.RootBind, StepOut);

            var bound = Play(s, "root_bind");
            var backed = Play(bound.State, "step_out");
            var turn1 = End(backed.State);
            var turn2 = End(Begin(turn1.State).State);

            Assert.Multiple(() =>
            {
                Assert.That(bound.Events.OfType<StanceSet>().Single().SourceId, Is.EqualTo("root_bind"));
                Assert.That(bound.Events.OfType<StatusApplied>(), Is.Empty, "a stance card only since v4.4 (#333): it slows nobody");
                Assert.That(backed.State.Gap, Is.EqualTo(3));
                Assert.That(backed.Events.OfType<StaminaBroken>(), Is.Empty, "the player's own move does not count");

                // Turn 1: the sweep declared at gap 2 whiffs at gap 3; nobody moved. From gap 3 the next omen is 踏み込み.
                Assert.That(turn1.Events.OfType<ActionWhiffed>().Single().SourceId, Is.EqualTo("sweep"));
                Assert.That(turn1.Events.OfType<StaminaBroken>(), Is.Empty);
                Assert.That(turn1.State.Omen!.ActionId, Is.EqualTo("step_forward"));

                // Turn 2: the polearm steps in 5 → 4 and the bind takes 1: 8 + 2 − 1 (cost) − 1 = 8.
                Assert.That(turn2.Events.OfType<StatusTicked>(), Is.Empty, "nothing slowed it");
                Assert.That(turn2.Events.OfType<CellsMoved>().Single(), Is.EqualTo(new CellsMoved(Actor.Enemy, 5, 4, Pushed: false)));
                Assert.That(turn2.Events.OfType<StanceFired>().Single(), Is.EqualTo(new StanceFired(Actor.Player, "root_bind", StanceHook.BreakOnFoeMove)));
                Assert.That(turn2.Events.OfType<StaminaBroken>().Single(), Is.EqualTo(new StaminaBroken(Actor.Player, Actor.Enemy, 1, 8)));
                AssertInOrder(turn2.Events, typeof(CellsMoved), typeof(StanceFired), typeof(StaminaBroken));
                Assert.That(turn2.State.Enemy.Stamina, Is.EqualTo(8));
            });
        }

        [Test]
        public void TheNextOmen_CountsTheFatigueTheEnemyAlreadyHolds()
        {
            // §9 step 12 / #70: the omen is judged on the stamina the enemy will hold when it acts, and
            // 疲労 already on it takes 1 off that recovery. The polearm at gap 1 holds 1 + 疲労 2: it
            // recovers 1 (2 − 1), sweeps for 2 and is left with 0 and 疲労 1. Next time it recovers only
            // 1, so the omen must be the cost-1 thrust, not a sweep it could not pay for.
            var s = Opened(1, RulePolearm.Def, Filler);
            s = s.WithEnemy(s.Enemy with { Stamina = 1, Statuses = StatusSet.Of((StatusKind.Fatigue, 2)) });
            var end = End(s);

            Assert.Multiple(() =>
            {
                Assert.That(end.Events.OfType<ActionExecuted>().Single().Action.Id, Is.EqualTo("sweep"));
                Assert.That(end.State.Enemy.Stamina, Is.EqualTo(0));
                Assert.That(end.State.Enemy.Statuses.Stacks(StatusKind.Fatigue), Is.EqualTo(1));
                Assert.That(end.State.Omen!.ActionId, Is.EqualTo("reach_thrust"));
            });
        }
    }
}
