// A painted part of the map (MapArt, battle-visual-v1 §2.5): a whole picture over a box, or a tunnel's ribbon cut out of
// a picture that covers the stage, so that a tunnel shows the floor painted where it runs. Both take a tint (a room far
// off is the same picture, darker) and the CSS filter of their ancestors (the map dims while a fight engages). The
// texture is ArtImage's (the linear twin under the gamma target). Owned by EX-MAP.
using System.Collections.Generic;
using Exploration;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Explore
{
    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapPicture : MaskableGraphic, IFilterTarget
    {
        private Texture _texture;
        private Rect _uv = new Rect(0f, 0f, 1f, 1f);
        private Rgba _tint = Rgba.White;
        private ColorFilter _filter = ColorFilter.None;
        private IReadOnlyList<RibbonRow> _lip, _ribbon;

        /// <summary><paramref name="art"/> over x, y, w × h of <paramref name="parent"/>. It takes no pointer events.</summary>
        public static MapPicture Lay(RectTransform parent, Sprite art, float x, float y, float w, float h, string name)
        {
            RectTransform rt = Ui.Div(parent, name, x, y, w, h);
            var p = rt.gameObject.AddComponent<MapPicture>();
            p.raycastTarget = false;
            p._texture = ArtImage.TextureOf(art);
            p._uv = ArtImage.UvOf(art);
            Ocb.Absolute(p);
            return p;
        }

        /// <summary>A tunnel's ribbon over the stage: the dark lip of rock, and on it the part of <paramref name="art"/> it runs over.</summary>
        public static MapPicture Along(RectTransform parent, Sprite art, IReadOnlyList<RibbonRow> lip, IReadOnlyList<RibbonRow> ribbon, string name)
        {
            MapPicture p = Lay(parent, art, 0f, 0f, ExploreStyle.StageW, ExploreStyle.StageH, name);
            p.SetRibbon(lip, ribbon);
            return p;
        }

        public void SetRibbon(IReadOnlyList<RibbonRow> lip, IReadOnlyList<RibbonRow> ribbon)
        {
            _lip = lip;
            _ribbon = ribbon;
            SetVerticesDirty();
        }

        /// <summary>A straight sRGB multiplier of the picture.</summary>
        public ArtTint Tint
        {
            set
            {
                var c = new Rgba(value.R, value.G, value.B, 1f);
                if (_tint.Equals(c)) return;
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
            Rgba lit = _filter.Apply(_tint);
            if (_ribbon == null)
            {
                Color32 c = Materials.Vertex(lit);
                Add(vh, r, c, 0f, 0f);
                Add(vh, r, c, r.width, 0f);
                Add(vh, r, c, r.width, r.height);
                Add(vh, r, c, 0f, r.height);
                vh.AddTriangle(0, 1, 2);
                vh.AddTriangle(0, 2, 3);
                return;
            }
            // the lip: the texture multiplied to black
            Rows(vh, r, _lip, new Rgba(0f, 0f, 0f, MapArt.LipAlpha));
            Rows(vh, r, _ribbon, lit);
        }

        private void Rows(VertexHelper vh, Rect r, IReadOnlyList<RibbonRow> rows, Rgba colour)
        {
            if (rows == null) return;
            Color32 solid = Materials.Vertex(colour), clear = Materials.Vertex(new Rgba(colour.R, colour.G, colour.B, 0f));
            for (int i = 0; i < rows.Count; i++)
            {
                RibbonRow row = rows[i];
                int n = vh.currentVertCount;
                Add(vh, r, clear, row.OuterA.X, row.OuterA.Y);
                Add(vh, r, solid, row.InnerA.X, row.InnerA.Y);
                Add(vh, r, solid, row.InnerB.X, row.InnerB.Y);
                Add(vh, r, clear, row.OuterB.X, row.OuterB.Y);
                if (i == 0) continue;
                for (int k = 0; k < 3; k++)
                {
                    int a = n - 4 + k;
                    vh.AddTriangle(a, a + 1, n + k + 1);
                    vh.AddTriangle(a, n + k + 1, n + k);
                }
            }
        }

        // x, y: px of the box, y down from its top; the picture spans the box
        private void Add(VertexHelper vh, Rect r, Color32 c, float x, float y)
        {
            var uv = new Vector2(_uv.x + x / r.width * _uv.width, _uv.y + (1f - y / r.height) * _uv.height);
            vh.AddVert(new Vector3(r.xMin + x, r.yMax - y, 0f), c, uv);
        }
    }

    /// <summary>The pictures of the map on screen, all found (null: the layer is drawn in its colours).</summary>
    public sealed class MapPictures
    {
        private readonly MapArt _art;
        private readonly IReadOnlyDictionary<int, int> _variants;

        private MapPictures(MapArt art, IReadOnlyDictionary<int, int> variants)
        {
            _art = art;
            _variants = variants;
            Ground = ArtImage.Load(art.Ground);
            Passage = ArtImage.Load(art.Passage);
        }

        /// <summary>The screen's pictures, or null when the layer has none or one of them is missing.</summary>
        public static MapPictures Of(ExplorationScreen scr)
        {
            if (scr?.Art == null) return null;
            foreach (string path in scr.Art.All())
                if (!ArtImage.Load(path)) return null;
            return new MapPictures(scr.Art, MapArt.Assign(scr.Nodes));
        }

        public Sprite Ground { get; }
        public Sprite Passage { get; }

        public Sprite Room(NodePanel n) => ArtImage.Load(_art.Room(n.Kind, _variants.TryGetValue(n.Id, out int v) ? v : 0));

        /// <summary>The kind's first picture (the sheet's).</summary>
        public Sprite Room(DungeonCore.NodeKind kind) => ArtImage.Load(_art.Room(kind, 0));
    }
}
