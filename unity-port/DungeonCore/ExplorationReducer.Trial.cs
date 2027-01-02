// Trial extension of the exploration reducer (port of the browser trial's src/core/dungeon/ExplorationReducer.js;
// docs/EXTENSIONS.md 「探索の持ち物とイベント」 and 「探索の結果と再開」). Everything here acts only on a state whose
// Trial flag is on (ExplorationReducer.Enter(..., trial: true)); with it off the reducer is the C# as it was. The one exception is
// ApplyEvent (#718): the exploration screen resolves events without the trial's other rules (RunStart.ResolvesEvents).
using System;
using System.Linq;

namespace DungeonCore
{
    public static partial class ExplorationReducer
    {
        /// <summary>
        /// Trial extension: 標の石 — 「同じ層の未踏ノードへ 1 度だけ跳ぶ」, and 「跳んだ先のノードは新しいノードなので、
        /// 普通に 1 日進みます」 (tools_and_consumables_v4.md §3; 早駆けの丸薬 taken first makes it free). The item in
        /// <paramref name="index"/> is spent and <paramref name="nodeId"/> is resolved exactly as a step into it would be
        /// (a rest takes <paramref name="choice"/>).
        /// </summary>
        // js: core/dungeon/ExplorationReducer.js:132
        public static ExplorationState Teleport(ExplorationState state, int index, int nodeId, RestChoice choice = RestChoice.Rest)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (!state.Trial) throw new ExplorationRuleException("標の石 acts in trial mode only");
            var carried = state.Loadout.Consumables;
            if (index < 0 || index >= carried.Count || carried[index].Kind != ReliefKind.Teleport)
                throw new ExplorationRuleException("no 標の石 in that slot");
            if (!CanTeleport(state, nodeId))
                throw new ExplorationRuleException($"no jump to node {nodeId}");
            var loadout = state.Loadout.Spend(index, out _);
            state = state.With(loadout: loadout);
            if (BossComes(state, nodeId)) nodeId = state.Map.BossId;
            return Resolve(AfterMove(state, nodeId), nodeId, choice);
        }

