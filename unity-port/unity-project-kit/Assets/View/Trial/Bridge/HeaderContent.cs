// What the shared header band (#1074) shows on each of the four screens that carry it: the base, 「支度の卓」, the
// exploration and the battle. The screens hand the numbers in; which button is pressable or lit, the place's name and
// its tags, and every word are decided here, so the four screens cannot drift apart and `dotnet test` holds the rules
// (Trial.Bridge.Tests/HeaderContentTests). Trial.Header's HeaderBar draws what this says; where it stands is HeaderBand.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Trial.Bridge
{
    /// <summary>The screens that carry the header.</summary>
    public enum HeaderScreen
    {
        /// <summary>The base, 「降り口の前」 (GateScene).</summary>
        Base,

        /// <summary>「支度の卓」 (DepartureScene).</summary>
        Table,

        /// <summary>The exploration map.</summary>
        Explore,

        /// <summary>The battle.</summary>
        Battle,
    }

    /// <summary>The picture before the place's name.</summary>
    public enum HeaderPlaceArt
    {
        /// <summary>The way down's arch (the base and the table).</summary>
        Base,

        /// <summary>The stairs (a layer: the exploration and the battle).</summary>
        Layer,
    }

    /// <summary>The band's buttons, left to right: the pack beside the figures, and the rest on the right.</summary>
    public enum HeaderButtonKind
    {
        /// <summary>Everything carried (PackContents); the three items at hand stand beside it.</summary>
        Pack,

        /// <summary>The owned cards, with the deck's count on its corner.</summary>
        OwnedCards,

        /// <summary>The layer's map: in battle to read it, and lit on the exploration, whose own screen it is.</summary>
        Map,

        /// <summary>The techniques carried and where they stand (PrepScene), for who fights with them and is not in a fight.</summary>
        Techniques,

        Journal,

        Settings,
    }

    /// <summary>
    /// What a Tab stop of the band is: the table's chip back, the pack, then the buttons left to right. A screen that names the
    /// stops (the exploration's key legend) reads this instead of the stops' order.
    /// </summary>
    public enum HeaderStop
    {
        /// <summary>The table's chip back to the base.</summary>
        Back,

        Pack,

        OwnedCards,

        Map,

        Techniques,

        Journal,

        Settings,
    }

    /// <summary>Whether a button stands, takes a press, and is lit (the screen it opens is the one showing).</summary>
    public readonly struct HeaderButtonState : IEquatable<HeaderButtonState>
    {
        public HeaderButtonState(bool shown, bool enabled, bool lit, bool closes = false)
        {
            Shown = shown;
            Enabled = enabled;
            Lit = lit;
            Closes = closes;
        }

        public bool Shown { get; }

        /// <summary>False: drawn at <see cref="HeaderBand.DisabledOpacity"/> and takes no press.</summary>
        public bool Enabled { get; }

        /// <summary>What is open now; a lit button takes no press, as its screen is already open, unless it <see cref="Closes"/>.</summary>
        public bool Lit { get; }

        /// <summary>A press on the lit button closes what it opened.</summary>
        public bool Closes { get; }

        public bool Pressable => Shown && Enabled && (!Lit || Closes);

        public static HeaderButtonState Hidden => new HeaderButtonState(false, false, false);

        public static HeaderButtonState Ready => new HeaderButtonState(true, true, false);

        public static HeaderButtonState Off => new HeaderButtonState(true, false, false);

        public static HeaderButtonState On => new HeaderButtonState(true, true, true);

        /// <summary>Lit, and a press closes it.</summary>
        public static HeaderButtonState Open => new HeaderButtonState(true, true, true, true);

        public bool Equals(HeaderButtonState o) => Shown == o.Shown && Enabled == o.Enabled && Lit == o.Lit && Closes == o.Closes;

        public override bool Equals(object obj) => obj is HeaderButtonState o && Equals(o);

        public override int GetHashCode() => (Shown ? 1 : 0) | (Enabled ? 2 : 0) | (Lit ? 4 : 0) | (Closes ? 8 : 0);

        public override string ToString() => !Shown ? "hidden" : Lit ? "lit" : Enabled ? "ready" : "off";
    }

    /// <summary>The collapse calendar as the band shows it.</summary>
    public sealed class HeaderCalendar
    {
        public int DaysLeft;

        /// <summary>A king is down and the days do not run: the number turns steel and <see cref="Note"/> shows beside it.</summary>
        public bool Frozen;

        /// <summary>The time spent on the layer, shown in place of the days (dungeon_exploration_v4.md §3.5); null for the days.</summary>
        public DungeonCore.LayerClock Clock { get; private set; }

        /// <summary>Night or day on the layer; null where the days of a life are counted.</summary>
        public bool? Night => Clock?.IsNight;

        /// <summary>The band's calendar on a screen of the exploration: its layer's time, or the days of a life by the calendar.</summary>
        public static HeaderCalendar Of(global::Exploration.ExplorationScreen screen) => screen.Clock != null
            ? new HeaderCalendar { Clock = screen.Clock, Stands = screen.TimeStands }
            : Of(screen.DaysLeft, screen.CalendarFrozen, screen.CalendarNote);

        /// <summary>No boss comes any more, so nothing counts down.</summary>
        private bool Stands;

        /// <summary>「2/3」, the day on the layer, or 「残り 87 日」.</summary>
        public HeaderFigure Figure => Clock == null ? HeaderBand.DaysFigure(DaysLeft) : HeaderBand.OutOf(Clock.Day, DungeonCore.LayerClock.Days);

        /// <summary>The sun by day and the moon by night; the calendar where the days of a life are counted.</summary>
        public string Picture => Clock != null ? (Clock.IsNight ? HeaderBand.Pictures.Night : HeaderBand.Pictures.Sun)
            : Frozen ? HeaderBand.Pictures.CalendarStill : HeaderBand.Pictures.Calendar;

        /// <summary>What the moves left run to, drawn small before their count (<see cref="ShownNote"/>); null: nothing counts down.</summary>
        public string NextPicture => Clock == null || Clock.IsOver || Stands ? null : Clock.IsNight ? HeaderBand.Pictures.Sun : HeaderBand.Pictures.Night;

        /// <summary>What a hover says: the time in words.</summary>
        public IReadOnlyList<string> Words => Clock == null ? new[] { Figure.Text, ShownNote }.Where(l => l.Length > 0).ToArray()
            : Stands ? new[] { global::Exploration.ClockText.Label(Clock) }
            : new[] { global::Exploration.ClockText.Label(Clock), global::Exploration.ClockText.Left(Clock) };

        /// <summary>The short note beside the days while <see cref="Frozen"/>.</summary>
        public string Note = "";

        /// <summary>The calendar; a frozen one without a note of its own takes <see cref="HeaderBand.FrozenNote"/>.</summary>
        public static HeaderCalendar Of(int daysLeft, bool frozen, string note = null) => new HeaderCalendar
        {
            DaysLeft = daysLeft,
            Frozen = frozen,
            Note = frozen ? (string.IsNullOrEmpty(note) ? HeaderBand.FrozenNote : note) : "",
        };

        /// <summary>What shows beside the days: the note while frozen, the moves left of the day or the night, else "".</summary>
        public string ShownNote => NextPicture != null ? HeaderBand.Count(Clock.Left) : Frozen ? Note ?? "" : "";

        /// <summary>
        /// The same days with <see cref="HeaderBand.FrozenNote"/> beside them. The battle's band takes it: with the turn
        /// tags and the map's button it has little room for CalendarText.Note's 「竜王が戻るまで 41 日。暦は止まっている」, which
        /// runs under the buttons on the longest layer title (#1074).
        /// </summary>
        public HeaderCalendar Shortened() => Clock != null ? this : Of(DaysLeft, Frozen);

        /// <summary>The same days without a note, where not even the short one fits: the days' steel still says they stand still. A layer's time is short enough as it is.</summary>
        public HeaderCalendar WithoutNote() => Clock != null ? this : new HeaderCalendar { DaysLeft = DaysLeft, Frozen = Frozen };
    }

    /// <summary>
    /// A number with its words, drawn as three runs on one baseline: <see cref="Lead"/>, then <see cref="LeadGap"/> px,
    /// <see cref="Number"/> in the mono face, <see cref="TailGap"/> px, <see cref="Tail"/>. An empty run takes no gap.
    /// </summary>
    public readonly struct HeaderFigure
    {
        public HeaderFigure(string lead, float leadGap, string number, float tailGap, string tail)
        {
            Lead = lead ?? "";
            LeadGap = leadGap;
            Number = number ?? "";
            TailGap = tailGap;
            Tail = tail ?? "";
        }

        public string Lead { get; }
        public float LeadGap { get; }
        public string Number { get; }
        public float TailGap { get; }
        public string Tail { get; }

        /// <summary>The runs as one line (the gaps a space where the band shows one): for logs and tests.</summary>
        public string Text => Lead + (Lead.Length > 0 && LeadGap >= HeaderBand.SpaceW ? " " : "") + Number +
            (Tail.Length > 0 && TailGap >= HeaderBand.SpaceW ? " " : "") + Tail;
    }

    /// <summary>Everything one band shows. Built by the For* methods; the screen then changes it through HeaderBar's setters.</summary>
    public sealed class HeaderContent
    {
        public HeaderScreen Screen;

        public string PlaceName = "";

        public HeaderPlaceArt PlaceArt;

        /// <summary>The tags after the name (「支度の卓」, 「ターン 3」, 「連戦 2 / 3」), left to right.</summary>
        public IReadOnlyList<string> Tags = Array.Empty<string>();

        /// <summary>The chip back to the base, right of the tags (the table only).</summary>
        public bool BackChip;

        /// <summary>Null: the band leaves the calendar out and packs HP and stamina against the rule.</summary>
        public HeaderCalendar Calendar;

        public bool HasCalendar => Calendar != null;

        public int Hp, MaxHp, Stamina, MaxStamina;

        /// <summary>False in the command battle, which counts the stamina under the band (CommandStamina).</summary>
        public bool ShowsStamina = true;

        /// <summary>The lantern's light, right of the stamina (Koudai-san, 2027-01-02: on every screen); null for who carries no lantern, the card battle's explorer.</summary>
        public HeaderFigure? Light;

        public HeaderContent WithLight(HeaderFigure? light)
        {
            Light = light;
            return this;
        }

        /// <summary>The deck's count on the owned cards' corner.</summary>
        public int DeckCount;

        /// <summary>The items at hand, beside the pack; null where only the pack stands (no life is under way, or a fight shows them beside its moves).</summary>
        public IReadOnlyList<PackSlot> Items;

        /// <summary>How many things in the journal have not been read (JournalNews).</summary>
        public int News;

        public HeaderButtonState Pack, OwnedCards, Map, Techniques, Journal, Settings;

        public HeaderButtonState StateOf(HeaderButtonKind kind)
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

        public void SetState(HeaderButtonKind kind, HeaderButtonState state)
        {
            switch (kind)
            {
                case HeaderButtonKind.Pack: Pack = state; break;
                case HeaderButtonKind.OwnedCards: OwnedCards = state; break;
                case HeaderButtonKind.Map: Map = state; break;
                case HeaderButtonKind.Techniques: Techniques = state; break;
                case HeaderButtonKind.Journal: Journal = state; break;
                case HeaderButtonKind.Settings: Settings = state; break;
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "No such header button.");
            }
        }

        /// <summary>The days as the band prints them (only read while <see cref="HasCalendar"/>).</summary>
        public HeaderFigure Days => Calendar?.Figure ?? HeaderBand.DaysFigure(0);

        public HeaderFigure HpFigure => HeaderBand.OutOf(Hp, MaxHp);

        public HeaderFigure StaminaFigure => HeaderBand.OutOf(Stamina, MaxStamina);

        public string DeckBadge => HeaderBand.Count(DeckCount);

        // ---- the four screens ----------------------------------------------------------------------------------

        /// <summary>
        /// The base. A descent starts at full strength, so HP and stamina show their maximums; the owned cards open the
        /// table.
        /// </summary>
        public static HeaderContent ForBase(HeaderCalendar calendar, int maxHp, int maxStamina, int deckCount) =>
            AtTheBase(HeaderScreen.Base, calendar, maxHp, maxStamina, deckCount);

        /// <summary>The table: the base's band with 「支度の卓」 and the chip back; the owned cards stay lit.</summary>
        public static HeaderContent ForTable(HeaderCalendar calendar, int maxHp, int maxStamina, int deckCount) =>
            AtTheBase(HeaderScreen.Table, calendar, maxHp, maxStamina, deckCount);

        /// <summary>The techniques' page at the base: the table's band without the cards it has none of, and without the stamina its fights count themselves.</summary>
        public static HeaderContent ForPrep(int maxHp, HeaderFigure? light = null)
        {
            HeaderContent c = AtTheBase(HeaderScreen.Table, null, maxHp, 0, 0);
            c.Tags = new[] { PrepTable.Tag };
            c.Light = light;
            c.ShowsStamina = false;
            c.OwnedCards = HeaderButtonState.Hidden;
            c.Techniques = HeaderButtonState.Open;
            return c;
        }

        /// <summary>The techniques' page on the road: the exploration's band, whose map leads back.</summary>
        public static HeaderContent ForPrepOnTheRoad(string layerTitle, HeaderCalendar calendar, int hp, int maxHp, int stamina, int maxStamina)
        {
            HeaderContent c = ForExplore(layerTitle, calendar, hp, maxHp, stamina, maxStamina, 0, false, commands: true);
            c.Tags = new[] { PrepTable.Tag };
            c.Map = HeaderButtonState.Ready;
            c.Techniques = HeaderButtonState.Open;
            return c;
        }

        /// <summary>The techniques' page opened from 灰の夢 in the middle of a run.</summary>
        public static HeaderContent ForPrepInDream(DreamStay stay)
        {
            HeaderContent c = ForDream(stay);
            c.Tags = new[] { PrepTable.Tag };
            c.Techniques = HeaderButtonState.Open;
            return c;
        }

        /// <summary>灰の夢: the body as it stands, and the rest that brought the explorer there; a fall is not named (Koudai-san, 2027-01-02).</summary>
        public static HeaderContent ForDream(DreamStay stay)
        {
            HeaderContent c = Body(HeaderScreen.Base, DreamTable.PlaceName, HeaderPlaceArt.Base, null, stay.Hp, stay.MaxHp, stay.Stamina, stay.MaxStamina, 0);
            string tag = DreamTable.TagOf(stay.Arrival);
            if (tag.Length > 0) c.Tags = new[] { tag };
            c.Light = HeaderBand.LightOf(stay.Dream);
            c.OwnedCards = HeaderButtonState.Hidden;
            c.Techniques = HeaderButtonState.Ready;
            return c;
        }

        /// <summary>旅の拠点: the body as it stands. Its map is the way down.</summary>
        public static HeaderContent ForCamp(CampStay stay)
        {
            HeaderContent c = Body(HeaderScreen.Explore, global::Exploration.CampText.NameOf(stay.IsFirst), stay.IsFirst ? HeaderPlaceArt.Base : HeaderPlaceArt.Layer, null, stay.Hp, stay.MaxHp, stay.Stamina, stay.MaxStamina, 0);
            c.Light = HeaderBand.LightOf(stay.Dream);
            c.OwnedCards = HeaderButtonState.Hidden;
            c.Map = HeaderButtonState.Ready;
            c.Techniques = HeaderButtonState.Ready;
            return c;
        }

        /// <summary>The techniques' page opened from 旅の拠点.</summary>
        public static HeaderContent ForPrepAtCamp(CampStay stay)
        {
            HeaderContent c = ForCamp(stay);
            c.Tags = new[] { PrepTable.Tag };
            c.Map = HeaderButtonState.Hidden;
            c.Techniques = HeaderButtonState.Open;
            return c;
        }

        /// <summary>The table of supplies opened from 最初の拠点.</summary>
        public static HeaderContent ForSuppliesAtCamp(CampStay stay)
        {
            HeaderContent c = ForCamp(stay);
            c.BackChip = true;
            c.Map = HeaderButtonState.Hidden;
            c.Techniques = HeaderButtonState.Hidden;
            return c;
        }

        /// <summary>The exploration: the layer's title (ExplorationScreen.LayerTitle) and the body as it stands. An explorer who fights with commands has no cards to open.</summary>
        public static HeaderContent ForExplore(string layerTitle, HeaderCalendar calendar, int hp, int maxHp, int stamina, int maxStamina,
            int deckCount, bool canOpenCards, bool canOpenSettings = true, bool commands = false)
        {
            HeaderContent c = Body(HeaderScreen.Explore, layerTitle, HeaderPlaceArt.Layer, calendar, hp, maxHp, stamina, maxStamina, deckCount);
            c.OwnedCards = commands ? HeaderButtonState.Hidden : OwnedCardsState(HeaderScreen.Explore, canOpenCards);
            c.Map = HeaderButtonState.On;
            c.Techniques = commands ? HeaderButtonState.Ready : HeaderButtonState.Hidden;
            c.Settings = canOpenSettings ? HeaderButtonState.Ready : HeaderButtonState.Off;
            return c;
        }

        /// <summary>
        /// The battle: the layer's title with the turn (and the fight of a run of fights from the second fight count up). The
        /// speed has no button here: it is changed in the settings (Koudai-san, 2026-12-31). The owned cards (with the deck's count) and the map stand where the battle
        /// was entered from an exploration, to read (Koudai-san, 2026-12-30; #1074 had left the owned cards out):
        /// <paramref name="deckCount"/> null leaves the owned cards out. The settings take a press only where the battle allows them. A frozen calendar always takes the short note (<see cref="HeaderCalendar.Shortened"/>).
        /// </summary>
        public static HeaderContent ForBattle(string layerTitle, int turn, int fightIndex, int fightCount, HeaderCalendar calendar,
            int hp, int maxHp, int stamina, int maxStamina, bool canOpenSettings = true, bool hasMap = false, int? deckCount = null, bool commands = false)
        {
            HeaderContent c = Body(HeaderScreen.Battle, layerTitle, HeaderPlaceArt.Layer, calendar?.Shortened(), hp, maxHp, stamina, maxStamina, deckCount ?? 0);
            c.ShowsStamina = !commands;
            c.Tags = HeaderBand.BattleTags(turn, fightIndex, fightCount);
            c.OwnedCards = deckCount.HasValue ? OwnedCardsState(HeaderScreen.Battle, true) : HeaderButtonState.Hidden;
            c.Map = hasMap ? HeaderButtonState.Ready : HeaderButtonState.Hidden;
            c.Settings = canOpenSettings ? HeaderButtonState.Ready : HeaderButtonState.Off;
            return c;
        }

        /// <summary>
        /// The band over the map opened from a battle: the battle's own as it stands (the exploration's HP and stamina are
        /// from before the fight), with the map's button lit to close it and the others dimmed in their places.
        /// </summary>
        public static HeaderContent ForMapInBattle(HeaderContent battle)
        {
            if (battle == null) throw new ArgumentNullException(nameof(battle));
            HeaderContent c = Body(HeaderScreen.Battle, battle.PlaceName, battle.PlaceArt, battle.Calendar, battle.Hp, battle.MaxHp, battle.Stamina, battle.MaxStamina, battle.DeckCount);
            c.Tags = battle.Tags;
            c.ShowsStamina = battle.ShowsStamina;
            c.Light = battle.Light;
            c.Items = battle.Items;
            c.News = battle.News;
            foreach (HeaderButtonKind kind in HeaderBand.Every)
                c.SetState(kind, battle.StateOf(kind).Shown ? HeaderButtonState.Off : HeaderButtonState.Hidden);
            c.Map = HeaderButtonState.Open;
            return c;
        }

        /// <summary>
        /// The owned cards' button on a screen: the base opens the table; the table is that screen, so it stays lit; the
        /// exploration and the battle open them while <paramref name="canOpen"/>.
        /// </summary>
        public static HeaderButtonState OwnedCardsState(HeaderScreen screen, bool canOpen)
        {
            switch (screen)
            {
                case HeaderScreen.Base: return HeaderButtonState.Ready;
                case HeaderScreen.Table: return HeaderButtonState.On;
                case HeaderScreen.Explore:
                case HeaderScreen.Battle: return canOpen ? HeaderButtonState.Ready : HeaderButtonState.Off;
                default: throw new ArgumentOutOfRangeException(nameof(screen), screen, "No such header screen.");
            }
        }

        private static HeaderContent AtTheBase(HeaderScreen screen, HeaderCalendar calendar, int maxHp, int maxStamina, int deckCount)
        {
            HeaderContent c = Body(screen, HeaderBand.BaseName, HeaderPlaceArt.Base, calendar, maxHp, maxHp, maxStamina, maxStamina, deckCount);
            if (screen == HeaderScreen.Table)
            {
                c.Tags = new[] { HeaderBand.TableTag };
                c.BackChip = true;
            }
            c.OwnedCards = OwnedCardsState(screen, true);
            return c;
        }

        private static HeaderContent Body(HeaderScreen screen, string place, HeaderPlaceArt art, HeaderCalendar calendar,
            int hp, int maxHp, int stamina, int maxStamina, int deckCount) => new HeaderContent
            {
                Screen = screen,
                PlaceName = place ?? "",
                PlaceArt = art,
                Calendar = calendar,
                Hp = hp,
                MaxHp = maxHp,
                Stamina = stamina,
                MaxStamina = maxStamina,
                DeckCount = deckCount,
                Pack = HeaderButtonState.Hidden,
                OwnedCards = HeaderButtonState.Ready,
                Map = HeaderButtonState.Hidden,
                Techniques = HeaderButtonState.Hidden,
                Journal = HeaderButtonState.Ready,
                Settings = HeaderButtonState.Ready,
            };
    }
}
