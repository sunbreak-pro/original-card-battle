// How a layer's wood (DungeonCore.Wood) lies on its picture: the land covers the whole page, and a place is one
// landmark standing on it (a well, a statue …); an event only waits where it fits one (WildPlace.Drawn). The map shows only the places
// the player entered; toward the others it shows the way out of the place they stand on (2026-12-29 Koudai-san).
using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCore;

namespace Exploration
{
    public static class WildLook
    {
        // Every size here is in the whole view's px; the near view draws them MapCamera.NearScale times as large.

        /// <summary>The lattice of layer 1's wood on the stage (the deeper ones: WildLand) (px): the first cell's middle, the cells' steps, and how far a place may stand off its cell's middle.</summary>
        private const float CellX0 = 100f, CellY0 = 204f, CellW = 190f, CellH = 160f, OffX = 34f, OffY = 26f;

        /// <summary>How far a path bends off the straight line, as a share of its length; neighbours bend opposite ways.</summary>
        private const float Bend = 0.12f, BendBack = 0.8f;

        /// <summary>A chamber's height when the pictures are missing and the places are drawn in the layer's colours.</summary>
        public const float RoomH = 56f;

        /// <summary>How far over a place's centre the walker stands: clear of the landmark's top.</summary>
        public const float WalkerUp = 50f;

        /// <summary>The landmark's foot under the place's centre; the boss's gate is taller.</summary>
        public static float FootDown(NodeKind kind) => kind == NodeKind.Boss ? 23f : 16f;

        /// <summary>The side of the pointer's target round a landmark.</summary>
        public static float Target(NodeKind kind) => kind == NodeKind.Boss ? 72f : 58f;

        /// <summary>A landmark's picture is a square of this side, its foot at (PictureFootX, PictureFootY).</summary>
        public const float PictureSide = 96f, PictureFootX = 48f, PictureFootY = 81f;

        /// <summary>The sign over a landmark the player can go to: its box, and its top from the landmark's foot. The landmark itself keeps its size (2026-12-29 Koudai-san).</summary>
        public const float SelectW = 25f, SelectH = 22f, SelectUp = 72f;

        /// <summary>A landmark the player walked is half as dark as the one they stand on or can go to.</summary>
        public const float InkWalked = 0.5f;

        /// <summary>The mark of what a walked place held: a disc at the landmark's lower right, from its foot.</summary>
        public const float BadgeX = 16f, BadgeUp = 12f, BadgeSide = 24f, BadgeIcon = 16f;

        /// <summary>The cairn of a place an earlier walk entered: its box, from the landmark's foot. It stands where the badge would.</summary>
        public const float CairnX = 18f, CairnUp = 16f, CairnW = 28f, CairnH = 23f;

        /// <summary>
        /// The arrow toward a place not seen yet: its side, its target's side, and its middle from the middle of the place
        /// the player stands on (above the walker, under the landmark's foot, or beside it).
        /// </summary>
        public const float WaySide = 42f, WayTarget = 52f, WayUp = 90f, WayDown = 60f, WayAcross = 74f, WayLevel = -4f;

        /// <summary>The arrow's word (「北」): its size, and its middle from the arrow's, beside an upright arrow and over a level one.</summary>
        public const float WayWordSize = 18f, WayWordAside = 30f, WayWordOver = -30f;

        /// <summary>What lies on a shut path: its box, and how far over the lower place's middle it lies on an upright path.</summary>
        public const float BlockW = 60f, BlockH = 43f, BlockUp = 78f, BlockLevel = 14f;

        public static MapPoint PlaceAt(Wood wood, WildPlace place)
        {
            MapPoint cell = CellAt(wood, place);
            (float x, float y) = wood.Plan.Picture == 1 ? (OffX, OffY) : WildLand.OffOf(wood.Plan);
            return new MapPoint(cell.X + x * place.OffX, cell.Y + y * place.OffY);
        }

        private static MapPoint CellAt(Wood wood, WildPlace place) => wood.Plan.Picture == 1
            ? new MapPoint(CellX0 + CellW * place.CellX, CellY0 + CellH * place.CellY)
            : WildLand.CellAt(wood.Plan, place.CellX, place.CellY);

        /// <summary>The mark of 旅の拠点: its side, and how far beside the entry it stands. The page's own border and the places around decide the corner.</summary>
        public const float CampSide = 84f;
        private const float CampX = 92f, CampY = 46f, CampClear = 74f;

