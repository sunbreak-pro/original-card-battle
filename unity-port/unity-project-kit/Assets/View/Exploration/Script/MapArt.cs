// The painted map of a layer drawn as the rock's cross-section (battle-visual-v1 §2.5): which pictures it takes from
// Resources, where they lie, how a room's or a tunnel's standing tints them, the sheet that says what each kind of room
// is, and where the small card beside a room opens. The pictures are optional: a view that does not find them all draws
// the chambers and tunnels in the layer's colours (StrataPalette) as before. Every number the view draws is here.
using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCore;

namespace Exploration
{
    /// <summary>A straight multiplier of a picture's sRGB colours (1, 1, 1 = as painted).</summary>
    public readonly struct ArtTint
    {
        public ArtTint(float r, float g, float b)
        {
            R = r;
            G = g;
            B = b;
        }

        public float R { get; }
        public float G { get; }
        public float B { get; }

        public float Mean => (R + G + B) / 3f;
    }

    /// <summary>One cross-line of a tunnel's ribbon: the soft outer edge, the solid part, the soft outer edge (stage px).</summary>
    public readonly struct RibbonRow
    {
        public RibbonRow(MapPoint outerA, MapPoint innerA, MapPoint innerB, MapPoint outerB)
        {
            OuterA = outerA;
            InnerA = innerA;
            InnerB = innerB;
            OuterB = outerB;
        }

        public MapPoint OuterA { get; }
        public MapPoint InnerA { get; }
        public MapPoint InnerB { get; }
        public MapPoint OuterB { get; }
    }

    /// <summary>The pictures of one layer's map.</summary>
    public sealed class MapArt
    {
        /// <summary>
        /// The room's hollow inside its picture, as a share of the picture's width and height: the rest is the rock and
        /// the roots painted round the hollow, which fade out over the ground.
        /// </summary>
        public const float HollowShare = 0.76f;

        /// <summary>A tunnel's picture is this much wider than its line, so the painted passage reads as a way to walk.</summary>
        public const float TunnelScale = 1.5f;

        /// <summary>The dark lip of rock round a tunnel, and how softly both fade (px at full size, scaled with the chamber).</summary>
        public const float LipWidth = 7f, LipSoftness = 9f, TunnelSoftness = 3f;

        /// <summary>The lip's strength.</summary>
        public const float LipAlpha = 0.72f;

        private const string Root = "ExploreMap/layer-";

        /// <summary>The layers whose map is painted.</summary>
        private static readonly int[] Painted = { 1 };

        /// <summary>How many pictures a kind has, so a map full of fights does not repeat one picture.</summary>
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

        /// <summary>The painted map of a layer, or null for a layer drawn without pictures.</summary>
        public static MapArt ForLayer(int layer) => Array.IndexOf(Painted, layer) >= 0 ? new MapArt(layer) : null;

        public int Layer { get; }

        /// <summary>The rock the map is cut into, over the whole stage.</summary>
        public string Ground => Root + Layer + "/ground";

        /// <summary>The floor of the tunnels, over the whole stage: a tunnel shows the part of it that it runs over.</summary>
        public string Passage => Root + Layer + "/passage";

        public static int VariantsOf(NodeKind kind) => Variants.TryGetValue(kind, out int n) ? n : 1;

        /// <summary>One picture of a kind's room (<paramref name="variant"/> from 0).</summary>
        public string Room(NodeKind kind, int variant) =>
            Root + Layer + "/room-" + kind.ToString().ToLowerInvariant() + "-" + (variant % VariantsOf(kind) + 1);

        /// <summary>Every picture the map may need: the view draws the painted map only when it has them all.</summary>
        public IEnumerable<string> All()
        {
            yield return Ground;
            yield return Passage;
            foreach (KeyValuePair<NodeKind, int> v in Variants)
                for (int i = 0; i < v.Value; i++)
                    yield return Room(v.Key, i);
        }

        /// <summary>
        /// Which picture each room takes: the kind's pictures in turn, from the top row down, so neighbours of one kind
        /// differ and the same map looks the same on every visit.
        /// </summary>
        public static IReadOnlyDictionary<int, int> Assign(IEnumerable<NodePanel> nodes)
        {
            var next = new Dictionary<NodeKind, int>();
            var picked = new Dictionary<int, int>();
            foreach (NodePanel n in nodes.OrderBy(n => n.Row).ThenBy(n => n.Column))
            {
                next.TryGetValue(n.Kind, out int at);
                picked[n.Id] = at % VariantsOf(n.Kind);
                next[n.Kind] = at + 1;
            }
            return picked;
        }

        /// <summary>The picture's box for a hollow of w × h: wider by the rock painted round it.</summary>
        public static (float W, float H) RoomBox(float w, float h) => (w / HollowShare, h / HollowShare);

