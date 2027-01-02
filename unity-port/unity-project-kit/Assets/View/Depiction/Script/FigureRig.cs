// The player's attack, hit and fall (#772): his one standing picture cut into parts that turn on bones, so he swings his
// sword, reels from a blow and goes down on a knee without further pictures. Pure C#: the View asks where each part's points lie and draws
// them, and `dotnet test` holds the same numbers.
//
// Koudai-san asked for both motions in the one stance, the upright sword (2026-12-29); the poses and times are those of the
// sample made for him. Points are px of chr_swordsman_idle_stand.png (1152 x 1536, y down) and every part keeps its place
// there, so a new standing picture needs its parts cut and its joints read again.
//
// Every bone is one affine move of the plane. The sword, the arms and the lantern each ride on one; the body and the head
// share out their points between several, so cloth and legs bend without a seam. The cape, the lantern and the hair trail
// behind on springs.
using System;
using System.Collections.Generic;

namespace Depiction
{
    /// <summary>A part's picture (chr_swordsman_rig_&lt;Name&gt;.png), where it lies in the standing picture, and the cells it bends on.</summary>
    public sealed class RigPart
    {
        public readonly string Name;
        public readonly float X, Y, W, H;
        public readonly int Columns, Rows;

        public RigPart(string name, float x, float y, float w, float h, bool bends)
        {
            Name = name;
            X = x;
            Y = y;
            W = w;
            H = h;
            Columns = bends ? (int)Math.Ceiling(w / FigureRig.Cell) : 1;
            Rows = bends ? (int)Math.Ceiling(h / FigureRig.Cell) : 1;
        }

        public int PointCount => (Columns + 1) * (Rows + 1);
    }

    /// <summary>One moment of the blade's path: its tip, a point down the blade, and how fresh it is (1 = now, 0 = gone).</summary>
    public readonly struct RigTrailPoint
    {
        public readonly SwayPoint Tip, Inner;
        public readonly float Fresh;
        public RigTrailPoint(SwayPoint tip, SwayPoint inner, float fresh) { Tip = tip; Inner = inner; Fresh = fresh; }
    }

    public sealed class FigureRig
    {
        /// <summary>The only figure that is cut into parts.</summary>
        public const string ArtId = "swordsman";
        public const float PictureW = 1152f, PictureH = 1536f;
        public const float Cell = 20f;

        public const int Body = 0, UpperArmL = 1, UpperArmR = 2, Head = 3, HeadHit = 4, ForearmL = 5, ForearmR = 6, Sword = 7, Lantern = 8;

        /// <summary>
        /// Back to front. HeadHit takes Head's place while the blow hurts. The places are those cut_swordsman_rig.py prints.
        /// </summary>
        public static readonly IReadOnlyList<RigPart> Parts = new[]
        {
            new RigPart("body", 270f, 607f, 496f, 840f, true),
            new RigPart("upl", 383f, 651f, 92f, 144f, false),
            new RigPart("upr", 603f, 651f, 80f, 132f, false),
            new RigPart("head", 372f, 398f, 280f, 340f, true),
            new RigPart("headhit", 372f, 398f, 280f, 340f, true),
            new RigPart("forel", 404f, 666f, 128f, 116f, false),
            new RigPart("forer", 537f, 709f, 132f, 72f, false),
            new RigPart("sword", 419f, 99f, 160f, 720f, false),
            new RigPart("lantern", 460f, 804f, 96f, 216f, false),
        };

        /// <summary>The seconds into the attack at which the blade meets the enemy, and from which the figure waits to be sent home.</summary>
        public const float ContactAt = 0.36f, HoldAt = 0.68f, AttackLength = 1.15f, HitLength = 0.92f, DownLength = 2f;
        private const float TrailFrom = 0.285f, TrailUntil = 0.46f, TrailSeconds = 0.075f;
        private const float HurtFrom = 0.04f, HurtUntil = 0.5f;
        /// <summary>A motion that starts over another takes this long to leave the pose it found.</summary>
        private const float BlendSeconds = 0.08f;
        private const float BreathSeconds = 3.2f;
        /// <summary>The springs are stepped this finely; a longer frame than MostSeconds moves them by that much.</summary>
        private const float SpringStep = 1f / 240f, MostSeconds = 0.1f;

        // ---- the joints, on the standing picture ----------------------------------------------------------------

        private static readonly SwayPoint Hip = P(520, 860), Neck = P(528, 590), Grip = P(530, 715), LanternRing = P(503, 822);
        private static readonly Limb ArmL = new Limb(P(438, 668), P(398, 748), P(512, 712), 1.12f, 1f, 1f, 0f);
        private static readonly Limb ArmR = new Limb(P(622, 668), P(660, 752), P(545, 742), 1.12f, 1f, -1f, 0f);
        private static readonly Limb LegL = new Limb(P(492, 960), P(437, 1155), P(384, 1345), 1.004f, 1.004f, -1f, 0.78f);
        private static readonly Limb LegR = new Limb(P(572, 960), P(640, 1150), P(652, 1335), 1.004f, 1.004f, -1f, 0.25f);
        private static readonly SwayPoint[] CapeJoints = { P(410, 790), P(372, 930), P(340, 1050) };
        private static readonly SwayPoint BladeTip = P(426, 98), BladeInner = P(462, 350);
        /// <summary>Where the sword's tip stands on the ground while he leans on it, and the ground cloth comes to lie on.</summary>
        private static readonly SwayPoint CanePoint = P(1010, 1428);
        /// <summary>Cloth starts to fold this far above the ground, and none of the picture's cloth reaches below ClothEnd.</summary>
        private const float FoldHeight = 70f, ClothEnd = 1215f;

