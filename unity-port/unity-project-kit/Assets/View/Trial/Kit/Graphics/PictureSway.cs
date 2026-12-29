// Bends a laid picture (ArtImage.Lay) on a grid, so that one painting can move a little (#772, Depiction.FigureSway).
//
// The RawImage's quad is cut into Columns × Rows cells between its own corners, so the texture, the material filter
// (ArtFilter) and a mask cut to the picture keep working. The moves are x then y per grid point, in fractions of the
// picture, y down, row by row from the top left. The array is the caller's, not copied: after changing it, call Changed.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Kit
{
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class PictureSway : BaseMeshEffect
    {
        private int _columns, _rows;
        private float[] _moves;

        public static PictureSway On(RawImage img, int columns, int rows, float[] moves)
        {
            if (moves == null || moves.Length != 2 * (columns + 1) * (rows + 1))
                throw new ArgumentException("Two values per grid point are needed.", nameof(moves));
            if (!img) return null;
            var sway = img.gameObject.AddComponent<PictureSway>();
            sway._columns = columns;
            sway._rows = rows;
            sway._moves = moves;
            sway.Changed();
            return sway;
        }

        public void Changed()
        {
            if (graphic) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            // RawImage draws one quad: bottom left, top left, top right, bottom right.
            if (!IsActive() || _moves == null || vh.currentVertCount != 4) return;
            UIVertex bottomLeft = default, topRight = default;
            vh.PopulateUIVertex(ref bottomLeft, 0);
            vh.PopulateUIVertex(ref topRight, 2);
            Vector3 p0 = bottomLeft.position, p1 = topRight.position;
            Vector4 t0 = bottomLeft.uv0, t1 = topRight.uv0;
            float w = p1.x - p0.x, h = p1.y - p0.y;
            UIVertex v = bottomLeft;
            vh.Clear();
            for (int r = 0, i = 0; r <= _rows; r++)
                for (int c = 0; c <= _columns; c++, i++)
                {
                    float fx = (float)c / _columns, fy = (float)r / _rows;
                    v.position = new Vector3(p0.x + (fx + _moves[2 * i]) * w, p1.y - (fy + _moves[2 * i + 1]) * h, p0.z);
                    v.uv0 = new Vector4(t0.x + fx * (t1.x - t0.x), t1.y - fy * (t1.y - t0.y), 0f, 0f);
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
