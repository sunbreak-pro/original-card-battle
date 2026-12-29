using System;
using System.Linq;
using DungeonCore;
using NUnit.Framework;

namespace Exploration.Tests
{
    [TestFixture]
    public class MapArtTests
    {
        [Test]
        public void OnlyTheFirstLayerIsPainted()
        {
            Assert.That(MapArt.ForLayer(1), Is.Not.Null);
            for (int layer = 2; layer <= Lair.LayerCount; layer++) Assert.That(MapArt.ForLayer(layer), Is.Null, $"layer {layer}");
        }

        [Test]
        public void ThePicturesTheViewLoadsCoverEveryRoom()
        {
            MapArt art = MapArt.ForLayer(1);
            var all = art.All().ToList();
            Assert.That(all, Is.Unique);
            Assert.That(all, Has.Member("ExploreMap/layer-1/ground").And.Member("ExploreMap/layer-1/passage"));
            foreach (NodeKind kind in Enum.GetValues(typeof(NodeKind)))
                for (int v = 0; v < 6; v++)
                    Assert.That(all, Has.Member(art.Room(kind, v)), $"{kind} {v}");
        }

        [Test]
        public void RoomsOfOneKindTakeItsPicturesInTurn()
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var nodes = new ExplorationSession(new RunStart { Seed = seed }).Screen().Nodes;
                var picked = MapArt.Assign(nodes);
                Assert.That(picked.Keys, Is.EquivalentTo(nodes.Select(n => n.Id)));
                foreach (var kind in nodes.GroupBy(n => n.Kind))
                {
                    var used = kind.GroupBy(n => picked[n.Id]).Select(g => g.Count()).ToList();
                    Assert.That(used.Count, Is.EqualTo(Math.Min(kind.Count(), MapArt.VariantsOf(kind.Key))), $"seed {seed} {kind.Key}");
                    Assert.That(used.Max() - used.Min(), Is.LessThanOrEqualTo(1), $"seed {seed} {kind.Key}");
                }
            }
        }

        [Test]
        public void TheRoomsThePlayerCanEnterAreTheBrightest()
        {
            float reachable = MapArt.RoomTint(NodeStanding.Reachable).Mean;
            Assert.That(MapArt.RoomTint(NodeStanding.Current).Mean, Is.EqualTo(reachable));
            foreach (NodeStanding s in Enum.GetValues(typeof(NodeStanding)))
                if (s != NodeStanding.Current && s != NodeStanding.Reachable)
                    Assert.That(MapArt.RoomTint(s).Mean, Is.LessThan(reachable - 0.15f), $"{s}");
            Assert.That(MapArt.TunnelTint(true, false).Mean, Is.GreaterThan(MapArt.TunnelTint(false, true).Mean));
            Assert.That(MapArt.TunnelTint(false, true).Mean, Is.GreaterThan(MapArt.TunnelTint(false, false).Mean));
        }

        [Test]
        public void ARibbonFollowsItsTunnelAtItsWidth()
        {
            var s = StrataLayout.ForRows(8);
            Tunnel t = s.TunnelBetween(new MapPoint(300f, 200f), NodeKind.Battle, new MapPoint(520f, 330f), NodeKind.Rest);
            var rows = MapArt.Ribbon(t, 20f, 5f);
            MapPoint start = t.AlongCurve(0f), end = t.AlongCurve(t.Length);
            Assert.That(Gap(Middle(rows[0]), start), Is.LessThan(0.01f));
            Assert.That(Gap(Middle(rows[rows.Count - 1]), end), Is.LessThan(0.01f));
            foreach (RibbonRow r in rows)
            {
                Assert.That(Gap(r.InnerA, r.InnerB), Is.EqualTo(20f).Within(0.01f));
                Assert.That(Gap(r.OuterA, r.OuterB), Is.EqualTo(30f).Within(0.01f));
            }
            Assert.That(Gap(Middle(MapArt.Ribbon(t, 20f, 5f, 0.5f).Last()), t.AlongCurve(t.Length / 2f)), Is.LessThan(0.01f));
            Assert.That(MapArt.Ribbon(t, 20f, 5f, 0f), Is.Empty);
        }

        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        public void TheKindsMarkStaysInsideTheRoomsPicture(int rows)
        {
            StrataLayout s = StrataLayout.ForRows(rows);
            foreach (NodeKind kind in new[] { NodeKind.Battle, NodeKind.Boss })
            {
                float w = s.Width(kind), h = s.Height(kind);
                var (bw, bh) = MapArt.RoomBox(w, h);
                var (x, y, size, icon) = MapArt.Badge(w, h);
                Assert.That(size, Is.GreaterThanOrEqualTo(26f));
                Assert.That(icon, Is.LessThan(size));
                Assert.That(x, Is.GreaterThanOrEqualTo(-(bw - w) / 2f));
                Assert.That(y + size, Is.LessThanOrEqualTo(h + (bh - h) / 2f));
            }
        }

        private static MapPoint Middle(RibbonRow r) => new MapPoint((r.InnerA.X + r.InnerB.X) / 2f, (r.InnerA.Y + r.InnerB.Y) / 2f);

        private static float Gap(MapPoint a, MapPoint b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
    }
}
