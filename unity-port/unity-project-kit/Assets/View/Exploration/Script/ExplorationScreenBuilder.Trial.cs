// Trial extension of the screen builder (port of the browser trial's src/bridge/explorationScript/
// ExplorationScreenBuilder.js; docs/EXTENSIONS.md 「探索の持ち物とイベント」 and 「探索の結果と再開」). Build calls these
// only when the session's trial rules are on (or they answer the C#'s way when they are off), so with RunStart.Trial
// off every frame is the C#'s. ExplorationScreenBuilder.cs carries the hooks, each marked 「Trial extension」.
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DungeonContent;
using DungeonCore;

namespace Exploration
{
    public static partial class ExplorationScreenBuilder
    {
        /// <summary>
        /// What this layer's 情報収集 did, once it is done — the enemy it raised to 開示度 2 (「済ませた。瘴甲の竜兵が開示度 2
        /// になった」, 写しの帳's pick marked), or that every enemy behind the map was at 2 already. Null outside trial,
        /// before the survey, and while 写しの帳's choice waits. The node's detail, the journal's 情報収集 row and the
        /// map's notice on arrival all print this one line.
        /// </summary>
        // js: bridge/explorationScript/ExplorationScreenBuilder.js:604
        public static string SurveyLine(ExplorationSession session)
        {
            if (!session.Trial || !session.Surveyed || session.Keeper == null) return null;
            if (session.SurveyTarget != null)
            {
                string name = session.Keeper.EnemyName(session.SurveyTarget);
                return session.SurveyPicked ? ExplorationText.SurveyChosen(name) : ExplorationText.SurveyDone(name);
            }
            if (session.SurveyChoices != null && session.SurveyChoices.Count > 0) return null;
            // the layer was asked (the intel names targets) and had none left below 2; an intel that names none says nothing
            return session.Intel is ISurveyIntel ? ExplorationText.SurveyNothing : null;
        }

        /// <summary>
        /// The 階層間の休憩 card on its own, or null outside the interlude. Build's Card puts a confirmation (この生を終える,
        /// a descent that runs the calendar out) in its place; the scene draws the rest under that confirmation from this
        /// (docs/EXTENSIONS.md X-8: the interlude's own card stays under its confirmation, also after a reload).
        /// </summary>
        // js: bridge/explorationScript/ExplorationScreenBuilder.js:760
        public static ScreenCard InterludeCard(ExplorationSession session) =>
            session.State.Phase == RunPhase.Interlude && !session.InDream ? InterludeCardOf(session) : null;

        /// <summary>
        /// 「HP 30 → 40」 and the like for every value that differs between two states — the next step made free (早駆けの
        /// 丸薬), max stamina, stamina and HP, the values the screen shows. It is also the one definition of 「changes something now」:
        /// ExplorationSession.CanUseSlot offers a consumable only when this is not empty, so a slot is lit exactly when it
        /// has a forecast (a hidden temporary change the floor of 3 swallows counts as nothing).
        /// </summary>
        // js: bridge/explorationScript/ExplorationScreenBuilder.js:373
        public static IReadOnlyList<string> ChangeLines(ExplorationState before, ExplorationState after)
        {
            var lines = new List<string>();
            if (after.NextStepFree && !before.NextStepFree) lines.Add(after.Clock != null ? ClockText.HasteEffect : ExplorationText.HasteEffect);
            if (after.SureSteps > before.SureSteps) lines.Add(ExplorationText.MarkerEffect(after.SureSteps));
            if (after.MaxStamina != before.MaxStamina) lines.Add(ExplorationText.MaxStaminaChange(before.MaxStamina, after.MaxStamina));
            if (after.Stamina != before.Stamina) lines.Add(ExplorationText.StaminaChange(before.Stamina, after.Stamina));
            if (after.Hp != before.Hp) lines.Add(ExplorationText.HpChange(before.Hp, after.Hp));
            if (after.Map.Record?.Shut.Count < before.Map.Record?.Shut.Count) lines.Add(ExplorationText.LogBurns);
            return lines;
        }

        private static bool FindsTechniques(ExplorationSession session) => session.Keeper?.FightsWithCommands ?? false;

