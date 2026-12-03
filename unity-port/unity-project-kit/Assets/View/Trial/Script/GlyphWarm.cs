// Ahead-of-use glyphs for the trial's dynamic TMP faces (#795): which characters go into which face, and how many a frame.
// The engine half is Trial.Kit.TrialFonts (Warm / Has); Trial.Boot.TrialBoot hands the queue one batch a frame.
//
// A screen is built in one frame, and every character a face has not drawn yet is drawn and uploaded on the spot
// (TMP.TryAddCharacter: one atlas upload per glyph). On 2026-11-29 that was 169-374 ms of the first frame of the owned
// cards, the journal, its terms page and the map (plan 2026-11-02-trial-frame-smoothness, "実測"). The router swaps a
// screen within one frame (Main.Show), so the glyphs are drawn a few a frame while the screen before it stands still.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;

namespace Trial.Script
{
    public static class GlyphJobs
    {
        public const string Title = "title";
        public const string Signs = "signs";
        public const string Words = "words";
        public const string Cards = "cards";
        public const string Enemies = "enemies";
        public const string Items = "items";
        public const string Dungeon = "dungeon";
        public const string Lineage = "lineage";
        public const string Explore = "explore";
        public const string Journal = "journal";
    }

    /// <summary>One face's share of a frame's batch: the characters to draw into the face named by the tag.</summary>
    public readonly struct WarmPart
    {
        public WarmPart(string face, string chars)
        {
            Face = face;
            Chars = chars;
        }

        /// <summary>The face's tag, as TrialFonts names it: "Body-400", "Display-700", "Mono-600".</summary>
        public string Face { get; }

        public string Chars { get; }

        public override string ToString() => Face + ":" + Chars;
    }

    public static class GlyphWarm
    {
        /// <summary>
        /// New (face, character) pairs drawn in one frame. B = floor((T − F − K·U) / r) with
        /// T = 33.3 ms, the frame the plan counts as a hitch;
        /// F = 14.5 ms, the p95 of the heaviest screen standing still (the map, layer 2, measured 2026-11-29);
        /// K·U = 2 ms, two atlas uploads (a batch mostly touches one or two faces, see <see cref="GlyphWarmQueue.Next"/>;
        /// one 2048² Alpha8 upload taken as 1 ms, not measured);
        /// r = 2 ms, one SDF glyph drawn without its own upload: under the plan's estimate of 1-3 ms for a first-use
        /// glyph, which includes the upload. floor((33.3 − 14.5 − 2) / 2) = 8. Tune it here once
        /// TMP.TryAddCharacters is read per frame: r = (that time − K·U) / B.
        /// </summary>
        public const int PairsPerFrame = 8;

        /// <summary>
        /// Pairs looked at in one frame, warmed or skipped: a job re-put after the life moves on is mostly drawn already,
        /// and checking it costs a dictionary lookup a pair.
        /// </summary>
        public const int ScanPerFrame = 4096;

        /// <summary>
        /// Every face, the most used first (the trial's CSS on 2026-12-03: body 400 in 122 rules, display 700 and body
        /// 700 in 58 each, display 800 in 22, mono 700 / 600 / 400 in 29 / 21 / 8, display 400 in 6).
        /// </summary>
        public static readonly IReadOnlyList<string> Faces = new ReadOnlyCollection<string>(new[]
        {
            "Body-400", "Display-700", "Body-700", "Display-800", "Mono-700", "Mono-600", "Mono-400", "Display-400",
        });

        /// <summary>
        /// The faces a card's words are set in: the description in body 400, the name in display 700 (Ocb.Card), the
        /// owned cards' headings in body 700. Its numbers are mono, which the signs job covers.
        /// </summary>
        public static readonly IReadOnlyList<string> CardFaces = new ReadOnlyCollection<string>(new[] { "Body-400", "Display-700", "Body-700" });

