using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;

namespace CommandCore
{
    /// <summary>
    /// command_battle_v1 §8.2: the numbers こうだいさん set by hand in the prototype, where the scale and <see cref="FarReach"/>
    /// give others. Power and Guard are what is added to the scaled number, so that what the time on a layer adds
    /// (<see cref="EnemyDef.Stronger"/>, before the scale) still counts.
    /// </summary>
    internal static class TunedFoes
    {
        private sealed record Tuning(int Power = 0, int Guard = 0, int? Move = null, Reach? Reach = null);

        private static readonly IReadOnlyDictionary<(string Enemy, string Action), Tuning> Near = new Dictionary<(string, string), Tuning>
        {
            [("shadow_hound", "bite")] = new Tuning(Power: 11),
            [("shadow_hound", "lunge_in")] = new Tuning(Power: 2),
            [("shadow_hound", "dash")] = new Tuning(Move: 3),
            [("shadow_hound", "crouch")] = new Tuning(Guard: 5),
            [("mushroom_folk", "spore_ball")] = new Tuning(Reach: new Reach(1, 4)),
        };

        /// <summary>The same actions from <see cref="CommandRules.FarGap"/> on. The prototype calls the far 跳びかかり 「疾駆」.</summary>
        private static readonly IReadOnlyDictionary<(string Enemy, string Action), Tuning> Far = new Dictionary<(string, string), Tuning>
        {
            [("shadow_hound", "lunge_in")] = new Tuning(Power: -3, Reach: new Reach(2, 6)),
            [("shadow_hound", "dash")] = new Tuning(Move: 3),
        };

        public static EnemyDef Apply(EnemyDef scaled) => scaled with
        {
            Actions = scaled.Actions.ToDictionary(a => a.Key, a => Set(scaled.Id, a.Value, Near), StringComparer.Ordinal),
            Switches = scaled.Switches?.Select(s => s with { Overrides = s.Overrides?.Select(a => Set(scaled.Id, a, Far)).ToList() }).ToList(),
        };

        private static EnemyActionDef Set(string enemy, EnemyActionDef action, IReadOnlyDictionary<(string Enemy, string Action), Tuning> table)
        {
            if (!table.TryGetValue((enemy, action.Id), out var to)) return action;
            var face = action.Face;
            int guard = face.Guard + to.Guard, move = to.Move ?? face.Move;
            var text = EnemyScale.PrintedGuard.Replace(action.Description, guard.ToString(), 1);
            action = action with { Face = face with { Power = face.Power + to.Power, Guard = guard, Move = move }, Description = FarReach.PrintedStep.Replace(text, move.ToString(), 1) };
            return to.Reach is { } reach ? FarReach.Reaching(action, reach) : action;
        }
    }
}
