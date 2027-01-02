// The shared header band (#1074): one 64 px band at the top of the base, 「支度の卓」, the exploration and the battle,
// drawn after the design canvas's 「共通ヘッダー」. The band computes nothing: what it shows is Trial.Bridge's
// HeaderContent, where it stands is HeaderBand, and the texts' widths it measures are all it adds. What a button opens
// is the screen's, handed in as HeaderActions.
//
// The left side (the place, the rule, the calendar, HP, stamina, the pack) is laid out again after every change, because a
// number that gains a digit moves everything after it. A hover over any of it says its name on a slip of paper.
using System;
using System.Collections.Generic;
using TMPro;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Header
{
    /// <summary>What the band's buttons open. A null action leaves its button standing but deaf.</summary>
    public sealed class HeaderActions
    {
        public Action OnOwnedCards, OnMap, OnTechniques, OnJournal, OnSettings;

        /// <summary>Null: the router's own (HeaderShelf).</summary>
        public Action OnPack;

        /// <summary>A press on one of the items beside the pack; null where they are only shown.</summary>
        public Action<int> OnItem;

        /// <summary>The table's chip back to the base.</summary>
        public Action OnBack;

        internal Action Of(HeaderButtonKind kind)
        {
            switch (kind)
            {
                case HeaderButtonKind.Pack: return OnPack ?? HeaderShelf.OpenPack;
                case HeaderButtonKind.OwnedCards: return OnOwnedCards;
                case HeaderButtonKind.Map: return OnMap;
                case HeaderButtonKind.Techniques: return OnTechniques;
                case HeaderButtonKind.Journal: return OnJournal;
                case HeaderButtonKind.Settings: return OnSettings;
                default: return null;
            }
        }
    }

    /// <summary>One Tab stop of the band and what it is.</summary>
    public readonly struct HeaderTabStop
    {
        public HeaderTabStop(HeaderStop kind, Focusable focus)
        {
            Kind = kind;
            Focus = focus;
        }

        public HeaderStop Kind { get; }
        public Focusable Focus { get; }
    }

    public sealed class HeaderBar
    {
        private static readonly IReadOnlyList<HeaderButtonKind> Kinds = HeaderBand.Every;

        /// <summary>The keyboard focus ring (the exploration band's :focus-visible).</summary>
        private const string FocusCss = "outline: 2px solid var(--wick); outline-offset: 2px;";

        private readonly HeaderActions _actions;
        private readonly RectTransform _tipLayer;
        private readonly RectTransform _root;
        private readonly float _buttonsInset;
        private HeaderContent _content;

        private readonly TextStyle _nameS, _tagS, _backS, _wordsS, _daysS, _noteS, _numberS, _badgeS, _sealS, _tipTitleS, _tipS;

        // the left side
        private readonly RectTransform _place, _tags, _calendar, _hpGroup, _staminaGroup, _lightGroup, _strip;
        private readonly Picture _placeIcon, _calendarIcon, _nextIcon, _heart, _pip, _lantern;
        private readonly TextMeshProUGUI _name, _daysLead, _days, _daysTail, _note, _hp, _hpTail, _stamina, _staminaTail, _light, _lightTail;
        private readonly Chip _back;
        private readonly List<(RectTransform Box, TextMeshProUGUI Text)> _tagParts = new List<(RectTransform, TextMeshProUGUI)>();
        private HeaderPlaceArt? _shownArt;
        private bool? _shownFrozen;
        private string _shownTime, _shownNext;
        private readonly List<ItemFrame> _frames = new List<ItemFrame>();

        // the right side
        private readonly Dictionary<HeaderButtonKind, Button> _buttons = new Dictionary<HeaderButtonKind, Button>();
        private readonly RectTransform _badge, _seal;
        private readonly TextMeshProUGUI _badgeText, _sealText;
        private RectTransform _tip;
        private object _tipOwner;

        private HeaderBar(RectTransform parent, HeaderContent content, HeaderActions actions, RectTransform tipLayer, bool blockPointer, bool onFrame, float buttonsInset)
        {
            _buttonsInset = buttonsInset;
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _actions = actions ?? new HeaderActions();
            _tipLayer = tipLayer;

            _nameS = Ocb.TextOf(HeaderBand.Css.PlaceName);
            _tagS = Ocb.TextOf(HeaderBand.Css.TagText);
            _backS = Ocb.TextOf(HeaderBand.Css.BackText);
            _wordsS = Ocb.TextOf(HeaderBand.Css.Words);
            _daysS = Ocb.TextOf(HeaderBand.Css.Days);
            _noteS = Ocb.TextOf(HeaderBand.Css.FrozenNote);
            _numberS = Ocb.TextOf(HeaderBand.Css.Number);
            _badgeS = Ocb.TextOf(HeaderBand.Css.BadgeText);
            _sealS = Ocb.TextOf(HeaderBand.Css.SealText);
            _tipTitleS = Ocb.TextOf(HeaderBand.Css.TipTitle);
            _tipS = Ocb.TextOf(HeaderBand.Css.TipText);
            _tipS.AutoPhrase = true;

            TableBox band = HeaderBand.Band;
            _root = Ui.Div(parent, "ocbg-header", band.X, band.Y, band.W, onFrame ? HeaderBand.FrameShadeH : band.H);
            BoxGraphic bandBox = BoxGraphic.On(_root, onFrame ? HeaderBand.Css.BandOnFrame : HeaderBand.Css.Band);
            // a div takes the pointer: what lies under the band is not reached through it
            bandBox.raycastTarget = blockPointer;

            // ---- the place ----
            _place = Ui.Div(_root, "place", 0f, 0f, 0f, HeaderBand.InnerH);
            _placeIcon = new Picture(_place, "place", HeaderBand.PlaceIcon);
            _name = Label.Make(_place, "", _nameS, 0f, 0f, null, null, "name");
            _tags = Ui.Div(_place, "tags", 0f, 0f, 0f, HeaderBand.InnerH);
            _back = new Chip(this, _place);

            // ---- the calendar ----
            _calendar = Ui.Div(_root, "calendar", 0f, 0f, 0f, HeaderBand.InnerH);
            _calendarIcon = new Picture(_calendar, "hourglass", HeaderBand.CalendarIcon);
            _daysLead = Label.Make(_calendar, HeaderBand.DaysLead, _wordsS, 0f, 0f, null, null, "lead");
            _days = Label.Make(_calendar, "", _daysS, 0f, 0f, null, null, "days");
            _daysTail = Label.Make(_calendar, HeaderBand.DaysTail, _wordsS, 0f, 0f, null, null, "tail");
            _nextIcon = new Picture(_calendar, "next", HeaderBand.NextIcon);
            _note = Label.Make(_calendar, "", _noteS, 0f, 0f, null, null, "note");
            Explain(_calendar, () => _content.Calendar.Words);

            // ---- HP and stamina ----
            _hpGroup = Ui.Div(_root, "hp", 0f, 0f, 0f, HeaderBand.InnerH);
            _heart = new Picture(_hpGroup, "heart", HeaderBand.HeartIcon);
            _heart.Show(HeaderBand.Pictures.Hp, HeaderBand.Icons.Heart, DsTokens.Crimson, filled: true);
            _hp = Label.Make(_hpGroup, "", _numberS, 0f, 0f, null, null, "number");
            _hpTail = Label.Make(_hpGroup, "", _numberS, 0f, 0f, null, null, "tail");
            Explain(_hpGroup, () => new[] { HeaderBand.HpWord, HeaderBand.HpLine });
            _staminaGroup = Ui.Div(_root, "stamina", 0f, 0f, 0f, HeaderBand.InnerH);
            _pip = new Picture(_staminaGroup, "pip", HeaderBand.StaminaPip);
            if (!_pip.Paint(HeaderBand.Pictures.Stamina)) BoxGraphic.On(_pip.Root, HeaderBand.Css.StaminaPip);
            _stamina = Label.Make(_staminaGroup, "", _numberS, 0f, 0f, null, null, "number");
            _staminaTail = Label.Make(_staminaGroup, "", _numberS, 0f, 0f, null, null, "tail");

            Explain(_staminaGroup, () => new[] { HeaderBand.StaminaWord, HeaderBand.StaminaLine });
            _lightGroup = Ui.Div(_root, "light", 0f, 0f, 0f, HeaderBand.InnerH);
            _lantern = new Picture(_lightGroup, "lantern", HeaderBand.LanternIcon);
            _lantern.Show(HeaderBand.Pictures.Lantern, HeaderBand.Icons.Lantern, DsTokens.Ink);
            _light = Label.Make(_lightGroup, "", _numberS, 0f, 0f, null, null, "number");
            _lightTail = Label.Make(_lightGroup, "", _numberS, 0f, 0f, null, null, "tail");

            Explain(_lightGroup, () => new[] { HeaderBand.LightWord, HeaderBand.LightLine });
            _strip = Ui.Div(_root, "pack-items", 0f, 0f, 0f, HeaderBand.InnerH);

            // ---- the buttons, the deck's count (over the owned cards' corner, so it is not dimmed with them) ----
            foreach (HeaderButtonKind kind in Kinds) _buttons[kind] = new Button(this, kind);
            _badge = Ui.Div(_root, "count", 0f, 0f, HeaderBand.BadgeMinW, HeaderBand.BadgeH);
            BoxGraphic.On(_badge, HeaderBand.Css.Badge);
            _badgeText = Label.Make(_badge, "", _badgeS, 0f, 0f, null, null, "text");

            _seal = Ui.Div(_root, "news", 0f, 0f, HeaderBand.SealSize, HeaderBand.SealSize);
            Sprite wax = PackArt.Part("seal");
            if (wax) ArtPlate.Make(_seal, wax, 0f, 0f, HeaderBand.SealSize, HeaderBand.SealSize, name: "wax");
            else BoxGraphic.On(_seal, HeaderBand.Css.Seal);
            UiNode.Of(_seal).PointerEvents = PointerEvents.None;
            _sealText = Label.Make(_seal, "", _sealS, 0f, 0f, null, null, "text");

            Show(_content);
            HeaderOpen.Changed += OpenChanged;
            HeaderShelf.Changed += ShelfChanged;
        }

        /// <summary>
        /// The band at the top of <paramref name="parent"/> (a 1920 × 1080 stage layer), showing <paramref name="content"/>.
        /// A button's bubble opens in <paramref name="tipLayer"/> when given (a layer over the screen's own, on the same
        /// stage origin), else in the band. <paramref name="blockPointer"/> false lets the pointer through the band's
        /// empty parts (only the buttons and the chip take it). <paramref name="onFrame"/>: the band lies on the battle's
        /// painted lintel, so it draws a shade instead of its own ground.
        /// <paramref name="buttonsInset"/>: how far the buttons' row ends inside the band's padding.
        /// </summary>
        public static HeaderBar Create(RectTransform parent, HeaderContent content, HeaderActions actions = null,
            RectTransform tipLayer = null, bool blockPointer = true, bool onFrame = false, float buttonsInset = 0f) =>
            new HeaderBar(parent, content, actions, tipLayer, blockPointer, onFrame, buttonsInset);

        /// <summary>The band (its node is the screen's to raise or hide).</summary>
        public RectTransform Root => _root ? _root : null;

        /// <summary>What the band shows now. Change it through the setters, which redraw.</summary>
        public HeaderContent Content => _content;

        /// <summary>The band's Tab stops in order (the chip back, then HeaderBand.Every), each with its kind.</summary>
        public IReadOnlyList<HeaderTabStop> Stops
        {
            get
            {
                var list = new List<HeaderTabStop> { new HeaderTabStop(HeaderStop.Back, _back.Focus) };
                foreach (HeaderButtonKind kind in Kinds) list.Add(new HeaderTabStop(HeaderBand.StopOf(kind), _buttons[kind].Focus));
                return list;
            }
        }

        /// <summary>The band's Tab stops in <see cref="Stops"/>' order, for a screen that needs no kinds.</summary>
        public IReadOnlyList<Focusable> Focusables
        {
            get
            {
                var list = new List<Focusable>();
                foreach (HeaderTabStop stop in Stops) list.Add(stop.Focus);
                return list;
            }
        }

        /// <summary>The elements that take the pointer (the battle marks them as its hud's).</summary>
        public IReadOnlyList<RectTransform> PointerTargets
        {
            get
            {
                var list = new List<RectTransform> { _root, _back.Root, _calendar, _hpGroup, _staminaGroup, _lightGroup, _strip };
                foreach (HeaderButtonKind kind in Kinds) list.Add(_buttons[kind].Root);
                return list;
            }
        }

        // ---- the setters ---------------------------------------------------------------------------------------

        /// <summary>Everything again from <paramref name="content"/>.</summary>
        public void Show(HeaderContent content)
        {
            if (!_root) return;
            _content = content ?? throw new ArgumentNullException(nameof(content));
            HeaderShelf.Fill(_content);
            ShowTags(_content.Tags);
            ShowItems();
            ShowButtons();
            Layout();
        }

        private void ShelfChanged()
        {
            if (!_root)
            {
                HeaderShelf.Changed -= ShelfChanged;
                return;
            }
            HeaderShelf.Fill(_content);
            ShowItems();
            ShowButtons();
            Layout();
        }

        public void SetPlace(string name, HeaderPlaceArt art)
        {
            _content.PlaceName = name ?? "";
            _content.PlaceArt = art;
            Layout();
        }

        /// <summary>The tags after the name (the battle's turn: HeaderBand.BattleTags).</summary>
        public void SetTags(IReadOnlyList<string> tags)
        {
            _content.Tags = tags ?? Array.Empty<string>();
            ShowTags(_content.Tags);
            Layout();
        }

        /// <summary>Null leaves the calendar out: HP and stamina close up against the rule.</summary>
        public void SetCalendar(HeaderCalendar calendar)
        {
            _content.Calendar = calendar;
            Layout();
        }

        public void SetHp(int hp, int maxHp)
        {
            _content.Hp = hp;
            _content.MaxHp = maxHp;
            Layout();
        }

        public void SetStamina(int stamina, int maxStamina)
        {
            _content.Stamina = stamina;
            _content.MaxStamina = maxStamina;
            Layout();
        }

        public void SetLight(HeaderFigure? light)
        {
            _content.Light = light;
            Layout();
        }

        public void SetDeckCount(int count)
        {
            _content.DeckCount = count;
            Layout();
        }

        /// <summary>A button's standing, press and light (HeaderContent.OwnedCardsState for the owned cards).</summary>
        public void SetButton(HeaderButtonKind kind, HeaderButtonState state)
        {
            _content.SetState(kind, state);
            ShowButtons();
            Layout();
        }

        // The open overlay's button is the one lit, where this band has it, in place of the screen's own.
        private void ShowButtons()
        {
            HeaderButtonKind? open = HeaderOpen.Kind is HeaderButtonKind over && _content.StateOf(over).Shown ? over : (HeaderButtonKind?)null;
            foreach (HeaderButtonKind kind in Kinds)
            {
                HeaderButtonState state = _content.StateOf(kind);
                _buttons[kind].SetState(state, open.HasValue ? kind == open.Value : state.Lit, open.HasValue && (kind == open.Value || state.Lit));
            }
        }

        private void OpenChanged()
        {
            if (_root) ShowButtons();
            else HeaderOpen.Changed -= OpenChanged;
        }

        public void Destroy()
        {
            HeaderOpen.Changed -= OpenChanged;
            HeaderShelf.Changed -= ShelfChanged;
            HideTip(null);
            if (_root) Ui.Remove(_root);
        }

        // ---- layout -------------------------------------------------------------------------------------------

        private void Layout()
        {
            if (!_root) return;
            HeaderContent c = _content;

            if (_shownArt != c.PlaceArt)
            {
                _shownArt = c.PlaceArt;
                _placeIcon.Show(HeaderBand.Pictures.Of(c.PlaceArt), HeaderBand.Icons.Of(c.PlaceArt), DsTokens.Ink);
            }
            // HP and stamina
            float hpW = Figure(_hpGroup, _heart.Root, HeaderBand.HeartIcon, c.HpFigure, _hp, _hpTail);
            UiNode.Of(_staminaGroup).Visible = c.ShowsStamina;
            float stW = c.ShowsStamina ? Figure(_staminaGroup, _pip.Root, HeaderBand.StaminaPip, c.StaminaFigure, _stamina, _staminaTail) : 0f;

            UiNode.Of(_lightGroup).Visible = c.Light.HasValue;
            float liW = c.Light is HeaderFigure light ? Figure(_lightGroup, _lantern.Root, HeaderBand.LanternIcon, light, _light, _lightTail) : 0f;

            // the buttons' row first: the left side checks itself against its left edge
            HeaderButtonRow row = HeaderBand.ButtonRow(kind => _buttons[kind].State.Shown, _buttonsInset);
            float paW = c.Pack.Shown ? HeaderBand.PackW(_frames.Count) : 0f;

            // the calendar: steel and its note while it stands still; none at all when the screen hands none. A long note
            // that would run under the buttons gives way to the short one, and that one to none; c.Calendar keeps the long one, so the band
            // goes back to it once the row has room again.
            bool hasCalendar = c.HasCalendar;
            UiNode.Of(_calendar).Visible = hasCalendar;
            float calW = hasCalendar ? LayoutCalendar(c.Calendar) : 0f;
            float placeW = LayoutPlace(c.PlaceName ?? "");
            HeaderLeftRow left = HeaderBand.LeftRow(placeW, calW, hpW, stW, hasCalendar, liW, paW);
            if (hasCalendar && !HeaderBand.Fits(left, row.Left))
            {
                foreach (HeaderCalendar less in new[] { c.Calendar.Shortened(), c.Calendar.WithoutNote() })
                {
                    if (less.ShownNote == c.Calendar.ShownNote || HeaderBand.Fits(left, row.Left)) continue;
                    calW = LayoutCalendar(less);
                    left = HeaderBand.LeftRow(placeW, calW, hpW, stW, hasCalendar, liW, paW);
                }
            }
            if (!HeaderBand.Fits(left, row.Left))
            {
                placeW = LayoutPlace(HeaderBand.ShortPlace(c.PlaceName));
                left = HeaderBand.LeftRow(placeW, calW, hpW, stW, hasCalendar, liW, paW);
            }
            Ui.Place(_place, left.PlaceX, 0f, placeW, HeaderBand.InnerH);
            if (left.HasCalendar) Ui.Place(_calendar, left.CalendarX, 0f, calW, HeaderBand.InnerH);
            Ui.Place(_hpGroup, left.HpX, 0f, hpW, HeaderBand.InnerH);
            Ui.Place(_staminaGroup, left.StaminaX, 0f, stW, HeaderBand.InnerH);
            Ui.Place(_lightGroup, left.LightX, 0f, liW, HeaderBand.InnerH);

            // the buttons, right-aligned; the count on the owned cards' corner
            foreach (HeaderButtonKind kind in HeaderBand.Buttons)
            {
                Button b = _buttons[kind];
                b.Node.Visible = b.State.Shown && row.Has(kind);
                if (row.Has(kind)) b.Place(row.Box(kind));
            }
            _buttons[HeaderButtonKind.Pack].Node.Visible = c.Pack.Shown;
            _buttons[HeaderButtonKind.Pack].Place(HeaderBand.PackBox(left.PackX));
            UiNode.Of(_strip).Visible = c.Pack.Shown && _frames.Count > 0;
            Ui.Place(_strip, left.PackX, 0f, paW, HeaderBand.InnerH);
            foreach (ItemFrame frame in _frames) frame.At = HeaderBand.SlotBox(left.PackX, frame.Index);

            bool news = c.News > 0 && row.Has(HeaderButtonKind.Journal);
            UiNode.Of(_seal).Visible = news;
            if (news)
            {
                string many = HeaderBand.NewsOf(c.News);
                TableBox seal = HeaderBand.SealBox(row.Box(HeaderButtonKind.Journal));
                Label.SetText(_sealText, many);
                Ui.Place(_seal, seal.X, seal.Y, seal.W, seal.H);
                Ui.Place(_sealText.rectTransform, (seal.W - Ocb.TextWidth(many, _sealS)) / 2f, (seal.H - _sealS.LineHeightPx) / 2f);
                _seal.SetAsLastSibling();
            }

            Button owned = _buttons[HeaderButtonKind.OwnedCards];
            bool counted = owned.State.Shown && row.Has(HeaderButtonKind.OwnedCards);
            UiNode.Of(_badge).Visible = counted;
            if (!counted) return;
            string count = c.DeckBadge;
            Label.SetText(_badgeText, count);
            float countW = Ocb.TextWidth(count, _badgeS);
            TableBox badge = HeaderBand.BadgeBox(row.Box(HeaderButtonKind.OwnedCards), countW);
            Ui.Place(_badge, badge.X, badge.Y, badge.W, badge.H);
            Ui.Place(_badgeText.rectTransform, (badge.W - countW) / 2f, (badge.H - _badgeS.LineHeightPx) / 2f);
            _badge.SetAsLastSibling();
        }

        /// <summary>The place's runs in its group: the picture, <paramref name="name"/>, the tags, the chip back. Its width.</summary>
        private float LayoutPlace(string name)
        {
            Label.SetText(_name, name);
            float nameW = Ocb.TextWidth(name, _nameS);
            var tagWs = new List<float>();
            foreach ((RectTransform Box, TextMeshProUGUI Text) part in _tagParts) tagWs.Add(UiNode.Of(part.Box).W);
            float backW = _content.BackChip ? _back.Width : 0f;
            _back.Visible = _content.BackChip;
            float[] px = HeaderBand.PlaceXs(nameW, tagWs, backW);
            Ui.Place(_placeIcon.Root, px[0], (HeaderBand.InnerH - HeaderBand.PlaceIcon) / 2f);
            PlaceRun(_name, _nameS, px[1], Baseline(_nameS));
            for (int i = 0; i < _tagParts.Count; i++) UiNode.Of(_tagParts[i].Box).Place(px[2 + i], (HeaderBand.InnerH - _tagS.LineHeightPx) / 2f);
            if (_content.BackChip) _back.Node.Place(px[px.Length - 1], (HeaderBand.InnerH - HeaderBand.ChipH) / 2f);
            return HeaderBand.PlaceW(HeaderBand.PlaceContentW(nameW, tagWs, backW), HeaderBand.PlaceWidth);
        }

        /// <summary>The calendar's runs laid out in its group (the days steel while frozen, the note beside them). Its width.</summary>
        private float LayoutCalendar(HeaderCalendar calendar)
        {
            HeaderFigure days = calendar.Figure;
            string note = calendar.ShownNote;
            bool frozen = calendar.Frozen;
            if (_shownFrozen != frozen)
            {
                _shownFrozen = frozen;
                Label.SetColor(_days, frozen ? DsTokens.Steel : DsTokens.Ink);
            }
            if (_shownTime != calendar.Picture)
            {
                _shownTime = calendar.Picture;
                _calendarIcon.Show(_shownTime, HeaderBand.Icons.OfTime(_shownTime), frozen ? DsTokens.Steel : DsTokens.Ink);
            }
            bool counts = calendar.NextPicture != null;
            _nextIcon.Node.Visible = counts;
            if (counts && _shownNext != calendar.NextPicture)
            {
                _shownNext = calendar.NextPicture;
                _nextIcon.Show(_shownNext, HeaderBand.Icons.OfTime(_shownNext), DsTokens.Ink);
            }
            Label.SetText(_daysLead, days.Lead);
            Label.SetText(_days, days.Number);
            Label.SetText(_daysTail, days.Tail);
            Label.SetText(_note, note);
            float leadW = Ocb.TextWidth(days.Lead, _wordsS), daysW = Ocb.TextWidth(days.Number, _daysS), tailW = Ocb.TextWidth(days.Tail, _wordsS);
            float nextW = counts ? HeaderBand.NextIcon + HeaderBand.NextGap : 0f, noteW = note.Length > 0 ? nextW + Ocb.TextWidth(note, _noteS) : 0f;
            float[] cx = HeaderBand.FigureXs(HeaderBand.CalendarIcon, days, leadW, daysW, tailW, noteW);
            float calBase = Baseline(_wordsS, _daysS, _noteS);
            Ui.Place(_calendarIcon.Root, cx[0], (HeaderBand.InnerH - HeaderBand.CalendarIcon) / 2f);
            PlaceRun(_daysLead, _wordsS, cx[1], calBase);
            PlaceRun(_days, _daysS, cx[2], calBase);
            PlaceRun(_daysTail, _wordsS, cx[3], calBase);
            Ui.Place(_nextIcon.Root, cx[4], (HeaderBand.InnerH - HeaderBand.NextIcon) / 2f);
            PlaceRun(_note, _noteS, cx[4] + nextW, calBase);
            UiNode.Of(_note).Visible = note.Length > 0;
            return HeaderBand.FigureW(HeaderBand.CalendarIcon, days, leadW, daysW, tailW, noteW);
        }

        /// <summary>A number figure (HP, stamina) laid out in its group: the picture, the number, the tail. Its width.</summary>
        private float Figure(RectTransform group, RectTransform icon, float iconW, HeaderFigure f, TextMeshProUGUI number, TextMeshProUGUI tail)
        {
            Label.SetText(number, f.Number);
            Label.SetText(tail, f.Tail);
            float nw = Ocb.TextWidth(f.Number, _numberS), tw = Ocb.TextWidth(f.Tail, _numberS);
            float[] xs = HeaderBand.FigureXs(iconW, f, 0f, nw, tw);
            float baseline = Baseline(_numberS);
            Ui.Place(icon, xs[0], (HeaderBand.InnerH - iconW) / 2f);
            PlaceRun(number, _numberS, xs[2], baseline);
            PlaceRun(tail, _numberS, xs[3], baseline);
            return HeaderBand.FigureW(iconW, f, 0f, nw, tw);
        }

        private void ShowTags(IReadOnlyList<string> tags)
        {
            if (!_tags) return;
            Ui.Clear(_tags);
            _tagParts.Clear();
            if (tags == null) return;
            foreach (string tag in tags)
            {
                float tw = Ocb.TextWidth(tag ?? "", _tagS);
                RectTransform box = Ui.Div(_tags, "tag", 0f, 0f, tw, _tagS.LineHeightPx);
                TextMeshProUGUI text = Label.Make(box, tag ?? "", _tagS, 0f, 0f, null, null, "text");
                _tagParts.Add((box, text));
            }
        }

        /// <summary>
        /// The baseline the runs of a group share (inline layout in a flex item centred in the band): the line is as
        /// tall as the deepest ascent plus the deepest descent of the faces on it, centred in the content box.
        /// </summary>
        private static float Baseline(params TextStyle[] styles)
        {
            float ascent = 0f, descent = 0f;
            foreach (TextStyle s in styles)
            {
                float a = TextMath.CssBaselineFromTop(s.Spec);
                ascent = Math.Max(ascent, a);
                descent = Math.Max(descent, s.LineHeightPx - a);
            }
            return (HeaderBand.InnerH - (ascent + descent)) / 2f + ascent;
        }

        /// <summary>A label placed so that its baseline lands on <paramref name="baseline"/>.</summary>
        private static void PlaceRun(TextMeshProUGUI label, TextStyle s, float x, float baseline) =>
            Ui.Place(label.rectTransform, x, baseline - TextMath.CssBaselineFromTop(s.Spec));

        /// <summary>One icon in a box of its size: the carved picture, or the line icon where there is none.</summary>
        private sealed class Picture
        {
            private readonly float _size;

            public Picture(RectTransform parent, string name, float size)
            {
                _size = size;
                Root = Ui.Div(parent, "icon " + name, 0f, 0f, size, size);
            }

            public RectTransform Root { get; }
            public UiNode Node => UiNode.Of(Root);

            public bool Paint(string id)
            {
                Sprite art = ArtImage.Load(HeaderBand.Pictures.Prefix + id);
                if (!art) return false;
                Ui.Clear(Root);
                ArtPlate.Make(Root, art, 0f, 0f, _size, _size, name: "art");
                return true;
            }

            public void Show(string id, string line, Rgba color, bool filled = false)
            {
                if (Paint(id)) return;
                Ui.Clear(Root);
                PathGraphic.Icon(Root, new IconDef("header-" + id, line, IconDef.Box24, filled), _size, color);
            }
        }

        // ---- the slip of paper --------------------------------------------------------------------------------

        /// <summary>A hover over a figure says what it is: its first word, then the lines under it.</summary>
        private void Explain(RectTransform group, Func<IReadOnlyList<string>> words)
        {
            ClickArea.On(group).HoverChanged += on =>
            {
                UiNode node = UiNode.Of(group);
                if (on && node.Visible) ShowTip(group, new TableBox(node.X, 0f, node.W, HeaderBand.InnerH), words());
                else HideTip(group);
            };
        }

        /// <summary>The one slip: under the band and what it speaks of, never taking the pointer.</summary>
        private void ShowTip(object owner, TableBox over, IReadOnlyList<string> words)
        {
            HideTip(null);
            if (words == null || words.Count == 0 || !_root) return;
            RectTransform layer = _tipLayer ? _tipLayer : _root;
            float w = Ocb.TextWidth(words[0], _tipTitleS), h = HeaderBand.TipTitleLine;
            for (int i = 1; i < words.Count; i++) w = Math.Max(w, Math.Min(HeaderBand.TipMaxTextW, Ocb.TextWidth(words[i], _tipS) + 1f));
            for (int i = 1; i < words.Count; i++) h += Ocb.TextHeight(words[i], _tipS, w);
            TableBox box = HeaderBand.TipBox(over, w, h);
            _tip = Ui.Div(layer, "ocbg-header-tip", box.X, box.Y, box.W, box.H);
            PackArt.LayPaper(_tip, box.W, box.H, HeaderBand.TipEdge);
            Label.Make(_tip, words[0], _tipTitleS, HeaderBand.TipPadX, HeaderBand.TipPadY, null, null, "title");
            float y = HeaderBand.TipPadY + HeaderBand.TipTitleLine;
            for (int i = 1; i < words.Count; i++)
            {
                float lh = Ocb.TextHeight(words[i], _tipS, w);
                Label.Make(_tip, words[i], _tipS, HeaderBand.TipPadX, y, w, lh, "text");
                y += lh;
            }
            UiNode.Of(_tip).PointerEvents = PointerEvents.None;
            _tip.SetAsLastSibling();
            _tipOwner = owner;
        }

        private void HideTip(object owner)
        {
            if (owner != null && !ReferenceEquals(owner, _tipOwner)) return;
            if (_tip) Ui.Remove(_tip);
            _tip = null;
            _tipOwner = null;
        }

        // ---- the items beside the pack ------------------------------------------------------------------------

        private void ShowItems()
        {
            IReadOnlyList<PackSlot> items = _content.Pack.Shown && _content.Items != null ? _content.Items : Array.Empty<PackSlot>();
            if (_frames.Count != items.Count)
            {
                Ui.Clear(_strip);
                _frames.Clear();
                if (items.Count > 0) PackArt.LayStrip(_strip, HeaderBand.StripX, HeaderBand.StripY, HeaderBand.StripW(items.Count), HeaderBand.StripH, HeaderBand.StripEdge);
                for (int i = 0; i < items.Count; i++) _frames.Add(new ItemFrame(this, i));
            }
            for (int i = 0; i < items.Count; i++) _frames[i].Set(items[i]);
        }

        private sealed class ItemFrame
        {
            private readonly HeaderBar _bar;
            private readonly RectTransform _root;
            private readonly ArtPlate _frame;
            private readonly BoxGraphic _ground;
            private RectTransform _picture;
            private PackSlot _item;
            private bool _hovered;

            public ItemFrame(HeaderBar bar, int index)
            {
                _bar = bar;
                Index = index;
                TableBox box = HeaderBand.SlotBox(0f, index);
                _root = Ui.Div(bar._strip, "item", box.X, box.Y, box.W, box.H);
                Sprite art = PackArt.Slot(false, false);
                if (art) _frame = ArtPlate.Make(_root, art, 0f, 0f, box.W, box.H, name: "frame");
                else _ground = BoxGraphic.Make(_root, HeaderBand.Css.Slot, 0f, 0f, box.W, box.H, "frame");
                ClickArea area = ClickArea.On(_root);
                area.Click += _ => Press();
                area.HoverChanged += on =>
                {
                    _hovered = on;
                    Restyle();
                    if (on) Tell();
                    else _bar.HideTip(this);
                };
            }

            public int Index { get; }
            public TableBox At { get; set; }

            public void Set(PackSlot item)
            {
                if (item.Same(_item)) return;
                if (_item?.Id != item.Id)
                {
                    if (_picture) Ui.Remove(_picture);
                    const float at = (HeaderBand.SlotSize - HeaderBand.SlotPicture) / 2f;
                    _picture = item.Id.Length > 0 ? ItemPicture.Make(_root, item.Id, at, at, HeaderBand.SlotPicture) : null;
                }
                _item = item;
                Restyle();
                if (_hovered) Tell();
            }

            private void Tell()
            {
                var words = new List<string> { _item.Name };
                words.AddRange(_item.Lines);
                _bar.ShowTip(this, At, words);
            }

            private void Restyle()
            {
                bool lit = _item != null && (_item.Aiming || _hovered && _item.Usable);
                if (_frame) _frame.Art = PackArt.Slot(lit, _item != null && _item.Id.Length > 0);
                else if (_ground) _ground.SetCss(HeaderBand.Css.Slot + (lit ? "border-color: #ecebe4;" : ""));
            }

            private void Press()
            {
                if (_item == null || !_item.Usable || _bar._actions.OnItem == null) return;
                _bar.HideTip(this);
                try { _bar._actions.OnItem(Index); }
                catch (Exception e) { Debug.LogException(e); }
                Microtasks.Drain();
            }
        }

        // ---- a button -----------------------------------------------------------------------------------------

        private sealed class Button
        {
            private readonly HeaderBar _bar;
            private readonly HeaderButtonKind _kind;
            private readonly BoxGraphic _box;
            private readonly Picture _icon;
            private readonly UiNode _glow;
            private bool _hovered, _ring, _lit, _closes;
            private TableBox _at;
            private static readonly string GlowAnim = "ocbg-header-glow " + HeaderBand.GlowMs + "ms ease-in-out infinite", IconAnim = "ocbg-header-lift " + HeaderBand.GlowMs + "ms ease-in-out infinite";

            public Button(HeaderBar bar, HeaderButtonKind kind)
            {
                _bar = bar;
                _kind = kind;
                Root = Ui.Div(bar._root, "ocbg-header-btn " + kind, 0f, HeaderBand.ButtonY, HeaderBand.ButtonW, HeaderBand.ButtonH);
                Node = UiNode.Of(Root);
                _box = BoxGraphic.On(Root, HeaderBand.Css.Button);
                ClickArea area = ClickArea.On(_box);
                area.Click += _ => Press();
                area.HoverChanged += on =>
                {
                    _hovered = on;
                    Restyle();
                    if (on && State.Shown) Tell();
                    else _bar.HideTip(this);
                };
                const float glow = HeaderBand.ButtonIcon + 2f * HeaderBand.GlowReach;
                RectTransform light = GradientGraphic.Css(Root, HeaderBand.Css.ButtonGlow, HeaderBand.ButtonPadX - HeaderBand.GlowReach, HeaderBand.ButtonIconTop - HeaderBand.GlowReach, glow, glow, name: "glow").rectTransform;
                _glow = UiNode.Of(light).SetOrigin(.5f, .5f);
                _glow.Visible = false;
                _icon = new Picture(Root, kind.ToString(), HeaderBand.ButtonIcon);
                UiNode.Of(_icon.Root).SetOrigin(.5f, .5f);
                _icon.Show(HeaderBand.Pictures.Of(kind), HeaderBand.Icons.Of(kind), DsTokens.Ink);
                Ui.Place(_icon.Root, HeaderBand.ButtonPadX, HeaderBand.ButtonIconTop);
                Focus = new Focusable { Target = Root, Press = Press, Ring = on => { _ring = on; Restyle(); }, CanFocus = () => Pressable };
            }

            public RectTransform Root { get; }
            public UiNode Node { get; }
            public Focusable Focus { get; }
            public HeaderButtonState State { get; private set; } = HeaderButtonState.Ready;
            private bool Pressable => _closes ? State.Shown && State.Enabled : State.Pressable;

            private void Tell()
            {
                var words = new List<string> { HeaderBand.TipOf(_bar._content.Screen, _kind) };
                string news = _kind == HeaderButtonKind.Journal ? HeaderBand.NewsLine(_bar._content.News) : "";
                if (news.Length > 0) words.Add(news);
                _bar.ShowTip(this, _at, words);
            }

            /// <param name="lit">What is open now is this button's.</param>
            /// <param name="closes">A press closes the overlay that lies over the screen.</param>
            public void SetState(HeaderButtonState state, bool lit, bool closes)
            {
                State = state;
                _closes = closes;
                if (_lit != lit)
                {
                    _lit = lit;
                    _glow.Visible = lit;
                    CssAnimator.Set(_glow.Rect, lit ? GlowAnim : "");
                    CssAnimator.Set(_icon.Root, lit ? IconAnim : "");
                }
                Node.Opacity = state.Enabled ? 1f : HeaderBand.DisabledOpacity;
                if (!state.Shown) _bar.HideTip(this);
                Restyle();
            }

            public void Place(TableBox box)
            {
                _at = box;
                Node.Place(box.X, box.Y, box.W, box.H);
            }

            private void Restyle()
            {
                _box.SetCss(HeaderBand.Css.Button + (_lit ? HeaderBand.Css.ButtonLit : "") +
                    (_hovered && Pressable ? HeaderBand.Css.ButtonHover : "") + (_ring ? FocusCss : ""));
            }

            private void Press()
            {
                if (!Pressable || !Root) return;
                _bar.HideTip(this);
                try
                {
                    if (_closes) HeaderOpen.Close();
                    else _bar._actions.Of(_kind)?.Invoke();
                }
                catch (Exception e) { Debug.LogException(e); }
                Microtasks.Drain();
            }
        }

        // ---- the table's chip back to the base ----------------------------------------------------------------

        private sealed class Chip
        {
            private readonly HeaderBar _bar;
            private readonly BoxGraphic _box;
            private bool _hovered, _ring;

            public Chip(HeaderBar bar, RectTransform parent)
            {
                _bar = bar;
                float tw = Ocb.TextWidth(HeaderBand.BackWord, bar._backS);
                Width = HeaderBand.ChipW(tw);
                Root = Ui.Div(parent, "ocbg-header-back", 0f, 0f, Width, HeaderBand.ChipH);
                Node = UiNode.Of(Root);
                _box = BoxGraphic.On(Root, HeaderBand.Css.Back);
                ClickArea area = ClickArea.On(_box);
                area.Click += _ => Press();
                area.HoverChanged += on => { _hovered = on; Restyle(); };
                Label.Make(Root, HeaderBand.BackWord, bar._backS, HeaderBand.ChipBorder + HeaderBand.ChipPadX, HeaderBand.ChipBorder, null, null, "word");
                Focus = new Focusable { Target = Root, Press = Press, Ring = on => { _ring = on; Restyle(); }, CanFocus = () => Visible };
            }

            public RectTransform Root { get; }
            public UiNode Node { get; }
            public Focusable Focus { get; }
            public float Width { get; }

            public bool Visible
            {
                get => Node && Node.Visible;
                set { if (Node) Node.Visible = value; }
            }

            private void Restyle() =>
                _box.SetCss(HeaderBand.Css.Back + (_hovered ? HeaderBand.Css.BackHover : "") + (_ring ? FocusCss : ""));

            private void Press()
            {
                if (!Visible) return;
                try { _bar._actions.OnBack?.Invoke(); }
                catch (Exception e) { Debug.LogException(e); }
                Microtasks.Drain();
            }
        }
    }
}
