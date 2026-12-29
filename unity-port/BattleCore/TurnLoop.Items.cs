using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleCore
{
    // battle_core_v4 §9.2: consumables in battle. One a turn, between cards, at no stamina. An item is not a
    // card: it counts for no trait, no mastery and no limit on cards played.
    public static partial class TurnLoop
    {
        /// <param name="direction">For <see cref="BattleItemKind.Move"/>: +1 forward, −1 back. Not read for the rest.</param>
        public static ItemRefusal CanUseItem(BattleState state, int index, int direction = 1)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (state.Result != GameResult.Ongoing) return ItemRefusal.BattleOver;
            if (state.Phase != BattlePhase.PlayerAction) return ItemRefusal.NotPlayerTurn;
            if (index < 0 || index >= state.Items.Count) return ItemRefusal.NoSuchItem;
            if (state.ItemUsedTurn == state.Turn) return ItemRefusal.UsedThisTurn;

            var item = state.Items[index];
            var player = state.Player;
            bool acts = item.Kind switch
            {
                BattleItemKind.Heal => player.Hp < player.MaxHp,
                BattleItemKind.Stamina => player.Stamina < player.MaxStamina,
                BattleItemKind.Empower => player.Statuses.Has(StatusKind.Empower) || player.Statuses.Add(StatusKind.Empower, 1, Constants.StatusKindsPlayer).Has(StatusKind.Empower),
                BattleItemKind.Move => Walks(state, item, direction),
                _ => true,
            };
            return acts ? ItemRefusal.None : ItemRefusal.NoEffect;
        }

        public static StepResult UseItem(BattleState state, int index, int direction = 1)
        {
            if (direction != 1 && direction != -1)
                throw new ArgumentOutOfRangeException(nameof(direction), direction, "+1 (forward) or -1 (back).");
            var refusal = CanUseItem(state, index, direction);
            if (refusal != ItemRefusal.None) throw new InvalidOperationException($"Item {index} cannot be used: {refusal}.");

            var item = state.Items[index];
            var events = new List<BattleEvent>();
            state = state with { Items = state.Items.Where((_, i) => i != index).ToList(), ItemUsedTurn = state.Turn };
            events.Add(new ItemUsed(Actor.Player, item, index));

            switch (item.Kind)
            {
                case BattleItemKind.Heal:
                    var hurt = state.Player;
                    int hpAfter = Math.Min(hurt.MaxHp, hurt.Hp + Math.Max(1, hurt.MaxHp * item.Amount / 100));
                    state = state with { Player = hurt with { Hp = hpAfter } };
                    events.Add(new Healed(Actor.Player, hpAfter - hurt.Hp, hpAfter));
                    break;
                case BattleItemKind.Stamina:
                    state = GainStamina(state, Actor.Player, 0, item.Amount, events);
                    break;
                case BattleItemKind.Empower:
                    state = ApplyStatus(state, Actor.Player, Actor.Player, 0, 0, StatusKind.Empower, item.Amount, events);
                    break;
                case BattleItemKind.Daunt:
                    foreach (int i in state.Living)
                        state = ApplyStatus(state, Actor.Player, Actor.Enemy, i, i, StatusKind.Intimidate, item.Amount, events);
                    break;
                case BattleItemKind.Move:
                    state = MoveSelf(state, Actor.Player, 0, direction * item.Amount, events);
                    if (Combat.IsDefeated(state.Player.Hp)) state = CheckDefeat(state, Actor.Player, 0, events);
                    break;
                default:
                    throw new InvalidOperationException($"No battle effect for {item.Kind}.");
            }
            return new StepResult(state, events);
        }

        /// <summary>Whether the move leaves the cell: 呪縛, 鈍足, 鉤爪 and the ends of the line can each hold it.</summary>
        private static bool Walks(BattleState state, BattleItem item, int direction) =>
            MoveSelf(state, Actor.Player, 0, Math.Sign(direction) * item.Amount, new List<BattleEvent>()).Player.Cell != state.Player.Cell;
    }
}
