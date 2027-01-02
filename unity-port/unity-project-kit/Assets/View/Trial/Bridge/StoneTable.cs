// 灯の石板's screen: the words of its marks and where they stand (dungeon_exploration_v4.md §3.6). The places are the page's the
// stone was drawn with (the project's lantern/slab/src/page.html): one band fills the window, the lower ones under it. The
// costs and the effects are InheritanceCore's LanternStone; Trial.Meta's StoneView draws this.
using System.Collections.Generic;
using System.Linq;
using InheritanceCore;

namespace Trial.Bridge
{
    public readonly struct StoneMark
    {
        public StoneMark(string name, string title, string before, string after)
        {
            Name = name;
            Title = title;
            Before = before;
            After = after;
        }

        /// <summary>Beside the mark.</summary>
        public string Name { get; }

        /// <summary>On the panel, with what was and what will be.</summary>
        public string Title { get; }
        public string Before { get; }
        public string After { get; }
    }

    public sealed class StoneColumnText
    {
        public StoneColumnText(string name, string note, IReadOnlyList<StoneMark> marks)
        {
            Name = name;
            Note = note;
            Marks = marks;
        }

        public string Name { get; }
        public string Note { get; }
        public IReadOnlyList<StoneMark> Marks { get; }
    }

    public readonly struct StoneBand
    {
        public StoneBand(string name, string note)
        {
            Name = name;
            Note = note;
        }

        public string Name { get; }

        /// <summary>When its marks may be lit.</summary>
        public string Note { get; }
    }

    public static class StoneTable
    {
        private static readonly StoneBand[] BandTexts =
        {
            new StoneBand("1層", "はじめからともせます"),
            new StoneBand("2層", "第1層のボスの火種を納めるとともせます"),
            new StoneBand("3〜4層", "第2層のボスの火種を納めるとともせます"),
            new StoneBand("5層から", "第4層のボスの火種を納めるとともせます"),
        };

