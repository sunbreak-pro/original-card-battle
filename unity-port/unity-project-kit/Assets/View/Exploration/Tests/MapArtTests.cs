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
            Assert.That(all, Has.Member("ExploreMap/journal-1/way-north"));
            Assert.That(all, Has.Member("ExploreMap/journal-1/block-rocks"));
            Assert.That(all, Has.Member("ExploreMap/journal-1/pale-20"));
            Assert.That(all, Has.Member("ExploreMap/journal-1/mark-30"));
            foreach (NodeKind kind in Enum.GetValues(typeof(NodeKind)).Cast<NodeKind>().Where(MapArt.HasRoom))
                for (int v = 0; v < 6; v++)
                    Assert.That(all, Has.Member(art.Room(kind, v)), $"{kind} {v}");
            Assert.That(Enum.GetValues(typeof(NodeKind)).Cast<NodeKind>().Where(k => !MapArt.HasRoom(k)), Is.EqualTo(new[] { NodeKind.Unknown }));
        }

        [Test]
        public void NeighbouringPlacesOfOneFightTakeOtherPictures()
        {
            LayerMap map = WildMap.Of(1, 1);
            foreach (var row in map.Nodes.GroupBy(n => n.Row))
                Assert.That(row.Zip(row.Skip(1), (a, b) => MapArt.VariantAt(a.Id, NodeKind.Battle) != MapArt.VariantAt(b.Id, NodeKind.Battle)), Has.All.True, $"row {row.Key}");
        }
    }
}
