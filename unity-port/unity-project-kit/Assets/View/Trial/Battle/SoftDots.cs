// Soft dots over a laid picture (#772): torn wisps of haze, points of light and round glows, each a quad with its own colour, size and turn.
// The shapes are painted once into one small texture from Depiction.FigureAura.Density, so there is no picture to import; or they
// are the drawings of a picture that holds several side by side (MakeOf).
using System;
using System.Collections.Generic;
using Depiction;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Battle
{
    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class SoftDots : MaskableGraphic
    {
        private const int Cell = 96, Shapes = FigureAura.Shapes;

        private static Texture2D _shapes;

        /// <summary>The dots, in px of a space `_w` × `_h` laid over the rect, y down. After changing them, call Changed.</summary>
        public readonly List<AuraDot> Dots = new List<AuraDot>();
        private float _w = 1f, _h = 1f;
        private Texture _picture;
        private Rect _uv = new Rect(0f, 0f, 1f, 1f);
        private int _count = Shapes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            if (_shapes) DestroyImmediate(_shapes);
            _shapes = null;
        }

        public static SoftDots Make(RectTransform parent, float x, float y, float w, float h, float spaceW, float spaceH, string name)
        {
            SoftDots dots = Ui.Div(parent, name, x, y, w, h).gameObject.AddComponent<SoftDots>();
            dots.raycastTarget = false;
            dots._w = spaceW;
            dots._h = spaceH;
            return dots;
        }

        /// <summary>As Make, with the `count` drawings side by side in `picture` for the shapes.</summary>
        public static SoftDots MakeOf(Sprite picture, int count, RectTransform parent, float x, float y, float w, float h, float spaceW, float spaceH, string name)
        {
            SoftDots dots = Make(parent, x, y, w, h, spaceW, spaceH, name);
            dots._picture = ArtImage.TextureOf(picture);
            dots._uv = ArtImage.UvOf(picture);
            dots._count = count;
            return dots;
        }

        public void Changed() => SetVerticesDirty();

        public override Texture mainTexture => _picture ? _picture : _shapes ? _shapes : _shapes = Paint();

        private static Texture2D Paint()
        {
            var texture = new Texture2D(Cell * Shapes, Cell, TextureFormat.RGBA32, true, Materials.ColorTexturesLinear)
            {
                name = "Trial SoftDots",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var pixels = new Color32[Cell * Shapes * Cell];
            for (int y = 0; y < Cell; y++)
                for (int x = 0; x < Cell * Shapes; x++)
                {
                    float d = FigureAura.Density(x / Cell, 2f * (x % Cell + 0.5f) / Cell - 1f, 2f * (y + 0.5f) / Cell - 1f);
                    pixels[y * Cell * Shapes + x] = new Color32(255, 255, 255, (byte)Math.Round(255f * d));
                }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float kx = r.width / _w, ky = r.height / _h;
            UIVertex v = UIVertex.simpleVert;
            foreach (AuraDot d in Dots)
            {
                if (d.Alpha <= 0.004f) continue;
                float x = r.xMin + d.X * kx, y = r.yMax - d.Y * ky, hw = d.W * kx / 2f, hh = d.H * ky / 2f;
                float cos = (float)Math.Cos(d.Turn), sin = (float)Math.Sin(d.Turn);
                v.color = Materials.VertexColor(Rgba.Bytes(d.Color.R, d.Color.G, d.Color.B, d.Alpha));
                int first = vh.currentVertCount;
                for (int i = 0; i < 4; i++)
                {
                    float sx = i == 0 || i == 1 ? -1f : 1f, sy = i == 1 || i == 2 ? 1f : -1f;
                    v.position = new Vector3(x + sx * hw * cos + sy * hh * sin, y - sx * hw * sin + sy * hh * cos, 0f);
                    v.uv0 = new Vector4(_uv.x + _uv.width * (d.Shape + (sx + 1f) / 2f) / _count, _uv.y + _uv.height * (sy + 1f) / 2f, 0f, 0f);
                    vh.AddVert(v);
                }
                vh.AddTriangle(first, first + 1, first + 2);
                vh.AddTriangle(first, first + 2, first + 3);
            }
        }
    }
}
