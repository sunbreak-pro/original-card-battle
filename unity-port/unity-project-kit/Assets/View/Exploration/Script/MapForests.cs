// The woods drawn between the rooms of the painted map (battle-visual-v1 §2.5): which drawing stands where. A map's
// rooms and paths differ every time, so the woods are not part of the page's picture: they are laid in the gaps this
// map leaves, off every room, path and panel. They say nothing about the rooms beside them.
using System;
using System.Collections.Generic;

namespace Exploration
{
    /// <summary>One wood on the page: its picture (from 0) and its box (stage px).</summary>
    public readonly struct MapForest
    {
        public MapForest(int variant, float left, float top, float width)
        {
            Variant = variant;
            Left = left;
            Top = top;
            Width = width;
        }

        public int Variant { get; }
        public float Left { get; }
        public float Top { get; }
        public float Width { get; }
        public float Height => Width * MapForests.HeightShare;
    }

    public static class MapForests
    {
        /// <summary>A picture's height over its width (512 × 320).</summary>
        public const float HeightShare = 0.625f;

        /// <summary>The page between the depth column and the sheet, under the heading and over the dark foot.</summary>
        public const float Left = 160f, Right = 1296f, Top = 136f, Bottom = 940f;

        /// <summary>The least room between a wood and a room's drawing, and between a wood and a path.</summary>
        public const float RoomGap = 8f, PathGap = 6f;

        /// <summary>The widths tried, the largest first, and how many woods stand at most once each width is done.</summary>
        private static readonly (float Width, int Upto)[] Sizes = { (210f, 2), (170f, 5), (136f, 9), (112f, 12) };

        /// <summary>Two woods' centres stand at least this many of their mean width apart, so they stay scattered.</summary>
        private const float Apart = 1.25f;

        private const float Step = 12f;
        private const int PathSamples = 16;

        /// <summary>The woods of a painted map: the same on every visit to the same map. Empty without a painted map.</summary>
        public static IReadOnlyList<MapForest> For(ExplorationScreen screen)
        {
            var woods = new List<MapForest>();
            if (screen?.Art == null || screen.Strata == null) return woods;
            StrataLayout s = screen.Strata;
            var spots = new List<(float X, float Y, float R)>();
            uint seed = 2166136261u;
            foreach (NodePanel n in screen.Nodes)
            {
                MapPoint at = At(n);
                float r = MapArt.Drawing(MapArt.Round(s.Height(n.Kind))) / 2f + RoomGap;
                spots.Add((at.X, at.Y, r));
                // the walker may come to stand on any room
                spots.Add((at.X, at.Y - s.WalkerUp, s.WalkerBox / 2f));
                seed = Mix(seed, (uint)(int)at.X, (uint)(int)at.Y);
            }
            foreach (EdgeLine e in screen.Edges)
            {
                NodePanel a = screen.Node(e.From), b = screen.Node(e.To);
                if (a == null || b == null) continue;
                NodePanel up = a.Row <= b.Row ? a : b, down = ReferenceEquals(up, a) ? b : a;
                Tunnel t = s.TunnelBetween(At(up), up.Kind, At(down), down.Kind);
                for (int i = 0; i <= PathSamples; i++)
                {
                    MapPoint p = t.AlongCurve(t.Length * i / PathSamples);
                    spots.Add((p.X, p.Y, PathGap));
                }
            }

            foreach ((float w, int upto) in Sizes)
            {
                List<MapPoint> free = Free(spots, w);
                while (woods.Count < upto && Next(free, woods, w, ref seed, out MapPoint c))
                {
                    int variant = Pick(woods, ref seed);
                    woods.Add(new MapForest(variant, c.X - w / 2f, c.Y - w * HeightShare / 2f, w));
                }
            }
            return woods;
        }

        private static MapPoint At(NodePanel n) =>
            new MapPoint(MapLayout.AreaCentreX + MapLayout.OffsetX(n.X), MapLayout.AreaCentreY + MapLayout.OffsetY(n.Y));

        /// <summary>The centres where a wood this wide lies clear of every spot.</summary>
        private static List<MapPoint> Free(List<(float X, float Y, float R)> spots, float w)
        {
            float hw = w / 2f, hh = w * HeightShare / 2f;
            var free = new List<MapPoint>();
            for (float y = Top + hh; y <= Bottom - hh; y += Step)
                for (float x = Left + hw; x <= Right - hw; x += Step)
                    if (Clear(spots, x, y, hw, hh)) free.Add(new MapPoint(x, y));
            return free;
        }

        private static bool Clear(List<(float X, float Y, float R)> spots, float x, float y, float hw, float hh)
        {
            foreach ((float sx, float sy, float r) in spots)
            {
                float dx = Math.Max(0f, Math.Abs(sx - x) - hw), dy = Math.Max(0f, Math.Abs(sy - y) - hh);
                if (dx * dx + dy * dy < r * r) return false;
            }
            return true;
        }

        /// <summary>A free centre far enough from the woods already laid, by the map's own seed.</summary>
        private static bool Next(List<MapPoint> free, List<MapForest> woods, float w, ref uint seed, out MapPoint centre)
        {
            free.RemoveAll(p => woods.Exists(o =>
            {
                float dx = o.Left + o.Width / 2f - p.X, dy = (o.Top + o.Height / 2f - p.Y) / HeightShare, far = Apart * (o.Width + w) / 2f;
                bool over = Math.Abs(dx) < (o.Width + w) / 2f && Math.Abs(dy) < (o.Width + w) / 2f;
                return over || dx * dx + dy * dy < far * far;
            }));
            centre = default;
            if (free.Count == 0) return false;
            seed = Mix(seed, 7u, (uint)woods.Count);
            centre = free[(int)(seed % (uint)free.Count)];
            return true;
        }

        /// <summary>The picture used least so far; among equals, by the seed.</summary>
        private static int Pick(List<MapForest> woods, ref uint seed)
        {
            seed = Mix(seed, 13u, (uint)woods.Count);
            int best = 0, least = int.MaxValue;
            for (int i = 0; i < MapArt.Forests; i++)
            {
                int v = (int)((seed + (uint)i) % MapArt.Forests), used = woods.FindAll(o => o.Variant == v).Count;
                if (used >= least) continue;
                least = used;
                best = v;
            }
            return best;
        }

        private static uint Mix(uint h, uint a, uint b)
        {
            unchecked
            {
                h = (h ^ a) * 16777619u;
                h = (h ^ b) * 16777619u;
                h ^= h >> 15;
                h *= 2246822519u;
                return h ^ (h >> 13);
            }
        }
    }
}
