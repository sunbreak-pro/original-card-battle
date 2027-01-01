// 灰弩の竜兵's puppet: the body's parts turn about their joints, and the hands follow the crossbow, whose place and angle the tracks
// give; the arms and the far leg are worked out from where the hands and the foot are. Points are px of the painted figure
// (1024 x 1536, facing left), those of the crossbow px of its own painting.
// Written over from the approved sample (enemies/crossbow_hunter/crossbow.js), name for name, so the two can be compared.
using System;
using System.Collections.Generic;

namespace Depiction
{
    public sealed class CrossbowFigure : FoePuppet
    {
        // The whole picture reaches further out than the painting: the kicking foot and the crossbow's tip leave it.
        private const float Margin = 420f, Side = 1560f;
        /// <summary>Figure px per px of the crossbow's painting.</summary>
        private const float BowSize = 0.46f;
        /// <summary>When the bolt leaves (EnemyActs' attack lands it at ActPlayer.ContactMs).</summary>
        public const float ShotMs = 330f;
        /// <summary>The string is drawn up from HookMs to DrawnMs, the next bolt is out of the quiver from TakenMs and lies on the stock from LaidMs.</summary>
        public const float HookMs = 500f, DrawnMs = 840f, TakenMs = 1230f, LaidMs = 1580f;

        // px py body's place, tw its lean, hd head; gx gy the crossbow's grip (goes with the body), ga its angle; u / fu the near / far
        // hand's place along it; n 1 = the near hand is off it, at nx ny turned by na; fx fy fr the far foot; tail; kneel 1 = the near
        // leg kneels, kb its shin laid back; drop 1 = the crossbow has left the hands, at wx wy turned by wa; fn the far hand hangs;
        // calm -1 = no breath.
        private static readonly string[] Names =
        {
            "px", "py", "tw", "hd", "gx", "gy", "ga", "u", "fu", "n", "nx", "ny", "na", "fx", "fy", "fr", "tail", "kneel", "kb", "drop", "fn", "wx", "wy", "wa", "calm",
        };
        private const int Px = 0, Py = 1, Tw = 2, Hd = 3, Gx = 4, Gy = 5, Ga = 6, U = 7, Fu = 8, N = 9, Nx = 10, Ny = 11, Na = 12, Fx = 13, Fy = 14, Fr = 15, Tail = 16,
            Kneel = 17, Kb = 18, Drop = 19, Fn = 20, Wx = 21, Wy = 22, Wa = 23, Calm = 24;
        private static readonly float[] Rest = { 0f, 0f, 0f, 0f, 418f, 560f, -12f, 930f, 590f, 0f, 400f, 560f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 1f };

        // The cord's picture is as thick as its line with a soft edge beside it.
        private const float CordLength = 100f, CordThick = 12f;

        // The mirrored half of the bow is a darker picture of its own, not a turned one: the light falls from above.
        private enum P
        {
            Tail, FarFoot, FarShin, FarThigh, FarUpper, FarFore, KneelFoot, KneelShin, NearShin, NearThigh, Torso, Head, Limb, LimbLow, CordLow, Stock, Cord, Bolt,
            FarHand, NearUpper, HeldBolt, Cape, NearFore, NearHand,
        }

        private static readonly PuppetPart[] All =
        {
            Body("tail", 594f, 794f, 811f, 1335f), Body("ffoot", 290f, 1279f, 499f, 1402f), Body("fshin", 367f, 994f, 532f, 1354f), Body("fthigh", 392f, 774f, 527f, 1091f),
            Body("fup", 587f, 414f, 707f, 637f), Body("ffore", 434f, 533f, 668f, 640f), Body("kfoot", 290f, 1279f, 499f, 1402f), Body("kshin", 367f, 994f, 532f, 1354f),
            Body("nshin", 610f, 1115f, 776f, 1498f), Body("nthigh", 555f, 774f, 715f, 1206f), Body("body", 354f, 230f, 834f, 1016f), Body("head", 430f, 114f, 689f, 411f),
            Body("limb", 286f, 58f, 493f, 351f), Body("limb_low", 286f, 58f, 493f, 351f), Body("cord", 0f, 0f, CordLength, CordThick), Body("stock", 137f, 328f, 1335f, 493f),
            Body("cord", 0f, 0f, CordLength, CordThick), Body("bolt", 147f, 326f, 796f, 359f), Body("fhand", 317f, 500f, 468f, 620f), Body("rup", 587f, 414f, 707f, 637f),
            Body("bolt", 147f, 326f, 796f, 359f), Body("cape", 561f, 365f, 744f, 539f), Body("rfore", 434f, 533f, 668f, 640f), Body("rhand", 317f, 500f, 468f, 620f),
        };

