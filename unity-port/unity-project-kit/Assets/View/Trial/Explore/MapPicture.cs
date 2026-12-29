// A picture of the first layer's map (MapArt, battle-visual-v1 §2.5): the page over the stage, or a room's ink drawing on
// its disc of clean paper. It takes a fade (a room far off is paler ink) and the CSS filter of its ancestors (the map
// dims while a fight engages). The texture is ArtImage's (the linear twin under the gamma target). Owned by EX-MAP.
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
        private float _ink = 1f;
        private ColorFilter _filter = ColorFilter.None;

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

        /// <summary>A room's drawing in a square of <paramref name="side"/>, on its disc of clean paper.</summary>
        public static MapPicture Room(RectTransform parent, Sprite art, float x, float y, float side)
        {
            BoxGraphic.Make(parent, MapArt.DiscCss, x, y, side, side, "ocbg-explore-room-paper").raycastTarget = false;
            return Lay(parent, art, x, y, side, side, "ocbg-explore-room");
        }

        /// <summary>The picture's opacity (MapArt.InkOf).</summary>
        public float Ink
        {
            set
            {
                if (_ink == value) return;
                _ink = value;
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
            Color32 c = Materials.Vertex(_filter.Apply(new Rgba(1f, 1f, 1f, _ink)));
            Add(vh, r, c, 0f, 0f);
            Add(vh, r, c, r.width, 0f);
            Add(vh, r, c, r.width, r.height);
            Add(vh, r, c, 0f, r.height);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(0, 2, 3);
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

        /// <summary>One drawing of a wood (MapForests lays them).</summary>
        public Sprite Forest(int variant) => ArtImage.Load(_art.Forest(variant));

        public Sprite Room(NodePanel n) => ArtImage.Load(_art.Room(n.Kind, _variants.TryGetValue(n.Id, out int v) ? v : 0));

        /// <summary>The kind's first picture (the sheet's).</summary>
        public Sprite Room(DungeonCore.NodeKind kind) => ArtImage.Load(_art.Room(kind, 0));
    }
}
