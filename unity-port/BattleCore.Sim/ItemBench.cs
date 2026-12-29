using System.Globalization;
using System.Text;

namespace BattleCore.Sim;

/// <summary>Where the consumables of a chain may be used.</summary>
public enum ItemPlace
{
    /// <summary>Between fights only, as the exploration allows before battle_core_v4 §9.2.</summary>
    Map,

    /// <summary>In battle too, <see cref="TurnLoop.UseItem"/>, any number a turn.</summary>
    Battle,
}

/// <summary>
/// battle_core_v4 §9.2 measured: layer 1's chain without rest (<see cref="LayerBench"/>), the starter deck, three
/// consumables for the whole chain. The player uses an item by fixed rules of thumb, not by looking ahead.
/// </summary>
public static class ItemBench
{
    // §9.2's amounts (Exploration.Bridge.BattleItems reads them from the catalogue, which this project does not see).
    public static readonly BattleItem Herb = new("yakuso", BattleItemKind.Heal, 20);
    public static readonly BattleItem Water = new("wasuremizu", BattleItemKind.Stamina, 3);
    public static readonly BattleItem Oil = new("ryushi", BattleItemKind.Empower, 2);
    public static readonly BattleItem Ash = new("haidama", BattleItemKind.Daunt, 2);
    public static readonly BattleItem Leap = new("kazakiribane", BattleItemKind.Move, 2);

    private static readonly (string Name, BattleItem[] Items)[] Packs =
    {
        ("none", Array.Empty<BattleItem>()),
        ("herb x3", new[] { Herb, Herb, Herb }),
        ("water x3", new[] { Water, Water, Water }),
        ("oil x3", new[] { Oil, Oil, Oil }),
        ("ash x3", new[] { Ash, Ash, Ash }),
        ("leap x3", new[] { Leap, Leap, Leap }),
        ("herb + water + leap", new[] { Herb, Water, Leap }),
    };

    public static string Markdown(LayerOptions options)
    {
        var deck = Decks.Starter();
        var fights = LayerBench.Layers[0].ChainFights;
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"layer 1's chain, starter deck, seed {options.Seed}, {options.Runs} runs per policy, HP {options.StartHp}\n\n");
        text.Append("| items | used | " + string.Join(" | ", Enum.GetNames<Positioning>()) + " | mean win % | items used per chain |\n");
        text.Append("| --- | --- | " + string.Join(" | ", Enum.GetValues<Positioning>().Select(_ => "---")) + " | --- | --- |\n");
        foreach (var (name, items) in Packs)
        foreach (var place in items.Length == 0 ? new[] { ItemPlace.Map } : Enum.GetValues<ItemPlace>())
        {
            var rates = new List<double>();
            double used = 0;
            foreach (var policy in Enum.GetValues<Positioning>())
            {
                var jobs = Enumerable.Range(0, options.Runs)
                    .Select(run => (Func<(bool Won, int Used)>)(() => Fight(deck, fights, new GreedyPlayer(policy, options.MaxPlays), options.StartHp, items, place, Runner.SeedFor(options.Seed, "items", "chain", run))))
                    .ToList();
                var done = Bench.RunAll(jobs, options.Threads);
                rates.Add(100.0 * done.Count(d => d.Won) / options.Runs);
                used += done.Average(d => d.Used);
            }
            text.Append(CultureInfo.InvariantCulture, $"| {name} | {place} | {string.Join(" | ", rates.Select(Text))} | {Text(rates.Average())} | {Text(used / rates.Count)} |\n");
        }
        return text.ToString();
    }

    private static string Text(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);

    private static (bool Won, int Used) Fight(SimDeck deck, IReadOnlyList<LayerFight> fights, GreedyPlayer player, int startHp, BattleItem[] pack, ItemPlace place, int seed)
    {
        IReadOnlyList<BattleItem> items = pack;
        int hp = startHp;
        int? stamina = null;
        for (int i = 0; i < fights.Count; i++)
        {
            int max = fights[i].MaxStamina;
            items = items.Where(item => !UseOnMap(item, max, ref hp, ref stamina)).ToList();
            var setup = LayerBench.Setup(deck, fights[i], hp, stamina) with { Items = place == ItemPlace.Battle ? items : Array.Empty<BattleItem>() };
            var (record, final) = Runner.Fight(deck, setup, player, unchecked(seed + i * 7919), wantsItem: WantsItem);
            if (place == ItemPlace.Battle) items = final.Items;
            if (!record.Won) return (false, pack.Length - items.Count);
            (hp, int left) = Chain.Carry(final);
            stamina = left;
        }
        return (true, pack.Length - items.Count);
    }

    /// <summary>Between fights: a herb once none of it is wasted, water at stamina 4 or less (as LayerRun.Sim does).</summary>
    private static bool UseOnMap(BattleItem item, int maxStamina, ref int hp, ref int? stamina)
    {
        int heal = Constants.PlayerMaxHp * item.Amount / 100;
        if (item.Kind == BattleItemKind.Heal && hp + heal <= Constants.PlayerMaxHp)
        {
            hp += heal;
            return true;
        }
        if (item.Kind == BattleItemKind.Stamina && stamina is <= 4)
        {
            stamina = maxStamina;
            return true;
        }
        return false;
    }

    /// <summary>
    /// The item to use before the next card, or null. A herb at half HP or below, water once no card in the hand that
    /// reaches can be paid for, 強化 before an attack of power 12 or more, 威圧 when it spares 3 HP or more
    /// of what the shown omens would take and the move when it spares 6.
    /// </summary>
    public static (int Index, int Direction)? WantsItem(BattleState state)
    {
        for (int i = 0; i < state.Items.Count; i++)
        {
            foreach (int direction in state.Items[i].Kind == BattleItemKind.Move ? new[] { -1, 1 } : new[] { 1 })
            {
                if (TurnLoop.CanUseItem(state, i, direction) != ItemRefusal.None) continue;
                bool wanted = state.Items[i].Kind switch
                {
                    BattleItemKind.Heal => state.Player.Hp * 2 <= state.Player.MaxHp,
                    BattleItemKind.Stamina => state.Player.Stamina <= 2 && Strikes(state).Any() && !Strikes(state).Any(c => c.Def.Cost <= state.Player.Stamina),
                    BattleItemKind.Empower => !state.Player.Statuses.Has(StatusKind.Empower)
                        && Strikes(state).Any(c => c.Def.Cost <= state.Player.Stamina && c.Def.Face.Power >= 12),
                    _ => GreedyPlayer.Incoming(state) - GreedyPlayer.Incoming(TurnLoop.UseItem(state, i, direction).State) >= (state.Items[i].Kind == BattleItemKind.Daunt ? 3 : 6),
                };
                if (wanted) return (i, direction);
            }
        }
        return null;
    }

    private static IEnumerable<CardInstance> Strikes(BattleState state) =>
        state.Hand.Where(c => GreedyPlayer.AimsAndReaches(state, c.Def));
}
