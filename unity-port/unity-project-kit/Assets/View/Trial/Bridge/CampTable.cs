// 旅の拠点 as its scene draws it (CAMP_FACILITIES_DESIGN.md §7.9): the picture, the places to press and the card each one opens. The cards
// are 灰の夢's (DreamCard), and Trial.Meta's CampScene draws what this says.
using System;
using System.Collections.Generic;
using System.Linq;
using Exploration;
using Exploration.Bridge;

namespace Trial.Bridge
{
    public enum CampSpot
    {
        Supplies,
        Fire,
        Rim,
        Down,
    }

    public readonly struct CampPlace
    {
        public CampPlace(CampSpot spot, string name, TableBox hit, float pinX, float pinY)
        {
            Spot = spot;
            Name = name;
            Hit = hit;
            PinX = pinX;
            PinY = pinY;
        }

        public CampSpot Spot { get; }
        public string Name { get; }
        public TableBox Hit { get; }
        public float PinX { get; }
        public float PinY { get; }
    }

    public static class CampTable
    {
        public const string TakeWord = "この品を持つ";

        private const string Down = "石段を降りる", CloseWord = "閉じる";

        // In drawing order: one over another takes the press, so the stairs come after the rim they lead down from.
        private static readonly CampPlace[] First =
        {
            new CampPlace(CampSpot.Supplies, "荷箱", new TableBox(310f, 780f, 142f, 110f), 374f, 724f),
            new CampPlace(CampSpot.Fire, "焚き火", new TableBox(500f, 725f, 150f, 120f), 557f, 907f),
            new CampPlace(CampSpot.Rim, "大穴の縁", new TableBox(600f, 380f, 690f, 390f), 941f, 464f),
            new CampPlace(CampSpot.Down, Down, new TableBox(1180f, 440f, 290f, 320f), 1382f, 378f),
        };

        private static readonly CampPlace[] Landing =
        {
            new CampPlace(CampSpot.Fire, "暖炉", new TableBox(70f, 360f, 300f, 420f), 222f, 815f),
            new CampPlace(CampSpot.Supplies, "棚", new TableBox(404f, 390f, 165f, 310f), 486f, 352f),
            new CampPlace(CampSpot.Rim, "大穴の縁", new TableBox(480f, 680f, 910f, 210f), 800f, 925f),
            new CampPlace(CampSpot.Down, Down, new TableBox(860f, 540f, 420f, 290f), 1180f, 560f),
        };

        public static IReadOnlyList<CampPlace> Places(CampStay stay) => stay.IsFirst ? First : Landing;

        /// <summary>The picture under Resources/Hub/; the light of a 踊り場 is the two layers' it lies between.</summary>
        public static string Picture(CampStay stay) => stay.IsFirst ? "camp-rim" : "camp-landing-" + Math.Max(stay.Backdrop, 2);

        /// <summary>The flame's box: the picture's own fire stands still under it.</summary>
        public static TableBox Flame(CampStay stay) => stay.IsFirst ? new TableBox(533f, 712f, 64f, 102f) : new TableBox(139f, 595f, 76f, 122f);

        public static string HintOf(CampStay stay) => stay.IsFirst
            ? "支度ができたら、石段を降ります。入口の戦闘が始まるまで、何度でも戻って来られます。"
            : "次の層へ降りる前の、石段の途中です。入口の戦闘が始まるまで、何度でも戻って来られます。";

        /// <summary>The card of a place; null for the stairs, which are gone down at once.</summary>
        public static DreamCard CardOf(CampSpot spot, CampStay stay)
        {
            switch (spot)
            {
                case CampSpot.Supplies: return stay.IsFirst ? Crate(stay) : Shelf(stay);
                case CampSpot.Fire: return Fire(stay);
                case CampSpot.Rim: return stay.IsFirst ? Rim(stay) : Edge(stay);
                case CampSpot.Down: return null;
                default: throw new ArgumentOutOfRangeException(nameof(spot), spot, "No such place.");
            }
        }

        private static DreamButton Close() => new DreamButton { Label = CloseWord };

        private static DreamCard Crate(CampStay stay) => new DreamCard
        {
            Title = "荷箱",
            Lines = new[] { "この探索に持っていく品を選びます。選んだ品は、次の探索にもそのまま持っていきます。", "いまの荷: " + (stay.Carried.Count == 0 ? "なし" : string.Join("、", stay.Carried)) },
            Buttons = new[] { new DreamButton { Label = "品を選ぶ", Go = DreamGo.Table, Main = true }, Close() },
        };

