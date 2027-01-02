// Which motion the hero makes for a technique or a chain of the command battle, and its keys. The table is the prototype's
// (TechniqueMotions.Table.cs); FigureRig plays it.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Depiction
{
    public static partial class TechniqueMotions
    {
        private readonly struct Row
        {
            public readonly float Wound, Blow, Held, Home, TrailFrom, TrailUntil, TrailSeconds, Light, LightUntil, GatherUntil, GhostFrom, GhostUntil;
            public readonly string Keys, Thrown, Cuts;
            public readonly bool Flip;
            public readonly int Tint, Ghost;

            public Row(float wound, float blow, float held, float home, float trailFrom, float trailUntil, float trailSeconds, float light, float lightUntil, float gatherUntil, string keys, int tint, string thrown, int ghost, float ghostFrom, float ghostUntil, string cuts, bool flip)
            {
                Wound = wound;
                Blow = blow;
                Held = held;
                Home = home;
                TrailFrom = trailFrom;
                TrailUntil = trailUntil;
                TrailSeconds = trailSeconds;
                Light = light;
                LightUntil = lightUntil;
                GatherUntil = gatherUntil;
                Keys = keys;
                Tint = tint;
                Thrown = thrown;
                Ghost = ghost;
                GhostFrom = ghostFrom;
                GhostUntil = ghostUntil;
                Cuts = cuts;
                Flip = flip;
            }
        }

        private static readonly Dictionary<string, FigureRig.Motion> Read = new Dictionary<string, FigureRig.Motion>(StringComparer.Ordinal);

        public static IEnumerable<string> Ids => Rows.Keys;

        /// <summary>The motion of a technique (kesa), of a chain or the technique learned from it (c_split), or of a motion's own name; null for none.</summary>
        public static string NameOf(string id, bool stepsBack = false)
        {
            if (id == null) return null;
            if (id == "ford" && stepsBack) return "ford_b";
            if (stepsBack && Rows.ContainsKey(id + "_x")) return id + "_x"; // driven back by an enemy that cannot be pushed
            if (Finish.TryGetValue(id, out string finish)) return finish;
            return Rows.ContainsKey(id) ? id : null;
        }

        /// <summary>The technique or the chain an event of the command battle is, or null for any other event.</summary>
        public static string IdOf(DepictionEvent ev) =>
            ev.Kind == DepictionEventKind.Chain ? ev.ChainId : ev.Technique ? ev.CardId : null;

        /// <summary>When the motion of this name lands, in seconds at its own pace.</summary>
        public static float BlowAt(string name) => Of(name).Blow;

        /// <summary>When each cut of this motion lands, in seconds at its own pace; empty for a motion that cuts once.</summary>
        public static IReadOnlyList<float> CutsOf(string name) => name != null && Rows.ContainsKey(name) ? Of(name).Cuts : Array.Empty<float>();

        /// <summary>Whether the `cut`-th cut of this motion goes upward: every other one turns the blade over.</summary>
        public static bool Upward(string name, int cut) => (name != null && Rows.ContainsKey(name) && Of(name).Flip) != (cut % 2 == 1);

        /// <summary>The blades leave his hand and fly to the enemy (the prototype's game.js, far).</summary>
        public static bool Throws(string id) => id == "throw" || id == "skip" || id == "rain" || id == "c_retreat";

        /// <summary>
        /// The motion of an event of the command battle (null for any other), and whether it plays at once because no blow of the
        /// player's follows. `cellBefore` is the player's cell as the event begins.
        /// </summary>
        public static (string Motion, bool Now) For(DepictionEvent ev, int cellBefore)
        {
            string id = IdOf(ev);
            bool back = false, strikes = false;
            foreach (Cue cue in ev.Cues)
            {
                if (cue.Kind == CueKind.RangeSwitch && cue.Target == UnitSide.Player && !cue.Pushed) back |= cue.PlayerCellAfter > 0 && cue.PlayerCellAfter < cellBefore;
                if (cue.Kind == CueKind.Slash) strikes |= EffectPlan.AttackerOf(cue) == UnitSide.Player;
            }
            string motion = NameOf(id, back);
            return (motion, motion != null && !strikes);
        }

        /// <summary>What a motion throws up, in the order of its time.</summary>
        public static IReadOnlyList<ElementBurst> ThrownBy(string name) => Of(name).Thrown;

        internal static FigureRig.Motion Of(string name)
        {
            if (Read.TryGetValue(name, out FigureRig.Motion known)) return known;
            Row row = Rows[name];
            string[] parts = row.Keys.Split(';');
            var keys = new FigureRig.Key[parts.Length];
            for (int i = 0; i < parts.Length; i++) keys[i] = KeyOf(parts[i].Trim().Split(' '));
            var thrown = new List<ElementBurst>(ElementDust.Read(row.Thrown));
            if (PushedBack.Is(name)) thrown.AddRange(PushedBack.Thrown(name));
            thrown.Sort((a, b) => a.At.CompareTo(b.At));
            return Read[name] = new FigureRig.Motion(keys, row.Blow, row.Held, row.TrailFrom, row.TrailUntil, row.TrailSeconds, row.Light, row.LightUntil, row.GatherUntil, row.Tint, thrown.ToArray(), row.Ghost, row.GhostFrom, row.GhostUntil,
                row.Cuts.Length == 0 ? null : Array.ConvertAll(row.Cuts.Split(' '), Number), row.Flip);
        }

        private static FigureRig.Key KeyOf(string[] words)
        {
            var pose = new FigureRig.Pose();
            for (int i = 2; i < words.Length; i++)
            {
                int at = words[i].IndexOf('=');
                string name = words[i].Substring(0, at);
                string[] values = words[i].Substring(at + 1).Split(',');
                float v = Number(values[0]);
                switch (name)
                {
                    case "x": pose.X = v; break;
                    case "y": pose.Y = v; break;
                    case "lean": pose.Lean = v; break;
                    case "head": pose.Nod = v; break;
                    case "gx": pose.GripX = v; break;
                    case "gy": pose.GripY = v; break;
                    case "sw": pose.Blade = v; break;
                    case "fl": pose.BackX = v; pose.BackY = Number(values[1]); pose.BackTurn = Number(values[2]); break;
                    case "fr": pose.FrontX = v; pose.FrontY = Number(values[1]); pose.FrontTurn = Number(values[2]); break;
                    case "tx": pose.Over = v; break;
                    case "air": pose.Air = v; break;
                    case "rot": pose.Tumble = v; break;
                    case "cape": pose.Cape = v; break;
                    case "sq": pose.Stretch = v; break;
                    case "rx": pose.HandX = v; break;
                    case "ry": pose.HandY = v; break;
                    case "sl": pose.BladeShort = 1f - v; break;
                    case "yaw": pose.Yaw = v; break;
                    default: throw new FormatException("No such part of a pose: " + name);
                }
            }
            return new FigureRig.Key(Number(words[0]), WayOf(words[1]), pose);
        }

        private static FigureRig.Way WayOf(string word)
        {
            switch (word)
            {
                case "lin": return FigureRig.Way.Linear;
                case "in": return FigureRig.Way.In;
                case "out": return FigureRig.Way.Out;
                case "io": return FigureRig.Way.InOut;
                case "in2": return FigureRig.Way.SoftIn;
                case "out2": return FigureRig.Way.SoftOut;
                case "cut": return FigureRig.Way.Cut;
                default: throw new FormatException("No such way: " + word);
            }
        }

        private static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);
    }
}
