// The painted picture of a tool or consumable (Trial.Geometry.ItemArt) as the screens lay it. The picture brings its own dark
// edge, which stands inside the size asked for.
using Trial.Geometry;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Kit
{
    public static class ItemPicture
    {
        /// <summary>Whether <paramref name="id"/> has a picture in this build.</summary>
        public static bool Has(string id) => ArtImage.Load(ItemArt.PathOf(id));

        /// <summary>The picture at x, y (size × size) of <paramref name="parent"/>, or null when there is none: the caller draws its line icon.</summary>
        public static RectTransform Make(RectTransform parent, string id, float x, float y, float size)
        {
            RawImage art = ArtImage.Lay(parent, ArtImage.Load(ItemArt.PathOf(id)), x, y, size, size, 0f, 0f, 1f, 1f, "item " + id);
            return art ? art.rectTransform : null;
        }
    }
}