        private static readonly StoneColumnText[] ColumnTexts =
        {
            new StoneColumnText("器", "ランタンに入る灯と、戦いに持っていける技が増えます。", new[]
            {
                new StoneMark("5つまで", "灯を5つまで持てる", "3つまで", "5つまで"),
                new StoneMark("技の枠 7個", "戦いに持っていける技が7個になる", "6個", "7個"),
                new StoneMark("7つまで", "灯を7つまで持てる", "5つまで", "7つまで"),
                new StoneMark("技の枠 8個", "戦いに持っていける技が8個になる", "7個", "8個"),
                new StoneMark("技を1つ残す", "倒れても、見つけた技を1つ引き継ぐ", "引き継がない", "1つ"),
                new StoneMark("技の枠 9個", "戦いに持っていける技が9個になる", "8個", "9個"),
                new StoneMark("12まで", "灯を12まで持てる", "7つまで", "12まで"),
                new StoneMark("技の枠 10個", "戦いに持っていける技が10個になる", "9個", "10個"),
                new StoneMark("技を2つ残す", "倒れても、見つけた技を2つ引き継ぐ", "1つ", "2つ"),
                new StoneMark("技の枠 11個", "戦いに持っていける技が11個になる", "10個", "11個"),
                new StoneMark("20まで", "灯を20まで持てる", "12まで", "20まで"),
                new StoneMark("技の枠 12個", "戦いに持っていける技が12個になる", "11個", "12個"),
                new StoneMark("勝つと灯が2つ", "ふつうの戦いでたまる灯が2つ", "1つ", "2つ"),
                new StoneMark("いくつでも", "灯をいくつでも持てる", "20まで", "上限なし"),
            }),
            new StoneColumnText("明るさ", "夜に灯をともしている間だけ働きます。昼には働かず、昼より多くは見えません。", new[]
            {
                new StoneMark("隣の景色", "隣の景色が見える", "様子だけ", "隣の景色も"),
                new StoneMark("行き止まり", "行き止まりが分かる", "分からない", "昼と同じ"),
                new StoneMark("道をそれない", "道のそれやすさが昼と同じ", "夜は昼の2倍", "昼と同じ"),
                new StoneMark("2マスの景色", "2マス先の景色まで見える", "隣まで", "2マス先まで"),
                new StoneMark("2回動くまで", "1つの灯で2回動ける", "1回動くまで", "2回動くまで"),
                new StoneMark("景色へ直行", "見えた景色へまっすぐ進める", "夜はできない", "昼と同じ"),
                new StoneMark("3マスの景色", "3マス先の景色まで見える", "2マス先まで", "3マス先まで"),
                new StoneMark("ボスの気配", "ボスのいる方角が分かる", "夜は分からない", "昼と同じ"),
                new StoneMark("朝まで", "1つの灯が朝まで消えない", "2回動くまで", "朝まで"),
                new StoneMark("精鋭を減らす", "精鋭の出やすさが昼と同じ", "夜は多い", "昼と同じ"),
                new StoneMark("全部の景色", "すべての景色が見える", "3マス先まで", "昼と同じ"),
                new StoneMark("群れを減らす", "群れの出やすさが昼と同じ", "夜は多い", "昼と同じ"),
                new StoneMark("戦いを減らす", "戦いの出やすさが昼と同じ", "夜は多い", "昼と同じ"),
                new StoneMark("灯1つおまけ", "夜の始まりに、灯を使わず1度ともる", "灯を1つ使う", "毎晩1度は使わない"),
            }),
            new StoneColumnText("命脈", "倒れても減らない、体の力です。", new[]
            {
                new StoneMark("最大HP +5", "最大HPが5増える", "50", "55"),
                new StoneMark("最大HP +5", "最大HPが5増える", "55", "60"),
                new StoneMark("スタミナ +1", "最大スタミナが1増える", "10", "11"),
                new StoneMark("最大HP +5", "最大HPが5増える", "60", "65"),
                new StoneMark("最大HP +5", "最大HPが5増える", "65", "70"),
                new StoneMark("スタミナ +1", "最大スタミナが1増える", "11", "12"),
                new StoneMark("最大HP +5", "最大HPが5増える", "70", "75"),
                new StoneMark("最大HP +5", "最大HPが5増える", "75", "80"),
                new StoneMark("最大HP +5", "最大HPが5増える", "80", "85"),
                new StoneMark("スタミナ +1", "最大スタミナが1増える", "12", "13"),
                new StoneMark("最大HP +5", "最大HPが5増える", "85", "90"),
                new StoneMark("最大HP +5", "最大HPが5増える", "90", "95"),
                new StoneMark("最大HP +5", "最大HPが5増える", "95", "100"),
                new StoneMark("スタミナ +1", "最大スタミナが1増える", "13", "14"),
            }),
            new StoneColumnText("戦意", "戦闘の中だけで働く力です。どの流派でも働きます。", new[]
            {
                new StoneMark("始めにGuard 5", "戦いの始めにGuard 5", "Guard 0", "Guard 5"),
                new StoneMark("勝つとHP +2", "戦いに勝つとHPが2戻る", "戻らない", "2戻る"),
                new StoneMark("初撃 5", "戦いで最初の攻撃の威力が5増える", "そのまま", "+5"),
                new StoneMark("始めにGuard 10", "戦いの始めにGuard 10", "Guard 5", "Guard 10"),
                new StoneMark("勝つとHP +4", "戦いに勝つとHPが4戻る", "2戻る", "4戻る"),
                new StoneMark("始スタミナ +1", "戦いの始めのスタミナ +1", "そのまま", "+1"),
                new StoneMark("初撃 10", "戦いで最初の攻撃の威力が10増える", "+5", "+10"),
                new StoneMark("勝つとHP +6", "戦いに勝つとHPが6戻る", "4戻る", "6戻る"),
                new StoneMark("初めの傷 半分", "戦いで最初に受けるダメージが半分", "そのまま", "半分"),
                new StoneMark("始スタミナ +2", "戦いの始めのスタミナ +2", "+1", "+2"),
                new StoneMark("始めにGuard 15", "戦いの始めにGuard 15", "Guard 10", "Guard 15"),
                new StoneMark("始スタミナ +3", "戦いの始めのスタミナ +3", "+2", "+3"),
                new StoneMark("回復 +1", "毎ターンのスタミナ回復が4", "3", "4"),
                new StoneMark("1度こらえる", "1回の探索で1度だけ、HP1でこらえる", "倒れる", "HP1で残る"),
            }),
        };

