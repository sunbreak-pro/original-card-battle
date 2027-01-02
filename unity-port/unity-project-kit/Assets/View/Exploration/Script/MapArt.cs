// A layer's map as a page of the journal (battle-visual-v1 §2.5): which pictures it takes from Resources, the inks
// of its paths, the sheet that says what each kind of room is, and
// where the small card beside a room opens. The pictures are optional: a view that does not find them all draws the
// chambers and tunnels in the layer's colours (StrataPalette). Every number the view draws is here or in WildLook.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DungeonCore;

namespace Exploration
{
    /// <summary>The pictures of one layer's map.</summary>
    public sealed class MapArt
    {
        /// <summary>The disc of clean paper under a room's drawing in the sheet: solid to 88 % of its radius, then clear.</summary>
        public const string DiscCss = "border-radius: 50%; background: radial-gradient(closest-side, #c8ba9c 88%, rgba(200,186,156,0));";

        /// <summary>The page's ink for the words that lie on the paper.</summary>
        public const string Ink = "#2a1c10";

        /// <summary>The dark line round amber, without which amber does not stand out on paper.</summary>
        public const string Edge = "#1c140c";

        private const string Root = "ExploreMap/journal-";

        /// <summary>The star chart of layer 7 is light on a dark sky; the other pages are ink on paper.</summary>
        private const int StarChart = 7;

        /// <summary>How many pictures a kind has, so a map full of fights does not repeat one picture. 未知 has none (HasRoom).</summary>
        private static readonly IReadOnlyDictionary<NodeKind, int> Variants = new Dictionary<NodeKind, int>
        {
            [NodeKind.Battle] = 4,
            [NodeKind.Elite] = 1,
            [NodeKind.Boss] = 1,
            [NodeKind.Rest] = 2,
            [NodeKind.Survey] = 1,
            [NodeKind.Event] = 2,
            [NodeKind.Trace] = 1,
            [NodeKind.Carving] = 1,
        };

        private MapArt(int layer) => Layer = layer;

        /// <summary>The painted map of a picture's number (LayerProfile.BackdropLayer), or null when there is none.</summary>
        public static MapArt ForLayer(int layer) => layer >= 1 && layer <= Lair.BackdropCount ? new MapArt(layer) : null;

        public int Layer { get; }

        public MapInks Inks => Layer == StarChart ? MapInks.Stars : MapInks.Paper;

        /// <summary>The land alone, over the whole stage and past the page's edge: the near view enlarges them (MapCamera). No landmark stands in them.</summary>
        public string Ground => Root + Layer + "/ground";

        /// <summary>
        /// What of the land's picture stands again at its left, where the whole view looks past it (MapCamera.Aside): the picture turned over, whose
        /// edge meets its own; the star chart instead shows its right end again, for turned over it would show a second ring.
        /// </summary>
        public bool Turned => Layer != StarChart;

        /// <summary>The open page round the trees, with a clear window where they show: it lies still over the map.</summary>
        public string Frame => Root + Layer + "/frame";

        /// <summary>A landmark or a scene (WildPlace.Mark) in full ink.</summary>
        public string Mark(int mark) => IsVoid(mark) ? Void : Root + Layer + "/mark-" + mark.ToString("00", CultureInfo.InvariantCulture);

        /// <summary>The same landmark large, LargeW x LargeH px, for the event that happens there. Optional: layer 1 alone has them, and <see cref="Mark"/> stands in.</summary>
        public string Large(int mark) => "ExploreMap/event-" + Layer + "/mark-" + mark.ToString("00", CultureInfo.InvariantCulture);

        public const float LargeW = 720f, LargeH = 640f;

        /// <summary>The same landmark, pale: it lies under the full ink, in the same frame.</summary>
        public string Pale(int mark) => IsVoid(mark) ? Void : Root + Layer + "/pale-" + mark.ToString("00", CultureInfo.InvariantCulture);

        /// <summary>Where the king waits on the star chart the stars are gone: one picture, shown from the start.</summary>
        private string Void => Root + Layer + "/void";

        private bool IsVoid(int mark) => Layer == StarChart && mark == Wood.BossMark;

        /// <summary>The void is a disc 164 px across in the middle of its picture's square, round the place itself.</summary>
        private const float VoidSide = 210f, VoidUp = 20f;

        /// <summary>A landmark's picture round a place whose foot is <paramref name="footDown"/> under its middle: its corner from that middle, and its side.</summary>
        public (float X, float Y, float Side) MarkBox(int mark, float footDown) => IsVoid(mark)
            ? (-VoidSide / 2f, -VoidSide / 2f - VoidUp, VoidSide)
            : (-WildLook.PictureFootX, footDown - WildLook.PictureFootY, WildLook.PictureSide);

