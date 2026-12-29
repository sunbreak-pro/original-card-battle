// The haze and the lights round one figure's standing picture (#772): draws Depiction.FigureAura's dots on two layers, one
// behind the painting and one over it, inside the figure's body, so they fade and lean with it.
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
        private readonly Func<SwayPoint, SwayPoint> _moved;
        private readonly SoftDots _behind, _front;

        private FigureAuraView(AuraSpec spec, FigureIdle idle, SoftDots behind, SoftDots front)
        {
            _spec = spec;
            _idle = idle;
            _moved = idle.Moved;
            _behind = behind;
            _front = front;
            Draw();
        }

        /// <summary>
        /// The haze and lights of `artId` over its picture, which lies at `picture` in `body` on the layer `art`; null when
        /// FigureAura has no values for it or the picture does not sway (they ride on the sway and keep its time).
        /// </summary>
        public static FigureAuraView Of(string artId, RectTransform body, RectTransform art, ArtRect picture, FigureIdle idle)
        {
            AuraSpec spec = FigureAura.Of(artId);
            if (spec == null || idle == null || !body || !art) return null;
            SwaySpec sway = FigureSway.Of(artId);
            SoftDots Layer(string name) => SoftDots.Make(body, picture.X, picture.Y, picture.W, picture.H, sway.ArtWidth, sway.ArtHeight, name);
            SoftDots behind = Layer("ocbg-battle-aura-behind"), front = Layer("ocbg-battle-aura");
            behind.rectTransform.SetSiblingIndex(art.GetSiblingIndex());
            front.rectTransform.SetSiblingIndex(art.GetSiblingIndex() + 1);
            return new FigureAuraView(spec, idle, behind, front);
        }

        /// <summary>One frame, after the sway's. With reduced motion the dots keep one moment of the loop.</summary>
        public void Step()
        {
            if (!CssTime.ReducedMotion) Draw();
        }

        private void Draw()
        {
            FigureAura.Fill(_spec, _idle.Turn, _moved, _behind.Dots, _front.Dots);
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
