using System;

namespace BattleCore
{
    /// <summary>What a consumable does inside a battle (battle_core_v4 §9.2). Names and art live in DungeonContent.</summary>
    public enum BattleItemKind
    {
        /// <summary>Acts on the map only (濃い干し肉, 早駆けの丸薬, 標の石).</summary>
        None,

        /// <summary>HP back by Amount percent of the maximum (薬草).</summary>
        Heal,

        /// <summary>Stamina +Amount, never past the maximum (忘れ水).</summary>
        Stamina,

        /// <summary>強化 Amount on the player.</summary>
        Empower,

        /// <summary>威圧 Amount on every standing enemy, whatever the gap.</summary>
        Daunt,

        /// <summary>A move of Amount cells, forward or back as the player says.</summary>
        Move,
    }

    /// <summary>One consumable brought into a battle: the catalogue's id and the effect as an amount.</summary>
    public sealed record BattleItem
    {
        public BattleItem(string id, BattleItemKind kind, int amount)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("an item needs an id", nameof(id));
            if (amount < 1 && kind != BattleItemKind.None) throw new ArgumentOutOfRangeException(nameof(amount), amount, "an item does at least 1");
            Id = id;
            Kind = kind;
            Amount = amount;
        }

        public string Id { get; }

        public BattleItemKind Kind { get; }

        public int Amount { get; }

        /// <summary>UI text the battle screen shows; whoever hands the item in writes it (Exploration.Bridge.BattleItems). Empty in a battle set up by hand.</summary>
        public string Name { get; init; } = "";

        public string Line { get; init; } = "";
    }

    /// <summary>Why a consumable cannot be used now. See <see cref="TurnLoop.CanUseItem"/>.</summary>
    public enum ItemRefusal
    {
        None,
        BattleOver,
        NotPlayerTurn,
        NoSuchItem,

        /// <summary>The item acts on the map only; it fills its slot and is shown, nothing more.</summary>
        NotInBattle,

        /// <summary>It would change nothing (full HP, full stamina, a cell that cannot be left), so it is kept.</summary>
        NoEffect,
    }
}