        /// <summary>The sign over a landmark the player can go to.</summary>
        public string Select => Root + Layer + "/select";

        /// <summary>The arrow toward a place not seen yet.</summary>
        public string Way(WildWay way) => Root + Layer + "/way-" + way.ToString().ToLowerInvariant();

        /// <summary>The cairn on a place an earlier walk entered.</summary>
        public string Cairn => Root + Layer + "/cairn";

        /// <summary>What lies on a shut path.</summary>
        public string Block(WildBlock block) => Root + Layer + "/block-" + block.ToString().ToLowerInvariant();

        public static int VariantsOf(NodeKind kind) => Variants.TryGetValue(kind, out int n) ? n : 1;

        /// <summary>One picture of a kind's room (<paramref name="variant"/> from 0).</summary>
        public string Room(NodeKind kind, int variant) =>
            Root + Layer + "/room-" + kind.ToString().ToLowerInvariant() + "-" + (variant % VariantsOf(kind) + 1);

        /// <summary>Every picture the map may need: the view draws the painted map only when it has them all.</summary>
        public IEnumerable<string> All()
        {
            yield return Ground;
            yield return Frame;
            yield return Select;
            yield return Cairn;
            foreach (WildWay way in Enum.GetValues(typeof(WildWay))) yield return Way(way);
            foreach (WildBlock block in Enum.GetValues(typeof(WildBlock))) yield return Block(block);
            for (int mark = 0; mark < Wood.MarkCount; mark++)
            {
                yield return Mark(mark);
                if (!IsVoid(mark)) yield return Pale(mark);
            }
            foreach (KeyValuePair<NodeKind, int> v in Variants)
                for (int i = 0; i < v.Value; i++)
                    yield return Room(v.Key, i);
        }

        /// <summary>
        /// Which of its kind's pictures a room takes. It follows the place, not the rooms round it: what a place holds is
        /// drawn while the map is on screen, and the pictures already there must not change with it.
        /// </summary>
        public static int VariantAt(int nodeId, NodeKind kind) => nodeId % VariantsOf(kind);

        /// <summary>Whether a kind has drawings: a place not entered yet has none.</summary>
        public static bool HasRoom(NodeKind kind) => Variants.ContainsKey(kind);
    }

    /// <summary>
    /// The lines and words a map draws over its picture. A path is not drawn where the player cannot go yet, is a line where they
    /// walked, a thin broken one between two known places this walk has not joined, and amber dots with dark rims where they can go now.
    /// </summary>
    public sealed class MapInks
    {
        private MapInks() { }

        /// <summary>A path's line, and what lies under it: a clean band, or the dots' dark rims.</summary>
        public const string PathFar = "stroke: transparent; stroke-width: 2.6;", PathFarUnder = "stroke: transparent; stroke-width: 6.5;",
            PathLit = "stroke: #e8a84c; stroke-width: 5; stroke-dasharray: 1 13;", PathLitUnder = "stroke: #1c140c; stroke-width: 8; stroke-dasharray: 1 13;";

        public string PathWalked { get; init; }
        public string PathWalkedUnder { get; init; }
        public string PathKnown { get; init; }
        public string PathKnownUnder { get; init; }

        /// <summary>A branch the player may stray along, drawn while the card of the place they aim at is up. It is not amber, for amber is only where they can go.</summary>
        public string Branch { get; init; }
        public string BranchUnder { get; init; }

        /// <summary>An arrow's word (「北」), with the ground's colour round it.</summary>
        public string Word { get; init; }

        private static MapInks Of(string line, string faint, string band, string clear) => new MapInks
        {
            PathWalked = "stroke: " + line + "; stroke-width: 2.6; stroke-dasharray: none;",
            PathWalkedUnder = "stroke: " + band + "; stroke-width: 6.5; stroke-dasharray: none;",
            PathKnown = "stroke: " + faint + "; stroke-width: 2; stroke-dasharray: 5 5;",
            PathKnownUnder = "stroke: " + band + "; stroke-width: 5; stroke-dasharray: none;",
            Branch = "stroke: " + line + "; stroke-width: 3; stroke-dasharray: 1 7; stroke-linecap: round; fill: none;",
            BranchUnder = "stroke: " + band + "; stroke-width: 7; stroke-linecap: round; fill: none;",
            Word = "color: " + line + "; text-shadow: 0 0 5px " + clear + ", 0 0 3px " + clear + ";",
        };

