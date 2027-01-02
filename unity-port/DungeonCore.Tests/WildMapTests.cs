using System.Collections.Generic;
using System.Linq;
using DungeonCore;

namespace DungeonCore.Tests;

public class WildMapTests
{
    private static readonly IReadOnlyList<WildStep> None = new WildStep[0];

    /// <summary>A place on its own, for the rules that read no map.</summary>
    private static WildPlace Place(WildQuarter quarter = WildQuarter.Middle, int row = 3) => new(9, row, quarter, false, 3, 1, 0f, 0f, 9);

    private static IEnumerable<Wood> Woods(int count = 400) => Enumerable.Range(0, count).Select(i => Wood.Grow((ulong)i * 7919 + 3));

    private static WildStep Fight(int id, params string[] enemies) => new(id, NodeKind.Battle, Enemies: enemies);

    private static WildStep Met(int id, EventKind kind, bool accepted = true) => new(id, NodeKind.Event, kind, accepted);

    [Test]
    public void OneSeedGrowsOneWood()
    {
        Wood a = Wood.Grow(5), b = Wood.Grow(5), other = Wood.Grow(6);
        Assert.That(a.Places, Is.EqualTo(b.Places));
        Assert.That(a.Paths, Is.EqualTo(b.Paths));
        Assert.That(a.Places, Is.Not.EqualTo(other.Places));
    }

    [Test]
    public void LivesThatFollowEachOtherWalkDifferentWoods()
    {
        var woods = Enumerable.Range(0, 300).Select(life => Wood.Grow(unchecked((ulong)life * SeededRng.Gamma + 1)))
            .Select(w => string.Join(",", w.Places.Select(p => (p.CellX, p.CellY, p.Mark)))).ToList();
        Assert.That(woods, Is.Unique);
    }

    // a small deep layer, layer 1's, and a wood with more places than there are landmarks
    [TestCase(5, 3, 11, 4, 1, 1, 1)]
    [TestCase(5, 5, 15, 5, 2, 2, 1)]
    [TestCase(7, 5, 21, 6, 3, 3, 2)]
    [TestCase(9, 7, 33, 8, 4, 3, 2)]
    public void ALayersPlanSizesItsWood(int columns, int rows, int places, int bossRow, int water, int stones, int grass)
    {
        var plan = new WoodPlan(columns, rows, places, bossRow, water, stones, grass);
        for (ulong seed = 1; seed <= 60; seed++)
        {
            Wood wood = Wood.Grow(plan, seed);
            Assert.That(wood.Places, Has.Count.EqualTo(places));
            Assert.That(wood.Places.Select(p => (p.CellX, p.CellY)), Is.Unique);
            Assert.That(wood.Places.All(p => p.CellX >= 0 && p.CellX < columns && p.CellY >= 0 && p.CellY < rows), Is.True);
            Assert.That(wood.Places[places - 1], Has.Property("Row").EqualTo(bossRow).And.Property("Mark").EqualTo(Wood.BossMark));
            Assert.That(wood.Places.Count(p => p.Mark == Wood.GraveMark), Is.EqualTo(1));
            Assert.That(wood.Places.Count(p => p.Scene == EventKind.Spring), Is.LessThanOrEqualTo(water));
        }
    }