        /// <summary>The middle of 旅の拠点's mark: the corner of the entry farthest from everything else on the wood.</summary>
        public static MapPoint CampAt(Wood wood)
        {
            MapPoint entry = PlaceAt(wood, wood.Places[0]);
            List<MapPoint> others = wood.Places.Skip(1).Select(p => PlaceAt(wood, p)).ToList();
            double Clear(MapPoint at) => others.Min(p => Math.Sqrt((p.X - at.X) * (p.X - at.X) + (p.Y - at.Y) * (p.Y - at.Y)));
            var corners = new[] { (-1f, 1f), (1f, 1f), (-1f, -1f), (1f, -1f) }.Select(c => new MapPoint(entry.X + CampX * c.Item1, entry.Y + CampY * c.Item2))
                .Where(at => at.X - CampSide / 2f >= MapCamera.Left && at.X + CampSide / 2f <= MapCamera.Right && at.Y - CampSide / 2f >= MapCamera.Top && at.Y + CampSide / 2f <= MapCamera.Bottom).ToList();
            return corners.OrderByDescending(at => Math.Min(Clear(at), CampClear)).First();
        }

        public static MapPoint WayAt(Wood wood, WildPlace from, WildWay way)
        {
            MapPoint at = PlaceAt(wood, from);
            return way switch
            {
                WildWay.North => new MapPoint(at.X, at.Y - WayUp),
                WildWay.South => new MapPoint(at.X, at.Y + WayDown),
                WildWay.East => new MapPoint(at.X + WayAcross, at.Y + WayLevel),
                WildWay.West => new MapPoint(at.X - WayAcross, at.Y + WayLevel),
                _ => throw new ArgumentOutOfRangeException(nameof(way), way, null),
            };
        }

        /// <summary>The middle of what shuts a path: clear of a walker standing at either end.</summary>
        public static MapPoint BlockAt(Wood wood, WildPath path)
        {
            WildPlace a = wood.Place(path.From), b = wood.Place(path.To);
            MapPoint p = PlaceAt(wood, a), q = PlaceAt(wood, b);
            if (WildLand.BendOf(wood.Plan, (a.CellX, a.CellY), (b.CellX, b.CellY)) != null) return Path(wood, path.From, path.To).CurveAt(0.5f);
            if (a.CellX != b.CellX) return new MapPoint((p.X + q.X) / 2f, (p.Y + q.Y) / 2f + BlockLevel);
            MapPoint lower = p.Y > q.Y ? p : q;
            return new MapPoint(lower.X, lower.Y - BlockUp);
        }

        /// <summary>How far from the foot of the place the player stands on a branch begins, and its length.</summary>
        private const float BranchFrom = 24f, BranchLength = 72f;

        /// <summary>
        /// A short branch off toward a place the player may stray to. It points at the cell, not the place, and stops short,
        /// so it tells that the way forks and not where it ends.
        /// </summary>
        public static Tunnel Branch(Wood wood, int from, int to)
        {
            WildPlace here = wood.Place(from), there = wood.Place(to);
            MapPoint foot = FootOf(wood, here), cell = CellAt(wood, here), aim = CellAt(wood, there);
            float dx = aim.X - cell.X, dy = aim.Y - cell.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            MapPoint Along(float d) => new MapPoint(foot.X + dx / len * d, foot.Y + dy / len * d);
            MapPoint a = Along(BranchFrom), b = Along(BranchFrom + BranchLength);
            return new Tunnel(a, a, Along(BranchFrom + BranchLength / 3f), Along(BranchFrom + BranchLength * 2f / 3f), b, b);
        }

        /// <summary>The walk of a stray: it sets out the way the player chose, and bends off to where it ends.</summary>
        public static Tunnel StrayPath(Wood wood, Stray stray)
        {
            WildPlace start = wood.Place(stray.From), end = wood.Place(stray.Landed);
            MapPoint a = FootOf(wood, start), b = FootOf(wood, end), meant = FootOf(wood, wood.Place(stray.Meant));
            var c1 = new MapPoint(a.X + (meant.X - a.X) * 0.7f, a.Y + (meant.Y - a.Y) * 0.7f);
            var c2 = new MapPoint((meant.X + b.X) / 2f, (meant.Y + b.Y) / 2f);
            return new Tunnel(PlaceAt(wood, start), a, c1, c2, b, PlaceAt(wood, end));
        }

