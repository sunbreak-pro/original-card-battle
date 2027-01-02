// 灰の夢 as its scene draws it: where the pictures, the places to press and their names stand (CAMP_FACILITIES_DESIGN.md §7.7),
// and the card each place opens, its words and what its buttons do (§7.1–§7.5). Trial.Meta's DreamScene draws what this says.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using Depiction.Bridge;
using DungeonCore;
using Exploration;
using Exploration.Bridge;
using InheritanceCore;

namespace Trial.Bridge
{
    public enum DreamSpot
    {
        Fire,
        Swords,
        Stone,
        Mist,
    }

    /// <summary>A portrait's size on its card, and how many stand in a row.</summary>
    public readonly struct PortraitSize
    {
        public PortraitSize(int columns, float w, float h, float picture, float name)
        {
            Columns = columns;
            W = w;
            H = h;
            Picture = picture;
            Name = name;
        }

        public int Columns { get; }
        public float W { get; }
        public float H { get; }

        /// <summary>The height of the picture's box.</summary>
        public float Picture { get; }

        /// <summary>The name's size.</summary>
        public float Name { get; }
    }

    /// <summary>A place to press: the area, its name's centre.</summary>
    public readonly struct DreamPlace
    {
        public DreamPlace(DreamSpot spot, string name, PlaceArt art, TableBox hit, float pinX, float pinY)
        {
            Art = art;
            Spot = spot;
            Name = name;
            Hit = hit;
            PinX = pinX;
            PinY = pinY;
        }

        public DreamSpot Spot { get; }
        public string Name { get; }
        public PlaceArt Art { get; }
        public TableBox Hit { get; }
        public float PinX { get; }
        public float PinY { get; }
    }

    /// <summary>A picture of the scene, under Resources/Hub/. A breathing one's light comes and goes.</summary>
    public readonly struct DreamPicture
    {
        public DreamPicture(string name, TableBox box, bool breathes = false)
        {
            Name = name;
            Box = box;
            Breathes = breathes;
        }

        public string Name { get; }
        public TableBox Box { get; }
        public bool Breathes { get; }
    }

    /// <summary>Where a card's button leads once it has done what it does.</summary>
    public enum DreamGo
    {
        /// <summary>Back to the scene.</summary>
        Stay,

        /// <summary>The same place's card, drawn anew.</summary>
        Again,
        Wake,
        Stone,
        Swords,
        Practice,
        Journal,
    }

    public enum PlaceArtKind
    {
        None,

        /// <summary>A picture under Resources, by its path.</summary>
        Icon,

        /// <summary>A tool's or a consumable's, by its id.</summary>
        Item,

        /// <summary>An enemy's standing picture, by its id.</summary>
        Enemy,

        /// <summary>The same picture, all in black.</summary>
        Shade,

        /// <summary>A place of the wood, by its path: white lines on black.</summary>
        Scene,
    }

    public readonly struct PlaceArt
    {
        private PlaceArt(PlaceArtKind kind, string id)
        {
            Kind = kind;
            Id = id;
        }

        public PlaceArtKind Kind { get; }
        public string Id { get; }

        public static PlaceArt Header(string picture) => new PlaceArt(PlaceArtKind.Icon, HeaderBand.Pictures.Prefix + picture);
        public static PlaceArt Battle(string picture) => new PlaceArt(PlaceArtKind.Icon, "BattleIcon/" + picture);
        public static PlaceArt Item(string id) => new PlaceArt(PlaceArtKind.Item, id);
        public static PlaceArt Enemy(string id) => new PlaceArt(PlaceArtKind.Enemy, id);
        public static PlaceArt Shade(string id) => new PlaceArt(PlaceArtKind.Shade, id);
        public static PlaceArt Scene(string path) => new PlaceArt(PlaceArtKind.Scene, path);
    }

    public sealed class DreamItem
    {
        public string Id = "", Name = "", Text = "";
        public PlaceArt Art;

        /// <summary>The way a place lies, in degrees from the east, clockwise; an arrow beside the text.</summary>
        public float? Way;

        /// <summary>How many of its moves the journal holds, of how many; no diamonds are drawn for 0.</summary>
        public int Seen, Moves;
    }