        /// <summary>
        /// The faces drawn in turn across every job: the three most text is set in (238 of the 324 rules), then the
        /// headings' and the numbers' faces, then display 400 (the ending's sentence, the reader's flavour, the memo).
        /// A face named in no tier goes last.
        /// </summary>
        public static readonly IReadOnlyList<IReadOnlyList<string>> Tiers = new ReadOnlyCollection<IReadOnlyList<string>>(new IReadOnlyList<string>[]
        {
            new ReadOnlyCollection<string>(new[] { "Body-400", "Display-700", "Body-700" }),
            new ReadOnlyCollection<string>(new[] { "Display-800", "Mono-700", "Mono-600", "Mono-400" }),
            new ReadOnlyCollection<string>(new[] { "Display-400" }),
        });

        /// <summary>The tier a face is drawn in (<see cref="Tiers"/>); a face in none is drawn after them all.</summary>
        public static int TierOf(string face)
        {
            for (int i = 0; i < Tiers.Count; i++)
                if (Tiers[i].Contains(face)) return i;
            return Tiers.Count;
        }

        /// <summary>
        /// The characters no table spells out because they are printed from numbers and joins: printable ASCII and the
        /// marks the scene texts put around them.
        /// </summary>
        public static readonly string Signs = Ascii() + "　、。・…「」『』（）［］【】：；！？＋－−×÷／％～〜→←↑↓∞";

        private static string Ascii()
        {
            var sb = new StringBuilder();
            for (char c = ' '; c <= '~'; c++) sb.Append(c);
            return sb.ToString();
        }

        /// <summary>
        /// Whether a face may hold the character: the mono faces (IBM Plex Mono) have no CJK, kana or full-width forms, so
        /// TMP sets those in the body face behind them (TrialFonts' fallbacks), which is warmed on its own.
        /// </summary>
        public static bool Carries(string face, int codePoint) =>
            face == null || !face.StartsWith("Mono-", StringComparison.Ordinal) || codePoint < 0x2E80;

        /// <summary>
        /// The distinct characters of the texts, in the order they first appear. Controls, the byte order mark and
        /// surrogates are left out: TMP_FontAsset.TryAddCharacters reads UTF-16 units, so a character outside the BMP
        /// cannot be drawn ahead.
        /// </summary>
        public static int[] CodePoints(IEnumerable<string> texts)
        {
            var seen = new HashSet<int>();
            var points = new List<int>();
            if (texts == null) return points.ToArray();
            foreach (string text in texts)
            {
                if (string.IsNullOrEmpty(text)) continue;
                foreach (char c in text)
                {
                    if (c < 0x20 || (c >= 0x7F && c <= 0x9F) || char.IsSurrogate(c) || c == 0xFEFF) continue;
                    if (seen.Add(c)) points.Add(c);
                }
            }
            return points.ToArray();
        }

        public static int FramesFor(int pairs, int perFrame = PairsPerFrame) =>
            pairs <= 0 ? 0 : (pairs + Math.Max(1, perFrame) - 1) / Math.Max(1, perFrame);

        /// <summary>
        /// The jobs in the order they are warmed while a screen stands (the router's screen name: title / hall /
        /// departure / explore / battle / ending): what the screens it leads to show comes first. Jobs left out keep
        /// their place after these.
        /// </summary>
        public static IReadOnlyList<string> OrderFor(string screen)
        {
            switch (screen)
            {
                case "hall":
                    // the base (or 継承の間) → 支度の卓 → the map
                    return new[] { GlyphJobs.Lineage, GlyphJobs.Signs, GlyphJobs.Words, GlyphJobs.Cards, GlyphJobs.Items, GlyphJobs.Dungeon, GlyphJobs.Enemies };
                case "departure":
                    return new[] { GlyphJobs.Cards, GlyphJobs.Items, GlyphJobs.Signs, GlyphJobs.Words, GlyphJobs.Dungeon, GlyphJobs.Enemies, GlyphJobs.Lineage };
                case "explore":
                    // the journal and the owned cards open over the map; a fight, the ending or the next layer follow it
                    return new[] { GlyphJobs.Explore, GlyphJobs.Journal, GlyphJobs.Signs, GlyphJobs.Words, GlyphJobs.Cards, GlyphJobs.Enemies, GlyphJobs.Items, GlyphJobs.Dungeon, GlyphJobs.Lineage };
                case "battle":
                    return new[] { GlyphJobs.Journal, GlyphJobs.Enemies, GlyphJobs.Signs, GlyphJobs.Words, GlyphJobs.Cards, GlyphJobs.Explore, GlyphJobs.Items, GlyphJobs.Dungeon, GlyphJobs.Lineage };
                case "ending":
                    return new[] { GlyphJobs.Lineage, GlyphJobs.Signs, GlyphJobs.Words, GlyphJobs.Title, GlyphJobs.Cards, GlyphJobs.Items, GlyphJobs.Dungeon, GlyphJobs.Enemies };
                default:
                    // the title (and the boot before it): つづきから opens the map, はじめから the base
                    return new[] { GlyphJobs.Title, GlyphJobs.Signs, GlyphJobs.Words, GlyphJobs.Dungeon, GlyphJobs.Cards, GlyphJobs.Enemies, GlyphJobs.Items, GlyphJobs.Lineage, GlyphJobs.Explore, GlyphJobs.Journal };
            }
        }
    }