    [Test]
    public void EveryPicturesPlanGrows_OnItsOwnLand([Range(1, 7)] int picture)
    {
        WoodPlan plan = WoodPlan.OfPicture(picture);
        for (ulong seed = 0; seed < 300; seed++)
        {
            Wood wood = Wood.Grow(plan, seed);
            Assert.That(wood.Places, Has.Count.EqualTo(plan.PlaceCount));
            Assert.That(wood.Places.All(p => plan.HasCell(p.CellX, p.CellY)), Is.True);
            foreach (WildPath path in wood.Paths)
            {
                WildPlace a = wood.Place(path.From), b = wood.Place(path.To);
                Assert.That(plan.CanJoin((a.CellX, a.CellY), (b.CellX, b.CellY)), Is.True, $"seed {seed}: rock between {a} and {b}");
            }
            Assert.That(wood.Places.Count(p => p.Mark == Wood.ShrineMark), Is.EqualTo(1));
            Assert.That(wood.Place(wood.TracePlace), Has.Property("Mark").EqualTo(Wood.GraveMark).And.Property("DeadEnd").EqualTo(!plan.IsLine));
            if (plan.HasCarving) Assert.That(wood.Places.Count(p => p.Mark == Wood.CarvingMark), Is.EqualTo(1));
            if (plan.Water == 0) Assert.That(wood.Places.Any(p => p.Scene == EventKind.Spring || p.Drawn == EventKind.Spring), Is.False);
        }
    }

    [Test]
    public void LayerSevenIsOneRoad_WithTheSameStopsInEveryLife([Values(Region.Dragon, Region.Parasite, Region.Ghost)] Region region)
    {
        LayerProfile layer = Lair.Of(Lair.KingLayer, region);
        var pictures = new HashSet<int>();
        for (ulong seed = 0; seed < 50; seed++)
        {
            LayerMap map = WildMap.Of(layer, seed);
            Wood road = map.Wood!;
            Assert.That(road.Paths, Is.EqualTo(Enumerable.Range(0, 5).Select(i => new WildPath(i, i + 1))));
            Assert.That(road.Places.Select(p => p.Scene), Is.EqualTo(new EventKind?[] { null, EventKind.HeavyChest, null, EventKind.StrangeMeal, EventKind.Shrine, null }));
            Assert.That(map.Nodes.Select(n => n.Kind), Is.EqualTo(new[] { NodeKind.Battle, NodeKind.Unknown, NodeKind.Unknown, NodeKind.Unknown, NodeKind.Unknown, NodeKind.Boss }));
            Assert.That(road.Places.SelectMany(p => road.CutsFrom(p.Id)), Is.Empty);
            for (int at = 0; at < 5; at++)
                Assert.That(WildRules.DrawShut(map, at, Enumerable.Range(0, at + 1).ToList(), new SeededRng(seed)), Is.Null, "a shut road would lead nowhere");
            pictures.UnionWith(road.Places.Select(p => p.Mark));
        }
        Assert.That(pictures, Has.Count.EqualTo(9), "three chests and two meals take turns");
        Assert.That(WildMap.Of(layer, 3, trace: true).Node(2).Kind, Is.EqualTo(NodeKind.Trace));
    }

    [Test]
    public void ADeeperPictureHoldsFewerPlaces()
    {
        int[] places = Enumerable.Range(1, Lair.BackdropCount).Select(p => WoodPlan.OfPicture(p).PlaceCount).ToArray();
        Assert.That(places, Is.Ordered.Descending);
        Assert.That(places, Is.Unique);
    }

    [Test]
    public void ARecordOfAnotherRegionsPictureIsLeftAside()
    {
        LayerProfile dragon = Lair.Of(3, Region.Dragon), ghost = Lair.Of(3, Region.Ghost);
        WoodRecord walked = WildMap.Of(dragon, 7).Remember(1).Record!;
        Assert.That(WildMap.Of(dragon, 8, walked).Wood!.Seed, Is.EqualTo(7UL));
        Assert.That(WildMap.Of(ghost, 8, walked).Wood!.Seed, Is.EqualTo(8UL));
        Assert.That(WildMap.Of(ghost, 8, walked).Record!.Seen, Is.Empty);
    }