        /// <summary>
        /// What an event node holds, once it is next door or walked (encounters_and_rewards_v4.md §5: 「中身は隣接した
        /// ときに見えます」). A far node never gets here.
        /// </summary>
        // js: bridge/explorationScript/ExplorationScreenBuilder.js:187
        private static IReadOnlyList<string> TrialEventLines(ExplorationSession session, MapNode node)
        {
            var state = session.State;
            var kind = session.EventAt(node.Id);
            if (kind == null) return new[] { ExplorationText.EventHidden };
            int layer = state.Profile.Layer;
            var done = session.Events.FirstOrDefault(e => e.Layer == layer && e.NodeId == node.Id);
            var lines = new List<string>();
            EventForm form = EventForm.At(state.Map, node.Id);
            if (form.Turn > 0 && !LandmarkEvents.IsOne(kind.Value)) lines.Add(ExplorationText.FormLine(kind.Value, form.Turn));
            switch (kind.Value)
            {
                case EventKind.Spring:
                    lines.Add(ExplorationText.SpringLine(ExplorationReducer.SpringHeal(state, node.Id), ExplorationReducer.SpringPercent(state, node.Id),
                        done == null ? System.Math.Max(0, state.MaxHp - state.Hp) : (int?)null, form.SpringStamina));
                    break;
                case EventKind.HeavyChest:
                    lines.Add(ExplorationText.ChestLine(form.ChestCost));
                    lines.Add(ExplorationText.ChestContents(ExplorationReducer.ChestContents(state, node.Id), FindsTechniques(session)));
                    break;
                case EventKind.StrangeMeal:
                    lines.Add(ExplorationText.MealLine(form.MealGain, ExplorationReducer.MealCost(state, node.Id), form.MealHpPercent, form.MealStamina));
                    break;
                case EventKind.Shrine:
                    lines.AddRange(ExplorationText.ShrineLines(form.Shrine, FindsTechniques(session)));
                    if (done == null && state.Loadout.Consumables.Count == 0) lines.Add(ExplorationText.ShrineNothing);
                    break;
            }
            if (done != null) lines.Add(ExplorationText.EventDone(done.Accepted, done.Summary));
            else if (LayerEvents.HasChoice(kind.Value)) lines.Add(state.Clock != null ? ClockText.EventChoiceNote : ExplorationText.EventChoiceNote);
            return lines;
        }

        /// <summary>
        /// The event a step onto this node resolves on arrival without asking — a 泉 — so the forecast can count it
        /// (dungeon_exploration_v4.md §6.4: 「変わるときだけ…HP 30 → 38 を足します」). Null when the session resolves no event.
        /// </summary>
        // js: bridge/explorationScript/ExplorationScreenBuilder.js:216
        private static EventKind? ArrivalEvent(ExplorationSession session, MapNode node)
        {
            if (!session.ResolvesEvents || session.EventsAsk || node.Kind != NodeKind.Event || session.State.HasResolved(node.Id)) return null;
            var kind = session.EventAt(node.Id);
            return kind == EventKind.Spring ? kind : null;
        }

        /// <summary>
        /// 標の石's ways onto a node it can land on, each with its forecast. A far node's contents stay hidden
        /// (encounters_and_rewards_v4.md §5; dungeon_exploration_v4.md §6.3), so the jump's forecast counts its event only
        /// once the node is next door or walked — a far 泉 forecasts as a bare step, like a far 重い宝箱.
        /// </summary>
        // js: bridge/explorationScript/ExplorationScreenBuilder.js:228
        private static IReadOnlyList<StepOption> JumpOptions(ExplorationSession session, MapNode node, int slot, NodeStanding standing)
        {
            var state = session.State;
            if (!session.CanLand(node.Id)) return new StepOption[0];
            var arrival = standing == NodeStanding.Far ? null : ArrivalEvent(session, node);
            StepForecast ForecastOf(RestChoice choice) => Forecast(state, node.Id, choice, slot, arrival);
            if (node.Kind == NodeKind.Rest)
            {
                var rest = new StepOption(ExplorationText.JumpRestLabel, RestChoice.Rest, ForecastOf(RestChoice.Rest), true);
                if (!session.RestTeaches) return new[] { rest };
                return new[]
                {
                    rest,
                    new StepOption(session.TechniquesToLearn == null ? ExplorationText.JumpTrainLabel : ExplorationText.JumpLearnLabel, RestChoice.Train, ForecastOf(RestChoice.Train), true),
                };
            }
            return new[] { new StepOption(ExplorationText.JumpLabel, RestChoice.Rest, ForecastOf(RestChoice.Rest), true) };
        }

