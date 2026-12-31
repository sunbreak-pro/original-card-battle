// The part of a picture inside a circle: a RawImage whose quad is a fan, so it needs no mask (a mask costs two draw calls
// an icon) and still takes ArtFilter's brightness. Its rim is not smoothed: a ring is drawn over it (Ocb.Face).
using System;
using Trial.Geometry;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Kit
{
    [AddComponentMenu("")]
    public sealed class ArtDisc : RawImage
    {
        private const int Sides = 40;

        /// <summary>
        /// The square of <paramref name="art"/> given in fractions of it from its top left, over x, y, size × size of
        /// <paramref name="parent"/>. It takes no pointer events.
        /// </summary>
        public static ArtDisc Make(RectTransform parent, Sprite art, float x, float y, float size, RectF crop, string name = "art-disc")
        {
            RectTransform rt = Ui.Div(parent, name, x, y, size, size);
            var d = rt.gameObject.AddComponent<ArtDisc>();
            d.raycastTarget = false;
            d.texture = ArtImage.TextureOf(art);
            d.color = Materials.VertexColor(Rgba.White);
            Rect uv = ArtImage.UvOf(art);
            d.uvRect = new Rect(uv.x + crop.X * uv.width, uv.y + (1f - crop.Y - crop.H) * uv.height, crop.W * uv.width, crop.H * uv.height);
            return d;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!texture) return;
            Rect r = rectTransform.rect, uv = uvRect;
            Color32 c = color;
            vh.AddVert(r.center, c, uv.center);
            for (int i = 0; i < Sides; i++)
            {
                double a = 2.0 * Math.PI * i / Sides;
                float dx = (float)Math.Cos(a) / 2f, dy = (float)Math.Sin(a) / 2f;
                vh.AddVert(new Vector3(r.center.x + dx * r.width, r.center.y + dy * r.height, 0f), c,
                    new Vector2(uv.center.x + dx * uv.width, uv.center.y + dy * uv.height));
            }
            for (int i = 0; i < Sides; i++) vh.AddTriangle(0, 1 + (i + 1) % Sides, 1 + i);
        }
    }
}