    [Test]
    public void EveryWoodOpensFourWaysAndHidesOneBossSixDaysOff()
    {
        foreach (Wood wood in Woods())
        {
            Assert.That(wood.Places.Select(p => p.Id), Is.EqualTo(Enumerable.Range(0, WoodPlan.First.PlaceCount)));
            Assert.That(wood.Places.Select(p => (p.CellX, p.CellY)), Is.Unique);
            Assert.That(wood.Places.Select(p => p.Mark), Is.Unique);
            Assert.That(wood.Places.Select(p => p.Mark), Has.All.InRange(0, Wood.MarkCount - 1));
            Assert.That(wood.Places.Where(p => p.Row == WoodPlan.First.BossRow).Select(p => (p.Id, p.Mark)), Is.EqualTo(new[] { (WoodPlan.First.PlaceCount - 1, Wood.BossMark) }));
            Assert.That(wood.Paths.Where(p => p.From == 0).Select(p => wood.WayTo(0, p.To)), Is.EquivalentTo(System.Enum.GetValues<WildWay>()));
            foreach (WildPath p in wood.Paths) Assert.That(wood.Place(p.To).Row, Is.EqualTo(wood.Place(p.From).Row + 1));
            foreach (WildPlace p in wood.Places)
                Assert.That(p.Id < WoodPlan.First.PlaceCount - 1 && wood.Paths.Count(e => e.From == p.Id || e.To == p.Id) == 1, Is.EqualTo(p.DeadEnd));
            Assert.That(wood.Places.Count(p => p.DeadEnd), Is.InRange(2, 6));
            Assert.That(wood.Place(wood.TracePlace).DeadEnd, Is.True);
            Assert.That(wood.Place(wood.TracePlace).Mark, Is.EqualTo(Wood.GraveMark));
        }
    }

    [Test]
    public void ScenesStandApart_OneNextToTheEntry_AndHideTheirOwnEventOnce()
    {
        var met = new HashSet<EventKind>();
        foreach (Wood wood in Woods())
        {
            var scenes = wood.Places.Where(p => p.Scene != null).ToList();
            Assert.That(scenes.Count, Is.InRange(5, 9), $"seed {wood.Seed}");
            Assert.That(scenes.Count(p => p.Row == 1), Is.EqualTo(1));
            Assert.That(scenes.Count(p => p.Scene == EventKind.Shrine), Is.EqualTo(1), $"seed {wood.Seed}");
            Assert.That(scenes.Select(p => p.Id), Has.None.EqualTo(0).And.None.EqualTo(WoodPlan.First.PlaceCount - 1).And.None.EqualTo(wood.TracePlace));
            Assert.That(wood.Paths.Any(p => wood.Place(p.From).Scene != null && wood.Place(p.To).Scene != null), Is.False);
            var fresh = new WoodRecord(wood.Seed);
            foreach (WildPlace p in scenes)
            {
                met.Add(p.Scene!.Value);
                Assert.That(WildRules.HiddenEvent(p, fresh), Is.EqualTo(p.Scene));
                Assert.That(p.Drawn, Is.EqualTo(p.Scene == EventKind.Shrine ? null : p.Scene), "a scene never holds another's event");
                Assert.That(WildRules.HiddenEvent(p, fresh.With(new WildSeen(p.Id, NodeKind.Event))), Is.Null);
            }
        }
        Assert.That(met, Is.EquivalentTo(new[] { EventKind.Spring, EventKind.HeavyChest, EventKind.StrangeMeal, EventKind.Shrine }));
    }

    [Test]
    public void DragonFat_BurnsAFallenTreeBesideThePlayer_AndNoRocks()
    {
        var fat = new ReliefItem("ryushi", ReliefKind.Battle, 2);
        LayerMap map = WildMap.Of(1, 7);
        WildPath path = map.Wood!.Paths.First(p => p.From == map.EntryId);
        ExplorationState On(WildBlock block)
        {
            var state = ExplorationReducer.Enter(Lair.Of(1), map.Shut(new WildShut(path, block)), new RunLoadout(), 50, 50, 10, CalendarState.Fresh);
            return ExplorationReducer.TakeConsumable(state, fat);
        }

        ExplorationState log = On(WildBlock.Log), rocks = On(WildBlock.Rocks);
        Assert.That(ExplorationReducer.CanUseConsumable(rocks, 0), Is.False);
        Assert.That(ExplorationReducer.CanUseConsumable(log, 0), Is.True);
        ExplorationState open = ExplorationReducer.UseConsumable(log, 0);
        Assert.That(open.Map.Record!.Shut, Is.Empty);
        Assert.That(open.Map.Neighbours(map.EntryId), Has.Member(path.To));
        Assert.That(open.Loadout.Consumables, Is.Empty);
    }

