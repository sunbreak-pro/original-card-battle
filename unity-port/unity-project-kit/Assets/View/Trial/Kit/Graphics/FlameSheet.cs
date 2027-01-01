// A flame that moves: Resources/Hub/flame is one loop of 32 pictures, 8 by 4, each 160 x 256 px. Two of them lie over one another
// and the upper fades in as its turn nears, so the loop does not step at 16 pictures a second.
using Trial.Geometry;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Kit
{
    public sealed class FlameSheet
    {
        private const int Columns = 8, Rows = 4, Count = Columns * Rows;
        private const float FrameMs = 62f;

        private readonly RawImage _now, _next;
        private float _at;

        public FlameSheet(RectTransform parent, float x, float y, float w, float h)
        {
            Node = UiNode.Of(Ui.Div(parent, "flame", x, y, w, h));
            Sprite art = ArtImage.Load("Hub/flame");
            _now = Lay(art, w, h);
            _next = Lay(art, w, h);
            Step(0f);
        }

        /// <summary>The flame's box, to move, scale and fade.</summary>
        public UiNode Node { get; }

        /// <summary>How the light round the flame wavers now, about 1.</summary>
        public float Flicker => 1f + .07f * Mathf.Sin(_at * .0071f) + .05f * Mathf.Sin(_at * .0173f + 1f);

        private RawImage Lay(Sprite art, float w, float h) => ArtImage.Lay(Node.Rect, art, 0f, 0f, w, h, 0f, 0f, 1f / Columns, 1f / Rows, "picture");

        public void Step(float dtMs)
        {
            _at += dtMs;
            if (!_now || !_next) return;
            float at = _at / FrameMs;
            int k = (int)at;
            Show(_now, k % Count);
            Show(_next, (k + 1) % Count);
            _next.color = Materials.VertexColor(new Rgba(1f, 1f, 1f, at - k));
        }

        private static void Show(RawImage img, int k) =>
            img.uvRect = new Rect((float)(k % Columns) / Columns, 1f - (float)(k / Columns + 1) / Rows, 1f / Columns, 1f / Rows);
    }
}
