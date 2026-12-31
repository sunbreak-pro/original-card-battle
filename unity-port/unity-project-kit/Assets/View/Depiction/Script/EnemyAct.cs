// How an enemy's own motions (EnemyActs) are written and played: whole-body moves, bends of the standing picture's grid, parts
// cut out of the picture, and the particles a motion throws. Pure C#: the View lays the pictures and reads the numbers.
//
// A track is keys "ms:value"; the letter after a value says how it is reached: o slows down, i speeds up, l is even, none is
// smooth at both ends. Channels of the body: wind = px back from the hero, go = the share of the way to him, up = px up,
// rot = degrees about the feet, roll = degrees about Middle, sx / sy = stretch, big = size, dark = brightness, fade = opacity,
// glow = white over the paint, shake = px. A bend's own name turns it, its name + X / Y moves what lies past it (Y up).
using System;
using System.Collections.Generic;

namespace Depiction
{
    /// <summary>
    /// A part that turns about Root: nothing before From, whole past To, so what lies past To keeps its painted shape. The bends
    /// of a figure are applied in order, a part's end before what it hangs from.
    /// </summary>
    public sealed class ActBend
    {
        public readonly string Name;
        public readonly SwayPoint Root, From, To;
        /// <summary>The part's reach; null = the whole picture past From.</summary>
        public readonly SwayZone Zone;

        public ActBend(string name, SwayPoint root, SwayPoint from, SwayPoint to, SwayZone zone = null)
        {
            Name = name;
            Root = root;
            From = from;
            To = to;
            Zone = zone;
        }

        public float Weight(float x, float y, bool whole)
        {
            float dx = To.X - From.X, dy = To.Y - From.Y;
            float past = FigureSway.Smooth(0f, 1f, ((x - From.X) * dx + (y - From.Y) * dy) / (dx * dx + dy * dy));
            return whole || Zone == null || past <= 0f ? past : past * Zone.Weight(x, y, out _);
        }
    }

    /// <summary>
    /// A part cut out of the standing picture, as large as the picture, so that it can bend across the body without dragging the
    /// paint beside it along. It takes its Own bends to its edge; the body takes none of them. Free: bends it does not follow.
    /// </summary>
    public sealed class ActPiece
    {
        public readonly string Name;
        public readonly bool Front;
        public readonly string[] Own, Free;

        public ActPiece(string name, bool front, string[] own, params string[] free)
        {
            Name = name;
            Front = front;
            Own = own;
            Free = free;
        }
    }

    /// <summary>A part cut out whole that never bends: it rides on the body's point At and turns about it (a spear, a hood, the whirl of leaves).</summary>
    public sealed class ActLayer
    {
        public readonly string Name;
        public readonly SwayPoint At;
        /// <summary>The end that stays on the ground while the layer is not turned by its own track.</summary>
        public SwayPoint? Foot;
        /// <summary>It tilts as the body under At does.</summary>
        public bool Tilts;
        /// <summary>It turns for good: a motion adds to the turning and never holds it.</summary>
        public bool Spins;
        public bool Front;

        public ActLayer(string name, SwayPoint at)
        {
            Name = name;
            At = at;
        }
    }

    /// <summary>The first six are drawn as FigureAura draws them; the order is that of its shapes.</summary>
    public enum ActFxKind { Wisp = 0, Light = FigureAura.Light, Leaf = FigureAura.Glow + 1, Petal, Shard, Twig, Ring, Gust, Claw, Streak, Arc, Flash }

    /// <summary>A burst of particles at one moment of a motion. Lengths in stage px, angles in degrees (0 right, 90 down).</summary>
    public sealed class ActFx
    {
        public readonly float AtMs, SizeFrom, SizeTo, LifeMs;
        public readonly ActFxKind Kind;
        public readonly int Count;
        public readonly AuraColor[] Colors;
        /// <summary>Where on the picture it starts, and the box round that point it starts in (picture px).</summary>
        public SwayPoint At, Box;
        public float Direction, Spread, Near, Far;
        /// <summary>How far it has sunk by the end of its life.</summary>
        public float Drop;
        public float Flat = 1f;

