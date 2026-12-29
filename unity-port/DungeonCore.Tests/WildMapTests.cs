using System.Collections.Generic;
using System.Linq;
using DungeonCore;

namespace DungeonCore.Tests;

public class WildMapTests
{
    private static readonly IReadOnlyList<WildStep> None = new WildStep[0];

    private static WildPlace Place(int id) => WildMap.Places(1).Single(p => p.Id == id);

    private static WildStep Fight(int id, params string[] enemies) => new(id, NodeKind.Battle, Enemies: enemies);

    private static WildStep Met(int id, EventKind kind, bool accepted = true) => new(id, NodeKind.Event, kind, accepted);

    [Test]
    public void ThePlacesAndPathsAreTheSameOnEverySeed()
    {
        LayerMap a = WildMap.Of(1, 1), b = WildMap.Of(1, 99);
        Assert.That(a.Nodes, Is.EqualTo(b.Nodes));
        foreach (MapNode n in a.Nodes) Assert.That(a.Successors(n.Id), Is.EqualTo(b.Successors(n.Id)));
    }

    [Test]
    public void OnlyTheEntryTheBossAndATraceAreKnownOnArrival()
    {
        LayerMap map = WildMap.Of(1, 7, trace: true);
        Assert.That(map.Nodes.Where(n => n.Kind != NodeKind.Unknown).Select(n => n.Kind),
            Is.EquivalentTo(new[] { NodeKind.Battle, NodeKind.Boss, NodeKind.Trace }));
        Assert.That(map.Node(WildMap.TracePlace).Kind, Is.EqualTo(NodeKind.Trace));
    }

    [Test]
    public void EveryPlaceLeadsToTheBossExceptTheDeadEnds()
    {
        LayerMap map = WildMap.Of(1, 7);
        int boss = map.Nodes.Single(n => n.Kind == NodeKind.Boss).Id;
        foreach (WildPlace p in WildMap.Places(1).Where(p => p.Id != boss))
            Assert.That(map.Successors(p.Id).Count == 0, Is.EqualTo(p.DeadEnd), $"place {p.Id}");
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
        WildPlace place = Place(9);
        int start = WildRules.KindWeights(place, None)[NodeKind.Battle];
        Assert.That(WildRules.KindWeights(place, new[] { Fight(0), Fight(1), Fight(4) })[NodeKind.Battle], Is.LessThan(start));
        Assert.That(WildRules.KindWeights(place, new[] { Fight(0), Met(1, EventKind.Spring) })[NodeKind.Battle], Is.GreaterThan(start));
    }

    [Test]
    public void TheOrderOfTheSameStepsMatters()
    {
        WildPlace place = Place(9);
        var quietLast = WildRules.KindWeights(place, new[] { Fight(0), Fight(1), Met(4, EventKind.Spring) });
        var fightLast = WildRules.KindWeights(place, new[] { Met(1, EventKind.Spring), Fight(0), Fight(4) });
        Assert.That(quietLast[NodeKind.Battle], Is.GreaterThan(fightLast[NodeKind.Battle]));
    }

    [Test]
    public void OnlyAnOpenedChestCallsElites()
    {
        WildPlace place = Place(9);
        int refused = WildRules.KindWeights(place, new[] { Met(2, EventKind.HeavyChest, false) })[NodeKind.Elite];
        Assert.That(WildRules.KindWeights(place, new[] { Met(2, EventKind.HeavyChest) })[NodeKind.Elite], Is.GreaterThan(refused));
    }

    [Test]
    public void WhatWasBeatenAndEatenMovesTheEnemies()
    {
        WildPlace place = Place(9);
        Assert.That(WildRules.EnemyWeight("shadow_hound", place, new[] { Fight(0, "shadow_hound") }), Is.LessThan(WildRules.EnemyBase));
        Assert.That(WildRules.EnemyWeight("sprout_stag", place, new[] { Fight(0, "shadow_hound") }), Is.GreaterThan(WildRules.EnemyBase));
        Assert.That(WildRules.EnemyWeight("mushroom_folk", place, new[] { Met(1, EventKind.StrangeMeal) }), Is.LessThan(WildRules.EnemyBase));
        Assert.That(WildRules.EnemyWeight("mushroom_folk", Place(7), None), Is.GreaterThan(WildRules.EnemyWeight("mushroom_folk", Place(11), None)));
    }

    [Test]
    public void EveryWeightStaysDrawable()
    {
        var steps = new[] { Fight(0, "shadow_hound"), Met(1, EventKind.HeavyChest), new WildStep(2, NodeKind.Rest), new WildStep(3, NodeKind.Survey), Fight(4), Met(5, EventKind.Spring) };
        foreach (WildPlace place in WildMap.Places(1))
            for (int length = 0; length <= 6; length++)
                for (int first = 0; first < 6; first++)
                {
                    var path = Enumerable.Range(0, length).Select(i => steps[(first + i) % 6]).ToList();
                    var kinds = WildRules.KindWeights(place, path);
                    Assert.That(kinds.Values, Has.All.GreaterThanOrEqualTo(0));
                    Assert.That(kinds[NodeKind.Battle], Is.Positive);
                    Assert.That(WildRules.EventWeights(1, place, path).Values.Sum(), Is.Positive);
                }
    }

    [Test]
    public void TheEntrysNeighboursHoldNoElite()
    {
        foreach (int id in new[] { 1, 2 }) Assert.That(WildRules.KindWeights(Place(id), new[] { Fight(0) })[NodeKind.Elite], Is.Zero);
    }

    [Test]
    public void TheSignsNameWhatChanged()
    {
        Assert.That(WildRules.Signs(new[] { Fight(0) }), Is.Empty);
        Assert.That(WildRules.Signs(new[] { Fight(0, "shadow_hound"), Fight(1) }), Is.EqualTo(new[] { WildSign.Calm, WildSign.HoundDown }));
        Assert.That(WildRules.Signs(new[] { Fight(0), Met(1, EventKind.HeavyChest) }), Is.EqualTo(new[] { WildSign.Stirring, WildSign.ChestHeard }));
    }
}
