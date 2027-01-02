// Where everything of the shared header band (#1074) stands, its words, its line icons and its CSS. The band is the
// exploration's band made common to the base, 「支度の卓」, the exploration and the battle, lowered from its 96 px to 80
// and then, with its texts and icons, to 64 (Koudai-san, 2026-11-29 and 2027-01-02), after the design canvas's 「共通ヘッダー」 (docs/mockups/2026-11-28-common-header/header.dc.html): on the left the place, a rule, the
// calendar, HP, stamina, the light and the pack with its three items packed one after another; on the right the buttons (the owned cards with the deck's count, the map, the techniques, the journal, the settings).
// A picture stands without its word: a hover says it on a slip of paper (Koudai-san, 2027-01-02).
//
// It lives here, engine-free, so the four screens read the same constants and `dotnet test` holds them
// (Trial.Bridge.Tests/HeaderBandTests): the band is as tall as the exploration map's top (StrataLayout.StageTop), every
// text is 16 px or more, amber stays on the stamina and the deck's count, and a button's bubble opens below the band.
// The widths of the texts are the screen's to measure; every x derived from them is computed here.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using Depiction;

namespace Trial.Bridge
{
    /// <summary>How wide the place (its picture, name, tags and chip) stands.</summary>
    public enum HeaderPlaceWidth
    {
        /// <summary>As wide as what it holds: the calendar, HP and stamina follow it, so they shift from screen to screen.</summary>
        Packed,

        /// <summary>At least <see cref="HeaderBand.FixedPlaceW"/>: the calendar, HP and stamina keep one place on every screen.</summary>
        Fixed,
    }

    /// <summary>The buttons' boxes on the right of the band, for the buttons that stand.</summary>
    public sealed class HeaderButtonRow
    {
        private readonly Dictionary<HeaderButtonKind, TableBox> _boxes = new Dictionary<HeaderButtonKind, TableBox>();

        internal void Add(HeaderButtonKind kind, TableBox box) => _boxes[kind] = box;

        public bool Has(HeaderButtonKind kind) => _boxes.ContainsKey(kind);

        public TableBox Box(HeaderButtonKind kind) =>
            _boxes.TryGetValue(kind, out TableBox b) ? b : throw new ArgumentException("The " + kind + " button does not stand in this row.", nameof(kind));

        /// <summary>The left edge of the row (the first button's).</summary>
        public float Left { get; internal set; }
    }

    /// <summary>Where the left side's groups stand: the place, the calendar, HP, stamina.</summary>
    public sealed class HeaderLeftRow
    {
        public float PlaceX, PlaceW;

        /// <summary>False: the row holds no calendar, and HP stands where it would have.</summary>
        public bool HasCalendar;

        /// <summary>Only meaningful while <see cref="HasCalendar"/>.</summary>
        public float CalendarX;

        public float HpX, StaminaX, LightX, PackX;

        /// <summary>The right edge of the last group that stands: the buttons should start after it.</summary>
        public float Right;
    }

    public static class HeaderBand
    {
        // ---- the band ------------------------------------------------------------------------------------------

        public const float StageW = 1920f;

        /// <summary>The band's height, its 1 px bottom rule included (border-box).</summary>
        public const float H = 64f;

        public const float BorderBottom = 1f;

        /// <summary>The content box the items are centred in.</summary>
        public const float InnerH = H - BorderBottom;

        public const float PadX = 28f;

        /// <summary>Between the left side's groups (the place, the calendar, HP, stamina).</summary>
        public const float Gap = 28f;

        public static readonly TableBox Band = new TableBox(0f, 0f, StageW, H);

        /// <summary>
        /// The one switch over the place's width (#1074: Koudai-san asked for the items packed to the left; if the shift
        /// from screen to screen shows in Unity, this turns to <see cref="HeaderPlaceWidth.Fixed"/>).
        /// </summary>
        public static readonly HeaderPlaceWidth PlaceWidth = HeaderPlaceWidth.Packed;

