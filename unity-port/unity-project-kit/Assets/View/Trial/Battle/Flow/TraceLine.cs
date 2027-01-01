// The line drawn over the command battle's buttons: which technique it takes, and when it takes one back. Engine-free; the times are
// the caller's real ms. The reading and its values are the prototype's (command-battle/game/game.js, trace and meant), which
// こうだいさん fixed on 2027-01-01 (0:55) after techniques the line only ran over had been joining.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Trial.Battle
{
    public sealed class TraceLine
    {
        /// <summary>A moment on a joined button takes it and the later ones back; a pass over it does nothing.</summary>
        public const float UndoMs = 250f;
        public const float RefuseMs = 70f;
        public const float RestMs = 60f;
        /// <summary>In shares of the line's top speed since the last button: under this the line has stopped.</summary>
        private const float Stop = .1f;
        /// <summary>A dip under this share, then this many times the slowest speed again, is a button meant in passing. Slowing down alone is a line running out.</summary>
        private const float Dip = .5f, Again = 1.5f;
        /// <summary>A bend past this (rad) over a button means it.</summary>
        private const float Turn = .3f;
        private const float HitX = 9f, HitY = 3f, Middle = .34f, OwnEdge = .08f, Sample = 4f, PaceMs = 45f;

        private readonly IReadOnlyList<(string Id, StageBox Box)> _tiles;
        private readonly Func<IReadOnlyList<string>, string, string> _refusal;
        private readonly List<string> _line = new List<string>();
        private readonly List<(float X, float Y, float At)> _history = new List<(float, float, float)>();

        private float _x, _y, _speed, _top, _way;
        private bool _started;
        private string _in, _near, _rested;
        private float _restAt = float.PositiveInfinity;
        private Pending _pending;
        private float _dueAt = float.PositiveInfinity;

        private sealed class Pending
        {
            public string Id;
            public float Way, Slowest, Top;
        }

        /// <param name="tiles">Every technique's button.</param>
        /// <param name="refusal">Why a technique cannot follow the line so far; empty when it can.</param>
        public TraceLine(IReadOnlyList<(string Id, StageBox Box)> tiles, Func<IReadOnlyList<string>, string, string> refusal)
        {
            _tiles = tiles ?? throw new ArgumentNullException(nameof(tiles));
            _refusal = refusal ?? throw new ArgumentNullException(nameof(refusal));
        }

        public IReadOnlyList<string> Line => _line;
        public float X => _x;
        public float Y => _y;

        /// <summary>The button the pointer rests on and will take back, or null.</summary>
        public string Undoing { get; private set; }

        /// <summary>The button the pointer is on that cannot follow, or null.</summary>
        public string Refusing { get; private set; }

        /// <summary>The pointer is past the last button: the line has a loose end to draw.</summary>
        public bool Loose => _line.Count > 0 && _in != _line[_line.Count - 1];

        public event Action<string> Joined;
        /// <summary>The line was cut: the button that was taken back.</summary>
        public event Action<string> Cut;
        public event Action<string, string> Refused;

        /// <summary>The button under a point, as a press takes it; null for none.</summary>
        public string At(float x, float y) => Hit(x, y).Id;

        private (string Id, StageBox Box) Hit(float x, float y) =>
            _tiles.FirstOrDefault(t => x > t.Box.X - HitX && x < t.Box.X + t.Box.W + HitX && y > t.Box.Y - HitY && y < t.Box.Y + t.Box.H + HitY);

        /// <summary>Goes on from a joined button, letting the later ones go (the line that waits for 「発動」).</summary>
        public void Resume(string id, float x, float y)
        {
            int at = _line.IndexOf(id);
            if (at < 0) throw new ArgumentException("\"" + id + "\" is not on the line.", nameof(id));
            _line.RemoveRange(at + 1, _line.Count - at - 1);
            _history.Clear();
            (_x, _y, _in, _started) = (x, y, id, true);
        }

        /// <summary>A whole line at once (a found chain's own button), as if it had been drawn and let go.</summary>
        public void Take(IReadOnlyList<string> ids)
        {
            _line.Clear();
            _line.AddRange(ids);
            _in = ids.Count > 0 ? ids[ids.Count - 1] : null;
        }

        public void Move(float x, float y, float now)
        {
            Due(now);
            Pace(x, y, now);
            float x0 = _started ? _x : x, y0 = _started ? _y : y;
            _started = true;
            int n = Math.Max(1, (int)Math.Ceiling(Dist(x - x0, y - y0) / Sample));
            for (int i = 1; i <= n; i++) Step(x0 + (x - x0) * i / n, y0 + (y - y0) * i / n, now);
            (_x, _y) = (x, y);
        }

        /// <summary>What falls due while the pointer stands still.</summary>
        public void Due(float now)
        {
            if (now >= _restAt && _near != null)
            {
                _restAt = float.PositiveInfinity;
                _rested = _near;
                Pace(_x, _y, now);
                Step(_x, _y, now);
                _rested = null;
            }
            if (now < _dueAt) return;
            _dueAt = float.PositiveInfinity;
            if (Undoing != null)
            {
                string id = Undoing;
                Undoing = null;
                _line.RemoveRange(_line.IndexOf(id), _line.Count - _line.IndexOf(id));
                Cut?.Invoke(id);
            }
            else if (Refusing != null)
            {
                string id = Refusing;
                Refusing = null;
                Refused?.Invoke(id, _refusal(_line, id));
            }
        }

        /// <summary>The pointer let go: the button it stands on joins, one being taken back goes, one that cannot follow says why.</summary>
        public void Release(float now)
        {
            (string id, StageBox box) = Hit(_x, _y);
            if (id != null && id != _in && !_line.Contains(id) && Inside(box, _x, _y, 0f))
            {
                _rested = id;
                Step(_x, _y, now);
                _rested = null;
            }
            _restAt = _dueAt = float.PositiveInfinity;
            string undone = Undoing, refused = Refusing;
            Undoing = Refusing = null;
            if (undone != null)
            {
                _line.RemoveRange(_line.IndexOf(undone), _line.Count - _line.IndexOf(undone));
                Cut?.Invoke(undone);
            }
            else if (refused != null) Refused?.Invoke(refused, _refusal(_line, refused));
        }

        private void Step(float x, float y, float now)
        {
            (string on, StageBox box) = Hit(x, y);
            string b = null;
            _restAt = float.PositiveInfinity;
            if (on != null)
            {
                bool own = _line.Contains(on), inside = Inside(box, x, y, 0f);
                _near = on;
                if (on == _in ? inside || !own : own ? Inside(box, x, y, OwnEdge) : Meant(on, box, x, y)) b = on;
                if (b == null && inside && !own) _restAt = now + RestMs;
            }
            else _near = null;

            if (_pending != null && on != _pending.Id)
            {
                Pending left = _pending;
                _pending = null;
                if (!_line.Contains(left.Id) && _in != left.Id && Bend(left.Way, _way) > Turn) b = left.Id;
            }
            if (b == _in) return;
            _dueAt = float.PositiveInfinity;
            Undoing = Refusing = null;
            _in = b;
            if (b == null) return;
            if (_line.Contains(b))
            {
                Undoing = b;
                _dueAt = now + UndoMs;
                return;
            }
            if (!string.IsNullOrEmpty(_refusal(_line, b)))
            {
                Refusing = b;
                _dueAt = now + (_line.Count > 0 ? RefuseMs : 0f);
                if (_line.Count == 0) Due(now);
                return;
            }
            _line.Add(b);
            _top = _speed;
            Joined?.Invoke(b);
        }

        private bool Meant(string id, StageBox box, float x, float y)
        {
            if (_line.Count == 0 || _rested == id) return true;
            if (_pending == null || _pending.Id != id)
            {
                float u = Math.Abs(x - box.X - box.W / 2f) / box.W, v = Math.Abs(y - box.Y - box.H / 2f) / box.H;
                if (u > Middle || v > Middle) return false;
                _pending = new Pending { Id = id, Way = _way, Slowest = _speed, Top = _top };
            }
            _pending.Slowest = Math.Min(_pending.Slowest, _speed);
            return _speed < Stop * _top || Bend(_pending.Way, _way) > Turn
                || (_pending.Slowest < Dip * _pending.Top && _speed > Again * _pending.Slowest);
        }

        /// <summary>The pointer's speed (px / ms) and way over the last moments.</summary>
        private void Pace(float x, float y, float now)
        {
            _history.RemoveAll(p => now - p.At >= PaceMs);
            (float X, float Y, float At)? from = null;
            foreach (var p in _history)
            {
                if (Dist(x - p.X, y - p.Y) <= 7f) continue;
                from = p;
                break;
            }
            if (from == null && _history.Count > 0) from = _history[0];
            _history.Add((x, y, now));
            if (from == null)
            {
                _speed = 0f;
                _way = 0f;
                return;
            }
            float dx = x - from.Value.X, dy = y - from.Value.Y, far = Dist(dx, dy);
            _speed = far / Math.Max(1f, now - from.Value.At);
            _top = Math.Max(_top, _speed);
            if (far > 5f) _way = (float)Math.Atan2(dy, dx);
        }

        private static bool Inside(StageBox b, float x, float y, float edge) =>
            x > b.X + b.W * edge && x < b.X + b.W * (1f - edge) && y > b.Y + b.H * edge && y < b.Y + b.H * (1f - edge);

        private static float Dist(float dx, float dy) => (float)Math.Sqrt(dx * dx + dy * dy);

        private static float Bend(float a, float b) => (float)Math.Abs(Math.Atan2(Math.Sin(a - b), Math.Cos(a - b)));
    }
}