        private static MapPoint FootOf(Wood wood, WildPlace place)
        {
            MapPoint at = PlaceAt(wood, place);
            return new MapPoint(at.X, at.Y + FootDown(place.Mark == Wood.BossMark ? NodeKind.Boss : NodeKind.Unknown));
        }

        /// <summary>The path from a place to the next one, from foot to foot.</summary>
        public static Tunnel Path(Wood wood, int from, int to)
        {
            WildPlace start = wood.Place(from), end = wood.Place(to);
            MapPoint p = PlaceAt(wood, start), q = PlaceAt(wood, end), a = FootOf(wood, start), b = FootOf(wood, end);
            if (wood.Plan.Picture == WildLand.StarChart) return Line(p, q, start.Mark == Wood.BossMark, end.Mark == Wood.BossMark);
            if (WildLand.BendOf(wood.Plan, (start.CellX, start.CellY), (end.CellX, end.CellY)) is (MapPoint C1, MapPoint C2) bend)
                return new Tunnel(p, a, bend.C1, bend.C2, b, q);
            float dx = b.X - a.X, dy = b.Y - a.Y, s = (from + to) % 2 == 1 ? Bend : -Bend;
            var c1 = new MapPoint(a.X + dx * 0.3f - dy * s, a.Y + dy * 0.3f + dx * s);
            var c2 = new MapPoint(a.X + dx * 0.7f + dy * s * BendBack, a.Y + dy * 0.7f - dx * s * BendBack);
            return new Tunnel(p, a, c1, c2, b, q);
        }

        /// <summary>
        /// The star chart joins its figures as constellations are joined: a straight line over their middles that stops short of
        /// each, and at the edge of the king's void.
        /// </summary>
        private const float StarUp = 16f, StarGap = 44f, VoidGap = 92f;

        private static Tunnel Line(MapPoint p, MapPoint q, bool fromBoss, bool toBoss)
        {
            float dx = q.X - p.X, dy = q.Y - p.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            MapPoint At(float d) => new MapPoint(p.X + dx / len * d, p.Y - StarUp + dy / len * d);
            float from = fromBoss ? VoidGap : StarGap, to = len - (toBoss ? VoidGap : StarGap);
            return new Tunnel(p, At(from), At(from + (to - from) / 3f), At(from + (to - from) * 2f / 3f), At(to), q);
        }
    }

    /// <summary>What lies on a shut path of the map, and where.</summary>
    public sealed class BlockPanel
    {
        public BlockPanel(WildShut shut, MapPoint at)
        {
            Shut = shut;
            At = at;
        }

        public WildShut Shut { get; }
        public MapPoint At { get; }
    }

    /// <summary>One line of 「この先の様子」: how the wood stands now, and what the player did that made it so.</summary>
    public sealed class SignRow
    {
        public SignRow(string text, string cause)
        {
            Text = text;
            Cause = cause;
        }

        public string Text { get; }
        public string Cause { get; }
    }

    /// <summary>One line of 「ここまでの道」: a place entered on this layer, what it held, and where it is.</summary>
    public sealed class WalkRow
    {
        public WalkRow(int nodeId, NodeKind kind, string text, string place)
        {
            NodeId = nodeId;
            Kind = kind;
            Text = text;
            Place = place;
        }

        public int NodeId { get; }
        public NodeKind Kind { get; }
        public string Text { get; }
        public string Place { get; }
    }

    /// <summary>The words of a wood. They say what leans which way, and never a number (2026-12-29 Koudai-san).</summary>
    public static class WildText
    {
        public const string SignHeading = "この先の様子", WalkHeading = "ここまでの道";

        public const string Hint = "矢印の方角か、印の付いた場所へ進めます。通った所へは日数を使わずに移れます。";

        /// <summary>The button (and the Z key) that changes the view, by the view it leads to.</summary>
        public const string SeeWhole = "全体を見る", SeeNear = "近くを見る";

        public const string DoorHint = "休める場所が見つかりました。どうするかを選んでください。";

        public const string DoorNote = "休める場所を見つけた。地図に書き残した";

        /// <summary>A rest an earlier walk found, not entered yet in this one.</summary>
        public const string KnownRestNote = "前に見つけた、休める場所";

        /// <summary>The way toward a place not seen yet.</summary>
        public const string WayNote = "まだ行ったことのない道。着くまで、何があるかは分からない";

        /// <summary>
        /// A scene of the wood a path leads to, one near enough to walk straight to, and one farther off. None tells that
        /// something is hidden in it.
        /// </summary>
        public const string SceneWayNote = "道が続いている。近くまで行ける";

