// The short recorded sound an event opens with: Resources/Trial/Sound/<name>.
using DungeonCore;

namespace Trial.Bridge
{
    public static class EventSounds
    {
        public static string Of(EventKind? kind) => kind switch
        {
            EventKind.Spring => "sfx_ev_water",
            EventKind.HeavyChest => "sfx_ev_chest",
            EventKind.StrangeMeal => "sfx_ev_meal",
            EventKind.Shrine or EventKind.OwlStatue => "sfx_ev_shrine",
            _ => null,
        };
    }
}
