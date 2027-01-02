using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCore;

namespace DungeonCore.Tests;

public class WoodShiftTests
{
    private static (int, int) Cell(WildPlace p) => (p.CellX, p.CellY);

    private static IEnumerable<(Wood Was, Wood Now, WildPlace Bed)> Changes(int picture)
    {
        for (ulong seed = 1; seed <= 12; seed++)
        {
            Wood was = Wood.Grow(WoodPlan.OfPicture(picture), seed);
            for (ulong fall = 1; fall <= 3; fall++)
            {
                WildPlace rest = was.Places.First(p => p.Row > 0 && p.Mark != Wood.GraveMark && p.Scene == null);
                Wood? now = was.Shifted(new[] { rest.Id }, seed * 100 + fall);
                if (now == null) break; // the next life grows a new one
                yield return (was, now, rest);
                was = now;
            }
        }
    }

    [Test]
    public void AFallKeepsWhereTheEventsAre_AndMovesTheBoss([Range(1, 6)] int picture)
    {
        int changes = 0;
        foreach ((Wood was, Wood now, _) in Changes(picture))
        {
            changes++;
            foreach (WildPlace old in was.Places.Where(p => p.Row == 0 || p.Scene != null || p.Drawn != null || p.Mark == Wood.CarvingMark))
            {
                WildPlace place = now.Places.Single(p => Cell(p) == Cell(old));
                Assert.That((place.Mark, place.OffX, place.OffY), Is.EqualTo((old.Mark, old.OffX, old.OffY)));
            }
            Assert.That(Cell(now.Places[^1]), Is.Not.EqualTo(Cell(was.Places[^1])));
            Assert.That(now.Places.Count, Is.EqualTo(was.Places.Count));
            Assert.That(now.Places[^1].Row, Is.EqualTo(now.Plan.BossRow), "the way to the boss is as long as ever");
            Assert.That(now.Places.Count(p => p.Row == now.Plan.BossRow), Is.EqualTo(1));
            Assert.That(now.Shifts, Is.EqualTo(was.Shifts + 1));
        }
        Assert.That(changes, Is.GreaterThan(30), "a new wood is the rare way out");
    }

    [Test]
    public void AFallLeavesTheOneRoadAsItIs_AndTurnsWhatItsEventsGive()
    {
        LayerProfile layer = Lair.Of(Lair.KingLayer, Region.Dragon);
        LayerMap map = WildMap.Of(layer, 4);
        Wood road = map.Wood!;
        foreach (WildPlace p in road.Places.Skip(1)) map = map.Remember(p.Id);
        WoodRecord after = map.Record!.AfterFall(9);
        Assert.That(after.Changed!.Places, Is.EqualTo(road.Places));
        Assert.That(after.Changed.Paths, Is.EqualTo(road.Paths));
        LayerMap next = WildMap.Of(layer, 4, after);
        foreach (int id in new[] { 1, 3 })
        {
            Assert.That(WildRules.HiddenEvent(next.Wood!.Place(id), after), Is.EqualTo(road.Place(id).Scene));
            Assert.That(EventForm.At(next, id).Turn, Is.Not.EqualTo(EventForm.At(map, id).Turn));
        }
        var places = road.Places.Select(p => (p.CellX, p.CellY, p.OffX, p.OffY, p.Mark)).ToList();
        Assert.That(Wood.Restore(road.Plan, 4, 1, places, road.Paths).Places, Is.EqualTo(road.Places));
        places[1] = (places[1].CellX, places[1].CellY, 0f, 0f, 5);
        Assert.That(() => Wood.Restore(road.Plan, 4, 1, places, road.Paths), Throws.ArgumentException);
    }

    [Test]
    public void MostOfTheFirstWoodIsStillThere()
    {
        foreach ((Wood was, Wood now, WildPlace rest) in Changes(1))
        {
            var cells = now.Places.Select(Cell).ToHashSet();
            Assert.That(was.Places.Count(p => cells.Contains(Cell(p))), Is.GreaterThanOrEqualTo(18));
            Assert.That(cells, Does.Contain(Cell(rest)));
        }
    }

    [Test]
    public void OneSeedChangesAWoodInOneWay()
    {
        Wood was = Wood.Grow(5);
        Assert.That(was.Shifted(Array.Empty<int>(), 9)!.Places, Is.EqualTo(was.Shifted(Array.Empty<int>(), 9)!.Places));
    }

