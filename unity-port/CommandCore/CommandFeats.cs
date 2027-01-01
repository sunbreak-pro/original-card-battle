// command_battle_v1 §7.3: the common techniques a fight teaches by what is done in it. It only reads the fight's events, so
// whoever keeps the record of a life asks it once the fight is over, or in the middle of it.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;

namespace CommandCore
{
    public static class CommandFeats
    {
        public const int ThrustHp = 20;
        public const int BreathTurns = 3;
        public const int YieldMisses = 2;
        public const int KnotTechniques = 5;

        /// <summary>The common techniques earned by the events of one fight so far, in the order of <see cref="LineageCatalog.Common"/>.</summary>
        public static IReadOnlyList<string> Earned(IReadOnlyList<BattleEvent> fight)
        {
            if (fight == null) throw new ArgumentNullException(nameof(fight));
            var earned = new HashSet<string>(StringComparer.Ordinal);
            var taken = new Dictionary<int, int>();
            CommandDef? technique = null;
            bool movedBefore = false, moved = false;
            int used = 0, dry = 0;
            foreach (var e in fight)
            {
                switch (e)
                {
                    case TurnStarted { Actor: Actor.Player }:
                        used = 0;
                        moved = false;
                        technique = null;
                        break;
                    case CommandUsed use:
                        technique = use.Command;
                        movedBefore = moved;
                        moved = false;
                        taken.Clear();
                        if (++used >= KnotTechniques) earned.Add("knot");
                        break;
                    case CellsMoved { Actor: Actor.Player, Pushed: false }:
                        moved = true;
                        break;
                    case DamageDealt { Actor: Actor.Player } hit when technique != null:
                        taken[hit.Unit] = (taken.TryGetValue(hit.Unit, out int sum) ? sum : 0) + hit.Damage;
                        if (taken[hit.Unit] >= ThrustHp) earned.Add("thrust");
                        break;
                    case EnemyDefeated _:
                    case HostFell _:
                        if (movedBefore && technique is { Kind: CommandKind.Attack }) earned.Add("kesa");
                        break;
                    case ReserveChecked { Actor: Actor.Player } end:
                        technique = null; // what follows is the enemies' phase
                        if (end.StaminaLeft < 1 && ++dry >= BreathTurns) earned.Add("breath");
                        break;
                }
            }
            if (CommandLoop.MissedByGap(fight) >= YieldMisses) earned.Add("yield");
            return LineageCatalog.Common.Where(earned.Contains).ToList();
        }
    }
}
