using System.Globalization;
using System.Text;
using BattleCore;
using BattleCore.Sim;
using DungeonCore;
using SeededRng = BattleCore.SeededRng;

namespace CommandCore.Sim;

/// <summary>How well the player plays. The prototype's sim.js has the same three.</summary>
public enum Skill
{
    /// <summary>Plans three techniques ahead, knows no chain, and uses anything at all in 15% of the turns.</summary>
    Casual,

    /// <summary>Plans the whole turn, knows no chain.</summary>
    Careful,

    /// <summary>Plans the whole turn with every chain.</summary>
    Expert,

    /// <summary>Plans the whole turn without a look at the enemies' omens. Only on request: what an enemy's omens are worth is the gap to Careful.</summary>
    Heedless,
}

/// <summary>
/// dotnet run -c Release --project CommandCore.Sim -- [--runs N] [--seed N] [--normal HP,POWER,GUARD] [--boss HP,POWER,GUARD] [--skill casual,careful,expert,heedless] [--pool 弱,強,精鋭,ボス] [--deck first|full] [--map STAMINA,MAX] [--moves N] [--layer 1|2] [--fights ID+ID@HP,...]
/// Every fight of a layer (the first; 2 is <see cref="LayerEncounters.SecondToCome"/>) from full HP, each run with the stance and the techniques of one 流派 in turn (<see cref="DeckOf"/>): win rate, median turns, median HP lost, mean HP lost.
/// --moves: the enemies as strong as after that many moves on the layer (<see cref="LayerClock"/>). --fights: these instead of the layer's.
/// --map: the stamina and its maximum as the map left them. --deck first: only the techniques a 流派 starts with. Without the scales, those the game uses (<see cref="EnemyScale.For"/>).
/// </summary>
public static class Program
{
    private const int CasualDepth = 3;
    private const double CasualSlip = 0.15;

    private sealed record Row(string Pool, string Fight, Skill Skill, string Lineage);

    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        int runs = 40, seed = 1;
        EnemyScale? normal = null, boss = null;
        string[]? pools = null;
        bool first = false;
        int moves = 0, layer = 1, slots = CommandRules.AllSlots;
        List<Fight>? own = null;
        int? mapStamina = null;
        int mapMax = Constants.BaseMaxStamina;
        var skills = Enum.GetValues<Skill>().Where(s => s != Skill.Heedless).ToList();
        try
        {
            for (int i = 0; i < args.Length; i += 2)
            {
                string value = args[i + 1];
                switch (args[i])
                {
                    case "--runs": runs = int.Parse(value, CultureInfo.InvariantCulture); break;
                    case "--seed": seed = int.Parse(value, CultureInfo.InvariantCulture); break;
                    case "--normal": normal = ParseScale(value); break;
                    case "--boss": boss = ParseScale(value); break;
                    case "--deck": first = value switch { "first" => true, "full" => false, _ => throw new ArgumentException($"unknown deck \"{value}\"") }; break;
                    case "--map": (mapStamina, mapMax) = value.Split(',').Select(s => int.Parse(s, CultureInfo.InvariantCulture)).ToArray() is [var left, var most] ? (left, most) : throw new FormatException("--map STAMINA,MAX"); break;
                    case "--slots": slots = int.Parse(value, CultureInfo.InvariantCulture); break;
                    case "--moves": moves = int.Parse(value, CultureInfo.InvariantCulture); break;
                    case "--layer": layer = value switch { "1" => 1, "2" => 2, _ => throw new ArgumentException("--layer 1 or 2") }; break;
                    case "--fights": own = value.Split(',').Select(ParseFight).ToList(); break;
                    case "--pool": pools = value.Split(','); break;
                    case "--skill": skills = value.Split(',').Select(s => Enum.Parse<Skill>(s, ignoreCase: true)).ToList(); break;
                    default: throw new ArgumentException($"unknown argument \"{args[i]}\"");
                }
            }
        }
        catch (Exception e) when (e is ArgumentException or FormatException or IndexOutOfRangeException)
        {
            Console.Error.WriteLine(e.Message);
            Console.Error.WriteLine("usage: CommandCore.Sim [--runs N] [--seed N] [--normal HP,POWER,GUARD] [--boss HP,POWER,GUARD] [--skill casual,careful,expert,heedless] [--pool 弱,強,精鋭,ボス] [--deck first|full] [--slots 6..12] [--map STAMINA,MAX] [--moves N] [--layer 1|2] [--fights ID+ID@HP,...]");
            return 2;
        }