        // ---- the poses ------------------------------------------------------------------------------------------

        /// <summary>
        /// A pose as it differs from the picture: the hip's move, the lean of the chest and the head's own (degrees), the grip's
        /// move seen from the chest, the sword's turn, and each foot's move and turn. Kneel (0 to 1) bends the legs sideways only and lets the cloth lie on the ground; Cane
        /// (0 to 1) holds the sword's tip on its spot on the ground, the grip following.
        /// </summary>
        internal struct Pose
        {
            public float X, Y, Lean, Nod, GripX, GripY, Blade, BackX, BackY, BackTurn, FrontX, FrontY, FrontTurn, Kneel, Cane;

            /// <summary>
            /// The whole figure after it is posed: carried over and into the air (px), tumbling about the hip and turned past the
            /// viewer (degrees), stretched upward (a fraction). HandX and HandY take the front hand off the grip, BladeShort is how much
            /// shorter the blade looks as it points past the viewer, Cape swings the cape by itself.
            /// </summary>
            public float Over, Air, Tumble, Yaw, Stretch, HandX, HandY, BladeShort, Cape;

            public static Pose Mix(in Pose a, in Pose b, float t) => new Pose
            {
                X = Lerp(a.X, b.X, t), Y = Lerp(a.Y, b.Y, t), Lean = Lerp(a.Lean, b.Lean, t), Nod = Lerp(a.Nod, b.Nod, t),
                GripX = Lerp(a.GripX, b.GripX, t), GripY = Lerp(a.GripY, b.GripY, t), Blade = Lerp(a.Blade, b.Blade, t),
                BackX = Lerp(a.BackX, b.BackX, t), BackY = Lerp(a.BackY, b.BackY, t), BackTurn = Lerp(a.BackTurn, b.BackTurn, t),
                FrontX = Lerp(a.FrontX, b.FrontX, t), FrontY = Lerp(a.FrontY, b.FrontY, t), FrontTurn = Lerp(a.FrontTurn, b.FrontTurn, t),
                Kneel = Lerp(a.Kneel, b.Kneel, t), Cane = Lerp(a.Cane, b.Cane, t),
                Over = Lerp(a.Over, b.Over, t), Air = Lerp(a.Air, b.Air, t), Tumble = Lerp(a.Tumble, b.Tumble, t), Yaw = Lerp(a.Yaw, b.Yaw, t),
                Stretch = Lerp(a.Stretch, b.Stretch, t), HandX = Lerp(a.HandX, b.HandX, t), HandY = Lerp(a.HandY, b.HandY, t),
                BladeShort = Lerp(a.BladeShort, b.BladeShort, t), Cape = Lerp(a.Cape, b.Cape, t),
            };
        }

        /// <summary>How a pose is reached from the one before. Cut: it stands until the time comes, then jumps.</summary>
        internal enum Way { Linear, In, Out, InOut, SoftIn, SoftOut, Cut }

        /// <summary>A motion that strikes: the blow's time, how long its last pose may be held, and when the blade leaves light.</summary>
        internal sealed class Motion
        {
            public readonly Key[] Keys;
            public readonly float Blow, Held, TrailFrom, TrailUntil, TrailSeconds, Light, LightUntil, GatherUntil, GhostFrom, GhostUntil;
            public readonly int Tint, Ghost;
            public readonly ElementBurst[] Thrown;
            public readonly float[] Cuts;
            public readonly bool Flip;

            public Motion(Key[] keys, float blow, float held, float trailFrom, float trailUntil, float trailSeconds, float light = 0f, float lightUntil = 0f, float gatherUntil = 0f, int tint = -1, ElementBurst[] thrown = null,
                int ghost = -1, float ghostFrom = 0f, float ghostUntil = 0f, float[] cuts = null, bool flip = false)
            {
                Keys = keys;
                Blow = blow;
                Held = held;
                TrailFrom = trailFrom;
                TrailUntil = trailUntil;
                TrailSeconds = trailSeconds;
                Light = light;
                LightUntil = lightUntil;
                GatherUntil = gatherUntil;
                Tint = tint;
                Thrown = thrown ?? Array.Empty<ElementBurst>();
                Ghost = ghost;
                GhostFrom = ghostFrom;
                GhostUntil = ghostUntil;
                Cuts = cuts ?? Array.Empty<float>();
                Flip = flip;
            }
        }

        internal readonly struct Key
        {
            public readonly float At;
            public readonly Way Way;
            public readonly Pose Pose;
            public Key(float at, Way way, Pose pose) { At = at; Way = way; Pose = pose; }
        }

