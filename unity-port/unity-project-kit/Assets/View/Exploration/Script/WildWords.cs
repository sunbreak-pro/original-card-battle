// The words of each painted map (WildLook): its landmarks' names in the order of WildPlace.Mark, and what is said of its land.
// They follow the pictures, so another picture of a mark needs another name here. What a mark can hold is the same everywhere
// (WildPlace.Drawn): the names of one column are all water, all chests, and so on.
using System.Collections.Generic;
using DungeonCore;

namespace Exploration
{
    public sealed class WildWords
    {
        private WildWords() { }

        private IReadOnlyList<string> Marks { get; init; }

        /// <summary>What the land is called: 「夜の森は」.</summary>
        public string Land { get; init; }

        /// <summary>Who waits at the end, under the sign that names the way there.</summary>
        public string Lord { get; init; }

        /// <summary>What stands at the entry, from which that way is told.</summary>
        public string Gate { get; init; }

        /// <summary>How one gets to a scene no path leads to.</summary>
        public string Cut { get; init; }

        /// <summary>Why a step may stray, why one did, and why one hardly does.</summary>
        public string Deep { get; init; }

        public string Astray { get; init; }

        public string Open { get; init; }

        public string West { get; init; }

        public string East { get; init; }

        public string South { get; init; }

        /// <summary>The sign that fights come more easily.</summary>
        public string Stirring { get; init; }

        /// <summary>What shuts a path after a heavy chest, and after an elite: its name, and how it came there.</summary>
        public (string Name, string Cause) Rocks { get; init; }

        public (string Name, string Cause) Log { get; init; }

        public string MarkName(WildPlace place) => Marks[place.Mark];

        /// <summary>The words of the wood's own picture.</summary>
        public static WildWords Of(Wood wood) => ByPicture[wood.Plan.Picture - 1];

