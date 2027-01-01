// 灯の石板 over 灰の夢 (dungeon_exploration_v4.md §3.6): one band of the stone at a time, the fire at its foot, the chosen mark
// on the panel and 「灯す」. Lighting a mark sends the flame from the fire up the groove. The look and the movement are the
// page's the stone was drawn with (the project's lantern/slab/src/page.html); places and words are Trial.Bridge's StoneTable.
using System;
using System.Collections.Generic;
using System.Linq;
using InheritanceCore;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Meta
{
    public sealed class StoneView
    {
        private readonly DreamStay _stay;
        private readonly SceneClock _clock;
        private readonly MetaSound _sound;
        private readonly Action _leave, _popKeys, _lightSpent;
        private readonly Action[] _grown;
        private readonly RectTransform _root, _window, _side;
        private readonly FocusScope _scope;
        private StoneColumn _column = StoneColumn.Vitality;
        private int _mark, _band;
        private string _said = "";
        private bool _busy, _alive = true;
        private FlameSheet _fire;
        private UiNode _fireGlow;
        private readonly IDisposable _offFrame;

        public StoneView(RectTransform parent, DreamStay stay, SceneClock clock, MetaSound sound, Action hpGrown, Action staminaGrown, Action lightSpent, Action leave)
        {
            _stay = stay;
            _clock = clock;
            _sound = sound;
            _leave = leave;
            _grown = new[] { hpGrown, staminaGrown };
            _lightSpent = lightSpent;
            _scope = Focus.PushScope("stone");
            _root = Ui.Div(parent, "ocbg-meta-stone", 0f, 0f, MetaUtil.W, MetaUtil.H);
            BoxGraphic.Make(_root, "background: #14181a;", 0f, 0f, MetaUtil.W, MetaUtil.H, "ground").raycastTarget = true;
            RawImage wall = ArtImage.Lay(_root, StoneArt.Part("stone-wide"), 0f, 0f, MetaUtil.W, MetaUtil.H, 0f, 0f, 1f, 1f, "stone");
            if (wall) wall.color = Materials.VertexColor(new Rgba(.5f, .5f, .5f, 1f));
            TableBox w = StoneTable.Window;
            _window = Ui.Div(_root, "window", w.X, w.Y, w.W, w.H);
            _side = Ui.Div(_root, "side", 0f, 0f, MetaUtil.W, MetaUtil.H);
            ClickArea.On(_window);   // takes the wheel for the whole window
            _window.gameObject.AddComponent<DreamWheel>().Turned += step => Turn(_band + step);
            _mark = Math.Min(LanternStone.Depth - 1, Lit(_column));
            _band = LanternStone.BandOf(_mark);
            Draw();
            _popKeys = KeyStack.Push(OnKey);
            _offFrame = clock.OnFrame((dt, _) =>
            {
                if (_fire == null || !_fire.Node) return;
                _fire.Step(dt);
                _fireGlow.Scale = _fire.Flicker;
            });
        }

        private int Lit(StoneColumn column) => _stay.Dream.Lit[(int)column];

        // ================================================================================ the stone

        private void Draw()
        {
            int focused = _scope.Items.ToList().IndexOf(Focus.InScope(_scope));
            _scope.Clear();
            Ui.Clear(_window);
            Ui.Clear(_side);
            TableBox w = StoneTable.Window;
            ArtImage.Lay(_window, ArtImage.Load("Hub/slab-" + (_band + 1)), 0f, 0f, w.W, w.H, 0f, 0f, 1f, 1f, "slab");
            bool open = _band < _stay.Dream.OpenBands;
            if (_band > 0 && open) LayLit(_window, StoneTable.Seam);
            if (_band + 1 < _stay.Dream.OpenBands) LayLit(_window, StoneTable.SeamAbove);
            int first = LanternStone.FirstOf(_band), end = first + LanternStone.SizeOf(_band);
            for (int c = 0; c < LanternStone.Columns; c++)
                for (int m = first; m < Math.Min(end, Lit((StoneColumn)c)); m++)
                {
                    foreach (TableBox cut in StoneTable.Grooves(c, m)) LayLit(_window, cut);
                    LayLit(_window, StoneTable.MarkCut(c, m));
                }
            TableBox glow = StoneTable.Glow, fire = StoneTable.Fire;
            _fireGlow = UiNode.Of(GradientGraphic.Css(_window, "radial-gradient(closest-side, rgba(232,168,76,.4), rgba(232,168,76,.13) 45%, rgba(232,168,76,0))", glow.X, glow.Y, glow.W, glow.H, ellipse: true, name: "glow"));
            _fireGlow.SetOrigin(.5f, .5f);
            _fire = new FlameSheet(_window, fire.X, fire.Y, fire.W, fire.H);

            TextStyle sub = StoneArt.Display(22f, StoneArt.Dim);
            if (!open) Centred(_window, StoneTable.Band(_band).Note, sub, w.W / 2f, _band == LanternStone.Bands - 1 ? StoneTable.TopNoteY : StoneTable.NoteY);
            for (int c = 0; c < LanternStone.Columns; c++)
            {
                bool full = Lit((StoneColumn)c) >= end;
                Centred(_window, StoneTable.Column((StoneColumn)c).Name, StoneArt.Display(32f, full ? StoneArt.Gold : StoneArt.Ink), StoneTable.X(c), StoneTable.HeadingY(_band));
                for (int m = first; m < end; m++) DrawMark((StoneColumn)c, m, open);
            }
            Centred(_window, StoneTable.Counts(_stay.Record), StoneArt.Body(24f, StoneArt.Ink, 700), StoneTable.LampX, StoneTable.CountY);
            DrawSide();
            if (focused >= 0 && focused < _scope.Items.Count) Focus.Set(_scope.Items[focused]);
        }

        private static void Centred(RectTransform parent, string text, TextStyle style, float x, float y)
        {
            float tw = Ocb.TextWidth(text, style);
            Label.Make(parent, text, style, x - tw / 2f, y, tw + 2f, style.LineHeight);
        }

        private RawImage LayLit(RectTransform parent, TableBox cut, float dx = 0f, float dy = 0f)
        {
            TableBox w = StoneTable.Window;
            return ArtImage.Lay(parent, ArtImage.Load("Hub/lit-" + (_band + 1)), cut.X - dx, cut.Y - dy, cut.W, cut.H, cut.X / w.W, 1f - cut.Bottom / w.H, cut.W / w.W, cut.H / w.H, "lit");
        }

        private void DrawMark(StoneColumn column, int mark, bool open)
        {
            const float r = StoneTable.MarkR;
            float x = StoneTable.X((int)column), y = StoneTable.Y(mark);
            bool lit = mark < Lit(column), next = mark == Lit(column), chosen = column == _column && mark == _mark;
            string Css(bool hot) => "box-sizing: border-box; border-radius: 50%; border: " + (chosen ? "6px solid #d9d1bc;" : hot ? "3px solid #f4f2ea;" : next && open ? "2px solid #9aa4a6;" : "2px solid transparent;");
            BoxGraphic ring = BoxGraphic.Make(_window, Css(false), x - r - 5f, y - r - 5f, 2f * r + 10f, 2f * r + 10f, "ring");
            Rgba ink = lit ? StoneArt.Gold : open && next ? StoneArt.Ink : StoneArt.Dim;
            TextStyle name = StoneArt.Body(21f, ink, 700), cost = StoneArt.Body(20f, ink);
            name.WhiteSpace = cost.WhiteSpace = WhiteSpace.NoWrap;
            float tx = x - r + StoneTable.NameGap + 1f;
            Label.Make(_window, StoneTable.Column(column).Marks[mark].Name, name, tx, y - (lit ? name.LineHeight / 2f : 31f), 160f, name.LineHeight);
            if (!lit) Label.Make(_window, StoneTable.CostOf(mark), cost, tx, y - 1f, 160f, cost.LineHeight);
            RectTransform hit = Ui.Div(_window, "mark", x - r - 1f, y - r - 1f, 270f, 2f * r + 2f);
            ClickArea area = ClickArea.On(hit);
            area.HoverChanged += on => ring.SetCss(Css(on));
            area.Click += _ => Choose(column, mark);
            _scope.Add(hit, () => Choose(column, mark), on => ring.SetCss(Css(on)));
        }

        // ================================================================================ the side: the bands, the panel, the buttons

        private void DrawSide()
        {
            for (int b = 0; b < LanternStone.Bands; b++) DrawBand(b);

            TableBox p = StoneTable.Panel;
            RectTransform panel = Ui.Div(_side, "panel", p.X, p.Y, p.W, p.H);
            StoneArt.LayPanel(panel, StonePlate.Plain, p.W, p.H, 36f);
            StoneMark mark = StoneTable.Column(_column).Marks[_mark];
            bool lit = _mark < Lit(_column);
            const float x = 42f;
            float w = p.W - 2f * x, y = 50f;
            void Text(string text, TextStyle style, float left, float width, float gap)
            {
                float h = Ocb.TextHeight(text, style, width);
                Label.Make(panel, text, style, left, y, width, h);
                y += h + gap;
            }
            TextStyle title = StoneArt.Display(34f, StoneArt.Ink), label = StoneArt.Body(23f, StoneArt.Dim), value = StoneArt.Body(28f, StoneArt.Ink, 700);
            title.WhiteSpace = WhiteSpace.PreLine;
            title.AutoPhrase = true;
            Text(StoneTable.KindOf(_column, _mark), StoneArt.Body(23f, StoneArt.Dim), x, w, 8f);
            Text(mark.Title, title, x, w, 30f);
            foreach ((string word, string what) in new[] { (StoneTable.BeforeWord, mark.Before), (StoneTable.AfterWord, mark.After) })
            {
                Label.Make(panel, word, label, x, y + 5f, 112f, label.LineHeight);
                Text(what, value, x + 122f, w - 122f, 10f);
            }
            y += 20f;
            Text(StoneTable.Column(_column).Note, StoneArt.Prose(22f, StoneArt.Ink), x, w, 0f);
            BoxGraphic.Make(panel, "background: #465054;", x, p.H - 116f, w, 2f, "rule");
            TextStyle cost = StoneArt.Body(26f, StoneArt.Ink, 700);
            string price = StoneTable.CostOf(_mark);
            float pw = Ocb.TextWidth(price, cost) + 2f;
            Label.Make(panel, lit ? StoneTable.SpentWord : StoneTable.CostWord, label, x, p.H - 92f, 160f, label.LineHeight);
            Label.Make(panel, price, cost, p.W - x - pw, p.H - 94f, pw, cost.LineHeight);

            string why = _busy ? "" : _said.Length > 0 ? _said : StoneTable.WhyNot(_stay.Record, _column, _mark);
            TextStyle line = StoneArt.Prose(24f, StoneArt.Ink);
            float wh = Ocb.TextHeight(why, line, StoneTable.Why.W);
            line.Align = TextAlign.Right;
            Label.Make(_side, why, line, StoneTable.Why.X, StoneTable.Why.Bottom - wh, StoneTable.Why.W, wh);

            bool may = !_busy && StoneTable.MayLight(_stay.Record, _column, _mark);
            DrawButton(StoneTable.Leave, StoneTable.LeaveWord, 30f, StonePlate.Plain, Leave, true);
            DrawButton(StoneTable.PourBox, StoneTable.PourWord, 28f, StonePlate.Plain, Pour, !_busy && _stay.Dream.Light > 0);
            DrawButton(StoneTable.Go, StoneTable.GoWord, 34f, StonePlate.Pale, Kindle, may);
        }

        private void DrawBand(int band)
        {
            TableBox b = StoneTable.BandButton(band);
            bool on = band == _band, open = band < _stay.Dream.OpenBands;
            StonePlate plain = on ? StonePlate.Pale : open ? StonePlate.Plain : StonePlate.Off;
            RectTransform el = Ui.Div(_side, "band " + band, b.X, b.Y, b.W, b.H);
            ArtPlate plate = StoneArt.LayPlate(el, plain, b.W, b.H);
            Rgba ink = on ? StoneArt.Paper : open ? StoneArt.Ink : StoneArt.Dim;
            Centred(el, StoneTable.Band(band).Name, StoneArt.Display(24f, ink), b.W / 2f, b.H / 2f - 34f);
            Centred(el, StoneTable.CountOf(_stay.Dream, band), StoneArt.Number(20f, ink), b.W / 2f, b.H / 2f + 6f);
            Hold(el, plate, plain, () => Turn(band), true);
        }

        private void DrawButton(TableBox b, string word, float size, StonePlate stone, Action press, bool ready)
        {
            StonePlate plain = ready ? stone : StonePlate.Off;
            RectTransform el = Ui.Div(_side, word, b.X, b.Y, b.W, b.H);
            ArtPlate plate = StoneArt.LayPlate(el, plain, b.W, b.H);
            TextStyle st = StoneArt.Display(size, !ready ? StoneArt.Dim : plain == StonePlate.Pale ? StoneArt.Paper : StoneArt.Ink);
            Centred(el, word, st, b.W / 2f, (b.H - st.LineHeight) / 2f);
            Hold(el, plate, plain, press, ready);
        }

        private void Hold(RectTransform el, ArtPlate plate, StonePlate plain, Action press, bool ready)
        {
            void Light(bool on)
            {
                if (plate && plain == StonePlate.Plain) plate.Art = StoneArt.Plate(on ? StonePlate.Hot : plain);
            }
            ClickArea area = ClickArea.On(el);
            area.HoverChanged += Light;
            area.Click += _ => press();
            _scope.Add(el, press, Light, () => ready);
        }

        // ================================================================================ what is pressed

        private void Later() => Microtasks.Post(() => { if (_alive) Draw(); });

        private void Choose(StoneColumn column, int mark)
        {
            if (_busy) return;
            _sound.Play("uiClick");
            _column = column;
            _mark = Math.Max(0, Math.Min(LanternStone.Depth - 1, mark));
            _band = LanternStone.BandOf(_mark);
            _said = "";
            Later();
        }

        private void Turn(int band)
        {
            if (_busy || band < 0 || band >= LanternStone.Bands || band == _band) return;
            int first = LanternStone.FirstOf(band);
            Choose(_column, Math.Max(first, Math.Min(first + LanternStone.SizeOf(band) - 1, Lit(_column))));
        }

        private void Pour()
        {
            int light = _stay.Dream.Light;
            if (_busy) return;
            if (light == 0)
            {
                _sound.Play("refusal");
                return;
            }
            _stay.Pour();
            _lightSpent?.Invoke();
            _sound.Play("uiConfirm");
            _said = StoneTable.PouredLine(light);
            Later();
        }

        private void Kindle()
        {
            if (_busy) return;
            if (!StoneTable.MayLight(_stay.Record, _column, _mark))
            {
                _sound.Play("refusal");
                return;
            }
            StoneColumn column = _column;
            int mark = _mark;
            _stay.Kindle(column);
            foreach (Action grown in _grown) grown?.Invoke();
            _sound.Play("uiConfirm");
            _busy = true;
            _said = "";
            Burn(column, mark).Then(() =>
            {
                if (!_alive) return;
                _busy = false;
                _said = StoneTable.LitLine(column, mark);
                int end = LanternStone.FirstOf(_band) + LanternStone.SizeOf(_band);
                if (mark + 1 < end) _mark = mark + 1;
                Draw();
            }).Forget();
        }

        /// <summary>A flame leaves the fire, runs up what is lit, fills the new groove and then the mark.</summary>
        private async Promise Burn(StoneColumn column, int mark)
        {
            int c = (int)column;
            IReadOnlyList<(float X, float Y)> path = StoneTable.Flame(c, mark);
            var length = new float[path.Count];
            for (int i = 1; i < path.Count; i++) length[i] = length[i - 1] + Mathf.Abs(path[i].X - path[i - 1].X) + Mathf.Abs(path[i].Y - path[i - 1].Y);
            float whole = length[length.Length - 1];
            IReadOnlyList<TableBox> grooves = StoneTable.Grooves(c, mark);
            // the stretches of the path the new grooves fill, the last ones of it
            var fills = new List<(Curtain Curtain, float From, float To)>();
            for (int i = 0; i < grooves.Count; i++)
            {
                int to = path.Count - grooves.Count + i;
                Curtain.Side from = grooves.Count == 2 && i == 0 ? StoneTable.X(c) > StoneTable.LampX ? Curtain.Side.Left : Curtain.Side.Right : Curtain.Side.Foot;
                fills.Add((new Curtain(_window, grooves[i], from, LayLit), length[to - 1], length[to]));
            }
            GradientGraphic spark = GradientGraphic.Css(_window, "radial-gradient(closest-side, rgba(255,246,222,1) 14%, rgba(255,216,154,.9) 26%, rgba(232,168,76,.4) 50%, rgba(232,168,76,0))", 0f, 0f, 72f, 72f, ellipse: true, name: "spark");
            UiNode s = UiNode.Of(spark);
            await _clock.Run(350f + whole * .75f, Ease.Linear, (_, t) =>
            {
                if (!s) return;
                float at = t * whole;
                int i = 1;
                while (i < length.Length - 1 && length[i] < at) i++;
                float k = length[i] > length[i - 1] ? (at - length[i - 1]) / (length[i] - length[i - 1]) : 1f;
                s.Place(Mathf.Lerp(path[i - 1].X, path[i].X, k) - 36f, Mathf.Lerp(path[i - 1].Y, path[i].Y, k) - 36f);
                foreach ((Curtain curtain, float from, float to) in fills) curtain.Show(Mathf.Clamp01((at - from) / Mathf.Max(1f, to - from)));
            });
            if (!_alive) return;
            Ui.Remove(spark);
            var filled = new Curtain(_window, StoneTable.MarkCut(c, mark), Curtain.Side.Foot, LayLit);
            await _clock.Run(480f, Ease.Out, (e, _) => filled.Show(e));
        }

        /// <summary>A cut of the lit picture uncovered from one side.</summary>
        private sealed class Curtain
        {
            public enum Side
            {
                Foot,
                Left,
                Right,
            }

            private readonly TableBox _cut;
            private readonly Side _from;
            private readonly RectTransform _frame;
            private readonly RawImage _art;

            public Curtain(RectTransform parent, TableBox cut, Side from, Func<RectTransform, TableBox, float, float, RawImage> lay)
            {
                _cut = cut;
                _from = from;
                _frame = Ui.Div(parent, "curtain", cut.X, cut.Y, 0f, 0f);
                _frame.gameObject.AddComponent<RectMask2D>();
                _art = lay(_frame, cut, cut.X, cut.Y);
                Show(0f);
            }

            public void Show(float part)
            {
                if (!_frame || !_art) return;
                float w = _from == Side.Foot ? _cut.W : _cut.W * part, h = _from == Side.Foot ? _cut.H * part : _cut.H;
                float dx = _from == Side.Right ? _cut.W - w : 0f, dy = _from == Side.Foot ? _cut.H - h : 0f;
                Ui.Place(_frame, _cut.X + dx, _cut.Y + dy, w, h);
                Ui.Place(_art.rectTransform, -dx, -dy);
            }
        }

        private void Leave()
        {
            if (_busy) return;
            _sound.Play("uiCancel");
            _leave();
        }

        private bool OnKey(KeyEvent e)
        {
            switch (e.Key)
            {
                case "Escape":
                    if (!e.Repeat) Leave();
                    return true;
                case "ArrowLeft": Choose((StoneColumn)(((int)_column + LanternStone.Columns - 1) % LanternStone.Columns), _mark); return true;
                case "ArrowRight": Choose((StoneColumn)(((int)_column + 1) % LanternStone.Columns), _mark); return true;
                case "ArrowUp": Choose(_column, _mark + 1); return true;
                case "ArrowDown": Choose(_column, _mark - 1); return true;
                case "PageUp": Turn(_band + 1); return true;
                case "PageDown": Turn(_band - 1); return true;
                case "Enter":
                case " ":
                    if (Focus.InScope(_scope) != null) return false;
                    if (!e.Repeat) Kindle();
                    return true;
                default: return KeyStack.ModalSwallow(e);
            }
        }

        public void Destroy()
        {
            _offFrame.Dispose();
            _alive = false;
            _popKeys?.Invoke();
            _scope.Dispose();
            Ui.Remove(_root);
        }
    }
}
