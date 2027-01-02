using System;

namespace DungeonCore
{
    /// <summary>
    /// The lantern in a run whose nights are dark (dungeon_exploration_v4.md §3.6): what its 灯 shows of a night, which is
    /// never more than the day does, and how many moves the one burning now still lights. The items taken for a 火種 change the
    /// run through it too (CAMP_FACILITIES_DESIGN.md §7.2): the stamina a won encounter gives back, a day more before the
    /// boss comes, one way back a day to any place reached, last taken on <paramref name="ReturnedDay"/>, and the
    /// <paramref name="Treasures"/> on the map.
    /// </summary>
    public sealed record Lantern(int Sight = 0, bool DeadEnds = false, bool Steady = false, int Lasts = 1, bool Straight = false, bool BossWay = false, int Lit = 0,
        int WinStamina = StaminaRules.WinRecovery, bool LongerStay = false, bool Returns = false, int ReturnedDay = 0, bool Treasures = false);

    /// <summary>What brought the explorer to 灰の夢 in the middle of a run (CAMP_FACILITIES_DESIGN.md §7). A fall ends the run, so it is not one of them.</summary>
    public enum DreamCause
    {
        Night,
        Boss,
    }

    /// <summary>A visit to 灰の夢: one of the two, the fire's rest or the glowing swords, and then waking.</summary>
    public sealed record DreamVisit(DreamCause Cause, bool Rested = false, int Pulled = 0)
    {
        public bool MayWake => Rested || Pulled > 0;
    }

    public static partial class ExplorationReducer
    {
        /// <summary>It is a night whose signs the eye does not catch.</summary>
        public static bool IsDark(ExplorationState state) => state.Lantern != null && state.Clock is { IsNight: true };

        /// <summary>Whether the night is dark and no 灯 burns.</summary>
        public static bool IsUnlit(ExplorationState state) => IsDark(state) && state.Lantern!.Lit <= 0;

        /// <summary>Whether what one mark of 明るさ brings back is there: by day always, by night once the mark is lit and a 灯 burns.</summary>
        public static bool Shows(ExplorationState state, Func<Lantern, bool> mark) =>
            !IsDark(state) || state.Lantern!.Lit > 0 && mark(state.Lantern);

        public static bool CanLight(ExplorationState state) =>
            state.Phase == RunPhase.Exploring && state.Dream == null && IsUnlit(state);

        /// <summary>A 灯 burns until the next move, or as long as the stone makes it last.</summary>
        public static ExplorationState LightLantern(ExplorationState state)
        {
            if (!CanLight(state)) throw new ExplorationRuleException("a 灯 is lit by night, one at a time");
            return state.With(lantern: state.Lantern! with { Lit = state.Lantern.Lasts });
        }

        public static bool CanRestInDream(ExplorationState state) => state.Dream is { MayWake: false };

        /// <summary>HP the dream's fire gives back at this share of the maximum, before the maximum clamps it.</summary>
        public static int DreamHeal(ExplorationState state, int percent) =>
            Share(state.MaxHp, percent + (state.Dream?.Cause == DreamCause.Boss && state.Trial ? state.Loadout.InterludeBonus : 0));

        /// <summary>The fire's rest. By night it lasts until morning and lifts max stamina, as a 休息 does.</summary>
        public static ExplorationState RestInDream(ExplorationState state, int percent)
        {
            if (!CanRestInDream(state)) throw new ExplorationRuleException("the dream's one choice is made");
            bool night = state.Dream!.Cause == DreamCause.Night;
            var rested = state.With(
                hp: Math.Min(state.MaxHp, state.Hp + DreamHeal(state, percent)),
                tempMaxStaminaMod: night ? Clamp(state.TempMaxStaminaMod + RestMaxStaminaBonus) : state.TempMaxStaminaMod,
                clock: night ? state.Clock?.ToMorning() : state.Clock,
                dream: state.Dream with { Rested = true });
            return rested.With(stamina: rested.MaxStamina);
        }

        /// <summary>Whether another glowing sword may be pulled, of the <paramref name="limit"/> one visit allows in the rest's place.</summary>
        public static bool CanPullSword(ExplorationState state, int limit) => state.Dream is { Rested: false } dream && dream.Pulled < limit;

        public static ExplorationState PullSword(ExplorationState state, int limit)
        {
            if (!CanPullSword(state, limit)) throw new ExplorationRuleException("no sword can be pulled on this visit");
            return state.With(dream: state.Dream! with { Pulled = state.Dream.Pulled + 1 });
        }

        public static ExplorationState Wake(ExplorationState state)
        {
            if (state.Dream is not { MayWake: true }) throw new ExplorationRuleException("the dream's one choice is not made yet");
            return state.With(wakes: true);
        }
    }
}
