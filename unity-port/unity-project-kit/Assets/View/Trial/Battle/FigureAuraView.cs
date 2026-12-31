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

        private FigureAuraView(AuraSpec spec, FigureIdle idle, Func<SwayPoint, SwayPoint> ground, SoftDots behind, SoftDots front)
        {
            _spec = spec;
            _idle = idle;
            _moved = idle.Moved;
            _ground = ground;
            _behind = behind;
            _front = front;
            Draw();
        }

        /// <summary>
        /// The haze and lights of `artId` over its picture, which lies at `picture` in `body` on the layer `art`; null when
        /// FigureAura has no values for it or the picture does not sway (they ride on the sway and keep its time).
        /// `ground` is FigureAura.Fill's.
        /// </summary>
        public static FigureAuraView Of(string artId, RectTransform body, RectTransform art, ArtRect picture, FigureIdle idle, Func<SwayPoint, SwayPoint> ground)
        {
            AuraSpec spec = FigureAura.Of(artId);
            if (spec == null || idle == null || !body || !art) return null;
            SwaySpec sway = FigureSway.Of(artId);
            SoftDots Layer(string name) => SoftDots.Make(body, picture.X, picture.Y, picture.W, picture.H, sway.ArtWidth, sway.ArtHeight, name);
            SoftDots behind = Layer("ocbg-battle-aura-behind"), front = Layer("ocbg-battle-aura");
            behind.rectTransform.SetSiblingIndex(art.GetSiblingIndex());
            front.rectTransform.SetSiblingIndex(art.GetSiblingIndex() + 1);
            return new FigureAuraView(spec, idle, ground, behind, front);
        }

        /// <summary>One frame, after the sway's. With reduced motion the dots keep one moment of the loop.</summary>
        public void Step()
        {
            if (!CssTime.ReducedMotion) Draw();
        }

        private void Draw()
        {
            FigureAura.Fill(_spec, _idle.Turn, _moved, _behind.Dots, _front.Dots, _ground);
            ActPlayer acts = _idle.Acts;
            acts?.Foe.Orbit?.Fill(acts[acts.Foe.OrbitChannel], acts[acts.Foe.OrbitChannel + 1], _idle.Seconds, _behind.Dots, _front.Dots);
            _behind.Changed();
            _front.Changed();
        }

        public void Remove()
        {
            if (_behind) Ui.Remove(_behind);
            if (_front) Ui.Remove(_front);
        }
    }
}
