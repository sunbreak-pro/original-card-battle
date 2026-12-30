using System.Globalization;
using System.Text;
using BattleCore;
using BattleCore.Sim;
using Depiction.Bridge;
using DungeonContent;
using DungeonCore;
using Exploration;
using Exploration.Bridge;

namespace LayerRun.Sim;

/// <summary>How the walk picks its way to the boss.</summary>
public enum Route
{
    /// <summary>The way with the fewest fights, rests before events.</summary>
    Avoid,

    /// <summary>The way with the most normal fights, the elite avoided: cards and consumables are taken over HP.</summary>
    Fight,

    /// <summary>As <see cref="Fight"/>, through the elite when a way down holds it.</summary>
    Elite,

    /// <summary>With no knowledge of the wood: the nearest place not entered yet on the boss's side, back again when a path ends.</summary>
    Blind,
}

public enum End
{
    Cleared,
    FellBeforeBoss,
    FellToBoss,
    Stalled,
}

public sealed record Walked(End End, int Fights, int HpAtBoss, int HpLeft, int Learned);

/// <summary>
/// dotnet run --project LayerRun.Sim -- [--runs N] [--seed N] [--items]: the share of first lives (starter deck, nothing carried)
/// that reach and beat layer 1's boss, by route and by <see cref="Positioning"/>. The choices off the battlefield are
/// fixed: rest at a rest node, accept every event, take the first card offered, eat a 薬草 once it is not wasted and
/// drink 忘れ水 at stamina 4 or less. In battle the consumables are used by <see cref="ItemBench.WantsItem"/>.
/// --items: instead, one policy (Neutral), a row per pack carried from the start, used on the map only and in battle too.
/// </summary>
public static class Program
{
    private const string Herb = "yakuso";
    private const string Water = "wasuremizu";
    private const string Meat = "koi_hoshiniku";

    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        int runs = 200, seed = 1;
        bool packs = args.Contains("--items");
        args = args.Where(a => a != "--items").ToArray();
        for (int i = 0; i < args.Length; i += 2)
        {
            if (i + 1 >= args.Length || !int.TryParse(args[i + 1], out int value) || value < 1 || args[i] is not ("--runs" or "--seed"))
            {
                Console.Error.WriteLine("usage: LayerRun.Sim [--runs N] [--seed N] [--items]");
                return 2;
            }
            if (args[i] == "--runs") runs = value;
            else seed = value;
        }

        if (packs)
        {
            WritePacks(runs, seed);
            return 0;
        }

