// 荷づくり over 最初の拠点 (Trial.Bridge's CampPack): the pack laid open as on the header's page, with the crate's things on a sheet of paper
// and the frames they go into beside it.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Header;
using Trial.Kit;
using UnityEngine;

namespace Trial.Meta
{
    public sealed class CampPackView
    {
        private static readonly Rgba Cream = Rgba.Hex(0xf3e6cf), CreamSub = Rgba.Hex(0xe3d2b4);

        private readonly CampPack _pack;
        private readonly MetaSound _sound;
        private readonly Action _take, _close, _popKeys;
        private readonly RectTransform _root, _board, _reader;
        private readonly FocusScope _scope;
        private RectTransform _content;
        private CampPackItem _read;

        // What the keys stand on is found again by its name after a choice redraws the pack: a thing taken out moves the others up.
        private readonly Dictionary<string, Focusable> _named = new Dictionary<string, Focusable>(StringComparer.Ordinal);
        private string _next;
        private Vector2 _drawnAt;

        /// <param name="take">The run carries what was chosen; called after <see cref="CampPack.Take"/>.</param>
        public CampPackView(RectTransform parent, CampPack pack, SceneClock clock, MetaSound sound, Action take, Action close)
        {
            _pack = pack;
            _sound = sound;
            _take = take;
            _close = close;
            _scope = Focus.PushScope("camp pack");
            _root = Ui.Div(parent, "ocbg-meta-camp-pack", 0f, 0f, MetaUtil.W, MetaUtil.H);
            BoxGraphic shade = BoxGraphic.Make(_root, "background: #080a0cb8;", 0f, HeaderBand.H, MetaUtil.W, MetaUtil.H - HeaderBand.H, "shade");
            ClickArea.On(shade).Click += _ => _close();
            TableBox b = CampPack.Board, sheet = CampPack.Sheet, reader = CampPack.Reader;
            _board = Ui.Div(_root, "pack-board", b.X, b.Y, b.W, b.H);
            PackArt.LayBoard(_board, b.W, b.H);
            Hit.Area(_board);   // a press on the pack stays on it
            TextStyle title = StoneArt.Display(44f, Cream), hint = StoneArt.Body(21f, CreamSub);
            Label.Make(_board, CampPack.Title, title, CampPack.TitleX, CampPack.TitleY, null, null, "title");
            Label.Make(_board, CampPack.Hint, hint, CampPack.HintX, CampPack.HintY, null, null, "hint");
            PackArt.LayPaper(Ui.Div(_board, "sheet", sheet.X, sheet.Y, sheet.W, sheet.H), sheet.W, sheet.H, 34f);
            _reader = Ui.Div(_board, "reader", reader.X, reader.Y, reader.W, reader.H);
            Draw();
            Read(null);
            Styler into = Styler.Of(UiNode.Of(_board), o: 0f, y: 14f);
            clock.Tween(into, new[] { ("o", 1f), ("y", 0f) }, 220f, Ease.Out).Forget();
            _popKeys = KeyStack.Push(OnKey);
        }