        private static PuppetPart Body(string name, float x0, float y0, float x1, float y1) => new PuppetPart(name, x0 + Margin, y0, x1 - x0, y1 - y0);

        private static readonly SwayPoint Hip = At(545f, 800f), NearShoulder = At(650f, 478f), FarShoulder = At(446f, 476f), Elbow = At(632f, 592f), Wrist = At(452f, 574f),
            Grip = At(402f, 556f), FarHip = At(452f, 800f), FarKnee = At(455f, 1046f), FarAnkle = At(462f, 1322f), NearHip = At(625f, 800f), NearKnee = At(655f, 1105f),
            NearAnkle = At(715f, 1380f), TailRoot = At(700f, 830f), Neck = At(590f, 380f), BowGrip = At(930f, 385f), LimbRoot = At(318f, 372f), LimbTip = At(474f, 128f), Quiver = At(330f, 735f);

        public override IReadOnlyList<string> Channels => Names;
        public override IReadOnlyList<PuppetPart> Parts => All;
        public override float ArtWidth => Side;
        public override float ArtHeight => Side;

        private static SwayPoint At(float x, float y) => new SwayPoint(x, y);
        private static SwayPoint Add(SwayPoint a, SwayPoint b) => new SwayPoint(a.X + b.X, a.Y + b.Y);
        private static SwayPoint Less(SwayPoint a, SwayPoint b) => new SwayPoint(a.X - b.X, a.Y - b.Y);
        private static SwayPoint Mix(SwayPoint a, SwayPoint b, float t) => new SwayPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        private static float Length(SwayPoint v) => (float)Math.Sqrt(v.X * v.X + v.Y * v.Y);
        private static float Angle(SwayPoint v) => (float)(Math.Atan2(v.Y, v.X) * 180.0 / Math.PI);
        private static float Sin(double a) => (float)Math.Sin(a);

        private static SwayPoint Turned(SwayPoint p, float degrees)
        {
            double a = degrees * Math.PI / 180.0;
            float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
            return new SwayPoint(cos * p.X - sin * p.Y, sin * p.X + cos * p.Y);
        }

        /// <summary>A limb of two bones, painted from `a` over `b` to `c`, that reaches from `from` towards `to`; `side` is the way its joint points.</summary>
        private static (SwayPoint Joint, SwayPoint End, float Upper, float Lower) Reach(SwayPoint a, SwayPoint b, SwayPoint c, SwayPoint from, SwayPoint to, float side)
        {
            float upper = Length(Less(b, a)), lower = Length(Less(c, b));
            SwayPoint way = Less(to, from);
            float far = Math.Max(Math.Abs(upper - lower) + 2f, Math.Min(Length(way), (upper + lower) * 0.999f)), aim = Angle(way);
            double bent = Math.Acos(Math.Max(-1f, Math.Min(1f, (upper * upper + far * far - lower * lower) / (2f * upper * far)))) * 180.0 / Math.PI;
            float first = aim + side * (float)bent;
            SwayPoint joint = Add(from, Turned(At(upper, 0f), first)), end = Add(from, Turned(At(far, 0f), aim));
            return (joint, end, first - Angle(Less(b, a)), Angle(Less(end, joint)) - Angle(Less(c, b)));
        }

        /// <summary>Lays a part so that the painted point `from` comes to `to`, turned.</summary>
        private void Bone(P part, SwayPoint from, float degrees, SwayPoint to) =>
            Set((int)part, PuppetTurn.About(At(from.X + Margin, from.Y), degrees, At(to.X + Margin, to.Y)));

        /// <summary>Lays a part painted with the crossbow: `inBow` moves it on the painting, `bow` carries the painting to the figure.</summary>
        private void OnBow(P part, PuppetTurn bow, PuppetTurn inBow) => Set((int)part, bow.After(inBow.After(Unmargined)));

        private static readonly PuppetTurn Unmargined = PuppetTurn.About(At(Margin, 0f), 0f, At(0f, 0f)), Still = PuppetTurn.About(At(0f, 0f), 0f, At(0f, 0f));

