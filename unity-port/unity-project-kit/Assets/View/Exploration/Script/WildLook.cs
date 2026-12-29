// How the first layer's fixed map (DungeonCore.WildMap) lies on its picture: the trees cover the
// whole page, and a place is one landmark painted among them (a well, a statue …), which says nothing of what waits
// there (2026-12-29 Koudai-san). A place the player can enter lights up, and only the paths walked or open are drawn.
// The picture was laid from these same numbers: moving one here needs the ground painted again.
using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCore;

namespace Exploration
{
    public static class WildLook
    {
        /// <summary>The centre of each place, in stage px, by the place's id: scattered, never on lines (2026-12-29 Koudai-san).</summary>
        private static readonly MapPoint[] FirstLayer =
        {
            new MapPoint(652f, 212f),
            new MapPoint(366f, 232f), new MapPoint(1000f, 205f),
            new MapPoint(152f, 322f), new MapPoint(500f, 350f), new MapPoint(826f, 322f), new MapPoint(1212f, 262f),
            new MapPoint(104f, 482f), new MapPoint(286f, 466f), new MapPoint(676f, 528f), new MapPoint(1072f, 418f), new MapPoint(1238f, 446f),
            new MapPoint(212f, 640f), new MapPoint(462f, 644f), new MapPoint(1046f, 694f), new MapPoint(866f, 640f),
            new MapPoint(104f, 800f), new MapPoint(420f, 838f), new MapPoint(908f, 848f), new MapPoint(1236f, 822f),
            new MapPoint(664f, 846f),
        };

        /// <summary>What stands at each place, by the place's id: its word (WildText.MarkName). Its picture goes by the id (MapArt.Mark).</summary>
        private static readonly string[] Marks =
        {
            "gate", "well", "wolf", "stump", "spiral", "rock", "tower", "ring", "shrine", "grave", "arms",
            "cart", "camp", "log", "owl", "roofed-well", "fountain", "stones", "pond", "cave", "boss",
        };

        /// <summary>How far a path bends off the straight line, as a share of its length; neighbours bend opposite ways.</summary>
        private const float Bend = 0.16f, BendBack = 0.8f;

        /// <summary>A chamber's height when the pictures are missing and the places are drawn in the layer's colours.</summary>
        public const float RoomH = 64f;

        /// <summary>How far over a place's centre the walker stands: clear of the landmark's top.</summary>
        public const float WalkerUp = 84f;

        /// <summary>The landmark's foot under the place's centre; the boss's gate is taller.</summary>
        public static float FootDown(NodeKind kind) => kind == NodeKind.Boss ? 34f : 24f;

        /// <summary>The side of the pointer's target round a landmark.</summary>
        public static float Target(NodeKind kind) => kind == NodeKind.Boss ? 124f : 104f;

        /// <summary>A landmark's picture is a square of this side, its foot at (PictureFootX, PictureFootY).</summary>
        public const float PictureSide = 144f, PictureFootX = 72f, PictureFootY = 122f;

        /// <summary>The light of a place the player can enter (or stands in): the halo's box and the ring at the foot.</summary>
        public const float HaloW = 176f, HaloH = 174f, HaloUp = 32f, RingW = 104f, RingH = 30f, RingBorder = 3f, RingEdge = 2f;

        /// <summary>The mark of what a walked place held: a disc at the landmark's lower right, from its foot.</summary>
        public const float BadgeX = 24f, BadgeUp = 18f, BadgeSide = 34f, BadgeIcon = 22f;

        private static readonly IReadOnlyDictionary<(int, int), Tunnel> FirstLayerPaths = Paths(WildMap.Of(1, 0));

        public static MapPoint PlaceAt(int layer, int id)
        {
            if (!WildMap.Has(layer)) throw new ArgumentOutOfRangeException(nameof(layer), layer, "the layer has no fixed map");
            return FirstLayer[id];
        }

        public static string MarkAt(int layer, int id)
        {
            if (!WildMap.Has(layer)) throw new ArgumentOutOfRangeException(nameof(layer), layer, "the layer has no fixed map");
            return Marks[id];
        }

        /// <summary>The path from a place down to the next one, from foot to foot; null when no path joins them.</summary>
        public static Tunnel Path(int layer, int from, int to) =>
            WildMap.Has(layer) && FirstLayerPaths.TryGetValue((from, to), out Tunnel path) ? path : null;

