using System;

namespace DungeonCore
{
    /// <summary>What a 石の祭壇 gives for an offer.</summary>
    public enum ShrineTaste
    {
        /// <summary>A card for a consumable that is used in battle, a page for one of the road.</summary>
        Plain,

        /// <summary>The other way round.</summary>
        Turned,

        /// <summary>Two consumables for any one.</summary>
        Trades,
    }

    /// <summary>
    /// How an event differs from the plain one of encounters_and_rewards_v4.md §5. After a fall the events stand where they
    /// stood and are of the same kind, but not the same in detail (2026-12-31 Koudai-san). A chest and a meal that give more take more, and
    /// the other way round. The numbers are a first proposal, not measured in play.
    /// </summary>
    public sealed record EventForm(int Turn, int SpringPercent, int SpringStamina, int ChestCost, int ChestExtra, int MealGain, int MealHpPercent, int MealStamina, ShrineTaste Shrine)
    {
        private static readonly EventForm[] Forms =
        {
            new EventForm(0, 0, 0, LayerEvents.ChestStaminaCost, 0, LayerEvents.MealStaminaGain, LayerEvents.MealHpPercent, 0, ShrineTaste.Plain),
            new EventForm(1, 10, 0, 1, -1, 0, 5, 3, ShrineTaste.Turned),
            new EventForm(2, -10, 3, 3, 1, 2, 20, 0, ShrineTaste.Trades),
        };

        public static EventForm Plain => Forms[0];

        /// <summary>
        /// The form of the event at a place. It goes round with the falls (<see cref="Wood.Shifts"/>), one way or the other by the
        /// landmark, so no event is the same twice running, and a wood nobody fell in holds the plain ones.
        /// </summary>
        public static EventForm At(LayerMap map, int nodeId)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            return map.Wood == null ? Plain : Forms[map.Wood.Shifts * (1 + map.Wood.Place(nodeId).Mark % 2) % Forms.Length];
        }

        /// <summary>What a chest of this form holds: the card stays, the rest is gone from a light one.</summary>
        public ChestContents Chest(ChestContents plain) =>
            ChestExtra < 0 ? plain with { Consumables = 0, Pages = 0 } : plain with { Consumables = plain.Consumables + ChestExtra };

        public ChestContents Gift(ReliefItem offered)
        {
            if (offered == null) throw new ArgumentNullException(nameof(offered));
            bool card = LayerEvents.IsForBattle(offered) == (Shrine == ShrineTaste.Plain);
            return Shrine == ShrineTaste.Trades ? new ChestContents(0, 2, 0) : card ? new ChestContents(1, 0, 0) : new ChestContents(0, 0, 1);
        }
    }
}
