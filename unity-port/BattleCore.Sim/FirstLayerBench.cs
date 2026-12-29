using System.Globalization;
using System.Text;

namespace BattleCore.Sim;

/// <summary>One fight (or the layer chain) the starter deck fought under one positioning policy.</summary>
public sealed record FirstLayerRow(string Fight, Positioning Policy, IReadOnlyList<Outcome> Outcomes, IReadOnlyList<int> Turns, IReadOnlyList<int> HpLeftOnWins)
{
    public double WinRate => Outcomes.Count == 0 ? 0 : 100.0 * Outcomes.Count(o => o == Outcome.Won) / Outcomes.Count;

    public int Stalls => Outcomes.Count(o => o == Outcome.Stalled);
}

/// <summary>
/// The first layer as a new player meets it: the starter deck (<see cref="Decks.Starter"/>, #1038) against
/// each normal of layer 1, its boss and its chain opened by each of the normals, under all five positioning policies.
/// <see cref="LayerBench"/> fights with the six types only, which hold cards nobody has on the first layer.
/// </summary>
public static class FirstLayerBench
{
    public const string ChainName = "layer chain";

    public static IReadOnlyList<FirstLayerRow> Run(LayerOptions options)
    {
        var deck = Decks.Starter();
        var layer = LayerBench.Layers[0];
        var fights = layer.NormalFights.Append(layer.BossFight).Select(f => (f.Name, Fights: (IReadOnlyList<LayerFight>)new[] { f }))
            .Concat(layer.NormalFights.Select(f => (Name: ChainName + " from " + f.Name, Fights: (IReadOnlyList<LayerFight>)layer.ChainFights.Skip(1).Prepend(f).ToList()))).ToList();

        var keys = new List<(string Fight, Positioning Policy)>();
        var jobs = new List<Func<(Outcome Outcome, int Turns, int HpLeft)>>();
        foreach (var (name, line) in fights)
        foreach (var policy in Enum.GetValues<Positioning>())
        for (int run = 0; run < options.Runs; run++)
        {
            int seed = Runner.SeedFor(options.Seed, "first-layer", name, run);
            var player = new GreedyPlayer(policy, options.MaxPlays);
            keys.Add((name, policy));
            jobs.Add(() => Fight(deck, line, player, options.StartHp, seed));
        }

        var done = Bench.RunAll(jobs, options.Threads);
        return keys.Select((key, i) => (key, Result: done[i])).GroupBy(x => x.key).Select(g => new FirstLayerRow(
            g.Key.Fight, g.Key.Policy,
            g.Select(x => x.Result.Outcome).ToList(),
            g.Select(x => x.Result.Turns).ToList(),
            g.Where(x => x.Result.Outcome == Outcome.Won).Select(x => x.Result.HpLeft).ToList())).ToList();
    }

    /// <summary>The fights in a row, HP and stamina carried (<see cref="Chain.Carry"/>); the turns are the sum over the fights fought.</summary>
    private static (Outcome, int, int) Fight(SimDeck deck, IReadOnlyList<LayerFight> fights, GreedyPlayer player, int startHp, int seed)
    {
        int? hp = startHp;
        int? stamina = null;
        int turns = 0;
        for (int i = 0; i < fights.Count; i++)
        {
            var (record, final) = Runner.Fight(deck, LayerBench.Setup(deck, fights[i], hp, stamina), player, unchecked(seed + i * 7919));
            turns += record.Turns;
            if (!record.Won) return (record.Outcome, turns, record.HpLeft);
            (hp, stamina) = Chain.Carry(final);
        }
        return (Outcome.Won, turns, hp ?? 0);
    }

    /// <summary>One line per fight: the lowest and highest of the five policies' win rates, median turns and median HP left on wins.</summary>
    public static string Markdown(LayerOptions options, IReadOnlyList<FirstLayerRow> rows)
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"starter deck, layer 1, seed {options.Seed}, {options.Runs} runs per policy, HP {options.StartHp}\n\n");
        text.Append("| fight | win rate % | median turns | median HP left on wins | stalls |\n| --- | --- | --- | --- | --- |\n");
        foreach (var fight in rows.GroupBy(r => r.Fight))
        {
            text.Append(CultureInfo.InvariantCulture,
                $"| {fight.Key} | {Span(fight.Select(r => r.WinRate))} | {Span(fight.Select(r => Criteria.Median(r.Turns)))} | ");
            text.Append(CultureInfo.InvariantCulture,
                $"{Span(fight.Where(r => r.HpLeftOnWins.Count > 0).Select(r => Criteria.Median(r.HpLeftOnWins)))} | {fight.Sum(r => r.Stalls)} |\n");
        }
        return text.ToString();
    }

    private static string Span(IEnumerable<double> values)
    {
        var list = values.ToList();
        if (list.Count == 0) return "—";
        string low = list.Min().ToString("0.#", CultureInfo.InvariantCulture), high = list.Max().ToString("0.#", CultureInfo.InvariantCulture);
        return low == high ? low : low + "〜" + high;
    }
}
