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
            Assert.That(all, Has.Member("ExploreMap/journal-1/ground"));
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
        public void TheRoomsThePlayerCanEnterHaveTheFullInk()
        {
            Assert.That(MapArt.InkOf(NodeStanding.Current), Is.EqualTo(1f));
            Assert.That(MapArt.InkOf(NodeStanding.Reachable), Is.EqualTo(1f));
            foreach (NodeStanding s in Enum.GetValues(typeof(NodeStanding)))
                if (s != NodeStanding.Current && s != NodeStanding.Reachable) Assert.That(MapArt.InkOf(s), Is.InRange(0.4f, 0.9f), $"{s}");
        }

        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        public void ARoundRoomKeepsTheWalkerAndItsNeighboursOff(int rows)
        {
            StrataLayout s = StrataLayout.ForRows(rows);
            float pitch = MapLayout.AreaHeight / (rows - 1), room = MapArt.Round(s.ChamberH) / 2f, boss = MapArt.Round(s.BossH) / 2f;
            // the last row over the boss, with the walker's disc between them
            Assert.That(pitch - room - Math.Max(boss, s.WalkerDiscTop), Is.GreaterThanOrEqualTo(StrataLayout.MinClearance));
            Assert.That(MapArt.Round(s.ChamberH), Is.LessThan(s.ChamberW), "the rooms of a row stand no closer than the chambers");
        }

        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        public void APathEndsUnderItsRoundRooms(int rows)
        {
            StrataLayout s = StrataLayout.ForRows(rows);
            var from = new MapPoint(300f, 200f);
            foreach (NodeKind below in new[] { NodeKind.Battle, NodeKind.Boss })
            {
                var to = new MapPoint(900f, 200f + MapLayout.AreaHeight / (rows - 1));
                Tunnel t = s.TunnelBetween(from, NodeKind.Battle, to, below);
                Assert.That(Gap(from, t.Start), Is.LessThan(MapArt.Round(s.ChamberH) / 2f));
                Assert.That(Gap(to, t.End), Is.LessThan(MapArt.Round(s.Height(below)) / 2f));
            }
        }

        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        public void TheKindsMarkStaysOnTheRoomsDrawing(int rows)
        {
            StrataLayout s = StrataLayout.ForRows(rows);
            foreach (NodeKind kind in new[] { NodeKind.Battle, NodeKind.Boss })
            {
                float round = MapArt.Round(s.Height(kind)), over = (MapArt.Drawing(round) - round) / 2f;
                var (x, y, size, icon) = MapArt.Badge(round);
                Assert.That(size, Is.GreaterThanOrEqualTo(26f));
                Assert.That(icon, Is.LessThan(size));
                Assert.That(x, Is.GreaterThanOrEqualTo(-over));
                Assert.That(y + size, Is.LessThanOrEqualTo(round + over));
            }
        }

        private static float Gap(MapPoint a, MapPoint b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
    }
}
