using System.Collections.Generic;
using System.Linq;
using DungeonCore;
using NUnit.Framework;

namespace Exploration.Tests
{
    public sealed class MapCameraTests
    {
        private static IEnumerable<ExplorationScreen> Screens() => WildSessionTests.Walked(60).Select(s => s.Screen());

        private static MapPoint At(float x, float y) =>
            new MapPoint(MapLayout.AreaCentreX + MapLayout.OffsetX(x), MapLayout.AreaCentreY + MapLayout.OffsetY(y));

        [Test]
        public void TheNearViewHoldsThePlayerAndEveryPlaceToGoTo()
        {
            int near = 0, all = 0;
            foreach (ExplorationScreen screen in Screens())
            {
                NodePanel here = screen.Node(screen.CurrentNodeId);
                List<MapPoint> keep = screen.Nodes.Where(n => n.Options.Count > 0 && (n.Seen || n.Way.HasValue)).Select(n => At(n.SpotX, n.SpotY)).ToList();
                MapView view = MapCamera.Near(At(here.X, here.Y), keep);
                all++;
                if (view.Scale == MapCamera.NearScale) near++;
                Assert.That(view.Scale, Is.InRange(1f, MapCamera.NearScale));
                foreach (MapPoint p in keep.Append(At(here.X, here.Y)))
                {
                    MapPoint on = view.ToStage(p.X, p.Y);
                    Assert.That(on.X, Is.InRange(MapCamera.Left, MapCamera.Right));
                    Assert.That(on.Y, Is.InRange(MapCamera.Top, MapCamera.Bottom));
                }
            }
            Assert.That(near, Is.GreaterThan(all / 2), "most of the time nothing pulls the map away");
        }

        [Test]
        public void NoViewLooksPastTheWood()
        {
            for (float x = 60f; x <= 1280f; x += 61f)
                for (float y = 130f; y <= 940f; y += 45f)
                {
                    MapView view = MapCamera.Near(new MapPoint(x, y), new MapPoint[0]);
                    MapPoint a = view.ToStage(MapCamera.Left - MapCamera.Aside, MapCamera.Top), b = view.ToStage(MapCamera.Right - MapCamera.Aside, MapCamera.Bottom);
                    Assert.That(a.X <= MapCamera.Left + 0.01f && a.Y <= MapCamera.Top + 0.01f && b.X >= MapCamera.Right - 0.01f && b.Y >= MapCamera.Bottom - 0.01f, Is.True, $"{x}, {y}");
                }
        }

        [Test]
        public void TheWholeWoodStandsInTheMiddleOfThePage()
        {
            float left = MapCamera.Whole.ToStage(MapCamera.Left, 0f).X, right = MapCamera.Whole.ToStage(StrataLayout.DetailLeft, 0f).X;
            Assert.That((left + right) / 2f, Is.EqualTo((MapCamera.Left + MapCamera.Right) / 2f).Within(20f));
        }

        [Test]
        public void AMoveStartsAndEndsOnItsViews()
        {
            var to = new MapView(1.5f, -200f, -60f);
            Assert.That(MapView.Whole.Toward(to, 0f), Is.EqualTo(MapView.Whole));
            Assert.That(MapView.Whole.Toward(to, 1f), Is.EqualTo(to));
        }
    }
}