        Console.Write($"first layer walked whole, starter deck, seed {seed}, {runs} runs per row\n\n");
        Console.Write("| route | policy | cleared % | fell before the boss % | fell to the boss % | stalled % | median fights | median HP at the boss | median HP left when cleared | median cards learned |\n");
        Console.Write("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |\n");
        foreach (Route route in Enum.GetValues<Route>())
        foreach (Positioning policy in Enum.GetValues<Positioning>())
        {
            var walks = new Walked[runs];
            Parallel.For(0, runs, i => walks[i] = Walk(unchecked((ulong)(seed * 1_000_003L + i)), route, new GreedyPlayer(policy)));
            string Share(End end) => Text(100.0 * walks.Count(w => w.End == end) / runs);
            var atBoss = walks.Where(w => w.HpAtBoss > 0).ToList();
            var cleared = walks.Where(w => w.End == End.Cleared).ToList();
            Console.Write($"| {route} | {policy} | {Share(End.Cleared)} | {Share(End.FellBeforeBoss)} | {Share(End.FellToBoss)} | {Share(End.Stalled)} | " +
                $"{Median(walks, w => w.Fights)} | {Median(atBoss, w => w.HpAtBoss)} | {Median(cleared, w => w.HpLeft)} | {Median(walks, w => w.Learned)} |\n");
        }
        return 0;
    }

    /// <summary>tools_and_consumables_v4.md §9's table.</summary>
    private static void WritePacks(int runs, int seed)
    {
        // On a wood every way down costs the same, so the three planned routes read alike: one of them and the blind walk are enough.
        var routes = new[] { Route.Fight, Route.Blind };
        Console.Write($"| carried | used | {string.Join(" | ", routes)} |\n");
        var packs = new[] { Array.Empty<string>() }.Concat(ItemCatalogue.Consumables
            .Where(c => c.BattleLine != null).Select(c => Enumerable.Repeat(c.Id, RunLoadout.ConsumableSlots).ToArray()))
            .Append(new[] { Herb, Herb, Water });
        foreach (string[] pack in packs)
        foreach (bool inBattle in new[] { false, true })
        {
            var cells = routes.Select(route =>
            {
                int won = 0;
                Parallel.For(0, runs, i =>
                {
                    Walked w = Walk(unchecked((ulong)(seed * 1_000_003L + i)), route, new GreedyPlayer(Positioning.Neutral), pack, inBattle);
                    if (w.End == End.Cleared) Interlocked.Increment(ref won);
                });
                return Text(100.0 * won / runs);
            });
            Console.Write($"| {(pack.Length == 0 ? "—" : string.Join(" ", pack))} | {(inBattle ? "battle too" : "map only")} | {string.Join(" | ", cells)} |\n");
        }
    }

    private static string Text(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);

    private static string Median(IReadOnlyCollection<Walked> walks, Func<Walked, int> of) =>
        walks.Count == 0 ? "—" : Text(Criteria.Median(walks.Select(of)));

    private static Walked Walk(ulong seed, Route route, GreedyPlayer player, string[] pack = null, bool inBattle = true)
    {
        var ex = new Expedition(new RunStart { Seed = seed, Loadout = new RunLoadout(null, (pack ?? Array.Empty<string>()).Select(TrialItems.Consumable).ToList(), RunLoadout.ToolSlots, true), MapFor = (profile, layerSeed) => WildMap.Has(profile.Layer) ? WildMap.Of(profile.Layer, layerSeed) : MapGenerator.Generate(profile.MapSpec, layerSeed) }, null, null, null, null, new ExpeditionOptions { Trial = true });
        ExplorationSession s = ex.Session;
        int owned = ex.Owned.Count, fights = 0, hpAtBoss = 0;
        for (int guard = 0; guard < 500; guard++)
        {
            ExplorationState state = s.State;
            Walked Done(End end) => new Walked(end, fights, hpAtBoss, state.Hp, ex.Owned.Count - owned);

            if (s.HasPendingBattle)
            {
                bool boss = state.Map.Node(s.PendingBattleNode).Kind == NodeKind.Boss;
                if (boss) hpAtBoss = state.Hp;
                EncounterBattle battle = ex.StartEncounter();
                while (!battle.Over)
                {
                    fights++;
                    if (!Fight(battle, player, inBattle)) return Done(End.Stalled);
                }
                bool won = battle.Won;
                ex.Return();
                state = s.State;
                if (!won) return Done(boss ? End.FellToBoss : End.FellBeforeBoss);
                if (boss) return Done(End.Cleared);
                continue;
            }
            if (ex.Offer.Count > 0) { ex.Learn(ex.Offer[0]); continue; }
            if (ex.PendingResult != null) { ex.CloseResult(); continue; }
            if (s.HasPendingStep) { s.Act(ScreenAction.ConfirmStep); continue; }
            if (s.HasPendingEvent) { if (!s.Act(ScreenAction.AcceptEvent)) s.Act(ScreenAction.DeclineEvent); continue; }
            if (s.HasPendingFound) { if (!s.Act(ScreenAction.TakeFound, "0")) s.Act(ScreenAction.LeaveFound); continue; }
            if (s.HasPendingSurvey) { s.Act(ScreenAction.ChooseSurvey, s.SurveyChoices[0]); continue; }
            if (s.TrainingWaiting) { s.PutOffTraining(); continue; }
            if (state.IsOver) return Done(End.FellBeforeBoss);
            if (UseItem(s)) continue;
            if (!s.Step(s.DoorNode >= 0 ? s.DoorNode : route == Route.Blind ? NextBlind(s) : Next(state.Map, state.CurrentNodeId, route, seed))) throw new InvalidOperationException($"seed {seed}: the step was refused");
        }
        throw new InvalidOperationException($"seed {seed}: the walk did not end");
    }

    private static bool UseItem(ExplorationSession s)
    {
        ExplorationState state = s.State;
        for (int i = 0; i < state.Loadout.Consumables.Count; i++)
        {
            bool wanted = state.Loadout.Consumables[i].Id switch
            {
                Herb => state.Hp <= state.MaxHp * 80 / 100,
                Water => state.Stamina <= 4,
                Meat => true,
                _ => false,
            };
            if (wanted && s.CanUseSlot(i) && s.UseConsumable(i)) return true;
        }
        return false;
    }

    /// <summary>The next node of the cheapest way down to the boss (each node's cost by <see cref="Cost"/>). On a wood every way costs the same, so the seed picks one.</summary>
    private static int Next(LayerMap map, int from, Route route, ulong seed)
    {
        var best = new Dictionary<int, double>();
        double Down(int id)
        {
            if (best.TryGetValue(id, out double known)) return known;
            var next = Below(map, id);
            return best[id] = Cost(map.Node(id).Kind, route) + (next.Count > 0 ? next.Min(Down) : map.Node(id).Kind == NodeKind.Boss ? 0 : DeadEnd);
        }
        if (Down(from) >= DeadEnd / 2) return TowardBoss(map, from); // a path fell shut ahead
        return Below(map, from).OrderBy(Down).ThenBy(id => map.IsWild ? (seed + 1) * (ulong)(id + 1) % 31 : 0).ThenBy(id => id).First();
    }

    /// <summary>As a first walk goes: toward the boss's side, the nearest way not entered yet, turning back when a path ends.</summary>
    private static int NextBlind(ExplorationSession s)
    {
        LayerMap map = s.State.Map;
        WildPlace boss = map.Wood.Places[^1];
        int Off(int id) { WildPlace p = map.Wood.Place(id); return Math.Abs(p.CellX - boss.CellX) + Math.Abs(p.CellY - boss.CellY); }
        var from = new Dictionary<int, int> { [s.State.CurrentNodeId] = -1 };
        var open = new Queue<int>(from.Keys);
        while (open.Count > 0)
        {
            int at = open.Dequeue();
            var next = map.Neighbours(at).Where(n => !from.ContainsKey(n)).OrderBy(Off).ThenBy(n => n).ToList();
            int fresh = next.FirstOrDefault(n => !s.State.HasResolved(n), -1);
            if (fresh >= 0)
            {
                if (from[at] < 0) return fresh;
                while (from[from[at]] >= 0) at = from[at];
                return at;
            }
            foreach (int n in next) { from[n] = at; open.Enqueue(n); }
        }
        throw new InvalidOperationException("nowhere left to go");
    }

    private static int TowardBoss(LayerMap map, int from)
    {
        var next = new Dictionary<int, int> { [map.Nodes.Single(n => n.Kind == NodeKind.Boss).Id] = -1 };
        var open = new Queue<int>(next.Keys);
        while (!next.ContainsKey(from))
        {
            int at = open.Dequeue();
            foreach (int n in map.Neighbours(at))
                if (next.TryAdd(n, at)) open.Enqueue(n);
        }
        return next[from];
    }

    private const double DeadEnd = 1000;

    private static List<int> Below(LayerMap map, int id) =>
        map.Successors(id).Where(n => map.Node(n).Row > map.Node(id).Row).ToList();

    private static double Cost(NodeKind kind, Route route) => kind switch
    {
        NodeKind.Rest => -1,
        NodeKind.Battle => route == Route.Avoid ? 5 : -2,
        NodeKind.Elite => route == Route.Elite ? -20 : 20,
        _ => 0,
    };

    /// <summary>The next fight of the encounter, played on the core as <see cref="Runner"/> does. False when it stalls.</summary>
    private static bool Fight(EncounterBattle battle, GreedyPlayer player, bool inBattle)
    {
        BattleLaunch launch = battle.NextLaunch();
        var source = battle.StartNext();
        BattleState state = source.State;
        var history = new List<BattleEvent>(source.History);
        var rng = new BattleCore.SeededRng(unchecked(launch.Seed * 31 + 7));
        void Take(StepResult step)
        {
            history.AddRange(step.Events);
            state = step.State;
        }

        while (state.Result == GameResult.Ongoing)
        {
            if (state.Turn >= Runner.TurnLimit) return false;
            Take(TurnLoop.BeginPlayerTurn(state, rng));
            if (state.Result != GameResult.Ongoing) break;
            int step = player.ChooseFreeStep(state);
            if (step != 0) Take(TurnLoop.TakeFreeStep(state, step));
            for (int played = 0; state.Result == GameResult.Ongoing; played++)
            {
                while (inBattle && state.Items.Count > 0 && ItemBench.WantsItem(state) is { } use)
                    Take(TurnLoop.UseItem(state, use.Index, use.Direction));
                Choice choice = player.Choose(state, played);
                if (choice == null) break;
                Take(TurnLoop.PlayCard(state, choice.InstanceId, rng, choice.Target));
            }
            if (state.Result == GameResult.Ongoing) Take(TurnLoop.EndTurn(state, rng));
        }
        battle.Finish(state, history);
        return true;
    }
}
