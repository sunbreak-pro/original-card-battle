// The session's half of 灰の夢 (CAMP_FACILITIES_DESIGN.md §7) and of the dark nights (dungeon_exploration_v4.md §3.6). It acts
// only in a run started with a lantern (RunStart.Lantern). What a visit holds beside the fire's rest, the stone and the
// swords, is the expedition's (Exploration.Bridge, Expedition.Dream.cs), which alone calls the changes here.
using System;
using DungeonCore;

namespace Exploration
{
    public sealed partial class RunStart
    {
        /// <summary>What the stone's 明るさ lets the lantern show. Set, nights are dark, and a night's rest and a boss lead to 灰の夢 (ExplorationState.Lantern). Needs <see cref="DayAndNight"/>.</summary>
        public Lantern Lantern { get; set; }
    }

    public sealed partial class ExplorationSession
    {
        /// <summary>Told as a visit to the dream begins.</summary>
        public Action Dreamt { get; set; }

        /// <summary>The player is in 灰の夢, and the map waits.</summary>
        public bool InDream => State.Dream != null;

        public bool HasDreams => State.Lantern != null;

        public bool CanLightLantern => IsIdle && ExplorationReducer.CanLight(State);

        public bool LightLantern()
        {
            if (!CanLightLantern) return false;
            State = ExplorationReducer.LightLantern(State);
            return true;
        }

        public bool RestInDream(int percent)
        {
            if (!ExplorationReducer.CanRestInDream(State)) return false;
            State = ExplorationReducer.RestInDream(State, percent);
            return true;
        }

        public bool PullSword(int limit)
        {
            if (!ExplorationReducer.CanPullSword(State, limit)) return false;
            State = ExplorationReducer.PullSword(State, limit);
            return true;
        }

        /// <summary>Wakes: by night where the player lay down, after a boss at the next layer's entry, unless a way down is to be chosen first.</summary>
        public bool Wake()
        {
            if (!(State.Dream is DreamVisit dream) || !dream.MayWake) return false;
            State = ExplorationReducer.Wake(State);
            if (dream.Cause == DreamCause.Boss && !NeedsRegion) Act(ScreenAction.Descend);
            return true;
        }

        /// <summary>What a mark of 灯の石板 lit on the way, or a 火種 put into it, changes of the run.</summary>
        public void Grow(int maxHp, int maxStamina, Lantern lantern) =>
            State = ExplorationReducer.Strengthen(State, maxHp, maxStamina).With(lantern: lantern with { Lit = State.Lantern.Lit, ReturnedDay = State.Lantern.ReturnedDay });

        private bool InSight(int nodeId)
        {
            if (!ExplorationReducer.IsDark(State)) return true;
            int sight = State.Lantern.Lit > 0 ? State.Lantern.Sight : 0;
            WildPlace here = State.Map.Wood.Place(State.CurrentNodeId), there = State.Map.Wood.Place(nodeId);
            return Math.Max(Math.Abs(here.CellX - there.CellX), Math.Abs(here.CellY - there.CellY)) <= sight;
        }
    }
}
