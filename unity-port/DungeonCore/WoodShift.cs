using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCore
{
    /// <summary>
    /// A wood changes a little each time the player falls (2026-12-31 Koudai-san): what holds an event stays where it was,
    /// while the boss's place, a few other places and some of the paths are others, so where the boss waits cannot be learnt.
    /// </summary>
    public sealed partial class Wood
    {
        /// <summary>At first the boss's new place is looked for at most this many cells from the old one: the way there still holds roughly.</summary>
        private const int BossDrift = 4;

        /// <summary>After this many tries the rests may move too, and the boss as far as it likes: in a small wood they can leave no room.</summary>
        private const int SlightTries = 3000;

        private const int ShiftTries = 12000;

        /// <summary>Besides the boss's, up to this many places give way to others.</summary>
        private const int MostMoved = 2;

        /// <summary>One in this many of the paths goes, and of the gaps between neighbours gets one.</summary>
        private const int PathGoesOneIn = 7, PathComesOneIn = 12, FreePathGoesOneIn = 3;

        /// <summary>How many times the wood has changed since it grew from its seed.</summary>
        public int Shifts { get; }

        /// <summary>
        /// This wood after a fall, or null when no change of it was found that keeps the rules of <see cref="Grow(WoodPlan,ulong)"/>.
        /// The entry, the scenes, every landmark an event can stand at, the carving and the places of <paramref name="rests"/>
        /// keep their cells and marks; the rests give way when nothing else does. A road with no fork stays as it is, and only
        /// what its events give turns (<see cref="EventForm"/>).
        /// </summary>
        public Wood? Shifted(IReadOnlyCollection<int> rests, ulong seed)
        {
            if (rests == null) throw new ArgumentNullException(nameof(rests));
            if (Plan.IsLine) return Lay(Plan, Seed, Shifts + 1);
            var rng = new SeededRng(new SeededRng(seed).NextUInt64());
            for (int attempt = 0; attempt < ShiftTries; attempt++)
            {
                Wood? wood = TryShift(rests, attempt < SlightTries, rng);
                if (wood != null) return wood;
            }
            return null;
        }

        private Wood? TryShift(IReadOnlyCollection<int> rests, bool slightly, IRng rng)
        {
            WildPlace oldBoss = Places[Places.Count - 1];
            var stays = Places.Where(p => p.Id != oldBoss.Id && (p.Row == 0 || p.Scene != null || p.Drawn != null || p.Mark == CarvingMark || slightly && rests.Contains(p.Id)))
                .ToDictionary(p => (p.CellX, p.CellY));
            List<WildPlace> free = Shuffled(Places.Where(p => p.Id != oldBoss.Id && !stays.ContainsKey((p.CellX, p.CellY))), rng);
            List<WildPlace> left = free.Skip(rng.NextInt(1, (slightly ? MostMoved : Math.Max(1, free.Count)) + 1)).ToList();
            Dictionary<(int X, int Y), WildPlace> known = stays.Values.Concat(left).ToDictionary(p => (p.CellX, p.CellY));

            var entry = (X: Places[0].CellX, Y: Places[0].CellY);
            List<(int X, int Y)> cells = known.Keys.OrderBy(c => c.X).ThenBy(c => c.Y).ToList();
            var links = new Links();
            foreach (WildPath path in Paths)
            {
                WildPlace a = Place(path.From), b = Place(path.To);
                if (!known.ContainsKey((a.CellX, a.CellY)) || !known.ContainsKey((b.CellX, b.CellY))) continue;
                if (a.Row == 0 || rng.NextInt(0, slightly ? PathGoesOneIn : FreePathGoesOneIn) != 0) links.Add((a.CellX, a.CellY), (b.CellX, b.CellY));
            }
            bool IsScene((int, int) c) => known.TryGetValue(c, out WildPlace? p) && p.Scene != null;
            // the entry's paths and the gap between two scenes are Grow's own rules
            bool MayJoin((int X, int Y) a, (int X, int Y) b) => a != entry && b != entry && Plan.CanJoin(a, b) && !(IsScene(a) && IsScene(b));

            for (int misses = 0; cells.Count < Plan.PlaceCount;)
            {
                if (misses++ > MaxMisses) return null;
                var from = cells[rng.NextInt(0, cells.Count)];
                var step = Steps[rng.NextInt(0, Steps.Length)];
                var to = (X: from.X + step.X, Y: from.Y + step.Y);
                if (cells.Contains(to) || !MayJoin(from, to)) continue;
                cells.Add(to);
                links.Add(from, to);
            }
            foreach (var a in cells.ToList())
                foreach (var step in new[] { Steps[1], Steps[2] })
                {
                    var b = (a.X + step.X, a.Y + step.Y);
                    if (cells.Contains(b) && !links.Has(a, b) && MayJoin(a, b) && rng.NextInt(0, PathComesOneIn) == 0) links.Add(a, b);
                }
            while (true)
            {
                // what the lost paths and places cut off finds another way in
                var reached = RowsOf(entry, links);
                if (reached.Count == cells.Count) break;
                var ways = reached.Keys.SelectMany(a => Steps.Select(s => (A: a, B: (X: a.X + s.X, Y: a.Y + s.Y))))
                    .Where(w => cells.Contains(w.B) && !reached.ContainsKey(w.B) && MayJoin(w.A, w.B)).OrderBy(w => w).ToList();
                if (ways.Count == 0) return null;
                var way = ways[rng.NextInt(0, ways.Count)];
                links.Add(way.A, way.B);
            }

            var rows = RowsOf(entry, links);
            if (rows.Values.Max() != Plan.BossRow || rows.Values.Count(r => r == Plan.BossRow) != 1) return null;
            var boss = rows.Single(r => r.Value == Plan.BossRow).Key;
            int drift = Math.Abs(boss.X - oldBoss.CellX) + Math.Abs(boss.Y - oldBoss.CellY);
            if (stays.ContainsKey(boss) || drift == 0 || slightly && drift > BossDrift) return null;

            var order = InOrder(cells, rows);
            List<(int X, int Y)>? ends = EndsOf(Plan, order, rows, links);
            if (ends == null) return null;
            int trace = order.FindLastIndex(c => ends.Contains(c) && !stays.ContainsKey(c));
            if (trace < 0) return null;

            var marks = order.ToDictionary(c => c, c => known.TryGetValue(c, out WildPlace? p) && c != boss ? p.Mark : (int?)null);
            marks[boss] = BossMark;
            // the marks of what is gone stand in the new places
            var spare = new Queue<int>(Shuffled(Places.Where(p => p.Id != oldBoss.Id && marks.Values.All(m => m != p.Mark)).Select(p => p.Mark), rng));
            foreach (var c in order.Where(c => marks[c] == null))
            {
                if (spare.Count == 0) return null; // a landmark that stood twice went with one of the two
                marks[c] = spare.Dequeue();
            }
            var grave = order.Single(c => marks[c] == GraveMark);
            (marks[grave], marks[order[trace]]) = (marks[order[trace]], marks[grave]);

            float Off() => rng.NextInt(-100, 101) / 100f;
            var places = order.Select((c, id) =>
            {
                WildPlace? was = known.TryGetValue(c, out WildPlace? p) ? p : null;
                return new WildPlace(id, rows[c], Plan.QuarterOf(c.X, c.Y), ends.Contains(c), c.X, c.Y, was?.OffX ?? Off(), was?.OffY ?? Off(), marks[c]!.Value);
            }).ToList();
            List<WildPath> paths = PathsOf(order, links);
            return IsSound(Plan, places, paths) ? new Wood(Seed, Plan, places, paths, trace, Shifts + 1) : null;
        }

        /// <summary>What a changed wood must still hold: a scene next to the entry, none beside another, and the boss as far off as ever.</summary>
        private static bool IsSound(WoodPlan plan, List<WildPlace> places, List<WildPath> paths) =>
            paths.Any(p => p.From == 0 && places[p.To].Scene != null)
            && !paths.Any(p => places[p.From].Scene != null && places[p.To].Scene != null)
            && StepsToBoss(places, paths) >= plan.BossRow - StepsSaved;

        /// <summary>
        /// A changed wood as a save holds it: no seed grows it again, so its places come in order with their cells, offsets and
        /// marks, and the rest follows from the paths. Throws <see cref="ArgumentException"/> when they make no wood.
        /// </summary>
        public static Wood Restore(WoodPlan plan, ulong seed, int shifts, IReadOnlyList<(int X, int Y, float OffX, float OffY, int Mark)> places, IReadOnlyList<WildPath> paths)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            static Exception No(string why) => new ArgumentException("no wood: " + why);
            if (shifts < 1) throw No("it never changed");
            if (places.Count != plan.PlaceCount) throw No("the number of its places");
            if (plan.IsLine)
            {
                Wood road = Lay(plan, seed, shifts);
                return road.Places.Select(p => (p.CellX, p.CellY, p.OffX, p.OffY, p.Mark)).SequenceEqual(places) && road.Paths.SequenceEqual(paths) ? road : throw No("not its road");
            }
            if (places.Any(p => !plan.HasCell(p.X, p.Y) || p.Mark < 0 || p.Mark >= MarkCount || !(Math.Abs(p.OffX) <= 1f) || !(Math.Abs(p.OffY) <= 1f))) throw No("a place off its land");
            List<(int X, int Y)> order = places.Select(p => (p.X, p.Y)).ToList();
            if (order.Distinct().Count() != order.Count) throw No("two places in one cell");
            var links = new Links();
            foreach (WildPath path in paths)
            {
                if (path.From < 0 || path.From >= path.To || path.To >= order.Count) throw No("a path between no places");
                if (!Steps.Contains((order[path.To].X - order[path.From].X, order[path.To].Y - order[path.From].Y)) || !plan.CanJoin(order[path.From], order[path.To]))
                    throw No("a path between places apart");
                links.Add(order[path.From], order[path.To]);
            }
            var rows = RowsOf(order[0], links);
            if (order[0] != plan.EntryCell || rows.Count != order.Count || !InOrder(order, rows).SequenceEqual(order)
                || rows[order[order.Count - 1]] != plan.BossRow || rows.Values.Count(r => r == plan.BossRow) != 1) throw No("its rows");
            List<(int X, int Y)> ends = EndsOf(plan, order, rows, links) ?? throw No("its dead ends");
            var stand = order.Select((c, id) => new WildPlace(id, rows[c], plan.QuarterOf(c.X, c.Y), ends.Contains(c), c.X, c.Y, places[id].OffX, places[id].OffY, places[id].Mark)).ToList();
            int trace = stand.FindIndex(p => p.Mark == GraveMark);
            if (trace < 0 || !stand[trace].DeadEnd || stand[0].Mark != EntryMark || stand[stand.Count - 1].Mark != BossMark) throw No("its marks");
            return new Wood(seed, plan, stand, PathsOf(order, links), trace, shifts);
        }

        /// <summary>The paths between cells while a wood is laid out, each both ways.</summary>
        private sealed class Links
        {
            private readonly HashSet<((int, int), (int, int))> _set = new HashSet<((int, int), (int, int))>();

            public void Add((int X, int Y) a, (int X, int Y) b)
            {
                _set.Add((a, b));
                _set.Add((b, a));
            }

            public bool Has((int X, int Y) a, (int X, int Y) b) => _set.Contains((a, b));
        }

        /// <summary>How many paths each cell in reach of the entry is from it. The lattice has no odd rounds, so every path joins two rows one apart.</summary>
        private static Dictionary<(int X, int Y), int> RowsOf((int X, int Y) entry, Links links)
        {
            var rows = new Dictionary<(int X, int Y), int> { [entry] = 0 };
            var open = new Queue<(int X, int Y)>();
            open.Enqueue(entry);
            while (open.Count > 0)
            {
                var a = open.Dequeue();
                foreach (var step in Steps)
                {
                    var b = (a.X + step.X, a.Y + step.Y);
                    if (!links.Has(a, b) || rows.ContainsKey(b)) continue;
                    rows[b] = rows[a] + 1;
                    open.Enqueue(b);
                }
            }
            return rows;
        }

        private static List<(int X, int Y)> InOrder(IEnumerable<(int X, int Y)> cells, IReadOnlyDictionary<(int X, int Y), int> rows) =>
            cells.OrderBy(c => rows[c]).ThenBy(c => c.X).ThenBy(c => c.Y).ToList();

        /// <summary>The dead ends short of the boss, or null when there are too few or too many.</summary>
        private static List<(int X, int Y)>? EndsOf(WoodPlan plan, List<(int X, int Y)> order, IReadOnlyDictionary<(int X, int Y), int> rows, Links links)
        {
            int Degree((int X, int Y) c) => Steps.Count(s => links.Has(c, (c.X + s.X, c.Y + s.Y)));
            var ends = order.Where(c => Degree(c) == 1 && rows[c] < plan.BossRow).ToList();
            if (ends.Count(c => rows[c] >= 2) < MinDeadEnds) return null;
            return ends.Count > plan.MaxDeadEnds ? null : ends;
        }

        private static List<WildPath> PathsOf(List<(int X, int Y)> order, Links links)
        {
            var paths = new List<WildPath>();
            for (int a = 0; a < order.Count; a++)
                for (int b = a + 1; b < order.Count; b++)
                    if (links.Has(order[a], order[b])) paths.Add(new WildPath(a, b));
            return paths;
        }
    }
}
