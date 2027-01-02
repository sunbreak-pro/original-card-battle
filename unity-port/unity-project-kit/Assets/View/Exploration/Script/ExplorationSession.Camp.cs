// The session's half of 旅の拠点 (CAMP_FACILITIES_DESIGN.md §7.9): the place a layer is prepared for at, open until the entry's
// battle is pressed. Like 灰の夢 it is there only in a run with a lantern. What of the explorer's record it changes is the
// expedition's (Exploration.Bridge, Expedition.Camp.cs), which alone calls the changes here.
using System.Collections.Generic;
using System.Linq;
using DungeonCore;

namespace Exploration
{
    public sealed partial class ExplorationSession
    {
        public bool AtCamp => HasDreams && !InDream && AwaitsEntryBattle;

        /// <summary>最初の拠点, before the wood; the camps of the layers under it are 石段の踊り場.</summary>
        public bool IsFirstCamp => State.Profile.Layer == 1;

        /// <summary>The scene seen into from 最初の拠点's 見張り台, or −1.</summary>
        public int Overlooked { get; private set; } = None;

        /// <summary>The boss's place was seen from the 踊り場: the map shows it, by night too.</summary>
        public bool SawBossWay { get; private set; }

        /// <summary>The scenes one of which can be seen into: those the map shows and nobody has entered.</summary>
        public IReadOnlyList<int> ScenesInSight => !AtCamp || !IsFirstCamp || Overlooked != None || !State.Map.IsWild ? new int[0]
            : State.Map.Nodes.Select(n => n.Id).Where(id => IsScene(id) && FoundOut(id) == null).ToList();

        /// <summary>
        /// The event known to wait in a place nobody has entered on this walk: what was seen from the 見張り台, and with
        /// 古い地図 every chest and altar whose place is settled before it is entered (WildRules.HiddenEvent). Null elsewhere.
        /// </summary>
        public EventKind? FoundOut(int nodeId)
        {
            if (!State.Map.IsWild || State.Map.Node(nodeId).Kind != NodeKind.Unknown) return null;
            WildPlace place = State.Map.Wood.Place(nodeId);
            if (nodeId == Overlooked) return place.Scene;
            return State.Lantern is { Treasures: true } && WildRules.HiddenEvent(place, State.Map.Record) is EventKind hidden && hidden is EventKind.HeavyChest or EventKind.Shrine ? hidden : (EventKind?)null;
        }

        /// <summary>Sees what is hidden in a scene. It is what an entry will find there: a scene's event is its own (WildRules.HiddenEvent).</summary>
        public bool Overlook(int nodeId)
        {
            if (!ScenesInSight.Contains(nodeId)) return false;
            Overlooked = nodeId;
            return true;
        }

        public bool CanSeeBossWay => AtCamp && !IsFirstCamp && !IsSeen(State.Map.BossId) && State.Map.IsWild;

        public bool SeeBossWay()
        {
            if (!CanSeeBossWay) return false;
            SawBossWay = true;
            return true;
        }

        /// <summary>An item taken for a 火種 works from here on.</summary>
        public bool Equip(Lantern lantern)
        {
            if (!AtCamp) return false;
            Grow(0, 0, lantern);
            State = State.With(clock: FreshClock(State.Loadout));
            return true;
        }

        /// <summary>The layer's time has not begun to run at a camp, so it can start anew with what the items carried spare of it.</summary>
        private LayerClock FreshClock(RunLoadout loadout) =>
            State.Clock == null ? null : LayerClock.Start(State.Profile.Layer, loadout.EntryDayFree, State.Lantern is { LongerStay: true });

        /// <summary>Sets out with another loadout.</summary>
        public bool Repack(RunLoadout loadout)
        {
            if (!AtCamp || !IsFirstCamp) return false;
            State = State.With(loadout: loadout, clock: FreshClock(loadout));
            return true;
        }
    }
}