        private static readonly Key[] AttackKeys =
        {
            new Key(0f, Way.Linear, default),
            // wound back over the back foot
            new Key(0.20f, Way.InOut, new Pose { X = -30, Y = 12, Lean = -9, Nod = 6, GripX = -62, GripY = -78, Blade = -38, FrontX = 8, FrontY = -14, FrontTurn = -8 }),
            // the front foot flies, lands with the blow, and stays
            new Key(0.27f, Way.Linear, new Pose { X = -8, Y = 12, Lean = -10, Nod = 7, GripX = -66, GripY = -88, Blade = -44, FrontX = 62, FrontY = -46, FrontTurn = -14 }),
            new Key(0.33f, Way.Linear, new Pose { X = 62, Y = 22, Lean = 8, GripX = 124, GripY = -58, Blade = 42, BackX = 4, BackY = -4, BackTurn = 3, FrontX = 158, FrontY = -16, FrontTurn = -8 }),
            new Key(ContactAt, Way.Linear, new Pose { X = 92, Y = 34, Lean = 15, Nod = -5, GripX = 136, GripY = 10, Blade = 88, BackX = 10, BackY = -10, BackTurn = 6, FrontX = 176 }),
            new Key(0.38f, Way.Linear, new Pose { X = 104, Y = 40, Lean = 19, Nod = -8, GripX = 142, GripY = 44, Blade = 112, BackX = 13, BackY = -13, BackTurn = 8, FrontX = 176 }),
            new Key(0.46f, Way.Out, new Pose { X = 114, Y = 48, Lean = 22, Nod = -10, GripX = 122, GripY = 84, Blade = 130, BackX = 16, BackY = -16, BackTurn = 10, FrontX = 176 }),
            new Key(HoldAt, Way.Linear, new Pose { X = 112, Y = 46, Lean = 20, Nod = -9, GripX = 122, GripY = 80, Blade = 127, BackX = 16, BackY = -16, BackTurn = 10, FrontX = 176 }),
            // pushed off again, back to the upright sword
            new Key(0.80f, Way.SoftIn, new Pose { X = 66, Y = 24, Lean = 12, Nod = -5, GripX = 92, GripY = 44, Blade = 82, BackX = 6, BackY = -6, BackTurn = 4, FrontX = 112, FrontY = -34, FrontTurn = -12 }),
            new Key(0.94f, Way.SoftOut, new Pose { X = 14, Y = 12, Lean = 4, Nod = -1, GripX = 44, GripY = 2, Blade = 26 }),
            new Key(AttackLength, Way.InOut, default),
        };

        private static readonly Motion Cutting = new Motion(AttackKeys, ContactAt, HoldAt, TrailFrom, TrailUntil, TrailSeconds);

        private static readonly Key[] HitKeys =
        {
            new Key(0f, Way.Linear, default),
            // thrown back over the planted front foot
            new Key(0.06f, Way.Out, new Pose { X = -26, Y = 3, Lean = -17, Nod = -10, GripX = -10, GripY = 26, Blade = -34, FrontTurn = -5 }),
            // the back foot steps out and catches him
            new Key(0.15f, Way.Out, new Pose { X = -50, Y = 12, Lean = -26, Nod = -4, GripX = -26, GripY = 46, Blade = -56, BackX = -54, BackY = -30, BackTurn = -8, FrontY = -2, FrontTurn = -12 }),
            new Key(0.24f, Way.InOut, new Pose { X = -64, Y = 26, Lean = -20, Nod = 12, GripX = -20, GripY = 56, Blade = -48, BackX = -96, FrontY = -2, FrontTurn = -10 }),
            new Key(0.38f, Way.InOut, new Pose { X = -50, Y = 38, Lean = 12, Nod = 20, GripX = 18, GripY = 56, Blade = -6, BackX = -96 }),
            new Key(0.54f, Way.InOut, new Pose { X = -44, Y = 32, Lean = 11, Nod = 10, GripX = 14, GripY = 44, Blade = -4, BackX = -96 }),
            // and steps home
            new Key(0.66f, Way.SoftIn, new Pose { X = -18, Y = 16, Lean = 5, Nod = 4, GripX = 7, GripY = 22, Blade = -2, BackX = -52, BackY = -24, BackTurn = -6 }),
            new Key(0.78f, Way.SoftOut, new Pose { X = -4, Y = 8, Lean = 2, Nod = 1, GripX = 3, GripY = 8, Blade = -1 }),
            new Key(HitLength, Way.InOut, default),
        };

        private static readonly Key[] DownKeys =
        {
            new Key(0f, Way.Linear, default),
            // a step back that does not hold
            new Key(0.09f, Way.Out, new Pose { X = -34, Y = 16, Lean = -8, Nod = 8, GripX = 4, GripY = 26, Blade = -6, BackX = -70, BackY = -26, BackTurn = -6 }),
            new Key(0.18f, Way.InOut, new Pose { X = -54, Y = 34, Lean = -10, Nod = 14, GripX = 20, GripY = 46, Blade = 14, BackX = -128, Kneel = 0.1f }),
            new Key(0.34f, Way.InOut, new Pose { X = -46, Y = 74, Lean = 8, Nod = 18, GripX = 66, GripY = 52, Blade = 96, BackX = -128, Kneel = 0.4f }),
            // down on the back knee, the sword's tip in the ground
            new Key(0.56f, Way.SoftIn, new Pose { X = -24, Y = 236, Lean = 16, Nod = 14, GripX = 66, GripY = -42, Blade = 146, BackX = -84, BackY = 50, BackTurn = 72, Kneel = 1, Cane = 1 }),
            new Key(0.64f, Way.Out, new Pose { X = -20, Y = 252, Lean = 22, Nod = 22, GripX = 58, GripY = -40, Blade = 146, BackX = -82, BackY = 52, BackTurn = 76, Kneel = 1, Cane = 1 }),
            new Key(0.82f, Way.InOut, new Pose { X = -20, Y = 244, Lean = 15, Nod = 12, GripX = 58, GripY = -40, Blade = 146, BackX = -82, BackY = 52, BackTurn = 75, Kneel = 1, Cane = 1 }),
            // and the strength leaves him
            new Key(1.40f, Way.InOut, new Pose { X = -18, Y = 254, Lean = 27, Nod = 30, GripX = 58, GripY = -40, Blade = 146, BackX = -82, BackY = 52, BackTurn = 76, Kneel = 1, Cane = 1 }),
            new Key(DownLength, Way.Out, new Pose { X = -18, Y = 255, Lean = 28, Nod = 32, GripX = 58, GripY = -40, Blade = 146, BackX = -82, BackY = 52, BackTurn = 76, Kneel = 1, Cane = 1 }),
        };

