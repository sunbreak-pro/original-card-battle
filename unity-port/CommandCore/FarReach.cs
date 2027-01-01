using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BattleCore;

namespace CommandCore
{
    /// <summary>
    /// command_battle_v1 §8.1: how the card battle's enemies, made for gaps 0〜6, fight on a line of nine. What shoots from where
    /// it stands reaches further, and from <see cref="CommandRules.FarGap"/> on what steps forward comes further and strikes from
    /// further away. The second is a <see cref="TreeSwitch"/>, so an omen decided far off stays as it was shown.
    /// </summary>
    internal static class FarReach
    {
        /// <summary>The id of the switch for an enemy's own tree, and the end of those that go with its other switches.</summary>
        internal const string Far = "far";

        private const int ShotFrom = 4, ShotAdd = 3, StepAdd = 2, StepMax = 4, NearAdd = 2, TipAdd = 4, MaxGap = CommandRules.FieldCells - 2;

        private static readonly Regex PrintedReach = new Regex(@"間合い \d+(〜\d+)?(?= に届く)");
        internal static readonly Regex PrintedStep = new Regex(@"(?<=前へ )\d+");

        public static EnemyDef Apply(EnemyDef def)
        {
            var actions = def.Actions.ToDictionary(a => a.Key, a => Shot(a.Value), StringComparer.Ordinal);
            var steps = actions.Values.Where(Steps).Select(Strided).ToList();
            var switches = new List<TreeSwitch>();
            if (steps.Count > 0) switches.Add(new TreeSwitch(Far, IsFar, Overrides: steps));
            foreach (var each in def.Switches ?? Array.Empty<TreeSwitch>())
            {
                var own = (each.Overrides ?? Array.Empty<EnemyActionDef>()).Select(Shot).ToList();
                switches.Add(each.Overrides == null ? each : each with { Overrides = own });
                if (steps.Count == 0 && !own.Any(Steps)) continue;

                // Of the switches that hold the last one wins, so this one stands in for both.
                switches.Add(each with
                {
                    Id = each.Id + "_" + Far,
                    Holds = view => IsFar(view) && each.Holds(view),
                    Overrides = own.Select(a => Steps(a) ? Strided(a) : a).Concat(steps.Where(s => own.All(a => a.Id != s.Id))).ToList(),
                    EnterMove = 0,
                    Sway = false,
                });
            }
            return def with { Actions = actions, Switches = switches.Count == 0 ? def.Switches : switches };
        }

        private static bool IsFar(AdaptationView view) => view.Gap >= CommandRules.FarGap;

        private static bool Steps(EnemyActionDef action) => action.Face.Move > 0;

        private static EnemyActionDef Shot(EnemyActionDef action)
        {
            var reach = action.Face.Reach;
            if (reach == null || action.Face.Move != 0 || reach.Min < 1 || reach.Max < ShotFrom) return action;
            return Reaching(action, new Reach(reach.Min, Math.Max(reach.Max, Math.Min(MaxGap, reach.Max + ShotAdd))));
        }

        private static EnemyActionDef Strided(EnemyActionDef action)
        {
            int step = Math.Max(action.Face.Move, Math.Min(StepMax, action.Face.Move + StepAdd));
            var reach = action.Face.Reach;
            var far = action with { Face = action.Face with { Move = step }, Description = PrintedStep.Replace(action.Description, step.ToString(), 1) };
            return reach == null ? far : Reaching(far, new Reach(reach.Min + NearAdd, Math.Min(MaxGap, reach.Max + TipAdd)));
        }

        internal static EnemyActionDef Reaching(EnemyActionDef action, Reach reach) =>
            action with { Face = action.Face with { Reach = reach }, Description = PrintedReach.Replace(action.Description, $"間合い {reach.Min}〜{reach.Max}", 1) };
    }
}