        public static string SceneCutNote(Wood wood) => "道はないが、" + WildWords.Of(wood).Cut;

        public static string SceneFarNote(Wood wood) => WildWords.Of(wood).Land + "の中に見える景色。もう少し近づくと、直接行ける";

        /// <summary>From this many percent on a step strays easily; under <see cref="RareDrift"/> hardly.</summary>
        public const int LikelyDrift = 35;

        private const int RareDrift = 20;

        /// <summary>What a place's card says of straying on the way there, with the reason that weighs most.</summary>
        public static string DriftLine(Wood wood, WildDrift drift, bool open, bool compass)
        {
            string how = drift.Percent >= LikelyDrift ? "道をそれやすい" : drift.Percent < RareDrift ? "道をそれにくい" : "道をそれることがある";
            string why = drift.Percent < RareDrift ? (compass ? "竜骨の羅針が向きを示している" : open ? WildWords.Of(wood).Open : "行き先が見えている")
                : drift.Pulled ? "近くの景色に気を取られる" : WildWords.Of(wood).Deep;
            return how + "。" + why;
        }

        public static readonly SignRow LikelySign = new SignRow("ここからは、道をそれやすい", "近くの景色に気を取られる");

        public static SignRow MarkedSign(int steps) => new SignRow($"あと {steps} 回、道をそれない", "目印の紐を結びながら進んでいる");

        /// <summary>What a stray came of, so that the player can see why they are not where they meant to be.</summary>
        public static SignRow StraySign(Wood wood, Stray stray) => new SignRow(
            StrayLine(wood, stray),
            stray.Pulled ? $"「{MarkName(wood, stray.Landed)}」に引き寄せられた" : WildWords.Of(wood).Astray);

        public static string StrayLine(Wood wood, Stray stray) =>
            $"{Toward(wood, stray.From, stray.Meant)}へ進むつもりが、{Toward(wood, stray.From, stray.Landed)}へそれた";

        /// <summary>The way from one place to another, as one of the eight.</summary>
        public static string Toward(Wood wood, int from, int to)
        {
            WildPlace a = wood.Place(from), b = wood.Place(to);
            return (b.CellY < a.CellY ? "北" : b.CellY > a.CellY ? "南" : "") + (b.CellX > a.CellX ? "東" : b.CellX < a.CellX ? "西" : "");
        }

        /// <summary>The way into the boss's place, which can be felt from next door.</summary>
        public const string BossWayNote = "すぐ先に、大きな気配がある";

        /// <summary>A place an earlier walk entered; what it holds now is drawn anew.</summary>
        public static string RememberedNote(NodeKind before) =>
            before == NodeKind.Rest ? KnownRestNote : $"前に来たときは「{ExplorationText.KindLabel(before)}」だった。今は分からない";

        /// <summary>A place an earlier life met an event at, in a wood a fall has changed: the kind holds, the details do not.</summary>
        public static string SameEventNote(EventKind kind) => $"前に来たときは「{ExplorationText.EventName(kind)}」があった。中身は少し変わっている";

        /// <summary>The first sign of a wood a fall has changed, until the player has gone a step.</summary>
        public static SignRow ChangedSign(Wood wood) => new SignRow($"{WildWords.Of(wood).Land}の様子が、前と少し違う", "目を覚ますたびに、道と主のいる場所が変わる");

        public static string WayName(WildWay way) => way switch
        {
            WildWay.North => "北",
            WildWay.East => "東",
            WildWay.South => "南",
            WildWay.West => "西",
            _ => throw new ArgumentOutOfRangeException(nameof(way), way, null),
        };

        /// <summary>The way the boss lies from the entry, which is all the map tells of it until it is found.</summary>
        public static SignRow BossSign(Wood wood)
        {
            WildPlace boss = wood.Places[wood.Places.Count - 1], entry = wood.Places[0];
            int dx = boss.CellX - entry.CellX, dy = boss.CellY - entry.CellY;
            string ns = dy < 0 ? "北" : "南", ew = dx > 0 ? "東" : "西";
            string way = Math.Abs(dx) > 2 * Math.Abs(dy) ? ew : Math.Abs(dy) > 2 * Math.Abs(dx) ? ns : ns + ew;
            return new SignRow($"大きな気配が、{WildWords.Of(wood).Gate}から見て{way}のほうにある", WildWords.Of(wood).Lord);
        }