    [Test]
    public void OnlyTheEntryTheBossAndATraceAreKnownOnArrival()
    {
        LayerMap map = WildMap.Of(1, 7, trace: true);
        Assert.That(map.Nodes.Where(n => n.Kind != NodeKind.Unknown).Select(n => n.Kind),
            Is.EquivalentTo(new[] { NodeKind.Battle, NodeKind.Boss, NodeKind.Trace }));
        Assert.That(map.Node(map.Wood!.TracePlace).Kind, Is.EqualTo(NodeKind.Trace));
        Assert.That(map.ShortestPathCost, Is.EqualTo(WoodPlan.First.BossRow + 1), "the entry takes a day too");
    }

    [Test]
    public void APathFallsShutWithoutCuttingOffTheBossOrTheTrace()
    {
        int fell = 0;
        for (ulong seed = 0; seed < 200; seed++)
        {
            LayerMap map = WildMap.Of(1, seed);
            var rng = new SeededRng(seed);
            var entered = new List<int> { 0 };
            for (int step = 0; step < 30; step++)
            {
                int at = entered[^1];
                WildPath? path = step % 4 == 3 ? WildRules.DrawShut(map, at, entered, rng) : null;
                if (path != null)
                {
                    fell++;
                    Assert.That(entered.Contains(path.From) && entered.Contains(path.To), Is.False, "a walked path stays open");
                    map = map.Shut(new WildShut(path, WildBlock.Log));
                    Assert.That(map.Neighbours(path.From), Has.No.Member(path.To));
                }
                Assert.That(Reached(map, at), Is.SupersetOf(new[] { WoodPlan.First.PlaceCount - 1, map.Wood!.TracePlace }), $"seed {seed}");
                var next = map.Neighbours(at);
                entered.Add(next[rng.NextInt(0, next.Count)]);
            }
            Assert.That(WildMap.Of(1, seed + 1, map.Record).Record!.Shut, Is.EqualTo(map.Record!.Shut), "the next walk finds them shut");
        }
        Assert.That(fell, Is.GreaterThan(400));
    }

    private static ExplorationState StandingOn(LayerMap map, int id, RunLoadout? loadout = null)
    {
        ExplorationState state = ExplorationReducer.Enter(Lair.Of(1), map, loadout ?? new RunLoadout(), 50, 50, 10, CalendarState.Fresh);
        foreach (int next in Way(map, 0, id)) state = ExplorationReducer.Step(state.With(map: state.Map.Reveal(next, NodeKind.Event)), next);
        return state;
    }

    private static IEnumerable<int> Way(LayerMap map, int from, int to)
    {
        var back = new Dictionary<int, int> { [to] = to };
        var open = new Queue<int>(back.Keys);
        while (open.Count > 0)
        {
            int at = open.Dequeue();
            foreach (int n in map.Neighbours(at)) if (back.TryAdd(n, at)) open.Enqueue(n);
        }
        for (int at = from; at != to;) yield return at = back[at];
    }