        /// <summary>
        /// Every slot says whether it can be used now, what using it would change (tried on the state, the way a step's
        /// forecast is), or why it cannot.
        /// </summary>
        // js: bridge/explorationScript/ExplorationScreenBuilder.js:338
        private static IReadOnlyList<SlotPanel> TrialSlots(ExplorationSession session)
        {
            var state = session.State;
            var carried = state.Loadout.Consumables;
            var slots = new List<SlotPanel>();
            for (int i = 0; i < RunLoadout.ConsumableSlots; i++)
            {
                if (i >= carried.Count)
                {
                    slots.Add(new SlotPanel(i, ExplorationText.EmptySlot, "", false));
                    continue;
                }
                var item = carried[i];
                bool canUse = session.CanUseSlot(i);
                IReadOnlyList<string> forecast = null;
                string reason = "";
                if (item.Kind == ReliefKind.Teleport)
                {
                    if (!canUse && session.CanUseConsumables) reason = ExplorationText.NoJumpNow;
                }
                else if (item.Kind == ReliefKind.Battle && !ExplorationReducer.CanUseConsumable(state, i))
                {
                    reason = ExplorationText.InBattleOnly;
                }
                else if (item.Kind == ReliefKind.Marker && !state.Map.IsWild)
                {
                    reason = ExplorationText.MarkerElsewhere;
                }
                else if (session.CanUseConsumables)
                {
                    var after = ExplorationReducer.UseConsumable(state, i);
                    forecast = ChangeLines(state, after);
                    if (forecast.Count == 0)
                    {
                        forecast = null;
                        reason = ExplorationText.NoEffectNow;
                    }
                }
                slots.Add(new SlotPanel(i, ExplorationText.ItemName(item.Id), ExplorationText.PlayerNote(item.Id), canUse, forecast, reason,
                    session.AimingSlot == i, item.Id));
            }
            return slots;
        }

        /// <summary>Every carried tool with what it does (tools_and_consumables_v4.md §2). Empty outside trial.</summary>
        // js: bridge/explorationScript/ExplorationScreenBuilder.js:383
        private static IReadOnlyList<ToolCard> ToolCards(ExplorationSession session)
        {
            if (!session.Trial) return new ToolCard[0];
            var state = session.State;
            return state.Loadout.Tools.Select(t =>
            {
                var def = ItemCatalogue.All.FirstOrDefault(d => d.Id == t.Id);
                bool battle = t.Kind == ReliefKind.Battle;
                string effect = battle && def != null ? def.EffectLine : ExplorationText.ToolEffect(t.Kind, t.Amount, state.Clock != null);
                return new ToolCard(t.Id, def != null ? def.Name : t.Id, ExplorationText.PlayerNote(t.Id),
                    battle ? ExplorationText.SideBattle : ExplorationText.SideExploration, effect);
            }).ToList();
        }

        /// <summary>The names of the carried tools of one kind, joined (「灯芯の欠片・灯芯の欠片」 → one name).</summary>
        // js: bridge/explorationScript/ExplorationScreenBuilder.js:396
        private static string ToolNames(RunLoadout loadout, ReliefKind kind)
        {
            var names = new List<string>();
            foreach (var t in loadout.Tools)
            {
                if (t.Kind != kind) continue;
                string name = ExplorationText.ItemName(t.Id);
                if (!names.Contains(name)) names.Add(name);
            }
            return string.Join("・", names);
        }