    /// <summary>
    /// The jobs waiting to be drawn, and one frame's batch at a time. A job is a source of texts and the faces they go
    /// into; its texts are read when the queue first reaches it. The queue draws tier by tier (<see cref="GlyphWarm.Tiers"/>):
    /// the first tier's faces of every job in job order, then the next tier's. Inside a tier a job is drawn face by face,
    /// character by character. A pair is handed out once (or skipped when the face holds it already, <c>has</c>) and
    /// never again, whichever job names it.
    /// </summary>
    public sealed class GlyphWarmQueue
    {
        private sealed class Job
        {
            public string Key;
            public IReadOnlyList<string> Faces;
            public Func<IEnumerable<string>> Source;
            public int[] Points;
            public int[] Cursor;   // per face: the next point to look at
            public bool Failed;

            public bool Done
            {
                get
                {
                    if (Points == null) return false;
                    foreach (int c in Cursor)
                        if (c < Points.Length) return false;
                    return true;
                }
            }
        }

        private readonly List<Job> _jobs = new List<Job>();
        private readonly Dictionary<string, HashSet<int>> _given = new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);
        private readonly Func<string, int, bool> _has;

        /// <param name="perFrame">New pairs a batch holds at most (<see cref="GlyphWarm.PairsPerFrame"/>).</param>
        /// <param name="has">Whether a face holds a character already (TrialFonts.Has); null: none does.</param>
        /// <param name="scanPerFrame">Pairs a batch looks at at most (<see cref="GlyphWarm.ScanPerFrame"/>).</param>
        public GlyphWarmQueue(int perFrame, Func<string, int, bool> has = null, int scanPerFrame = GlyphWarm.ScanPerFrame)
        {
            PerFrame = Math.Max(1, perFrame);
            ScanPerFrame = Math.Max(PerFrame, scanPerFrame);
            _has = has;
        }

        public int PerFrame { get; }

        public int ScanPerFrame { get; }

        /// <summary>A source that threw while it was read: the job is dropped.</summary>
        public Action<string, Exception> Failed { get; set; }

        public bool Idle => _jobs.Count == 0;

        /// <summary>The jobs still waiting, in the order they are warmed.</summary>
        public IReadOnlyList<string> Keys => _jobs.Select(j => j.Key).ToList();