    [Test]
    public void ASceneNearByIsWalkedStraightTo_AndTheWayStays()
    {
        int walked = 0;
        foreach (Wood wood in Woods(120))
        {
            LayerMap map = WildMap.Of(1, wood.Seed);
            foreach (WildPlace from in wood.Places)
                foreach (int to in wood.CutsFrom(from.Id))
                {
                    WildPlace scene = wood.Place(to);
                    Assert.That(scene.Scene, Is.Not.Null);
                    Assert.That(System.Math.Max(System.Math.Abs(from.CellX - scene.CellX), System.Math.Abs(from.CellY - scene.CellY)), Is.LessThanOrEqualTo(2));
                    Assert.That(wood.Paths, Has.No.Member(Wood.PathOf(from.Id, to)), "a path is the way where there is one, shut or not");
                    LayerMap trodden = map.Tread(from.Id, to);
                    Assert.That(trodden.Neighbours(to), Has.Member(from.Id), "the way back");
                    Assert.That(WildMap.Of(1, 9, trodden.Record).Neighbours(from.Id), Has.Member(to), "the next walk finds it");
                    walked++;
                }
            int cut = wood.CutsFrom(0).DefaultIfEmpty(-1).First();
            if (cut < 0) continue;
            ExplorationState state = ExplorationReducer.Enter(Lair.Of(1), map, new RunLoadout(), 50, 50, 10, CalendarState.Fresh);
            ExplorationState there = ExplorationReducer.Step(state.With(map: map.Reveal(cut, NodeKind.Event)), cut);
            Assert.That(there.DaysLeft, Is.EqualTo(state.DaysLeft - 1), "one day, as by a path");
            Assert.That(there.Map.Neighbours(0), Has.Member(cut));
        }
        Assert.That(walked, Is.GreaterThan(500));
    }

    [Test]
    public void NoWayAcrossBringsTheBossNearerThanFiveSteps()
    {
        foreach (Wood wood in Woods())
        {
            LayerMap map = WildMap.Of(1, wood.Seed);
            var steps = new Dictionary<int, int> { [0] = 0 };
            var open = new Queue<int>(steps.Keys);
            while (open.Count > 0)
            {
                int at = open.Dequeue();
                foreach (int next in map.Reach(at)) if (steps.TryAdd(next, steps[at] + 1)) open.Enqueue(next);
            }
            Assert.That(steps[WoodPlan.First.PlaceCount - 1], Is.InRange(5, 6), $"seed {wood.Seed}");
        }
    }

    [Test]
    public void AStrayEndsBesideTheWayMeant_NeverAtTheBossOrATrace_NorAcrossAShutPath()
    {
        int drifts = 0;
        for (ulong seed = 0; seed < 60; seed++)
        {
            LayerMap map = WildMap.Of(1, seed, trace: true);
            Wood wood = map.Wood!;
            foreach (WildPlace here in wood.Places.Where(p => p.Id != 0 && p.Id != WoodPlan.First.PlaceCount - 1 && p.Id != wood.TracePlace))
            {
                if (Way(map, 0, here.Id).Any(id => id == WoodPlan.First.PlaceCount - 1 || id == wood.TracePlace)) continue;
                ExplorationState state = StandingOn(map, here.Id);
                foreach (int to in state.ReachableUnresolved())
                {
                    WildDrift drift = WildRules.Drift(state, to, false);
                    Assert.That(WildRules.Drift(state, to, true), Is.EqualTo(WildDrift.None), "never twice running");
                    if (to == WoodPlan.First.PlaceCount - 1) Assert.That(drift, Is.EqualTo(WildDrift.None));
                    if (drift.Aside.Count == 0) continue;
                    drifts++;
                    Assert.That(drift.Percent, Is.InRange(5, 40));
                    Assert.That(drift.Aside, Has.None.EqualTo(to).And.None.EqualTo(WoodPlan.First.PlaceCount - 1).And.None.EqualTo(wood.TracePlace));
                    foreach (int id in drift.Aside)
                    {
                        WildPlace p = wood.Place(id), goal = wood.Place(to);
                        Assert.That(state.HasResolved(id), Is.False);
                        Assert.That(System.Math.Max(System.Math.Abs(p.CellX - here.CellX), System.Math.Abs(p.CellY - here.CellY)), Is.EqualTo(1));
                        Assert.That((p.CellX - here.CellX) * (goal.CellX - here.CellX) + (p.CellY - here.CellY) * (goal.CellY - here.CellY), Is.Positive, "never back the other way");
                    }
                    int? landed = WildRules.DrawStray(drift, wood, new SeededRng(seed));
                    if (landed != null) Assert.That(drift.Aside, Has.Member(landed.Value));
                    WildPath aside = Wood.PathOf(here.Id, drift.Aside[0]);
                    if (wood.Paths.Contains(aside))
                        Assert.That(WildRules.Drift(state.With(map: state.Map.Shut(new WildShut(aside, WildBlock.Rocks))), to, false).Aside, Has.No.Member(drift.Aside[0]));
                }
            }
        }
        Assert.That(drifts, Is.GreaterThan(300));
    }

