// The idle sway of one figure's standing picture (#772): the clock of Depiction.FigureSway's grid and the laid pictures it
// moves. FieldView makes one when the figure puts its standing picture on and drops it with the picture.
using System;
using Depiction;
using Trial.Kit;
using UnityEngine.UI;

namespace Trial.Battle
{
    internal sealed class FigureIdle
    {
        /// <summary>A frame after a hitch moves the sway on by this much at most, so the picture does not jump.</summary>
        private const float MaxStepMs = 100f;

        private readonly SwayGrid _grid;
        private readonly float[] _moves;
        private readonly PictureSway _art, _flash;
        private float _seconds;

        private FigureIdle(SwayGrid grid, RawImage art, RawImage flash, float seconds)
        {
            _grid = grid;
            _seconds = seconds;
            _moves = new float[2 * grid.PointCount];
            _grid.At(_seconds, Strength, _moves);
            _art = PictureSway.On(art, grid.Columns, grid.Rows, _moves);
            _flash = PictureSway.On(flash, grid.Columns, grid.Rows, _moves);
        }

        public float Seconds => _seconds;

        /// <summary>0..1 through the sway's loop.</summary>
        public float Turn => _seconds / _grid.LoopSeconds;

        /// <summary>Where a point painted at `at` (picture px) lies now.</summary>
        public SwayPoint Moved(SwayPoint at) => _grid.Moved(at, _moves);

        /// <summary>The sway of `artId`'s standing picture from `seconds` on, or null when FigureSway has no values for it.</summary>
        public static FigureIdle Of(string artId, RawImage art, RawImage flash, float seconds)
        {
            SwaySpec spec = FigureSway.Of(artId);
            return spec != null && art ? new FigureIdle(FigureSway.GridOf(spec), art, flash, seconds) : null;
        }

        private static float Strength => CssTime.ReducedMotion ? 0f : FigureSway.Strength;

        /// <summary>One frame on real time: the battle speed does not hurry a breath.</summary>
        public void Step(float dtRealMs, bool flashShown)
        {
            _seconds = (_seconds + Math.Min(dtRealMs, MaxStepMs) / 1000f) % _grid.LoopSeconds;
            _grid.At(_seconds, Strength, _moves);
            if (_art) _art.Changed();
            if (flashShown && _flash) _flash.Changed();
        }
    }
}
