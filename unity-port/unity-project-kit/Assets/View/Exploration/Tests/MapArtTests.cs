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
        public void EveryPictureOfTheLairIsPainted()
        {
            foreach (LayerProfile profile in Lair.Profiles) Assert.That(MapArt.ForLayer(profile.BackdropLayer), Is.Not.Null, $"{profile}");
            Assert.That(MapArt.ForLayer(Lair.BackdropCount + 1), Is.Null);
        }

        [Test]
        public void TheKingsPlaceOnTheStarChartIsAVoidRoundIt()
        {
            MapArt stars = MapArt.ForLayer(7);
            var all = stars.All().ToList();
            Assert.That(all, Is.Unique);
            Assert.That(all, Has.Member("ExploreMap/journal-7/void").And.No.Member("ExploreMap/journal-7/mark-20"));
            Assert.That(stars.Mark(Wood.BossMark), Is.EqualTo(stars.Pale(Wood.BossMark)));
            Assert.That(stars.MarkBox(Wood.BossMark, 23f).Side, Is.GreaterThan(2f * stars.MarkBox(1, 16f).Side));
            Assert.That(stars.MarkBox(1, 16f), Is.EqualTo(MapArt.ForLayer(2).MarkBox(1, 16f)));
            Assert.That(stars.Inks, Is.Not.SameAs(MapArt.ForLayer(2).Inks));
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