    [Test]
    public void TheCompassHalvesTheStrays_AndTheCordStopsThemForThreePlaces()
    {
        var compass = new RunLoadout(new[] { new ReliefItem("ryukotsu_no_rashin", ReliefKind.Compass, 50) }, new[] { new ReliefItem("mejirushi_no_himo", ReliefKind.Marker, 3) }, 3, trial: true);
        for (ulong seed = 0; ; seed++)
        {
            LayerMap map = WildMap.Of(1, seed);
            int at = map.Neighbours(0)[0];
            ExplorationState bare = StandingOn(map, at), carried = StandingOn(map, at, compass);
            int to = bare.ReachableUnresolved().FirstOrDefault(id => WildRules.Drift(bare, id, false).Percent > 0, -1);
            if (to < 0) continue;
            Assert.That(WildRules.Drift(carried, to, false).Percent, Is.EqualTo(WildRules.Drift(bare, to, false).Percent / 2));
            ExplorationState marked = ExplorationReducer.UseConsumable(carried, 0);
            Assert.That((marked.SureSteps, marked.DaysLeft), Is.EqualTo((3, carried.DaysLeft)));
            Assert.That(WildRules.Drift(marked, to, false), Is.EqualTo(WildDrift.None));
            ExplorationState on = ExplorationReducer.Step(marked.With(map: marked.Map.Reveal(to, NodeKind.Event)), to);
            Assert.That(on.SureSteps, Is.EqualTo(2));
            Assert.That(ExplorationReducer.Step(on, at).SureSteps, Is.EqualTo(2), "a place walked before spends none");
            return;
        }
    }

    [Test]
    public void TheCordHasNoUseWhereNobodyStrays()
    {
        LayerProfile second = Lair.Of(2);
        ExplorationState state = ExplorationReducer.Enter(second, MapGenerator.Generate(second.MapSpec, 4), new RunLoadout(null, new[] { new ReliefItem("mejirushi_no_himo", ReliefKind.Marker, 3) }), 50, 50, 10, CalendarState.Fresh);
        Assert.That(ExplorationReducer.CanUseConsumable(state, 0), Is.False);
        Assert.That(() => ExplorationReducer.UseConsumable(state, 0), Throws.InstanceOf<ExplorationRuleException>());
    }

    [Test]
    public void WhoLostTheWayMeetsFewerFights()
    {
        WildPlace place = Place(row: 4);
        Assert.That(WildRules.KindWeights(1, place, None, 0, strayed: true)[NodeKind.Battle], Is.LessThan(WildRules.KindWeights(1, place, None)[NodeKind.Battle]).And.Positive);
    }

    private static HashSet<int> Reached(LayerMap map, int from)
    {
        var met = new HashSet<int> { from };
        var open = new Queue<int>(met);
        while (open.Count > 0)
            foreach (int next in map.Neighbours(open.Dequeue()))
                if (met.Add(next)) open.Enqueue(next);
        return met;
    }

