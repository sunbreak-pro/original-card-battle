// Where 旅の拠点's mark stands on each layer's map (WildLook.CampAt).
using System;
using System.Linq;
using DungeonCore;
using Exploration;
using NUnit.Framework;

namespace Exploration.Tests
{
    public class CampMarkTests
    {
        [Test]
        public void TheMark_StandsOnThePage_ClearOfEveryPlace([Range(1, 7)] int layer)
        {
            double closest = double.MaxValue;
            for (ulong seed = 1; seed <= 200; seed++)
            {
                Wood wood = WildMap.Of(layer == 1 || layer == 2 ? Lair.Of(layer) : Lair.Of(layer, (Region)(1 + seed % 3)), seed).Wood;
                MapPoint at = WildLook.CampAt(wood);
                Assert.That(at.X - WildLook.CampSide / 2f >= MapCamera.Left && at.X + WildLook.CampSide / 2f <= MapCamera.Right && at.Y + WildLook.CampSide / 2f <= MapCamera.Bottom, Is.True);
                closest = Math.Min(closest, wood.Places.Select(p => WildLook.PlaceAt(wood, p)).Min(p => Math.Sqrt(Math.Pow(p.X - at.X, 2) + Math.Pow(p.Y - at.Y, 2))));
            }
            Assert.That(closest, Is.GreaterThanOrEqualTo(64.0));
        }
    }
}