        /// <summary>
        /// The interlude's share with 灯芯の欠片 named. <paramref name="capped"/> (trial): the HP printed beside it is less
        /// than the share because the maximum stopped it, so the share says 「上限まで」. Outside trial the C#'s
        /// 「（最大の 30%）」.
        /// </summary>
        // js: bridge/explorationScript/ExplorationScreenBuilder.js:411
        private static string InterludeShare(ExplorationState state, bool capped = false)
        {
            int percent = ExplorationReducer.InterludePercent(state);
            int bonus = percent - ExplorationReducer.InterludeHpPercent;
            return state.Trial
                ? ExplorationText.InterludeShare(percent, ToolNames(state.Loadout, ReliefKind.Interlude), bonus, capped)
                : $"（最大の {ExplorationReducer.InterludeHpPercent}%）";
        }

        /// <summary>The event card of a life that fights with techniques: the scene, and the deeds to choose from (encounters_and_rewards_v4.md §5).</summary>
        private static ScreenCard DeedCard(ExplorationSession session)
        {
            ExplorationState state = session.State;
            EventKind kind = session.PendingEvent.Kind;
            if (LandmarkEvents.IsOne(kind)) return LandmarkCard(session, kind);
            MapNode node = state.Map.Node(session.PendingEvent.NodeId);
            EventForm form = EventForm.At(state.Map, node.Id);
            string name = ExplorationText.EventName(kind);
            var lines = new List<string> { ExplorationText.EventScene(kind, state.Map.IsWild ? PlaceName(state, node.Id) : name, state.Profile.Layer) };
            if (form.Turn > 0) lines.Add(ExplorationText.FormLine(kind, form.Turn));
            if (kind == EventKind.HeavyChest) lines.Add(ExplorationText.ChestContents(ExplorationReducer.ChestContents(state, node.Id), true, session.ChestHasScroll));
            if (kind == EventKind.Shrine && state.Loadout.Consumables.Count == 0) lines.Add(ExplorationText.ShrineNothing);

            string Note(ExplorationState after, params string[] more)
            {
                var all = ChangeLines(state, after).Concat(more.Where(m => m != null)).ToList();
                return all.Count > 0 ? string.Join("　", all) : ExplorationText.NothingChanges;
            }

            var deeds = new List<CardButton>();
            if (kind != EventKind.Shrine)
                deeds.Add(new CardButton(ExplorationText.Deed(kind), ScreenAction.AcceptEvent, null,
                    Note(ExplorationReducer.ApplyEvent(state, kind, true), kind == EventKind.HeavyChest ? ExplorationText.ChestLoud : null)));
            if (kind == EventKind.Spring && session.CanGlimpse) deeds.Add(new CardButton(ExplorationText.LookLabel, ScreenAction.LookIntoWater, null, ExplorationText.LookNote));
            var carried = state.Loadout.Consumables;
            for (int i = 0; kind != EventKind.Spring && i < carried.Count; i++)
            {
                if (carried.Take(i).Any(c => c.Id == carried[i].Id)) continue; // two of one kind are one choice
                string gain = kind == EventKind.Shrine ? ExplorationText.ShrineNote(form.Gift(carried[i]), true)
                    : kind == EventKind.HeavyChest ? ExplorationText.ChestQuiet : ExplorationText.OfferNote(kind);
                deeds.Add(new CardButton(ExplorationText.DeedWith(kind, ExplorationText.ItemName(carried[i].Id)), ScreenAction.OfferItem,
                    i.ToString(CultureInfo.InvariantCulture), Note(ExplorationReducer.ApplyEvent(state, kind, true, i), gain)));
            }
            if (kind == EventKind.Shrine && session.CanOfferLight)
                deeds.Add(new CardButton(ExplorationText.LightLabel(LayerEvents.ShrineLightCost), ScreenAction.OfferLight, null, ExplorationText.ShrineNote(LayerEvents.ShrineLightGift, true)));
            if (kind == EventKind.Shrine && session.CanSayPrayer)
                deeds.Add(new CardButton(ExplorationText.PrayerLabel, ScreenAction.SayPrayer, null, Note(ExplorationReducer.Pray(state), ExplorationText.PrayerNote)));
            deeds.Add(new CardButton(ExplorationText.LeaveEvent, ScreenAction.DeclineEvent, null, ExplorationText.NothingChanges));
            return new ScreenCard(CardKind.EventChoice, name, lines, deeds);
        }

