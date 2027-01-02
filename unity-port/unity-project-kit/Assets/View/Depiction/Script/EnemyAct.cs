// How an enemy's own motions (EnemyActs) are written and played: whole-body moves, bends of the standing picture's grid, parts
// cut out of the picture, and the particles a motion throws. Pure C#: the View lays the pictures and reads the numbers.
//
// A track is keys "ms:value"; the letter after a value says how it is reached: o slows down, i speeds up, l is even, none is
// smooth at both ends. Channels of the body: wind = px back from the hero, go = the share of the way to him, up = px up,
// rot = degrees about the feet, roll = degrees about Middle, sx / sy = stretch, big = size, dark = brightness, fade = opacity,
// bare = opacity of all but the pieces that stay (ActPiece.Stays): a ghost leaves its sword behind,
// glow = light over the paint, shake = px, night = how dark the scene behind the figures is, turn = 1 shows the parts drawn from
// another side (ActPiece.Turned). A bend's own name turns it, its
// name + X / Y moves what lies past it (Y up). A fall does not use rot: the painted ground at the feet would tilt with the figure
// (Koudai-san, 2026-12-31, who kept it for the stag alone). orbit = degrees the leaves round the body have gone, orbitR = the share their ring grows by.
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
        /// <summary>Cut parts it takes along whole, wherever they are painted: an arm that hangs past From keeps its shape while the trunk bows.</summary>
        public string[] Carries = Array.Empty<string>();

        public ActBend(string name, SwayPoint root, SwayPoint from, SwayPoint to, SwayZone zone = null)
        {
            Name = name;
            Root = root;
            From = from;
            To = to;
            Zone = zone;
        }

        /// <summary>`piece` = the cut part the point is painted on, null = the body.</summary>
        public float Weight(float x, float y, ActPiece piece)
        {
            if (piece != null && Array.IndexOf(Carries, piece.Name) >= 0) return 1f;
            bool whole = piece != null && Array.IndexOf(piece.Own, Name) >= 0;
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
        /// <summary>True: shown only while the turn channel is up; false: only while it is down; null: always. A leg painted from the front cannot kneel, so another drawing of it takes over.</summary>
        public bool? Turned;
        /// <summary>The bare channel does not fade it.</summary>
        public bool Stays;

        public ActPiece(string name, bool front, string[] own, params string[] free)
        {
            Name = name;
            Front = front;
            Own = own;
            Free = free;
        }
    }

    /// <summary>A part cut out whole that never bends: it rides on the body's point At and turns about it (a spear, a hood).</summary>
    public sealed class ActLayer
    {
        public readonly string Name;
        public readonly SwayPoint At;
        /// <summary>The end that stays on the ground while the layer is neither turned by its own track nor carried away.</summary>
        public SwayPoint? Foot;
        /// <summary>It tilts as the body under At does.</summary>
        public bool Tilts;
        /// <summary>The cut part whose point At is; null = the body's.</summary>
        public string On;
        public bool Front;

        public ActLayer(string name, SwayPoint at)
        {
            Name = name;
            At = at;
        }
    }

    /// <summary>
    /// Leaves that circle the body for good, in picture px: those on the far side of the ring fly behind it. A motion adds to
    /// their turning and never holds it.
    /// </summary>
    public sealed class ActOrbit
    {
        public readonly SwayPoint At;
        public readonly float Radius, Size;
        public readonly int Count;
        /// <summary>The ring's height as a share of its width, and its slope in degrees.</summary>
        public float Flat = 1f, Tilt;
        public readonly AuraColor[] Colors;
        /// <summary>How many leaves the foe's own picture of them holds, side by side (FoeActs.LeavesPart); 0 = it has none.</summary>
        public int Painted;

        public ActOrbit(SwayPoint at, float radius, int count, float size, params int[] colors)
        {
            At = at;
            Radius = radius;
            Count = count;
            Size = size;
            Colors = ActFx.ColorsOf(colors);
        }

        /// <summary>Adds the leaves of a moment. `turned` and `wider` are the orbit's two channels; each also bobs and flutters on `seconds`. `painted` = dots of the foe's own picture, by its number of the leaf, not of ActFxShape.</summary>
        public void Fill(float turned, float wider, float seconds, bool painted, List<AuraDot> behind, List<AuraDot> front)
        {
            double tilt = Tilt * Math.PI / 180.0, ct = Math.Cos(tilt), st = Math.Sin(tilt);
            for (int i = 0; i < Count; i++)
            {
                int seed = i * 7 + 41;
                double R(int j) => FigureAura.Pick(seed + j);
                double a = 2.0 * Math.PI * i / Count + (R(1) - 0.5) * 0.3 - turned * Math.PI / 180.0, c = Math.Cos(a), s = Math.Sin(a);
                double x = Radius * (1.0 + wider) * (0.9 + 0.2 * R(2)), y = x * Flat * s + 68.0 * (R(3) - 0.5) + 9.0 * Math.Sin(seconds * 1.7 + R(4) * 6.3);
                x *= c;
                double size = Size * (0.8 + 0.4 * R(5)) * (1.0 + 0.22 * s), turn = Math.Atan2(-Flat * c, s) + tilt + 0.5 * Math.Sin(seconds * 1.3 + R(7) * 6.3);
                var lit = (byte)Math.Round(255.0 * (0.79 + 0.21 * s));
                (s < 0.0 ? behind : front).Add(new AuraDot((float)(At.X + x * ct - y * st), (float)(At.Y + x * st + y * ct), (float)size,
                    (float)(size * (0.72 + 0.28 * Math.Sin(seconds * 2.1 + R(6) * 6.3))), (float)turn, painted ? 1f : (float)(0.86 + 0.14 * s),
                    painted ? new AuraColor(lit, lit, lit) : Colors[i % Colors.Length], painted ? i % Painted : (int)ActFxKind.Leaf));
            }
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
        /// <summary>The cut part At is painted on, which carries it; null = the body.</summary>
        public string Ride;
        /// <summary>It starts at the hero: At and Box are then stage px from between the hero's feet, y up.</summary>
        public bool OnHero;
        /// <summary>It flies to the hero and spreads there (Near to Far): the box it lands in, how high, and how far up it bows on the way (stage px).</summary>
        public SwayPoint? To;
        public float Land, Lift;
        /// <summary>Side by side across Box instead of anywhere in it.</summary>
        public bool Even;
        public float Alpha = 1f;
        /// <summary>As ActOrbit.Painted: it flies as those leaves where their picture is there.</summary>
        public int Painted;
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
            Colors = ColorsOf(colors);
        }

        internal static AuraColor[] ColorsOf(int[] colors)
        {
            var read = new AuraColor[colors.Length];
            for (int i = 0; i < read.Length; i++) read[i] = new AuraColor((byte)(colors[i] >> 16), (byte)(colors[i] >> 8), (byte)colors[i]);
            return read;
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
        /// <summary>From here on the figure has spent, or filled, what ActPlayer.Empty is about; 0 = it does not.</summary>
        public float SpendsMs, FillsMs;
        /// <summary>The figure is no more once it is over, and does not come back.</summary>
        public bool Gone;

        public bool Moves(int channel)
        {
            foreach ((string name, string _) in Tracks)
                if (name == FoeActs.NameOf(channel)) return true;
            return false;
        }

        internal (int Channel, ActKey[] Keys)[] Compiled;
    }

    /// <summary>What one action of the enemy plays. Act: an attack of its own; null = the foe's motion of that kind.</summary>
    public sealed class ActMove
    {
        public readonly string Action;
        public readonly ActKind Kind;
        public readonly FoeAct Act;

        public ActMove(string action, ActKind kind, FoeAct act = null)
        {
            Action = action;
            Kind = kind;
            Act = act;
        }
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
        // The body's channels, then three per bend (turn, X, Y), then the layer's three, then the orbit's two. From Sx to Bare, 1 is at rest.
        public const int Wind = 0, Go = 1, Up = 2, Rot = 3, Roll = 4, Shake = 5, Glow = 6, Night = 7, Turn = 8, Sx = 9, Sy = 10, Big = 11, Dark = 12, Fade = 13, Bare = 14, Body = 15;
        private static readonly string[] BodyNames = { "wind", "go", "up", "rot", "roll", "shake", "glow", "night", "turn", "sx", "sy", "big", "dark", "fade", "bare" };

        /// <summary>How far from the hero's middle its step in ends; 0 = EnemyBody's. A long weapon stops further off.</summary>
        public float Clear;
        /// <summary>What roll and big turn about; null = the middle of the picture, a little low.</summary>
        public SwayPoint? Middle;
        public ActBend[] Bends = Array.Empty<ActBend>();
        public ActPiece[] Pieces = Array.Empty<ActPiece>();
        /// <summary>What a piece alone follows does not carry the haze and the particles of the body along: a dropped sword would take them down with it.</summary>
        public bool Apart;
        /// <summary>The motions of single actions, where they are not the one their kind of action plays.</summary>
        public ActMove[] Moves = Array.Empty<ActMove>();
        public ActLayer Layer;
        public ActOrbit Orbit;
        /// <summary>It is drawn as a jointed puppet, not from its one standing picture: it then has no bends, pieces or layer.</summary>
        public FoePuppet Puppet;
        /// <summary>The colour of its glow.</summary>
        public AuraColor GlowColor = new AuraColor(255, 255, 255);
        /// <summary>Kick: its attack for an action of the 打 system, null = Attack for all. Cast: what helps or guards itself. Load: it fills what its attack spent.</summary>
        public FoeAct Idle, Attack, Kick, Cast, Load, Hit, Charge, Fall;

        public int Channels => Body + 3 * (Bends.Length + (Layer != null ? 1 : 0)) + (Orbit != null ? 2 : 0) + (Puppet != null ? Puppet.Channels.Count : 0);
        public int OrbitChannel => Orbit != null ? Channels - 2 : -1;
        public int PuppetChannel => Puppet != null ? Body : -1;
        public int LayerChannel => Layer != null ? Body + 3 * Bends.Length : -1;

        /// <summary>Of the body's channels only.</summary>
        public static string NameOf(int channel) => BodyNames[channel];

        public static bool IsShare(int channel) => channel >= Sx && channel <= Bare;

        /// <summary>The name of the body's own picture among the parts, once the others are cut out of it.</summary>
        public const string BodyPart = "body";

        /// <summary>The picture of the leaves round it, beside the parts; without it ActFxShape's plain leaf is drawn.</summary>
        public const string LeavesPart = "leaves";

        /// <summary>The cut pictures from the back to the front; empty when the figure is drawn from its one standing picture.</summary>
        public string[] PartNames()
        {
            if (Puppet != null)
            {
                var pictures = new string[Puppet.Parts.Count];
                for (int i = 0; i < pictures.Length; i++) pictures[i] = Puppet.Parts[i].Picture;
                return pictures;
            }
            if (Pieces.Length == 0 && Layer == null) return Array.Empty<string>();
            var names = new List<string>();
            foreach (ActPiece p in Pieces) if (!p.Front) names.Add(p.Name);
            names.Add(BodyPart);
            // Before the body and under the front pieces: a hand closes over the shaft.
            if (Layer != null && !Layer.Front) names.Add(Layer.Name);
            foreach (ActPiece p in Pieces) if (p.Front) names.Add(p.Name);
            if (Layer != null && Layer.Front) names.Add(Layer.Name);
            return names.ToArray();
        }

        /// <summary>Whether the part of PartNames is drawn at the values `v`.</summary>
        public bool Shows(string part, float[] v)
        {
            foreach (ActPiece p in Pieces)
                if (p.Name == part) return p.Turned == null || p.Turned.Value == v[Turn] >= 0.5f;
            return true;
        }

        /// <summary>The opacity of the part of PartNames at the values `v`, FoeActs.Fade apart.</summary>
        public float OpacityOf(string part, float[] v)
        {
            foreach (ActPiece p in Pieces)
                if (p.Name == part && p.Stays) return 1f;
            return Math.Max(0f, Math.Min(1f, v[Bare]));
        }

        /// <summary>The motion of the action `id`, or null when its kind of action decides.</summary>
        public ActMove MoveOf(string id) => id != null ? Array.Find(Moves, m => m.Action == id) : null;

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
            if (Puppet != null)
                for (int j = 0; j < Puppet.Channels.Count; j++)
                    if (name == Puppet.Channels[j]) return PuppetChannel + j;
            if (Orbit != null && name == "orbit") return OrbitChannel;
            if (Orbit != null && name == "orbitR") return OrbitChannel + 1;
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
                    for (int i = 0; i < share.Length; i++) share[i] = foe.Bends[j].Weight(X(i), Y(i), piece);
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
            if (layer != null) Lay(v, pieces != null && _foe.Layer.On != null ? pieces[Array.FindIndex(_foe.Pieces, p => p.Name == _foe.Layer.On)] : body, body, layer);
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
                    if (share != null) Turn(v, j, share[i], ref x, ref y);
                }
                into[2 * i] += (x - x0) / w;
                into[2 * i + 1] += (y - y0) / h;
            }
        }

        /// <summary>
        /// Where a loose point painted at `at` lies after the last Pose of `v`: what flies off a part goes with it, though no grid
        /// of the body holds that part. `ride` = the cut part it is painted on.
        /// </summary>
        public SwayPoint Moved(SwayPoint at, float[] v, string ride = null)
        {
            ActPiece piece = ride != null ? Array.Find(_foe.Pieces, p => p.Name == ride) : null;
            SwayPoint swayed = _grid.Moved(at, _sway);
            float x = at.X, y = at.Y;
            for (int j = 0; j < _foe.Bends.Length; j++)
            {
                ActBend bend = _foe.Bends[j];
                if (piece != null && Array.IndexOf(piece.Free, bend.Name) >= 0) continue;
                if (_foe.Apart && (piece == null || Array.IndexOf(piece.Own, bend.Name) < 0) && OwnedByAPiece(bend.Name)) continue;
                Turn(v, j, bend.Weight(at.X, at.Y, piece), ref x, ref y);
            }
            x += swayed.X - at.X;
            y += swayed.Y - at.Y;
            Whole(v, ref x, ref y);
            return new SwayPoint(x, y);
        }

        private void Turn(float[] v, int bend, float share, ref float x, ref float y)
        {
            int c = FoeActs.Body + 3 * bend;
            if (share <= 0f || (v[c] == 0f && v[c + 1] == 0f && v[c + 2] == 0f)) return;
            double a = v[c] * share * Math.PI / 180.0;
            float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
            SwayPoint root = _foe.Bends[bend].Root;
            float rx = x - root.X, ry = y - root.Y;
            x = root.X + cos * rx - sin * ry + v[c + 1] * share;
            y = root.Y + sin * rx + cos * ry - v[c + 2] * share;
        }

        private void Lay(float[] v, float[] under, float[] body, float[] into)
        {
            ActLayer l = _foe.Layer;
            int c = _foe.LayerChannel;
            SwayPoint p = _grid.Moved(l.At, under);
            double a = v[c] * Math.PI / 180.0;
            if (l.Tilts)
            {
                // The lean of the body under the layer, read 200 px up
                SwayPoint q = _grid.Moved(new SwayPoint(l.At.X, l.At.Y - 200f), under);
                a += Math.Atan2(q.X - p.X, p.Y - q.Y);
            }
            if (l.Foot is SwayPoint foot) a += Math.Atan2(p.X - l.At.X, foot.Y - l.At.Y) * Math.Max(0f, 1f - Math.Abs(v[c]) / 8f) * Math.Max(0f, 1f - Math.Abs(p.X - l.At.X) / 40f);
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
            if (v[FoeActs.Big] == 1f && v[FoeActs.Roll] == 0f) return;
            float w = _spec.ArtWidth, h = _spec.ArtHeight;
            for (int i = 0; i < moves.Length / 2; i++)
            {
                float x = w * (i % (columns + 1)) / columns, y = h * (i / (columns + 1)) / rows;
                float nx = x + moves[2 * i] * w, ny = y + moves[2 * i + 1] * h;
                Whole(v, ref nx, ref ny);
                moves[2 * i] = (nx - x) / w;
                moves[2 * i + 1] = (ny - y) / h;
            }
        }

        private void Whole(float[] v, ref float x, ref float y)
        {
            float big = v[FoeActs.Big], roll = v[FoeActs.Roll];
            if (big == 1f && roll == 0f) return;
            SwayPoint m = _foe.Middle ?? new SwayPoint(_spec.ArtWidth / 2f, _spec.ArtHeight * 0.55f);
            float cos = big * (float)Math.Cos(roll * Math.PI / 180.0), sin = big * (float)Math.Sin(roll * Math.PI / 180.0), rx = x - m.X, ry = y - m.Y;
            x = m.X + cos * rx - sin * ry;
            y = m.Y + sin * rx + cos * ry;
        }
    }

    public enum ActKind { Rest, Attack, Kick, Cast, Load, Hit, Charge, Fall }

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
        private float _restMs, _runMs, _sinceMs = BlendMs, _homeMs = -1f, _homeLength = 1f;
        private bool _swollen;
        private FoeAct _attack, _next;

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
        /// <summary>In one of its attacks, not yet on the way home.</summary>
        public bool Striking => (Kind == ActKind.Attack || Kind == ActKind.Kick) && !GoingHome;
        /// <summary>It burst (FoeAct.Gone) and is no longer there.</summary>
        public bool Gone { get; private set; }
        /// <summary>It shot its bolt and has not laid the next one yet: its own motions change it (FoeAct.SpendsMs, FillsMs), and at rest the View sets what the battle says.</summary>
        public bool Empty { get; set; }
        /// <summary>The idle does not move (reduced motion).</summary>
        public bool Still;

        public float[] Values => _now;
        public float this[int channel] => _now[channel];
        public float ShakeX => _now[FoeActs.Shake] * (float)Math.Sin(_runMs * 0.075f);

        public FoeAct Act => Kind == ActKind.Rest ? Foe.Idle : Of(Kind);

        /// <summary>The attack to come is this one; null = the foe's own.</summary>
        public void Choose(FoeAct attack)
        {
            // The one that runs is read until the next begins.
            _next = attack;
        }

        public FoeAct Of(ActKind kind)
        {
            switch (kind)
            {
                case ActKind.Attack: return _attack ?? Foe.Attack;
                case ActKind.Kick: return Foe.Kick;
                case ActKind.Cast: return Foe.Cast;
                case ActKind.Load: return Foe.Load;
                case ActKind.Hit: return Foe.Hit;
                case ActKind.Charge: return Foe.Charge;
                case ActKind.Fall: return Foe.Fall;
                default: return null;
            }
        }

        public float LengthOf(ActKind kind)
        {
            float own = Of(kind)?.LengthMs ?? 0f;
            return own > 0f ? own : kind == ActKind.Hit ? HitMs : kind == ActKind.Fall ? FallMs : HoldMs;
        }

        /// <summary>
        /// Begins `kind` at `fromMs`. `again` = a second blow of an attack that is still held:
        /// it goes on from where the first one stands.
        /// </summary>
        public void Start(ActKind kind, float fromMs = 0f, bool again = false)
        {
            if (Of(kind) == null || Gone) return;
            if (kind != ActKind.Hit && kind != ActKind.Charge) _swollen = false;
            for (int c = 0; c < _left.Length; c++) _left[c] = _now[c];
            if (kind == ActKind.Attack) _attack = _next;
            Kind = kind;
            Ms = fromMs;
            _homeMs = -1f;
            _sinceMs = BlendMs;
            Settle();
            for (int c = 0; c < _left.Length; c++) _left[c] -= _now[c];
            // The View has already carried these two into where the figure stands.
            if (!again) _left[FoeActs.Go] = _left[FoeActs.Wind] = 0f;
            _sinceMs = 0f;
            _left[FoeActs.Roll] = Turn(_left[FoeActs.Roll]);
            if (Foe.Orbit != null) _left[Foe.OrbitChannel] = Turn(_left[Foe.OrbitChannel]);
            Settle();
        }

        /// <summary>An attack held, or still on its way, goes back to rest over `ms`.</summary>
        public void SendHome(float ms)
        {
            if (Kind != ActKind.Cast && Kind != ActKind.Load && !Striking || Act.Gone) return;
            if (GoingHome) return;
            _homeMs = 0f;
            _homeLength = Math.Max(1f, ms);
        }

        /// <summary>At rest at once, as if nothing had happened.</summary>
        public void Reset()
        {
            Kind = ActKind.Rest;
            Ms = 0f;
            Gone = false;
            Empty = false;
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
                // Nothing in the battle's beats waits for a cast, so it ends by itself.
                if ((Kind == ActKind.Cast || Kind == ActKind.Load) && Ms >= LengthOf(Kind)) SendHome(HomeMs);
                if (Act.SpendsMs > 0f && Ms >= Act.SpendsMs) Empty = true;
                if (Act.FillsMs > 0f && Ms >= Act.FillsMs) Empty = false;
                if (Kind == ActKind.Attack && Act.Gone && _act[FoeActs.Fade] <= 0f) Gone = true;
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
            int spin = Foe.OrbitChannel;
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
                float act = one + (_act[c] - one) * (1f - home);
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
            public SwayPoint Hero;
        }

        private readonly List<Burst> _bursts = new List<Burst>();
        private FoeAct _act;
        private float _ms;

        /// <summary>Stage px per px of the lengths written in ActFx: the battle's camera makes the figures larger or smaller.</summary>
        public float Scale = 1f;

        public bool Any => _bursts.Count > 0;

        /// <summary>Throws what `act` throws between the last call and `ms`. `place` says where a point of the picture, on that cut part, lies on the stage now; `hero` is between the hero's feet.</summary>
        public void Follow(FoeAct act, float ms, Func<SwayPoint, string, SwayPoint> place, SwayPoint hero)
        {
            float since = act == _act && ms >= _ms ? _ms : act == _act && act != null && act.PeriodMs > 0f ? -1f : ms - 0.001f;
            _act = act;
            _ms = ms;
            if (act == null) return;
            for (int q = 0; q < act.Fx.Length; q++)
            {
                ActFx f = act.Fx[q];
                if (f.AtMs <= since || f.AtMs > ms) continue;
                var b = new Burst { Fx = f, Salt = q * 97, Scale = Scale, From = new SwayPoint[f.Count], Hero = hero };
                for (int i = 0; i < f.Count; i++)
                {
                    float across = f.Even ? (i + 0.3f + 0.4f * Pick(b, i, 2)) / f.Count : Pick(b, i, 2);
                    var at = new SwayPoint(f.At.X + (across - 0.5f) * f.Box.X, f.At.Y + (Pick(b, i, 3) - 0.5f) * f.Box.Y);
                    b.From[i] = f.OnHero ? new SwayPoint(hero.X + Scale * at.X, hero.Y - Scale * at.Y) : place(at, f.Ride);
                }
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

        /// <summary>Adds the dots of this moment, in stage px; those of the foe's own leaves (ActFx.Painted) to `leaves` when it is given.</summary>
        public void Fill(List<AuraDot> into, List<AuraDot> leaves = null)
        {
            foreach (Burst b in _bursts)
                for (int i = 0; i < b.Fx.Count; i++) Fill(b, i, into, leaves);
        }

        private static void Fill(Burst b, int i, List<AuraDot> into, List<AuraDot> leaves)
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
            if (f.To is SwayPoint land)
            {
                // It reaches the hero at 0.4 of its life and spreads there for the rest.
                double k0 = Math.Min(1.0, u / 0.4), on = k0 * k0 * (3.0 - 2.0 * k0), rest = Math.Max(0.0, (u - 0.4) / 0.6), way = R(4) * 6.3;
                double wide = b.Scale * (f.Near + (f.Far - f.Near) * R(5)) * (1.0 - (1.0 - rest) * (1.0 - rest));
                double tx = b.Hero.X + b.Scale * (R(11) - 0.5) * land.X, ty = b.Hero.Y - b.Scale * (f.Land + (R(12) - 0.5) * land.Y);
                x = b.From[i].X + (tx - b.From[i].X) * on + Math.Cos(way) * wide;
                y = b.From[i].Y + (ty - b.From[i].Y) * on - Math.Sin(Math.PI * k0) * b.Scale * f.Lift * (0.3 + R(13)) + Math.Sin(way) * wide;
                alpha = Math.Min(1.0, u * 10.0) * Math.Pow(1.0 - rest, 1.1);
            }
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
            bool painted = f.Painted > 0 && leaves != null;
            (painted ? leaves : into).Add(new AuraDot((float)x, (float)y, (float)w, (float)(h * f.Flat), (float)turn, (float)(alpha * f.Alpha),
                painted ? new AuraColor(255, 255, 255) : f.Colors[i % f.Colors.Length], painted ? i % f.Painted : shape));
        }
    }
}