        /// <summary>
        /// The fixed place's width: room for the longest title (「第 7 層　爛れた世界樹の間」) with the battle's two tags.
        /// A wider place still takes its own width.
        /// </summary>
        public const float FixedPlaceW = 640f;

        // ---- the place: its picture, its name, its tags and the chip back ---------------------------------------

        public const float PlaceIcon = 36f, PlaceGap = 7f;

        /// <summary>Between the name, each tag and the chip back.</summary>
        public const float TagGap = 20f;

        /// <summary>The chip back to the base: 18 px on a 26 px line, 12 px each side, a 1 px frame. A tag is its words alone.</summary>
        public const float ChipLine = 26f, ChipPadX = 12f, ChipBorder = 1f, ChipH = ChipLine + 2f * ChipBorder;

        public static float ChipW(float textW) => textW + 2f * (ChipPadX + ChipBorder);

        /// <summary>The place's runs from its left: the picture, the name, each tag, the chip back (0 when none). Their x.</summary>
        public static float[] PlaceXs(float nameW, IReadOnlyList<float> tagWs, float backW)
        {
            var widths = new List<float> { nameW };
            if (tagWs != null) widths.AddRange(tagWs);
            if (backW > 0f) widths.Add(backW);
            return new[] { 0f }.Concat(DepartTable.RowFrom(PlaceIcon + PlaceGap, TagGap, widths.ToArray())).ToArray();
        }

        /// <summary>What the place holds, end to end.</summary>
        public static float PlaceContentW(float nameW, IReadOnlyList<float> tagWs, float backW)
        {
            float w = PlaceIcon + PlaceGap + nameW;
            if (tagWs != null)
                foreach (float t in tagWs) w += TagGap + t;
            if (backW > 0f) w += TagGap + backW;
            return w;
        }

        /// <summary>The place's width under a switch.</summary>
        public static float PlaceW(float contentW, HeaderPlaceWidth mode) => mode == HeaderPlaceWidth.Fixed ? Math.Max(FixedPlaceW, contentW) : contentW;

        // ---- on the battle's painted lintel ------------------------------------------------------------------------

        /// <summary>How far down the shade under the texts reaches there: over the iron rail (y 58–73).</summary>
        public const float FrameShadeH = 73f;

        /// <summary>The buttons' row ends this much further in there: the lintel's corner fitting (x 1847 on, y 47 on) would run under the last label.</summary>
        public const float FrameButtonsInset = 56f;

        // ---- the calendar, HP and stamina --------------------------------------------------------------------------

        /// <summary>Between a figure's picture and its runs, and before its note.</summary>
        public const float FigureGap = 7f, NoteGap = 20f;

        /// <summary>The sun or the moon that comes next, before the count of moves left until it.</summary>
        public const float NextIcon = 26f, NextGap = 5f;

        public const float CalendarIcon = 36f, HeartIcon = 36f, StaminaPip = 36f, LanternIcon = 36f;

        /// <summary>The days' number stands 2 px off 「残り」 and 「日」.</summary>
        public const float DaysMargin = 2f;

        /// <summary>A space of the words, from which a figure's gap reads as one.</summary>
        public const float SpaceW = 5f;

        /// <summary>A figure's runs from its left: the picture, the lead, the number, the tail, the note (0 when none). Their x.</summary>
        public static float[] FigureXs(float iconW, HeaderFigure f, float leadW, float numberW, float tailW, float noteW = 0f)
        {
            var xs = new float[5];
            float x = iconW + FigureGap;
            xs[0] = 0f;
            xs[1] = x;
            if (f.Lead.Length > 0) x += leadW + f.LeadGap;
            xs[2] = x;
            x += numberW;
            if (f.Tail.Length > 0) x += f.TailGap;
            xs[3] = x;
            if (f.Tail.Length > 0) x += tailW;
            xs[4] = noteW > 0f ? x + NoteGap : x;
            return xs;
        }