        /// <summary>A room as it stands for the player: lit where they are and can go, dimmer once walked, dark and cold far off.</summary>
        public static ArtTint RoomTint(NodeStanding standing)
        {
            switch (standing)
            {
                case NodeStanding.Current:
                case NodeStanding.Reachable:
                    return new ArtTint(1f, 1f, 1f);
                case NodeStanding.Revisit:
                    return new ArtTint(0.8f, 0.82f, 0.8f);
                case NodeStanding.Resolved:
                    return new ArtTint(0.62f, 0.65f, 0.64f);
                default:
                    return new ArtTint(0.44f, 0.5f, 0.54f);
            }
        }

        /// <summary>A tunnel: open from where the player stands, walked, or neither.</summary>
        public static ArtTint TunnelTint(bool lit, bool walked) =>
            lit ? new ArtTint(1f, 1f, 1f) : walked ? new ArtTint(0.66f, 0.68f, 0.64f) : new ArtTint(0.36f, 0.41f, 0.43f);

        /// <summary>The kind's mark on a painted room: a small disc on the hollow's lower left, so the picture stays clear.</summary>
        public static (float X, float Y, float Size, float Icon) Badge(float w, float h)
        {
            float size = Math.Max(26f, h * 0.4f);
            return (w * 0.13f - size / 2f, h * 0.84f - size / 2f, size, size * 0.68f);
        }

        /// <summary>
        /// A tunnel as a ribbon: rows across the curve from its upper end to <paramref name="share"/> of its length,
        /// <paramref name="width"/> px solid and <paramref name="soft"/> px fading on each side.
        /// </summary>
        public static IReadOnlyList<RibbonRow> Ribbon(Tunnel t, float width, float soft, float share = 1f)
        {
            if (t == null) throw new ArgumentNullException(nameof(t));
            const int steps = 32;
            var rows = new List<RibbonRow>();
            float length = t.Length * Tunnel.Clamp01(share);
            if (length <= 0f) return rows;
            float half = width / 2f, outer = half + soft;
            const float d = 1f;
            for (int i = 0; i <= steps; i++)
            {
                float at = length * i / steps;
                MapPoint p = t.AlongCurve(at), a = t.AlongCurve(at - d), b = t.AlongCurve(at + d);
                float dx = b.X - a.X, dy = b.Y - a.Y;
                float n = (float)Math.Sqrt(dx * dx + dy * dy);
                // the normal, to the left of the way down
                float nx = n > 0f ? dy / n : 1f, ny = n > 0f ? -dx / n : 0f;
                rows.Add(new RibbonRow(
                    new MapPoint(p.X + nx * outer, p.Y + ny * outer), new MapPoint(p.X + nx * half, p.Y + ny * half),
                    new MapPoint(p.X - nx * half, p.Y - ny * half), new MapPoint(p.X - nx * outer, p.Y - ny * outer)));
            }
            return rows;
        }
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
        public const float PictureW = 104f, PictureGap = 16f, Icon = 26f, IconGap = 10f;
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
        public const float CardW = 348f, CardPad = 16f, CardGap = 26f, CardEdge = 8f;

        /// <summary>What covering a whole thing costs a card, and what a px of distance from its own box does.</summary>
        public const float KeepClear = 10000f, WalkBackCost = 60f, OtherRoomCost = 25f, DepthCost = 100f, PanelCost = 100f, CarriedCost = 1000f;
        private const float DistanceCost = 0.15f, Margin = 8f, Step = 12f;

        /// <summary>
        /// What the card of room <paramref name="own"/> (-1: a layer's card) must not or should rather not cover: never its
        /// own room, the room under the player or one the player can go to next; the carried items only when those rooms
        /// leave no other place. The sheet ends at <paramref name="panelBottom"/> (it gives way when the items take more lines).
        /// </summary>
        public static List<CardObstacle> Obstacles(ExplorationScreen screen, int own, float panelBottom)
        {
            var list = new List<CardObstacle>();
            foreach (NodePanel n in screen.Nodes)
            {
                float cost = n.Id == own || n.Standing == NodeStanding.Current || n.Standing == NodeStanding.Reachable ? KeepClear
                    : n.Standing == NodeStanding.Revisit ? WalkBackCost : OtherRoomCost;
                list.Add(new CardObstacle(MapLayout.AreaCentreX + MapLayout.OffsetX(n.X), MapLayout.AreaCentreY + MapLayout.OffsetY(n.Y),
                    screen.Strata.Width(n.Kind), screen.Strata.Height(n.Kind), cost));
            }
            float right = StageW - CardEdge, bottom = StrataLayout.StageBottom;
            list.Add(Between(StrataLayout.DetailLeft, PanelTop, right, panelBottom, PanelCost));
            list.Add(Between(StrataLayout.DetailLeft, panelBottom, right, bottom, CarriedCost));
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