        var table = layer == 2 ? LayerEncounters.SecondToCome : LayerEncounters.Of(layer);
        var fights = new (string Name, NodeKind Kind, IReadOnlyList<Encounter> Pool)[] { ("弱", NodeKind.Battle, table.Weak), ("強", NodeKind.Battle, table.Strong), ("精鋭", NodeKind.Elite, table.Elite), ("ボス", NodeKind.Boss, table.Boss) }
            .Where(p => pools == null || pools.Contains(p.Name)).SelectMany(p => p.Pool.Select(e => (p.Name, p.Kind, Fight: e.Fights[0]))).ToList();

        if (own != null) fights = own.Select(f => ("指定", NodeKind.Battle, f)).ToList();
        var clock = new LayerClock(moves);

        var keys = new List<Row>();
        var jobs = new List<Func<(Outcome Outcome, int Turns, int HpLeft)>>();
        foreach (var (name, kind, fight) in fights)
        {
            EnemyStrength strength = clock.StrengthOf(kind, atEntry: false);
            var foes = fight.EnemyIds.Select(id => Enemies.ById(id).WithHpPercent(fight.HpPercent).Stronger(strength.HpPercent, strength.Attack))
                .Select(e => ((e.Rank == EnemyRank.Normal ? normal : boss) ?? EnemyScale.For(e.Rank)).Apply(e)).ToList();
            var setup = EnemyScale.Widened(new BattleSetup(foes[0], [], BattleField.CellsFor(layer, kind, foes.Sum(f => f.Size)), MoreEnemies: foes.Skip(1).ToList(), PlayerMaxStamina: mapMax, PlayerStartStamina: mapStamina));
            foreach (var skill in skills)
            {
                for (int run = 0; run < runs; run++)
                {
                    var lineage = LineageCatalog.All[run % LineageCatalog.All.Count];
                    int fightSeed = Runner.SeedFor(seed, "command", fight.ToString(), run);
                    keys.Add(new Row(name, fight.ToString(), skill, lineage.Name));
                    var deck = DeckOf(lineage, first, slots, run < LineageCatalog.All.Count ? null : new Random(fightSeed));
                    jobs.Add(() => Fight(setup, deck, lineage, skill, fightSeed));
                }
            }
        }
        var done = Bench.RunAll(jobs, 0);
        var results = keys.Zip(done).ToList();