        public static StoneBand Band(int band) => BandTexts[band];

        public static StoneColumnText Column(StoneColumn column) => ColumnTexts[(int)column];

        // ---- where it stands ---------------------------------------------------------------------------------------

        /// <summary>The window one band of the stone fills.</summary>
        public static readonly TableBox Window = new TableBox(30f, 96f, 1210f, 984f);

        private static readonly float[] ColumnXs = { 110f, 382f, 654f, 926f };
        private static readonly float[] ThreeRows = { 626f, 430f, 234f }, FourRows = { 626f, 479f, 332f, 185f };

        /// <summary>The lantern's groove leaves it here.</summary>
        public const float LampX = 518f;

        /// <summary>The fire in the niche at the stone's foot (Koudai-san, 2027-01-02: a moving flame, where the lantern hung).</summary>
        public static readonly TableBox Fire = new TableBox(472f, 728f, 92f, 147f);
        public static readonly TableBox Glow = new TableBox(328f, 610f, 380f, 380f);

        public const float CountY = 912f, MarkR = 54f, NameGap = 112f;

        public static float X(int column) => ColumnXs[column];

        /// <summary>A mark's centre, in the window.</summary>
        public static float Y(int mark)
        {
            int band = LanternStone.BandOf(mark), row = mark - LanternStone.FirstOf(band);
            return (LanternStone.SizeOf(band) == 3 ? ThreeRows : FourRows)[row];
        }

        /// <summary>Where a column's groove leaves the lantern's level: the outer two run lower.</summary>
        public static float GrooveY(int column) => column % 3 == 0 ? 822f : 770f;

        /// <summary>The line over a column's highest mark of the band.</summary>
        public static float HeadingY(int band) => Y(LanternStone.FirstOf(band) + LanternStone.SizeOf(band) - 1) - 96f;

        public const float HeadingW = 200f, NoteY = 30f, TopNoteY = 66f;

        /// <summary>The cuts of the lit picture a mark lights: the groove that leads to it, then the mark itself.</summary>
        public static IReadOnlyList<TableBox> Grooves(int column, int mark)
        {
            int band = LanternStone.BandOf(mark);
            float x = X(column), y = Y(mark);
            if (mark > LanternStone.FirstOf(band)) return new[] { new TableBox(x - 45f, y + 52f, 90f, Y(mark - 1) - y - 102f) };
            float g = GrooveY(column);
            TableBox level = x < LampX ? new TableBox(x - 45f, g - 34f, LampX - 10f - x, 68f) : new TableBox(LampX + 55f, g - 34f, x - 10f - LampX, 68f);
            return new[] { level, new TableBox(x - 45f, y + 51f, 90f, g - 84f - y) };
        }

        public static TableBox MarkCut(int column, int mark) => new TableBox(X(column) - 66f, Y(mark) - 53f, 132f, 106f);

        /// <summary>The seam over which the next band begins; it is lit once that band is open.</summary>
        public static readonly TableBox Seam = new TableBox(40f, 958f, 1130f, 26f), SeamAbove = new TableBox(40f, 0f, 1130f, 26f);

