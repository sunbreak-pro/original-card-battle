using BattleCore;
using BattleCore.Sim;

namespace CommandCore.Sim;

/// <summary>
/// Plans a whole turn: every order of techniques the stamina allows, each closed with the end of the turn on a copy.
/// The enemies' shown actions therefore land in the copy; only their next omens are drawn from another seed.
/// Without <c>readsOmens</c> it stops before the enemies' phase: a player who only looks at what their own blows do.
/// Without <c>knowsChains</c> the plan leaves chains out, though the battle still sets them off: a player who has found none.
/// </summary>
public sealed class TurnPlanner(bool knowsChains, int depth = CommandRules.MaxStamina, bool readsOmens = true)
{
    // In HP, as GreedyPlayer.Value is: Guard an enemy still holds, and a little against techniques that change nothing.
    private const double FoeGuardValue = 0.5;
    private const double UseCost = 0.01;

    // On top of the 1 GreedyPlayer.Value gives it: one turn ahead is all the plan sees, and at par with the enemy's HP
    // the strong blows of the 流派 always outweigh the Guard that the next turns need.
    private const double OwnHpValue = 1;

    // What the stance still holds for the turns to come: 流れ in Guard and power, 受けた力 in power that may find no opening.
    private const double TideValue = 5;
    private const double BankValue = 0.7;
    private const double EchoValue = 3;

    // What stays on an enemy for the rest of the battle.
    private const double CrackValue = 2;
    private const double DropValue = 1;

    private static readonly IReadOnlyList<string> AllChains = ChainCatalog.All.Select(c => c.Id).ToList();

    public IReadOnlyList<(string Id, int Target)> Plan(CommandBattle battle)
    {
        var root = knowsChains ? battle : battle with { SpentChains = AllChains };
        double best = double.NegativeInfinity;
        IReadOnlyList<(string, int)> plan = [];
        var seen = new HashSet<string>();

        void Go(CommandBattle at, List<(string Id, int Target)> path)
        {
            double value = ValueAtTurnEnd(at) - (UseCost * path.Count);
            if (value > best) (best, plan) = (value, path.ToList());
            if (at.Core.Result != GameResult.Ongoing || path.Count >= depth) return;
            foreach (string id in at.Commands)
            {
                foreach (int target in Targets(at.Core, CommandCatalog.Get(id)))
                {
                    if (CommandLoop.CanUse(at, id, target) != CommandRefusal.None) continue;
                    var next = CommandLoop.Use(at, id, new SeededRng(0), target).State;
                    if (!seen.Add(KeyOf(next))) continue;
                    path.Add((id, target));
                    Go(next, path);
                    path.RemoveAt(path.Count - 1);
                }
            }
        }

        Go(root, []);
        return plan;
    }

    private static IEnumerable<int> Targets(BattleState core, CommandDef def) =>
        def.HitsAll || (def.Power == 0 && def.Dulls == 0 && def.Pull == 0 && !def.Sews && def.Blow == BlowEffects.None && def.LitWhen != LitWhen.FoeCracked) ? [core.Nearest] : core.Living.ToList();

    private double ValueAtTurnEnd(CommandBattle battle)
    {
        if (readsOmens && battle.Core.Result == GameResult.Ongoing) battle = CommandLoop.EndTurn(battle, new SeededRng(0)).State;
        var core = battle.Core;
        double value = GreedyPlayer.Value(core);
        return core.Result switch
        {
            GameResult.Won => value + core.Player.Hp,
            GameResult.Lost => value,
            _ => value + (OwnHpValue * core.Player.Hp) + battle.Focus + (TideValue * battle.Tide) + (BankValue * battle.Bank) + (EchoValue * battle.Echo) + core.Living.Sum(u => (CrackValue * core.Enemies[u].Body.Cracks) + (DropValue * core.Enemies[u].Body.Drops) + core.Enemies[u].Body.Blunted) - core.Living.Sum(u => FoeGuardValue * core.Enemies[u].Body.Guard),
        };
    }

    private string KeyOf(CommandBattle b)
    {
        var p = b.Core.Player;
        var foes = b.Core.Enemies.Select(e =>
            $"{e.Def.Id},{e.Body.Hp},{e.Body.Cell},{e.Body.Guard},{e.Body.Dulled},{e.Body.Blunted},{e.Body.ReachCut},{e.Body.Cracks},{e.Body.Drops},{e.Body.Stalled},{Words(e.Body.Statuses)}");
        string chains = knowsChains ? $"{string.Join('.', b.Pending)}|{string.Join('.', b.Done)}|{string.Join('.', b.SpentChains.Order())}" : "";
        return $"{p.Hp},{p.Stamina},{p.Cell},{p.Guard},{p.Riposte},{p.NextTurnRecoveryBonus},{Words(p.Statuses)}|{b.Focus},{b.Last},{b.Bank},{b.Tide},{b.GuardedThisTurn},{b.JustMoved}|{string.Join(';', foes)}|{chains}";
    }

    private static string Words(StatusSet set) => string.Join('.', set.Kinds.Select(k => $"{k}{set.Stacks(k)}"));
}