        private static Pose At(Key[] keys, float t)
        {
            for (int i = 1; i < keys.Length; i++)
                if (t <= keys[i].At)
                    return Pose.Mix(keys[i - 1].Pose, keys[i].Pose, Eased(keys[i].Way, (t - keys[i - 1].At) / (keys[i].At - keys[i - 1].At)));
            return keys[keys.Length - 1].Pose;
        }

        private static float Eased(Way way, float t)
        {
            switch (way)
            {
                case Way.In: return t * t * t;
                case Way.Out: return 1f - (1f - t) * (1f - t) * (1f - t);
                case Way.Cut: return t < 1f ? 0f : 1f;
                case Way.InOut: return t * t * (3f - 2f * t);
                case Way.SoftIn: return (t * t + t) / 2f;
                case Way.SoftOut: return 1f - ((1f - t) * (1f - t) + 1f - t) / 2f;
                default: return t;
            }
        }

        // ---- the state ------------------------------------------------------------------------------------------

        private Key[] _keys;
        private Motion _motion;
        private float _time, _meets, _rate = 1f, _blend = 1f, _breath, _carried, _downRate = 1f;
        private bool _sentHome, _struck;
        private Pose _pose, _from;
        private readonly Spring[] _cape = { new Spring(17f, 0.32f), new Spring(12f, 0.26f), new Spring(9f, 0.22f) };
        private readonly Spring _lantern = new Spring(11f, 0.13f), _hair = new Spring(22f, 0.3f);
        private float _hipX = float.NaN, _neckX;
        private readonly List<(float At, SwayPoint Tip, SwayPoint Inner)> _path = new List<(float, SwayPoint, SwayPoint)>();
        private readonly List<RigTrailPoint> _trail = new List<RigTrailPoint>();
        private float _now, _stays = TrailSeconds;

        private enum Bone { Torso, Low, ThighL, ShinL, FootL, ThighR, ShinR, FootR, Cape0, Cape1, Cape2, Count }

        private readonly Affine[] _bones = new Affine[(int)Bone.Count];
        private Affine _whole;
        private bool _wholeMoves;
        private Affine _headMove, _swordMove, _lanternMove, _upperL, _upperR, _foreL, _foreR;

        public FigureRig() { Solve(); }

        public static FigureRig Of(string artId) => artId == ArtId ? new FigureRig() : null;

        /// <summary>Whether an attack, a hit or the fall is on. The fall stays on until Rest.</summary>
        public bool Moving => _keys != null;

        /// <summary>Whether the part is drawn now: one of the two heads is not.</summary>
        public bool Shown(int part)
        {
            bool hurt = _keys == DownKeys || _keys == HitKeys && _time >= HurtFrom && _time <= HurtUntil;
            return part == Head ? !hurt : part != HeadHit || hurt;
        }

        /// <summary>The light behind the blade, oldest first; empty but for the cut itself.</summary>
        public IReadOnlyList<RigTrailPoint> Trail => _trail;

        /// <summary>How strong the light round him is in the motion that plays (StrengthLight), 0 when it has none of its own now.</summary>
        public float Light => _motion != null && _time < _motion.LightUntil ? _motion.Light : 0f;

        /// <summary>The colour of the copies of himself he leaves behind now (0xRRGGBB), -1 for none.</summary>
        public int Ghost => _motion != null && _time >= _motion.GhostFrom && _time <= _motion.GhostUntil ? _motion.Ghost : -1;

        /// <summary>The blade draws motes of light in.</summary>
        public bool Gathers => _motion != null && _time < _motion.GatherUntil;

        /// <summary>The colour of the light behind the blade (0xRRGGBB), -1 for the plain one.</summary>
        public int TrailTint { get; private set; } = -1;

        /// <summary>How far the motion it makes has come, in seconds at the motion's own pace; -1 in none.</summary>
        public float Played => _motion != null ? _time : -1f;

        /// <summary>What the motion has thrown up since this was last emptied.</summary>
        public List<ElementBurst> Thrown { get; } = new List<ElementBurst>();

        /// <summary>A wind-up is hurried at most this much to meet the blow's beat; what is left of it is not shown.</summary>
        private const float MostHurry = 2.5f;

        /// <summary>Winds up, strides in and cuts, the blade meeting the enemy `contact` seconds from now, then holds until SendHome.</summary>
        public void Attack(float contact) => Strike(Cutting, contact, Cutting.Blow);

        /// <summary>As Attack, in the motion of this name (TechniqueMotions.NameOf). `cuts`: its several cuts land, and the first of them is the one on the beat.</summary>
        public void Attack(string motion, float contact, bool cuts = false)
        {
            FigureRig.Motion m = TechniqueMotions.Of(motion);
            Strike(m, contact, cuts && m.Cuts.Length > 0 ? m.Cuts[0] : m.Blow);
        }

        /// <summary>The motion of this name at its own pace and home again: a technique that strikes no one.</summary>
        public void Act(string motion)
        {
            Strike(TechniqueMotions.Of(motion), 0f, TechniqueMotions.Of(motion).Blow);
            _rate = 1f;
            _time = 0f;
            _sentHome = true;
        }

