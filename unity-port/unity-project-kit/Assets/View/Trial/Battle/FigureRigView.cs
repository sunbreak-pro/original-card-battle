// Draws the player's cut-up standing picture (#772, Depiction.FigureRig): one laid picture per part, bent on its grid, with the
// light behind the blade between them, and the white flash cut to the same parts.
using System;
using System.Collections.Generic;
using Depiction;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Trial.Battle
{
    internal sealed class FigureRigView
    {
        private sealed class Part
        {
            public RawImage Art, Cut;
            public PictureSway ArtSway, CutSway;
            public BoxGraphic Fill;
            public float[] Moves;
        }

        private readonly FigureRig _rig;
        private readonly Part[] _parts;
        private readonly RigTrailView _trail;
        private readonly RigSheet _sheet;
        private readonly RigGhosts _ghosts;
        private readonly StrengthLight _light = new StrengthLight();
        private readonly SoftDots _dots, _front;
        private readonly ElementDust _dust = new ElementDust();
        private float _footWas = float.NaN;
        /// <summary>A walk that follows the blow takes the step in over; the stride lets go of it at this rate (stage px per ms).</summary>
        private const float LetGo = 0.2f;

        private float _breath, _strodeFrom, _carried;
        private bool _walked;
        private float _frozen;

        private FigureRigView(FigureRig rig, Part[] parts, RigTrailView trail, RigSheet sheet, SoftDots dots, SoftDots front, RigGhosts ghosts)
        {
            _ghosts = ghosts;
            _dots = dots;
            _front = front;
            _sheet = sheet;
            _rig = rig;
            _parts = parts;
            _trail = trail;
            Draw(true);
        }

        /// <summary>
        /// The rig of `artId` over its standing picture's rect in `art`, its flash in `flash`; null when the figure is not cut
        /// into parts or the shelf misses one of them (the standing picture then stays whole).
        /// </summary>
        public static FigureRigView Of(string artId, RectTransform art, RectTransform flash, ArtRect picture)
        {
            FigureRig rig = FigureRig.Of(artId);
            Sprite[] sprites = rig != null ? FigureArtShelf.PartsOf(artId, FigureRig.Parts.Count) : null;
            if (sprites == null || !(picture.W > 0f)) return null;
            float kx = picture.W / FigureRig.PictureW, ky = picture.H / FigureRig.PictureH;
            var parts = new Part[sprites.Length];
            RigTrailView trail = null;
            SoftDots dots = SoftDots.Make(art, picture.X, picture.Y, picture.W, picture.H, FigureRig.PictureW, FigureRig.PictureH, "ocbg-battle-strength");   // before the parts: behind them
            var reach = new ArtRect(picture.X - picture.W * 1.5f, picture.Y - picture.H * 0.25f, picture.W * 4f, picture.H * 1.35f);
            RectTransform ghosts = Ui.Div(art, "ocbg-battle-rig-ghosts", reach.X, reach.Y, reach.W, reach.H);
            for (int i = 0; i < parts.Length; i++)
            {
                RigPart p = FigureRig.Parts[i];
                if (i == FigureRig.Sword) trail = RigTrailView.Make(art, picture);
                float x = picture.X + p.X * kx, y = picture.Y + p.Y * ky, w = p.W * kx, h = p.H * ky;
                var part = new Part { Moves = new float[2 * p.PointCount] };
                part.Art = ArtImage.Lay(art, sprites[i], x, y, w, h, 0f, 0f, 1f, 1f, "ocbg-battle-rig-" + p.Name);
                ArtFilter.On(part.Art);
                part.ArtSway = PictureSway.On(part.Art, p.Columns, p.Rows, part.Moves);
                part.Cut = ArtImage.Lay(flash, sprites[i], x, y, w, h, 0f, 0f, 1f, 1f, "ocbg-battle-rig-flash-" + p.Name);
                part.CutSway = PictureSway.On(part.Cut, p.Columns, p.Rows, part.Moves);
                part.Cut.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                // A turned part leaves its own rect far behind, so its fill covers all the figure can reach.
                part.Fill = BoxGraphic.Make(part.Cut.rectTransform, "background: #ffffff", -picture.W, -picture.H, 2f * picture.W + w, 2f * picture.H + h,
                    "ocbg-battle-rig-flash-fill");
                parts[i] = part;
            }
            var arts = new RawImage[parts.Length];
            for (int i = 0; i < arts.Length; i++) arts[i] = parts[i].Art;
            RigSheet sheet = RigSheet.Make(art, arts, new ArtRect(picture.X - picture.W * 0.5f, picture.Y, picture.W * 2f, picture.H * 1.1f));
            SoftDots front = SoftDots.Make(art, picture.X, picture.Y, picture.W, picture.H, FigureRig.PictureW, FigureRig.PictureH, "ocbg-battle-element");
            return new FigureRigView(rig, parts, trail, sheet, dots, front, RigGhosts.Make(ghosts, arts));
        }

        /// <summary>The body's picture: what stands for the figure's one picture.</summary>
        public RawImage Picture => _parts[FigureRig.Body].Art;

        /// <summary>FigureView.SetPose at footX (stage px): a blow each time it is asked for, one that lands on him too; standing sends him home.</summary>
        public void Pose(FigurePose pose, float contactMs, float footX)
        {
            if (CssTime.ReducedMotion) return;
            if (pose == FigurePose.Act)
            {
                if (Motion == null) _rig.Attack(contactMs / 1000f);
                else _rig.Attack(Motion, contactMs / 1000f, Cuts);
                StandAt(footX);
            }
            else if (pose == FigurePose.Hit)
            {
                _frozen = 0f;
                _rig.Hit();
            }
            else if (pose == FigurePose.Idle) _rig.SendHome();
        }

        /// <summary>The motion of the blows to come (TechniqueMotions), or null for the one cut.</summary>
        public string Motion { get; set; }

        /// <summary>The motion's own cuts land one after another (CutRun), not its one blow.</summary>
        public bool Cuts { get; set; }

        /// <summary>FigureRig.Played.</summary>
        public float Played => _rig.Played;

        /// <summary>The next attack is strengthened, and the colour of the light that shows it.</summary>
        public bool Strengthened { get; set; }
        public StrengthTone Tone { get; set; }

        /// <summary>Plays Motion at once, at footX (stage px), and goes home by itself.</summary>
        public void Act(float footX)
        {
            if (CssTime.ReducedMotion || Motion == null) return;
            _rig.Act(Motion);
            StandAt(footX);
        }

        private void StandAt(float footX)
        {
            _strodeFrom = footX;
            _carried = 0f;
            _walked = false;
            _frozen = 0f;
        }

        /// <summary>The whole figure stands still for the next `ms` of the battle's time, the light behind the blade with it.</summary>
        public void Freeze(float ms) => _frozen = Math.Max(0f, ms);

        /// <summary>He goes down on a knee over `ms`; false with reduced motion, which keeps the figure still.</summary>
        public bool Down(float ms)
        {
            if (CssTime.ReducedMotion) return false;
            _frozen = 0f;
            Strengthened = false;
            _rig.Down(ms / 1000f);
            return true;
        }

        /// <summary>While he fades, his parts are shown as one picture: each fading by itself would show the part behind it.</summary>
        public bool Fading { set { if (_sheet) _sheet.Shown = value; } }

        public void Rest()
        {
            Fading = false;
            _rig.Rest();
            _light.Clear();
            _dust.Clear();
            if (_ghosts) _ghosts.Clear();
            _footWas = float.NaN;
            ShowDots();
            Draw(true);
        }

        /// <summary>One frame: the motions on the battle's time, the breath on real time. `footX` is in stage px, `scale` stage px per picture px.</summary>
        public void Step(float dtSceneMs, float dtRealMs, float footX, float scale, bool walking, bool flashShown)
        {
            if (CssTime.ReducedMotion)
            {
                if (_rig.Moving) Rest();
                return;
            }
            if (!(scale > 0f)) return;
            float still = Math.Min(_frozen, dtSceneMs);
            _frozen -= still;
            dtSceneMs -= still;
            _breath += Math.Min(dtRealMs, 100f) / 1000f;
            _walked |= walking;
            _carried = _walked ? Math.Max(0f, _carried - LetGo * dtSceneMs) : footX - _strodeFrom;
            _rig.Step(dtSceneMs / 1000f, _breath, footX / scale, _carried / scale);
            Draw(flashShown);
            if (_ghosts) _ghosts.Step(dtSceneMs, _rig.Ghost, footX);
            bool lit = _light.Shown || _dust.Any;
            foreach (ElementBurst burst in _rig.Thrown) _dust.Throw(burst, _rig.Moved, scale);
            _rig.Thrown.Clear();
            _dust.Step(dtSceneMs / 1000f, float.IsNaN(_footWas) ? 0f : footX / scale - _footWas);
            _footWas = footX / scale;
            _light.Step(dtSceneMs / 1000f, _rig.Light > 0f ? _rig.Light : Strengthened ? StrengthLight.Held : 0f, _rig.Gathers, Tone, _rig.Moved);
            if (lit || _light.Shown || _dust.Any) ShowDots();
        }

        private void ShowDots()
        {
            _dots.Dots.Clear();
            _dots.Dots.AddRange(_dust.Behind);
            _dots.Dots.AddRange(_light.Dots);
            _dots.Changed();
            _front.Dots.Clear();
            _front.Dots.AddRange(_dust.Front);
            _front.Changed();
        }

        public void Tint(Rgba color)
        {
            foreach (Part p in _parts)
                if (p.Fill) p.Fill.Tint = color;
        }

        private void Draw(bool flash)
        {
            for (int i = 0; i < _parts.Length; i++)
            {
                Part p = _parts[i];
                bool shown = _rig.Shown(i);
                if (p.Art && p.Art.enabled != shown) p.Art.enabled = shown;
                if (p.Cut && p.Cut.gameObject.activeSelf != shown) p.Cut.gameObject.SetActive(shown);
                if (!shown) continue;
                _rig.Moves(i, p.Moves);
                if (p.ArtSway) p.ArtSway.Changed();
                if (flash && p.CutSway) p.CutSway.Changed();
            }
            if (_trail) _trail.Show(_rig.Trail, _rig.TrailTint);
        }
    }

    /// <summary>The parts of the figure drawn over each other into one picture, which stands in their place while it is shown.</summary>
    [AddComponentMenu("")]
    [RequireComponent(typeof(RawImage))]
    internal sealed class RigSheet : MonoBehaviour
    {
        // Texture px per stage px: a 1440p screen shows the stage at 1.33.
        private const float Density = 1.5f;
        private static readonly int MainTex = Shader.PropertyToID("_MainTex"), SampleAdd = Shader.PropertyToID("_TextureSampleAdd");
        private static readonly List<Vector3> Points = new List<Vector3>();
        private static readonly List<Vector4> Uvs = new List<Vector4>();
        private static readonly List<Color32> Colors = new List<Color32>();
        private static readonly List<int> Corners = new List<int>();

        private RawImage _img;
        private RawImage[] _parts;
        private Mesh[] _meshes;
        private RenderTexture _rt;
        private CommandBuffer _cmd;
        private MaterialPropertyBlock _block;
        private bool _shown, _outline;

        /// <summary>`frame` is all the parts can reach: moved, they leave the picture's own rect.</summary>
        public static RigSheet Make(RectTransform parent, RawImage[] parts, ArtRect frame)
        {
            RectTransform rt = Ui.Div(parent, "ocbg-battle-rig-sheet", frame.X, frame.Y, frame.W, frame.H);
            RawImage img = rt.gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            img.color = Materials.VertexColor(Rgba.White);
            img.enabled = false;
            ArtFilter.On(img);
            RigSheet sheet = rt.gameObject.AddComponent<RigSheet>();
            sheet._img = img;
            sheet._parts = parts;
            sheet._meshes = new Mesh[parts.Length];
            return sheet;
        }

        /// <summary>
        /// The parts' common outline in one flat colour, for a light over them. A fill per part would be twice as strong where two
        /// parts overlap, which shows the cuts. The parts themselves stay visible under it.
        /// </summary>
        public static RigSheet MakeOutline(RectTransform parent, RawImage[] parts, ArtRect frame)
        {
            RigSheet sheet = Make(parent, parts, frame);
            sheet._outline = true;
            return sheet;
        }

        public Rgba Tint { set { _img.color = Materials.VertexColor(value); } }

        public bool Shown
        {
            set
            {
                if (_shown == value) return;
                _shown = value;
                bool painted = value && Paint();
                if (!painted) Release();
                _img.enabled = painted;
                if (_outline) return;
                // Not `enabled`: a part switched off loses the mesh the sheet is painted from.
                foreach (RawImage p in _parts)
                    if (p) p.canvasRenderer.SetAlpha(painted ? 0f : 1f);
            }
        }

        private void LateUpdate()
        {
            if (_shown && _rt) Paint();
        }

        /// <summary>False when there was nothing to paint: the parts then stay as they are.</summary>
        private bool Paint()
        {
            var frame = (RectTransform)transform;
            Rect r = frame.rect;
            if (!_rt)
            {
                int w = Mathf.CeilToInt(r.width * Density), h = Mathf.CeilToInt(r.height * Density);
                if (w < 1 || h < 1) return false;
                // UNorm, as the gamma target: the parts' colours are kept as they are drawn there.
                _rt = new RenderTexture(new RenderTextureDescriptor(w, h, Materials.ColorTexturesLinear ? GraphicsFormat.R8G8B8A8_UNorm : GraphicsFormat.R8G8B8A8_SRGB, GraphicsFormat.None))
                {
                    name = "Trial RigSheet",
                    hideFlags = HideFlags.DontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                };
                _rt.Create();
                _img.texture = _rt;
            }
            _cmd = _cmd ?? new CommandBuffer { name = "Trial RigSheet" };
            _block = _block ?? new MaterialPropertyBlock();
            _cmd.Clear();
            _cmd.SetRenderTarget(_rt);
            // The added white overruns the paint's own colour, and clear white keeps the outline's soft edge from darkening.
            _cmd.ClearRenderTarget(false, true, _outline ? new Color(1f, 1f, 1f, 0f) : Color.clear);
            _block.SetVector(SampleAdd, _outline ? new Vector4(2f, 2f, 2f, 0f) : Vector4.zero);
            _cmd.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(r.xMin, r.xMax, r.yMin, r.yMax, -1f, 1f));
            Matrix4x4 toFrame = frame.worldToLocalMatrix;
            bool any = false;
            for (int i = 0; i < _parts.Length; i++)
            {
                RawImage p = _parts[i];
                if (!p || !p.enabled || !p.texture || !Copy(p.canvasRenderer.GetMesh(), ref _meshes[i])) continue;
                _block.SetTexture(MainTex, p.texture);
                _cmd.DrawMesh(_meshes[i], toFrame * p.rectTransform.localToWorldMatrix, Materials.Ui, 0, 0, _block);
                any = true;
            }
            if (any) UnityEngine.Graphics.ExecuteCommandBuffer(_cmd);
            return any;
        }

        /// <summary>The canvas's mesh has no vertex buffer of its own, so drawing it directly draws nothing: its points go into a mesh that has.</summary>
        internal static bool Copy(Mesh from, ref Mesh to)
        {
            if (!from || from.vertexCount == 0) return false;
            if (!to)
            {
                to = new Mesh { name = "Trial RigSheet part", hideFlags = HideFlags.DontSave };
                to.MarkDynamic();
            }
            from.GetVertices(Points);
            from.GetUVs(0, Uvs);
            from.GetColors(Colors);
            from.GetTriangles(Corners, 0);
            to.Clear();
            to.SetVertices(Points);
            to.SetUVs(0, Uvs);
            to.SetColors(Colors);
            to.SetTriangles(Corners, 0);
            return true;
        }

        private void Release()
        {
            if (_img) _img.texture = null;
            if (!_rt) return;
            _rt.Release();
            Destroy(_rt);
            _rt = null;
        }

        private void OnDestroy()
        {
            Release();
            _cmd?.Release();
            if (_meshes == null) return;
            foreach (Mesh m in _meshes)
                if (m) Destroy(m);
        }
    }

    /// <summary>The light the blade leaves behind it: a soft band between the tip's path and a point down the blade.</summary>
    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class RigTrailView : MaskableGraphic
    {
        // Across the band from past the tip to the inner end: where, and how much of the light.
        private static readonly (float At, float Light)[] Band = { (-0.06f, 0f), (0.08f, 0.8f), (0.25f, 1f), (0.6f, 0.45f), (1f, 0f) };
        private const float Strength = 0.5f;
        private int _tint = -1;

        private readonly List<RigTrailPoint> _points = new List<RigTrailPoint>();

        public static RigTrailView Make(RectTransform parent, ArtRect picture)
        {
            RigTrailView t = Ui.Div(parent, "ocbg-battle-rig-trail", picture.X, picture.Y, picture.W, picture.H).gameObject.AddComponent<RigTrailView>();
            t.raycastTarget = false;
            return t;
        }

        public void Show(IReadOnlyList<RigTrailPoint> points, int tint)
        {
            _tint = tint;
            if (points.Count == 0 && _points.Count == 0) return;
            _points.Clear();
            for (int i = 0; i < points.Count; i++) _points.Add(points[i]);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_points.Count < 2) return;
            Rect r = rectTransform.rect;
            float kx = r.width / FigureRig.PictureW, ky = r.height / FigureRig.PictureH;
            byte red = (byte)(_tint < 0 ? 255 : _tint >> 16), green = (byte)(_tint < 0 ? 240 : (_tint >> 8) & 255), blue = (byte)(_tint < 0 ? 212 : _tint & 255);
            UIVertex v = UIVertex.simpleVert;
            for (int i = 0; i < _points.Count; i++)
            {
                RigTrailPoint p = _points[i];
                for (int b = 0; b < Band.Length; b++)
                {
                    float x = p.Tip.X + (p.Inner.X - p.Tip.X) * Band[b].At, y = p.Tip.Y + (p.Inner.Y - p.Tip.Y) * Band[b].At;
                    v.position = new Vector3(r.xMin + x * kx, r.yMax - y * ky, 0f);
                    v.color = Materials.VertexColor(Rgba.Bytes(red, green, blue, Strength * Band[b].Light * (float)Math.Pow(p.Fresh, 1.6)));
                    vh.AddVert(v);
                    if (i == 0 || b == 0) continue;
                    int at = i * Band.Length + b, before = at - Band.Length;
                    vh.AddTriangle(before - 1, before, at - 1);
                    vh.AddTriangle(at - 1, before, at);
                }
            }
        }
    }
}