        private static DreamCard Shelf(CampStay stay)
        {
            if (stay.SuppliesLeft == 0)
                return new DreamCard
                {
                    Title = "棚", Lines = new[] { stay.HasRoom ? "ここで補える分は、もう補いました。" : "消耗品の枠がいっぱいなので、いまは補えません。" }, Buttons = new[] { Close() },
                };
            return new DreamCard
            {
                Title = "棚", Lines = new[] { "空いた枠に、消耗品を" + stay.SuppliesLeft + "つまで補えます。" },
                Items = DreamRules.Supplies(stay.Dream).Select(id => new DreamItem { Id = id, Name = ExplorationText.ItemName(id), Text = ExplorationText.ItemNote(id) }).ToList(),
                Most = stay.SuppliesLeft,
                Buttons = new[] { new DreamButton { Label = "持っていく", Least = 1, Act = ids => { foreach (string id in ids) stay.Stock(id); }, Main = true }, Close() },
            };
        }

        private static DreamCard Fire(CampStay stay)
        {
            IReadOnlyList<string> readable = stay.ReadsLeft > 0 ? stay.Readable : Array.Empty<string>();
            string line = stay.Dream.ReadsPerCamp == 0 ? "火のそばで、手記を読み返せます。火種で「旅の拠点の手記」を開くと、敵の技も読み解けます。"
                : stay.ReadsLeft == 0 ? "ここでは、もう読み解けません。次の拠点で、また読み解けます。"
                : readable.Count == 0 ? "会った敵の技は、もう全部見ています。"
                : "会った敵の、まだ見ていない技を読み解けます。あと" + stay.ReadsLeft + "つです。";
            var buttons = new List<DreamButton>();
            if (readable.Count > 0) buttons.Add(new DreamButton { Label = "読み解く", Least = 1, Go = DreamGo.Again, Act = ids => stay.Read(ids[0]), Main = true });
            buttons.Add(new DreamButton { Label = "手記を開く", Go = DreamGo.Journal });
            buttons.Add(Close());
            return new DreamCard
            {
                Title = stay.IsFirst ? "焚き火" : "暖炉", Lines = new[] { line }, Most = readable.Count > 0 ? 1 : 0, Buttons = buttons,
                Items = readable.Select(id => new DreamItem { Id = id, Name = DreamTable.NameOfEnemy(id) }).ToList(),
            };
        }

        private static DreamCard Rim(CampStay stay)
        {
            if (stay.OverlookedEvent is DungeonCore.EventKind seen)
                return new DreamCard
                {
                    Title = "大穴の縁",
                    Lines = new[] { stay.WayTo(stay.Overlooked) + "の「" + stay.NameOf(stay.Overlooked) + "」に、「" + ExplorationText.EventName(seen) + "」があると分かりました。", "地図のその場所を見ると、いつでも確かめられます。" },
                    Buttons = new[] { Close() },
                };
            IReadOnlyList<int> scenes = stay.ScenesInSight;
            if (scenes.Count == 0) return new DreamCard { Title = "大穴の縁", Lines = new[] { "見分けられる景色は、もう全部知っています。" }, Buttons = new[] { Close() } };
            return new DreamCard
            {
                Title = "大穴の縁", Lines = new[] { "見下ろした森の景色から1つ選ぶと、そこで何が起きるかが分かります。選べるのは、1回の探索で1つです。" }, Most = 1,
                Items = scenes.Select(id => new DreamItem { Id = id.ToString(System.Globalization.CultureInfo.InvariantCulture), Name = stay.NameOf(id), Text = "入口から見て" + stay.WayTo(id) }).ToList(),
                Buttons = new[] { new DreamButton { Label = "目をこらす", Least = 1, Go = DreamGo.Again, Act = ids => stay.Overlook(int.Parse(ids[0], System.Globalization.CultureInfo.InvariantCulture)), Main = true }, Close() },
            };
        }

        private static DreamCard Edge(CampStay stay)
        {
            if (stay.SawBossWay) return new DreamCard { Title = "大穴の縁", Lines = new[] { "この層の主は、入口から見て" + stay.BossWay + "にいます。地図に、その場所が出ています。" }, Buttons = new[] { Close() } };
            return new DreamCard
            {
                Title = "大穴の縁", Lines = new[] { "次の層を見下ろすと、階層ボスのいる場所が分かります。分かった場所は、夜でも地図に残ります。" },
                Buttons = new[] { new DreamButton { Label = "見下ろす", Go = DreamGo.Again, Act = _ => stay.SeeBossWay(), Main = true }, Close() },
            };
        }
    }
}
