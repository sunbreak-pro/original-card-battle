// One card over 灰の夢 (Trial.Bridge's DreamCard): a slab with its lines, its figures or what was found, what may be chosen and its buttons, as tall as they are.
using System;
using System.Collections.Generic;
using System.Linq;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Meta
{
    public sealed class DreamCardView
    {
        private readonly DreamCard _card;
        private readonly MetaSound _sound;
        private readonly RectTransform _root, _slab;
        private readonly FocusScope _scope;
        private readonly Action _popKeys, _close;
        private readonly Action<DreamButton, IReadOnlyList<string>> _press;
        private readonly HashSet<string> _chosen = new HashSet<string>(StringComparer.Ordinal);
        private readonly EnemyLooks _enemy;
        private readonly PortraitSize _portrait;
        private readonly bool _portraits;
        private readonly float _inner, _itemW, _itemH;
        private readonly int _columns;

        public DreamCardView(RectTransform parent, DreamCard card, EnemyLooks enemy, SceneClock clock, MetaSound sound, Action<DreamButton, IReadOnlyList<string>> press, Action close)
        {
            _card = card;
            _enemy = enemy;
            _sound = sound;
            _press = press;
            _close = close;
            _scope = Focus.PushScope("dream card");
            _root = Ui.Div(parent, "ocbg-meta-dream-card", 0f, 0f, MetaUtil.W, MetaUtil.H);
            BoxGraphic scrim = BoxGraphic.Make(_root, "background: rgba(0,0,0,.45);", 0f, 0f, MetaUtil.W, MetaUtil.H, "scrim");
            ClickArea.On(scrim).Click += _ => _close();

            _inner = DreamTable.InnerW(card);
            _portraits = card.Portraits && card.Items.Count > 0;
            _portrait = DreamTable.PortraitOf(card.Items.Count);
            _columns = _portraits ? _portrait.Columns : DreamTable.ColumnsOf(card.Items.Count);
            _itemW = _portraits ? _portrait.W : DreamTable.ItemW;
            TextStyle name = NameOf(StoneArt.Ink), text = TextOf(StoneArt.Ink);
            bool names = NamesOnly;
            _itemH = card.Items.Count == 0 ? 0f : _portraits ? _portrait.H
                : Math.Max(card.Items.Any(i => i.Art.Kind != PlaceArtKind.None) ? DreamTable.FrameSize + 2f * DreamTable.FrameX : 0f,
                    2f * DreamTable.ItemPadY + name.LineHeight + card.Items.Max(i => names || i.Text.Length == 0 ? 0f : Ocb.TextHeight(i.Text, text, TextRoom(i))));
            float h = Height(), w = _inner + 2f * DreamTable.CardPad;
            _slab = Ui.Div(_root, "slab", (MetaUtil.W - w) / 2f, Math.Max(96f, (MetaUtil.H + 80f - h) / 2f), w, h);
            ArtPlate back = StoneArt.LayPanel(_slab, StonePlate.Plain, w, h, 36f);
            if (back) back.raycastTarget = true;   // a press on the slab does not close it
            Draw();
            Styler up = Styler.Of(_slab, o: 0f, y: 14f);
            clock.Tween(up, new[] { ("o", 1f), ("y", 0f) }, 220f, Ease.Out).Forget();
            _popKeys = KeyStack.Push(OnKey);
        }

        private bool NamesOnly => !_portraits && _card.Items.Count > DreamTable.NamesOnlyOver;

        private static TextStyle TitleStyle => StoneArt.Display(40f, StoneArt.Ink);
        private static TextStyle LineStyle => StoneArt.Prose(23f, StoneArt.Ink);
        private static TextStyle NameOf(Rgba ink) => StoneArt.Display(27f, ink);
        private static TextStyle TextOf(Rgba ink) => StoneArt.Prose(19.5f, ink);

        private int Rows => (_card.Items.Count + _columns - 1) / _columns;

        private static float TextLeft(DreamItem item) => item.Art.Kind == PlaceArtKind.None ? DreamTable.ItemPadX : DreamTable.FrameX + DreamTable.FrameSize + DreamTable.FrameGap;
        private static float TextRoom(DreamItem item) => DreamTable.ItemW - TextLeft(item) - DreamTable.ItemPadX;

        private float Height()
        {
            float h = 2f * DreamTable.CardPad + TitleStyle.LineHeight + DreamTable.TitleGap + DreamTable.BlockGap + DreamTable.ButtonH;
            h += _card.Lines.Sum(l => Ocb.TextHeight(l, LineStyle, _inner) + DreamTable.LineGap) - DreamTable.LineGap;
            h += _card.Gains.Count * DreamTable.GainH;
            if (_card.Found != null) h += DreamTable.FoundH;
            if (Rows > 0) h += DreamTable.BlockGap + Rows * (_itemH + DreamTable.ItemGap) - DreamTable.ItemGap;
            return h;
        }

        private RectTransform _content;

        private void Draw()
        {
            int focused = _scope.Items.ToList().IndexOf(Focus.InScope(_scope));
            _scope.Clear();
            if (_content) Ui.Remove(_content);
            _content = Ui.Div(_slab, "content", DreamTable.CardPad, DreamTable.CardPad, _inner, _slab.rect.height - 2f * DreamTable.CardPad);
            float y = 0f;
            TextStyle title = TitleStyle, line = LineStyle;
            Label.Make(_content, _card.Title, title, 0f, y, _inner, title.LineHeight);
            y += title.LineHeight + DreamTable.TitleGap;
            foreach (string l in _card.Lines)
            {
                float lh = Ocb.TextHeight(l, line, _inner);
                Label.Make(_content, l, line, 0f, y, _inner, lh);
                y += lh + DreamTable.LineGap;
            }
            foreach (DreamGain gain in _card.Gains)
            {
                DrawGain(gain, y);
                y += DreamTable.GainH;
            }
            if (_card.Found != null)
            {
                DrawFound(_card.Found, y);
                y += DreamTable.FoundH;
            }
            y += DreamTable.BlockGap - DreamTable.LineGap;
            for (int i = 0; i < _card.Items.Count; i++)
                DrawItem(_card.Items[i], i % _columns * (_itemW + DreamTable.ItemGap), y + i / _columns * (_itemH + DreamTable.ItemGap));
            if (Rows > 0) y += Rows * (_itemH + DreamTable.ItemGap) - DreamTable.ItemGap + DreamTable.BlockGap;
            float x = 0f;
            foreach (DreamButton b in _card.Buttons) x += DrawButton(b, x, y) + DreamTable.ButtonGap;
            if (focused >= 0 && focused < _scope.Items.Count) Focus.Set(_scope.Items[focused]);
        }

        private void DrawGain(DreamGain gain, float y)
        {
            TextStyle number = StoneArt.Number(30f, StoneArt.Ink), to = StoneArt.Number(30f, StoneArt.Gold), of = StoneArt.Number(24f, StoneArt.Dim), text = LineStyle;
            float x = 0f;
            void Put(string words, TextStyle st, float gap)
            {
                float w = Ocb.TextWidth(words, st);
                Label.Make(_content, words, st, x, y + (DreamTable.GainH - st.LineHeight) / 2f, w + 2f, st.LineHeight);
                x += w + gap;
            }
            void Picture(PlaceArt art)
            {
                CardPictures.Icon(_content, art, x, y + (DreamTable.GainH - DreamTable.GainIcon) / 2f, DreamTable.GainIcon);
                x += DreamTable.GainIcon + 16f;
            }
            void Arrow()
            {
                CardPictures.Arrow(_content, 0f, x, y + (DreamTable.GainH - 24f) / 2f, 24f, StoneArt.Dim);
                x += 24f + 16f;
            }
            Picture(gain.Art);
            if (gain.Into.Kind != PlaceArtKind.None)
            {
                Arrow();
                Picture(gain.Into);
            }
            if (gain.To.Length > 0)
            {
                Put(gain.From, number, 16f);
                Arrow();
                Put(gain.To, to, 10f);
                Put("/ " + gain.Of, of, 16f);
            }
            if (gain.Text.Length > 0) Put(gain.Text, text, 0f);
        }

        private void DrawFound(DreamFound found, float y)
        {
            CardPictures.Boxed(_content, found.Art, _enemy, 0f, y, DreamTable.FoundW, DreamTable.FoundH, false);
            TextStyle name = StoneArt.Display(36f, StoneArt.Gold), text = LineStyle, note = StoneArt.Prose(20f, StoneArt.Dim);
            float x = DreamTable.FoundW + DreamTable.FoundGap, w = _inner - x;
            float th = Ocb.TextHeight(found.Text, text, w), nh = Ocb.TextHeight(found.Note, note, w), top = y + (DreamTable.FoundH - name.LineHeight - 8f - th - 14f - nh) / 2f;
            Label.Make(_content, found.Name, name, x, top, w, name.LineHeight);
            Label.Make(_content, found.Text, text, x, top + name.LineHeight + 8f, w, th);
            Label.Make(_content, found.Note, note, x, top + name.LineHeight + 8f + th + 14f, w, nh);
        }

        private void DrawItem(DreamItem item, float x, float y)
        {
            bool on = _chosen.Contains(item.Id);
            RectTransform el = Ui.Div(_content, "item " + item.Id, x, y, _itemW, _itemH);
            StonePlate plain = on ? StonePlate.Pale : StonePlate.Plain;
            ArtPlate plate = StoneArt.LayPlate(el, plain, _itemW, _itemH);
            Rgba ink = on ? StoneArt.Paper : StoneArt.Ink;
            if (_portraits) DrawPortrait(el, item, on, ink);
            else
            {
                TextStyle name = NameOf(ink), text = TextOf(ink);
                float left = TextLeft(item), w = TextRoom(item);
                if (item.Art.Kind != PlaceArtKind.None)
                {
                    float at = (_itemH - DreamTable.FrameSize) / 2f, inside = (DreamTable.FrameSize - DreamTable.FramePicture) / 2f;
                    CardPictures.Frame(el, DreamTable.FrameX, at, DreamTable.FrameSize, false, true);
                    CardPictures.Icon(el, item.Art, DreamTable.FrameX + inside, at + inside, DreamTable.FramePicture);
                }
                bool alone = NamesOnly || item.Text.Length == 0;
                float th = alone ? 0f : Ocb.TextHeight(item.Text, text, w), top = (_itemH - name.LineHeight - th) / 2f;
                Label.Make(el, item.Name, name, left, top, w, name.LineHeight);
                if (!alone) Label.Make(el, item.Text, text, left, top + name.LineHeight, w, th);
            }
            Hold(el, plate, plain, () => Toggle(item.Id), () => true);
        }

        private void DrawPortrait(RectTransform el, DreamItem item, bool on, Rgba ink)
        {
            const float pad = 14f;
            CardPictures.Boxed(el, item.Art, _enemy, pad, pad, _itemW - 2f * pad, _portrait.Picture, on);
            TextStyle name = StoneArt.Display(_portrait.Name, ink);
            bool way = item.Way.HasValue || item.Text.Length > 0, under = way || item.Moves > 0;
            float foot = _itemH - pad - _portrait.Picture, block = name.LineHeight + (under ? 28f : 0f), y = pad + _portrait.Picture + (foot - block) / 2f - 2f;
            CardPictures.Centred(el, item.Name, name, _itemW / 2f, y, _itemW - 2f * pad);
            y += name.LineHeight + 2f;
            if (item.Moves > 0) CardPictures.Diamonds(el, item.Seen, item.Moves, _itemW / 2f, y + 4f, _itemW - 2f * pad, on ? StoneArt.PaperGain : StoneArt.Amber, on ? StoneArt.PaperDim : StoneArt.Dim);
            else if (way)
            {
                TextStyle text = StoneArt.Number(19f, ink);
                float tw = Ocb.TextWidth(item.Text, text), arrow = item.Way.HasValue ? 30f : 0f, left = (_itemW - arrow - tw) / 2f;
                if (item.Way is float degrees) CardPictures.Arrow(el, degrees, left, y + 1f, 23f, on ? StoneArt.PaperGain : StoneArt.Amber);
                Label.Make(el, item.Text, text, left + arrow, y, tw + 2f, text.LineHeight);
            }
        }

        private void Toggle(string id)
        {
            if (!_chosen.Remove(id))
            {
                if (_chosen.Count >= _card.Most)
                {
                    if (_card.Most > 1)
                    {
                        _sound.Play("refusal");
                        return;
                    }
                    _chosen.Clear();
                }
                _chosen.Add(id);
            }
            _sound.Play("uiClick");
            Microtasks.Post(() => { if (_root) Draw(); });
        }

        private float DrawButton(DreamButton button, float x, float y)
        {
            bool ready = _chosen.Count >= button.Least;
            StonePlate plain = !ready ? StonePlate.Off : button.Main ? StonePlate.Pale : StonePlate.Plain;
            TextStyle st = StoneArt.Display(28f, !ready ? StoneArt.Dim : button.Main ? StoneArt.Paper : StoneArt.Ink);
            float tw = Ocb.TextWidth(button.Label, st), w = Math.Max(200f, tw + 2f * DreamTable.ButtonPadX);
            RectTransform el = Ui.Div(_content, "button", x, y, w, DreamTable.ButtonH);
            ArtPlate plate = StoneArt.LayPlate(el, plain, w, DreamTable.ButtonH);
            Label.Make(el, button.Label, st, (w - tw) / 2f, (DreamTable.ButtonH - st.LineHeight) / 2f, tw + 2f, st.LineHeight);
            Hold(el, plate, plain, () => Press(button), () => ready);
            return w;
        }

        private void Press(DreamButton button)
        {
            if (_chosen.Count < button.Least) _sound.Play("refusal");
            else _press(button, _card.Items.Where(i => _chosen.Contains(i.Id)).Select(i => i.Id).ToList());
        }

        private void Hold(RectTransform el, ArtPlate plate, StonePlate plain, Action press, Func<bool> ready)
        {
            // the pale stone has no hot one of its own: it is lifted a little instead
            void Light(bool on)
            {
                if (plate && plain == StonePlate.Plain) plate.Art = StoneArt.Plate(on ? StonePlate.Hot : plain);
                else if (el && plain == StonePlate.Pale) UiNode.Of(el).Filter = on ? new ColorFilter(1.08f) : new ColorFilter(1f);
            }
            ClickArea area = ClickArea.On(el);
            area.HoverChanged += Light;
            area.Click += _ => press();
            Action<bool> ring = CardPictures.Ring(el);
            _scope.Add(el, press, on =>
            {
                Light(on);
                ring(on);
            }, ready);
        }

        private bool OnKey(KeyEvent e)
        {
            switch (e.Key)
            {
                case "Escape":
                    if (!e.Repeat) _close();
                    return true;
                case "Enter":
                case " ":
                    if (Focus.InScope(_scope) != null) return false;
                    DreamButton main = _card.Buttons.FirstOrDefault(b => b.Main);
                    if (!e.Repeat && main != null) Press(main);
                    return true;
                case "Tab":
                    Focus.MoveTab(e.ShiftKey);
                    return true;
                case "ArrowLeft":
                case "ArrowRight":
                case "ArrowUp":
                case "ArrowDown":
                    Focus.MoveArrow(e.Key);
                    return true;
                default: return KeyStack.ModalSwallow(e);
            }
        }

        public void Destroy()
        {
            _popKeys?.Invoke();
            _scope.Dispose();
            Ui.Remove(_root);
        }
    }
}