    /// <summary>A line of pictures and numbers: what a figure is now and what it becomes.</summary>
    public sealed class DreamGain
    {
        public PlaceArt Art, Into;
        public string From = "", To = "", Of = "", Text = "";
    }

    /// <summary>What was found out: its picture, its name in gold and a line about it.</summary>
    public sealed class DreamFound
    {
        public PlaceArt Art;
        public string Name = "", Text = "", Note = "";
    }

    public sealed class DreamButton
    {
        public string Label = "";
        public DreamGo Go;

        /// <summary>The fewest items that must be chosen first.</summary>
        public int Least;

        /// <summary>Called with the ids chosen, in the order they stand.</summary>
        public Action<IReadOnlyList<string>> Act;

        /// <summary>The pale stone: what the card is opened for.</summary>
        public bool Main;

        /// <summary>The card that follows, made once <see cref="Act"/> is done; null for what <see cref="Go"/> says.</summary>
        public Func<DreamCard> Then;
    }

    public sealed class DreamCard
    {
        public string Title = "";
        public IReadOnlyList<string> Lines = Array.Empty<string>();

        /// <summary>What may be chosen, up to <see cref="Most"/> of it.</summary>
        public IReadOnlyList<DreamItem> Items = Array.Empty<DreamItem>();

        public int Most;

        /// <summary>The items stand as pictures with their names under them.</summary>
        public bool Portraits;

        public IReadOnlyList<DreamGain> Gains = Array.Empty<DreamGain>();

        public DreamFound Found;

        public IReadOnlyList<DreamButton> Buttons = Array.Empty<DreamButton>();
    }

    public static class DreamTable
    {
        public const string PlaceName = "灰の夢";

        // ---- the scene ---------------------------------------------------------------------------------------------

        /// <summary>In drawing order: one over another takes the press, so 火 and 剣の輪 come last.</summary>
        public static readonly IReadOnlyList<DreamPlace> Places = new[]
        {
            new DreamPlace(DreamSpot.Mist, "霧の影", PlaceArt.Battle("mist"), new TableBox(700f, 160f, 630f, 335f), 1114f, 140f),
            new DreamPlace(DreamSpot.Stone, "灯の石板", PlaceArt.Header(HeaderBand.Pictures.Lantern), new TableBox(1605f, 240f, 290f, 320f), 1750f, 178f),
            new DreamPlace(DreamSpot.Fire, "火", PlaceArt.Header(HeaderBand.Pictures.Of(HeaderPlaceArt.Base)), new TableBox(840f, 500f, 260f, 220f), 970f, 475f),
            new DreamPlace(DreamSpot.Swords, "剣の輪", PlaceArt.Header(HeaderBand.Pictures.Of(HeaderButtonKind.Techniques)), new TableBox(1240f, 600f, 130f, 280f), 1306f, 918f),
        };

        /// <summary>The protagonist's back: feet 6 % over the screen's foot, 33 % of its height, centred on x 998.</summary>
        public static readonly TableBox Hero = new TableBox(925f, 659f, 146f, 356f);
        public const float HeroBrightness = .62f;

        /// <summary>The shade of the enemy fought last: its feet and its height. It is as wide as its picture makes it.</summary>
        public const float ShadeX = 1114f, ShadeY = 490f, ShadeH = 190f, ShadeOpacity = .6f;

        private static readonly IReadOnlyDictionary<string, DreamPicture> BossShades = new Dictionary<string, DreamPicture>(StringComparer.Ordinal)
        {
            ["vine_crown_stag"] = new DreamPicture("shade-oojika", new TableBox(971f, 160f, 356f, 340f), true),
        };

        private static readonly float[][] Lights =
        {
            new[] { 1642f, 415f, 100f, 108f, 1642f, 364f, 64f, 80f, 1642f, 314f, 64f, 76f, 1642f, 263f, 64f, 80f },
            new[] { 1694f, 415f, 72f, 80f, 1694f, 364f, 64f, 76f, 1694f, 314f, 64f, 76f, 1694f, 263f, 64f, 76f },
            new[] { 1738f, 415f, 72f, 80f, 1747f, 364f, 64f, 76f, 1747f, 314f, 64f, 76f, 1747f, 263f, 64f, 76f },
            new[] { 1762f, 415f, 100f, 108f, 1800f, 364f, 64f, 80f, 1800f, 314f, 64f, 76f, 1800f, 263f, 64f, 80f },
        };