        /// <summary>The cards that wait on a choice, before the layer's or the life's end. Null when none waits.</summary>
        // js: bridge/explorationScript/ExplorationScreenBuilder.js:420
        private static ScreenCard TrialCard(ExplorationSession session)
        {
            var state = session.State;
            if (session.HasPendingEvent && session.EventsAsk) return DeedCard(session);
            if (session.HasPendingEvent)
            {
                var waiting = session.PendingEvent;
                string name = ExplorationText.EventName(waiting.Kind);
                bool shrine = waiting.Kind == EventKind.Shrine;
                var node = state.Map.Node(waiting.NodeId);
                var lines = new List<string> { shrine ? ExplorationText.ShrineLead : ExplorationText.EventLead(name) };
                lines.AddRange(TrialEventLines(session, node).Where(l => l != ExplorationText.EventChoiceNote && l != ClockText.EventChoiceNote));
                if (!shrine && (waiting.Kind != EventKind.StrangeMeal || EventForm.At(state.Map, node.Id).MealGain > 0)) lines.Add(ExplorationText.TempClampNote);
                var decline = new CardButton(ExplorationText.DeclineLabel, ScreenAction.DeclineEvent, null, state.Clock != null ? ClockText.DeclineNote : ExplorationText.DeclineNote);
                var choices = new List<CardButton>();
                if (!shrine)
                {
                    choices.Add(new CardButton(ExplorationText.AcceptLabel, ScreenAction.AcceptEvent, null,
                        string.Join("　", ChangeLines(state, ExplorationReducer.ApplyEvent(state, waiting.Kind, true)))));
                    choices.Add(decline);
                }
                // Two of one kind are one choice: the first slot goes.
                var carried = state.Loadout.Consumables;
                for (int i = 0; i < carried.Count; i++)
                {
                    if (carried.Take(i).Any(c => c.Id == carried[i].Id)) continue;
                    var left = ChangeLines(state, ExplorationReducer.ApplyEvent(state, waiting.Kind, true, i));
                    string gain = shrine ? ExplorationText.ShrineNote(EventForm.At(state.Map, node.Id).Gift(carried[i]), FindsTechniques(session)) : ExplorationText.OfferNote(waiting.Kind);
                    choices.Add(new CardButton(ExplorationText.OfferLabel(waiting.Kind, ExplorationText.ItemName(carried[i].Id)), ScreenAction.OfferItem,
                        i.ToString(CultureInfo.InvariantCulture), string.Join("　", new[] { gain }.Concat(left))));
                }
                if (shrine) choices.Add(decline);
                return new ScreenCard(CardKind.EventChoice, name, lines, choices);
            }

            if (session.HasPendingSurvey)
            {
                var keeper = session.Keeper;
                var buttons = session.SurveyChoices.Select(id => new CardButton(
                    ExplorationText.SurveyButton(keeper != null ? keeper.EnemyName(id) : id, keeper != null ? keeper.DisclosureOf(id) : 0),
                    ScreenAction.ChooseSurvey, id)).ToList();
                return new ScreenCard(CardKind.SurveyChoice, ExplorationText.SurveyTitle, new[] { ExplorationText.SurveyLead }, buttons);
            }

            if (session.HasPendingFound)
            {
                string id = session.PendingFound[0];
                string name = ExplorationText.ItemName(id);
                var buttons = state.Loadout.Consumables.Select((item, i) =>
                    new CardButton(ExplorationText.SwapButton(ExplorationText.ItemName(item.Id)), ScreenAction.TakeFound,
                        i.ToString(CultureInfo.InvariantCulture), ExplorationText.PlayerNote(item.Id))).ToList();
                buttons.Add(new CardButton(ExplorationText.LeaveFoundLabel, ScreenAction.LeaveFound, null, ""));
                return new ScreenCard(CardKind.Swap, ExplorationText.SwapTitle,
                    new[] { ExplorationText.SwapLead(name), $"{name}: {ExplorationText.PlayerNote(id)}" }, buttons);
            }
            return null;
        }
    }
}