        /// <summary>The path the flame runs from the lantern to a mark.</summary>
        public static IReadOnlyList<(float X, float Y)> Flame(int column, int mark)
        {
            int band = LanternStone.BandOf(mark), first = LanternStone.FirstOf(band);
            float x = X(column), g = GrooveY(column);
            var path = new List<(float, float)> { (LampX, g), (x, g), (x, Y(first) + 47f) };
            for (int m = first; m < mark; m++)
            {
                path.Add((x, Y(m) - 47f));
                path.Add((x, Y(m + 1) + 47f));
            }
            return path;
        }

        public static readonly TableBox Bands = new TableBox(1250f, 120f, 116f, 716f), Panel = new TableBox(1382f, 120f, 486f, 716f),
            Why = new TableBox(1250f, 852f, 618f, 108f), Leave = new TableBox(1382f, 980f, 200f, 82f), Go = new TableBox(1636f, 980f, 232f, 82f), PourBox = new TableBox(1250f, 980f, 116f, 82f);

        private const float BandGap = 12f;

        /// <summary>The button of a band: the lowest band's is the lowest.</summary>
        public static TableBox BandButton(int band)
        {
            float h = (Bands.H - (LanternStone.Bands - 1) * BandGap) / LanternStone.Bands;
            return new TableBox(Bands.X, Bands.Y + (LanternStone.Bands - 1 - band) * (h + BandGap), Bands.W, h);
        }

        // ---- the words ---------------------------------------------------------------------------------------------

        public const string Title = "灯の石板", LeaveWord = "離れる", GoWord = "灯す", PourWord = "移す", BeforeWord = "灯す前", AfterWord = "灯すと", CostWord = "使う数", SpentWord = "使った数";

        public static string KindOf(StoneColumn column, int mark) => Column(column).Name + "　" + (mark + 1) + "段目";

        public static string CostOf(int mark)
        {
            (int light, int shards) = LanternStone.CostOf(mark);
            return "灯 " + light + (shards > 0 ? "　かけら " + shards : "");
        }

        /// <summary>How many marks of a band are lit, of how many.</summary>
        public static string CountOf(DreamRecord dream, int band) =>
            dream.Lit.Sum(n => System.Math.Max(0, System.Math.Min(LanternStone.SizeOf(band), n - LanternStone.FirstOf(band)))) + "/" + LanternStone.SizeOf(band) * LanternStone.Columns;

        /// <summary>What the explorer has to spend.</summary>
        public static string Counts(CommandRecord record) =>
            "石板の灯 " + record.Dream.Poured + "　ランタンの灯 " + record.Dream.Light + "　石板のかけら " + record.Shards;

        public static bool MayLight(CommandRecord record, StoneColumn column, int mark) =>
            record.Dream.Lit[(int)column] == mark && record.Dream.WhyNot(column, record.Shards) == MarkRefusal.None;

        /// <summary>Why the chosen mark cannot be lit, or "".</summary>
        public static string WhyNot(CommandRecord record, StoneColumn column, int mark)
        {
            DreamRecord dream = record.Dream;
            int next = dream.Lit[(int)column], band = LanternStone.BandOf(mark);
            if (mark < next) return "この印は、もうともっています。";
            if (band >= dream.OpenBands) return Band(band).Note + "。";
            if (mark > next) return mark > LanternStone.FirstOf(band) ? "先に、すぐ下の印をともします。" : "先に、下の帯の「" + Column(column).Name + "」を全部ともします。";
            (int light, int shards) = LanternStone.CostOf(mark);
            var lacks = new List<string>();
            if (light > dream.Light + dream.Poured) lacks.Add("灯があと" + (light - dream.Light - dream.Poured) + "つ");
            if (shards > record.Shards) lacks.Add("かけらがあと" + (shards - record.Shards) + "つ");
            return lacks.Count == 0 ? "" : string.Join("、", lacks) + "足りません。";
        }

        public static string LitLine(StoneColumn column, int mark) => "「" + Column(column).Marks[mark].Title + "」がともりました。";

        public static string PouredLine(int light) => "ランタンの灯" + light + "つを、石板に移しました。";
    }
}