        public const string GlowingSword = "sword-ready";

        private static readonly float[] BandTops = { 406f, 355f, 305f };

        /// <summary>The pictures that stand now, from the back to the front.</summary>
        public static IReadOnlyList<DreamPicture> Pictures(DreamStay stay)
        {
            DreamRecord dream = stay.Dream;
            var all = new List<DreamPicture> { new DreamPicture("dream-0", new TableBox(0f, 0f, 1920f, 1080f)) };
            for (int band = 1; band < dream.OpenBands; band++) all.Add(new DreamPicture("stone-band-" + (band + 1), new TableBox(1639f, BandTops[band - 1], 228f, 32f)));
            if (dream.Poured > 0 || dream.Lit.Any(n => n > 0)) all.Add(new DreamPicture("stone-light-0", new TableBox(1531f, 383f, 389f, 220f)));
            for (int c = 0; c < LanternStone.Columns; c++)
                for (int band = 0; band < LanternStone.Bands && dream.Lit[c] >= LanternStone.FirstOf(band) + LanternStone.SizeOf(band); band++)
                {
                    float[] at = Lights[c];
                    all.Add(new DreamPicture("stone-light-" + (c + 1) + "-" + (band + 1), new TableBox(at[4 * band], at[4 * band + 1], at[4 * band + 2], at[4 * band + 3])));
                }
            all.AddRange(stay.Shades.Where(BossShades.ContainsKey).Select(id => BossShades[id]));
            if (stay.Ready.Count > 0) all.Add(new DreamPicture(GlowingSword, new TableBox(1016f, 575f, 492f, 344f), true));
            return all;
        }

        /// <summary>The enemy whose standing picture is the shade, or null where a boss's own shade stands there.</summary>
        public static string ShadeOf(DreamStay stay) => stay.Shades.Any(BossShades.ContainsKey) ? null : stay.Dream.Foe;

        /// <summary>The place whose name is called in amber, because waking waits on it.</summary>
        public static DreamSpot? Called(DreamStay stay) =>
            stay.EmbersWaiting.Count > 0 ? DreamSpot.Stone : stay.MustChooseKept ? DreamSpot.Swords : stay.Rested || stay.Pulled ? DreamSpot.Fire : (DreamSpot?)null;

        // ---- the card over the scene -------------------------------------------------------------------------------

        public const float CardPad = 48f, TitleGap = 12f, LineGap = 6f, ItemW = 464f, ItemPadX = 24f, ItemPadY = 14f, ItemGap = 14f, ButtonH = 72f, ButtonPadX = 34f, ButtonGap = 20f, BlockGap = 26f;

        /// <summary>A card without things to choose is as wide as two columns of them.</summary>
        public static int ColumnsOf(int items) => items > 8 ? 3 : 2;

        /// <summary>A tile of the list with its picture in a leather frame.</summary>
        public const float FrameX = 20f, FrameSize = 72f, FramePicture = 50f, FrameGap = 18f;

        private static readonly PortraitSize[] Portraits = { new PortraitSize(4, 232f, 300f, 200f, 24f), new PortraitSize(8, 192f, 190f, 106f, 21f), new PortraitSize(10, 158f, 140f, 62f, 18f) };

        /// <summary>The largest portraits of which <paramref name="items"/> stand on the screen together.</summary>
        public static PortraitSize PortraitOf(int items) => Portraits[items <= 8 ? 0 : items <= 24 ? 1 : 2];

        /// <summary>A card of figures is narrower than one of things to choose, one of something found as wide as its picture and words.</summary>
        public static float InnerW(DreamCard card)
        {
            if (card.Portraits && card.Items.Count > 0)
            {
                PortraitSize size = PortraitOf(card.Items.Count);
                return Math.Max(InnerW(0), size.Columns * (size.W + ItemGap) - ItemGap);
            }
            return card.Gains.Count > 0 ? 680f : card.Found != null ? 830f : InnerW(card.Items.Count);
        }

        public const float GainH = 60f, GainIcon = 46f, FoundW = 232f, FoundH = 240f, FoundGap = 34f;

