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
    public void EveryWoodOpensFourWaysAndHidesOneBossSixDaysOff()
    {
        foreach (Wood wood in Woods())
        {
            Assert.That(wood.Places.Select(p => p.Id), Is.EqualTo(Enumerable.Range(0, Wood.PlaceCount)));
            Assert.That(wood.Places.Select(p => (p.CellX, p.CellY)), Is.Unique);
            Assert.That(wood.Places.Select(p => p.Mark), Is.Unique);
            Assert.That(wood.Places.Select(p => p.Mark), Has.All.InRange(0, Wood.MarkCount - 1));
            Assert.That(wood.Places.Where(p => p.Row == Wood.BossRow).Select(p => (p.Id, p.Mark)), Is.EqualTo(new[] { (Wood.PlaceCount - 1, Wood.BossMark) }));
            Assert.That(wood.Paths.Where(p => p.From == 0).Select(p => wood.WayTo(0, p.To)), Is.EquivalentTo(System.Enum.GetValues<WildWay>()));
            foreach (WildPath p in wood.Paths) Assert.That(wood.Place(p.To).Row, Is.EqualTo(wood.Place(p.From).Row + 1));
            foreach (WildPlace p in wood.Places)
                Assert.That(p.Id < Wood.PlaceCount - 1 && wood.Paths.Count(e => e.From == p.Id || e.To == p.Id) == 1, Is.EqualTo(p.DeadEnd));
            Assert.That(wood.Places.Count(p => p.DeadEnd), Is.InRange(2, 5));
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
            Assert.That(scenes.Select(p => p.Id), Has.None.EqualTo(0).And.None.EqualTo(Wood.PlaceCount - 1).And.None.EqualTo(wood.TracePlace));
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
        Assert.That(map.ShortestPathCost, Is.EqualTo(Wood.BossRow + 1), "the entry takes a day too");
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
                Assert.That(Reached(map, at), Is.SupersetOf(new[] { Wood.PlaceCount - 1, map.Wood!.TracePlace }), $"seed {seed}");
                var next = map.Neighbours(at);
                entered.Add(next[rng.NextInt(0, next.Count)]);
            }
            Assert.That(WildMap.Of(1, seed + 1, map.Record).Record!.Shut, Is.EqualTo(map.Record!.Shut), "the next walk finds them shut");
        }
        Assert.That(fell, Is.GreaterThan(400));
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
    }

    [Test]
    public void ANormalFight_HoldsSeveralEnemies_AboutFourTimesInTen_FromTheFirstPlaceOn()
    {
        int several = 0;
        const int draws = 4000;
        var rng = new SeededRng(7);
        for (int i = 0; i < draws; i++)
            if (WildRules.DrawEncounter(NodeKind.Battle, 1, Place(row: 1), None, rng)!.EnemyIds.Count() > 1) several++;
        // twelve groups at 8 beside seven enemies at 20
        Assert.That(100.0 * several / draws, Is.EqualTo(100.0 * 96 / 236).Within(2.5));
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
        int end = Wood.Grow(5).TracePlace;
        var record = new WoodRecord(5, new[] { 0, 8, end, 20 }.Select(id => new WildSeen(id, NodeKind.Rest)).Append(new WildSeen(9, NodeKind.Battle)));
        LayerMap map = WildMap.Of(1, 77, record, trace: true);
        Assert.That(map.Nodes.Where(n => n.Kind == NodeKind.Rest).Select(n => n.Id), Is.EqualTo(new[] { 8 }));
        Assert.That(map.Node(end).Kind, Is.EqualTo(NodeKind.Trace));
        Assert.That(WildMap.Of(1, 77, record).Node(end).Kind, Is.EqualTo(NodeKind.Rest));
        Assert.That(map.Node(9).Kind, Is.EqualTo(NodeKind.Unknown), "what waits elsewhere is drawn anew");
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