        private void Line(P part, PuppetTurn bow, SwayPoint a, SwayPoint b)
        {
            SwayPoint way = Less(b, a);
            OnBow(part, bow, PuppetTurn.About(At(0f, CordThick / 2f), Angle(way), a, Length(way) / CordLength));
        }

        protected override void Place(ActPlayer acts, float[] v, int first, float seconds)
        {
            float Of(int channel) => Rest[channel] + v[first + channel];
            bool falling = acts.Kind == ActKind.Fall, loading = acts.Kind == ActKind.Load, shooting = acts.Kind == ActKind.Attack && !acts.GoingHome;
            float ms = acts.Ms, calm = Math.Max(0f, Of(Calm));

            // It breathes, and every 7.4 s lifts the crossbow a little to check its aim.
            float turn = seconds % 7.4f / 7.4f, look = turn > 0.62f && turn < 0.8f ? Sin((turn - 0.62) / 0.18 * Math.PI) : 0f, breath = Sin(seconds * 1.75);
            SwayPoint shift = At(Of(Px), Of(Py) + calm * (3f + 3f * breath));
            float lean = Of(Tw) + calm * (0.5f * breath - 1.6f * look), head = Of(Hd) + calm * (0.9f * Sin(seconds * 0.83 + 0.6) - 2.5f * look);
            float aim = Of(Ga) + calm * (0.9f * Sin(seconds * 1.75 - 0.7) + 9f * look);
            var held = At(Of(Gx) + calm * 8f * look, Of(Gy) + calm * (2.5f * Sin(seconds * 1.75 - 0.5) - 34f * look));
            float tail = Of(Tail) + (1.2f + 1.4f * calm) * Sin(seconds * 1.1);

            SwayPoint hip = Add(Hip, shift);
            SwayPoint OnBody(SwayPoint p) => Add(hip, Turned(Less(p, Hip), lean));

            Bone(P.Tail, TailRoot, tail + lean * 0.5f, OnBody(TailRoot));
            var leg = Reach(FarHip, FarKnee, FarAnkle, Add(FarHip, shift), At(FarAnkle.X + Of(Fx), FarAnkle.Y + Of(Fy)), 1f);
            Bone(P.FarFoot, FarAnkle, Of(Fr), leg.End);
            Bone(P.FarShin, FarKnee, leg.Lower, leg.Joint);
            Bone(P.FarThigh, FarHip, leg.Upper, Add(FarHip, shift));

            bool dropped = Of(Drop) > 0.5f;
            SwayPoint grip = dropped ? At(Of(Wx), Of(Wy)) : OnBody(held);
            if (dropped) aim = Of(Wa);
            SwayPoint Along(float u, float y) => Add(grip, Turned(At((u - BowGrip.X) * BowSize, (y - BowGrip.Y) * BowSize), aim));

            float hang = Of(Fn), farTurn = hang > 0f ? -70f * hang : aim * 0.7f - 8f;
            SwayPoint farHand = Along(Of(Fu), 408f);
            if (hang > 0f) farHand = Mix(farHand, OnBody(Quiver), Math.Max(0f, Math.Min(1f, (ms - 1260f) / 260f)));
            SwayPoint farShoulder = OnBody(FarShoulder);
            var far = Reach(NearShoulder, Elbow, Wrist, farShoulder, Add(farHand, Turned(Less(Wrist, Grip), farTurn)), -1f);
            Bone(P.FarUpper, NearShoulder, far.Upper, farShoulder);
            Bone(P.FarFore, Elbow, far.Lower, far.Joint);

            PlaceNearLeg(shift, Of(Kneel) > 0.5f, Of(Kb), Of(Py) + calm * (3f + 3f * breath));
            Bone(P.Torso, Hip, lean, hip);
            Bone(P.Head, Neck, lean + head, OnBody(Neck));

            PlaceBow(acts, PuppetTurn.About(BowGrip, aim, At(grip.X + Margin, grip.Y), BowSize, BowSize), ms, shooting, loading);
            Bone(P.FarHand, Grip, farTurn, hang > 0f ? Add(far.End, Turned(Less(Grip, Wrist), farTurn)) : Along(Of(Fu), 404f));

            float off = Of(N), nearTurn = (aim - 6f) * (1f - off) + Of(Na) * off;
            SwayPoint hand = Mix(Along(Of(U), Of(U) < 900f ? 350f : 392f), OnBody(At(Of(Nx), Of(Ny))), off), shoulder = OnBody(NearShoulder);
            var near = Reach(NearShoulder, Elbow, Wrist, shoulder, Add(hand, Turned(Less(Wrist, Grip), nearTurn)), -1f);
            SwayPoint palm = Add(near.End, Turned(Less(Grip, Wrist), nearTurn));
            Bone(P.NearUpper, NearShoulder, near.Upper, shoulder);
            if (loading && ms >= TakenMs && ms < LaidMs)
                Set((int)P.HeldBolt, PuppetTurn.About(At(600f + Margin, 345f), 74f + (aim - 74f) * Math.Min(1f, (ms - TakenMs) / 250f), At(palm.X + Margin, palm.Y), BowSize, BowSize));
            Bone(P.Cape, Hip, lean, hip);
            Bone(P.NearFore, Elbow, near.Lower, near.Joint);
            Bone(P.NearHand, Grip, nearTurn, palm);
        }