        /// <summary>Over this many, their lines would not stand on the screen together, and their names stand alone.</summary>
        public const int NamesOnlyOver = 12;

        public static float InnerW(int items) => ColumnsOf(items) * (ItemW + ItemGap) - ItemGap;

        // ---- the words ---------------------------------------------------------------------------------------------

        public static string TagOf(DreamArrival arrival) => arrival == DreamArrival.Fall ? "" : arrival == DreamArrival.Night ? "夜の休憩" : "ボスのあとの休憩";

        /// <summary>How many things are still to be done at a place on this visit.</summary>
        public static int LeftAt(DreamSpot spot, DreamStay stay) => spot switch
        {
            DreamSpot.Stone => stay.EmbersWaiting.Count,
            DreamSpot.Swords => stay.MustChooseKept ? stay.Dream.Powers.Keeps : stay.SwordsLeft,
            _ => 0,
        };

        /// <summary>What a hover over a place's name says.</summary>
        public static string LineOf(DreamSpot spot, DreamStay stay)
        {
            switch (spot)
            {
                case DreamSpot.Stone:
                    return stay.EmbersWaiting.Count > 0 ? BossProofs.EmberNameOf(stay.EmbersWaiting[0]) + "を、石板に納めてください。" : "ためた灯を使って、最大HPや最大スタミナなどを増やせます。";
                case DreamSpot.Swords:
                    return stay.MustChooseKept ? "次の探索に引き継ぐ技を選んでください。"
                        : stay.SwordsLeft > 0 ? "光る剣を抜くと、派生技が基本技になります。"
                        : stay.Ready.Count > 0 ? "この休憩では、もう抜けません。" : "いま光っている剣はありません。";
                case DreamSpot.Fire:
                    return stay.EmbersWaiting.Count > 0 || stay.MustChooseKept ? "目を覚ます前に、まだ済ませることがあります。"
                        : stay.MayWake ? "目を覚まします。" : stay.SwordsLeft > 0 ? "休んで目を覚まします。休むと、剣は抜けません。" : "休んで目を覚まします。";
                case DreamSpot.Mist: return stay.Shades.Count == 0 ? "まだ影はいません。" : "戦った敵の影と、練習できます。";
                default: throw new ArgumentOutOfRangeException(nameof(spot), spot, "No such place.");
            }
        }

        private const string StayWord = "まだここにいる", CloseWord = "閉じる";

        private static DreamButton Close(string word = CloseWord) => new DreamButton { Label = word };

        public static string PracticeTitle(string enemyId) => "影との練習　" + NameOfEnemy(enemyId);

        public static string NameOfEnemy(string id) => Enemies.Find(id)?.Name ?? id;

        /// <summary>The card of a place. The stone has its own screen and a card only while a 火種 waits.</summary>
        public static DreamCard CardOf(DreamSpot spot, DreamStay stay)
        {
            switch (spot)
            {
                case DreamSpot.Fire: return Fire(stay);
                case DreamSpot.Swords: return stay.MustChooseKept ? Keep(stay) : Swords(stay);
                case DreamSpot.Stone: return stay.EmbersWaiting.Count > 0 ? Ember(stay) : null;
                case DreamSpot.Mist: return Mist(stay);
                default: throw new ArgumentOutOfRangeException(nameof(spot), spot, "No such place.");
            }
        }

