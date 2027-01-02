// How near the painted map of a wood is seen (battle-visual-v1 §2.5): the whole wood on the page, or the part round the
// player, larger. Only the picture moves: the places, the paths and every size stay WildLook's, in the whole view's px.
using System;
using System.Collections.Generic;

namespace Exploration
{
    /// <summary>One view of the map: a point (x, y) of the whole view stands at Scale · (x, y) + (X, Y) on the stage.</summary>
    public readonly struct MapView : IEquatable<MapView>
    {
        public static readonly MapView Whole = new MapView(1f, 0f, 0f);

        public MapView(float scale, float x, float y)
        {
            Scale = scale;
            X = x;
            Y = y;
        }

        public float Scale { get; }
        public float X { get; }
        public float Y { get; }

        public MapPoint ToStage(float x, float y) => new MapPoint(x * Scale + X, y * Scale + Y);

        /// <summary>The view a share <paramref name="t"/> of the way to another one.</summary>
        public MapView Toward(MapView to, float t) =>
            new MapView(Scale + (to.Scale - Scale) * t, X + (to.X - X) * t, Y + (to.Y - Y) * t);

        public bool Equals(MapView o) => Scale == o.Scale && X == o.X && Y == o.Y;
        public override bool Equals(object o) => o is MapView v && Equals(v);
        public override int GetHashCode() => (Scale, X, Y).GetHashCode();
    }

    public static class MapCamera
    {
        /// <summary>
        /// The near view's scale: the wood is this many times as wide and as high as the page shows at once (2026-12-30
        /// Koudai-san).
        /// </summary>
        public const float NearScale = 1.5f;

        /// <summary>The part of the page the places may stand on: inside its drawn border and over the hint.</summary>
        public const float Left = 26f, Right = 1894f, Top = 120f, Bottom = 950f;

        /// <summary>
        /// How far the whole wood stands to the right, so that it is in the middle of the page: its places were laid out beside
        /// a panel, which went on 2027-01-02. What the picture has not got at its left is filled from the picture itself (MapArt.Turned).
        /// </summary>
        public const float Aside = 302f;

        public static readonly MapView Whole = new MapView(1f, Aside, 0f);

        /// <summary>The room kept round the middle of a place to go to: its landmark, and its sign or its arrow's word.</summary>
        private const float PadX = 36f, PadY = 50f;

        /// <summary>How long the map takes from one view to another.</summary>
        public const float MoveMs = 320f;

        /// <summary>
        /// The view round <paramref name="walker"/>: as near as <see cref="NearScale"/>, or less where the places in
        /// <paramref name="keep"/> (what the player can go to) would not all fit, and never past the wood's own edge.
        /// </summary>
        public static MapView Near(MapPoint walker, IEnumerable<MapPoint> keep)
        {
            float x0 = walker.X, x1 = walker.X, y0 = walker.Y, y1 = walker.Y;
            foreach (MapPoint p in keep)
            {
                x0 = Math.Min(x0, p.X);
                x1 = Math.Max(x1, p.X);
                y0 = Math.Min(y0, p.Y);
                y1 = Math.Max(y1, p.Y);
            }
            x0 -= PadX;
            x1 += PadX;
            y0 -= PadY;
            y1 += PadY;
            float s = Math.Max(1f, Math.Min(NearScale, Math.Min((Right - Left) / (x1 - x0), (Bottom - Top) / (y1 - y0))));
            return new MapView(s, Along(s, walker.X, x0, x1, Left, Right, Aside), Along(s, walker.Y, y0, y1, Top, Bottom, 0f));
        }

        // The shift along one axis: the walker in the window's middle, then what must be seen pulled in, then the wood's edge.
        private static float Along(float s, float walker, float a, float b, float from, float to, float aside)
        {
            float shift = (from + to) / 2f - s * walker;
            shift = Math.Max(from - s * a, Math.Min(to - s * b, shift));
            return Math.Max(to - s * (to - aside), Math.Min(from - s * (from - aside), shift));
        }
    }
}