        public ActFx(float atMs, ActFxKind kind, int count, float sizeFrom, float sizeTo, float lifeMs, params int[] colors)
        {
            AtMs = atMs;
            Kind = kind;
            Count = count;
            SizeFrom = sizeFrom;
            SizeTo = sizeTo;
            LifeMs = lifeMs;
            Colors = new AuraColor[colors.Length];
            for (int i = 0; i < colors.Length; i++) Colors[i] = new AuraColor((byte)(colors[i] >> 16), (byte)(colors[i] >> 8), (byte)colors[i]);
        }
    }

    public sealed class FoeAct
    {
        public (string Channel, string Keys)[] Tracks = Array.Empty<(string, string)>();
        public ActFx[] Fx = Array.Empty<ActFx>();
        /// <summary>Idle only: the length of its loop.</summary>
        public float PeriodMs;
        /// <summary>0 = the kind's own length (ActPlayer.LengthOf).</summary>
        public float LengthMs;
        /// <summary>The figure is no more once it is over, and does not come back.</summary>
        public bool Gone;

        internal (int Channel, ActKey[] Keys)[] Compiled;
    }

    internal readonly struct ActKey
    {
        public readonly float Ms, Value;
        public readonly char Ease;
        public ActKey(float ms, float value, char ease) { Ms = ms; Value = value; Ease = ease; }

        public static ActKey[] Parse(string keys)
        {
            string[] words = keys.Split(' ');
            var parsed = new ActKey[words.Length];
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                char ease = w[w.Length - 1];
                bool named = ease == 'o' || ease == 'i' || ease == 'l';
                int colon = w.IndexOf(':');
                if (colon < 1) throw new FormatException("A key is ms:value, not \"" + w + "\".");
                parsed[i] = new ActKey(Number(w.Substring(0, colon)), Number(w.Substring(colon + 1, w.Length - colon - 1 - (named ? 1 : 0))), named ? ease : 's');
                if (i > 0 && !(parsed[i].Ms > parsed[i - 1].Ms)) throw new FormatException("The keys go back in time: \"" + keys + "\".");
            }
            return parsed;
        }