        /// <summary>
        /// Trial extension: whether 標の石 can land on this node — the layer is being explored, the calendar has a
        /// day left, and the node is an unresolved node of this layer (any of them, the boss included: §3 names no
        /// exception — 試作で決めたこと).
        /// </summary>
        // js: core/dungeon/ExplorationReducer.js:149
        public static bool CanTeleport(ExplorationState state, int nodeId)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return state.Trial
                && state.Phase == RunPhase.Exploring
                && state.Dream == null
                && !state.Calendar.IsExpired
                && state.Map.Nodes.Any(n => n.Id == nodeId)
                && !state.HasResolved(nodeId);
        }

        /// <summary>
        /// Trial extension: <see cref="ApplyEvent"/>, on a trial state only. A state outside trial is refused.
        /// </summary>
        // js: core/dungeon/ExplorationReducer.js:169
        public static ExplorationState ResolveEvent(ExplorationState state, EventKind kind, bool accept)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (!state.Trial) throw new ExplorationRuleException("events resolve in trial mode only");
            return ApplyEvent(state, kind, accept);
        }

        /// <summary>
        /// An イベント node's effect on the run (encounters_and_rewards_v4.md §5). The node's day
        /// was paid by the step; this applies what the event does once the player has answered
        /// (泉 always 「受ける」):
        /// 泉: HP back by the layer's share of the maximum.
        /// 重い宝箱 受ける: max stamina −2 as a temporary change (down to −4); current stamina follows the lower
        /// maximum. What it holds is the bridge's (cards, consumables, pages).
        /// 特殊な食事 受ける: max stamina +1 as a temporary change; HP −10% of the maximum, never below 1
        /// (試作で決めたこと: §5 does not say a meal may kill).
        /// 受けない: nothing.
        /// These are the plain forms; after a fall the place may hold another (<see cref="EventForm"/>).
        /// <paramref name="offerSlot"/> (0 or more, on an accepted event with a choice) hands over the consumable in
        /// that slot in place of the event's cost; a 石の祭壇 always asks for one (tools_and_consumables_v4.md §3.2).
        /// </summary>
        public static ExplorationState ApplyEvent(ExplorationState state, EventKind kind, bool accept, int offerSlot = -1)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (state.IsOver) throw new ExplorationRuleException("the run is over");
            if (!accept) return state;
            bool offered = offerSlot >= 0;
            if (kind == EventKind.Shrine && !offered) throw new ExplorationRuleException("a shrine takes an offer or nothing");
            if (offered)
            {
                if (!LayerEvents.HasChoice(kind)) throw new ExplorationRuleException($"{kind} asks for nothing an offer could stand in for");
                state = state.With(loadout: state.Loadout.Spend(offerSlot, out _));
            }
            if (LandmarkEvents.IsOne(kind)) throw new ArgumentException($"{kind} is the session's to resolve", nameof(kind));
            EventForm form = EventForm.At(state.Map, state.CurrentNodeId);
            switch (kind)
            {
                case EventKind.Spring:
                    return state.With(hp: Math.Min(state.MaxHp, state.Hp + SpringHeal(state)), stamina: Math.Min(state.MaxStamina, state.Stamina + form.SpringStamina));
                case EventKind.HeavyChest:
                {
                    if (offered) return state;
                    int temp = Clamp(state.TempMaxStaminaMod - form.ChestCost);
                    int max = StaminaRules.MaxStamina(temp, state.BaseMaxStamina);
                    return state.With(tempMaxStaminaMod: temp, stamina: Math.Min(state.Stamina, max));
                }
                case EventKind.StrangeMeal:
                {
                    int temp = Clamp(state.TempMaxStaminaMod + form.MealGain);
                    int hp = offered ? state.Hp : Math.Max(1, state.Hp - MealCost(state));
                    int max = StaminaRules.MaxStamina(temp, state.BaseMaxStamina);
                    return state.With(tempMaxStaminaMod: temp, hp: Math.Min(state.Hp, hp), stamina: Math.Max(state.Stamina, Math.Min(max, state.Stamina + form.MealStamina)));
                }
                case EventKind.Shrine:
                    return state;
                default:
                    throw new ArgumentException($"no such event {kind}", nameof(kind));
            }
        }

        /// <summary>The stamina and the time a landmark's event takes (<see cref="LandmarkEvents"/>).</summary>
        public static ExplorationState Spend(ExplorationState state, int stamina, int moves)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (state.IsOver || stamina > state.Stamina) throw new ExplorationRuleException("the run is over, or too tired");
            LayerClock? clock = state.Clock;
            for (int i = 0; i < moves; i++) clock = clock?.Tick();
            return state.With(stamina: state.Stamina - stamina, clock: clock);
        }

        /// <summary>An enemy comes to a place whose event was being looked at: it holds a 戦闘 now.</summary>
        public static ExplorationState Ambush(ExplorationState state, int nodeId)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return state.With(map: state.Map.TurnToFight(nodeId));
        }

        public static bool CanPray(ExplorationState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return !state.IsOver && state.Profile.Layer == LayerEvents.PrayerLayer && state.PrayedLayer != state.Profile.Layer;
        }

        /// <summary>The broken prayer at layer 2's 石の祭壇, said to its end: HP now, never the last one, for a weaker boss (encounters_and_rewards_v4.md §5).</summary>
        public static ExplorationState Pray(ExplorationState state)
        {
            if (!CanPray(state)) throw new ExplorationRuleException("no prayer to say here");
            return state.With(hp: Math.Max(1, state.Hp - Share(state.MaxHp, LayerEvents.PrayerHpPercent)), prayedLayer: state.Profile.Layer);
        }

        /// <summary>
        /// Trial extension: HP 階層間の休憩 gives back on this state, before the maximum clamps it — 30%, or 45% with
        /// 灯芯の欠片 in trial mode (InterludePercent). Interlude adds exactly this, up to the maximum.
        /// </summary>
        // js: core/dungeon/ExplorationReducer.js:196
        public static int InterludeHealOf(ExplorationState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return state.Trial ? Share(state.MaxHp, InterludePercent(state)) : InterludeHeal(state.MaxHp);
        }

        /// <summary>Trial extension: HP a 泉 on this state's layer gives back, before the maximum clamps it.</summary>
        // js: core/dungeon/ExplorationReducer.js:202
        public static int SpringHeal(ExplorationState state, int? nodeId = null) =>
            Share(state.MaxHp, SpringPercent(state, nodeId));

        /// <summary>The share of the HP maximum a 泉 found now gives back: the layer's, more as days pass (LayerClock), and by the form of the one at the place, the player's own when none is named.</summary>
        public static int SpringPercent(ExplorationState state, int? nodeId = null) =>
            LayerEvents.SpringPercent(state.Profile.Layer) + (state.Clock?.SpringBonus ?? 0) + EventForm.At(state.Map, nodeId ?? state.CurrentNodeId).SpringPercent;

        /// <summary>What a 重い宝箱 opened now holds.</summary>
        public static ChestContents ChestContents(ExplorationState state, int? nodeId = null)
        {
            ChestContents held = EventForm.At(state.Map, nodeId ?? state.CurrentNodeId).Chest(LayerEvents.ChestContents(state.Profile.Layer));
            return state.Clock?.Richer(held) ?? held;
        }

        /// <summary>Trial extension: HP a 特殊な食事 takes, before the floor of 1.</summary>
        // js: core/dungeon/ExplorationReducer.js:205
        public static int MealCost(ExplorationState state, int? nodeId = null) => Share(state.MaxHp, EventForm.At(state.Map, nodeId ?? state.CurrentNodeId).MealHpPercent);

        /// <summary>
        /// Trial extension: the share of the HP maximum 階層間の休憩 gives back on this state — 30%, and 45% with
        /// 灯芯の欠片 in trial mode (tools_and_consumables_v4.md §2; copies stack — 試作で決めたこと).
        /// </summary>
        // js: core/dungeon/ExplorationReducer.js:221
        public static int InterludePercent(ExplorationState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return InterludeHpPercent + (state.Trial ? state.Loadout.InterludeBonus : 0);
        }
    }
}
