using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Exploration.Tests
{
    [TestFixture]
    public class MapForestsTests
    {
        private const ulong Seeds = 60;

        private static ExplorationScreen Screen(ulong seed) => new ExplorationSession(new RunStart { Seed = seed }).Screen();

        [Test]
        public void EveryMapHasWoodsHereAndThere()
        {
            for (ulong seed = 1; seed <= Seeds; seed++)
            {
                IReadOnlyList<MapForest> woods = MapForests.For(Screen(seed));
                Assert.That(woods.Count, Is.InRange(5, 12), $"seed {seed}");
                Assert.That(woods.Select(w => w.Variant).Distinct().Count(), Is.EqualTo(Math.Min(woods.Count, MapArt.Forests)), $"seed {seed}");
                Assert.That(woods.All(w => w.Variant >= 0 && w.Variant < MapArt.Forests), $"seed {seed}");
            }
        }

        [Test]
        public void AWoodStaysOffTheRoomsThePathsAndThePanels()
        {
            for (ulong seed = 1; seed <= Seeds; seed++)
            {
                ExplorationScreen scr = Screen(seed);
                IReadOnlyList<MapForest> woods = MapForests.For(scr);
                foreach (MapForest w in woods)
                {
                    Assert.That(w.Left, Is.GreaterThanOrEqualTo(StrataLayout.DepthX + StrataLayout.DepthW), $"seed {seed}");
                    Assert.That(w.Left + w.Width, Is.LessThanOrEqualTo(StrataLayout.DetailLeft), $"seed {seed}");
                    Assert.That(w.Top, Is.GreaterThanOrEqualTo(StrataLayout.StageTop), $"seed {seed}");
                    Assert.That(w.Top + w.Height, Is.LessThanOrEqualTo(StrataLayout.StageBottom), $"seed {seed}");
                    foreach (NodePanel n in scr.Nodes)
                        Assert.That(Off(w, At(n)), Is.GreaterThanOrEqualTo(MapArt.Drawing(MapArt.Round(scr.Strata.Height(n.Kind))) / 2f), $"seed {seed} room {n.Id}");
                    foreach (EdgeLine e in scr.Edges)
                    {
                        NodePanel a = scr.Node(e.From), b = scr.Node(e.To), up = a.Row <= b.Row ? a : b, down = up == a ? b : a;
                        Tunnel t = scr.Strata.TunnelBetween(At(up), up.Kind, At(down), down.Kind);
                        for (int i = 0; i <= 200; i++)
                            Assert.That(Off(w, t.CurveAt(i / 200f)), Is.GreaterThan(0f), $"seed {seed} path {e.From}-{e.To}");
                    }
                }
                foreach (MapForest a in woods)
                    foreach (MapForest b in woods)
                        if (!a.Equals(b))
                            Assert.That(a.Left + a.Width <= b.Left || b.Left + b.Width <= a.Left || a.Top + a.Height <= b.Top || b.Top + b.Height <= a.Top, $"seed {seed}: two woods overlap");
            }
        }

        [Test]
        public void TheSameMapShowsTheSameWoods()
        {
            Assert.That(MapForests.For(Screen(3)), Is.EqualTo(MapForests.For(Screen(3))));
            Assert.That(MapForests.For(Screen(3)), Is.Not.EqualTo(MapForests.For(Screen(4))));
        }

        [Test]
        public void AMapWithoutPicturesHasNoWoods() => Assert.That(MapForests.For(null), Is.Empty);

        private static MapPoint At(NodePanel n) =>
            new MapPoint(MapLayout.AreaCentreX + MapLayout.OffsetX(n.X), MapLayout.AreaCentreY + MapLayout.OffsetY(n.Y));

        /// <summary>How far a point lies outside a wood's box (0: inside).</summary>
        private static float Off(MapForest w, MapPoint p)
        {
            float dx = Math.Max(0f, Math.Max(w.Left - p.X, p.X - w.Left - w.Width)), dy = Math.Max(0f, Math.Max(w.Top - p.Y, p.Y - w.Top - w.Height));
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
