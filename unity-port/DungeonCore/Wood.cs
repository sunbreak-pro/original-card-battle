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
        /// a spring was found at a tower), or null where none can: a statue, a tower, a grave, and the 石の祭壇 once it was entered.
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

        // The lands under the deeper maps are painted (battle-visual-v1.md §2.5), so their cells and the rock between them
        // follow the pictures: WildLand (View/Exploration/Script) holds where each cell stands.
        private static readonly WoodPlan[] Deeper =
        {
            new WoodPlan(7, 5, 21, 6, 3, 3, 2) { Picture = 2, HasCarving = true },
            new WoodPlan(7, 4, 18, 6, 2, 2, 2)
            {
                Picture = 3, Entry = (0, 3), Shape = new[] { ".######", "#######", "#######", "#######" },
                Walls = new[] { ((0, 2), (1, 2)), ((1, 2), (1, 3)), ((2, 1), (3, 1)), ((3, 1), (4, 1)), ((4, 2), (4, 3)), ((5, 1), (5, 2)) },
            },
            new WoodPlan(6, 4, 15, 5, 2, 2, 1) { Picture = 4, Entry = (0, 2) },
            new WoodPlan(6, 4, 13, 6, 2, 1, 1) { Picture = 5, Entry = (0, 2), Shape = new[] { "######", ".#####", "####..", "..##.." } },
            // 泉 has no weight from here down (LayerEvents), so no water stands on these maps
            new WoodPlan(5, 3, 11, 4, 0, 2, 2) { Picture = 6, Entry = (0, 1) },
            new WoodPlan(3, 3, 6, 5, 0, 1, 1) { Picture = 7, Line = new[] { (1, 2), (0, 1), (0, 0), (1, 0), (2, 1), (1, 1) } },
        };

        /// <summary>
        /// The plan of a layer. It follows the picture the layer is drawn on (<see cref="LayerProfile.BackdropLayer"/>), not the
        /// depth: the places must stand on the painted land, and a region's layer may borrow another depth's picture.
        /// </summary>
        public static WoodPlan Of(LayerProfile profile) => OfPicture((profile ?? throw new ArgumentNullException(nameof(profile))).BackdropLayer);

        public static WoodPlan OfPicture(int picture) =>
            picture == 1 ? First : picture >= 2 && picture < 2 + Deeper.Length ? Deeper[picture - 2]
            : throw new ArgumentOutOfRangeException(nameof(picture), picture, "no map is painted for it");

        public int Picture { get; init; } = 1;

        /// <summary>The entry's cell; the middle one when none is given.</summary>
        public (int X, int Y)? Entry { get; init; }

        /// <summary>The cells a place can stand in, a string a row with '#' for each; every cell when null.</summary>
        public IReadOnlyList<string>? Shape { get; init; }

        /// <summary>Neighbouring cells no path can join: rock stands between them on the picture.</summary>
        public IReadOnlyList<((int X, int Y) A, (int X, int Y) B)> Walls { get; init; } = Array.Empty<((int, int), (int, int))>();

        /// <summary>
        /// The cells of a map that is one road with no fork (2027-01-02 Koudai-san, layer 7), from the entry to the boss; they say
        /// only which way each place lies from the one before, so two of them need not be neighbours. Null
        /// on a map that grows. Every seed lays the same road, it is on the map from the start, and nobody strays off it.
        /// </summary>
        public IReadOnlyList<(int X, int Y)>? Line { get; init; }

        public bool IsLine => Line != null;

        /// <summary>秘跡の彫り stands on this wood, behind <see cref="Wood.CarvingMark"/>.</summary>
        public bool HasCarving { get; init; }

        internal (int X, int Y) EntryCell => Line?[0] ?? Entry ?? (Columns / 2, Rows / 2);

        internal int MaxDeadEnds => Math.Max(4, PlaceCount / 4);

        public bool HasCell(int x, int y) => x >= 0 && x < Columns && y >= 0 && y < Rows && (Shape == null || Shape[y][x] == '#');

        /// <summary>Whether a path can join two neighbouring cells.</summary>
        public bool CanJoin((int X, int Y) a, (int X, int Y) b) => HasCell(b.X, b.Y) && !Walls.Any(w => w == (a, b) || w == (b, a));

        internal WildQuarter QuarterOf(int x, int y)
        {
            int side = Columns >= 5 && Columns < 7 && Picture > 1 ? 1 : 2, south = Rows >= 5 ? 2 : 1;
            return x < side ? WildQuarter.West : x >= Columns - side ? WildQuarter.East : y >= Rows - south ? WildQuarter.South : WildQuarter.Middle;
        }
    }

    /// <summary>A path between two places, from the one nearer the entry.</summary>
    public sealed record WildPath(int From, int To);

    /// <summary>
    /// A layer's places and paths, grown from a seed (2026-12-29 Koudai-san): the entry stands in the middle with a path to
    /// each of the four ways, and the boss <see cref="WoodPlan.BossRow"/> days off in a place of its own. The same seed grows the same
    /// wood; who keeps the seed says how long a wood stands (<see cref="WoodRecord"/>).
    /// </summary>
    public sealed partial class Wood
    {
        /// <summary>The marks that are landmarks, the entry's and the boss's among them; the scenes' marks come after.</summary>
        public const int LandmarkCount = 21;

        /// <summary>The landmarks that keep their part: the gate of the entry and the boss's.</summary>
        public const int EntryMark = 0, BossMark = 20;

        /// <summary>墓標, on the place of a trace: someone died there, and it holds no event of its own.</summary>
        public const int GraveMark = 9;

        /// <summary>What the carving of a wood that <see cref="WoodPlan.HasCarving"/> is cut into.</summary>
        public const int CarvingMark = 17;

        /// <summary>The scenes' marks follow the landmarks': water, then rocks and logs, then grass and ferns, then the shrine.</summary>
        public const int WaterScenes = 5, StoneScenes = 3, GrassScenes = 2, ShrineMark = LandmarkCount + WaterScenes + StoneScenes + GrassScenes, MarkCount = ShrineMark + 1;

        /// <summary>Every wood has room for at least this many scenes.</summary>
        private const int SureScenes = 5;

        /// <summary>However a life cuts across to the scenes, the boss is at most this many steps nearer.</summary>
        private const int StepsSaved = 1;

        /// <summary>One in this many neighbouring cells with no path between them gets one, so a walk can go round.</summary>
        private const int LoopOneIn = 5;

        private const int MinDeadEnds = 2, MaxTries = 20000, MaxMisses = 4000;

        private static readonly (int X, int Y)[] Steps = { (0, -1), (1, 0), (0, 1), (-1, 0) };

        private readonly Dictionary<int, WildPlace> _byId;

        private Wood(ulong seed, WoodPlan plan, IReadOnlyList<WildPlace> places, IReadOnlyList<WildPath> paths, int tracePlace, int shifts = 0)
        {
            Shifts = shifts;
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

        /// <summary>The dead end a trace stands on, off every route to the boss. On a road with no fork, one of its places.</summary>
        public int TracePlace { get; }

        public WildPlace Place(int id) => _byId[id];

        private readonly Dictionary<int, IReadOnlyList<int>> _cuts = new Dictionary<int, IReadOnlyList<int>>();

        /// <summary>
        /// The scenes near enough to walk straight to with no path (2026-12-30 Koudai-san): in one of the eight cells round
        /// the place, or two cells off with an empty one between. A path that joins the two, shut or not, is the way instead.
        /// </summary>
        public IReadOnlyList<int> CutsFrom(int id) =>
            _cuts.TryGetValue(id, out var known) ? known : _cuts[id] = Plan.IsLine ? Array.Empty<int>() : CutsOf(Places, Paths, Place(id));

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
            if (plan.IsLine) return Lay(plan, seed, 0);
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

        /// <summary>What a place of the road is, in order; the grave marks the one normal fight on the way, or the trace.</summary>
        private const int ChestStop = 1, FightStop = 2, MealStop = 3, ShrineStop = 4;

        /// <summary>The road of a plan with a <see cref="WoodPlan.Line"/>. The seed says which pictures stand on it, and nothing else.</summary>
        private static Wood Lay(WoodPlan plan, ulong seed, int shifts)
        {
            var rng = new SeededRng(new SeededRng(seed).NextUInt64());
            int chest = LandmarkCount + WaterScenes + rng.NextInt(0, StoneScenes), meal = LandmarkCount + WaterScenes + StoneScenes + rng.NextInt(0, GrassScenes);
            int last = plan.Line!.Count - 1;
            int MarkAt(int id) => id == last ? BossMark : id switch
            {
                0 => EntryMark,
                ChestStop => chest,
                FightStop => GraveMark,
                MealStop => meal,
                ShrineStop => ShrineMark,
                _ => throw new InvalidOperationException($"nothing is set for place {id} of the road"),
            };
            var places = plan.Line.Select((c, id) => new WildPlace(id, id, WildQuarter.Middle, false, c.X, c.Y, 0f, 0f, MarkAt(id))).ToList();
            return new Wood(seed, plan, places, Enumerable.Range(0, last).Select(id => new WildPath(id, id + 1)).ToList(), FightStop, shifts);
        }

        private static Wood? TryGrow(WoodPlan plan, ulong seed, IRng rng)
        {
            var entry = plan.EntryCell;
            var cells = new List<(int X, int Y)> { entry };
            var links = new Links();

            var ways = Steps.Select(s => (X: entry.X + s.X, Y: entry.Y + s.Y)).Where(c => plan.CanJoin(entry, c)).ToList();
            foreach (var next in ways)
            {
                cells.Add(next);
                links.Add(entry, next);
            }
            for (int misses = 0; cells.Count < plan.PlaceCount;)
            {
                if (misses++ > MaxMisses) return null; // the arms ran into the rock on every side
                // the later half grows on more often, which draws the long arms the boss needs
                int half = cells.Count / 2;
                var from = cells[rng.NextInt(0, 3) == 0 ? rng.NextInt(1, cells.Count) : rng.NextInt(Math.Max(1, half), cells.Count)];
                var step = Steps[rng.NextInt(0, Steps.Length)];
                var to = (X: from.X + step.X, Y: from.Y + step.Y);
                if (!plan.CanJoin(from, to) || cells.Contains(to)) continue;
                cells.Add(to);
                links.Add(from, to);
            }
            foreach (var a in cells.ToList())
                foreach (var step in new[] { Steps[1], Steps[2] })
                {
                    var b = (a.X + step.X, a.Y + step.Y);
                    if (cells.Contains(b) && !links.Has(a, b) && plan.CanJoin(a, b) && rng.NextInt(0, LoopOneIn) == 0) links.Add(a, b);
                }

            var rows = RowsOf(entry, links);
            if (rows.Values.Max() != plan.BossRow || rows.Values.Count(r => r == plan.BossRow) != 1) return null;

            var order = InOrder(cells, rows);
            List<(int X, int Y)>? ends = EndsOf(plan, order, rows, links);
            if (ends == null) return null;

            int trace = order.IndexOf(ends.Last());
            // where no spring rises, no well stands either
            List<int> marks = Shuffled(Enumerable.Range(1, LandmarkCount - 2).Where(m => plan.Water > 0 || new WildPlace(0, 0, WildQuarter.Middle, false, 0, 0, 0f, 0f, m).Drawn != EventKind.Spring), rng);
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
            List<WildPath> paths = PathsOf(order, links);
            if (!SetScenes(plan, places, paths, trace, rng)) return null;
            Spread(places, marks);
            if (plan.HasCarving && !SetCarving(places)) return null;
            if (StepsToBoss(places, paths) < plan.BossRow - StepsSaved) return null;
            return new Wood(seed, plan, places, paths, trace);
        }

        /// <summary>
        /// Puts the scenes on places no path joins to each other, so a walk meets other things between two of them. One
        /// stands next to the entry: the first choice of a way has something to walk to.
        /// </summary>
        private static bool SetScenes(WoodPlan plan, List<WildPlace> places, List<WildPath> paths, int trace, IRng rng)
        {
            var scenes = Shuffled(
                Shuffled(Enumerable.Range(LandmarkCount, WaterScenes), rng).Take(plan.Water)
                    .Concat(Shuffled(Enumerable.Range(LandmarkCount + WaterScenes, StoneScenes), rng).Take(plan.Stones))
                    .Concat(Shuffled(Enumerable.Range(LandmarkCount + WaterScenes + StoneScenes, GrassScenes), rng).Take(plan.Grass)), rng);
            // among the first, so every wood has its shrine: the later scenes may find no place left
            scenes.Insert(rng.NextInt(0, Math.Min(SureScenes, scenes.Count + 1)), ShrineMark);
            List<int> free = Shuffled(Enumerable.Range(1, places.Count - 2).Where(id => id != trace), rng);
            int first = free.FindIndex(id => places[id].Row == 1);
            if (first < 0) return false;
            first = free[first];
            free.RemoveAll(id => places[id].Row == 1);
            free.Insert(0, first);
            var taken = new HashSet<int>();
            foreach (int id in free)
            {
                if (taken.Count == scenes.Count) return true;
                if (paths.Any(p => p.From == id && taken.Contains(p.To) || p.To == id && taken.Contains(p.From))) continue;
                places[id] = places[id] with { Mark = scenes[taken.Count] };
                taken.Add(id);
            }
            return taken.Count > scenes.IndexOf(ShrineMark);
        }

        /// <summary>The carving's mark, once: on the farthest landmark when the draw left it out.</summary>
        private static bool SetCarving(List<WildPlace> places)
        {
            if (places.Any(p => p.Mark == CarvingMark)) return places.Count(p => p.Mark == CarvingMark) == 1;
            int at = places.FindLastIndex(p => p.Scene == null && p.Mark != EntryMark && p.Mark != BossMark && p.Mark != GraveMark && p.Drawn == null);
            if (at < 0) return false;
            places[at] = places[at] with { Mark = CarvingMark };
            return true;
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

        private static List<T> Shuffled<T>(IEnumerable<T> of, IRng rng)
        {
            List<T> list = of.ToList();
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
    /// entered, the paths an event shut, and the ways trodden where no path was. A life that comes back walks the same wood with
    /// this in hand. A fall changes the wood a little (<see cref="AfterFall"/>).
    /// </summary>
    public sealed class WoodRecord
    {
        public WoodRecord(ulong seed, IEnumerable<WildSeen>? seen = null, IEnumerable<WildShut>? shut = null, IEnumerable<WildPath>? trodden = null, int picture = 1, Wood? changed = null)
        {
            Picture = picture;
            Changed = changed;
            Seed = seed;
            Seen = (seen ?? Array.Empty<WildSeen>()).GroupBy(s => s.NodeId).Select(g => g.Last()).OrderBy(s => s.NodeId).ToList();
            Shut = (shut ?? Array.Empty<WildShut>()).GroupBy(s => s.Path).Select(g => g.First()).OrderBy(s => s.Path.From).ThenBy(s => s.Path.To).ToList();
            Trodden = (trodden ?? Array.Empty<WildPath>()).Distinct().OrderBy(p => p.From).ThenBy(p => p.To).ToList();
        }

        public ulong Seed { get; }

        /// <summary>The wood as falls have left it, or null while it stands as <see cref="Seed"/> grows it.</summary>
        public Wood? Changed { get; }

        /// <summary>The wood this is the record of.</summary>
        public Wood Stand(WoodPlan plan) => Changed ?? Wood.Grow(plan, Seed);

        /// <summary>
        /// What the next life finds after a fall (2026-12-31 Koudai-san): the wood a little changed. What was seen is still known
        /// where the same landmark stands in the same cell. The shut paths are open again, the trodden ways are gone, and nobody knows
        /// the boss's place. A new wood when no change of this one was found.
        /// </summary>
        public WoodRecord AfterFall(ulong seed)
        {
            Wood was = Stand(WoodPlan.OfPicture(Picture));
            Wood? now = was.Shifted(Seen.Where(s => s.Kind == NodeKind.Rest || s.Kind == NodeKind.Event && LandmarkEvents.At(was.Place(s.NodeId), night: true) != null).Select(s => s.NodeId).ToList(), seed);
            if (now == null) return new WoodRecord(seed, picture: Picture);
            var places = now.Places.ToDictionary(p => (p.CellX, p.CellY));
            var seen = Seen.Where(s => s.Kind != NodeKind.Boss).Select(s =>
            {
                WildPlace old = was.Place(s.NodeId);
                return places.TryGetValue((old.CellX, old.CellY), out WildPlace? p) && p.Mark != Wood.BossMark && (p.Mark == old.Mark || s.Kind == NodeKind.Rest)
                    ? new WildSeen(p.Id, s.Kind) : null;
            }).OfType<WildSeen>();
            return new WoodRecord(Seed, seen, picture: Picture, changed: now);
        }

        /// <summary>The <see cref="WoodPlan.Picture"/> it was walked on: at one depth, each region's layer may have another.</summary>
        public int Picture { get; }

        public IReadOnlyList<WildSeen> Seen { get; }

        public IReadOnlyList<WildShut> Shut { get; }

        /// <summary>The ways the life made itself: cutting across to a scene, or straying. They can be walked back.</summary>
        public IReadOnlyList<WildPath> Trodden { get; }

        public bool IsShut(WildPath path) => Shut.Any(s => s.Path == path);

        public NodeKind? KindAt(int nodeId) => Seen.FirstOrDefault(s => s.NodeId == nodeId)?.Kind;

        public WoodRecord Without(WildPath path) => new WoodRecord(Seed, Seen, Shut.Where(s => s.Path != path), Trodden, Picture, Changed);

        public WoodRecord With(WildSeen seen) => new WoodRecord(Seed, Seen.Append(seen), Shut, Trodden, Picture, Changed);

        public WoodRecord With(WildShut shut) => new WoodRecord(Seed, Seen, Shut.Append(shut), Trodden, Picture, Changed);

        public WoodRecord With(WildPath trodden) => new WoodRecord(Seed, Seen, Shut, Trodden.Append(trodden), Picture, Changed);
    }

    /// <summary>The woods a lineage or a life keeps, at most one a layer, by the layer's number.</summary>
    public sealed class WoodRecords
    {
        public static readonly WoodRecords None = new WoodRecords(new Dictionary<int, WoodRecord>());

        private readonly IReadOnlyDictionary<int, WoodRecord> _byLayer;

        private WoodRecords(IReadOnlyDictionary<int, WoodRecord> byLayer) => _byLayer = byLayer;

        public WoodRecord? Of(int layer) => _byLayer.TryGetValue(layer, out var record) ? record : null;

        /// <summary>In the layers' order.</summary>
        public IEnumerable<int> Layers => _byLayer.Keys.OrderBy(l => l);

        /// <summary>These with one layer's put in, or taken out for null.</summary>
        public WoodRecords With(int layer, WoodRecord? record)
        {
            var next = _byLayer.Where(p => p.Key != layer).ToDictionary(p => p.Key, p => p.Value);
            if (record != null) next[layer] = record;
            return next.Count == 0 ? None : new WoodRecords(next);
        }
    }
}