        /// <summary>
        /// Adds a job, or starts a job of the same key over in its place with the new source (the life moved on: the
        /// pairs it handed out stay handed out).
        /// </summary>
        public void Put(string key, IReadOnlyList<string> faces, Func<IEnumerable<string>> source)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            faces = faces ?? GlyphWarm.Faces;
            var job = new Job { Key = key, Faces = faces, Source = source, Cursor = new int[faces.Count] };
            int at = _jobs.FindIndex(j => j.Key == key);
            if (at >= 0) _jobs[at] = job;
            else _jobs.Add(job);
        }

        /// <summary>The named jobs first, in this order; the others keep their order after them.</summary>
        public void Order(IEnumerable<string> keys)
        {
            if (keys == null) return;
            var first = new List<Job>();
            foreach (string key in keys)
            {
                Job job = _jobs.Find(j => j.Key == key);
                if (job != null && !first.Contains(job)) first.Add(job);
            }
            _jobs.RemoveAll(first.Contains);
            _jobs.InsertRange(0, first);
        }

        public void Clear()
        {
            _jobs.Clear();
            _given.Clear();
        }

        /// <summary>
        /// One frame's batch: at most <see cref="PerFrame"/> new pairs, at most one part per face, the faces in the order
        /// their first pair was taken. Faces are drawn one after another, so a batch mostly touches one face, two where a
        /// face or a job ends (TryAddCharacters uploads the atlas once a call).
        /// </summary>
        public IReadOnlyList<WarmPart> Next()
        {
            var parts = new List<KeyValuePair<string, StringBuilder>>();
            int taken = 0, scanned = 0;
            for (int tier = 0; tier <= GlyphWarm.Tiers.Count && taken < PerFrame && scanned < ScanPerFrame; tier++)
            {
                for (int j = 0; j < _jobs.Count && taken < PerFrame && scanned < ScanPerFrame; j++)
                {
                    Job job = _jobs[j];
                    if (!Resolve(job)) continue;
                    for (int f = 0; f < job.Faces.Count && taken < PerFrame && scanned < ScanPerFrame; f++)
                    {
                        string face = job.Faces[f];
                        if (GlyphWarm.TierOf(face) != tier) continue;
                        HashSet<int> given = GivenOf(face);
                        while (job.Cursor[f] < job.Points.Length && taken < PerFrame && scanned < ScanPerFrame)
                        {
                            int cp = job.Points[job.Cursor[f]++];
                            scanned++;
                            if (!GlyphWarm.Carries(face, cp) || !given.Add(cp)) continue;
                            if (_has != null && _has(face, cp)) continue;
                            PartOf(parts, face).Append((char)cp);
                            taken++;
                        }
                    }
                }
            }
            _jobs.RemoveAll(j => j.Failed || j.Done);
            return parts.Select(p => new WarmPart(p.Key, p.Value.ToString())).ToList();
        }

        /// <summary>
        /// The pairs a job still has to hand out, not asking the faces (what <c>has</c> would skip counts): the frames it
        /// takes are <see cref="GlyphWarm.FramesFor"/> of it. 0 for a job not waiting.
        /// </summary>
        public int Remaining(string key)
        {
            Job job = _jobs.Find(j => j.Key == key);
            if (job == null || !Resolve(job)) return 0;
            int n = 0;
            for (int f = 0; f < job.Faces.Count; f++)
            {
                string face = job.Faces[f];
                _given.TryGetValue(face, out HashSet<int> given);
                for (int p = job.Cursor[f]; p < job.Points.Length; p++)
                {
                    int cp = job.Points[p];
                    if (GlyphWarm.Carries(face, cp) && (given == null || !given.Contains(cp))) n++;
                }
            }
            return n;
        }

        private bool Resolve(Job job)
        {
            if (job.Failed) return false;
            if (job.Points != null) return true;
            try
            {
                job.Points = GlyphWarm.CodePoints(job.Source?.Invoke());
                return true;
            }
            catch (Exception e)
            {
                job.Failed = true;
                Failed?.Invoke(job.Key, e);
                return false;
            }
        }

        private HashSet<int> GivenOf(string face)
        {
            if (!_given.TryGetValue(face, out HashSet<int> set))
            {
                set = new HashSet<int>();
                _given[face] = set;
            }
            return set;
        }

        private static StringBuilder PartOf(List<KeyValuePair<string, StringBuilder>> parts, string face)
        {
            foreach (KeyValuePair<string, StringBuilder> p in parts)
                if (p.Key == face) return p.Value;
            var sb = new StringBuilder();
            parts.Add(new KeyValuePair<string, StringBuilder>(face, sb));
            return sb;
        }
    }
}
