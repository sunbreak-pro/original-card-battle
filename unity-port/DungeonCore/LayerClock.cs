using System;

namespace DungeonCore
{
    /// <summary>What an enemy has over its own values: a share of its max HP in percent, and power on each of its attacks.</summary>
    public sealed record EnemyStrength(int HpPercent, int Attack)
    {
        public static readonly EnemyStrength Plain = new EnemyStrength(100, 0);
    }

    /// <summary>
    /// The time spent on one layer (dungeon_exploration_v4.md §3.5, 2026-12-30 Koudai-san), counted in moves on its map:
    /// <see cref="DayMoves"/> by day, <see cref="NightMoves"/> by night. The night of the last of the <see cref="Days"/> days
    /// belongs to the boss, who comes to the player as it falls (2027-01-02). Every layer starts a clock of its own. A run without one (ExplorationState.Clock null) goes by the calendar.
    /// Every number here is provisional.
    /// </summary>
    /// <param name="Days">How many days the layer lasts: <see cref="UsualDays"/>, or one more with a 火種 (CAMP_FACILITIES_DESIGN.md §7.2).</param>
    public sealed record LayerClock(int Moves, int Days = LayerClock.UsualDays)
    {
        public const int DayMoves = 4, NightMoves = 3, UsualDays = 3;

        private const int WholeDay = DayMoves + NightMoves;

        private int Limit => WholeDay * Days - NightMoves;

        /// <summary>日読みの砂 holds the sun: the first day of each layer is this many moves longer.</summary>
        public const int LongerFirstDay = 2;

        /// <summary>A layer's first fight, the entry's, is lighter.</summary>
        private const int EntryHpPercent = 70;

        /// <summary>What each half day gone by adds to an enemy's max HP, and each whole day to its attacks.</summary>
        private const int HpPerHalfDay = 5, AttackPerDay = 1;

        /// <summary>The boss that comes when the time is up. Until then it stays as it is: time spent on the layer can pay against it.</summary>
        private static readonly EnemyStrength Raging = new EnemyStrength(150, 5);

        /// <summary>What each half day gone by adds to the weight of an event, in percent.</summary>
        private const int EventPerHalfDay = 20;

        /// <summary>What each whole day gone by adds to the share of the maximum a 泉 gives back.</summary>
        private const int SpringPerDay = 10;

        public static LayerClock Start(bool longerFirstDay, bool longerStay = false) =>
            new LayerClock(longerFirstDay ? -LongerFirstDay : 0, longerStay ? UsualDays + 1 : UsualDays);

        /// <summary>The last night has fallen: the move that brings it leads to the boss, wherever it was meant to go.</summary>
        public bool IsOver => Moves >= Limit;

        private int Spent => Math.Max(0, Math.Min(Limit - 1, Moves));

        /// <summary>1 to <see cref="Days"/>.</summary>
        public int Day => Spent / WholeDay + 1;

        public bool IsNight => IsOver || Spent % WholeDay >= DayMoves;

        /// <summary>The day whose end brings the boss.</summary>
        public bool IsLastDay => Day == Days;

        /// <summary>Whether the normal fights met now are the layer's strong ones (<see cref="LayerEncounterTable.Strong"/>).</summary>
        public bool MeetsStrong => IsNight || Day >= UsualDays;

        /// <summary>Moves until the day turns to night or the night to day; 0 once the time is up.</summary>
        public int Left => IsOver ? 0 : (Day - 1) * WholeDay + (IsNight ? WholeDay : DayMoves) - Moves;

        public LayerClock Tick() => IsOver ? this : this with { Moves = Moves + 1 };

        public LayerClock ToMorning() => this with { Moves = Day * WholeDay };

        private int HalfDays => (Day - 1) * 2 + (IsNight ? 1 : 0);

        /// <summary>
        /// What time has made of an enemy met now. It goes on top of the encounter table's own shares, once
        /// (encounters_and_rewards_v4.md §2.2: those are the values of the first day).
        /// </summary>
        public EnemyStrength StrengthOf(NodeKind kind, bool atEntry)
        {
            if (kind == NodeKind.Boss) return IsOver ? Raging : EnemyStrength.Plain;
            if (atEntry) return new EnemyStrength(EntryHpPercent, 0);
            return new EnemyStrength(100 + HpPerHalfDay * HalfDays, AttackPerDay * (Day - 1));
        }

        /// <summary>The weight of an event against the first day's, in percent.</summary>
        public int EventPercent => 100 + EventPerHalfDay * HalfDays;

        /// <summary>What a 泉 found now gives back on top of the layer's share, in percent of the maximum.</summary>
        public int SpringBonus => SpringPerDay * (Day - 1);

        /// <summary>A 重い宝箱 holds one consumable more for each day gone by.</summary>
        public ChestContents Richer(ChestContents contents) => contents with { Consumables = contents.Consumables + Day - 1 };
    }
}