        /// <summary>Ink over clean paper, and starlight over the sky (the pictures' own colours).</summary>
        public static readonly MapInks Paper = Of(MapArt.Ink, "rgba(42,28,16,.6)", "rgba(230,220,194,.9)", "#e6dcc2"),
            Stars = Of("#f6eed8", "rgba(246,238,216,.6)", "rgba(23,19,15,.9)", "#17130f");
    }

    /// <summary>One line of the sheet on the map's right: a kind of room this layer has, and what waits in it.</summary>
    public sealed class KindRow
    {
        public KindRow(NodeKind kind)
        {
            Kind = kind;
            Name = ExplorationText.KindLabel(kind);
            Note = ExplorationText.KindNote(kind);
        }

        public NodeKind Kind { get; }
        public string Name { get; }
        public string Note { get; }

        /// <summary>The kinds in the order the sheet lists them: the fights first, then what helps, then the rare ones.</summary>
        private static readonly NodeKind[] Order =
        {
            NodeKind.Battle, NodeKind.Elite, NodeKind.Boss, NodeKind.Rest, NodeKind.Event, NodeKind.Survey, NodeKind.Trace, NodeKind.Carving,
        };

        /// <summary>A row for each kind the map holds.</summary>
        public static IReadOnlyList<KindRow> For(IEnumerable<NodePanel> nodes)
        {
            var kinds = new HashSet<NodeKind>(nodes.Select(n => n.Kind));
            return Order.Where(kinds.Contains).Select(k => new KindRow(k)).ToList();
        }
    }

    /// <summary>The sheet's sizes (stage px, inside the right panel's box) and the card beside a room.</summary>
    public static class MapSheet
    {
        public const float Pad = 24f, HeadingSize = 22f, HeadingLine = 30f, HeadingGap = 12f;
        public const float NameSize = 20f, NameLine = 26f, NoteSize = 16f, NoteLine = 22f;
        public const float PictureW = 72f, PictureGap = 16f, Icon = 26f, IconGap = 10f;
        public const float FootLine = 24f, FootGap = 10f;

        /// <summary>A row is never taller than this, nor lower than its two lines of words.</summary>
        public const float RowMax = 78f, RowMin = NameLine + NoteLine;

        /// <summary>A row's height when <paramref name="rows"/> of them share the panel's height.</summary>
        public static float RowHeight(float panelH, int rows)
        {
            float room = panelH - 2f * Pad - HeadingLine - HeadingGap - FootGap - FootLine;
            return rows <= 0 ? RowMax : Math.Max(RowMin, Math.Min(RowMax, room / rows));
        }

        /// <summary>The card beside a room: its width, its padding, the room between it and the hollow.</summary>
        public const float CardW = 348f, CardPad = 22f, CardGap = 26f, CardEdge = 8f;

        /// <summary>What covering a whole thing costs a card, and what a px of distance from its own box does.</summary>
        public const float KeepClear = 10000f, WalkBackCost = 60f, OtherRoomCost = 25f, DepthCost = 100f, PanelCost = 100f, CarriedCost = 1000f;
        private const float DistanceCost = 0.15f, Margin = 8f, Step = 12f;

        /// <summary>
        /// What the card of room <paramref name="own"/> (-1: a layer's card) must not or should rather not cover: never its
        /// own room, the room under the player or one the player can go to next; the carried items only when those rooms
        /// leave no other place. The sheet ends at <paramref name="panelBottom"/> (it gives way when the items take more lines).
        /// </summary>
        public static List<CardObstacle> Obstacles(ExplorationScreen screen, int own, float panelBottom, MapView view)
        {
            var list = new List<CardObstacle>();
            foreach (NodePanel n in screen.Nodes)
            {
                if (!n.Seen && !n.Way.HasValue) continue;
                float cost = n.Id == own || n.Standing == NodeStanding.Current || n.Standing == NodeStanding.Reachable ? KeepClear
                    : n.Standing == NodeStanding.Revisit ? WalkBackCost : OtherRoomCost;
                MapPoint at = view.ToStage(MapLayout.AreaCentreX + MapLayout.OffsetX(n.SpotX), MapLayout.AreaCentreY + MapLayout.OffsetY(n.SpotY));
                list.Add(new CardObstacle(at.X, at.Y, screen.Strata.Width(n.Kind) * view.Scale, screen.Strata.Height(n.Kind) * view.Scale, cost));
            }
            if (screen.Camp != null)
            {
                MapPoint at = view.ToStage(screen.Camp.At.X, screen.Camp.At.Y + CampNameH / 2f);
                list.Add(new CardObstacle(at.X, at.Y, WildLook.CampSide * view.Scale, (WildLook.CampSide + CampNameH) * view.Scale, KeepClear));
            }
            // the branches of a place that may be strayed from are read together with its card
            NodePanel aimed = own < 0 ? null : screen.Node(own);
            if (aimed != null)
                foreach (Tunnel t in aimed.Branches)
                {
                    MapPoint a = view.ToStage(t.Start.X, t.Start.Y), b = view.ToStage(t.End.X, t.End.Y);
                    list.Add(Between(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y), KeepClear));
                }
            float right = StageW - CardEdge, bottom = StrataLayout.StageBottom;
            if (screen.Signs != null) return list;   // a wood's page has no panel beside it
            list.Add(Between(StrataLayout.DetailLeft, PanelTop, right, panelBottom, PanelCost));
            list.Add(Between(StrataLayout.DetailLeft, panelBottom, right, bottom, CarriedCost));
            if (!screen.ShowsDepths) return list;
            float depthBottom = StrataLayout.DepthMiddle(screen.Depths, screen.Depths.Count) + StrataLayout.DepthCellH / 2f;
            list.Add(Between(StrataLayout.DepthX, StrataLayout.DepthY, StrataLayout.DepthX + StrataLayout.DepthW, depthBottom, DepthCost));
            return list;
        }