        /// <summary>The near leg keeps its painted bend while it stands and bends as the body sinks; to kneel, a shin drawn from the side takes its place.</summary>
        private void PlaceNearLeg(SwayPoint shift, bool kneels, float laid, float sunk)
        {
            if (kneels)
            {
                SwayPoint hip = Add(NearHip, shift), knee = At(hip.X + 30f - 24f * laid, Math.Min(hip.Y + 300f, 1405f));
                float shin = (float)(-Math.Acos(Math.Max(0.1f, Math.Min(1f, (1372f - knee.Y) / 276f))) * 180.0 / Math.PI);
                Bone(P.KneelFoot, FarAnkle, -Math.Max(0f, -shin - 25f) * 2.4f, Add(knee, Turned(At(7f, 276f), shin)));
                Bone(P.KneelShin, FarKnee, shin, knee);
                Bone(P.NearThigh, NearKnee, Angle(Less(knee, hip)) - Angle(Less(NearKnee, NearHip)), knee);
                return;
            }
            SwayPoint from = At(NearHip.X + shift.X, NearHip.Y + shift.Y * 0.3f);
            var leg = Reach(NearHip, NearKnee, NearAnkle, from, NearAnkle, 1f);
            float share = Math.Min(1f, sunk / 50f), whole = Angle(Less(from, NearAnkle)) - Angle(Less(NearHip, NearAnkle));
            SwayPoint joint = Mix(Add(NearAnkle, Turned(Less(NearKnee, NearAnkle), whole)), leg.Joint, share);
            Bone(P.NearShin, NearKnee, whole + leg.Lower * share, joint);
            Bone(P.NearThigh, NearKnee, whole + leg.Upper * share, joint);
        }

        private void PlaceBow(ActPlayer acts, PuppetTurn bow, float ms, bool shooting, bool loading)
        {
            float drawn = acts.Empty ? 0f : 1f;
            bool laid = !acts.Empty;
            if (shooting)
            {
                drawn = Math.Max(0f, Math.Min(1f, (ShotMs - ms) / 10f));
                laid = ms < ShotMs;
            }
            else if (loading)
            {
                float up = Math.Max(0f, Math.Min(1f, (ms - HookMs) / (DrawnMs - HookMs)));
                drawn = up * up;
                laid = ms >= LaidMs;
            }
            float ring = shooting && ms > ShotMs ? 26f * (float)Math.Exp(-(ms - ShotMs) / 90f) * Sin((ms - ShotMs) * 0.09) : 0f;
            // Let go, the bow's arms spring forward.
            float spring = (1f - drawn) * -13f;
            SwayPoint tip = Add(LimbRoot, Turned(Less(LimbTip, LimbRoot), spring)), low = At(tip.X, 2f * LimbRoot.Y - tip.Y);
            var nut = At(tip.X + (792f - tip.X) * drawn + ring, 347f);
            PuppetTurn limb = PuppetTurn.About(LimbRoot, spring, LimbRoot);
            OnBow(P.Limb, bow, limb);
            OnBow(P.LimbLow, bow, PuppetTurn.About(LimbRoot, 0f, LimbRoot, 1f, -1f).After(limb));
            Line(P.CordLow, bow, low, nut);
            OnBow(P.Stock, bow, Still);
            Line(P.Cord, bow, tip, nut);
            if (laid) OnBow(P.Bolt, bow, Still);
        }
    }
}
