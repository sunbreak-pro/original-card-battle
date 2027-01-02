// The copies of himself the hero leaves behind in a technique, in the colour of its 流派's element (command_battle_v1 §5.2.4). The
// prototype's (command-battle/game: rig.js, fig.gs): one every 28 ms, each staying where it was drawn and gone in 260 ms.
// Departs from it: a copy is the outline in one colour, where the prototype lets a fifth of the picture show through.
using System.Collections.Generic;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Trial.Battle
{
    [AddComponentMenu("")]
    [RequireComponent(typeof(RawImage))]
    internal sealed class RigGhosts : MonoBehaviour
    {
        private const float EveryMs = 28f, LastsMs = 260f, Strength = 0.55f;
        private static readonly int MainTex = Shader.PropertyToID("_MainTex"), SampleAdd = Shader.PropertyToID("_TextureSampleAdd"), Tint = Shader.PropertyToID("_Color");

        /// <summary>UI/Default adds to the texture's colour and never takes from it: this much is added and divided out again by _Color, so that the picture's own colour drowns and only its alpha is left.</summary>
        private const float Drown = 100f;
        private static readonly List<Color32> Colors = new List<Color32>();

        private sealed class Ghost
        {
            public Mesh[] Meshes;
            public Matrix4x4[] At;
            public bool[] Drawn;
            public float Age, FootX;
            public int Tint;
        }

        private readonly List<Ghost> _ghosts = new List<Ghost>();
        private readonly Stack<Ghost> _spare = new Stack<Ghost>();
        private RawImage _img;
        private RawImage[] _parts;
        private RenderTexture _rt;
        private CommandBuffer _cmd;
        private MaterialPropertyBlock _block;
        private float _since = EveryMs;

        /// <summary>`reach` lies behind the parts in the figure and holds all the copies can cover.</summary>
        public static RigGhosts Make(RectTransform reach, RawImage[] parts)
        {
            RawImage img = reach.gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            img.color = Materials.VertexColor(Rgba.White);
            img.enabled = false;
            RigGhosts ghosts = reach.gameObject.AddComponent<RigGhosts>();
            ghosts._img = img;
            ghosts._parts = parts;
            return ghosts;
        }

        /// <summary>`tint`: the colour of a copy left now, -1 for none; `footX`: where the figure stands (stage px).</summary>
        public void Step(float ms, int tint, float footX)
        {
            _since += ms;
            for (int i = _ghosts.Count - 1; i >= 0; i--)
            {
                _ghosts[i].Age += ms;
                if (_ghosts[i].Age < LastsMs) continue;
                _spare.Push(_ghosts[i]);
                _ghosts.RemoveAt(i);
            }
            if (tint >= 0 && _since >= EveryMs)
            {
                _since = 0f;
                Leave(tint, footX);
            }
            bool any = _ghosts.Count > 0 && Paint(footX);
            if (_img.enabled != any) _img.enabled = any;
        }

        public void Clear()
        {
            foreach (Ghost g in _ghosts) _spare.Push(g);
            _ghosts.Clear();
            _since = EveryMs;
            if (_img) _img.enabled = false;
        }

        private void Leave(int tint, float footX)
        {
            Ghost g = _spare.Count > 0 ? _spare.Pop() : new Ghost { Meshes = new Mesh[_parts.Length], At = new Matrix4x4[_parts.Length], Drawn = new bool[_parts.Length] };
            g.Age = 0f;
            g.FootX = footX;
            g.Tint = tint;
            Matrix4x4 toFrame = transform.worldToLocalMatrix;
            for (int i = 0; i < _parts.Length; i++)
            {
                RawImage p = _parts[i];
                g.Drawn[i] = p && p.enabled && p.texture && RigSheet.Copy(p.canvasRenderer.GetMesh(), ref g.Meshes[i]);
                if (g.Drawn[i]) g.At[i] = toFrame * p.rectTransform.localToWorldMatrix;
            }
            _ghosts.Add(g);
        }

        private bool Paint(float footX)
        {
            var frame = (RectTransform)transform;
            Rect r = frame.rect;
            if (!_rt)
            {
                int w = Mathf.CeilToInt(r.width), h = Mathf.CeilToInt(r.height);
                if (w < 1 || h < 1) return false;
                _rt = new RenderTexture(new RenderTextureDescriptor(w, h, Materials.ColorTexturesLinear ? GraphicsFormat.R8G8B8A8_UNorm : GraphicsFormat.R8G8B8A8_SRGB, GraphicsFormat.None))
                {
                    name = "Trial RigGhosts",
                    hideFlags = HideFlags.DontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                };
                _rt.Create();
                _img.texture = _rt;
            }
            _cmd = _cmd ?? new CommandBuffer { name = "Trial RigGhosts" };
            _block = _block ?? new MaterialPropertyBlock();
            _cmd.Clear();
            _cmd.SetRenderTarget(_rt);
            // Cleared to the copies' own colour with no alpha, so that their soft edges keep it.
            Color ground = ColorOf(_ghosts[_ghosts.Count - 1].Tint, 0f);
            _cmd.ClearRenderTarget(false, true, ground);
            _cmd.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(r.xMin, r.xMax, r.yMin, r.yMax, -1f, 1f));
            _block.SetVector(SampleAdd, new Vector4(Drown, Drown, Drown, 0f));
            bool any = false;
            foreach (Ghost g in _ghosts)
            {
                float left = 1f - g.Age / LastsMs;
                Color32 color = new Color(1f, 1f, 1f, Strength * left * left);
                Color flat = ColorOf(g.Tint, 1f);
                _block.SetVector(Tint, new Vector4(flat.r / Drown, flat.g / Drown, flat.b / Drown, 1f));
                Matrix4x4 back = Matrix4x4.Translate(new Vector3(g.FootX - footX, 0f, 0f));
                for (int i = 0; i < _parts.Length; i++)
                {
                    if (!g.Drawn[i] || !_parts[i]) continue;
                    Mesh m = g.Meshes[i];
                    Colors.Clear();
                    for (int v = 0; v < m.vertexCount; v++) Colors.Add(color);
                    m.SetColors(Colors);
                    _block.SetTexture(MainTex, _parts[i].texture);
                    _cmd.DrawMesh(m, back * g.At[i], Materials.Ui, 0, 0, _block);
                    any = true;
                }
            }
            if (any) UnityEngine.Graphics.ExecuteCommandBuffer(_cmd);
            return any;
        }

        private static Color ColorOf(int tint, float alpha) => Materials.VertexColor(Rgba.Hex(tint, alpha));

        private void OnDestroy()
        {
            if (_img) _img.texture = null;
            if (_rt)
            {
                _rt.Release();
                Destroy(_rt);
            }
            _cmd?.Release();
            foreach (Ghost g in _ghosts) Drop(g);
            foreach (Ghost g in _spare) Drop(g);
        }

        private static void Drop(Ghost g)
        {
            foreach (Mesh m in g.Meshes)
                if (m) Destroy(m);
        }
    }
}
