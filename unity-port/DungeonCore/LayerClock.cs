using System;

namespace DungeonCore
{
    /// <summary>What an enemy has over its own values: a share of its max HP in percent, and power on each of its attacks.</summary>
    public sealed record EnemyStrength(int HpPercent, int Attack)
    {
        public static readonly EnemyStrength Plain = new EnemyStrength(100, 0);
    }

    /// <summary>The moves of one day on a layer: by day, then by night. Neither: time does not pass there.</summary>
    public sealed record LayerHours(int Day, int Night)
    {
        private static readonly LayerHours Usual = new LayerHours(4, 3);

        /// <summary>The deep layers' own (2027-01-02 Koudai-san): no day on 5, a short one on 6, neither day nor night on 7.</summary>
        public static LayerHours Of(int layer) => layer switch
        {
            5 => new LayerHours(0, 6),
            6 => new LayerHours(2, 5),
            Lair.KingLayer => new LayerHours(0, 0),
            _ => Usual,
        };

        public int Whole => Day + Night;
    }

    /// <summary>
    /// The time spent on one layer (dungeon_exploration_v4.md §3.5, 2026-12-30 Koudai-san), counted in moves on its map:
    /// <see cref="LayerHours"/> says how many make a day and a night there. The night of the last of the <see cref="Days"/> days
    /// belongs to the boss, who comes to the player as it falls (2027-01-02); where no day comes before it, the whole of it is walked. Every layer starts a clock of its own. A run without one (ExplorationState.Clock null) goes by the calendar.
    /// Every number here is provisional.
    /// </summary>
    /// <param name="Days">How many days the layer lasts: <see cref="UsualDays"/>, or one more with a 火種 (CAMP_FACILITIES_DESIGN.md §7.2).</param>
    public sealed record LayerClock(int Moves, int Layer = 1, int Days = LayerClock.UsualDays)
    {
        public const int UsualDays = 3;

        private LayerHours Hours => LayerHours.Of(Layer);

        private int WholeDay => Hours.Whole;

        private int Limit => WholeDay * Days - (HasDaylight ? Hours.Night : 0);

        /// <summary>Time does not pass on this layer: no day, no night, no limit, and nothing grows.</summary>
        public bool IsStill => WholeDay == 0;

        /// <summary>Whether the sun ever rises on this layer.</summary>
        public bool HasDaylight => Hours.Day > 0;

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

        public static LayerClock Start(int layer, bool longerFirstDay, bool longerStay = false) =>
            new LayerClock(longerFirstDay ? -LongerFirstDay : 0, layer, longerStay ? UsualDays + 1 : UsualDays);

        /// <summary>The last night has fallen: the move that brings it leads to the boss, wherever it was meant to go.</summary>
        public bool IsOver => !IsStill && Moves >= Limit;

        private int Spent => Math.Max(0, Math.Min(Limit - 1, Moves));

        /// <summary>1 to <see cref="Days"/>.</summary>
        public int Day => IsStill ? 1 : Spent / WholeDay + 1;

        public bool IsNight => !IsStill && (IsOver || Spent % WholeDay >= Hours.Day);

        /// <summary>A rest taken now lasts until the next day. On the last one nobody sleeps: the boss is met without that rest.</summary>
        public bool CanSleep => IsNight && !IsLastDay;

        /// <summary>The day whose end brings the boss.</summary>
        public bool IsLastDay => Day == Days;

        /// <summary>Whether the normal fights met now are the layer's strong ones (<see cref="LayerEncounterTable.Strong"/>).</summary>
        public bool MeetsStrong => IsNight || Day >= UsualDays || IsStill;

        /// <summary>Moves until the day turns to night or the night to day; 0 once the time is up, and where it does not pass.</summary>
        public int Left => IsOver || IsStill ? 0 : (Day - 1) * WholeDay + (IsNight ? WholeDay : Hours.Day) - Moves;

        public LayerClock Tick() => IsOver || IsStill ? this : this with { Moves = Moves + 1 };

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
