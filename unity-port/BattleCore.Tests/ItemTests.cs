using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace BattleCore.Tests
{
    /// <summary>battle_core_v4 §9.2: consumables in battle, any number a turn, between cards, at no stamina.</summary>
    public class ItemTests
    {
        private static readonly IRng NoShuffle = new FixedRng(0.9999999);

        private static readonly CardDef Filler = Fixtures.Card("filler", face: new Face(Guard: 1), attributes: BattleAttribute.Guard, targets: TargetKind.Self);

        private static readonly EnemyActionDef Strike = Fixtures.EnemyAction("strike", face: new Face(Power: 9, Reach: new Reach(0, 7)));

        private static readonly EnemyDef Striker = Fixtures.Enemy("striker", atZero: Strike, atOneToTwo: Strike, atThreePlus: Strike);

        private static readonly BattleItem Herb = new BattleItem("herb", BattleItemKind.Heal, 20);
        private static readonly BattleItem Water = new BattleItem("water", BattleItemKind.Stamina, 3);
        private static readonly BattleItem Oil = new BattleItem("oil", BattleItemKind.Empower, 2);
        private static readonly BattleItem Ash = new BattleItem("ash", BattleItemKind.Daunt, 2);
        private static readonly BattleItem Leap = new BattleItem("leap", BattleItemKind.Move, 2);

        private static BattleState Opened(params BattleItem[] items)
        {
            var deck = new List<CardInstance>();
            for (int i = 0; i < Constants.DeckMin; i++) deck.Add(new CardInstance("filler-" + i, Filler));
            var setup = new BattleSetup(Striker, deck, 8, MoreEnemies: new[] { Striker }, PlayerStartHp: 35, PlayerStartStamina: 2) { Items = items };
            return TurnLoop.BeginPlayerTurn(TurnLoop.Start(setup, NoShuffle).State, NoShuffle).State;
        }

        [Test]
        public void Herb_HealsAShareOfTheMaximum_AndLeavesItsSlot()
        {
            var after = TurnLoop.UseItem(Opened(Herb, Water), 0);
            Assert.That(after.State.Player.Hp, Is.EqualTo(45));
            Assert.That(after.State.Items, Is.EqualTo(new[] { Water }));
            Assert.That(after.Events[0], Is.EqualTo(new ItemUsed(Actor.Player, Herb, 0)));
            Assert.That(after.Events[1], Is.EqualTo(new Healed(Actor.Player, 10, 45)));
        }

        [Test]
        public void Herb_StopsAtTheMaximum_AndIsRefusedThere()
        {
            var s = Opened(Herb);
            Assert.That(TurnLoop.UseItem(s with { Player = s.Player with { Hp = 47 } }, 0).State.Player.Hp, Is.EqualTo(50));
            Assert.That(TurnLoop.CanUseItem(s with { Player = s.Player with { Hp = 50 } }, 0), Is.EqualTo(ItemRefusal.NoEffect));
        }

        [Test]
        public void Water_GivesThree_AndTheUseCostsNone()
        {
            var s = Opened(Water);
            Assert.That(TurnLoop.UseItem(s, 0).State.Player.Stamina, Is.EqualTo(s.Player.Stamina + 3));
        }

        [Test]
        public void AnyNumberATurn_ButOnlyInThePlayersTurn()
        {
            var s = TurnLoop.UseItem(Opened(Herb, Oil), 0).State;
            Assert.That(TurnLoop.CanUseItem(TurnLoop.EndTurn(s, NoShuffle).State, 0), Is.EqualTo(ItemRefusal.NotPlayerTurn));
            Assert.That(TurnLoop.UseItem(s, 0).State.Player.Statuses.Stacks(StatusKind.Empower), Is.EqualTo(2));
        }

        [Test]
        public void AnItemIsNotACard()
        {
            var s = Opened(Oil);
            var after = TurnLoop.UseItem(s, 0).State;
            Assert.That(after.Player.PlayedThisTurn, Is.EqualTo(s.Player.PlayedThisTurn));
            Assert.That(after.Hand, Is.EqualTo(s.Hand));
        }

        [Test]
        public void Ash_DauntsEveryStandingEnemy_AndTheOmensShowIt()
        {
            var s = Opened(Ash);
            var after = TurnLoop.UseItem(s, 0).State;
            foreach (int i in after.Living)
            {
                Assert.That(after.Enemies[i].Body.Statuses.Stacks(StatusKind.Intimidate), Is.EqualTo(2));
                Assert.That(TurnLoop.PreviewOmen(after, i)!.Damage, Is.EqualTo(TurnLoop.PreviewOmen(s, i)!.Damage - 3));
            }
        }

        [Test]
        public void Leap_GoesTheWayItIsTold_AndIsRefusedWhereItCannotGo()
        {
            var s = Opened(Leap);
            var ahead = TurnLoop.UseItem(s, 0, 1).State;
            Assert.That(ahead.Player.Cell, Is.EqualTo(s.Player.Cell + 2));
            Assert.That(ahead.Player.Moved, Is.True);
            var edge = s with { Player = s.Player with { Cell = 1 } };
            Assert.That(TurnLoop.CanUseItem(edge, 0, -1), Is.EqualTo(ItemRefusal.NoEffect));
            Assert.That(TurnLoop.CanUseItem(edge, 0, 1), Is.EqualTo(ItemRefusal.None));
        }

        [Test]
        public void AMapOnlyItem_FillsItsSlot_AndIsRefused()
        {
            var s = Opened(new BattleItem("stone", BattleItemKind.None, 0));
            Assert.That(TurnLoop.CanUseItem(s, 0), Is.EqualTo(ItemRefusal.NotInBattle));
            Assert.Throws<InvalidOperationException>(() => TurnLoop.UseItem(s, 0));
        }

        [Test]
        public void ABattleHandedNoItems_HasNone()
        {
            Assert.That(TurnLoop.CanUseItem(Opened(), 0), Is.EqualTo(ItemRefusal.NoSuchItem));
        }
    }
}