        /// <summary>A figure end to end.</summary>
        public static float FigureW(float iconW, HeaderFigure f, float leadW, float numberW, float tailW, float noteW = 0f)
        {
            float[] xs = FigureXs(iconW, f, leadW, numberW, tailW, noteW);
            return xs[4] + noteW;
        }

        /// <summary>
        /// The left side: the place from the band's padding, then the calendar, HP and stamina, a <see cref="Gap"/> apart.
        /// Without <paramref name="withCalendar"/> the calendar takes no slot (and no gap): HP follows the place. A stamina
        /// of no width (the command battle counts it under the band) takes none either, and the light follows HP; nor does a light or a pack of no width.
        /// </summary>
        public static HeaderLeftRow LeftRow(float placeW, float calendarW, float hpW, float staminaW, bool withCalendar = true, float lightW = 0f, float packW = 0f)
        {
            float[] xs = withCalendar
                ? DepartTable.RowFrom(PadX, Gap, placeW, calendarW, hpW, staminaW)
                : DepartTable.RowFrom(PadX, Gap, placeW, hpW, staminaW);
            int hp = withCalendar ? 2 : 1;
            float body = staminaW > 0f ? xs[hp + 1] + staminaW : xs[hp] + hpW, lit = lightW > 0f ? body + Gap + lightW : body;
            return new HeaderLeftRow
            {
                PlaceX = xs[0],
                PlaceW = placeW,
                HasCalendar = withCalendar,
                CalendarX = withCalendar ? xs[1] : xs[hp],
                HpX = xs[hp],
                StaminaX = xs[hp + 1],
                LightX = body + Gap,
                PackX = lit + PackGap,
                Right = packW > 0f ? lit + PackGap + packW : lit,
            };
        }

        // ---- the pack and the three items beside it ----------------------------------------------------------------

        /// <summary>The pack button's own padding stands between it and the figure before it.</summary>
        public const float PackGap = Gap - ButtonPadX;

        /// <summary>The leather strip the three frames are sewn to, and a frame's picture (its dark middle is 7/10 of it).</summary>
        public const float StripX = ButtonIcon + 2f * ButtonPadX + 4f, StripH = 58f, StripPad = 6f, StripEdge = 20f, SlotSize = 46f, SlotGap = 4f, SlotPicture = 33f;

        public const float StripY = (InnerH - StripH) / 2f;

        public static float StripW(int slots) => 2f * StripPad + slots * SlotSize + Math.Max(0, slots - 1) * SlotGap;

        /// <summary>The pack with its items; the button alone where the items are not shown.</summary>
        public static float PackW(int slots) => slots > 0 ? StripX + StripW(slots) : ButtonW;

        /// <summary>The pack's button, and frame <paramref name="index"/>, in a pack that starts at <paramref name="packX"/>.</summary>
        public static TableBox PackBox(float packX) => new TableBox(packX, ButtonY, ButtonW, ButtonH);

        public static TableBox SlotBox(float packX, int index) =>
            new TableBox(packX + StripX + StripPad + index * (SlotSize + SlotGap), (InnerH - SlotSize) / 2f, SlotSize, SlotSize);

        /// <summary>
        /// The least room the left side keeps before the buttons' row: the band's own gap between groups, so the stamina
        /// stands off the first button as far as the groups stand off each other.
        /// </summary>
        public const float ButtonsClearance = Gap;

        /// <summary>
        /// Whether a left row laid out with a frozen calendar's long note (CalendarText.Note) leaves
        /// <see cref="ButtonsClearance"/> before the buttons' left edge. When it does not, the band shows the short note
        /// (<see cref="HeaderCalendar.Shortened"/>) instead, so the note never runs under the buttons (#1074).
        /// </summary>
        public static bool Fits(HeaderLeftRow row, float buttonsLeft) =>
            row != null && row.Right <= buttonsLeft - ButtonsClearance;

