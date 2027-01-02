// One enemy's standing picture in motion (#772): the clock of Depiction.FigureSway's grid, the enemy's own motions over it
// (Depiction.EnemyActs) and the laid pictures they bend. FieldView makes one when the figure puts its standing picture on
// and drops it with the picture.
using System;
using Depiction;
using Trial.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Battle
{
    internal sealed class FigureIdle
    {
        /// <summary>A frame after a hitch moves the sway on by this much at most, so the picture does not jump.</summary>
        private const float MaxStepMs = 100f;

        private readonly SwayGrid _grid;
        private readonly ActFigure _figure;
        // The body's moves, one array per cut piece, and the layer's four corners; the last two are null for a whole picture.
        private readonly float[] _body, _layer;
        private readonly float[][] _pieces;
        private readonly PictureSway[] _arts, _flashes;
        // The cut pictures and their names, null for a whole picture.
        private readonly RawImage[] _parts;
        private readonly string[] _names;
        // A puppet's parts: whether each is drawn now.
        private readonly bool[] _shown;
        private float _seconds;

        private FigureIdle(SwayGrid grid, SwaySpec spec, FoeActs acts, RawImage[] arts, RawImage[] flashes, float seconds)
        {
            _grid = grid;
            _seconds = seconds;
            _body = new float[2 * grid.PointCount];
            bool puppet = acts?.Puppet != null && arts.Length > 1;
            string[] names = acts != null && arts.Length > 1 && !puppet ? acts.PartNames() : null;
            if (acts != null)
            {
                _figure = new ActFigure(acts, spec, grid);
                Acts = new ActPlayer(acts, seconds * 1000f);
            }
            if (names != null)
            {
                _pieces = new float[acts.Pieces.Length][];
                for (int k = 0; k < _pieces.Length; k++) _pieces[k] = new float[_body.Length];
                if (acts.Layer != null) _layer = new float[8];
            }
            if (puppet)
            {
                _pieces = new float[arts.Length][];
                for (int k = 0; k < _pieces.Length; k++) _pieces[k] = new float[8];
                _shown = new bool[arts.Length];
            }
            _names = names;
            _parts = names != null || puppet ? arts : null;
            Move();
            _arts = new PictureSway[arts.Length];
            _flashes = new PictureSway[flashes?.Length ?? 0];
            for (int i = 0; i < arts.Length; i++)
            {
                float[] moves = _body;
                bool whole = puppet || names != null && acts.Layer != null && names[i] == acts.Layer.Name;
                if (puppet) moves = _pieces[i];
                else if (whole) moves = _layer;
                else if (names != null && names[i] != FoeActs.BodyPart) moves = _pieces[Array.FindIndex(acts.Pieces, p => p.Name == names[i])];
                _arts[i] = PictureSway.On(arts[i], whole ? 1 : grid.Columns, whole ? 1 : grid.Rows, moves);
                if (flashes != null) _flashes[i] = PictureSway.On(flashes[i], whole ? 1 : grid.Columns, whole ? 1 : grid.Rows, moves);
            }
        }

        public float Seconds => _seconds;

        /// <summary>The enemy's own motions; null when it has none.</summary>
        public ActPlayer Acts { get; }

        /// <summary>0..1 through the sway's loop.</summary>
        public float Turn => _seconds / _grid.LoopSeconds;

        /// <summary>Where a point painted at `at` (picture px, on the cut part `ride`) lies now.</summary>
        public SwayPoint Moved(SwayPoint at, string ride) => _figure != null ? _figure.Moved(at, Acts.Values, ride) : _grid.Moved(at, _body);

        public SwayPoint Moved(SwayPoint at) => Moved(at, null);

        /// <summary>
        /// The motion of `artId`'s standing picture from `seconds` on, or null when FigureSway has no values for it. `arts` is
        /// the one picture, or all of FoeActs.PartNames in order; `flashes` cuts the flash to it, null when the flash is not cut.
        /// </summary>
        public static FigureIdle Of(string artId, FoeActs acts, RawImage[] arts, RawImage[] flashes, float seconds)
        {
            SwaySpec spec = FigureSway.Of(artId);
            return spec != null ? new FigureIdle(FigureSway.GridOf(spec), spec, acts, arts, flashes, seconds) : null;
        }

        private static float Strength => CssTime.ReducedMotion ? 0f : FigureSway.Strength;

        private void Move()
        {
            _grid.At(_seconds, Strength, _body);
            if (_shown != null) Acts.Foe.Puppet.Pose(Acts, CssTime.ReducedMotion ? 0f : _seconds, _pieces, _shown);
            else _figure?.Pose(Acts.Values, _body, _pieces, _layer);
            if (_parts == null) return;
            for (int i = 0; i < _parts.Length; i++)
            {
                bool shown = _shown != null ? _shown[i] : Acts.Foe.Shows(_names[i], Acts.Values);
                if (!_parts[i]) continue;
                if (_parts[i].enabled != shown) _parts[i].enabled = shown;
                if (_names == null) continue;
                // In the vertices, not on the renderer: RigSheet paints the parts from their meshes.
                Color tint = _parts[i].color;
                float a = Acts.Foe.OpacityOf(_names[i], Acts.Values);
                if (tint.a == a) continue;
                tint.a = a;
                _parts[i].color = tint;
            }
        }

        /// <summary>One frame: the sway on real time, since the battle speed does not hurry a breath, a motion on the battle's.</summary>
        public void Step(float dtSceneMs, float dtRealMs, bool flashShown)
        {
            float real = Math.Min(dtRealMs, MaxStepMs);
            _seconds = (_seconds + real / 1000f) % _grid.LoopSeconds;
            if (Acts != null)
            {
                Acts.Still = CssTime.ReducedMotion;
                Acts.Step(dtSceneMs, real);
            }
            Move();
            foreach (PictureSway s in _arts)
                if (s) s.Changed();
            if (!flashShown) return;
            foreach (PictureSway s in _flashes)
                if (s) s.Changed();
        }
    }
}