        private static readonly WildWords[] ByPicture =
        {
            new WildWords // 1 燦光の樹海
            {
                Marks = new[]
                {
                    "入口の門", "古い井戸", "狼の石像", "茸の生えた切り株", "渦の彫られた立石", "割れた大岩", "古い塔", "茸の輪",
                    "うろのある大木", "積み石の墓標", "突き立った剣", "壊れた荷車", "誰かの天幕", "茸の生えた倒木", "梟の石像", "屋根つきの井戸",
                    "獣の口の水場", "三つの立石", "岩に囲まれた池", "岩の洞", "角の門", "小さな泉", "木立の泉", "葦の池",
                    "小川", "曲がった小川", "苔の岩", "低い崖", "倒れた木", "草地", "シダの茂み", "石の祭壇",
                },
                Land = "森",
                Lord = "この森の主がいる",
                Gate = "入口の門",
                Cut = "木の間を抜けて行ける",
                Deep = "木が深く、先が見えない",
                Astray = "木が深く、まっすぐ進めなかった",
                Open = "木がまばらで、見通しがよい",
                West = "茸が多い。食べ物の匂いがする",
                East = "針葉樹が続く。古い武具が落ちている",
                South = "水の音がする",
                Stirring = "獣の気配が濃い",
                Rocks = ("落石", "岩がくずれた"),
                Log = ("倒木", "木が巻きこまれた"),
            },
            new WildWords // 2 ■■の秘跡
            {
                Marks = new[]
                {
                    "二本の石の門", "段々の井戸", "石の玉座", "円い穀物倉", "折れたオベリスク", "石の棺", "大きな日時計", "大甕",
                    "香炉", "積み石の墓標", "崩れた列柱", "石の扉", "円屋根のあずまや", "石のかまど", "石像の手", "石の浴場",
                    "三段の噴水", "刻み模様の柱", "十字の水槽", "地下倉の入口", "大鐘の神殿", "壊れた噴水", "石畳の水たまり", "石の水路",
                    "壁から出る水の管", "崩れた水道橋", "倒れた石柱", "石材の山", "崩れた壁", "ぶどう棚", "麦の石鉢", "石の祭壇",
                },
                Land = "遺跡",
                Lord = "この秘跡の主がいる",
                Gate = "入口の門",
                Cut = "崩れた壁の間を抜けて行ける",
                Deep = "壁が入り組んで、先が見えない",
                Astray = "壁が入り組んで、まっすぐ進めなかった",
                Open = "壁が低く、見通しがよい",
                West = "かまどの跡が多い。穀物の匂いがする",
                East = "石の倉が並ぶ。運び出せなかった物が残っている",
                South = "石の下を流れる水の音がする",
                Stirring = "何かの足音が近い",
                Rocks = ("くずれた壁", "壁がくずれた"),
                Log = ("倒れた柱", "柱が倒された"),
            },
            new WildWords // 3 大黒蛇の住処
            {
                Marks = new[]
                {
                    "縄ばしごの穴", "三つの水穴", "とぐろの石蛇", "大蛇の卵", "くびれた石の柱", "抜け殻の巻いた宝箱", "三脚のランタン", "大きな巻き貝",
                    "煙の出る穴", "積み石の墓標", "石にのまれた鎧", "丸い石の扉", "牙の岩の輪", "魚を焼くたき火", "大きな牙", "しずくの水盤",
                    "岩壁の滝", "大蛇の抜け殻", "段々の水たまり", "縦穴と櫓", "大蛇の口", "水から立つ石筍", "蛇の跡の水", "穴へ落ちる流れ",
                    "しみ出す水", "つらら石の岩棚", "大蛇のうろこ", "折れたつらら石", "幕のような岩", "根にさがる芋", "白い芽の球根", "石の祭壇",
                },
                Land = "洞窟",
                Lord = "この洞窟の主がいる",
                Gate = "入口の穴",
                Cut = "岩の割れ目を抜けて行ける",
                Deep = "暗くて、先が見えない",
                Astray = "穴が枝分かれして、まっすぐ進めなかった",
                Open = "天井が高く、見通しがよい",
                West = "根が天井から下がっている。食べられそうな匂いがする",
                East = "大きな物が這った跡がある。物が集められている",
                South = "水のしずくの音がする",
                Stirring = "這う音が近い",
                Rocks = ("折れたつらら石の山", "つらら石が落ちた"),
                Log = ("からまった抜け殻", "大蛇の抜け殻が崩れ落ちた"),
            },
            new WildWords // 4 輝晶の間
            {
                Marks = new[]
                {
                    "結晶の三角門", "結晶の水がめ", "結晶から出た竜の翼", "晶洞の鉢", "大きな六角柱", "結晶の中の宝箱", "結晶の風鈴", "しずく形の実",
                    "ひび割れた水晶玉", "積み石の墓標", "結晶に覆われた大盾", "割れた晶洞", "結晶の階段", "低い食卓", "結晶の爪", "花の形の水盤",
                    "崖の水と受け皿", "鏡の結晶", "蜂の巣の池", "結晶の棺", "結晶の王冠の門", "結晶の芽の池", "ひび割れの水たまり", "石枠の水路",
                    "結晶のしずく", "結晶の岩の滝", "倒れた結晶", "結晶のかけらの山", "立つ結晶と倒れた結晶", "結晶の茂みの実", "針の結晶と実", "石の祭壇",
                },
                Land = "広間",
                Lord = "この広間の主がいる",
                Gate = "入口の門",
                Cut = "結晶の間を抜けて行ける",
                Deep = "結晶が光を返して、先が見えない",
                Astray = "結晶の光に惑わされ、まっすぐ進めなかった",
                Open = "結晶が低く、見通しがよい",
                West = "結晶に実がなっている。甘い匂いがする",
                East = "結晶の中に、何かが閉じこめられている",
                South = "結晶をつたう水の音がする",
                Stirring = "結晶の鳴る音が近い",
                Rocks = ("重なって倒れた結晶", "結晶が倒れた"),
                Log = ("とげだらけの結晶", "割れた床から、結晶が突き出た"),
            },
            new WildWords // 5 暗き死海
            {
                Marks = new[]
                {
                    "骨の門", "砂に埋もれた樽", "竜の船首像", "魚を積んだ小舟", "塩のアーチ", "船の宝箱", "傾いた帆柱", "岩の上の二枚貝",
                    "船尾のランタン", "積み石の墓標", "破れた旗と櫂", "船のふた", "立てかけた錨", "干し魚の棚", "巨大な骨の指", "貝殻の水",
                    "倒れた大きな壺", "大魚の骨", "星形の潮だまり", "穴のあいた難破船", "骨の回廊", "あごの骨の水", "貝殻の水たまり", "塩の原の細い流れ",
                    "塩の湧き水", "骨を伝う水", "大きな背骨", "四角い塩の結晶", "積み重なった骨", "海ぶどう", "ウニの付いた岩", "石の祭壇",
                },
                Land = "海",
                Lord = "この海の主がいる",
                Gate = "入口の骨の門",
                Cut = "浅瀬を渡って行ける",
                Deep = "霧が濃く、先が見えない",
                Astray = "霧で向きが分からず、まっすぐ進めなかった",
                Open = "霧が薄く、見通しがよい",
                West = "潮の匂いに、魚を干した匂いが混じっている",
                East = "難破船の積み荷が流れ着いている",
                South = "湧き水の音がする",
                Stirring = "水の下で、何かが動いている",
                Rocks = ("骨の山", "積もった骨がくずれた"),
                Log = ("流木と網", "流木と網が打ち上げられた"),
            },
            new WildWords // 6 獄雷峡
            {
                Marks = new[]
                {
                    "吊り橋の端", "雷のくぼみの水", "巨大な鉄の首輪", "吊るした肉", "雷を呼ぶ鉄の柱", "雷で割れた岩の箱", "空の鉄の檻", "岩棚のサボテン",
                    "鎖の巻き上げ機", "積み石の墓標", "焦げた槍の列", "岩にはまった扉", "六角の岩の段", "火にかけた鍋", "深い傷の岩", "岩の口から落ちる水",
                    "崖の細い滝", "石の枠の大鐘", "岩のあいだの池", "岩棚のはしご", "鎖のかかった岩穴", "稲妻形のくぼみ", "雨水のたまり", "岩の溝の急流",
                    "岩の穴から出る水", "岩のあいだの滝", "稲妻に割られた岩", "とがった岩くず", "重なった岩の板", "大きな鳥の巣", "いばらの実", "石の祭壇",
                },
                Land = "谷",
                Lord = "この谷の主がいる",
                Gate = "入口の橋",
                Cut = "岩棚をつたって行ける",
                Deep = "雷の煙が濃く、先が見えない",
                Astray = "足場がくずれ、まっすぐ進めなかった",
                Open = "雷が遠く、見通しがよい",
                West = "岩棚に、食べられる草が生えている",
                East = "鉄の箱や鎖が、岩に打ちつけてある",
                South = "谷の底から、水の音がする",
                Stirring = "岩を踏む音が近い",
                Rocks = ("落石", "岩がくずれた"),
                Log = ("からまった太い鎖", "鎖が切れて、道に落ちた"),
            },
            new WildWords // 7 果てなき世界
            {
                Marks = new[]
                {
                    "門の星", "水瓶の星", "獣の星", "魚の星", "塔の星", "箱の星", "鐘の星", "麦の星",
                    "かがり火の星", "墓標の星", "槍の星", "鍵の星", "鳥の星", "果実の星", "天秤の星", "しずくの星",
                    "柄杓の星", "冠の星", "杯の星", "錠の星", "星の消えた所", "川の星", "池の星", "滝の星",
                    "貝の星", "舟の星", "山の星", "結晶の星", "巨石の星", "果樹の星", "花の星", "祭壇の星",
                },
                Land = "空",
                Lord = "そこに、王がいる",
                Gate = "門の星",
                Cut = "星の間を渡って行ける",
                Deep = "星が多く、向きが分からない",
                Astray = "星を見まちがえ、まっすぐ進めなかった",
                Open = "星が少なく、見分けやすい",
                West = "麦の色の星が多い",
                East = "箱の形に並ぶ星が多い",
                South = "低い空に、青い星が多い",
                Stirring = "星が、いくつか消えた",
                Rocks = ("星のない闇", "近くの星が落ちた"),
                Log = ("空のひび", "戦いの跡が、空に残った"),
            },
        };
    }
}