        private void Strike(Motion motion, float contact, float meets)
        {
            Start(motion.Keys);
            _motion = motion;
            TrailTint = motion.Tint;
            contact = Math.Max(0.01f, contact);
            if (motion != Cutting) _time = Math.Max(0f, meets - contact * MostHurry);
            _meets = meets;
            _rate = (meets - _time) / contact;
            _struck = false;
            _sentHome = false;
        }

        public void SendHome() => _sentHome = true;

        public void Hit() => Start(HitKeys);

        /// <summary>Goes down on a knee over `length` seconds and stays there until Rest.</summary>
        public void Down(float length)
        {
            Start(DownKeys);
            _downRate = DownLength / Math.Max(0.01f, length);
        }

        /// <summary>The standing pose at once, everything hanging still.</summary>
        public void Rest()
        {
            Thrown.Clear();
            _keys = null;
            _motion = null;
            _pose = _from = default;
            _carried = 0f;
            _blend = 1f;
            foreach (Spring s in _cape) s.Stop();
            _lantern.Stop();
            _hair.Stop();
            _path.Clear();
            _trail.Clear();
            _hipX = float.NaN;
            Solve();
        }

        private void Start(Key[] keys)
        {
            // Seen from where the figure stands now, whatever step in had carried it there.
            _from = _pose;
            _from.X -= _carried;
            _from.BackX -= _carried;
            _from.FrontX -= _carried;
            _carried = 0f;
            _blend = 0f;
            _keys = keys;
            _motion = null;
            _time = 0f;
            _path.Clear();
        }

        /// <summary>
        /// `seconds` on. `breath` is the breath's own clock (seconds), `footX` where the figure stands (picture px): its walk
        /// swings the cape too. `carried` is how much of footX is the battle's own step in towards the enemy: the motions stride by
        /// themselves, so that much is taken off again and a planted foot stays on its spot.
        /// </summary>
        public void Step(float seconds, float breath, float footX, float carried)
        {
            _carried = _motion != null ? carried : 0f;
            if (!(seconds > 0f)) return;
            float dt = Math.Min(seconds, MostSeconds);
            int n = Math.Max(1, (int)Math.Round(dt / SpringStep));
            for (int i = 1; i <= n; i++) StepOnce(dt / n, breath - dt + dt * i / n, footX);
            _trail.Clear();
            _path.RemoveAll(p => _now - p.At >= _stays);
            if (_path.Count < 2) return;
            for (int i = 0; i < _path.Count; i++) _trail.Add(new RigTrailPoint(_path[i].Tip, _path[i].Inner, (float)i / (_path.Count - 1)));
        }

        private void StepOnce(float dt, float breath, float footX)
        {
            _now += dt;
            _breath = breath;
            Advance(dt);
            Solve();

            float hip = _bones[(int)Bone.Low].Of(Hip).X + footX, neck = _bones[(int)Bone.Torso].Of(Neck).X + footX;
            if (float.IsNaN(_hipX)) { _hipX = hip; _neckX = neck; }
            float v = (hip - _hipX) / dt, vn = (neck - _neckX) / dt;
            _hipX = hip;
            _neckX = neck;
            float turn = 2f * (float)Math.PI * breath / BreathSeconds;
            float drag = Clamp(v * 0.0011f + vn * 0.0004f, 0.55f);
            _cape[0].Step(drag * 0.6f + Sin(turn) * 0.008f, dt);
            _cape[1].Step(drag * 0.9f + _cape[0].Angle * 0.5f + Sin(turn - 0.8f) * 0.018f, dt);
            _cape[2].Step(drag * 1.1f + _cape[1].Angle * 0.6f + Sin(turn - 1.6f) * 0.03f, dt);
            _lantern.Step(Clamp(v * 0.0012f, 0.6f) + Sin(turn + 0.6f) * 0.02f, dt);
            _hair.Step(Clamp(vn * 0.0005f, 0.3f), dt);

            if (_motion == null || _time < _motion.TrailFrom || _time > _motion.TrailUntil || _motion.TrailUntil <= 0f) return;
            _stays = _motion.TrailSeconds;
            _path.Add((_now, Moved(Sword, BladeTip), Moved(Sword, BladeInner)));
        }

        private void Advance(float dt)
        {
            if (_keys == null) { _pose = default; return; }
            bool attack = _motion != null;
            float before = _time;
            // Up to the blow the motion is hurried or slowed to meet it on the battle's beat.
            _time += attack && !_struck ? dt * _rate : _keys == DownKeys ? dt * _downRate : dt;
            if (attack && _time >= _meets) _struck = true;
            if (attack && !_sentHome) _time = Math.Min(_time, _motion.Held);
            if (attack)
                foreach (ElementBurst burst in _motion.Thrown)
                    if (burst.At > before && burst.At <= _time) Thrown.Add(burst);
            if (_keys == DownKeys) _time = Math.Min(_time, DownLength);
            else if (_time >= _keys[_keys.Length - 1].At) { _keys = null; _motion = null; _pose = default; _blend = 1f; return; }
            _pose = At(_keys, _time);
            if (_blend >= 1f) return;
            _blend = Math.Min(1f, _blend + dt / BlendSeconds);
            _pose = Pose.Mix(_from, _pose, Eased(Way.InOut, _blend));
        }

