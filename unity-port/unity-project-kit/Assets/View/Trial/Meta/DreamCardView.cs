// One card over 灰の夢 (Trial.Bridge's DreamCard): a slab with its lines, what may be chosen and its buttons, as tall as they are.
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
        private readonly float _inner, _itemH;

        public DreamCardView(RectTransform parent, DreamCard card, SceneClock clock, MetaSound sound, Action<DreamButton, IReadOnlyList<string>> press, Action close)
        {
            _card = card;
            _sound = sound;
            _press = press;
            _close = close;
            _scope = Focus.PushScope("dream card");
            _root = Ui.Div(parent, "ocbg-meta-dream-card", 0f, 0f, MetaUtil.W, MetaUtil.H);
            BoxGraphic scrim = BoxGraphic.Make(_root, "background: rgba(0,0,0,.45);", 0f, 0f, MetaUtil.W, MetaUtil.H, "scrim");
            ClickArea.On(scrim).Click += _ => _close();

            _inner = DreamTable.InnerW(card.Items.Count);
            TextStyle name = NameOf(StoneArt.Ink), text = TextOf(StoneArt.Ink);
            bool names = NamesOnly;
            _itemH = card.Items.Count == 0 ? 0f : 2f * DreamTable.ItemPadY + name.LineHeight + card.Items.Max(i => names || i.Text.Length == 0 ? 0f : Ocb.TextHeight(i.Text, text, DreamTable.ItemW - 2f * DreamTable.ItemPadX));
            float h = Height(), w = _inner + 2f * DreamTable.CardPad;
            _slab = Ui.Div(_root, "slab", (MetaUtil.W - w) / 2f, Math.Max(96f, (MetaUtil.H + 80f - h) / 2f), w, h);
            ArtPlate back = StoneArt.LayPanel(_slab, StonePlate.Plain, w, h, 36f);
            if (back) back.raycastTarget = true;   // a press on the slab does not close it
            Draw();
            Styler up = Styler.Of(_slab, o: 0f, y: 14f);
            clock.Tween(up, new[] { ("o", 1f), ("y", 0f) }, 220f, Ease.Out).Forget();
            _popKeys = KeyStack.Push(OnKey);
        }

        private bool NamesOnly => _card.Items.Count > DreamTable.NamesOnlyOver;

        private static TextStyle TitleStyle => StoneArt.Display(40f, StoneArt.Ink);
        private static TextStyle LineStyle => StoneArt.Prose(23f, StoneArt.Ink);
        private static TextStyle NameOf(Rgba ink) => StoneArt.Display(27f, ink);
        private static TextStyle TextOf(Rgba ink) => StoneArt.Prose(19.5f, ink);

        private int Rows => (_card.Items.Count + DreamTable.ColumnsOf(_card.Items.Count) - 1) / DreamTable.ColumnsOf(_card.Items.Count);

        private float Height()
        {
            float h = 2f * DreamTable.CardPad + TitleStyle.LineHeight + DreamTable.TitleGap + DreamTable.BlockGap + DreamTable.ButtonH;
            h += _card.Lines.Sum(l => Ocb.TextHeight(l, LineStyle, _inner) + DreamTable.LineGap) - DreamTable.LineGap;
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
            y += DreamTable.BlockGap - DreamTable.LineGap;
            int columns = DreamTable.ColumnsOf(_card.Items.Count);
            for (int i = 0; i < _card.Items.Count; i++)
                DrawItem(_card.Items[i], i % columns * (DreamTable.ItemW + DreamTable.ItemGap), y + i / columns * (_itemH + DreamTable.ItemGap));
            if (Rows > 0) y += Rows * (_itemH + DreamTable.ItemGap) - DreamTable.ItemGap + DreamTable.BlockGap;
            float x = 0f;
            foreach (DreamButton b in _card.Buttons) x += DrawButton(b, x, y) + DreamTable.ButtonGap;
            if (focused >= 0 && focused < _scope.Items.Count) Focus.Set(_scope.Items[focused]);
        }

        private void DrawItem(DreamItem item, float x, float y)
        {
            bool on = _chosen.Contains(item.Id);
            RectTransform el = Ui.Div(_content, "item " + item.Id, x, y, DreamTable.ItemW, _itemH);
            StonePlate plain = on ? StonePlate.Pale : StonePlate.Plain;
            ArtPlate plate = StoneArt.LayPlate(el, plain, DreamTable.ItemW, _itemH);
            TextStyle name = NameOf(on ? StoneArt.Paper : StoneArt.Ink), text = TextOf(on ? StoneArt.Paper : StoneArt.Ink);
            float w = DreamTable.ItemW - 2f * DreamTable.ItemPadX;
            bool alone = NamesOnly || item.Text.Length == 0;
            Label.Make(el, item.Name, name, DreamTable.ItemPadX, alone ? (_itemH - name.LineHeight) / 2f : DreamTable.ItemPadY, w, name.LineHeight);
            if (!alone) Label.Make(el, item.Text, text, DreamTable.ItemPadX, DreamTable.ItemPadY + name.LineHeight, w, _itemH - name.LineHeight - 2f * DreamTable.ItemPadY);
            Hold(el, plate, plain, () => Toggle(item.Id), () => true);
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
            _scope.Add(el, press, Light, ready);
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
