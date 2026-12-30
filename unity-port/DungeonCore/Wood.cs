using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCore
{
    /// <summary>Which part of the wood a place lies in: each part leans toward its own finds and dwellers.</summary>
    public enum WildQuarter
    {
        /// <summary>Broad-leaved, full of mushrooms: meals and 茸の小人.</summary>
        West,

        /// <summary>Firs over old arms: 竜兵 and heavy chests.</summary>
        East,

        /// <summary>Wet ground: springs and 森のスライム.</summary>
        South,

        /// <summary>The thin wood round the entry and the middle: no lean.</summary>
        Middle,
    }

    /// <summary>The way out of a place. No two paths leave a place the same way.</summary>
    public enum WildWay
    {
        North,
        East,
        South,
        West,
    }

    /// <summary>
    /// One place of a wood. It stands in its own cell of the <see cref="WoodPlan.Columns"/> × <see cref="WoodPlan.Rows"/> lattice,
    /// off the cell's middle by a share (−1〜1) of what the screen allows, so the places never lie on lines
    /// (2026-12-29 Koudai-san). <paramref name="Row"/> is how many days from the entry it is, and a
    /// <paramref name="DeadEnd"/> has one path. <paramref name="Mark"/> is the landmark that stands on it.
    /// </summary>
    public sealed record WildPlace(int Id, int Row, WildQuarter Quarter, bool DeadEnd, int CellX, int CellY, float OffX, float OffY, int Mark)
    {
        /// <summary>
        /// The event hidden in a scene of the wood (a spring, a rock …), or null on a landmark. A scene is painted on the
        /// map from the first day, with nothing to tell that a place is there (2026-12-29 Koudai-san).
        /// </summary>
        public EventKind? Scene =>
            Mark < Wood.LandmarkCount ? null
            : Mark < Wood.LandmarkCount + Wood.WaterScenes ? EventKind.Spring
            : Mark < Wood.LandmarkCount + Wood.WaterScenes + Wood.StoneScenes ? EventKind.HeavyChest
            : Mark < Wood.ShrineMark ? EventKind.StrangeMeal
            : EventKind.Shrine;

        /// <summary>
        /// The one event that can be drawn here, so what happens always fits what stands on the map (2026-12-30 Koudai-san:
        /// a spring was found at a tower), or null where none can: a statue, a tower, a grave, and the 古い祠 once it was entered.
        /// </summary>
        public EventKind? Drawn => Mark switch
        {
            1 or 15 or 16 or 18 => EventKind.Spring,      // the two wells, the fountain, the pond
            5 or 11 or 19 => EventKind.HeavyChest,        // the split rock, the cart, the cave
            3 or 7 or 13 => EventKind.StrangeMeal,        // the stump, the ring and the log, all with mushrooms
            Wood.ShrineMark => null,
            _ => Scene,
        };
    }

    /// <summary>
    /// How large a layer's wood is: its lattice, its places, how many days off the boss stands, and up to how many scenes of
    /// each event it holds. What a mark is (<see cref="WildPlace.Drawn"/>) is the same on every layer, so a layer changes the
    /// pictures and their names, not the rules (2026-12-30 Koudai-san: the deeper the layer, the smaller its map).
    /// </summary>
    public sealed record WoodPlan(int Columns, int Rows, int PlaceCount, int BossRow, int Water, int Stones, int Grass)
    {
        public static readonly WoodPlan First = new WoodPlan(7, 5, 24, 6, 3, 3, 2);

        /// <summary>The plan of a layer whose map is a wood, or null for a layer that keeps MapGenerator's.</summary>
        public static WoodPlan? Of(int layer) => layer == 1 ? First : null;

        internal int EntryX => Columns / 2;

        internal int EntryY => Rows / 2;

        internal int MaxDeadEnds => Math.Max(4, PlaceCount / 4);

        internal WildQuarter QuarterOf(int x, int y) =>
            x <= 1 ? WildQuarter.West : x >= Columns - 2 ? WildQuarter.East : y >= Rows - 2 ? WildQuarter.South : WildQuarter.Middle;
    }

    /// <summary>A path between two places, from the one nearer the entry.</summary>
    public sealed record WildPath(int From, int To);

    /// <summary>
    /// A layer's places and paths, grown from a seed (2026-12-29 Koudai-san): the entry stands in the middle with a path to
    /// each of the four ways, and the boss <see cref="WoodPlan.BossRow"/> days off in a place of its own. The same seed grows the same
    /// wood; who keeps the seed says how long a wood stands (<see cref="WoodRecord"/>).
    /// </summary>
    public sealed class Wood
    {
        /// <summary>The marks that are landmarks, the entry's and the boss's among them; the scenes' marks come after.</summary>
        public const int LandmarkCount = 21;

        /// <summary>The landmarks that keep their part: the gate of the entry and the boss's.</summary>
        public const int EntryMark = 0, BossMark = 20;

        /// <summary>墓標, on the place of a trace: someone died there, and it holds no event of its own.</summary>
        public const int GraveMark = 9;

        /// <summary>The scenes' marks follow the landmarks': water, then rocks and logs, then grass and ferns, then the shrine.</summary>
        public const int WaterScenes = 5, StoneScenes = 3, GrassScenes = 2, ShrineMark = LandmarkCount + WaterScenes + StoneScenes + GrassScenes, MarkCount = ShrineMark + 1;

        /// <summary>Every wood has room for at least this many scenes.</summary>
        private const int SureScenes = 5;

        /// <summary>However a life cuts across to the scenes, the boss is at most this many steps nearer.</summary>
        private const int StepsSaved = 1;

        /// <summary>One in this many neighbouring cells with no path between them gets one, so a walk can go round.</summary>
        private const int LoopOneIn = 5;

        private const int MinDeadEnds = 2, MaxTries = 4000;

        private static readonly (int X, int Y)[] Steps = { (0, -1), (1, 0), (0, 1), (-1, 0) };

        private readonly Dictionary<int, WildPlace> _byId;

        private Wood(ulong seed, WoodPlan plan, IReadOnlyList<WildPlace> places, IReadOnlyList<WildPath> paths, int tracePlace)
        {
            Seed = seed;
            Plan = plan;
            Places = places;
            Paths = paths;
            TracePlace = tracePlace;
            _byId = places.ToDictionary(p => p.Id);
        }

        public ulong Seed { get; }

        public WoodPlan Plan { get; }

        /// <summary>By id: the entry is 0, the boss's the last, and a farther row has a higher id.</summary>
        public IReadOnlyList<WildPlace> Places { get; }

        public IReadOnlyList<WildPath> Paths { get; }

        /// <summary>The dead end a trace stands on, off every route to the boss.</summary>
        public int TracePlace { get; }

        public WildPlace Place(int id) => _byId[id];

        private readonly Dictionary<int, IReadOnlyList<int>> _cuts = new Dictionary<int, IReadOnlyList<int>>();

        /// <summary>
        /// The scenes near enough to walk straight to with no path (2026-12-30 Koudai-san): in one of the eight cells round
        /// the place, or two cells off with an empty one between. A path that joins the two, shut or not, is the way instead.
        /// </summary>
        public IReadOnlyList<int> CutsFrom(int id) =>
            _cuts.TryGetValue(id, out var known) ? known : _cuts[id] = CutsOf(Places, Paths, Place(id));

        private static IReadOnlyList<int> CutsOf(IReadOnlyList<WildPlace> places, IReadOnlyList<WildPath> paths, WildPlace from) =>
            places.Where(p => p.Scene != null && p.Id != from.Id && !paths.Contains(PathOf(from.Id, p.Id)) && Near(places, from, p)).Select(p => p.Id).ToList();

        private static bool Near(IReadOnlyList<WildPlace> places, WildPlace a, WildPlace b)
        {
            int dx = b.CellX - a.CellX, dy = b.CellY - a.CellY;
            if (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1) return true;
            return Math.Abs(dx) + Math.Abs(dy) == 2 && !places.Any(p => p.CellX == a.CellX + dx / 2 && p.CellY == a.CellY + dy / 2);
        }

        /// <summary>The link between two places, from the lower id: the paths' own order, for a path trodden between any two.</summary>
        public static WildPath PathOf(int a, int b) => new WildPath(Math.Min(a, b), Math.Max(a, b));

        /// <summary>Which way a neighbouring place lies.</summary>
        public WildWay WayTo(int from, int to)
        {
            WildPlace a = Place(from), b = Place(to);
            int way = Array.IndexOf(Steps, (b.CellX - a.CellX, b.CellY - a.CellY));
            if (way < 0) throw new ArgumentException($"no path can join place {from} and place {to}");
            return (WildWay)way;
        }

        public static Wood Grow(ulong seed) => Grow(WoodPlan.First, seed);

        public static Wood Grow(WoodPlan plan, ulong seed)
        {
            // the seeds of lives that follow each other lie a whole number of the stream's steps apart, so without this mixing
            // the tries of one life run into the next one's and both settle on the same wood
            var rng = new SeededRng(new SeededRng(seed).NextUInt64());
            for (int attempt = 0; attempt < MaxTries; attempt++)
            {
                Wood? wood = TryGrow(plan, seed, rng);
                if (wood != null) return wood;
            }
            throw new InvalidOperationException($"seed {seed} grew no wood");
        }

        private static Wood? TryGrow(WoodPlan plan, ulong seed, IRng rng)
        {
            var entry = (X: plan.EntryX, Y: plan.EntryY);
            var cells = new List<(int X, int Y)> { entry };
            var links = new HashSet<((int, int), (int, int))>();
            void Link((int X, int Y) a, (int X, int Y) b)
            {
                links.Add((a, b));
                links.Add((b, a));
            }

            foreach (var step in Steps)
            {
                var next = (entry.X + step.X, entry.Y + step.Y);
                cells.Add(next);
                Link(entry, next);
            }
            while (cells.Count < plan.PlaceCount)
            {
                // the later half grows on more often, which draws the long arms the boss needs
                int half = cells.Count / 2;
                var from = cells[rng.NextInt(0, 3) == 0 ? rng.NextInt(1, cells.Count) : rng.NextInt(Math.Max(1, half), cells.Count)];
                var step = Steps[rng.NextInt(0, Steps.Length)];
                var to = (X: from.X + step.X, Y: from.Y + step.Y);
                if (to.X < 0 || to.X >= plan.Columns || to.Y < 0 || to.Y >= plan.Rows || cells.Contains(to)) continue;
                cells.Add(to);
                Link(from, to);
            }
            foreach (var a in cells.ToList())
                foreach (var step in new[] { Steps[1], Steps[2] })
                {
                    var b = (a.X + step.X, a.Y + step.Y);
                    if (cells.Contains(b) && !links.Contains((a, b)) && rng.NextInt(0, LoopOneIn) == 0) Link(a, b);
                }

            // the lattice has no odd rounds, so every path joins two rows one apart
            var rows = new Dictionary<(int X, int Y), int> { [entry] = 0 };
            var open = new Queue<(int X, int Y)>();
            open.Enqueue(entry);
            while (open.Count > 0)
            {
                var a = open.Dequeue();
                foreach (var step in Steps)
                {
                    var b = (a.X + step.X, a.Y + step.Y);
                    if (!links.Contains((a, b)) || rows.ContainsKey(b)) continue;
                    rows[b] = rows[a] + 1;
                    open.Enqueue(b);
                }
            }
            if (rows.Values.Max() != plan.BossRow || rows.Values.Count(r => r == plan.BossRow) != 1) return null;

            int Degree((int X, int Y) c) => Steps.Count(s => links.Contains((c, (c.X + s.X, c.Y + s.Y))));
            var order = cells.OrderBy(c => rows[c]).ThenBy(c => c.X).ThenBy(c => c.Y).ToList();
            var ends = order.Where(c => Degree(c) == 1 && rows[c] < plan.BossRow).ToList();
            if (ends.Count(c => rows[c] >= 2) < MinDeadEnds || ends.Count > plan.MaxDeadEnds) return null;

            int trace = order.IndexOf(ends.Last());
            List<int> marks = Shuffled(Enumerable.Range(1, LandmarkCount - 2), rng);
            // more places than landmarks: some come twice until the scenes take their places (Spread), the grave never
            while (marks.Count < order.Count - 2) marks.AddRange(Shuffled(Enumerable.Range(1, LandmarkCount - 2).Where(m => m != GraveMark), rng));
            int grave = marks.IndexOf(GraveMark);
            (marks[grave], marks[trace - 1]) = (marks[trace - 1], marks[grave]);
            float Off() => rng.NextInt(-100, 101) / 100f;
            var places = new List<WildPlace>();
            for (int id = 0; id < order.Count; id++)
            {
                var c = order[id];
                int mark = id == 0 ? EntryMark : id == order.Count - 1 ? BossMark : marks[id - 1];
                places.Add(new WildPlace(id, rows[c], plan.QuarterOf(c.X, c.Y), ends.Contains(c), c.X, c.Y, Off(), Off(), mark));
            }
            var paths = new List<WildPath>();
            for (int a = 0; a < order.Count; a++)
                for (int b = a + 1; b < order.Count; b++)
                    if (links.Contains((order[a], order[b]))) paths.Add(new WildPath(a, b));
            SetScenes(plan, places, paths, trace, rng);
            Spread(places, marks);
            if (StepsToBoss(places, paths) < plan.BossRow - StepsSaved) return null;
            return new Wood(seed, plan, places, paths, trace);
        }

        /// <summary>
        /// Puts the scenes on places no path joins to each other, so a walk meets other things between two of them. One
        /// stands next to the entry: the first choice of a way has something to walk to.
        /// </summary>
        private static void SetScenes(WoodPlan plan, List<WildPlace> places, List<WildPath> paths, int trace, IRng rng)
        {
            var scenes = Shuffled(
                Shuffled(Enumerable.Range(LandmarkCount, WaterScenes), rng).Take(plan.Water)
                    .Concat(Shuffled(Enumerable.Range(LandmarkCount + WaterScenes, StoneScenes), rng).Take(plan.Stones))
                    .Concat(Shuffled(Enumerable.Range(LandmarkCount + WaterScenes + StoneScenes, GrassScenes), rng).Take(plan.Grass)), rng);
            // among the first, so every wood has its shrine: the later scenes may find no place left
            scenes.Insert(rng.NextInt(0, Math.Min(SureScenes, scenes.Count + 1)), ShrineMark);
            List<int> free = Shuffled(Enumerable.Range(1, places.Count - 2).Where(id => id != trace), rng);
            int first = free.First(id => places[id].Row == 1);
            free.RemoveAll(id => places[id].Row == 1);
            free.Insert(0, first);
            var taken = new HashSet<int>();
            foreach (int id in free)
            {
                if (taken.Count == scenes.Count) return;
                if (paths.Any(p => p.From == id && taken.Contains(p.To) || p.To == id && taken.Contains(p.From))) continue;
                places[id] = places[id] with { Mark = scenes[taken.Count] };
                taken.Add(id);
            }
        }

        /// <summary>A landmark that stands twice gives way to one the scenes left unused, while there is one.</summary>
        private static void Spread(List<WildPlace> places, IReadOnlyList<int> marks)
        {
            var standing = new HashSet<int>();
            var unused = new Queue<int>(marks.Distinct().Where(m => places.All(p => p.Mark != m)));
            for (int id = 0; id < places.Count; id++)
                if (!standing.Add(places[id].Mark) && unused.Count > 0) places[id] = places[id] with { Mark = unused.Dequeue() };
        }

        private static int StepsToBoss(List<WildPlace> places, List<WildPath> paths)
        {
            var steps = new Dictionary<int, int> { [0] = 0 };
            var open = new Queue<int>(steps.Keys);
            while (open.Count > 0)
            {
                int at = open.Dequeue();
                foreach (int next in paths.Where(p => p.From == at).Select(p => p.To).Concat(paths.Where(p => p.To == at).Select(p => p.From)).Concat(CutsOf(places, paths, places[at])))
                    if (steps.TryAdd(next, steps[at] + 1)) open.Enqueue(next);
            }
            return steps[places.Count - 1];
        }

        private static List<int> Shuffled(IEnumerable<int> of, IRng rng)
        {
            List<int> list = of.ToList();
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.NextInt(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return list;
        }
    }

    /// <summary>What a place held when it was last entered.</summary>
    public sealed record WildSeen(int NodeId, NodeKind Kind);

    /// <summary>What lies across a shut path.</summary>
    public enum WildBlock
    {
        /// <summary>落石: the lid of a heavy chest shook the slope.</summary>
        Rocks,

        /// <summary>倒木: a felled elite brought a tree down with it.</summary>
        Log,
    }

    /// <summary>A path nobody can walk while the wood stands, and what shut it. A <see cref="WildBlock.Log"/> can be burnt away (WildRules.LogToBurn).</summary>
    public sealed record WildShut(WildPath Path, WildBlock Block);

    /// <summary>
    /// What is known of a wood, kept from one walk to the next (2026-12-29 Koudai-san): the seed it grows from, the places
    /// entered, the paths an event shut, and the ways trodden where no path was. A life that comes back walks the same wood with this in hand; a death leaves
    /// none, and the next life enters a new wood.
    /// </summary>
    public sealed class WoodRecord
    {
        public WoodRecord(ulong seed, IEnumerable<WildSeen>? seen = null, IEnumerable<WildShut>? shut = null, IEnumerable<WildPath>? trodden = null)
        {
            Seed = seed;
            Seen = (seen ?? Array.Empty<WildSeen>()).GroupBy(s => s.NodeId).Select(g => g.Last()).OrderBy(s => s.NodeId).ToList();
            Shut = (shut ?? Array.Empty<WildShut>()).GroupBy(s => s.Path).Select(g => g.First()).OrderBy(s => s.Path.From).ThenBy(s => s.Path.To).ToList();
            Trodden = (trodden ?? Array.Empty<WildPath>()).Distinct().OrderBy(p => p.From).ThenBy(p => p.To).ToList();
        }

        public ulong Seed { get; }

        public IReadOnlyList<WildSeen> Seen { get; }

        public IReadOnlyList<WildShut> Shut { get; }

        /// <summary>The ways the life made itself: cutting across to a scene, or straying. They can be walked back.</summary>
        public IReadOnlyList<WildPath> Trodden { get; }

        public bool IsShut(WildPath path) => Shut.Any(s => s.Path == path);

        public NodeKind? KindAt(int nodeId) => Seen.FirstOrDefault(s => s.NodeId == nodeId)?.Kind;

        public WoodRecord Without(WildPath path) => new WoodRecord(Seed, Seen, Shut.Where(s => s.Path != path), Trodden);

        public WoodRecord With(WildSeen seen) => new WoodRecord(Seed, Seen.Append(seen), Shut, Trodden);

        public WoodRecord With(WildShut shut) => new WoodRecord(Seed, Seen, Shut.Append(shut), Trodden);

        public WoodRecord With(WildPath trodden) => new WoodRecord(Seed, Seen, Shut, Trodden.Append(trodden));
    }
}