        private static DreamCard Fire(DreamStay stay)
        {
            if (stay.EmbersWaiting.Count > 0)
                return new DreamCard
                {
                    Title = "火", Lines = new[] { BossProofs.EmberNameOf(stay.EmbersWaiting[0]) + "を、まだ石板に納めていません。目を覚ます前に納めます。" },
                    Buttons = new[] { new DreamButton { Label = "石板に納める", Go = DreamGo.Stone, Main = true }, Close(StayWord) },
                };
            if (stay.MustChooseKept)
                return new DreamCard
                {
                    Title = "火", Lines = new[] { "次の探索に引き継ぐ技を、まだ選んでいません。" },
                    Buttons = new[] { new DreamButton { Label = "引き継ぐ技を選ぶ", Go = DreamGo.Swords, Main = true }, Close(StayWord) },
                };
            if (stay.Arrival == DreamArrival.Fall)
                return new DreamCard
                {
                    Title = "火",
                    Lines = new[] { "目を覚ますと、1層の入口から始まります。体は元に戻っています。", "持っていく品は、入口のそばの「" + CampText.NameOf(true) + "」で選べます。" },
                    Buttons = new[] { new DreamButton { Label = "目を覚ます", Go = DreamGo.Wake, Main = true }, Close(StayWord) },
                };
            PlaceArt hp = PlaceArt.Header(HeaderBand.Pictures.Hp), stamina = PlaceArt.Header(HeaderBand.Pictures.Stamina);
            string where = stay.Arrival == DreamArrival.Night ? "休んだ場所へ戻ります。" : "次の層へ向かいます。";
            if (stay.MayWake)
                return new DreamCard
                {
                    Title = "火", Lines = new[] { (stay.Pulled ? "剣を抜いたので、火では休めません。体はそのままです。" : "体は休まりました。") + "目を覚ますと、" + where },
                    Buttons = new[] { new DreamButton { Label = "目を覚ます", Go = DreamGo.Wake, Main = true }, Close(StayWord) },
                };
            (int toHp, int toStamina, int ofStamina) = stay.AfterRest;
            return new DreamCard
            {
                Title = "火",
                Lines = stay.SwordsLeft > 0 ? new[] { "休むと、光る剣は抜けません。" } : Array.Empty<string>(),
                Gains = new[]
                {
                    new DreamGain { Art = hp, From = N(stay.Hp), To = N(toHp), Of = N(stay.MaxHp) },
                    new DreamGain { Art = stamina, From = N(stay.Stamina), To = N(toStamina), Of = N(ofStamina) },
                    stay.Arrival == DreamArrival.Night
                        ? new DreamGain { Art = PlaceArt.Header(HeaderBand.Pictures.Night), Into = PlaceArt.Header(HeaderBand.Pictures.Sun), Text = "朝になり、" + where }
                        : new DreamGain { Art = PlaceArt.Header(HeaderBand.Pictures.Of(HeaderPlaceArt.Layer)), Text = where },
                },
                Buttons = new[] { new DreamButton { Label = "休んで目を覚ます", Go = DreamGo.Wake, Act = _ => stay.Rest(), Main = true }, Close(StayWord) },
            };
        }

        private static string N(int n) => n.ToString(System.Globalization.CultureInfo.InvariantCulture);

        private static DreamCard Swords(DreamStay stay)
        {
            var lines = new List<string>();
            var buttons = new List<DreamButton>();
            int left = stay.SwordsLeft;
            if (left > 0)
            {
                lines.Add("光る剣を抜くと、その派生技が基本技になり、「技一覧」で選んで持っていけます。" + (stay.Arrival == DreamArrival.Fall ? "" : "抜いたら、火では休めません。"));
                lines.Add(stay.Arrival == DreamArrival.Fall ? "何本でも抜けます。" : "この休憩で抜けるのは、あと" + left + "本です。");
                buttons.Add(new DreamButton { Label = "抜く", Least = 1, Act = ids => { foreach (string id in ids) stay.Pull(id); }, Main = true });
            }
            else if (stay.Ready.Count > 0) lines.Add(stay.Rested ? "火で休んだので、この休憩では剣を抜けません。" : "この休憩では、もう剣を抜けません。");
            else lines.Add("いま光っている剣はありません。戦いで派生技を" + CommandCore.CommandRules.UsesToLearn + "回出すと、剣が光ります。");
            if (stay.Record.Learned.Count > 0) lines.Add("基本技にした派生技: " + string.Join("、", stay.Record.Learned.Select(CommandText.NameOf)));
            if (stay.Keepable.Count > 0) buttons.Add(new DreamButton { Label = "引き継ぐ技を選び直す", Go = DreamGo.Swords });
            buttons.Add(Close());
            return new DreamCard
            {
                Title = "剣の輪", Lines = lines, Most = left, Buttons = buttons,
                Items = left > 0 ? stay.Ready.Select(TechniqueOf).ToList() : (IReadOnlyList<DreamItem>)Array.Empty<DreamItem>(),
            };
        }