    [Test]
    public void ARevealedPlaceKeepsTheRestOfTheMap()
    {
        LayerMap map = WildMap.Of(1, 7), shown = map.Reveal(4, NodeKind.Rest);
        Assert.That(shown.Node(4).Kind, Is.EqualTo(NodeKind.Rest));
        Assert.That(shown.Nodes.Where(n => n.Id != 4), Is.EqualTo(map.Nodes.Where(n => n.Id != 4)));
        Assert.That(shown.IsWild, Is.True);
        Assert.That(() => shown.Reveal(4, NodeKind.Event), Throws.InvalidOperationException);
    }

    [Test]
    public void ARunOfFightsMakesFightsRarerAndARunOfQuietMakesThemCommoner()
    {
        WildPlace place = Place();
        int start = WildRules.KindWeights(1, place, None)[NodeKind.Battle];
        Assert.That(WildRules.KindWeights(1, place, new[] { Fight(0), Fight(1), Fight(4) })[NodeKind.Battle], Is.LessThan(start));
        Assert.That(WildRules.KindWeights(1, place, new[] { Fight(0), Met(1, EventKind.Spring) })[NodeKind.Battle], Is.GreaterThan(start));
    }

    [Test]
    public void TheOrderOfTheSameStepsMatters()
    {
        WildPlace place = Place();
        var quietLast = WildRules.KindWeights(1, place, new[] { Fight(0), Fight(1), Met(4, EventKind.Spring) });
        var fightLast = WildRules.KindWeights(1, place, new[] { Met(1, EventKind.Spring), Fight(0), Fight(4) });
        Assert.That(quietLast[NodeKind.Battle], Is.GreaterThan(fightLast[NodeKind.Battle]));
    }

    [Test]
    public void OnlyAnOpenedChestCallsElites()
    {
        WildPlace place = Place();
        int refused = WildRules.KindWeights(1, place, new[] { Met(2, EventKind.HeavyChest, false) })[NodeKind.Elite];
        Assert.That(WildRules.KindWeights(1, place, new[] { Met(2, EventKind.HeavyChest) })[NodeKind.Elite], Is.GreaterThan(refused));
        Assert.That(WildRules.KindWeights(1, place, new[] { Met(2, EventKind.HeavyChest) with { Quiet = true } })[NodeKind.Elite], Is.EqualTo(refused));
    }

    [Test]
    public void ANormalFight_HoldsSeveralEnemies_AboutFourTimesInTen_FromTheFirstPlaceOn()
    {
        int several = 0;
        const int draws = 4000;
        var rng = new SeededRng(7);
        for (int i = 0; i < draws; i++)
            if (WildRules.DrawEncounter(NodeKind.Battle, 1, Place(row: 1), None, rng)!.EnemyIds.Count() > 1) several++;
        // ten groups at 8 beside seven enemies at 20
        Assert.That(100.0 * several / draws, Is.EqualTo(100.0 * 80 / 220).Within(2.5));
        Assert.That(LayerEncounters.Of(1).Normal.All(e => e.EnemyIds.Count() == 1), Is.True, "the entry draws from here: one enemy");
    }

    [Test]
    public void WhatWasBeatenAndEatenMovesTheEnemies()
    {
        WildPlace place = Place();
        Assert.That(WildRules.EnemyWeight("shadow_hound", place, new[] { Fight(0, "shadow_hound") }), Is.LessThan(WildRules.EnemyBase));
        Assert.That(WildRules.EnemyWeight("sprout_stag", place, new[] { Fight(0, "shadow_hound") }), Is.GreaterThan(WildRules.EnemyBase));
        Assert.That(WildRules.EnemyWeight("mushroom_folk", place, new[] { Met(1, EventKind.StrangeMeal) }), Is.LessThan(WildRules.EnemyBase));
        Assert.That(WildRules.EnemyWeight("mushroom_folk", Place(WildQuarter.West), None), Is.GreaterThan(WildRules.EnemyWeight("mushroom_folk", Place(WildQuarter.East), None)));
    }

