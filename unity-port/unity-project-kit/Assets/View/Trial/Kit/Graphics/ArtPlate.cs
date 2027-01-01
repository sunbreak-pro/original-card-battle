// A painted part of the screen: a Sprite over a box, whole or as a border-image (NineSlice), tinted, taking the CSS filter
// of its ancestors. A vertex colour can only multiply, so of grayscale only the tint's own colour is greyed: a part that
// has to lose its colour shows another picture. The texture is ArtImage's (the linear twin under the gamma target).
//
// What it draws is serialized, so a copy (Hud.CloneFace: the omen's plate flying to the stance list) draws the same.
using Trial.Geometry;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Kit
{
    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ArtPlate : MaskableGraphic, IFilterTarget
    {
        [SerializeField] private Texture _texture;
        [SerializeField] private Rect _uv = new Rect(0f, 0f, 1f, 1f);
        [SerializeField] private float _border, _slice, _sliceV;
        [SerializeField] private bool _mirror;
        [SerializeField] private Color _tint = Color.white;
        private ColorFilter _filter = ColorFilter.None;

        /// <summary>
        /// <paramref name="art"/> over x, y, w × h of <paramref name="parent"/>. With a border (px of the box) and a slice
        /// (that corner in fractions of the picture's width; <paramref name="sliceV"/> of its height where it is not square) the corners keep their size. It takes no pointer events, and a flex
        /// row does not count it as an item.
        /// </summary>
        public static ArtPlate Make(RectTransform parent, Sprite art, float x, float y, float w, float h,
            float border = 0f, float slice = 0f, bool mirror = false, string name = "plate", float sliceV = 0f)
        {
            RectTransform rt = Ui.Div(parent, name, x, y, w, h);
            var p = rt.gameObject.AddComponent<ArtPlate>();
            p.raycastTarget = false;
            p._border = border;
            p._slice = slice;
            p._sliceV = sliceV;
            p._mirror = mirror;
            p.Art = art;
            p.Tint = Rgba.White;
            Ocb.Absolute(p);
            return p;
        }

        /// <summary>The picture (null draws nothing).</summary>
        public Sprite Art
        {
            set
            {
                Texture t = value ? ArtImage.TextureOf(value) : null;
                Rect uv = value ? ArtImage.UvOf(value) : new Rect(0f, 0f, 1f, 1f);
                if (t == _texture && uv == _uv) return;
                _texture = t;
                _uv = uv;
                SetVerticesDirty();
                SetMaterialDirty();
            }
        }

        /// <summary>A straight sRGB multiplier of the picture (a white line drawing takes this colour).</summary>
        public Rgba Tint
        {
            get => new Rgba(_tint.r, _tint.g, _tint.b, _tint.a);
            set
            {
                var c = new Color(value.R, value.G, value.B, value.A);
                if (_tint == c) return;
                _tint = c;
                SetVerticesDirty();
            }
        }

        public override Texture mainTexture => _texture ? _texture : s_WhiteTexture;

        protected override void OnEnable()
        {
            base.OnEnable();
            _filter = UiNode.FilterAt(transform);
            Materials.GammaEncodingChanged += SetVerticesDirty;
        }

        protected override void OnDisable()
        {
            Materials.GammaEncodingChanged -= SetVerticesDirty;
            base.OnDisable();
        }

        public void SetInheritedFilter(ColorFilter filter)
        {
            if (_filter.Equals(filter)) return;
            _filter = filter;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!_texture) return;
            Rect r = rectTransform.rect;
            Color32 c = Materials.Vertex(_filter.Apply(Tint));
            foreach (SliceCell cell in NineSlice.Cells(r.width, r.height, _border, _slice, _mirror, _sliceV))
            {
                RectF b = cell.Box, u = cell.Uv;
                int n = vh.currentVertCount;
                Add(vh, r, c, b.X, b.Y, u.X, u.Y);
                Add(vh, r, c, b.X + b.W, b.Y, u.X + u.W, u.Y);
                Add(vh, r, c, b.X + b.W, b.Y + b.H, u.X + u.W, u.Y + u.H);
                Add(vh, r, c, b.X, b.Y + b.H, u.X, u.Y + u.H);
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n, n + 2, n + 3);
            }
        }

        // u, v: fractions of the picture, v down from its top (a texture's v runs up)
        private void Add(VertexHelper vh, Rect r, Color32 c, float x, float y, float u, float v)
        {
            var uv = new Vector2(_uv.x + u * _uv.width, _uv.y + (1f - v) * _uv.height);
            vh.AddVert(new Vector3(r.xMin + x, r.yMax - y, 0f), c, uv);
        }
    }
}
