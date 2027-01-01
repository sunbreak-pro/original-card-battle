using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BattleCore;

namespace CommandCore
{
    /// <summary>
    /// command_battle_v1 §8: what the core's enemies are multiplied by in a command battle, in percent. The enemies' own
    /// numbers stay the card battle's, so a change to one of them reaches both. <see cref="FarReach"/> goes with it.
    /// </summary>
    public sealed record EnemyScale(int HpPercent, int PowerPercent, int GuardPercent)
    {
        // Set with CommandCore.Sim on layer 1, to the prototype's win rates and turns.
        public static readonly EnemyScale Normal = new EnemyScale(190, 180, 220);
        public static readonly EnemyScale Strong = new EnemyScale(250, 130, 220);

        /// <summary>Percent of the scaled power: 茸の小人 hit too hard for an enemy that comes beside others. 80 brings it to the prototype's.</summary>
        private static readonly IReadOnlyDictionary<string, int> PowerShare = new Dictionary<string, int>(StringComparer.Ordinal) { ["mushroom_folk"] = 80 };

        /// <summary>Strong for elites, bosses and kings, which act twice a phase.</summary>
        public static EnemyScale For(EnemyRank rank) => rank == EnemyRank.Normal ? Normal : Strong;

        private static readonly Regex PrintedPower = new Regex(@"(?<=威力 \+)\d+");

        // Not 「Guard が 0 なら」 or a number of the player's Guard being read (「Guard 5 以上」).
        internal static readonly Regex PrintedGuard = new Regex(@"(?<=Guard \+?)\d+(?! ?以[上下])(?!\d)");

        /// <summary>A scaled enemy's action as it stands from <see cref="CommandRules.FarGap"/> on, or null when distance changes nothing.</summary>
        public static EnemyActionDef? FromAfar(EnemyDef scaled, string actionId) =>
            scaled.Switches?.FirstOrDefault(s => s.Id == FarReach.Far)?.Overrides?.FirstOrDefault(a => a.Id == actionId);

        public EnemyDef Apply(EnemyDef def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            def = FarReach.Apply(def);
            int percent = PowerShare.TryGetValue(def.Id, out int share) ? PowerPercent * share / 100 : PowerPercent;
            return TunedFoes.Apply(def with
            {
                MaxHp = Scaled(def.MaxHp, HpPercent),
                Actions = def.Actions.ToDictionary(a => a.Key, a => Apply(a.Value, percent), StringComparer.Ordinal),
                Switches = def.Switches?.Select(s => s with
                {
                    // A stage's line is written in the enemy's own HP (「HP が 85 を切ると」).
                    Holds = view => s.Holds(view with { Hp = Unscaled(view.Hp), MaxHp = def.MaxHp }),
                    Overrides = s.Overrides?.Select(a => Apply(a, percent)).ToList(),
                }).ToList(),
                Parasite = def.Parasite == null ? null : Apply(def.Parasite),
            });
        }

        public BattleSetup Apply(BattleSetup setup)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));
            return Widened(setup with { Enemy = Apply(setup.Enemy), MoreEnemies = setup.MoreEnemies?.Select(Apply).ToList() });
        }

        /// <summary>
        /// command_battle_v1 §3.4: the battle on the command battle's line. Everyone stands two cells further right than in a
        /// card battle, less where the enemies need the cells, so that the player has room behind.
        /// </summary>
        public static BattleSetup Widened(BattleSetup setup)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));
            int ahead = setup.PlayerStartCell + setup.StartGap + setup.AllEnemies.Sum(e => e.Size);
            int shift = Math.Max(0, Math.Min(CommandRules.StartShift, CommandRules.FieldCells - ahead));
            return setup with { FieldCells = CommandRules.FieldCells, PlayerStartCell = setup.PlayerStartCell + shift };
        }

        private EnemyActionDef Apply(EnemyActionDef action, int powerPercent)
        {
            var face = action.Face;
            var stance = face.Stance;
            return action with
            {
                Face = face with
                {
                    Power = Scaled(face.Power, powerPercent),
                    Guard = Scaled(face.Guard, GuardPercent),
                    Stance = stance == null ? null : stance with { Power = Scaled(stance.Power, powerPercent), Guard = Scaled(stance.Guard, GuardPercent) },
                },
                Trait = action.Trait?.Effect switch
                {
                    TraitEffect.PowerBonus => action.Trait with { Amount = Scaled(action.Trait.Amount, powerPercent) },
                    TraitEffect.GuardBonus => action.Trait with { Amount = Scaled(action.Trait.Amount, GuardPercent) },
                    _ => action.Trait,
                },
                Description = PrintedGuard.Replace(
                    PrintedPower.Replace(action.Description, m => Scaled(int.Parse(m.Value), powerPercent).ToString()),
                    m => Scaled(int.Parse(m.Value), GuardPercent).ToString()),
            };
        }

        private static int Scaled(int value, int percent) => value <= 0 ? value : Math.Max(1, ((value * percent) + 50) / 100);

        private int Unscaled(int hp) => ((hp * 100) + HpPercent - 1) / HpPercent;
    }
}
