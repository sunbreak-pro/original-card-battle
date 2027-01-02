// The haze and the lights round one figure's standing picture (#772): draws Depiction.FigureAura's dots on two layers, one
// behind the painting and one over it (with the leaves that circle it, Depiction.ActOrbit), inside the figure's body, so they fade and lean with it.
using System;
using System.Collections.Generic;
using Depiction;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    internal sealed class FigureAuraView
    {
        private readonly AuraSpec _spec;
        private readonly FigureIdle _idle;
        private readonly Func<SwayPoint, SwayPoint> _moved, _ground;
        private readonly SoftDots _behind, _front;
        // The leaves that circle it, when it has a picture of them
        private readonly SoftDots _farLeaves, _nearLeaves;

        private FigureAuraView(AuraSpec spec, FigureIdle idle, Func<SwayPoint, SwayPoint> ground, SoftDots behind, SoftDots front, SoftDots farLeaves, SoftDots nearLeaves)
        {
            _spec = spec;
            _idle = idle;
            _moved = idle.Moved;
            _ground = ground;
            _behind = behind;
            _front = front;
            _farLeaves = farLeaves;
            _nearLeaves = nearLeaves;
            Draw();
        }

        /// <summary>
        /// The haze and lights of `artId` over its picture, which lies at `picture` in `body` on the layer `art`; null when
        /// FigureAura has no values for it or the picture does not sway (they ride on the sway and keep its time).
        /// `ground` is FigureAura.Fill's.
        /// </summary>
        public static FigureAuraView Of(string artId, bool raging, RectTransform body, RectTransform art, ArtRect picture, FigureIdle idle, Func<SwayPoint, SwayPoint> ground)
        {
            AuraSpec spec = raging ? FigureAura.Raging(artId) : FigureAura.Of(artId);
            if (spec == null || idle == null || !body || !art) return null;
            SwaySpec sway = FigureSway.Of(artId);
            SoftDots Layer(string name) => SoftDots.Make(body, picture.X, picture.Y, picture.W, picture.H, sway.ArtWidth, sway.ArtHeight, name);
            SoftDots behind = Layer("ocbg-battle-aura-behind"), front = Layer("ocbg-battle-aura");
            behind.rectTransform.SetSiblingIndex(art.GetSiblingIndex());
            front.rectTransform.SetSiblingIndex(art.GetSiblingIndex() + 1);
            ActOrbit orbit = idle.Acts?.Foe.Orbit;
            Sprite leaves = orbit != null && orbit.Painted > 0 ? FigureArtShelf.LeavesOf(artId) : null;
            if (!leaves) return new FigureAuraView(spec, idle, ground, behind, front, null, null);
            SoftDots Leaves(string name) => SoftDots.MakeOf(leaves, orbit.Painted, body, picture.X, picture.Y, picture.W, picture.H, sway.ArtWidth, sway.ArtHeight, name);
            SoftDots far = Leaves("ocbg-battle-leaves-behind"), near = Leaves("ocbg-battle-leaves");
            far.rectTransform.SetSiblingIndex(art.GetSiblingIndex());
            near.rectTransform.SetSiblingIndex(art.GetSiblingIndex() + 1);
            return new FigureAuraView(spec, idle, ground, behind, front, far, near);
        }

        /// <summary>One frame, after the sway's. With reduced motion the dots keep one moment of the loop.</summary>
        public void Step()
        {
            float bare = _idle.Acts?[FoeActs.Bare] ?? 1f;
            _behind.canvasRenderer.SetAlpha(bare);
            _front.canvasRenderer.SetAlpha(bare);
            if (!CssTime.ReducedMotion) Draw();
        }

        private void Draw()
        {
            FigureAura.Fill(_spec, _idle.Turn, _moved, _behind.Dots, _front.Dots, _ground);
            ActPlayer acts = _idle.Acts;
            if (_farLeaves)
            {
                _farLeaves.Dots.Clear();
                _nearLeaves.Dots.Clear();
            }
            acts?.Foe.Orbit?.Fill(acts[acts.Foe.OrbitChannel], acts[acts.Foe.OrbitChannel + 1], _idle.Seconds, _farLeaves,
                _farLeaves ? _farLeaves.Dots : _behind.Dots, _nearLeaves ? _nearLeaves.Dots : _front.Dots);
            if (_farLeaves)
            {
                _farLeaves.Changed();
                _nearLeaves.Changed();
            }
            _behind.Changed();
            _front.Changed();
        }

        public void Remove()
        {
            if (_behind) Ui.Remove(_behind);
            if (_front) Ui.Remove(_front);
            if (_farLeaves) Ui.Remove(_farLeaves);
            if (_nearLeaves) Ui.Remove(_nearLeaves);
        }
    }
}