        /// <summary>
        /// The top-left corner of a card <paramref name="w"/> × <paramref name="h"/> for a box centred on (x, y): the
        /// place that covers the least of <paramref name="obstacles"/>, near the box and to its right where that is as
        /// good. It may lie over the sheet, which the card's own words stand in for, and stays between the band and the foot.
        /// </summary>
        public static MapPoint CardAt(float x, float y, float boxW, float boxH, float w, float h, IReadOnlyList<CardObstacle> obstacles)
        {
            float top = StrataLayout.StageTop + CardEdge, bottom = Math.Max(top, StrataLayout.StageBottom - CardEdge - h);
            float right = StageW - CardEdge - w;
            float besideR = x + boxW / 2f + CardGap, besideL = x - boxW / 2f - CardGap - w;
            float level = Math.Max(top, Math.Min(bottom, y - h / 2f));
            float best = float.PositiveInfinity, bestX = besideR, bestY = level;

            void Try(float left, float at)
            {
                if (left < CardEdge || left > right) return;
                float gapX = Math.Max(0f, Math.Max(left - (x + boxW / 2f), x - boxW / 2f - (left + w)));
                float gapY = Math.Max(0f, Math.Max(at - (y + boxH / 2f), y - boxH / 2f - (at + h)));
                float cost = DistanceCost * (Math.Abs(gapX - CardGap) + gapY + 0.1f * Math.Abs(at - level)) + (left < x ? 1f : 0f);
                for (int i = 0; i < obstacles.Count && cost < best; i++) cost += obstacles[i].CostUnder(left, at, w, h, Margin);
                if (cost >= best) return;
                best = cost;
                bestX = left;
                bestY = at;
            }

            Try(besideR, level);
            Try(besideL, level);
            for (float at = top; at <= bottom; at += Step)
                for (float left = CardEdge; left <= right; left += Step)
                    Try(left, at);
            return new MapPoint(bestX, bestY);
        }

        private static CardObstacle Between(float left, float top, float right, float bottom, float cost) =>
            new CardObstacle((left + right) / 2f, (top + bottom) / 2f, right - left, bottom - top, cost);

        /// <summary>The camp's name under its mark.</summary>
        private const float CampNameH = 22f;

        private const float StageW = 1920f, PanelTop = 112f;
    }

    /// <summary>A box on the stage that a card should not cover, and what covering all of it costs.</summary>
    public readonly struct CardObstacle
    {
        public CardObstacle(float centreX, float centreY, float w, float h, float cost)
        {
            CentreX = centreX;
            CentreY = centreY;
            W = w;
            H = h;
            Cost = cost;
        }

        public float CentreX { get; }
        public float CentreY { get; }
        public float W { get; }
        public float H { get; }
        public float Cost { get; }

        /// <summary>The cost of a card at (left, top): the share of this box, grown by <paramref name="margin"/>, that it covers.</summary>
        public float CostUnder(float left, float top, float w, float h, float margin)
        {
            float hw = W / 2f + margin, hh = H / 2f + margin;
            float ox = Math.Min(left + w, CentreX + hw) - Math.Max(left, CentreX - hw);
            float oy = Math.Min(top + h, CentreY + hh) - Math.Max(top, CentreY - hh);
            return ox <= 0f || oy <= 0f ? 0f : Cost * ox * oy / (4f * hw * hh);
        }
    }
}