        private void Draw()
        {
            Focusable focused = Focus.InScope(_scope);
            string stands = focused == null ? null : _next ?? _named.FirstOrDefault(n => n.Value == focused).Key;
            _next = null;
            _scope.Clear();
            _named.Clear();
            Hit.PointerStage(out _drawnAt);
            if (_content) Ui.Remove(_content);
            _content = Ui.Div(_board, "content", 0f, 0f, CampPack.Board.W, CampPack.Board.H);
            TextStyle onPaper = StoneArt.Display(26f, PackArt.PaperInk), onLeather = StoneArt.Display(26f, Cream);
            Head(CampPack.ToolsWord, onPaper, CampPack.ToolsHead);
            Head(CampPack.ConsumablesWord, onPaper, CampPack.ConsumablesHead);
            Head(_pack.ToolsCount, onLeather, CampPack.ToolSlotsHead);
            Head(_pack.ConsumablesCount, onLeather, CampPack.ConsumableSlotsHead);
            IReadOnlyList<CampPackItem> tools = _pack.ToolItems, consumables = _pack.ConsumableItems;
            for (int i = 0; i < tools.Count; i++) DrawItem(tools[i], CampPack.ToolItem(i));
            for (int i = 0; i < consumables.Count; i++) DrawItem(consumables[i], CampPack.ConsumableItem(i));
            for (int i = 0; i < _pack.ToolSlots; i++) DrawSlot(true, i, _pack.Tools, _pack.ToolSlots, tools);
            for (int i = 0; i < CampPack.ConsumableSlots; i++) DrawSlot(false, i, _pack.Consumables, CampPack.ConsumableSlots, consumables);
            DrawButton(CampPack.TakeWord, CampPack.TakeX, CampPack.TakeW, StonePlate.Pale, Take);
            DrawButton(CampPack.CloseWord, CampPack.CloseX, CampPack.CloseW, StonePlate.Plain, _close);
            if (stands != null && _named.TryGetValue(stands, out Focusable again)) Focus.Set(again);
        }

        private void Head(string words, TextStyle style, (float X, float Y) at) => Label.Make(_content, words, style, at.X, at.Y, null, null, "head");

        private void DrawItem(CampPackItem item, TableBox at)
        {
            const float inside = (CampPack.FrameSize - CampPack.FramePicture) / 2f, textX = CampPack.FrameSize + 12f;
            RectTransform el = Ui.Div(_content, "item " + item.Id, at.X, at.Y, at.W, at.H);
            RectTransform frame = Ui.Div(el, "frame", 0f, 0f, CampPack.FrameSize, CampPack.FrameSize);
            bool chosen = item.Count > 0;
            void Leather(bool on)
            {
                Ui.Clear(frame);
                CardPictures.Frame(frame, 0f, 0f, CampPack.FrameSize, chosen || on, !item.Locked);
                CardPictures.Icon(frame, PlaceArt.Item(item.Id), inside, inside, CampPack.FramePicture);
            }
            Leather(false);
            TextStyle name = StoneArt.Display(22f, chosen ? PackArt.PaperRust : PackArt.PaperInk).WithLineHeight(28f), effect = StoneArt.Prose(17f, chosen ? PackArt.PaperInk : PackArt.PaperSub).WithLineHeight(22f);
            float w = at.W - textX, nw = Ocb.TextWidth(item.Name, name), mark = item.Count > 1 ? 62f : chosen ? 28f : 0f;
            if (nw > w - mark)
            {
                name = name.WithSize(name.Size * (w - mark) / nw, name.LineHeight);
                nw = w - mark;
            }
            Label.Make(el, item.Name, name, textX, 0f, nw + 2f, name.LineHeight);
            if (chosen) CardPictures.Tick(el, textX + nw + 5f, 4f, 20f, PackArt.PaperRust);
            if (item.Count > 1) Label.Make(el, "×" + item.Count.ToString(CultureInfo.InvariantCulture), StoneArt.Number(20f, PackArt.PaperRust).WithLineHeight(28f), textX + nw + 28f, 0f, null, null);
            Label.Make(el, item.Effect, effect, textX, name.LineHeight, w, 2f * effect.LineHeight);
            if (item.Locked) UiNode.Of(el).Opacity = .5f;
            void Light(bool on)
            {
                if (!el) return;
                Leather(on && !item.Locked);
                Read(on ? item : null);
            }
            Hold("item " + item.Id, el, Light, () => Put(item.Id));
        }