        private void Solve()
        {
            Pose q = _pose;
            float rise = (1f - (float)Math.Cos(2.0 * Math.PI * _breath / BreathSeconds)) / 2f, lean = Radians(q.Lean);
            SwayPoint hipMove = P(q.X - _carried, q.Y + rise * 1.5f);
            Affine torso = Affine.Turn(Hip, lean).Moved(hipMove.X, hipMove.Y - rise * 4f);
            Affine low = Affine.Turn(Hip, lean * 0.15f).Moved(hipMove.X, hipMove.Y);
            _headMove = Affine.Carry(Neck, lean * 0.55f + Radians(q.Nod), torso.Of(Neck));
            SwayPoint grip = torso.Of(Grip);
            _swordMove = SwordMove(q, P(grip.X + q.GripX, grip.Y + q.GripY));
            _bones[(int)Bone.Torso] = torso;
            _bones[(int)Bone.Low] = low;
            ArmL.Reach(torso.Of(ArmL.Root), _swordMove.Of(ArmL.End), 1f, out _upperL, out _foreL);
            ArmR.Reach(torso.Of(ArmR.Root), P(_swordMove.Of(ArmR.End).X + q.HandX, _swordMove.Of(ArmR.End).Y + q.HandY), 1f, out _upperR, out _foreR);
            if (q.BladeShort != 0f) _swordMove = Affine.Along(Grip, BladeTip, 1f - q.BladeShort).Then(_swordMove);
            Leg(LegL, low, q.BackX, q.BackY, q.BackTurn, q.Kneel, Bone.ThighL);
            Leg(LegR, low, q.FrontX, q.FrontY, q.FrontTurn, q.Kneel, Bone.ThighR);

            Affine c0 = Affine.Turn(CapeJoints[0], CapeTurn(_cape[0].Angle) + q.Cape * 0.55f);
            Affine c1 = Affine.Turn(CapeJoints[1], (CapeTurn(_cape[1].Angle) + q.Cape * 0.6f) * 0.6f).Then(c0);
            Affine c2 = Affine.Turn(CapeJoints[2], (CapeTurn(_cape[2].Angle) + q.Cape * 0.5f) * 0.6f).Then(c1);
            _bones[(int)Bone.Cape0] = c0.Then(low);
            _bones[(int)Bone.Cape1] = c1.Then(low);
            _bones[(int)Bone.Cape2] = c2.Then(low);
            _lanternMove = Affine.Carry(LanternRing, _lantern.Angle + lean * 0.1f, low.Of(LanternRing));
            _wholeMoves = q.Over != 0f || q.Air != 0f || q.Tumble != 0f || q.Yaw != 0f || q.Stretch != 0f;
            if (_wholeMoves) _whole = WholeMove(q, P(Hip.X + hipMove.X, Hip.Y + hipMove.Y));
        }

        /// <summary>Stretched and turned on the ground, or about the hip in the air, then tumbled about the hip and carried off.</summary>
        private static Affine WholeMove(in Pose q, SwayPoint hip)
        {
            float tall = 1f + q.Stretch, wide = (float)Math.Cos(Radians(q.Yaw)) / (float)Math.Sqrt(tall);
            return Affine.Scale(P(hip.X, q.Air > 1f ? hip.Y : CanePoint.Y), wide, tall).Then(Affine.Turn(hip, Radians(q.Tumble))).Moved(q.Over, -q.Air);
        }

        private static Affine SwordMove(in Pose q, SwayPoint grip)
        {
            float turn = Radians(q.Blade);
            if (!(q.Cane > 0f)) return Affine.Carry(Grip, turn, grip);
            float bx = BladeTip.X - Grip.X, by = BladeTip.Y - Grip.Y, blade = (float)Math.Sqrt(bx * bx + by * by);
            double to = Math.Atan2(CanePoint.Y - grip.Y, CanePoint.X - grip.X), off = to - Math.Atan2(by, bx) - turn;
            off -= 2.0 * Math.PI * Math.Round(off / (2.0 * Math.PI));
            SwayPoint held = P(CanePoint.X - (float)Math.Cos(to) * blade, CanePoint.Y - (float)Math.Sin(to) * blade);
            return Affine.Carry(Grip, turn + (float)off * q.Cane, P(Lerp(grip.X, held.X, q.Cane), Lerp(grip.Y, held.Y, q.Cane)));
        }

        private void Leg(Limb leg, in Affine low, float x, float y, float turn, float kneel, Bone thigh)
        {
            SwayPoint foot = P(leg.End.X + x - _carried, leg.End.Y + y);
            leg.Reach(low.Of(leg.Root), foot, 1f - kneel, out _bones[(int)thigh], out _bones[(int)thigh + 1]);
            _bones[(int)thigh + 2] = Affine.Carry(leg.End, Radians(turn), foot);
        }

        // The cape hangs behind the legs but is painted on one layer with them, so it hardly swings forward over them.
        private static float CapeTurn(float a) => a < 0f ? -0.06f * (float)Math.Tanh(-a / 0.12f) : 0.4f * (float)Math.Tanh(a / 0.4f);

        // ---- where the points lie -------------------------------------------------------------------------------

        /// <summary>Where a point of `part` painted at `at` lies now.</summary>
        public SwayPoint Moved(int part, SwayPoint at) => Whole(Posed(part, at));

        private SwayPoint Whole(SwayPoint at) => _wholeMoves ? _whole.Of(at) : at;

        private SwayPoint Posed(int part, SwayPoint at)
        {
            if (part == Body) return Shared(at, SharesOf(at));
            switch (part)
            {
                case Head: case HeadHit: return HeadPoint(at);
                case UpperArmL: return _upperL.Of(at);
                case UpperArmR: return _upperR.Of(at);
                case ForearmL: return _foreL.Of(at);
                case ForearmR: return _foreR.Of(at);
                case Sword: return _swordMove.Of(at);
                case Lantern: return _lanternMove.Of(at);
                default: throw new ArgumentOutOfRangeException(nameof(part), part, "No such part.");
            }
        }

