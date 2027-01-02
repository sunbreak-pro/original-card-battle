// A picture of a layer's map (MapArt, battle-visual-v1 §2.5): the page over the stage, a landmark, or a room's
// ink drawing on its disc of clean paper. It takes the CSS filter of its ancestors (the map dims while a fight engages). The texture is ArtImage's (the linear twin under the gamma target). Owned by EX-MAP.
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

        /// <summary>The same picture once more at the left of (0, 0), turned over or as it is (MapArt.Turned).</summary>
        public static void Beside(RectTransform parent, Sprite art, float w, float h, bool turned)
        {
            MapPicture p = Lay(parent, art, -w, 0f, w, h, "beside");
            if (turned) p._uv = new Rect(p._uv.xMax, p._uv.y, -p._uv.width, p._uv.height);
        }

        /// <summary>A room's drawing in a square of <paramref name="side"/>, on its disc of clean paper.</summary>
        public static MapPicture Room(RectTransform parent, Sprite art, float x, float y, float side)
        {
            BoxGraphic.Make(parent, MapArt.DiscCss, x, y, side, side, "ocbg-explore-room-paper").raycastTarget = false;
            return Lay(parent, art, x, y, side, side, "ocbg-explore-room");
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
            Color32 c = Materials.Vertex(_filter.Apply(new Rgba(1f, 1f, 1f, 1f)));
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

        private MapPictures(MapArt art)
        {
            _art = art;
            Ground = ArtImage.Load(art.Ground);
            Frame = ArtImage.Load(art.Frame);
        }

        /// <summary>The screen's pictures, or null when the layer has none or one of them is missing.</summary>
        public static MapPictures Of(ExplorationScreen scr)
        {
            if (scr?.Art == null) return null;
            foreach (string path in scr.Art.All())
                if (!ArtImage.Load(path)) return null;
            return new MapPictures(scr.Art);
        }

        public MapInks Inks => _art.Inks;

        /// <summary>Where a landmark's picture lies round its place (MapArt.MarkBox).</summary>
        public (float X, float Y, float Side) MarkBox(int mark, float footDown) => _art.MarkBox(mark, footDown);

        public Sprite Ground { get; }

        public Sprite Frame { get; }

        public Sprite Select => ArtImage.Load(_art.Select);

        /// <summary>A landmark (NodePanel.Mark) in full ink.</summary>
        public Sprite Mark(int mark) => ArtImage.Load(_art.Mark(mark));

        /// <summary>The same landmark, pale.</summary>
        public Sprite Pale(int mark) => ArtImage.Load(_art.Pale(mark));

        /// <summary>The arrow toward a place not seen yet.</summary>
        public Sprite Way(DungeonCore.WildWay way) => ArtImage.Load(_art.Way(way));

        public Sprite Cairn => ArtImage.Load(_art.Cairn);

        public Sprite Block(DungeonCore.WildBlock block) => ArtImage.Load(_art.Block(block));

        /// <summary>The drawing of what a place held, or null for a place not entered yet.</summary>
        public Sprite Room(int nodeId, DungeonCore.NodeKind kind) =>
            MapArt.HasRoom(kind) ? ArtImage.Load(_art.Room(kind, MapArt.VariantAt(nodeId, kind))) : null;

        /// <summary>The kind's first picture (the sheet's).</summary>
        public Sprite Room(DungeonCore.NodeKind kind) => ArtImage.Load(_art.Room(kind, 0));
    }
}
