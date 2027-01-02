// The events that belong to one landmark each (encounters_and_rewards_v4.md §5.1): what stands on the map is what happens there.
// The screen asks about them (ExplorationSession.Landmarks.cs); the core only says where they are.
using System.Collections.Generic;

namespace DungeonCore
{
    public static class LandmarkEvents
    {
        private static readonly IReadOnlyDictionary<int, EventKind> ByMark = new Dictionary<int, EventKind>
        {
            [2] = EventKind.WolfStatue,
            [4] = EventKind.CarvedStone,
            [10] = EventKind.StuckSword,
            [12] = EventKind.LeftTent,
            [14] = EventKind.OwlStatue,
        };

        /// <summary>The same marks are other things on the deeper pictures (WildWords), so only this one has them.</summary>
        public const int Picture = 1;

        // §5.1's numbers, all provisional.
        public const int SwordStamina = 2, PrayerLight = 1, PrayerGuard = 6, CarvingUses = 5, CarvingChoices = 3, TentFightPercent = 40, OwlLight = 1;

        public static bool IsOne(EventKind kind) => kind >= EventKind.WolfStatue;

        /// <summary>The event of the landmark at a place, or null. 梟の石像 is only a statue by day.</summary>
        public static EventKind? At(WildPlace place, bool night) =>
            ByMark.TryGetValue(place.Mark, out EventKind kind) && (night || kind != EventKind.OwlStatue) ? kind : null;
    }
}
