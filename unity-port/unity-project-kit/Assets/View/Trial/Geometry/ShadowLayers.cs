// box-shadow layer lists compared and split without allocating: a graphic asked every frame for the shadows it already
// draws (a keyframe that holds a layer still) must not mesh them again, and the comparison runs every frame, so it
// makes no garbage of its own. Layers are compared bit for bit: a value "close enough" to the drawn one is still a
// different picture, and a held keyframe value repeats exactly from frame to frame.
using System.Collections.Generic;

namespace Trial.Geometry
{
    public static class ShadowLayers
    {
        /// <summary>The same layer, bit for bit (BoxShadow.Equals allows 1e-4 px and 1/1024 of colour).</summary>
        public static bool Identical(BoxShadow a, BoxShadow b) =>
            a.X == b.X && a.Y == b.Y && a.Blur == b.Blur && a.Spread == b.Spread && a.Inset == b.Inset
            && a.Color.R == b.Color.R && a.Color.G == b.Color.G && a.Color.B == b.Color.B && a.Color.A == b.Color.A;

        /// <summary>
        /// Whether drawn holds exactly the layers [start, start + count) of source (null holds none). Indexed through
        /// the interface, never enumerated, so it allocates nothing.
        /// </summary>
        public static bool SameRange(IReadOnlyList<BoxShadow> drawn, IReadOnlyList<BoxShadow> source, int start, int count)
        {
            int n = drawn?.Count ?? 0;
            if (n != count) return false;
            for (int i = 0; i < count; i++)
                if (!Identical(drawn[i], source[start + i])) return false;
            return true;
        }

        /// <summary>
        /// Where a list splits between a box and a box drawn under it: the layers before `from` stay on the box, the
        /// rest go under it. A list with an inset layer at or after `from` stays whole (list.Count): an inset shadow
        /// paints over the background, so the box under it cannot draw it.
        /// </summary>
        public static int SplitAt(IReadOnlyList<BoxShadow> list, int from)
        {
            int n = list?.Count ?? 0;
            if (from < 0) from = 0;
            if (from >= n) return n;
            for (int i = from; i < n; i++)
                if (list[i].Inset) return n;
            return from;
        }
    }
}