        Console.WriteLine($"第{layer}層、{runs} 回ずつ、seed {seed}、{moves} 回動いたあと。勝率 % / ターンの中央値 / 減った HP の中央値 / その平均");
        Console.WriteLine($"| 戦い | {string.Join(" | ", skills)} |\n| --- |{string.Concat(skills.Select(_ => " --- |"))}");
        foreach (var fight in results.GroupBy(r => (r.First.Pool, r.First.Fight)).Concat(results.GroupBy(r => (r.First.Pool, Fight: "全体"))).Concat(results.GroupBy(r => (r.First.Pool, Fight: r.First.Lineage))))
        {
            Console.WriteLine($"| {fight.Key.Pool} {fight.Key.Fight} | {string.Join(" | ", skills.Select(s => Cell(fight.Where(r => r.First.Skill == s).Select(r => r.Second).ToList())))} |");
        }
        return 0;
    }

    /// <summary>
    /// The enemies draw almost nothing at random, so the same techniques would fight the same battle every run:
    /// from the second round on, one technique is left at home, and with fewer places than twelve another one in hand goes instead.
    /// </summary>
    private static IReadOnlyList<string> DeckOf(LineageDef lineage, bool first, int slots, Random? drops)
    {
        var deck = LineageCatalog.DeckOf(lineage, first ? [] : null, slots).ToList();
        if (drops == null) return deck;
        var spare = LineageCatalog.DeckOf(lineage, first ? [] : null).Except(deck).ToList();
        deck.RemoveAt(drops.Next(deck.Count));
        spare.RemoveAll(id => !CommandRules.Fits(deck.Append(id), slots));
        if (slots < CommandRules.AllSlots && spare.Count > 0) deck.Add(spare[drops.Next(spare.Count)]);
        return deck;
    }

    private static EnemyScale ParseScale(string text)
    {
        var n = text.Split(',').Select(s => int.Parse(s, CultureInfo.InvariantCulture)).ToArray();
        return new EnemyScale(n[0], n[1], n[2]);
    }

    private static Fight ParseFight(string text)
    {
        var parts = text.Split('@');
        return new Fight(parts[0].Split('+'), parts.Length > 1 ? int.Parse(parts[1], CultureInfo.InvariantCulture) : 100);
    }

    private static string Cell(IReadOnlyList<(Outcome Outcome, int Turns, int HpLeft)> fights) => string.Create(
        CultureInfo.InvariantCulture,
        $"{100.0 * fights.Count(f => f.Outcome == Outcome.Won) / fights.Count:0} / {Criteria.Median(fights.Select(f => f.Turns)):0.#} / {Criteria.Median(fights.Select(f => Constants.PlayerMaxHp - f.HpLeft)):0.#} / {fights.Average(f => Constants.PlayerMaxHp - f.HpLeft):0.#}");

    private static (Outcome Outcome, int Turns, int HpLeft) Fight(BattleSetup setup, IReadOnlyList<string> deck, LineageDef lineage, Skill skill, int seed)
    {
        var rng = new SeededRng(seed);
        var slips = new Random(seed);
        var planner = new TurnPlanner(skill == Skill.Expert, skill == Skill.Casual ? CasualDepth : CommandRules.MaxStamina, skill != Skill.Heedless);
        var battle = CommandLoop.Start(setup, deck, rng, lineage.Stance, lineages: [lineage.Id]).State;
        while (battle.Core.Result == GameResult.Ongoing && battle.Core.Turn < Runner.TurnLimit)
        {
            battle = CommandLoop.BeginTurn(battle, rng).State;
            if (skill == Skill.Casual && slips.NextDouble() < CasualSlip)
            {
                while (battle.Core.Result == GameResult.Ongoing)
                {
                    var open = battle.Commands.Where(id => CommandLoop.CanUse(battle, id, battle.Core.Nearest) == CommandRefusal.None).ToList();
                    if (open.Count == 0 || slips.NextDouble() < 0.1) break;
                    battle = CommandLoop.Use(battle, open[slips.Next(open.Count)], rng, battle.Core.Nearest).State;
                }
            }
            else if (battle.Core.Result == GameResult.Ongoing)
            {
                foreach (var (id, target) in planner.Plan(battle))
                {
                    // A chain the planner did not know of may have felled or moved someone.
                    if (CommandLoop.CanUse(battle, id, target) != CommandRefusal.None) break;
                    battle = CommandLoop.Use(battle, id, rng, target).State;
                }
            }
            if (battle.Core.Result == GameResult.Ongoing) battle = CommandLoop.EndTurn(battle, rng).State;
        }
        var outcome = battle.Core.Result switch { GameResult.Won => Outcome.Won, GameResult.Lost => Outcome.Lost, _ => Outcome.Stalled };
        return (outcome, battle.Core.Turn, Math.Max(0, battle.Core.Player.Hp));
    }
}