        /// <summary>
        /// The place's name without its bracketed region (「第 7 層　爛れた世界樹の間（寄生の領域）」), for a row that does not
        /// fit even without a frozen calendar's note: with every button standing, the battle's two tags leave the longest title no room.
        /// </summary>
        public static string ShortPlace(string name)
        {
            int at = name == null ? -1 : name.IndexOf('（');
            return at > 0 && name.EndsWith("）", StringComparison.Ordinal) ? name.Substring(0, at) : name ?? "";
        }

        // ---- the buttons ------------------------------------------------------------------------------------------

        /// <summary>
        /// A button: its picture on the bare band, 52 tall, 6 px each side that take the pointer with it. A lit one stands on a
        /// line of amber, with a light that breathes behind its picture.
        /// </summary>
        public const float ButtonH = 52f, ButtonPadX = 6f, ButtonIcon = 36f, ButtonGap = 14f, ButtonW = ButtonIcon + 2f * ButtonPadX;

        /// <summary>The light reaches this far past a lit button's picture, and a beat of it takes this long.</summary>
        public const float GlowReach = 14f, GlowMs = 2600f;

        /// <summary>The buttons on the right, left to right. The pack stands on the left, with its items.</summary>
        public static readonly IReadOnlyList<HeaderButtonKind> Buttons = new[]
        {
            HeaderButtonKind.OwnedCards, HeaderButtonKind.Map, HeaderButtonKind.Techniques, HeaderButtonKind.Journal, HeaderButtonKind.Settings,
        };

        /// <summary>Every button the band can hold, left to right.</summary>
        public static readonly IReadOnlyList<HeaderButtonKind> Every = new[] { HeaderButtonKind.Pack }.Concat(Buttons).ToArray();

        /// <summary>The buttons stand centred in the content box.</summary>
        public const float ButtonY = (InnerH - ButtonH) / 2f;

        /// <summary>A disabled button (the exploration's owned cards while a card waits, the battle's once it is over).</summary>
        public const float DisabledOpacity = 0.45f;

        public const float ButtonIconTop = (ButtonH - ButtonIcon) / 2f;

        /// <summary>
        /// The buttons right-aligned, the last picture on the band's padding, in the order of <see cref="Buttons"/>; the rest
        /// close up over one that does not stand.
        /// </summary>
        public static HeaderButtonRow ButtonRow(Func<HeaderButtonKind, bool> stands, float inset = 0f)
        {
            HeaderButtonKind[] kinds = Buttons.Where(stands).ToArray();
            float right = StageW - PadX + ButtonPadX - inset, step = ButtonW + ButtonGap;
            var row = new HeaderButtonRow { Left = right - kinds.Length * step + ButtonGap };
            for (int i = 0; i < kinds.Length; i++) row.Add(kinds[i], new TableBox(row.Left + i * step, ButtonY, ButtonW, ButtonH));
            return row;
        }

        // ---- the deck's count on the owned cards' corner ---------------------------------------------------------

        /// <summary>
        /// The count's pill: on the picture's upper right corner, 30 × 24 at least, 6 px each side.
        /// </summary>
        public const float BadgeX = 26f, BadgeMinW = 30f, BadgeH = 24f, BadgePadX = 6f;

        public static TableBox BadgeBox(TableBox button, float textW)
        {
            float w = Math.Max(BadgeMinW, textW + 2f * BadgePadX);
            return new TableBox(button.X + BadgeX, button.Y, w, BadgeH);
        }

        // ---- what is new in the journal -----------------------------------------------------------------------------

        /// <summary>A blob of red wax on the journal's upper right corner.</summary>
        public const float SealSize = 30f, SealX = 25f, SealY = -4f;

        public static TableBox SealBox(TableBox button) => new TableBox(button.X + SealX, button.Y + SealY, SealSize, SealSize);

        /// <summary>The count on it, which has room for one figure: 「9+」 from ten.</summary>
        public static string NewsOf(int count) => count > 9 ? "9+" : N(Math.Max(0, count));

