// Draws the player's cut-up standing picture (#772, Depiction.FigureRig): one laid picture per part, bent on its grid, with the
// light behind the blade between them, and the white flash cut to the same parts.
using System;
using System.Collections.Generic;
using Depiction;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;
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
        /// <summary>A walk that follows the blow takes the step in over; the stride lets go of it at this rate (stage px per ms).</summary>
        private const float LetGo = 0.2f;

        private float _breath, _strodeFrom, _carried;
        private bool _walked;
        private float _frozen;

        private FigureRigView(FigureRig rig, Part[] parts, RigTrailView trail)
        {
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
            Sprite[] sprites = rig != null ? FigureArtShelf.PartsOf(artId) : null;
            if (sprites == null || !(picture.W > 0f)) return null;
            float kx = picture.W / FigureRig.PictureW, ky = picture.H / FigureRig.PictureH;
            var parts = new Part[sprites.Length];
            RigTrailView trail = null;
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
            return new FigureRigView(rig, parts, trail);
        }

        /// <summary>The body's picture: what stands for the figure's one picture.</summary>
        public RawImage Picture => _parts[FigureRig.Body].Art;

        /// <summary>FigureView.SetPose at footX (stage px): a blow each time it is asked for, one that lands on him too; standing sends him home.</summary>
        public void Pose(FigurePose pose, float contactMs, float footX)
        {
            if (CssTime.ReducedMotion) return;
            if (pose == FigurePose.Act)
            {
                _rig.Attack(contactMs / 1000f);
                _strodeFrom = footX;
                _carried = 0f;
                _walked = false;
                _frozen = 0f;
            }
            else if (pose == FigurePose.Hit)
            {
                _frozen = 0f;
                _rig.Hit();
            }
            else if (pose == FigurePose.Idle) _rig.SendHome();
        }

        /// <summary>The whole figure stands still for the next `ms` of the battle's time, the light behind the blade with it.</summary>
        public void Freeze(float ms) => _frozen = Math.Max(0f, ms);

        /// <summary>He goes down on a knee over `ms`; false with reduced motion, which keeps the figure still.</summary>
        public bool Down(float ms)
        {
            if (CssTime.ReducedMotion) return false;
            _frozen = 0f;
            _rig.Down(ms / 1000f);
            return true;
        }

        public void Rest()
        {
            _rig.Rest();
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
            if (_trail) _trail.Show(_rig.Trail);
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

        private readonly List<RigTrailPoint> _points = new List<RigTrailPoint>();

        public static RigTrailView Make(RectTransform parent, ArtRect picture)
        {
            RigTrailView t = Ui.Div(parent, "ocbg-battle-rig-trail", picture.X, picture.Y, picture.W, picture.H).gameObject.AddComponent<RigTrailView>();
            t.raycastTarget = false;
            return t;
        }

        public void Show(IReadOnlyList<RigTrailPoint> points)
        {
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
            UIVertex v = UIVertex.simpleVert;
            for (int i = 0; i < _points.Count; i++)
            {
                RigTrailPoint p = _points[i];
                for (int b = 0; b < Band.Length; b++)
                {
                    float x = p.Tip.X + (p.Inner.X - p.Tip.X) * Band[b].At, y = p.Tip.Y + (p.Inner.Y - p.Tip.Y) * Band[b].At;
                    v.position = new Vector3(r.xMin + x * kx, r.yMax - y * ky, 0f);
                    v.color = Materials.VertexColor(Rgba.Bytes(255, 240, 212, Strength * Band[b].Light * (float)Math.Pow(p.Fresh, 1.6)));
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
