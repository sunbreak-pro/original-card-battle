// 灰の夢 as its scene draws it: where the pictures, the places to press and their names stand (CAMP_FACILITIES_DESIGN.md §7.7),
// and the card each place opens, its words and what its buttons do (§7.1–§7.5). Trial.Meta's DreamScene draws what this says.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using Depiction.Bridge;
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
        Hut,
        Hall,
    }

    /// <summary>A place to press: the area, its name's centre.</summary>
    public readonly struct DreamPlace
    {
        public DreamPlace(DreamSpot spot, string name, TableBox hit, float pinX, float pinY)
        {
            Spot = spot;
            Name = name;
            Hit = hit;
            PinX = pinX;
            PinY = pinY;
        }

        public DreamSpot Spot { get; }
        public string Name { get; }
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
        Table,
        Stone,
        Swords,
        Practice,
        Journal,
    }

    public sealed class DreamItem
    {
        public string Id = "", Name = "", Text = "";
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
    }

    public sealed class DreamCard
    {
        public string Title = "";
        public IReadOnlyList<string> Lines = Array.Empty<string>();

        /// <summary>What may be chosen, up to <see cref="Most"/> of it.</summary>
        public IReadOnlyList<DreamItem> Items = Array.Empty<DreamItem>();

        public int Most;
        public IReadOnlyList<DreamButton> Buttons = Array.Empty<DreamButton>();
    }

    public static class DreamTable
    {
        public const string PlaceName = "灰の夢";

        // ---- the scene ---------------------------------------------------------------------------------------------

        /// <summary>In drawing order: one over another takes the press, so 火 and 剣の輪 come last.</summary>
        private static readonly DreamPlace[] AllPlaces =
        {
            new DreamPlace(DreamSpot.Mist, "霧の影", new TableBox(700f, 160f, 630f, 335f), 1114f, 140f),
            new DreamPlace(DreamSpot.Hall, "手記の広間", new TableBox(0f, 260f, 365f, 370f), 230f, 670f),
            new DreamPlace(DreamSpot.Hut, "薬棚の小屋", new TableBox(384f, 335f, 244f, 240f), 499f, 302f),
            new DreamPlace(DreamSpot.Stone, "灯の石板", new TableBox(1605f, 240f, 290f, 320f), 1750f, 178f),
            new DreamPlace(DreamSpot.Fire, "火", new TableBox(840f, 500f, 260f, 220f), 970f, 475f),
            new DreamPlace(DreamSpot.Swords, "剣の輪", new TableBox(1240f, 600f, 130f, 280f), 1306f, 918f),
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

        public static IReadOnlyList<DreamPlace> Places(DreamRecord dream) =>
            AllPlaces.Where(p => p.Spot != DreamSpot.Hut || dream.HutOpen).Where(p => p.Spot != DreamSpot.Hall || dream.LevelOf(DreamFacility.Hall) > 0).ToList();

        /// <summary>The pictures that stand now, from the back to the front.</summary>
        public static IReadOnlyList<DreamPicture> Pictures(DreamStay stay)
        {
            DreamRecord dream = stay.Dream;
            var all = new List<DreamPicture> { new DreamPicture("dream-0", new TableBox(0f, 0f, 1920f, 1080f)) };
            if (dream.HutOpen) all.Add(new DreamPicture("hut", new TableBox(367f, 316f, 356f, 344f)));
            if (dream.LevelOf(DreamFacility.Hall) > 0) all.Add(new DreamPicture("hall", new TableBox(0f, 216f, 404f, 444f)));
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

        /// <summary>Over this many, their lines would not stand on the screen together, and their names stand alone.</summary>
        public const int NamesOnlyOver = 12;

        public static float InnerW(int items) => ColumnsOf(items) * (ItemW + ItemGap) - ItemGap;

        // ---- the words ---------------------------------------------------------------------------------------------

        public static string TagOf(DreamArrival arrival) => arrival == DreamArrival.Fall ? "" : arrival == DreamArrival.Night ? "夜の休憩" : "ボスのあとの休憩";

        /// <summary>The line at the scene's foot, until the explorer may wake.</summary>
        public static string HintOf(DreamStay stay)
        {
            if (stay.EmbersWaiting.Count > 0) return BossProofs.EmberNameOf(stay.EmbersWaiting[0]) + "が、ランタンの中で燃えています。灯の石板に納めてください。";
            if (stay.MustChooseKept) return "剣の輪で、次の探索に引き継ぐ技を選んでください。";
            if (stay.Arrival == DreamArrival.Fall) return "支度ができたら、火のそばで目を覚まします。流派と技は、上の「" + HeaderBand.TechniquesWord + "」で変えられます。";
            if (stay.MayWake) return "火のそばで、目を覚ませます。";
            return stay.SwordsLeft > 0 ? "火で休むか、光る剣を抜くか、どちらか1つを選べます。" : "火のそばで休めます。";
        }

        private const string StayWord = "まだここにいる", CloseWord = "閉じる";

        private static DreamButton Close(string word = CloseWord) => new DreamButton { Label = word };

        public static string PracticeTitle(string enemyId) => "影との練習　" + NameOfEnemy(enemyId);

        public static string NameOfEnemy(string id) => Enemies.Find(id)?.Name ?? id;

        /// <summary>The card of a place. The stone has its own screen and a card only while a 火種 waits.</summary>
        /// <param name="supplies">After a fall: the names of the supplies the explorer will set out with.</param>
        public static DreamCard CardOf(DreamSpot spot, DreamStay stay, IReadOnlyList<string> supplies = null)
        {
            switch (spot)
            {
                case DreamSpot.Fire: return Fire(stay, supplies ?? Array.Empty<string>());
                case DreamSpot.Swords: return stay.MustChooseKept ? Keep(stay) : Swords(stay);
                case DreamSpot.Stone: return stay.EmbersWaiting.Count > 0 ? Ember(stay) : null;
                case DreamSpot.Mist: return Mist(stay);
                case DreamSpot.Hut: return Hut(stay);
                case DreamSpot.Hall: return Hall(stay);
                default: throw new ArgumentOutOfRangeException(nameof(spot), spot, "No such place.");
            }
        }

        private static DreamCard Fire(DreamStay stay, IReadOnlyList<string> supplies)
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
                    Lines = new[] { "目を覚ますと、1層の入口から始まります。体は元に戻っています。", "持っていく品: " + (supplies.Count == 0 ? "なし" : string.Join("、", supplies)) },
                    Buttons = new[] { new DreamButton { Label = "目を覚ます", Go = DreamGo.Wake, Main = true }, new DreamButton { Label = "品を選ぶ", Go = DreamGo.Table }, Close(StayWord) },
                };
            string where = stay.Arrival == DreamArrival.Night ? "休んだ場所へ戻ります。" : "次の層へ向かいます。";
            if (stay.MayWake)
                return new DreamCard
                {
                    Title = "火", Lines = new[] { (stay.Pulled ? "剣を抜いたので、火では休めません。体はそのままです。" : "体は休まりました。") + "目を覚ますと、" + where },
                    Buttons = new[] { new DreamButton { Label = "目を覚ます", Go = DreamGo.Wake, Main = true }, Close(StayWord) },
                };
            var lines = new List<string> { "休むと、HPが" + stay.Dream.RestPercent + "%戻り、スタミナが全部戻ります。" + (stay.Arrival == DreamArrival.Night ? "朝になり、" : "") + where };
            if (stay.SwordsLeft > 0) lines.Add("休むと、光る剣は抜けません。");
            return new DreamCard
            {
                Title = "火", Lines = lines,
                Buttons = new[] { new DreamButton { Label = "休んで目を覚ます", Go = DreamGo.Wake, Act = _ => stay.Rest(), Main = true }, Close(StayWord) },
            };
        }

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
                Lines = new[] { opens + "火を届ける施設を、1つ選んでください。" },
                Items = ((DreamFacility[])Enum.GetValues(typeof(DreamFacility))).Where(stay.Dream.CanChoose).Select(f => FacilityOf(f, stay.Dream.LevelOf(f))).ToList(),
                Most = 1,
                Buttons = new[] { new DreamButton { Label = "納める", Least = 1, Act = ids => stay.Place(boss, (DreamFacility)Enum.Parse(typeof(DreamFacility), ids[0])), Main = true }, Close(StayWord) },
            };
        }

        private static DreamItem FacilityOf(DreamFacility facility, int level)
        {
            (string name, string text) = facility switch
            {
                DreamFacility.Fire => ("火を強くする", "休むと戻るHPが、30%から40%になります。"),
                DreamFacility.Swords => ("剣の輪を強くする", "休憩で抜ける剣が、1本から2本になります。"),
                DreamFacility.Hut => level == 0 ? ("薬棚の小屋を開く", "持っていける品の種類が増えます。") : ("薬棚の小屋を強くする", "夜の休憩でも、品を1つ補えます。"),
                _ => level == 0 ? ("手記の広間を開く", "会った敵の、まだ見ていない技を1つ読み解けます。") : ("手記の広間を強くする", "読み解ける技が2つになります。"),
            };
            return new DreamItem { Id = facility.ToString(), Name = name, Text = text };
        }

        private static DreamCard Mist(DreamStay stay)
        {
            IReadOnlyList<string> shades = stay.Shades;
            if (shades.Count == 0) return new DreamCard { Title = "霧の影", Lines = new[] { "まだ影はいません。戦った敵の影が、ここに立ちます。" }, Buttons = new[] { Close() } };
            return new DreamCard
            {
                Title = "霧の影",
                Lines = new[] { "戦った敵の影と、何回でも練習できます。傷は負わず、報酬もありません。派生技を出した回数にも数えません。" },
                Items = shades.Select(id => new DreamItem { Id = id, Name = NameOfEnemy(id), Text = "" }).ToList(),
                Most = 1,
                Buttons = new[] { new DreamButton { Label = "練習する", Least = 1, Go = DreamGo.Practice, Main = true }, Close() },
            };
        }

        private static DreamCard Hut(DreamStay stay)
        {
            if (stay.Arrival == DreamArrival.Fall)
                return new DreamCard
                {
                    Title = "薬棚の小屋", Lines = new[] { "次の探索に持っていく品を選びます。" },
                    Buttons = new[] { new DreamButton { Label = "品を選ぶ", Go = DreamGo.Table, Main = true }, Close() },
                };
            if (stay.SuppliesLeft == 0)
                return new DreamCard
                {
                    Title = "薬棚の小屋",
                    Lines = new[] { stay.Arrival == DreamArrival.Night && stay.Dream.SuppliesPerRest == 0 ? "夜の休憩では使えません。小屋を強くすると、品を1つ補えます。" : "いまは補えません。品の枠がいっぱいか、この休憩の分を補い終えています。" },
                    Buttons = new[] { Close() },
                };
            return new DreamCard
            {
                Title = "薬棚の小屋", Lines = new[] { "空いた枠に、品を" + stay.SuppliesLeft + "つまで補えます。" },
                Items = DreamRules.Supplies(stay.Dream).Select(id => new DreamItem { Id = id, Name = ExplorationText.ItemName(id), Text = ExplorationText.ItemNote(id) }).ToList(),
                Most = stay.SuppliesLeft,
                Buttons = new[] { new DreamButton { Label = "持っていく", Least = 1, Act = ids => { foreach (string id in ids) stay.Stock(id); }, Main = true }, Close() },
            };
        }

        private static DreamCard Hall(DreamStay stay)
        {
            var journal = new DreamButton { Label = "手記を開く", Go = DreamGo.Journal };
            IReadOnlyList<string> readable = stay.ReadsLeft > 0 ? stay.Readable : Array.Empty<string>();
            string line = stay.Arrival == DreamArrival.Night ? "書いた手記を読み返せます。読み解けるのは、倒れて来たときと、ボスを倒して来たときです。"
                : stay.ReadsLeft == 0 ? "いまは、これ以上読み解けません。"
                : readable.Count == 0 ? "会った敵の技は、もう全部見ています。"
                : "会った敵の、まだ見ていない技を読み解けます。あと" + stay.ReadsLeft + "つです。";
            var buttons = new List<DreamButton>();
            if (readable.Count > 0) buttons.Add(new DreamButton { Label = "読み解く", Least = 1, Go = DreamGo.Again, Act = ids => stay.Read(ids[0]), Main = true });
            buttons.Add(journal);
            buttons.Add(Close());
            return new DreamCard
            {
                Title = "手記の広間", Lines = new[] { line }, Most = readable.Count > 0 ? 1 : 0, Buttons = buttons,
                Items = readable.Select(id => new DreamItem { Id = id, Name = NameOfEnemy(id), Text = "" }).ToList(),
            };
        }
    }
}
