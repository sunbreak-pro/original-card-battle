// Draws the light of a blow or of a breaking Guard: the triangles of StrikeCut, in the blow's colour towards white.
using System;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Battle
{
    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class StrikeCutView : MaskableGraphic
    {
        private readonly CutMesh _mesh = new CutMesh();
        private Action<float, CutMesh> _build;
        private Rgba _tone, _white;

        /// <summary>Fills `piece` (w × h px); `build` lays the triangles of a moment in px from the piece's top left.</summary>
        public static StrikeCutView Make(RectTransform piece, float w, float h, Rgba tone, Rgba white, Action<float, CutMesh> build)
        {
            StrikeCutView v = Ui.Div(piece, "ocbg-battle-cut", 0f, 0f, w, h).gameObject.AddComponent<StrikeCutView>();
            v.raycastTarget = false;
            v._tone = tone;
            v._white = white;
            v._build = build;
            return v;
        }

        public void Show(float ms)
        {
            _build(ms, _mesh);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            UIVertex v = UIVertex.simpleVert;
            foreach (CutVertex c in _mesh.Vertices)
            {
                v.position = new Vector3(r.xMin + c.X, r.yMax - c.Y, 0f);
                v.color = Materials.VertexColor(Rgba.LerpStraight(_tone, _white, c.White).WithAlpha(c.Alpha));
                vh.AddVert(v);
            }
            for (int i = 0; i + 2 < _mesh.Triangles.Count; i += 3) vh.AddTriangle(_mesh.Triangles[i], _mesh.Triangles[i + 1], _mesh.Triangles[i + 2]);
        }
    }
}