        private static float Number(string s) => float.Parse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture);

        public static float At(ActKey[] keys, float ms)
        {
            if (ms <= keys[0].Ms) return keys[0].Value;
            for (int i = 1; i < keys.Length; i++)
            {
                if (ms >= keys[i].Ms) continue;
                ActKey a = keys[i - 1], b = keys[i];
                float u = (ms - a.Ms) / (b.Ms - a.Ms);
                float v = b.Ease == 'o' ? 1f - (1f - u) * (1f - u) : b.Ease == 'i' ? u * u : b.Ease == 'l' ? u : u * u * (3f - 2f * u);
                return a.Value + (b.Value - a.Value) * v;
            }
            return keys[keys.Length - 1].Value;
        }
    }

    public sealed class FoeActs
    {
        // The body's channels, then three per bend (turn, X, Y), then the layer's three. From Sx to Fade, 1 is at rest.
        public const int Wind = 0, Go = 1, Up = 2, Rot = 3, Roll = 4, Shake = 5, Glow = 6, Sx = 7, Sy = 8, Big = 9, Dark = 10, Fade = 11, Body = 12;
        private static readonly string[] BodyNames = { "wind", "go", "up", "rot", "roll", "shake", "glow", "sx", "sy", "big", "dark", "fade" };

        /// <summary>How far from the hero's middle its step in ends; 0 = EnemyBody's. A long weapon stops further off.</summary>
        public float Clear;
        /// <summary>What roll and big turn about; null = the middle of the picture, a little low.</summary>
        public SwayPoint? Middle;
        public ActBend[] Bends = Array.Empty<ActBend>();
        public ActPiece[] Pieces = Array.Empty<ActPiece>();
        public ActLayer Layer;
        /// <summary>How much further a strong blow throws it than a normal one.</summary>
        public float StrongShare = 1f;
        public FoeAct Idle, Attack, Hit, Charge, Fall;

        public int Channels => Body + 3 * (Bends.Length + (Layer != null ? 1 : 0));
        public int LayerChannel => Layer != null ? Body + 3 * Bends.Length : -1;

        public static bool IsShare(int channel) => channel >= Sx && channel <= Fade;

        /// <summary>The name of the body's own picture among the parts, once the others are cut out of it.</summary>
        public const string BodyPart = "body";

        /// <summary>The cut pictures from the back to the front; empty when the figure is drawn from its one standing picture.</summary>
        public string[] PartNames()
        {
            if (Pieces.Length == 0 && Layer == null) return Array.Empty<string>();
            var names = new List<string>();
            if (Layer != null && !Layer.Front) names.Add(Layer.Name);
            foreach (ActPiece p in Pieces) if (!p.Front) names.Add(p.Name);
            names.Add(BodyPart);
            foreach (ActPiece p in Pieces) if (p.Front) names.Add(p.Name);
            if (Layer != null && Layer.Front) names.Add(Layer.Name);
            return names.ToArray();
        }

        public float[] Rest() => Rest(new float[Channels]);

        public static float[] Rest(float[] into)
        {
            for (int c = 0; c < into.Length; c++) into[c] = IsShare(c) ? 1f : 0f;
            return into;
        }

        /// <summary>The values of `act` at `ms`; a channel it does not name is at rest.</summary>
        public void Read(FoeAct act, float ms, float[] into)
        {
            Rest(into);
            if (act.Compiled == null)
            {
                var compiled = new (int, ActKey[])[act.Tracks.Length];
                for (int i = 0; i < compiled.Length; i++) compiled[i] = (ChannelOf(act.Tracks[i].Channel), ActKey.Parse(act.Tracks[i].Keys));
                act.Compiled = compiled;
            }
            foreach ((int channel, ActKey[] keys) in act.Compiled) into[channel] = ActKey.At(keys, ms);
        }

        public int ChannelOf(string name)
        {
            int body = Array.IndexOf(BodyNames, name);
            if (body >= 0) return body;
            for (int j = 0; j <= Bends.Length; j++)
            {
                string part = j < Bends.Length ? Bends[j].Name : Layer?.Name;
                if (part == null) break;
                if (name == part) return Body + 3 * j;
                if (name == part + "X") return Body + 3 * j + 1;
                if (name == part + "Y") return Body + 3 * j + 2;
            }
            throw new ArgumentException("No part is called \"" + name + "\".", nameof(name));
        }
    }

    /// <summary>
    /// Bends the grids of a figure's pictures to an act's values. Moves are FigureSway's: x then y per point, in fractions of the
    /// picture, y down.
    /// </summary>
    public sealed class ActFigure
    {
        private readonly FoeActs _foe;
        private readonly SwaySpec _spec;
        private readonly int _columns, _rows;
        private readonly SwayGrid _grid;
        // [target][bend][point]; target 0 is the body, then the pieces. null = the bend does not touch the target.
        private readonly float[][][] _shares;
        private readonly float[] _sway;

        public ActFigure(FoeActs foe, SwaySpec spec, SwayGrid grid)
        {
            _foe = foe;
            _spec = spec;
            _grid = grid;
            _columns = grid.Columns;
            _rows = grid.Rows;
            _sway = new float[2 * grid.PointCount];
            _shares = new float[1 + foe.Pieces.Length][][];
            for (int k = 0; k < _shares.Length; k++)
            {
                ActPiece piece = k > 0 ? foe.Pieces[k - 1] : null;
                _shares[k] = new float[foe.Bends.Length][];
                for (int j = 0; j < foe.Bends.Length; j++)
                {
                    string name = foe.Bends[j].Name;
                    bool own = piece != null && Array.IndexOf(piece.Own, name) >= 0;
                    if (!own && (OwnedByAPiece(name) || (piece != null && Array.IndexOf(piece.Free, name) >= 0))) continue;
                    var share = new float[grid.PointCount];
                    for (int i = 0; i < share.Length; i++) share[i] = foe.Bends[j].Weight(X(i), Y(i), own);
                    _shares[k][j] = share;
                }
            }
        }

        private bool OwnedByAPiece(string bend)
        {
            foreach (ActPiece p in _foe.Pieces)
                if (Array.IndexOf(p.Own, bend) >= 0) return true;
            return false;
        }

        private float X(int point) => _spec.ArtWidth * (point % (_columns + 1)) / _columns;
        private float Y(int point) => _spec.ArtHeight * (point / (_columns + 1)) / _rows;

        /// <summary>
        /// `body` holds the sway's moves and takes the act's on top. `pieces` (one array per piece) and `layer` (the picture's four
        /// corners: a grid of one cell) may be null when those pictures are missing.
        /// </summary>
        public void Pose(float[] v, float[] body, float[][] pieces, float[] layer)
        {
            Array.Copy(body, _sway, body.Length);
            Bend(v, 0, body);
            if (pieces != null)
                for (int k = 0; k < pieces.Length; k++) Bend(v, k + 1, pieces[k]);
            if (layer != null) Lay(v, body, layer);
            Whole(v, body, _columns, _rows);
            if (pieces != null)
                foreach (float[] p in pieces) Whole(v, p, _columns, _rows);
            if (layer != null) Whole(v, layer, 1, 1);
        }

        private void Bend(float[] v, int target, float[] into)
        {
            Array.Copy(_sway, into, into.Length);
            float w = _spec.ArtWidth, h = _spec.ArtHeight;
            int points = into.Length / 2;
            // A bend turns what the bends before it have left, so each point goes through them in order.
            for (int i = 0; i < points; i++)
            {
                float x0 = X(i), y0 = Y(i), x = x0, y = y0;
                for (int j = 0; j < _foe.Bends.Length; j++)
                {
                    float[] share = _shares[target][j];
                    if (share == null || share[i] <= 0f) continue;
                    int c = FoeActs.Body + 3 * j;
                    if (v[c] == 0f && v[c + 1] == 0f && v[c + 2] == 0f) continue;
                    double a = v[c] * share[i] * Math.PI / 180.0;
                    float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
                    SwayPoint root = _foe.Bends[j].Root;
                    float rx = x - root.X, ry = y - root.Y;
                    x = root.X + cos * rx - sin * ry + v[c + 1] * share[i];
                    y = root.Y + sin * rx + cos * ry - v[c + 2] * share[i];
                }
                into[2 * i] += (x - x0) / w;
                into[2 * i + 1] += (y - y0) / h;
            }
        }

        private void Lay(float[] v, float[] body, float[] into)
        {
            ActLayer l = _foe.Layer;
            int c = _foe.LayerChannel;
            SwayPoint p = _grid.Moved(l.At, body);
            double a = v[c] * Math.PI / 180.0;
            if (l.Tilts)
            {
                // The lean of the body under the layer, read 200 px up
                SwayPoint q = _grid.Moved(new SwayPoint(l.At.X, l.At.Y - 200f), body);
                a += Math.Atan2(q.X - p.X, p.Y - q.Y);
            }
            if (l.Foot is SwayPoint foot && Math.Abs(v[c]) < 1f) a += Math.Atan2(p.X - l.At.X, foot.Y - l.At.Y);
            float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 * _spec.ArtWidth, y = i / 2 * _spec.ArtHeight, rx = x - l.At.X, ry = y - l.At.Y;
                into[2 * i] = (p.X + v[c + 1] + cos * rx - sin * ry - x) / _spec.ArtWidth;
                into[2 * i + 1] = (p.Y - v[c + 2] + sin * rx + cos * ry - y) / _spec.ArtHeight;
            }
        }

        // roll and big: the whole picture about its middle
        private void Whole(float[] v, float[] moves, int columns, int rows)
        {
            float big = v[FoeActs.Big], roll = v[FoeActs.Roll], w = _spec.ArtWidth, h = _spec.ArtHeight;
            if (big == 1f && roll == 0f) return;
            SwayPoint m = _foe.Middle ?? new SwayPoint(w / 2f, h * 0.55f);
            float cos = big * (float)Math.Cos(roll * Math.PI / 180.0), sin = big * (float)Math.Sin(roll * Math.PI / 180.0);
            for (int i = 0; i < moves.Length / 2; i++)
            {
                float x = w * (i % (columns + 1)) / columns, y = h * (i / (columns + 1)) / rows;
                float rx = x + moves[2 * i] * w - m.X, ry = y + moves[2 * i + 1] * h - m.Y;
                moves[2 * i] = (m.X + cos * rx - sin * ry - x) / w;
                moves[2 * i + 1] = (m.Y + sin * rx + cos * ry - y) / h;
            }
        }
    }

    public enum ActKind { Rest, Attack, Hit, Charge, Fall }

    /// <summary>One enemy's motions in time: what it is doing now, laid over its idle, without a jump where one takes over from another.</summary>
    public sealed class ActPlayer
    {
        /// <summary>
        /// An attack: drawn back until WindUpMs, the blow at ContactMs, held until HoldMs. The wind-up is 160 ms longer than
        /// BattlePacing.EnemyMotionMs, or it could not be read as each enemy's own; the drive itself stays as fast.
        /// </summary>
        public const float WindUpMs = 320f, ContactMs = 450f, HoldMs = 760f;
        /// <summary>The way home, HitMs beside the flow, FallMs in it.</summary>
        public const float HomeMs = 200f, HitMs = 420f, FallMs = 1000f;
        private const float BlendMs = 100f;

        public readonly FoeActs Foe;
        private readonly float[] _now, _rest, _act, _swell, _left;
        private float _restMs, _runMs, _sinceMs = BlendMs, _share = 1f, _homeMs = -1f, _homeLength = 1f;
        private bool _swollen;

        /// <param name="restMs">How far the idle has come, so that two of a kind are not in step.</param>
        public ActPlayer(FoeActs foe, float restMs = 0f)
        {
            Foe = foe ?? throw new ArgumentNullException(nameof(foe));
            _now = foe.Rest();
            _rest = foe.Rest();
            _act = foe.Rest();
            _swell = foe.Rest();
            _left = new float[foe.Channels];
            if (foe.Idle != null) _restMs = restMs % foe.Idle.PeriodMs;
            Settle();
        }

        public ActKind Kind { get; private set; }
        /// <summary>How far the motion has come; at rest, how far its idle has.</summary>
        public float Ms { get; private set; }
        public float RestMs => _restMs;
        public bool GoingHome => _homeMs >= 0f;
        /// <summary>It burst (FoeAct.Gone) and is no longer there.</summary>
        public bool Gone { get; private set; }
        /// <summary>The idle does not move (reduced motion).</summary>
        public bool Still;

        public float[] Values => _now;
        public float this[int channel] => _now[channel];
        public float ShakeX => _now[FoeActs.Shake] * (float)Math.Sin(_runMs * 0.075f);

        public FoeAct Act => Kind == ActKind.Rest ? Foe.Idle : Of(Kind);

        public FoeAct Of(ActKind kind)
        {
            switch (kind)
            {
                case ActKind.Attack: return Foe.Attack;
                case ActKind.Hit: return Foe.Hit;
                case ActKind.Charge: return Foe.Charge;
                case ActKind.Fall: return Foe.Fall;
                default: return null;
            }
        }

        public float LengthOf(ActKind kind)
        {
            float own = Of(kind)?.LengthMs ?? 0f;
            return own > 0f ? own : kind == ActKind.Attack ? HoldMs : kind == ActKind.Hit ? HitMs : FallMs;
        }

        /// <summary>
        /// Begins `kind` at `fromMs`. `share` = how far a hit throws it. `again` = a second blow of an attack that is still held:
        /// it goes on from where the first one stands.
        /// </summary>
        public void Start(ActKind kind, float fromMs = 0f, float share = 1f, bool again = false)
        {
            if (Of(kind) == null || Gone) return;
            if (kind == ActKind.Attack || kind == ActKind.Fall) _swollen = false;
            for (int c = 0; c < _left.Length; c++) _left[c] = _now[c];
            Kind = kind;
            Ms = fromMs;
            _share = share;
            _homeMs = -1f;
            _sinceMs = BlendMs;
            Settle();
            for (int c = 0; c < _left.Length; c++) _left[c] -= _now[c];
            // The View has already carried these two into where the figure stands.
            if (!again) _left[FoeActs.Go] = _left[FoeActs.Wind] = 0f;
            _sinceMs = 0f;
            _left[FoeActs.Roll] = Turn(_left[FoeActs.Roll]);
            if (Foe.Layer != null) _left[Foe.LayerChannel] = Turn(_left[Foe.LayerChannel]);
            Settle();
        }

        /// <summary>An attack held, or still on its way, goes back to rest over `ms`.</summary>
        public void SendHome(float ms)
        {
            if (Kind != ActKind.Attack || GoingHome || Foe.Attack.Gone) return;
            _homeMs = 0f;
            _homeLength = Math.Max(1f, ms);
        }

        /// <summary>At rest at once, as if nothing had happened.</summary>
        public void Reset()
        {
            Kind = ActKind.Rest;
            Ms = 0f;
            Gone = false;
            _swollen = false;
            _homeMs = -1f;
            _sinceMs = BlendMs;
            Settle();
        }

        /// <summary>One frame: the motion on the battle's time, the idle on real time.</summary>
        public void Step(float dtSceneMs, float dtRealMs)
        {
            FoeAct idle = Foe.Idle;
            if (idle != null && !Still) _restMs = (_restMs + dtRealMs) % idle.PeriodMs;
            _runMs += dtSceneMs;
            _sinceMs += dtSceneMs;
            if (Kind != ActKind.Rest)
            {
                Ms += dtSceneMs;
                if (GoingHome) _homeMs += dtSceneMs;
                if (Kind == ActKind.Attack && Foe.Attack.Gone && _act[FoeActs.Fade] <= 0f) Gone = true;
                if (Kind == ActKind.Charge && Ms >= LengthOf(ActKind.Charge))
                {
                    Foe.Read(Foe.Charge, Ms, _swell);
                    _swollen = true;
                    Kind = ActKind.Rest;
                }
                else if ((Kind == ActKind.Hit && Ms >= HitMs) || (GoingHome && _homeMs >= _homeLength))
                {
                    Kind = ActKind.Rest;
                    _homeMs = -1f;
                }
            }
            if (Kind == ActKind.Rest) Ms = _restMs;
            Settle();
        }

        private void Settle()
        {
            if (Foe.Idle != null && !Still) Foe.Read(Foe.Idle, _restMs, _rest);
            else FoeActs.Rest(_rest);
            int spin = Foe.Layer != null && Foe.Layer.Spins ? Foe.LayerChannel : -1;
            if (_swollen)
                for (int c = 0; c < _rest.Length; c++) _rest[c] = FoeActs.IsShare(c) ? _rest[c] * _swell[c] : _rest[c] + _swell[c];

            float idle = 1f, home = 0f;
            if (Kind == ActKind.Rest) FoeActs.Rest(_act);
            else
            {
                Foe.Read(Of(Kind), Math.Min(Ms, LengthOf(Kind)), _act);
                idle = Kind == ActKind.Hit ? 1f - Math.Min(1f, Ms / 80f) * (1f - Math.Max(0f, Math.Min(1f, (Ms - 300f) / 120f))) : 1f - Math.Min(1f, Ms / 140f);
                if (GoingHome)
                {
                    float t = Math.Min(1f, _homeMs / _homeLength);
                    home = t < 0.5f ? 4f * t * t * t : 1f - (float)Math.Pow(-2f * t + 2f, 3) / 2f;
                    idle = Math.Max(idle, home);
                    // Whole turns are not wound back.
                    _act[FoeActs.Roll] = Turn(_act[FoeActs.Roll]);
                    if (spin >= 0) _act[spin] = Turn(_act[spin]);
                }
            }
            float left = 1f - FigureSway.Smooth(0f, BlendMs, _sinceMs);
            for (int c = 0; c < _now.Length; c++)
            {
                float one = FoeActs.IsShare(c) ? 1f : 0f;
                float act = one + (_act[c] - one) * (Kind == ActKind.Hit ? _share : 1f) * (1f - home);
                float rest = one + (_rest[c] - one) * (c == spin ? 1f : idle);
                _now[c] = (one > 0f ? act * rest : act + rest) + (left > 0f ? _left[c] * left : 0f);
            }
            if (Gone) _now[FoeActs.Fade] = 0f;
        }

        private static float Turn(float degrees) => (float)Math.IEEERemainder(degrees, 360.0);
    }

    /// <summary>The particles a figure's motions have thrown. They fly on their own once out, also after it has fallen.</summary>
    public sealed class ActSparks
    {
        private sealed class Burst
        {
            public ActFx Fx;
            public int Salt;
            public float Age, Scale;
            public SwayPoint[] From;
        }

        private readonly List<Burst> _bursts = new List<Burst>();
        private FoeAct _act;
        private float _ms;

        /// <summary>Stage px per px of the lengths written in ActFx: the battle's camera makes the figures larger or smaller.</summary>
        public float Scale = 1f;

        public bool Any => _bursts.Count > 0;

        /// <summary>Throws what `act` throws between the last call and `ms`. `place` says where a point of the picture lies on the stage now.</summary>
        public void Follow(FoeAct act, float ms, Func<SwayPoint, SwayPoint> place)
        {
            float since = act == _act && ms >= _ms ? _ms : act == _act && act != null && act.PeriodMs > 0f ? -1f : ms - 0.001f;
            _act = act;
            _ms = ms;
            if (act == null) return;
            for (int q = 0; q < act.Fx.Length; q++)
            {
                ActFx f = act.Fx[q];
                if (f.AtMs <= since || f.AtMs > ms) continue;
                var b = new Burst { Fx = f, Salt = q * 97, Scale = Scale, From = new SwayPoint[f.Count] };
                for (int i = 0; i < f.Count; i++)
                    b.From[i] = place(new SwayPoint(f.At.X + (Pick(b, i, 2) - 0.5f) * f.Box.X, f.At.Y + (Pick(b, i, 3) - 0.5f) * f.Box.Y));
                _bursts.Add(b);
            }
        }

        public void Step(float dtMs)
        {
            foreach (Burst b in _bursts) b.Age += dtMs;
            _bursts.RemoveAll(b => b.Age > b.Fx.LifeMs + 160f);
        }

        public void Clear()
        {
            _bursts.Clear();
            _act = null;
        }

        private static float Pick(Burst b, int i, int j) => (float)FigureAura.Pick(i * 11 + j + b.Salt);

        /// <summary>Adds the dots of this moment, in stage px.</summary>
        public void Fill(List<AuraDot> into)
        {
            foreach (Burst b in _bursts)
                for (int i = 0; i < b.Fx.Count; i++) Fill(b, i, into);
        }

        private static void Fill(Burst b, int i, List<AuraDot> into)
        {
            ActFx f = b.Fx;
            double R(int j) => Pick(b, i, j);
            // Of many, not all start at once.
            double late = f.Count > 3 ? R(1) * Math.Min(160.0, f.LifeMs * 0.25) : i * 40.0, u = (b.Age - late) / f.LifeMs;
            if (u < 0.0 || u >= 1.0) return;
            ActFxKind k = f.Kind;
            double gone = 1.0 - (1.0 - u) * (1.0 - u), dir = (f.Direction + (R(4) - 0.5) * f.Spread) * Math.PI / 180.0, far = (f.Near + (f.Far - f.Near) * R(5)) * gone;
            bool leaf = k == ActFxKind.Leaf || k == ActFxKind.Petal;
            bool grows = k == ActFxKind.Ring || k == ActFxKind.Flash || k == ActFxKind.Arc || k == ActFxKind.Wisp;
            double size = f.SizeFrom + (f.SizeTo - f.SizeFrom) * (grows ? gone : R(6));
            far *= b.Scale;
            size *= b.Scale;
            double x = b.From[i].X + Math.Cos(dir) * far, y = b.From[i].Y + Math.Sin(dir) * far + b.Scale * f.Drop * u * u, turn = 0.0, w = size, h = size;
            double alpha = Math.Min(1.0, u * 10.0) * Math.Pow(1.0 - u, leaf ? 0.6 : 1.1);
            switch (k)
            {
                case ActFxKind.Leaf:
                case ActFxKind.Petal:
                    x += Math.Sin(u * 9.0 + R(7) * 6.0) * 9.0;
                    turn = R(8) * 6.3 + u * (R(9) - 0.5) * 14.0;
                    h *= 0.55 + 0.45 * Math.Abs(Math.Cos(u * 10.0 + R(10) * 6.0));
                    break;
                case ActFxKind.Shard:
                case ActFxKind.Twig:
                    turn = R(8) * 6.3 + u * (R(9) - 0.5) * 18.0;
                    break;
                case ActFxKind.Wisp:
                    turn = R(8) * 6.3 + u;
                    alpha *= 0.55;
                    break;
                case ActFxKind.Light:
                    w = h = size * 2.0;
                    alpha *= 0.75 + 0.25 * Math.Sin(u * 18.0 + i * 2.0);
                    break;
                case ActFxKind.Gust:
                case ActFxKind.Streak:
                    turn = dir + Math.PI;
                    h *= k == ActFxKind.Streak ? 0.1 : 0.34;
                    if (k == ActFxKind.Gust) alpha *= 0.55;
                    break;
                case ActFxKind.Claw:
                    // Three nails side by side, which stay where they cut.
                    turn = dir + Math.PI - 0.75;
                    x = b.From[i].X + (i - 1) * 26.0;
                    y = b.From[i].Y + (i - 1) * 6.0;
                    h *= 0.34;
                    break;
                case ActFxKind.Arc:
                    turn = u * 5.0 + i * 2.1;
                    break;
            }
            int shape = k == ActFxKind.Wisp ? i % FigureAura.Wisps : (int)k;
            into.Add(new AuraDot((float)x, (float)y, (float)w, (float)(h * f.Flat), (float)turn, (float)alpha, f.Colors[i % f.Colors.Length], shape));
        }
    }
}
