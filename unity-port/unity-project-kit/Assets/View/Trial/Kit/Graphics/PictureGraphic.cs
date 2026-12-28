// A Sprite on a grid whose points can be moved (#772: an enemy's standing picture that sways, Depiction.FigureSway).
//
// The picture fills the graphic's box. Offsets holds a move per grid point, x then y in fractions of the box, y down,
// row by row from the top left; null = the picture as painted. The array is shared, not copied: whoever changes its
// values calls OffsetsChanged. Tint, the inherited CSS filter and Light only colour the points. A vertex colour cannot
// brighten a texture, so a filter above brightness 1 shows the picture as painted.
using System;
using Trial.Geometry;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Kit
{
    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PictureGraphic : MaskableGraphic, IFilterTarget
    {
        private Sprite _art;
        private int _columns = 1, _rows = 1;
        private float[] _offsets;
        private Func<float, float, float> _light;
        private Rgba _tint = Rgba.White;
        private ColorFilter _filter = ColorFilter.None;
        private bool _screenBlend;

        public static PictureGraphic Make(RectTransform parent, float w, float h, string name)
        {
            RectTransform rt = Ui.Div(parent, name, 0f, 0f, w, h);
            var g = rt.gameObject.AddComponent<PictureGraphic>();
            g.raycastTarget = false;
            return g;
        }

        public override Texture mainTexture
        {
            get
            {
                Texture shown = ArtImage.TextureOf(_art);
                return shown ? shown : s_WhiteTexture;
            }
        }

        public Sprite Art
        {
            get => _art;
            set
            {
                if (_art == value) return;
                _art = value;
                SetAllDirty();
            }
        }

        public Rgba Tint
        {
            get => _tint;
            set
            {
                if (_tint.Equals(value)) return;
                _tint = value;
                SetVerticesDirty();
            }
        }

        /// <summary>CSS mix-blend-mode: screen (Materials.ScreenBlend).</summary>
        public bool ScreenBlend
        {
            get => _screenBlend;
            set
            {
                if (_screenBlend == value) return;
                _screenBlend = value;
                material = value ? Materials.ScreenBlend : null;
                SetVerticesDirty();
            }
        }

        /// <summary>An alpha per point, by its place in box px (y down); null = 1 everywhere.</summary>
        public Func<float, float, float> Light
        {
            get => _light;
            set { _light = value; SetVerticesDirty(); }
        }

        public void SetGrid(int columns, int rows, float[] offsets)
        {
            if (offsets != null && offsets.Length != 2 * (columns + 1) * (rows + 1))
                throw new ArgumentException("Two values per grid point are needed.", nameof(offsets));
            _columns = columns;
            _rows = rows;
            _offsets = offsets;
            SetVerticesDirty();
        }

        public void OffsetsChanged() => SetVerticesDirty();

        public void SetInheritedFilter(ColorFilter filter)
        {
            if (_filter.Equals(filter)) return;
            _filter = filter;
            SetVerticesDirty();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _filter = UiNode.FilterAt(transform);
            Materials.GammaEncodingChanged += OnEncodingChanged;
        }

        protected override void OnDisable()
        {
            Materials.GammaEncodingChanged -= OnEncodingChanged;
            base.OnDisable();
        }

        // The texture changes too: the linear twin is for the gamma target only.
        private void OnEncodingChanged() => SetAllDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!_art || !_art.texture) return;
            Rect box = rectTransform.rect;
            Rect uv = ArtImage.UvOf(_art);
            bool raw = _screenBlend && Materials.ScreenBlend;
            Rgba tint = _filter.IsNone ? _tint : _filter.Apply(_tint);
            Color32 plain = raw ? Materials.Raw(tint) : Materials.Vertex(tint);
            var v = new UIVertex { normal = Vector3.back, tangent = new Vector4(1f, 0f, 0f, -1f), color = plain };
            for (int r = 0, i = 0; r <= _rows; r++)
                for (int c = 0; c <= _columns; c++, i++)
                {
                    float fx = (float)c / _columns, fy = (float)r / _rows;
                    float dx = _offsets != null ? _offsets[2 * i] : 0f, dy = _offsets != null ? _offsets[2 * i + 1] : 0f;
                    v.position = new Vector3(box.xMin + (fx + dx) * box.width, box.yMax - (fy + dy) * box.height, 0f);
                    v.uv0 = new Vector4(uv.x + fx * uv.width, uv.y + (1f - fy) * uv.height, 0f, 0f);
                    if (_light != null)
                    {
                        Color32 lit = plain;
                        lit.a = (byte)Mathf.RoundToInt(plain.a * Mathf.Clamp01(_light(fx * box.width, fy * box.height)));
                        v.color = lit;
                    }
                    vh.AddVert(v);
                }
            for (int r = 0; r < _rows; r++)
                for (int c = 0; c < _columns; c++)
                {
                    int a = r * (_columns + 1) + c, b = a + _columns + 1;
                    vh.AddTriangle(a, a + 1, b);
                    vh.AddTriangle(b, a + 1, b + 1);
                }
        }
    }
}
