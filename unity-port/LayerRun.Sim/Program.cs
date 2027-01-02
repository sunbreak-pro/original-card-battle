using System.Globalization;
using System.Text;
using BattleCore;
using BattleCore.Sim;
using Depiction.Bridge;
using DungeonContent;
using DungeonCore;
using Exploration;
using Exploration.Bridge;
using InheritanceCore;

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

/// <summary>What a won fight grows (RunStart.PicksGrowth).</summary>
public enum Growth
{
    /// <summary>The rule before the pick: every card played takes its 刻み, and a card is learned when the reward deals one.</summary>
    Ticks,

    /// <summary>The best card of the fight goes up, every time.</summary>
    Raise,

    /// <summary>A new card while there is one.</summary>
    Learn,

    /// <summary>One, then the other.</summary>
    Turns,
}

public enum End
{
    Cleared,
    FellBeforeBoss,
    FellToBoss,
    Stalled,
}

public sealed record Walked(End End, int Fights, int HpAtBoss, int HpLeft, int Learned, int Moves, IReadOnlyList<int> StaminaIn, IReadOnlyList<int> HpTaken, bool TimeUp = false, int Raised = 0);

/// <summary>
/// dotnet run --project LayerRun.Sim -- [--runs N] [--seed N] [--items | --growth | --dives | --stay] [--calendar]: the share of first lives (starter deck, nothing carried)
/// that reach and beat layer 1's boss, by route and by <see cref="Positioning"/>. The choices off the battlefield are
/// fixed: rest at a rest node, accept every event, take the first card offered, eat a 薬草 once it is not wasted and
/// drink 忘れ水 at stamina 4 or less. In battle the consumables are used by <see cref="ItemBench.WantsItem"/>.
/// --items: instead, one policy (Neutral), a row per pack carried from the start, used on the map only and in battle too.
/// --growth: what a win grows and what a move costs. --dives: one explorer going down again and again, by what the 大鹿の証 buys.
/// --stay: going for the boss at once against looking round first. --calendar: any of them by the rules before each layer's day and night.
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
        bool packs = args.Contains("--items"), growth = args.Contains("--growth"), dives = args.Contains("--dives"), stay = args.Contains("--stay");
        DayAndNight = !args.Contains("--calendar");
        args = args.Where(a => a is not ("--items" or "--growth" or "--dives" or "--calendar" or "--stay")).ToArray();
        for (int i = 0; i < args.Length; i += 2)
        {
            if (i + 1 >= args.Length || !int.TryParse(args[i + 1], out int value) || value < 1 || args[i] is not ("--runs" or "--seed"))
            {
                Console.Error.WriteLine("usage: LayerRun.Sim [--runs N] [--seed N] [--items | --growth | --dives | --stay] [--calendar]");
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

        if (dives)
        {
            WriteDives(runs, seed);
            return 0;
        }

        if (stay)
        {
            WriteStay(runs, seed);
            return 0;
        }

        if (growth)
        {
            WriteGrowth(runs, seed);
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

    /// <summary>battle_core_v4.md §3.2's table: what is picked after every win, against the 刻み that raised every card played.</summary>
    private static void WriteGrowth(int runs, int seed)
    {
        Console.Write("| after a win | moves take stamina | policy | cleared % | blind: cleared % | median fights | median moves | median stamina before a fight | median HP a fight takes |\n| --- | --- | --- | --- | --- | --- | --- | --- | --- |\n");
        foreach ((Growth growth, bool tire) in new[] { (Growth.Ticks, false), (Growth.Raise, false), (Growth.Ticks, true), (Growth.Raise, true), (Growth.Learn, true), (Growth.Turns, true) })
        foreach (Positioning policy in new[] { Positioning.Neutral, Positioning.Away })
        {
            Walked[] Go(Route route)
            {
                var walks = new Walked[runs];
                Parallel.For(0, runs, i => walks[i] = Walk(unchecked((ulong)(seed * 1_000_003L + i)), route, new GreedyPlayer(policy), null, true, growth, tire));
                return walks;
            }
            string Cleared(Walked[] walks) => Text(100.0 * walks.Count(w => w.End == End.Cleared) / runs);
            Walked[] known = Go(Route.Fight), blind = Go(Route.Blind);
            Console.Write($"| {growth} | {(tire ? "yes" : "no")} | {policy} | {Cleared(known)} | {Cleared(blind)} | {Median(blind, w => w.Fights)} | {Median(blind, w => w.Moves)} | " +
                $"{Text(Criteria.Median(blind.SelectMany(w => w.StaminaIn)))} | {Text(Criteria.Median(blind.SelectMany(w => w.HpTaken)))} |\n");
        }
    }

    /// <summary>
    /// dungeon_exploration_v4.md §7.10's table: the 段 stay from one dive to the next, and the stag's 証 is exchanged before
    /// the dive after its first defeat. The deck stays the starter's, so what a learned card would add later is not counted.
    /// </summary>
    private static void WriteDives(int runs, int seed)
    {
        const int Dives = 5;
        Console.Write($"| 証 for | policy | {string.Join(" | ", Enumerable.Range(1, Dives).Select(d => "dive " + d))} |\n| --- | --- |{string.Concat(Enumerable.Repeat(" --- |", Dives))}\n");
        foreach (Positioning policy in new[] { Positioning.Neutral, Positioning.Away })
        foreach (ProofUse? use in new ProofUse?[] { null, ProofUse.MaxHp, ProofUse.MaxStamina })
        {
            var won = new int[Dives];
            Parallel.For(0, runs, i =>
            {
                var carry = new Carried();
                for (int d = 0; d < Dives; d++)
                {
                    Walked w = Walk(unchecked((ulong)((seed + d) * 1_000_003L + i)), Route.Blind, new GreedyPlayer(policy), carry: carry);
                    if (w.End != End.Cleared) continue;
                    Interlocked.Increment(ref won[d]);
                    if (carry.Proofs.Count == 0 && use.HasValue) carry.Proofs.Add(new BossProof("vine_crown_stag", use));
                }
            });
            Console.Write($"| {use?.ToString() ?? "—"} | {policy} | {string.Join(" | ", won.Select(n => Text(100.0 * n / runs)))} |\n");
        }
    }

    /// <summary>dungeon_exploration_v4.md §3.5's table: what staying on the layer until a day is worth, against going for the boss at once.</summary>
    private static void WriteStay(int runs, int seed)
    {
        Console.Write("| looks round until | policy | cleared % | fell before the boss % | the time ran out % | median fights | median moves | median 段 raised | median cards learned | median HP at the boss |\n| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |\n");
        foreach (int until in new[] { 0, 2, 3, 4 })
        foreach (Positioning policy in new[] { Positioning.Neutral, Positioning.Away })
        {
            var walks = new Walked[runs];
            Parallel.For(0, runs, i => walks[i] = Walk(unchecked((ulong)(seed * 1_000_003L + i)), Route.Blind, new GreedyPlayer(policy), stayUntil: until));
            string Share(Func<Walked, bool> of) => Text(100.0 * walks.Count(of) / runs);
            Console.Write($"| {(until == 0 ? "the boss at once" : until > LayerClock.UsualDays ? "the time runs out" : "day " + until)} | {policy} | {Share(w => w.End == End.Cleared)} | {Share(w => w.End == End.FellBeforeBoss)} | {Share(w => w.TimeUp)} | " +
                $"{Median(walks, w => w.Fights)} | {Median(walks, w => w.Moves)} | {Median(walks, w => w.Raised)} | {Median(walks, w => w.Learned)} | {Median(walks.Where(w => w.HpAtBoss > 0).ToList(), w => w.HpAtBoss)} |\n");
        }
    }

    /// <summary>What one explorer brings into the next dive.</summary>
    private sealed class Carried
    {
        public List<CardMastery> Mastery = new();
        public readonly List<BossProof> Proofs = new();

        /// <summary>The layer's wood as it stands when the explorer wakes again.</summary>
        public WoodRecord Wood;
    }

    /// <summary>--calendar plays the rules before each layer's day and night (RunStart.DayAndNight).</summary>
    private static bool DayAndNight = true;

    private static string Text(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);

    private static string Median(IReadOnlyCollection<Walked> walks, Func<Walked, int> of) =>
        walks.Count == 0 ? "—" : Text(Criteria.Median(walks.Select(of)));

    private static Walked Walk(ulong seed, Route route, GreedyPlayer player, string[] pack = null, bool inBattle = true, Growth growth = Growth.Turns, bool tire = true, Carried carry = null, int stayUntil = 0)
    {
        int maxHp = RunStart.DefaultMaxHp + BossProofs.MaxHpOf(carry?.Proofs), maxStamina = StaminaRules.BaseMaxStamina + BossProofs.MaxStaminaOf(carry?.Proofs);
        var ex = new Expedition(new RunStart { Seed = seed, MaxHp = maxHp, Hp = maxHp, Stamina = maxStamina, BaseMaxStamina = maxStamina, Loadout = new RunLoadout(null, (pack ?? Array.Empty<string>()).Select(TrialItems.Consumable).ToList(), RunLoadout.ToolSlots, true), MapFor = (profile, layerSeed) => WildMap.Of(profile, layerSeed, carry?.Wood), MovesTire = tire, PicksGrowth = growth != Growth.Ticks, DayAndNight = DayAndNight }, null, null, null, null, new ExpeditionOptions { Trial = true, StartMastery = carry?.Mastery });
        ExplorationSession s = ex.Session;
        int owned = ex.Owned.Count, fights = 0, hpAtBoss = 0, moves = 0, won = 0, raised = 0;
        var staminaIn = new List<int>();
        var hpTaken = new List<int>();
        for (int guard = 0; guard < 500; guard++)
        {
            ExplorationState state = s.State;
            Walked Done(End end)
            {
                if (carry != null) carry.Mastery = ex.Mastery.Records?.Values.ToList() ?? carry.Mastery;
                if (carry != null) carry.Wood = state.Map.Record.AfterFall(seed);
                return new Walked(end, fights, hpAtBoss, state.Hp, ex.Owned.Count - owned, moves, staminaIn, hpTaken, state.Clock?.IsOver == true, raised);
            }

            if (s.HasPendingBattle)
            {
                bool boss = state.Map.Node(s.PendingBattleNode).Kind == NodeKind.Boss;
                if (boss) hpAtBoss = state.Hp;
                staminaIn.Add(state.Stamina);
                EncounterBattle battle = ex.StartEncounter();
                while (!battle.Over)
                {
                    fights++;
                    if (!Fight(battle, player, inBattle)) return Done(End.Stalled);
                }
                ex.Return();
                hpTaken.Add(state.Hp - s.State.Hp);
                state = s.State;
                if (!battle.Won) return Done(boss ? End.FellToBoss : End.FellBeforeBoss);
                if (boss) return Done(End.Cleared);
                continue;
            }
            if (ex.Raises.Count > 0 && (growth == Growth.Raise || growth == Growth.Turns && won % 2 == 0 || ex.Offer.Count == 0))
            {
                ex.Raise(ex.Raises[0].CardId);
                raised++;
                won++;
                continue;
            }
            if (ex.Offer.Count > 0) { ex.Learn(ex.Offer[0]); won++; continue; }
            if (ex.PendingResult != null) { ex.CloseResult(); continue; }
            if (s.HasPendingStep) { s.Act(ScreenAction.ConfirmStep); continue; }
            if (s.HasPendingEvent) { if (!s.Act(ScreenAction.AcceptEvent)) s.Act(ScreenAction.DeclineEvent); continue; }
            if (s.HasPendingFound) { if (!s.Act(ScreenAction.TakeFound, "0")) s.Act(ScreenAction.LeaveFound); continue; }
            if (s.HasPendingSurvey) { s.Act(ScreenAction.ChooseSurvey, s.SurveyChoices[0]); continue; }
            if (s.TrainingWaiting) { s.PutOffTraining(); continue; }
            if (state.IsOver) return Done(End.FellBeforeBoss);
            if (UseItem(s)) continue;
            moves++;
            if (!s.Step(s.DoorNode >= 0 ? s.DoorNode : route == Route.Blind ? NextBlind(s, state.Clock?.Day < stayUntil) : Next(state.Map, state.CurrentNodeId, route, seed))) throw new InvalidOperationException($"seed {seed}: the step was refused");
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
    private static int NextBlind(ExplorationSession s, bool stays)
    {
        LayerMap map = s.State.Map;
        WildPlace boss = map.Wood.Places[^1];
        int Off(int id) { WildPlace p = map.Wood.Place(id); return Math.Abs(p.CellX - boss.CellX) + Math.Abs(p.CellY - boss.CellY); }
        var from = new Dictionary<int, int> { [s.State.CurrentNodeId] = -1 };
        var open = new Queue<int>(from.Keys);
        while (open.Count > 0)
        {
            int at = open.Dequeue();
            var next = map.Reach(at).Where(n => !from.ContainsKey(n) && !(stays && n == map.BossId)).OrderBy(Off).ThenBy(n => n).ToList();
            int fresh = next.FirstOrDefault(n => !s.State.HasResolved(n), -1);
            if (fresh >= 0)
            {
                if (from[at] < 0) return fresh;
                while (from[from[at]] >= 0) at = from[at];
                return at;
            }
            foreach (int n in next) { from[n] = at; open.Enqueue(n); }
        }
        return stays ? NextBlind(s, false) : throw new InvalidOperationException("nowhere left to go");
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
