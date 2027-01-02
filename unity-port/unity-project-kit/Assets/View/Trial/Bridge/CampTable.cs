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

        /// <summary>Where a 火種 is exchanged: the tent, and the storeroom of a 踊り場.</summary>
        Ember,
        Down,
    }

    public readonly struct CampPlace
    {
        public CampPlace(CampSpot spot, string name, PlaceArt art, TableBox hit, float pinX, float pinY)
        {
            Art = art;
            Spot = spot;
            Name = name;
            Hit = hit;
            PinX = pinX;
            PinY = pinY;
        }

        public CampSpot Spot { get; }
        public string Name { get; }
        public PlaceArt Art { get; }
        public TableBox Hit { get; }
        public float PinX { get; }
        public float PinY { get; }
    }

    public static class CampTable
    {
        private const string Down = "石段を降りる", Tower = "見張り台", RimWord = "石段の縁", Tent = "テント", Store = "倉庫", CloseWord = "閉じる";

        private static readonly PlaceArt Bag = PlaceArt.Header(HeaderBand.Pictures.Of(HeaderButtonKind.Pack)), Book = PlaceArt.Header(HeaderBand.Pictures.Of(HeaderButtonKind.Journal)),
            Map = PlaceArt.Header(HeaderBand.Pictures.Of(HeaderButtonKind.Map)), Stairs = PlaceArt.Header(HeaderBand.Pictures.Of(HeaderPlaceArt.Layer)),
            Flint = PlaceArt.Item(EmberItems.All[0].Id);

        // In drawing order: one over another takes the press, so a way out comes after the place it leads past.
        private static readonly CampPlace[] First =
        {
            new CampPlace(CampSpot.Ember, Tent, Flint, new TableBox(75f, 605f, 475f, 180f), 300f, 570f),
            new CampPlace(CampSpot.Supplies, "荷箱", Bag, new TableBox(160f, 785f, 180f, 110f), 250f, 929f),
            new CampPlace(CampSpot.Fire, "焚き火", Book, new TableBox(545f, 740f, 185f, 150f), 637f, 929f),
            new CampPlace(CampSpot.Rim, Tower, Map, new TableBox(680f, 305f, 340f, 480f), 854f, 281f),
            new CampPlace(CampSpot.Down, "森に入る", Stairs, new TableBox(1255f, 290f, 310f, 410f), 1382f, 562f),
        };

        private static readonly CampPlace[] Landing =
        {
            new CampPlace(CampSpot.Ember, Store, Flint, new TableBox(1545f, 350f, 190f, 430f), 1640f, 320f),
            new CampPlace(CampSpot.Fire, "暖炉", Book, new TableBox(70f, 360f, 300f, 420f), 222f, 815f),
            new CampPlace(CampSpot.Supplies, "棚", Bag, new TableBox(404f, 390f, 165f, 310f), 486f, 352f),
            new CampPlace(CampSpot.Rim, RimWord, Map, new TableBox(480f, 680f, 910f, 210f), 800f, 925f),
            new CampPlace(CampSpot.Down, Down, Stairs, new TableBox(860f, 540f, 420f, 290f), 1180f, 560f),
        };

        public static IReadOnlyList<CampPlace> Places(CampStay stay) => stay.IsFirst ? First : Landing;

        /// <summary>The picture under Resources/Hub/; the light of a 踊り場 is the two layers' it lies between.</summary>
        public static string Picture(CampStay stay) => stay.IsFirst ? "camp-rim" : "camp-landing-" + Math.Max(stay.Backdrop, 2);

        /// <summary>The flame's box: the picture's own fire stands still under it.</summary>
        public static TableBox Flame(CampStay stay) => stay.IsFirst ? new TableBox(598f, 728f, 76f, 122f) : new TableBox(134f, 595f, 76f, 122f);

        /// <summary>How many things are still to be done at a place on this visit.</summary>
        public static int LeftAt(CampSpot spot, CampStay stay) => spot switch
        {
            CampSpot.Supplies => stay.SuppliesLeft,
            CampSpot.Fire => stay.Readable.Count > 0 ? stay.ReadsLeft : 0,
            CampSpot.Ember => Tradeable(stay) ? stay.EmbersWaiting.Count : 0,
            CampSpot.Rim => stay.ScenesInSight.Count > 0 || stay.CanSeeBossWay ? 1 : 0,
            _ => 0,
        };

        /// <summary>What a hover over a place's name says.</summary>
        public static string LineOf(CampSpot spot, CampStay stay)
        {
            switch (spot)
            {
                case CampSpot.Supplies:
                    if (!stay.IsFirst) return stay.SuppliesLeft > 0 ? "消耗品を" + stay.SuppliesLeft + "つ補えます。" : stay.HasRoom ? "ここで補える分は、もう補いました。" : "消耗品の枠がいっぱいです。";
                    return stay.Tools.Count + stay.Consumables.Count == 0 ? "持っていく品を選びます。いまは何も持っていません。" : "持っていく品を選びます。";
                case CampSpot.Fire: return LeftAt(spot, stay) > 0 ? "まだ見ていない敵の技を、" + stay.ReadsLeft + "つ読み解けます。" : "手記を読み返せます。";
                case CampSpot.Rim:
                    if (!stay.IsFirst) return stay.SawBossWay ? "階層ボスは、入口から見て" + stay.BossWay + "にいます。" : "階層ボスのいる場所を調べられます。";
                    return LeftAt(spot, stay) > 0 ? "森の場所を1つ選んで、そこに何があるかを調べられます。" : "調べた場所を、もう一度確かめられます。";
                case CampSpot.Ember:
                    return Left(stay).Count == 0 ? "火種と交換できるアイテムは、もう全部持っています。"
                        : stay.EmbersWaiting.Count > 0 ? "火種を、アイテムと交換できます。" : "火種があると、アイテムと交換できます。火種は、階層ボスを倒すと手に入ります。";
                case CampSpot.Down: return "入口の戦闘が始まるまで、何度でも戻って来られます。";
                default: throw new ArgumentOutOfRangeException(nameof(spot), spot, "No such place.");
            }
        }

        /// <summary>The card of a place; null for the crate, which has its own screen (CampPack), and for the stairs, which are gone down at once.</summary>
        public static DreamCard CardOf(CampSpot spot, CampStay stay)
        {
            switch (spot)
            {
                case CampSpot.Supplies: return stay.IsFirst ? null : Shelf(stay);
                case CampSpot.Fire: return Fire(stay);
                case CampSpot.Rim: return stay.IsFirst ? Rim(stay) : Edge(stay);
                case CampSpot.Ember: return Ember(stay);
                case CampSpot.Down: return null;
                default: throw new ArgumentOutOfRangeException(nameof(spot), spot, "No such place.");
            }
        }

        private static DreamButton Close() => new DreamButton { Label = CloseWord };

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
                Items = DreamRules.Supplies.Select(id => new DreamItem { Id = id, Name = ExplorationText.ItemName(id), Text = CampPack.EffectOf(id), Art = PlaceArt.Item(id) }).ToList(),
                Most = stay.SuppliesLeft,
                Buttons = new[] { new DreamButton { Label = "持っていく", Least = 1, Act = ids => { foreach (string id in ids) stay.Stock(id); }, Main = true }, Close() },
            };
        }

        private static DreamCard Fire(CampStay stay)
        {
            IReadOnlyList<string> readable = stay.ReadsLeft > 0 ? stay.Readable : Array.Empty<string>();
            string line = stay.ReadsLeft == 0 ? "ここでは、もう読み解けません。次の拠点で、また読み解けます。"
                : !stay.HasMet ? "まだ敵と会っていません。戦った敵の技を、あとでここで読み解けます。"
                : readable.Count == 0 ? "会った敵の技は、もう全部見ています。"
                : "会った敵の、まだ見ていない技を読み解けます。あと" + stay.ReadsLeft + "つです。";
            var buttons = new List<DreamButton>();
            string enemy = null;
            if (readable.Count > 0) buttons.Add(new DreamButton { Label = "読み解く", Least = 1, Act = ids => stay.Read(enemy = ids[0]), Then = () => Found(stay, enemy), Main = true });
            buttons.Add(new DreamButton { Label = "手記を開く", Go = DreamGo.Journal });
            buttons.Add(Close());
            return new DreamCard
            {
                Title = stay.IsFirst ? "焚き火" : "暖炉", Lines = new[] { line }, Most = readable.Count > 0 ? 1 : 0, Buttons = buttons, Portraits = true,
                Items = readable.Select(id =>
                {
                    (int seen, int all) = stay.MovesOf(id);
                    return new DreamItem { Id = id, Name = DreamTable.NameOfEnemy(id), Art = PlaceArt.Enemy(id), Seen = seen, Moves = all };
                }).ToList(),
            };
        }

        private static DreamCard Found(CampStay stay, string enemyId)
        {
            BattleCore.EnemyActionDef move = stay.LastReadOf(enemyId);
            bool more = LeftAt(CampSpot.Fire, stay) > 0;
            var buttons = new List<DreamButton>();
            if (more) buttons.Add(new DreamButton { Label = "もう1つ読み解く", Go = DreamGo.Again, Main = true });
            buttons.Add(new DreamButton { Label = "手記を開く", Go = DreamGo.Journal });
            buttons.Add(new DreamButton { Label = CloseWord, Main = !more });
            return new DreamCard
            {
                Title = DreamTable.NameOfEnemy(enemyId) + "の技が分かりました",
                Found = new DreamFound { Art = PlaceArt.Enemy(enemyId), Name = move.Name, Text = EnemyMoveLooks.Of(enemyId, move.Id) ?? "", Note = "手記の「敵」に書きました。" },
                Buttons = buttons,
            };
        }

        private static IReadOnlyList<EmberItem> Left(CampStay stay) => EmberItems.All.Where(i => !stay.Dream.Has(i.Gift)).ToList();

        private static bool Tradeable(CampStay stay) => stay.EmbersWaiting.Count > 0 && Left(stay).Count > 0;

        private static DreamCard Ember(CampStay stay)
        {
            IReadOnlyList<EmberItem> left = Left(stay);
            bool trade = Tradeable(stay);
            var lines = new List<string>();
            if (left.Count == 0) lines.Add("火種と交換できるアイテムは、もう全部持っています。");
            else
            {
                lines.Add(trade ? "火種1つを、アイテム1つと交換できます。いま持っている火種は" + stay.EmbersWaiting.Count + "つです。" : "火種1つを、アイテム1つと交換できます。火種は、階層ボスを倒すと手に入ります。");
                lines.Add("アイテムは、持っているだけでずっと効きます。道具の枠は使わず、倒れても失いません。");
            }
            var buttons = new List<DreamButton>();
            if (trade) buttons.Add(new DreamButton { Label = "交換する", Least = 1, Go = DreamGo.Again, Act = ids => stay.Trade(left.First(i => i.Id == ids[0]).Gift), Main = true });
            buttons.Add(Close());
            return new DreamCard
            {
                Title = stay.IsFirst ? Tent : Store, Lines = lines, Most = trade ? 1 : 0, Buttons = buttons,
                Items = left.Select(i => new DreamItem { Id = i.Id, Name = i.Name, Text = i.Text, Art = PlaceArt.Item(i.Id) }).ToList(),
            };
        }

        private static DreamCard Rim(CampStay stay)
        {
            if (stay.OverlookedEvent is DungeonCore.EventKind seen)
                return new DreamCard
                {
                    Title = Tower,
                    Found = new DreamFound
                    {
                        Art = PlaceArt.Scene(stay.PictureOf(stay.Overlooked)), Name = ExplorationText.EventName(seen),
                        Text = "入口から見て" + stay.WayTo(stay.Overlooked) + (stay.NameOf(stay.Overlooked) == ExplorationText.EventName(seen) ? "" : "の「" + stay.NameOf(stay.Overlooked) + "」") + "にあります。", Note = "地図のその場所を見ると、いつでも確かめられます。",
                    },
                    Buttons = new[] { Close() },
                };
            IReadOnlyList<int> scenes = stay.ScenesInSight;
            if (scenes.Count == 0) return new DreamCard { Title = Tower, Lines = new[] { "調べられる場所は、もうありません。" }, Buttons = new[] { Close() } };
            return new DreamCard
            {
                Title = Tower, Lines = new[] { "場所を1つ選ぶと、そこで何が起きるかが分かります。選べるのは、1回の探索で1つです。" }, Most = 1, Portraits = true,
                Items = scenes.Select(id => new DreamItem
                {
                    Id = id.ToString(System.Globalization.CultureInfo.InvariantCulture), Name = stay.NameOf(id), Text = stay.WayTo(id), Way = DegreesOf(stay.WayTo(id)),
                    Art = PlaceArt.Scene(stay.PictureOf(id)),
                }).ToList(),
                Buttons = new[] { new DreamButton { Label = "調べる", Least = 1, Go = DreamGo.Again, Act = ids => stay.Overlook(int.Parse(ids[0], System.Globalization.CultureInfo.InvariantCulture)), Main = true }, Close() },
            };
        }

        private static readonly string[] Ways = { "東", "南東", "南", "南西", "西", "北西", "北", "北東" };

        /// <summary>One of the eight ways as an arrow's turn, in degrees from the east, clockwise; null for no way at all.</summary>
        public static float? DegreesOf(string way)
        {
            int at = Array.IndexOf(Ways, way);
            return at < 0 ? (float?)null : at * 45f;
        }

        private static DreamCard Edge(CampStay stay)
        {
            if (stay.SawBossWay) return new DreamCard { Title = RimWord, Lines = new[] { "階層ボスは、入口から見て" + stay.BossWay + "にいます。地図に、その場所が出ています。" }, Buttons = new[] { Close() } };
            return new DreamCard
            {
                Title = RimWord, Lines = new[] { "次の層を見下ろすと、階層ボスのいる場所が分かります。分かった場所は、夜でも地図に残ります。" },
                Buttons = new[] { new DreamButton { Label = "見下ろす", Go = DreamGo.Again, Act = _ => stay.SeeBossWay(), Main = true }, Close() },
            };
        }
    }
}