        // ---- a hover's slip of paper ------------------------------------------------------------------------------

        /// <summary>The slip opens 8 px under the band (never over it).</summary>
        public const float TipGap = 8f;

        /// <summary>The slip's padding, its torn edge's width, and its lines.</summary>
        public const float TipPadX = 22f, TipPadY = 15f, TipEdge = 24f, TipTitleLine = 30f, TipLine = 27f, TipMaxTextW = 420f;

        /// <summary>The slip under the box it speaks of: centred on it and held on the stage.</summary>
        public static TableBox TipBox(TableBox over, float textW, float textH)
        {
            float w = textW + 2f * TipPadX, h = textH + 2f * TipPadY;
            return new TableBox(Math.Max(PadX, Math.Min(over.X + over.W / 2f - w / 2f, StageW - PadX - w)), H + TipGap, w, h);
        }

        // ---- the words --------------------------------------------------------------------------------------------

        /// <summary>The base's and the table's place.</summary>
        public const string BaseName = "拠点";

        public const string TableTag = "支度の卓";

        /// <summary>The chip on the table that leads back to the base.</summary>
        public const string BackWord = "拠点へ戻る";

        public const string DaysLead = "残り";
        public const string DaysTail = "日";

        /// <summary>The note of a frozen calendar when the screen gives none of its own.</summary>
        public const string FrozenNote = "暦は止まっている";

        public const string OwnedCardsWord = "所持カード";
        public const string MapWord = "地図";

        /// <summary>The map's button on the exploration, where the map is the screen itself.</summary>
        public const string ExploreWord = "探索";

        public const string TechniquesWord = "技一覧";
        public const string JournalWord = "手記";
        public const string SettingsWord = "設定";
        public const string PackWord = "リュック";
        public const string HpWord = "HP", StaminaWord = "スタミナ", LightWord = "灯";
        public const string HpLine = "0 になると倒れます。", StaminaLine = "戦闘の行動と、地図での移動に使います。", LightLine = "灰の夢の石板に注ぐ灯です。夜の地図を照らすのにも使います。";

        /// <summary>
        /// What each button's slip says on a screen: what it opens and its key, as the exploration's band named them. J and
        /// Esc open the journal and the settings on every screen, M the map in battle and T the techniques wherever their button stands; I opens the pack and C the owned cards on the exploration and in
        /// battle (the base and the table have no such key), so elsewhere the slip names none.
        /// </summary>
        public static string TipOf(HeaderScreen screen, HeaderButtonKind kind)
        {
            switch (kind)
            {
                case HeaderButtonKind.Pack: return screen == HeaderScreen.Explore || screen == HeaderScreen.Battle ? PackWord + "（I）" : PackWord;
                case HeaderButtonKind.OwnedCards:
                    return screen == HeaderScreen.Explore || screen == HeaderScreen.Battle ? global::Exploration.ExplorationText.CardsButton : OwnedCardsWord;
                case HeaderButtonKind.Map: return screen == HeaderScreen.Explore ? ExploreWord : global::Exploration.ExplorationText.MapButton;
                case HeaderButtonKind.Techniques: return TechniquesWord + "（T）";
                case HeaderButtonKind.Journal: return global::Exploration.ExplorationText.JournalButton;
                case HeaderButtonKind.Settings: return global::Exploration.ExplorationText.SettingsButton;
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "No such header button.");
            }
        }

        /// <summary>The line under the journal's name while something in it has not been read; empty: nothing is new.</summary>
        public static string NewsLine(int count) => count > 0 ? "新しい書き込みが " + N(count) + " つあります" : "";