        private static IReadOnlyDictionary<(int, int), Tunnel> Paths(LayerMap map)
        {
            var paths = new Dictionary<(int, int), Tunnel>();
            foreach (MapNode node in map.Nodes)
                foreach (int to in map.Successors(node.Id))
                {
                    MapPoint from = FirstLayer[node.Id], down = FirstLayer[to];
                    var a = new MapPoint(from.X, from.Y + FootDown(node.Kind));
                    var b = new MapPoint(down.X, down.Y + FootDown(map.Node(to).Kind));
                    float dx = b.X - a.X, dy = b.Y - a.Y, s = paths.Count % 2 == 1 ? Bend : -Bend;
                    var c1 = new MapPoint(a.X + dx * 0.3f - dy * s, a.Y + dy * 0.3f + dx * s);
                    var c2 = new MapPoint(a.X + dx * 0.7f + dy * s * BendBack, a.Y + dy * 0.7f - dx * s * BendBack);
                    paths[(node.Id, to)] = new Tunnel(from, a, c1, c2, b, down);
                }
            return paths;
        }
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

    /// <summary>The words of a fixed map. They say what leans which way, and never a number (2026-12-29 Koudai-san).</summary>
    public static class WildText
    {
        public const string SignHeading = "この先の様子", WalkHeading = "ここまでの道";

        public const string Hint = "光っている場所へ進めます。通った所へは日数を使わずに移れます。";

        public const string DoorHint = "休める場所が見つかりました。休むか、訓練するかを選んでください。";

        public const string DoorNote = "休める場所を見つけた";

        public const string FarNote = "まだ遠くて、様子が分からない";

        private static readonly SignRow Quiet = new SignRow("変わった様子はない", "進んだ道と出来事で、この先に出会うものが変わる");

        public static IReadOnlyList<SignRow> Signs(IReadOnlyList<WildStep> walk)
        {
            List<SignRow> rows = WildRules.Signs(walk).Select(Row).ToList();
            if (rows.Count == 0) rows.Add(Quiet);
            return rows;
        }

        private static SignRow Row(WildSign sign) => sign switch
        {
            WildSign.Calm => new SignRow("少し静かになった", "戦いが続いた。休める所や出来事に出会いやすい"),
            WildSign.Stirring => new SignRow("獣の気配が濃い", "戦わずに進んだ。敵に出会いやすい"),
            WildSign.ChestHeard => new SignRow("手ごわい敵が近くにいる", "重い宝箱を開けた音が、森に響いた"),
            WildSign.HoundDown => new SignRow("草むらに、角のある獣の足跡が増えた", "獣を狩る走竜を倒した"),
            WildSign.MealShared => new SignRow("茸の小人が道を空けている", "差し出された食事を受けた"),
            WildSign.WaterNear => new SignRow("水場に生き物が集まっている", "泉の水に触れた"),
            _ => throw new ArgumentOutOfRangeException(nameof(sign), sign, null),
        };

        /// <summary>What can be seen of a place from next door: the part of the wood it lies in, and a path that ends there.</summary>
        public static IReadOnlyList<string> Look(WildPlace place)
        {
            var lines = new List<string>
            {
                place.Quarter switch
                {
                    WildQuarter.West => "茸が多い。食べ物の匂いがする",
                    WildQuarter.East => "針葉樹が続く。古い武具が落ちている",
                    WildQuarter.South => "水の音がする",
                    WildQuarter.Middle => "木がまばらで、見通しがよい",
                    _ => throw new ArgumentOutOfRangeException(nameof(place), place.Quarter, null),
                },
            };
            if (place.DeadEnd) lines.Add("道はここで終わっている");
            return lines;
        }

        /// <summary>A landmark's name, which is the place's name.</summary>
        public static string MarkName(string mark) => mark switch
        {
            "gate" => "入口の門",
            "well" => "古い井戸",
            "wolf" => "狼の石像",
            "stump" => "茸の生えた切り株",
            "spiral" => "渦の彫られた立石",
            "rock" => "割れた大岩",
            "tower" => "古い塔",
            "ring" => "茸の輪",
            "shrine" => "大木の祠",
            "grave" => "墓標",
            "arms" => "突き立った剣",
            "cart" => "壊れた荷車",
            "camp" => "誰かの天幕",
            "log" => "茸の生えた倒木",
            "owl" => "梟の石像",
            "roofed-well" => "屋根つきの井戸",
            "fountain" => "獣の口の水場",
            "stones" => "三つの立石",
            "pond" => "岩に囲まれた池",
            "cave" => "岩の洞",
            "boss" => "角の門",
            _ => throw new ArgumentOutOfRangeException(nameof(mark), mark, null),
        };
    }

    /// <summary>The right panel of a fixed map (stage px inside the panel): the signs, a rule, and the last places walked.</summary>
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