        /// <summary>
        /// How far each grid point of `part` has moved: x then y per point, row by row from the top left, in fractions of the
        /// part's own size (what Trial.Kit.PictureSway takes).
        /// </summary>
        public void Moves(int part, float[] moves)
        {
            RigPart p = Parts[part];
            if (moves == null || moves.Length != 2 * p.PointCount) throw new ArgumentException("Two values per grid point are needed.", nameof(moves));
            for (int r = 0, i = 0; r <= p.Rows; r++)
                for (int c = 0; c <= p.Columns; c++, i++)
                {
                    SwayPoint at = PointOf(p, c, r), to = Whole(part == Body ? Shared(at, BodyShares[i]) : Posed(part, at));
                    moves[2 * i] = (to.X - at.X) / p.W;
                    moves[2 * i + 1] = (to.Y - at.Y) / p.H;
                }
        }

        private static SwayPoint PointOf(RigPart p, int column, int row) => new SwayPoint(p.X + p.W * column / p.Columns, p.Y + p.H * row / p.Rows);

        private SwayPoint HeadPoint(SwayPoint at)
        {
            // The scarf's lower edge lies on the chest.
            SwayPoint h = _headMove.Of(at), t = _bones[(int)Bone.Torso].Of(at);
            float k = FigureSway.Smooth(560f, 625f, at.Y), x = Lerp(h.X, t.X, k), y = Lerp(h.Y, t.Y, k);
            if (at.X < 475f && at.Y < 560f)
            {
                float w = (475f - at.X) / 50f;
                x -= _hair.Angle * 14f * w;
                y -= Math.Abs(_hair.Angle) * 6f * w;
            }
            return new SwayPoint(x, y);
        }

        private SwayPoint Shared(SwayPoint at, float[] shares)
        {
            float x = 0f, y = 0f;
            for (int b = 0; b < shares.Length; b++)
            {
                if (shares[b] <= 0f) continue;
                SwayPoint to = _bones[b].Of(at);
                x += to.X * shares[b];
                y += to.Y * shares[b];
            }
            float under = y - (CanePoint.Y - FoldHeight);
            if (!(_pose.Kneel > 0f) || at.Y >= ClothEnd || under <= 0f) return new SwayPoint(x, y);
            // Cloth that would reach into the ground lies down on it, the cape trailing out behind.
            float lost = (under - FoldHeight * (1f - (float)Math.Exp(-under / FoldHeight))) * _pose.Kneel;
            return new SwayPoint(at.X < 430f ? x - lost * 0.5f : x, y - lost);
        }

        private static readonly float[][] BodyShares = SharesOfBody();

        private static float[][] SharesOfBody()
        {
            RigPart p = Parts[Body];
            var all = new float[p.PointCount][];
            for (int r = 0, i = 0; r <= p.Rows; r++)
                for (int c = 0; c <= p.Columns; c++, i++) all[i] = SharesOf(PointOf(p, c, r));
            return all;
        }

        /// <summary>How much of a body point each bone carries; the shares add up to 1.</summary>
        public static float[] SharesOf(SwayPoint at)
        {
            float x = at.X, y = at.Y;
            var s = new float[(int)Bone.Count];
            // The cape: whole at its outer edge, nothing where the tunic (and lower down the knee) begins.
            float edge = Lerp(470f, 400f, FigureSway.Smooth(780f, 1060f, y)) - 48f * FigureSway.Smooth(1070f, 1150f, y);
            float cape = y > 770f && y < 1215f ? (1f - FigureSway.Smooth(edge - 55f, edge + 8f, x)) * FigureSway.Smooth(780f, 900f, y) : 0f;
            float a = FigureSway.Smooth(860f, 980f, y), b = FigureSway.Smooth(1000f, 1120f, y);
            s[(int)Bone.Cape0] = cape * (1f - a);
            s[(int)Bone.Cape1] = cape * a * (1f - b);
            s[(int)Bone.Cape2] = cape * a * b;

            float chest = 1f - FigureSway.Smooth(790f, 900f, y), under = (1f - cape) * (1f - chest), legs = FigureSway.Smooth(985f, 1110f, y);
            s[(int)Bone.Torso] = (1f - cape) * chest;
            s[(int)Bone.Low] = under * (1f - legs);
            float front = FigureSway.Smooth(505f, 565f, y > 1100f ? x - 10f : x);
            Share(s, LegL, Bone.ThighL, under * legs * (1f - front), y);
            Share(s, LegR, Bone.ThighR, under * legs * front, y);
            return s;
        }

        private static void Share(float[] s, Limb leg, Bone thigh, float share, float y)
        {
            float shin = FigureSway.Smooth(leg.Bend.Y - 32f, leg.Bend.Y + 32f, y), foot = FigureSway.Smooth(leg.End.Y - 28f, leg.End.Y + 22f, y);
            s[(int)thigh] = share * (1f - shin);
            s[(int)thigh + 1] = share * shin * (1f - foot);
            s[(int)thigh + 2] = share * shin * foot;
        }

        // ---- the mathematics ------------------------------------------------------------------------------------

        private static SwayPoint P(float x, float y) => new SwayPoint(x, y);
        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
        private static float Clamp(float v, float most) => Math.Max(-most, Math.Min(most, v));
        private static float Sin(float a) => (float)Math.Sin(a);
        private static float Radians(float degrees) => degrees * (float)Math.PI / 180f;