    [Test]
    public void EveryWeightStaysDrawable()
    {
        var steps = new[] { Fight(0, "shadow_hound"), Met(1, EventKind.HeavyChest), new WildStep(2, NodeKind.Rest), new WildStep(3, NodeKind.Survey), Fight(4), Met(5, EventKind.Spring) };
        foreach (WildPlace place in Wood.Grow(1).Places)
            for (int length = 0; length <= 6; length++)
                for (int first = 0; first < 6; first++)
                {
                    var path = Enumerable.Range(0, length).Select(i => steps[(first + i) % 6]).ToList();
                    var kinds = WildRules.KindWeights(1, place, path);
                    Assert.That(kinds.Values, Has.All.GreaterThanOrEqualTo(0));
                    Assert.That(kinds[NodeKind.Battle], Is.Positive);
                    Assert.That(kinds[NodeKind.Event] > 0, Is.EqualTo(place.Drawn != null));
                    if (place.Drawn != null) Assert.That(kinds[NodeKind.Rest], Is.Zero);
                }
    }

    [Test]
    public void TheEntrysNeighboursHoldNoElite()
    {
        Assert.That(WildRules.KindWeights(1, Place(row: 1), new[] { Fight(0) })[NodeKind.Elite], Is.Zero);
    }

    [Test]
    public void TheSignsNameWhatChanged()
    {
        Assert.That(WildRules.Signs(new[] { Fight(0) }), Is.Empty);
        Assert.That(WildRules.Signs(new[] { Fight(0, "shadow_hound"), Fight(1) }), Is.EqualTo(new[] { WildSign.Calm, WildSign.HoundDown }));
        Assert.That(WildRules.Signs(new[] { Fight(0), Met(1, EventKind.HeavyChest) }), Is.EqualTo(new[] { WildSign.Stirring, WildSign.ChestHeard }));
    }

    [Test]
    public void ARestFoundBeforeIsOnTheMap_ButNeverOverTheEntryTheBossOrATrace()
    {
        int end = Wood.Grow(5).TracePlace, boss = WoodPlan.First.PlaceCount - 1;
        int[] others = Enumerable.Range(1, boss - 1).Where(id => id != end).ToArray();
        int rest = others[4], fight = others[5];
        var record = new WoodRecord(5, new[] { 0, rest, end, boss }.Select(id => new WildSeen(id, NodeKind.Rest)).Append(new WildSeen(fight, NodeKind.Battle)));
        LayerMap map = WildMap.Of(1, 77, record, trace: true);
        Assert.That(map.Nodes.Where(n => n.Kind == NodeKind.Rest).Select(n => n.Id), Is.EqualTo(new[] { rest }));
        Assert.That(map.Node(end).Kind, Is.EqualTo(NodeKind.Trace));
        Assert.That(WildMap.Of(1, 77, record).Node(end).Kind, Is.EqualTo(NodeKind.Rest));
        Assert.That(map.Node(fight).Kind, Is.EqualTo(NodeKind.Unknown), "what waits elsewhere is drawn anew");
        Assert.That(map.Wood!.Places, Is.EqualTo(Wood.Grow(5).Places), "the record's wood, not the life's seed");
        Assert.That(map.Seed, Is.EqualTo(77));
    }

    [Test]
    public void AWoodThatHoldsItsRestsHidesNoMore()
    {
        Assert.That(WildRules.KindWeights(1, Place(row: 4), new WildStep[0], WildRules.RestCap)[NodeKind.Rest], Is.Zero);
        Assert.That(WildRules.KindWeights(1, Place(row: 4), new WildStep[0], WildRules.RestCap - 1)[NodeKind.Rest], Is.Positive);
    }
}