        /// <summary>The Tab stop a button is.</summary>
        public static HeaderStop StopOf(HeaderButtonKind kind)
        {
            switch (kind)
            {
                case HeaderButtonKind.Pack: return HeaderStop.Pack;
                case HeaderButtonKind.OwnedCards: return HeaderStop.OwnedCards;
                case HeaderButtonKind.Map: return HeaderStop.Map;
                case HeaderButtonKind.Techniques: return HeaderStop.Techniques;
                case HeaderButtonKind.Journal: return HeaderStop.Journal;
                case HeaderButtonKind.Settings: return HeaderStop.Settings;
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "No such header button.");
            }
        }

        /// <summary>What a key legend calls a Tab stop.</summary>
        public static string StopWord(HeaderStop stop)
        {
            switch (stop)
            {
                case HeaderStop.Back: return BackWord;
                case HeaderStop.Pack: return PackWord;
                case HeaderStop.OwnedCards: return OwnedCardsWord;
                case HeaderStop.Map: return MapWord;
                case HeaderStop.Techniques: return TechniquesWord;
                case HeaderStop.Journal: return JournalWord;
                case HeaderStop.Settings: return SettingsWord;
                default: throw new ArgumentOutOfRangeException(nameof(stop), stop, "No such header stop.");
            }
        }

        /// <summary>「ターン 3」.</summary>
        public static string TurnTag(int turn) => "ターン " + N(turn);

        /// <summary>「連戦 2 / 3」.</summary>
        public static string FightTag(int index, int count) => "連戦 " + N(index) + " / " + N(count);

        /// <summary>The battle's tags: the turn, and the fight of a run once the run holds two fights or more.</summary>
        public static IReadOnlyList<string> BattleTags(int turn, int fightIndex, int fightCount) =>
            fightCount >= 2 ? new[] { TurnTag(turn), FightTag(fightIndex, fightCount) } : new[] { TurnTag(turn) };

        /// <summary>「残り 87 日」 as three runs.</summary>
        public static HeaderFigure DaysFigure(int daysLeft) => new HeaderFigure(DaysLead, DaysMargin, N(daysLeft), DaysMargin, DaysTail);

        /// <summary>「38/50」.</summary>
        public static HeaderFigure OutOf(int value, int max) => new HeaderFigure("", 0f, N(value), 0f, "/" + N(max));

        /// <summary>「2/3」: the light carried and the most the lantern takes home; the number alone once the vessel has no limit.</summary>
        public static HeaderFigure LightOf(InheritanceCore.DreamRecord dream) => dream.Powers.LightCap == int.MaxValue
            ? new HeaderFigure("", 0f, N(dream.Light), 0f, "") : OutOf(dream.Light, dream.Powers.LightCap);

        /// <summary>The deck's count.</summary>
        public static string Count(int n) => N(n);

        private static string N(int n) => n.ToString(CultureInfo.InvariantCulture);

        // ---- the painted icons -------------------------------------------------------------------------------------

        /// <summary>
        /// The band's own pictures (Koudai-san, 2026-12-30), drawn as one set with the battle's (BattleIcons) and as they:
        /// 192 × 192 with room round the shape for its dark edge, in colour, so nothing tints them. Where one is missing the
        /// band draws the line icon below.
        /// </summary>
        public static class Pictures
        {
            /// <summary>The folder under Resources.</summary>
            public const string Prefix = "HeaderIcon/";

            public const string Calendar = "calendar", CalendarStill = "calendar-grey", Hp = "hp", Stamina = "stamina", Lantern = "lantern",
                Sun = "sun", Night = "night";

            public static readonly IReadOnlyList<string> Ids = Every.Select(Of)
                .Concat(new[] { Of(HeaderPlaceArt.Base), Of(HeaderPlaceArt.Layer), Calendar, CalendarStill, Hp, Stamina, Lantern, Sun, Night }).ToArray();

            public static string Of(HeaderButtonKind kind)
            {
                switch (kind)
                {
                    case HeaderButtonKind.Pack: return "bag";
                    case HeaderButtonKind.OwnedCards: return "cards";
                    case HeaderButtonKind.Map: return "map";
                    case HeaderButtonKind.Techniques: return "technique";
                    case HeaderButtonKind.Journal: return "journal";
                    case HeaderButtonKind.Settings: return "settings";
                    default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "No such header button.");
                }
            }

            public static string Of(HeaderPlaceArt art) => art == HeaderPlaceArt.Base ? "base" : "layer";
        }

        // ---- the line icons (the canvas's, 24 × 24, stroked 2.2 round; the heart is filled) ------------------------

        public static class Icons
        {
            /// <summary>The base and the table: the way down's arch over the floor.</summary>
            public const string Base = "M5 20v-9a7 7 0 0 1 14 0v9M3 20h18";

            /// <summary>A layer: stairs going down.</summary>
            public const string Layer = "M4 20h4v-4h4v-4h4V8h4";

            public const string Hourglass = "M7 4h10M7 20h10M8 4c0 4 4 5 4 8s-4 4-4 8M16 4c0 4-4 5-4 8s4 4 4 8";

            public const string Sun = "M16 12a4 4 0 1 1-8 0a4 4 0 1 1 8 0zM12 2v3M12 19v3M2 12h3M19 12h3M5 5l2 2M17 17l2 2M5 19l2-2M17 7l2-2";

            public const string Night = "M19 15A8 8 0 1 1 10 4a6.5 6.5 0 0 0 9 11z";

            /// <summary>HP: filled in crimson.</summary>
            public const string Heart = "M12 20s-7-4.4-7-10a4 4 0 0 1 7-2.6A4 4 0 0 1 19 10c0 5.6-7 10-7 10z";

            public const string Lantern = "M9 6a3 3 0 0 1 6 0M7 6h10l1 3H6zM7 9v9M17 9v9M5 21l1-3h12l1 3zM12 11c2 2 2 4 0 5c-2-1-2-3 0-5z";

            /// <summary>The line icon that stands for a picture of the time.</summary>
            public static string OfTime(string picture) => picture == Pictures.Sun ? Sun : picture == Pictures.Night ? Night : Hourglass;

            /// <summary>The pack: its body under a flap, and the strap over it.</summary>
            public const string Pack = "M6 8h12v12H6zM9 8V5h6v3M6 12h12M11 12v3h2v-3";

            /// <summary>The owned cards: a card (the canvas's rect 7,4 11 × 15, corners 1.6) and the one behind it.</summary>
            public const string OwnedCards = "M8.6 4h7.8a1.6 1.6 0 0 1 1.6 1.6v11.8a1.6 1.6 0 0 1-1.6 1.6H8.6A1.6 1.6 0 0 1 7 17.4V5.6A1.6 1.6 0 0 1 8.6 4zM5 8v11a1.6 1.6 0 0 0 1.6 1.6H14";

            /// <summary>The map: a sheet folded in three.</summary>
            public const string Map = "M4 6l5-2 6 2 5-2v14l-5 2-6-2-5 2zM9 4v14M15 6v14";

            /// <summary>The techniques: a sword and three lines.</summary>
            public const string Techniques = "M8 3v12M4 15h8M8 15v6M15 6h6M15 12h6M15 18h6";

            public const string Journal = "M4 5c3-1 6-1 8 1 2-2 5-2 8-1v13c-3-1-6-1-8 1-2-2-5-2-8-1zM12 6v13";

            /// <summary>The settings: the canvas's circle (r 3) and its eight spokes.</summary>
            public const string Settings = "M15 12a3 3 0 1 1-6 0a3 3 0 1 1 6 0zM12 3v3M12 18v3M3 12h3M18 12h3M5.6 5.6l2.1 2.1M16.3 16.3l2.1 2.1M5.6 18.4l2.1-2.1M16.3 7.7l2.1-2.1";

            public static string Of(HeaderButtonKind kind)
            {
                switch (kind)
                {
                    case HeaderButtonKind.Pack: return Pack;
                    case HeaderButtonKind.OwnedCards: return OwnedCards;
                    case HeaderButtonKind.Map: return Map;
                    case HeaderButtonKind.Techniques: return Techniques;
                    case HeaderButtonKind.Journal: return Journal;
                    case HeaderButtonKind.Settings: return Settings;
                    default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "No such header button.");
                }
            }

            public static string Of(HeaderPlaceArt art) => art == HeaderPlaceArt.Base ? Base : Layer;
        }

        // ---- the CSS of every part (the canvas's; the colours are DS tokens where the canvas used a token's value) -

        /// <summary>
        /// HeaderBandTests reads every text here: 16 px or more, and the body colour under 24 px except the count on
        /// the amber pill. Amber stays on the stamina pip and the deck's count.
        /// </summary>
        public static class Css
        {
            public const string Band = "background: linear-gradient(#0b0d0bf2, #0b0d0bd9); box-shadow: 0 2px 0 #e8a84c66;";
            /// <summary>On the battle's painted lintel (battle-visual-v1 §4.13) the band is only a shade under its texts: open in the middle, where the picture shows, and whole again (x 1344) before the first button. Its foot fades out over the iron rail (y 58–73) in rows of 3 px, side by side: shades laid over one another add up their rounding into stripes.</summary>
            public static readonly string BandOnFrame = "background: " + string.Join(", ",
                new (int Y, int H, float Of)[] { (0, 58, 1f), (58, 3, .83f), (61, 3, .67f), (64, 3, .5f), (67, 3, .33f), (70, 3, .17f) }.Select(r =>
                    "linear-gradient(90deg, " + Shade(.66f * r.Of) + " 0%, " + Shade(.66f * r.Of) + " 40%, " + Shade(0f) + " 58%, " + Shade(0f) + " 60%, " + Shade(.6f * r.Of) + " 70%) 0 " + r.Y + "px / 100% " + r.H + "px no-repeat")) + ";";

            private static string Shade(float alpha) => "rgba(11,13,20," + alpha.ToString("0.###", CultureInfo.InvariantCulture) + ")";

            public const string PlaceName = "font: 400 21px/30px var(--font-body); white-space: nowrap;";
            public const string TagText = "font: 400 21px/30px var(--font-body); white-space: nowrap;";
            public const string BackText = "font: 400 18px/26px var(--font-body); white-space: nowrap;";
            public const string Back = "background: var(--panel-solid); border: 1px solid var(--steel); border-radius: var(--radius-tag);";
            public const string BackHover = "border-color: var(--ink);";
            public const string Words = "font: 400 21px/30px var(--font-body); white-space: nowrap;";
            public const string Days = "font: 400 21px/30px var(--font-body); white-space: nowrap;";
            public const string FrozenNote = "font: 400 21px/30px var(--font-body); white-space: nowrap;";
            public const string Number = "font: 700 21px/30px var(--font-body); white-space: nowrap;";
            public const string StaminaPip = "background: var(--amber); border-radius: 50%;";
            public const string Button = "background: transparent;";
            public const string ButtonHover = "background: #ffffff14;";
            public const string ButtonLit = "box-shadow: inset 0 -3px 0 #e8a84c;";
            public const string ButtonGlow = "radial-gradient(closest-side, rgba(255,196,104,.75), rgba(232,168,76,.32) 55%, rgba(232,168,76,0))";
            public const string Badge = "background: var(--amber); border-radius: 12px;";
            public const string BadgeText = "font: 700 16px/24px var(--font-mono); color: var(--ground); white-space: nowrap;";
            public const string Seal = "background: #a8342c; border-radius: 50%;";
            public const string SealText = "font: 700 19px/24px var(--font-body); white-space: nowrap;";
            public const string TipTitle = "font: 700 24px/30px var(--font-body); color: #2a1d10; white-space: nowrap;";
            /// <summary>The words are dark: the slip is light paper (#2a1d10 on #d9cba6 is over 10 to 1).</summary>
            public const string TipText = "font: 400 20px/27px var(--font-body); color: #2a1d10;";
            public const string Slot = "background: #17100b; border: 2px solid #8a5c34; border-radius: 8px;";
        }
    }
}