        /// <summary>x' = A x + C y + X, y' = B x + D y + Y.</summary>
        private readonly struct Affine
        {
            private readonly float _a, _b, _c, _d, _x, _y;

            private Affine(float a, float b, float c, float d, float x, float y) { _a = a; _b = b; _c = c; _d = d; _x = x; _y = y; }

            public SwayPoint Of(SwayPoint p) => new SwayPoint(_a * p.X + _c * p.Y + _x, _b * p.X + _d * p.Y + _y);

            public static Affine Turn(SwayPoint about, float angle) => Carry(about, angle, about);

            /// <summary>Turned by `angle` about `from`, which lands on `to`.</summary>
            public static Affine Carry(SwayPoint from, float angle, SwayPoint to) => Fixed((float)Math.Cos(angle), Sin(angle), -Sin(angle), (float)Math.Cos(angle), from, to);

            public Affine Moved(float x, float y) => new Affine(_a, _b, _c, _d, _x + x, _y + y);

            /// <summary>`x` times as wide and `y` times as tall about `about`.</summary>
            public static Affine Scale(SwayPoint about, float x, float y) => Fixed(x, 0f, 0f, y, about, about);

            /// <summary>`share` times as long along the line from `from` towards `to`.</summary>
            public static Affine Along(SwayPoint from, SwayPoint to, float share)
            {
                float ux = to.X - from.X, uy = to.Y - from.Y, l = (float)Math.Sqrt(ux * ux + uy * uy), k = share - 1f;
                ux /= l;
                uy /= l;
                return Fixed(1f + k * ux * ux, k * ux * uy, k * ux * uy, 1f + k * uy * uy, from, from);
            }

            /// <summary>This move, then `next`.</summary>
            public Affine Then(in Affine next) => new Affine(
                next._a * _a + next._c * _b, next._b * _a + next._d * _b,
                next._a * _c + next._c * _d, next._b * _c + next._d * _d,
                next._a * _x + next._c * _y + next._x, next._b * _x + next._d * _y + next._y);

            /// <summary>The painted line a → b laid on A → B: turned, and stretched along itself only.</summary>
            public static Affine Bone(SwayPoint a, SwayPoint b, SwayPoint A, SwayPoint B)
            {
                float ux = b.X - a.X, uy = b.Y - a.Y, l = (float)Math.Sqrt(ux * ux + uy * uy);
                float vx = B.X - A.X, vy = B.Y - A.Y, k = (float)Math.Sqrt(vx * vx + vy * vy) / l - 1f;
                ux /= l;
                uy /= l;
                float angle = (float)(Math.Atan2(vy, vx) - Math.Atan2(uy, ux)), c = (float)Math.Cos(angle), s = Sin(angle);
                float xx = 1f + k * ux * ux, xy = k * ux * uy, yy = 1f + k * uy * uy;
                return Fixed(c * xx - s * xy, s * xx + c * xy, c * xy - s * yy, s * xy + c * yy, a, A);
            }

            private static Affine Fixed(float a, float b, float c, float d, SwayPoint from, SwayPoint to) =>
                new Affine(a, b, c, d, to.X - a * from.X - c * from.Y, to.Y - b * from.X - d * from.Y);
        }

        /// <summary>
        /// Two bones and the joint between them. Side says which way the joint points; Away how much of the bend is towards the
        /// viewer, seen as shorter bones and not as a joint that sticks out.
        /// </summary>
        private sealed class Limb
        {
            public readonly SwayPoint Root, Bend, End;
            private readonly float _upper, _lower, _side, _away;

            public Limb(SwayPoint root, SwayPoint bend, SwayPoint end, float upperLonger, float lowerLonger, float side, float away)
            {
                Root = root;
                Bend = bend;
                End = end;
                _upper = Length(root, bend) * upperLonger;
                _lower = Length(bend, end) * lowerLonger;
                _side = side;
                _away = away;
            }

            /// <summary>Both bones with the limb's root at `from` and its end at `to`; out of reach they stretch alike. `away` scales Away.</summary>
            public void Reach(SwayPoint from, SwayPoint to, float away, out Affine upper, out Affine lower)
            {
                float l1 = _upper, l2 = _lower, d = Math.Max(1f, Length(from, to)), most = (l1 + l2) * 0.995f;
                float k = d > most ? d / most : 1f - (1f - d / most) * _away * away;
                l1 *= k;
                l2 *= k;
                float cos = Math.Max(-1f, Math.Min(1f, (l1 * l1 + d * d - l2 * l2) / (2f * l1 * d)));
                double angle = Math.Atan2(to.Y - from.Y, to.X - from.X) + _side * Math.Acos(cos);
                SwayPoint bend = P(from.X + (float)Math.Cos(angle) * l1, from.Y + (float)Math.Sin(angle) * l1);
                upper = Affine.Bone(Root, Bend, from, bend);
                lower = Affine.Bone(Bend, End, bend, to);
            }

            private static float Length(SwayPoint a, SwayPoint b) => (float)Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
        }

        private sealed class Spring
        {
            private readonly float _pull, _damp;
            private float _speed;
            public float Angle { get; private set; }

            public Spring(float pull, float damp) { _pull = pull; _damp = damp; }

            public void Step(float target, float dt)
            {
                _speed += ((target - Angle) * _pull * _pull - 2f * _damp * _pull * _speed) * dt;
                Angle += _speed * dt;
            }

            public void Stop() { Angle = 0f; _speed = 0f; }
        }
    }
}
