// An enemy drawn as a jointed puppet: small pictures that are never bent, only turned about their joints, so that it can hold and
// work a thing with both hands (EnemyActs' other enemies bend their one standing picture). Pure C#: the View lays the pictures
// and reads the corners. The joints' own tracks are channels of FoeActs, at rest 0 like a bend's.
using System;
using System.Collections.Generic;

namespace Depiction
{
    /// <summary>One laid picture of a puppet: its rect in px of the whole figure's picture, before it is moved.</summary>
    public sealed class PuppetPart
    {
        /// <summary>The picture's name; two parts may share one (the two halves of a bowstring).</summary>
        public readonly string Picture;
        public readonly float X, Y, W, H;

        public PuppetPart(string picture, float x, float y, float w, float h)
        {
            Picture = picture;
            X = x;
            Y = y;
            W = w;
            H = h;
        }
    }

    public abstract class FoePuppet
    {
        /// <summary>The names of its tracks.</summary>
        public abstract IReadOnlyList<string> Channels { get; }

        /// <summary>From the back to the front.</summary>
        public abstract IReadOnlyList<PuppetPart> Parts { get; }

        /// <summary>The size of the whole figure's picture.</summary>
        public abstract float ArtWidth { get; }
        public abstract float ArtHeight { get; }

        /// <summary>The standing height it was written at is FigureHeights'; `v` holds its channels from `first` on.</summary>
        protected abstract void Place(ActPlayer acts, float[] v, int first, float seconds);

        // Where each part lies now: its corners' places come out of this, in px of the whole picture.
        private PuppetTurn[] _at;
        private bool[] _shown;

        protected void Set(int part, PuppetTurn at)
        {
            _at[part] = at;
            _shown[part] = true;
        }

        /// <summary>
        /// Fills each part's four corner moves as FigureSway writes them (x then y, in fractions of the part's own rect, y down)
        /// and whether it is drawn. `seconds` runs on real time.
        /// </summary>
        public void Pose(ActPlayer acts, float seconds, float[][] moves, bool[] shown)
        {
            _at = _at ?? new PuppetTurn[Parts.Count];
            _shown = shown;
            Array.Clear(shown, 0, shown.Length);
            Place(acts, acts.Values, acts.Foe.PuppetChannel, seconds);
            for (int i = 0; i < moves.Length; i++)
            {
                if (!shown[i]) continue;
                PuppetPart p = Parts[i];
                for (int c = 0; c < 4; c++)
                {
                    float x = p.X + c % 2 * p.W, y = p.Y + c / 2 * p.H;
                    SwayPoint to = _at[i].Of(x, y);
                    moves[i][2 * c] = (to.X - x) / p.W;
                    moves[i][2 * c + 1] = (to.Y - y) / p.H;
                }
            }
        }
    }

    /// <summary>A turn, a stretch and a shift of the plane.</summary>
    public readonly struct PuppetTurn
    {
        private readonly float _xx, _yx, _xy, _yy, _x, _y;

        private PuppetTurn(float xx, float yx, float xy, float yy, float x, float y)
        {
            _xx = xx;
            _yx = yx;
            _xy = xy;
            _yy = yy;
            _x = x;
            _y = y;
        }

        public SwayPoint Of(float x, float y) => new SwayPoint(_xx * x + _xy * y + _x, _yx * x + _yy * y + _y);
        public SwayPoint Of(SwayPoint p) => Of(p.X, p.Y);

        /// <summary>Takes `from` to `to`, turned by `degrees` (clockwise) and stretched about it.</summary>
        public static PuppetTurn About(SwayPoint from, float degrees, SwayPoint to, float sx = 1f, float sy = 1f)
        {
            double a = degrees * Math.PI / 180.0;
            float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
            return new PuppetTurn(cos * sx, sin * sx, -sin * sy, cos * sy, to.X - cos * sx * from.X + sin * sy * from.Y, to.Y - sin * sx * from.X - cos * sy * from.Y);
        }

        /// <summary>`inner` first, then this one.</summary>
        public PuppetTurn After(PuppetTurn inner) => new PuppetTurn(
            _xx * inner._xx + _xy * inner._yx, _yx * inner._xx + _yy * inner._yx, _xx * inner._xy + _xy * inner._yy, _yx * inner._xy + _yy * inner._yy,
            _xx * inner._x + _xy * inner._y + _x, _yx * inner._x + _yy * inner._y + _y);
    }
}