        /// <summary>The techniques found on the last run, of which the stone's 器 lets some through the fall.</summary>
        public static DreamCard Keep(DreamStay stay) => new DreamCard
        {
            Title = "引き継ぐ技",
            Lines = new[] { "前の探索で使えた技から、" + stay.Dream.Powers.Keeps + "つまで選べます。選んだ技は、次の探索でも最初から使えます。" },
            Items = stay.Keepable.Select(TechniqueOf).ToList(),
            Most = stay.Dream.Powers.Keeps,
            Buttons = new[] { new DreamButton { Label = "引き継ぐ", Least = 1, Act = stay.Keep, Main = true }, Close(StayWord) },
        };

        private static DreamItem TechniqueOf(string id)
        {
            TechniqueEntry entry = TechniquePrep.Entry(id);
            return new DreamItem { Id = id, Name = entry.Name, Text = entry.Text };
        }

        private static DreamCard Ember(DreamStay stay)
        {
            string boss = stay.EmbersWaiting[0];
            int placed = stay.Dream.Embers.Count + 1, band = LanternStone.OpenBands(placed);
            string opens = band > stay.Dream.OpenBands ? "納めると、石板の「" + StoneTable.Band(band - 1).Name + "」の帯が開きます。" : "";
            return new DreamCard
            {
                Title = BossProofs.EmberNameOf(boss),
                Lines = new[] { opens + "次の中から1つを選ぶと、これからの探索でずっと続きます。" },
                Items = ((EmberGift[])Enum.GetValues(typeof(EmberGift))).Where(g => !stay.Dream.Has(g)).Select(GiftOf).ToList(),
                Most = 1,
                Buttons = new[] { new DreamButton { Label = "納める", Least = 1, Act = ids => stay.Place(boss, (EmberGift)Enum.Parse(typeof(EmberGift), ids[0])), Main = true }, Close(StayWord) },
            };
        }

        private static DreamItem GiftOf(EmberGift gift)
        {
            (string name, string text, PlaceArt art) = gift switch
            {
                EmberGift.Fire => ("火で体を全部治す", "火で休むと戻るHP " + DreamRecord.UsualRestPercent + "% → 全部", PlaceArt.Header(HeaderBand.Pictures.Hp)),
                EmberGift.FightAgain => ("負けた戦いをやり直す", "1回の探索で1度、その戦いを始めからやり直せる", PlaceArt.Header(HeaderBand.Pictures.Of(HeaderButtonKind.Techniques))),
                EmberGift.WinStamina => ("勝って戻るスタミナを増やす", "戦いに勝つと戻るスタミナ " + StaminaRules.WinRecovery + " → " + StaminaRules.WinRecoveryRaised, PlaceArt.Header(HeaderBand.Pictures.Stamina)),
                EmberGift.LongerStay => ("層にいられる日を延ばす", "階層ボスが来る夜 " + LayerClock.UsualDays + "日目 → " + (LayerClock.UsualDays + 1) + "日目", PlaceArt.Header(HeaderBand.Pictures.Sun)),
                EmberGift.Return => ("行った場所へ一度に戻る", "1日に1度、離れた場所へもスタミナを使わずに戻れる", PlaceArt.Header(HeaderBand.Pictures.Of(HeaderPlaceArt.Layer))),
                _ => throw new ArgumentOutOfRangeException(nameof(gift), gift, "No such gift."),
            };
            return new DreamItem { Id = gift.ToString(), Name = name, Text = text, Art = art };
        }

        private static DreamCard Mist(DreamStay stay)
        {
            IReadOnlyList<string> shades = stay.Shades;
            if (shades.Count == 0) return new DreamCard { Title = "霧の影", Lines = new[] { "まだ影はいません。戦った敵の影が、ここに立ちます。" }, Buttons = new[] { Close() } };
            return new DreamCard
            {
                Title = "霧の影",
                Lines = new[] { "戦った敵の影と、何回でも練習できます。傷は負わず、報酬も、技を出した回数も残りません。" },
                Items = shades.Select(id => new DreamItem { Id = id, Name = NameOfEnemy(id), Art = PlaceArt.Shade(id) }).ToList(),
                Most = 1, Portraits = true,
                Buttons = new[] { new DreamButton { Label = "練習する", Least = 1, Go = DreamGo.Practice, Main = true }, Close() },
            };
        }
    }
}