        /// <summary>A path that fell shut on this walk.</summary>
        public static SignRow ShutSign(Wood wood, PathShut shut)
        {
            WildWords words = WildWords.Of(wood);
            string way = shut.FromHere ? WayName(shut.Way) + "への道" : "通ってきた所の、" + WayName(shut.Way) + "への道";
            return shut.Block == WildBlock.Rocks
                ? new SignRow(way + "が、" + words.Rocks.Name + "でふさがれた", "重い宝箱を開けた音で、" + words.Rocks.Cause)
                : new SignRow(way + "が、" + words.Log.Name + "でふさがれた", "手ごわい敵が倒れて、" + words.Log.Cause);
        }

        /// <summary>The newest shut path first, then that the wood has changed since the last fall, then where the boss is until it is seen, then how the walk changed the wood.</summary>
        public static IReadOnlyList<SignRow> Signs(IReadOnlyList<WildStep> walk, IReadOnlyList<PathShut> shut, Wood wood, bool bossSeen, int layer = 1, bool legible = true)
        {
            var rows = new List<SignRow>();
            if (shut.Count > 0) rows.Add(ShutSign(wood, shut[shut.Count - 1]));
            if (wood.Shifts > 0 && walk.Count <= 1) rows.Add(ChangedSign(wood));
            if (!bossSeen) rows.Add(BossSign(wood));
            if (legible) rows.AddRange(WildRules.Signs(walk, layer).Select(sign => Row(WildWords.Of(wood), sign)));
            return rows;
        }

        private static SignRow Row(WildWords words, WildSign sign) => sign switch
        {
            WildSign.Calm => new SignRow("少し静かになった", "戦いが続いた。休める所や出来事に出会いやすい"),
            WildSign.Stirring => new SignRow(words.Stirring, "戦わずに進んだ。敵に出会いやすい"),
            WildSign.ChestHeard => new SignRow("手ごわい敵が近くにいる", $"重い宝箱を開けた音が、{words.Land}に響いた"),
            WildSign.HoundDown => new SignRow("草むらに、角のある獣の足跡が増えた", "獣を狩る走竜を倒した"),
            WildSign.MealShared => new SignRow("茸の小人が道を空けている", "差し出された食事を受けた"),
            WildSign.WaterNear => new SignRow("水場に生き物が集まっている", "泉の水に触れた"),
            _ => throw new ArgumentOutOfRangeException(nameof(sign), sign, null),
        };

        public const string TooDark = "暗くて、先の様子は見えない";

        /// <summary>What can be told of a place from next door: the part of the wood it lies in, and, once seen, that the path ends there.</summary>
        public static IReadOnlyList<string> Look(Wood wood, WildPlace place, bool seen)
        {
            WildWords words = WildWords.Of(wood);
            var lines = new List<string>
            {
                place.Quarter switch
                {
                    WildQuarter.West => words.West,
                    WildQuarter.East => words.East,
                    WildQuarter.South => words.South,
                    WildQuarter.Middle => words.Open,
                    _ => throw new ArgumentOutOfRangeException(nameof(place), place.Quarter, null),
                },
            };
            if (seen && place.DeadEnd) lines.Add("道はここで終わっている");
            return lines;
        }

        /// <summary>A landmark's name, which is the place's name.</summary>
        public static string MarkName(Wood wood, int nodeId) => WildWords.Of(wood).MarkName(wood.Place(nodeId));
    }

    /// <summary>The right panel of a wood (stage px inside the panel): the signs, a rule, and the last places walked.</summary>
    public static class WildSheet
    {
        public const float SignTextLine = 28f, SignCauseLine = 22f, SignGap = 8f, RuleGap = 10f, WalkRowH = 54f, WalkPicture = 46f;
        public const float SignH = SignTextLine + SignCauseLine + SignGap;

        private const float Heading = MapSheet.HeadingLine + MapSheet.HeadingGap;

        /// <summary>
        /// How many signs and walked places a panel <paramref name="panelH"/> high holds. The signs come first, but always
        /// leave the place walked last its row; the walk drops its oldest places.
        /// </summary>
        public static (int Signs, int Walk) Fit(float panelH, int signs, int walk)
        {
            float room = panelH - 2f * MapSheet.Pad - 2f * Heading - 2f * RuleGap;
            float keep = walk > 0 ? WalkRowH : 0f;
            int s = Math.Max(0, Math.Min(signs, (int)((room - keep) / SignH)));
            int w = Math.Max(0, Math.Min(walk, (int)((room - s * SignH) / WalkRowH)));
            return (s, w);
        }
    }
}