    [Test]
    public void WhatWasSeenIsKnownWhereItStillStands_ButNotTheBossNorTheShutPaths()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            Wood was = Wood.Grow(seed);
            var record = new WoodRecord(seed, was.Places.Skip(1).Select(p => new WildSeen(p.Id, p.Row == was.Plan.BossRow ? NodeKind.Boss : p.Drawn != null ? NodeKind.Event : NodeKind.Battle)),
                new[] { new WildShut(was.Paths[5], WildBlock.Log) }, new[] { new WildPath(1, 4) });
            WoodRecord after = record.AfterFall(seed);
            if (after.Changed == null) continue;
            Assert.That(after.Shut, Is.Empty);
            Assert.That(after.Trodden, Is.Empty);
            Assert.That(after.Seen.Any(s => s.Kind == NodeKind.Boss || s.NodeId == after.Changed.Places[^1].Id), Is.False);
            foreach (WildPlace p in after.Changed.Places.Where(p => p.Drawn != null))
            {
                Assert.That(after.KindAt(p.Id), Is.EqualTo(NodeKind.Event));
                Assert.That(WildRules.HiddenEvent(p, after), Is.EqualTo(p.Scene ?? p.Drawn), "the same event waits there again");
            }
        }
    }

    [Test]
    public void AnEventIsNeverTheSameTwiceRunning_AndPlainBeforeAnyFall()
    {
        Assert.That(EventForm.At(WildMap.Of(1, 5), 3), Is.SameAs(EventForm.Plain));
        WoodRecord record = new WoodRecord(5);
        var turns = new Dictionary<int, int>();
        for (int fall = 0; fall < 4; fall++)
        {
            LayerMap map = WildMap.Of(1, 5, record);
            foreach (WildPlace p in map.Wood!.Places.Where(p => p.Drawn != null))
            {
                int turn = EventForm.At(map, p.Id).Turn;
                Assert.That(!turns.TryGetValue(p.Mark, out int before) || before != turn, $"mark {p.Mark}, fall {fall}");
                turns[p.Mark] = turn;
            }
            record = map.Record!.AfterFall((ulong)fall + 40);
        }
    }

    [Test]
    public void EachFormGivesMoreForMore()
    {
        var forms = new Dictionary<int, (LayerMap Map, int Node)>();
        WoodRecord record = new WoodRecord(5).AfterFall(40);
        LayerMap map = WildMap.Of(1, 5, record);
        foreach (WildPlace p in map.Wood!.Places.Where(p => p.Drawn != null)) forms[EventForm.At(map, p.Id).Turn] = (map, p.Id);
        Assert.That(forms.Keys, Is.EquivalentTo(new[] { 1, 2 }));

        ExplorationState On(int turn) =>
            ExplorationReducer.Enter(Lair.Of(1), forms[turn].Map, new RunLoadout(null, null, RunLoadout.ToolSlots, true), 30, 50, 2, CalendarState.Fresh, 0, true).With(currentNodeId: forms[turn].Node);
        ExplorationState After(int turn, EventKind kind) => ExplorationReducer.ApplyEvent(On(turn), kind, true);

        ExplorationState small = On(1), large = On(2);
        Assert.That(After(1, EventKind.Spring).Hp - After(2, EventKind.Spring).Hp, Is.EqualTo(small.MaxHp / 5));
        Assert.That((After(1, EventKind.Spring).Stamina, After(2, EventKind.Spring).Stamina), Is.EqualTo((small.Stamina, large.Stamina + 3)));
        Assert.That((After(1, EventKind.HeavyChest).TempMaxStaminaMod - small.TempMaxStaminaMod, After(2, EventKind.HeavyChest).TempMaxStaminaMod - large.TempMaxStaminaMod), Is.EqualTo((-1, -3)));
        Assert.That((After(1, EventKind.StrangeMeal).Stamina, After(1, EventKind.StrangeMeal).TempMaxStaminaMod), Is.EqualTo((small.Stamina + 3, small.TempMaxStaminaMod)));
        Assert.That(After(2, EventKind.StrangeMeal).TempMaxStaminaMod, Is.EqualTo(large.TempMaxStaminaMod + 2));
        ChestContents plain = LayerEvents.ChestContents(1);
        Assert.That(ExplorationReducer.ChestContents(small), Is.EqualTo(plain with { Consumables = 0, Pages = 0 }));
        Assert.That(ExplorationReducer.ChestContents(large), Is.EqualTo(plain with { Consumables = plain.Consumables + 1 }));
    }
}
