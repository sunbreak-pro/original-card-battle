// command_battle_v1 §7.3 and §7.4: what is done in a fight finds a common technique, and gives back one that a fall put out of
// use. Each 流派 asks for what its own way of fighting does. It only reads the fight's events, so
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
        public const int SewMisses = 3;
        public const int FangCells = 4;
        public const int DropBank = 10;
        public const int DrawAttacks = 3;
        public const int RootBlocks = 3;
        public const int RainBursts = 2;
        public const int FordGap = 5;
        public const int WadeCells = 4;
        public const int EddyTide = CommandRules.TideMax;
        public const int FocusTurns = 2;
        public const int EmberTurns = 3;

        private static readonly string[] Schools = { "sew", "fang", "haze", "drop", "draw", "root", "rain", "ford", "wade", "float", "eddy", "scorch", "ember" };

        /// <summary>The techniques earned by the events of one fight so far, of every 流派: first the common ones, in the order of <see cref="LineageCatalog.Common"/>.</summary>
        public static IReadOnlyList<string> Earned(IReadOnlyList<BattleEvent> fight)
        {
            if (fight == null) throw new ArgumentNullException(nameof(fight));
            var earned = new HashSet<string>(StringComparer.Ordinal);
            var taken = new Dictionary<int, int>();
            CommandDef? technique = null;
            EnemyActionDef? action = null;
            bool movedBefore = false, moved = false, focused = false, hit = false, back = false;
            int target = 0, used = 0, attacks = 0, cells = 0, gap = 0, bank = 0, focus = 0, dry = 0, left = 0, calm = 0, blocks = 0, bursts = 0, opened = 0, opening = 0;
            foreach (var e in fight)
            {
                switch (e)
                {
                    case TurnStarted { Actor: Actor.Player }:
                        used = attacks = cells = opened = opening = 0;
                        moved = hit = back = false;
                        technique = null;
                        break;
                    case CommandUsed use:
                        technique = use.Command;
                        target = use.Unit;
                        movedBefore = moved;
                        moved = false;
                        gap = 0;
                        opened += Math.Max(0, opening);
                        opening = 0;
                        taken.Clear();
                        if (++used >= KnotTechniques) earned.Add("knot");
                        focused = focus > 0;
                        if (technique.Kind != CommandKind.Attack) break;
                        if (++attacks >= DrawAttacks) earned.Add("draw");
                        if (bank >= DropBank) earned.Add("drop");
                        focus = bank = 0;
                        break;
                    case ChainSetOff _:
                        focus = bank = 0;
                        break;
                    case CardPlayed { Actor: Actor.Player } played:
                        gap = Math.Max(gap, played.GapBefore);
                        break;
                    case CellsMoved { Actor: Actor.Player, Pushed: false } step:
                        moved = true;
                        cells += Math.Abs(step.To - step.From);
                        if (cells >= FangCells) earned.Add("fang");
                        back |= step.To < step.From;
                        if (technique == null) break;
                        opening += step.From - step.To;
                        if (opened + opening >= WadeCells) earned.Add("wade");
                        break;
                    case CellsMoved { Actor: Actor.Enemy, Pushed: true } push when technique != null && push.Unit == target:
                        opening += push.To - push.From;
                        if (opened + opening >= WadeCells) earned.Add("wade");
                        break;
                    case DamageDealt { Actor: Actor.Player } blow when technique != null:
                        taken[blow.Unit] = (taken.TryGetValue(blow.Unit, out int sum) ? sum : 0) + blow.Damage;
                        if (taken[blow.Unit] >= ThrustHp) earned.Add("thrust");
                        if (technique.Kind != CommandKind.Attack) break;
                        hit = true;
                        if (gap >= FordGap) earned.Add("ford");
                        break;
                    case DamageDealt { Actor: Actor.Enemy, Damage: 0 } blow when blow.Absorbed > 0:
                        if (++blocks >= RootBlocks) earned.Add("root");
                        break;
                    case EnemyDefeated _:
                    case HostFell _:
                        if (technique is not { Kind: CommandKind.Attack }) break;
                        if (movedBefore) earned.Add("kesa");
                        if (focused) earned.Add("scorch");
                        break;
                    case DropsBurst _:
                        if (++bursts >= RainBursts) earned.Add("rain");
                        break;
                    case FocusGained gain:
                        focus = gain.FocusAfter;
                        break;
                    case StanceCharged { Stance: CommandStance.IronWall } charge:
                        bank = charge.Held;
                        break;
                    case StanceCharged { Stance: CommandStance.Water } charge:
                        if (charge.Held >= EddyTide) earned.Add("eddy");
                        break;
                    case ActionExecuted executed:
                        action = executed.Action;
                        break;
                    case ActionWhiffed _:
                        if (back && action != null && CommandLoop.IsAttack(action)) earned.Add("float");
                        if (hit && action != null && CommandLoop.IsAttack(action)) earned.Add("haze");
                        break;
                    case ReserveChecked { Actor: Actor.Player } end:
                        technique = null; // what follows is the enemies' phase
                        if (attacks == 0 && ++calm >= FocusTurns) earned.Add("focus");
                        if (end.StaminaLeft < 1 && ++dry >= BreathTurns) earned.Add("breath");
                        if (end.StaminaLeft > 0 && ++left >= EmberTurns) earned.Add("ember");
                        break;
                }
            }
            int missed = CommandLoop.MissedByGap(fight);
            if (missed >= YieldMisses) earned.Add("yield");
            if (missed >= SewMisses) earned.Add("sew");
            return LineageCatalog.Common.Concat(Schools).Where(earned.Contains).ToList();
        }
    }
}
