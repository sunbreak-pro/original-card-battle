using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCore
{
    /// <summary>One new place entered on a wood, in the order the life walked: what it held and how it went.</summary>
    public sealed record WildStep(int NodeId, NodeKind Kind, EventKind? Event = null, bool Accepted = false, IReadOnlyList<string>? Enemies = null)
    {
        /// <summary>A 重い宝箱 opened with an item in place of force: nothing hears it (encounters_and_rewards_v4.md §5).</summary>
        public bool Quiet { get; init; }
    }

    /// <summary>What the walk so far has done to the wood. The screen says these in words, never as numbers.</summary>
    public enum WildSign
    {
        /// <summary>Two or more fights in a row: fewer fights next, more rests and events.</summary>
        Calm,

        /// <summary>The last place held no fight: more fights next, and elites.</summary>
        Stirring,

        /// <summary>A 重い宝箱 was forced open: elites come to the sound for the rest of the layer.</summary>
        ChestHeard,

        /// <summary>A 走竜 is down: the 芽鹿 it hunted come out.</summary>
        HoundDown,

        /// <summary>A meal was eaten with the 茸の小人: they seldom attack.</summary>
        MealShared,

        /// <summary>A 泉 was found: 芽鹿 and スライム gather at the water.</summary>
        WaterNear,
    }

    /// <summary>How likely a step strays, the places it can end at instead, and whether a scene among them draws the walker.</summary>
    public sealed record WildDrift(int Percent, IReadOnlyList<int> Aside, bool Pulled)
    {
        public static readonly WildDrift None = new WildDrift(0, Array.Empty<int>(), false);
    }

    /// <summary>
    /// What a place of a wood holds, drawn as the player enters (dungeon_exploration_v4.md §3.4). The weights move with the places entered
    /// before it and their order; the numbers are a first proposal, not measured in play.
    /// </summary>
    public static class WildRules
    {
        private const string Dragoon = "polearm_warped", Hound = "shadow_hound", Stag = "sprout_stag",
            Mushroom = "mushroom_folk", Slime = "forest_slime";

        /// <summary>A run of fights or of quiet places counts up to this many.</summary>
        private const int RunCap = 3;

        /// <summary>From this row on, a life that has not rested yet finds a rest more easily.</summary>
        private const int LateRow = 4;

        /// <summary>
        /// The most rests one wood holds, those found on earlier walks counted: a found rest stays, so without a cap every
        /// walk that comes back would leave a safer wood behind it.
        /// </summary>
        public const int RestCap = 3;

        /// <summary>None in a king room, where time does not pass (2027-01-02 Koudai-san). By the calendar one: two would let a life rest twice right before the king (seven_layers_v4.md §7.1).</summary>
        private static int RestCapOf(int layer, LayerClock? clock) => clock is { IsStill: true } ? 0 : layer == Lair.KingLayer ? 1 : RestCap;

        public const int EnemyBase = 20;

        /// <summary>The weight of a fight with several enemies against one enemy's alone, in percent.</summary>
        public const int GroupPercent = 40;

        /// <summary>What the night adds to the weights of 戦闘 and 精鋭 (dungeon_exploration_v4.md §3.5).</summary>
        private const int NightBattle = 14, NightElite = 6;

        private static readonly NodeKind[] Kinds = { NodeKind.Battle, NodeKind.Elite, NodeKind.Rest, NodeKind.Survey, NodeKind.Event };

        /// <summary>
        /// About half the places can hold an event and the other half a rest (<see cref="WildPlace.Drawn"/>), so each weighs
        /// double where it can be: a wood holds as many of both as if any place could.
        /// </summary>
        private const int HalfThePlaces = 2;

        /// <summary>An event of this weight (<see cref="EventWeight"/>) is as likely as the event weight alone says.</summary>
        private const int EvenEvent = 40;

        /// <summary>How many of the last places in a row held a fight (<paramref name="fights"/>), or held none.</summary>
        private static int Run(IReadOnlyList<WildStep> path, bool fights)
        {
            int n = 0;
            for (int i = path.Count - 1; i >= 0 && n < RunCap && path[i].Kind.IsCombat() == fights; i--) n++;
            return n;
        }

        private static bool Took(IReadOnlyList<WildStep> path, EventKind kind) => path.Any(s => s.Event == kind && s.Accepted && !s.Quiet);

        private static int Beaten(IReadOnlyList<WildStep> path, string enemy) => path.Count(s => s.Enemies != null && s.Enemies.Contains(enemy));

        /// <summary>
        /// The weight of each kind for a place about to be entered. Every weight is 0 or more, and 戦闘 is 0 only when <paramref name="unseen"/>. An event
        /// needs a landmark that fits one, and a rest one that does not. <paramref name="strayed"/> lowers the fights: who
        /// lost the way more often finds something.
        /// <paramref name="restsKnown"/> counts the rests on the map, walked or not.
        /// <paramref name="unseen"/>: no enemy is met here.
        /// </summary>
        public static IReadOnlyDictionary<NodeKind, int> KindWeights(int layer, WildPlace place, IReadOnlyList<WildStep> path, int restsKnown = 0, bool strayed = false, LayerClock? clock = null, bool unseen = false)
        {
            if (place == null) throw new ArgumentNullException(nameof(place));
            if (path == null) throw new ArgumentNullException(nameof(path));
            int battle = 46, elite = 8, rest = 12, survey = 8, happening = 14;

            int fights = Run(path, true), quiet = Run(path, false);
            if (fights >= 2)
            {
                battle -= 14 * (fights - 1);
                rest += 7 * (fights - 1);
                happening += 7 * (fights - 1);
            }
            battle += 10 * quiet;
            elite += 3 * quiet;
            if (Took(path, EventKind.HeavyChest)) elite += 10;
            if (strayed) battle = Math.Max(FewestFights, battle - StrayCalm);
            if (place.DeadEnd)
            {
                elite += 10;
                happening += 14;
            }

            if (clock is { IsNight: true })
            {
                battle += NightBattle;
                elite += NightElite;
            }
            happening = happening * (clock?.EventPercent ?? 100) / 100;

            int rests = path.Count(s => s.Kind == NodeKind.Rest);
            if (rests > 0) rest = rest / (rests + 1);
            else if (place.Row >= LateRow) rest += 20;
            // the way in is gentle: no elite and no need of a rest yet
            if (place.Row <= 1) elite = rest = 0;
            if (restsKnown >= RestCapOf(layer, clock)) rest = 0;
            if (path.Any(s => s.Kind == NodeKind.Survey) || layer == Lair.KingLayer) survey = 0;
            if (place.Drawn is EventKind drawn)
            {
                happening = happening * HalfThePlaces * EventWeight(drawn, layer, place, path) / EvenEvent;
                rest = 0;
            }
            else
            {
                rest *= HalfThePlaces;
                happening = 0;
            }
            if (unseen)
            {
                battle = elite = 0;
                if (rest + survey + happening == 0) rest = 1; // near the entry a place may hold nothing but fights
            }
            return new Dictionary<NodeKind, int>
            {
                [NodeKind.Battle] = battle,
                [NodeKind.Elite] = elite,
                [NodeKind.Rest] = rest,
                [NodeKind.Survey] = survey,
                [NodeKind.Event] = happening,
            };
        }

        /// <summary>The weight of an event: the layer's own (LayerEvents), the quarter's lean, and a quarter for one already met.</summary>
        public static int EventWeight(EventKind kind, int layer, WildPlace place, IReadOnlyList<WildStep> path)
        {
            if (place == null) throw new ArgumentNullException(nameof(place));
            if (path == null) throw new ArgumentNullException(nameof(path));
            int w = LayerEvents.WeightOf(kind, layer);
            if ((kind == EventKind.StrangeMeal && place.Quarter == WildQuarter.West) ||
                (kind == EventKind.HeavyChest && place.Quarter == WildQuarter.East) ||
                (kind == EventKind.Spring && place.Quarter == WildQuarter.South)) w += 30;
            return path.Any(s => s.Event == kind) ? w / 4 : w;
        }

        /// <summary>The weight of one enemy among the layer's normal fights.</summary>
        public static int EnemyWeight(string enemy, WildPlace place, IReadOnlyList<WildStep> path)
        {
            if (place == null) throw new ArgumentNullException(nameof(place));
            if (path == null) throw new ArgumentNullException(nameof(path));
            int w = EnemyBase;
            if ((enemy == Mushroom && place.Quarter == WildQuarter.West) ||
                (enemy == Dragoon && place.Quarter == WildQuarter.East) ||
                (enemy == Slime && place.Quarter == WildQuarter.South)) w += 15;
            if (enemy == Stag && Beaten(path, Hound) > 0) w += 15;
            if ((enemy == Stag || enemy == Slime) && Took(path, EventKind.Spring)) w += 10;
            if (enemy == Mushroom && Took(path, EventKind.StrangeMeal)) w /= 4;
            return Math.Max(1, w / (1 + Beaten(path, enemy)));
        }

        /// <summary>What waits in a place entered now. The boss, the entry, a trace and a rest found on an earlier walk are not drawn.</summary>
        public static NodeKind DrawKind(int layer, WildPlace place, IReadOnlyList<WildStep> path, IRng rng, int restsKnown = 0, bool strayed = false, LayerClock? clock = null, bool unseen = false)
        {
            var weights = KindWeights(layer, place, path, restsKnown, strayed, clock, unseen);
            return Kinds[Draw(Kinds.Select(k => weights[k]).ToList(), rng)];
        }

        /// <summary>
        /// The event waiting in a scene nobody has entered in this wood, or null where the place is drawn. While the wood stands
        /// a scene keeps it for one visit: a spring that healed on every walk would leave a safer wood behind it, as a rest would.
        /// After a fall every scene holds its event again, and so does each landmark where one was met (2026-12-31 Koudai-san).
        /// </summary>
        public static EventKind? HiddenEvent(WildPlace place, WoodRecord record)
        {
            if (place == null) throw new ArgumentNullException(nameof(place));
            if (record == null) throw new ArgumentNullException(nameof(record));
            NodeKind? before = record.KindAt(place.Id);
            if (record.Changed != null) return place.Scene ?? (before == NodeKind.Event ? place.Drawn : null);
            return before == null ? place.Scene : null;
        }

        /// <summary>
        /// The weight of a normal fight: its enemy's, and for several at once the mean of theirs at <see cref="GroupPercent"/>,
        /// so a pool can hold many groups and still be mostly of one enemy.
        /// </summary>
        public static int FightWeight(Encounter fight, WildPlace place, IReadOnlyList<WildStep> path)
        {
            if (fight == null) throw new ArgumentNullException(nameof(fight));
            var ids = fight.EnemyIds.ToList();
            int each = ids.Sum(id => EnemyWeight(id, place, path)) / ids.Count;
            return ids.Count == 1 ? each : Math.Max(1, each * GroupPercent / 100);
        }

        /// <summary>
        /// A normal fight by <see cref="FightWeight"/>, of the pool the time calls for, or of both where no time counts; the
        /// elite and the boss are the layer's own draw.
        /// </summary>
        public static Encounter? DrawEncounter(NodeKind kind, int layer, WildPlace place, IReadOnlyList<WildStep> path, IRng rng, LayerClock? clock = null)
        {
            if (kind != NodeKind.Battle) return LayerEncounters.Pick(kind, layer, rng);
            var table = LayerEncounters.Of(layer);
            var pool = clock == null ? table.Normal.Concat(table.Groups).ToList() : clock.MeetsStrong ? table.Strong : table.Weak;
            return pool[Draw(pool.Select(e => FightWeight(e, place, path)).ToList(), rng)];
        }

        /// <summary>
        /// The path that falls shut near <paramref name="at"/>, or null when none can: one the life has not walked, first of
        /// those that leave the place itself. The boss, and short of it the places of a trace and of the carving, stay within reach over what is left.
        /// </summary>
        public static WildPath? DrawShut(LayerMap map, int at, IReadOnlyCollection<int> entered, IRng rng)
        {
            if (map?.Wood == null || map.Record == null) throw new ArgumentException("only a wood's path can fall shut", nameof(map));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var keep = new List<int> { map.BossId, map.Wood.TracePlace };
            if (map.Wood.Plan.HasCarving) keep.AddRange(map.Wood.Places.Where(p => p.Mark == Wood.CarvingMark).Select(p => p.Id));
            var free = map.Wood.Paths.Where(p => !map.Record.IsShut(p) && !(entered.Contains(p.From) && entered.Contains(p.To)))
                .Where(p => Reaches(map.Shut(new WildShut(p, WildBlock.Rocks)), at, keep)).ToList();
            var here = free.Where(p => p.From == at || p.To == at).ToList();
            var pool = here.Count > 0 ? here : free.Where(p => entered.Contains(p.From) || entered.Contains(p.To)).ToList();
            return pool.Count == 0 ? null : pool[rng.NextInt(0, pool.Count)];
        }

        /// <summary>竜脂, the battle consumable that burns a fallen tree away on the map (tools_and_consumables_v4.md §3.2).</summary>
        private const string DragonFat = "ryushi";

        /// <summary>The path a consumable would open where the player stands: one a 倒木 shut, for 竜脂. Null when there is none.</summary>
        public static WildPath? LogToBurn(LayerMap map, int at, ReliefItem item)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (item.Id != DragonFat || map.Record == null) return null;
            return map.Record.Shut.FirstOrDefault(s => s.Block == WildBlock.Log && (s.Path.From == at || s.Path.To == at))?.Path;
        }

        private const int StrayBase = 25, StrayClear = 10, StrayInSight = 10, StrayPull = 15;

        private const int StrayCalm = 20, FewestFights = 5;

        /// <summary>In the dark a way goes wrong this many times as often.</summary>
        private const int DarkStray = 2;

        /// <summary>A scene off to the side draws a stray this many times as often as another place does.</summary>
        private const int SceneDraws = 3;

        /// <summary>
        /// How a step toward <paramref name="toward"/> can go wrong (2026-12-30 Koudai-san). It never does out of the entry's
        /// gate, toward the boss or a place known from an earlier walk, right after a stray, or while 目印の紐 lasts; and only
        /// where a place not entered yet lies half a turn to the side. A road with no fork is never left. The boss and the trace's place are never strayed into.
        /// </summary>
        public static WildDrift Drift(ExplorationState state, int toward, bool justStrayed)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            LayerMap map = state.Map;
            if (map.Wood == null || map.Record == null || map.Wood.Plan.IsLine || state.HasResolved(toward) || state.CurrentNodeId == map.EntryId || toward == map.BossId
                || map.Record.KindAt(toward) != null || justStrayed || state.SureSteps > 0) return WildDrift.None;
            WildPlace here = map.Wood.Place(state.CurrentNodeId), goal = map.Wood.Place(toward);
            int dx = Math.Sign(goal.CellX - here.CellX), dy = Math.Sign(goal.CellY - here.CellY);
            var aside = map.Wood.Places.Where(p => p.Id != toward && p.Id != map.BossId && !state.HasResolved(p.Id)
                && map.Node(p.Id).Kind != NodeKind.Trace && !map.Record.IsShut(Wood.PathOf(here.Id, p.Id))
                && IsHalfTurn(dx, dy, p.CellX - here.CellX, p.CellY - here.CellY)).Select(p => p.Id).ToList();
            if (aside.Count == 0) return WildDrift.None;
            bool pull = aside.Any(id => map.Wood.Place(id).Scene != null && map.Record.KindAt(id) == null);
            int percent = StrayBase - (here.Quarter == WildQuarter.Middle ? StrayClear : 0) - (goal.Scene != null ? StrayInSight : 0) + (pull ? StrayPull : 0);
            if (!ExplorationReducer.Shows(state, l => l.Steady)) percent *= DarkStray;
            return new WildDrift(percent * (100 - state.Loadout.StrayCut) / 100, aside, pull);
        }

        /// <summary>Whether (x, y) is the next cell 45° to either side of the way (dx, dy).</summary>
        private static bool IsHalfTurn(int dx, int dy, int x, int y) =>
            Math.Abs(x) <= 1 && Math.Abs(y) <= 1 && (dx != 0 && dy != 0
                ? x == dx && y == 0 || x == 0 && y == dy
                : dx == 0 ? y == dy && x != 0 : x == dx && y != 0);

        /// <summary>Where the step ends instead, or null when it goes as meant.</summary>
        public static int? DrawStray(WildDrift drift, Wood wood, IRng rng)
        {
            if (drift == null) throw new ArgumentNullException(nameof(drift));
            if (wood == null) throw new ArgumentNullException(nameof(wood));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (drift.Aside.Count == 0 || rng.NextInt(0, 100) >= drift.Percent) return null;
            return drift.Aside[Draw(drift.Aside.Select(id => wood.Place(id).Scene != null ? SceneDraws : 1).ToList(), rng)];
        }

        private static bool Reaches(LayerMap map, int from, IEnumerable<int> targets)
        {
            var met = new HashSet<int> { from };
            var open = new Queue<int>(met);
            while (open.Count > 0)
            {
                int at = open.Dequeue();
                if (at == map.BossId) continue; // the layer ends there
                foreach (int next in map.Neighbours(at))
                    if (met.Add(next)) open.Enqueue(next);
            }
            return targets.All(met.Contains);
        }

        /// <summary>
        /// What the walk so far has changed, the newest cause first where they come from one step. A change that only moves an
        /// enemy the layer has not got is left out.
        /// </summary>
        public static IReadOnlyList<WildSign> Signs(IReadOnlyList<WildStep> path, int layer = 1)
        {
            bool Lives(string enemy) => LayerEncounters.Of(layer).Normal.Any(e => e.EnemyIds.Contains(enemy));
            if (path == null) throw new ArgumentNullException(nameof(path));
            var signs = new List<WildSign>();
            if (Run(path, true) >= 2) signs.Add(WildSign.Calm);
            if (Run(path, false) >= 1) signs.Add(WildSign.Stirring);
            if (Took(path, EventKind.HeavyChest)) signs.Add(WildSign.ChestHeard);
            if (Beaten(path, Hound) > 0) signs.Add(WildSign.HoundDown);
            if (Took(path, EventKind.StrangeMeal) && Lives(Mushroom)) signs.Add(WildSign.MealShared);
            if (Took(path, EventKind.Spring) && (Lives(Stag) || Lives(Slime))) signs.Add(WildSign.WaterNear);
            return signs;
        }

        /// <summary>
        /// The seed of a place's draw: the layer's, the place's and how many places came before it, so the same life walking
        /// the same way finds the same things and another order finds others.
        /// </summary>
        public static ulong Seed(ulong layerSeed, int nodeId, int stepsBefore) =>
            new SeededRng(unchecked((layerSeed * SeededRng.Mix1 + (ulong)(nodeId + 1)) * SeededRng.Gamma + (ulong)stepsBefore)).NextUInt64();

        private static int Draw(IReadOnlyList<int> weights, IRng rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            int roll = rng.NextInt(0, weights.Sum());
            for (int i = 0; i < weights.Count; i++)
            {
                if (roll < weights[i]) return i;
                roll -= weights[i];
            }
            return weights.Count - 1;
        }
    }
}