        private void DrawSlot(bool tool, int index, IReadOnlyList<string> held, int of, IReadOnlyList<CampPackItem> items)
        {
            TableBox at = CampPack.Slot(tool, index, of);
            RectTransform el = Ui.Div(_content, "slot", at.X, at.Y, at.W, at.H);
            CampPackItem item = index < held.Count ? items.First(i => i.Id == held[index]) : null;
            float picture = CampPack.SlotPicture * at.W / CampPack.SlotSize, inside = (at.W - picture) / 2f;
            void Leather(bool on)
            {
                Ui.Clear(el);
                CardPictures.Frame(el, 0f, 0f, at.W, on, item != null);
                if (item != null) CardPictures.Icon(el, PlaceArt.Item(item.Id), inside, inside, picture);
            }
            Leather(false);
            if (item == null) return;
            Hold("slot " + tool + index, el, on =>
            {
                if (!el) return;
                Leather(on);
                Read(on ? item : null);
            }, () =>
            {
                _sound.Play("uiClick");
                _pack.TakeOut(tool, index);
                _next = "item " + item.Id;
                Later();
            });
        }

        private void Hold(string name, RectTransform el, Action<bool> light, Action press)
        {
            ClickArea area = ClickArea.On(el);
            area.HoverChanged += on =>
            {
                // A pointer left lying on the pack is no choice while the keys choose.
                if (on && Focus.InScope(_scope) != null && Hit.PointerStage(out Vector2 at) && at == _drawnAt) return;
                light(on);
            };
            area.Click += _ => press();
            Action<bool> ring = CardPictures.Ring(el);
            _named[name] = _scope.Add(el, press, on =>
            {
                light(on);
                ring(on);
            }, () => true);
        }

        private void DrawButton(string word, float x, float w, StonePlate plain, Action press)
        {
            RectTransform el = Ui.Div(_content, "button", x, CampPack.ButtonY, w, CampPack.ButtonH);
            ArtPlate plate = StoneArt.LayPlate(el, plain, w, CampPack.ButtonH);
            TextStyle st = StoneArt.Display(28f, plain == StonePlate.Pale ? StoneArt.Paper : StoneArt.Ink);
            float tw = Ocb.TextWidth(word, st);
            Label.Make(el, word, st, (w - tw) / 2f, (CampPack.ButtonH - st.LineHeight) / 2f, tw + 2f, st.LineHeight);
            Hold(word, el, on =>
            {
                if (plate && plain == StonePlate.Plain) plate.Art = StoneArt.Plate(on ? StonePlate.Hot : plain);
                else if (el) UiNode.Of(el).Filter = new ColorFilter(on ? 1.08f : 1f);
            }, press);
        }

        private void Put(string id)
        {
            bool done = _pack.Add(id);
            _sound.Play(done ? "uiClick" : "refusal");
            if (done) Later();
        }

        // The press came from a part this draws anew.
        private void Later() => Microtasks.Post(() => { if (_root) Draw(); });

        private void Take()
        {
            _sound.Play("uiConfirm");
            _pack.Take();
            _take();
        }

        /// <summary>The slip of paper: the thing under the pointer, the last one until another is pointed at.</summary>
        private void Read(CampPackItem item)
        {
            if (!_reader || item == null && _read != null) return;
            _read = item;
            Ui.Clear(_reader);
            TableBox r = CampPack.Reader;
            const float padX = 26f, padY = 18f;
            PackArt.LayPaper(_reader, r.W, r.H, 34f);
            float y = padY, w = r.W - 2f * padX;
            if (item != null)
            {
                TextStyle name = StoneArt.Display(24f, PackArt.PaperInk).WithLineHeight(32f);
                Label.Make(_reader, item.Name, name, padX, y, w, name.LineHeight);
                y += name.LineHeight + 2f;
            }
            string words = item == null ? CampPack.ReaderHint : CampPack.NoteOf(item);
            TextStyle text = StoneArt.Prose(19f, item == null ? PackArt.PaperSub : PackArt.PaperInk).WithLineHeight(27f);
            float room = r.H - y - padY + 6f;
            while (text.Size > 15f && Ocb.TextHeight(words, text, w) > room) text = text.WithSize(text.Size - 1f, text.LineHeight - 1.5f);
            Label.Make(_reader, words, text, padX, y, w, Ocb.TextHeight(words, text, w));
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
                    if (!e.Repeat) Take();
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
