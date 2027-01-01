using BattleCore;

namespace CommandCore.Tests
{
    /// <summary>Boards with an enemy that does one known thing, for the rules of the player's turn.</summary>
    internal static class Boards
    {
        /// <summary>HP 500; "hit" is 10 power at any gap, "near" 10 at 0〜2, "shove" 10 and two cells back, "step" one cell forward, "wait" nothing.</summary>
        public static EnemyDef Target(string does, int actionsPerPhase = 1)
        {
            var actions = new[]
            {
                new EnemyActionDef("hit", "打つ", BattleAttribute.Attack, 1, new Face(Power: 10, Reach: new Reach(0, 7))),
                new EnemyActionDef("near", "突く", BattleAttribute.Attack, 1, new Face(Power: 10, Reach: new Reach(0, 2))),
                new EnemyActionDef("shove", "押す", BattleAttribute.Attack, 1, new Face(Power: 10, Push: 2, Reach: new Reach(0, 7))),
                new EnemyActionDef("step", "寄る", BattleAttribute.None, 1, new Face(Move: 1), Targets: TargetKind.Self),
                new EnemyActionDef("wait", "待つ", BattleAttribute.Skill, 1, new Face(), Targets: TargetKind.Self),
            };
            var tree = actionsPerPhase == 1 ? new[] { does } : new[] { does, "wait" };
            return new EnemyDef("target_" + does, "的", 500, 10, 10, 1, tree, tree, tree, actions.ToDictionary(a => a.Id), ActionsPerPhase: actionsPerPhase);
        }

        /// <summary>Turn 1 on the command battle's line, the enemies from foeCell on, stamina full. The slots are not counted: some chains take four attacks.</summary>
        public static CommandBattle Open(
            string does, int foes, int playerCell, IEnumerable<string> commands, CommandStance stance = CommandStance.None,
            IReadOnlyDictionary<string, int>? ranks = null, int foeGuard = 0, int actionsPerPhase = 1, int foeCell = 5)
        {
            var foe = Target(does, actionsPerPhase);
            var setup = new BattleSetup(foe, Array.Empty<CardInstance>(), FieldCells: CommandRules.FieldCells, MoreEnemies: Enumerable.Repeat(foe, foes - 1).ToList());
            var rng = new SeededRng(1);
            var battle = CommandLoop.BeginTurn(CommandLoop.Start(setup, Array.Empty<string>(), rng, stance, ranks).State, rng).State;
            var core = battle.Core with { Player = battle.Core.Player with { Cell = playerCell, Stamina = CommandRules.MaxStamina } };
            for (int i = 0; i < foes; i++) core = core.WithEnemy(i, core.Enemies[i].Body with { Cell = foeCell + i, Guard = foeGuard });
            return battle with { Core = core, Commands = commands.Distinct().ToList() };
        }
    }
}
