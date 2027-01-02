// 「技一覧」: the 流派 and the techniques to take, and at the base what to set out to (ui-design-base-v1 §6.8). The page is
// the prototype's first one (command-battle/game: game.js prep, next.js); its words and places are PrepTable's, its rules are
// TechniquePrep's. Nothing scrolls, and a choice redraws the whole page.
//
// A technique is moved by pulling it to a place, from the board or from the list, or by pressing it and then the other place.
// What one does is said on the board's last line while the pointer is on it.
using System;
using System.Collections.Generic;
using System.Linq;
using Depiction;
using Depiction.Bridge;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Header;
using Trial.Kit;
using TMPro;
using UnityEngine;

namespace Trial.Meta
{
    public sealed class PrepScene : IScene
    {
        private readonly PrepCtx _ctx;
        private readonly TechniquePrep _prep;
        private readonly MetaSound _sound;
        private readonly RectTransform _root, _content, _foot, _pop;
        private readonly SceneClock _clock;
        private readonly HeaderBar _header;
        private readonly FocusScope _scope;
        private readonly Styler _fade;
        private readonly Action _popKeys;
        private readonly CommandRole[] _roles = { CommandRole.Attack, CommandRole.Skill, CommandRole.Guard };
        private PrepGoal _goal;
        private bool _alive = true, _busy, _rules;

        private enum Leaf
        {
            None,
            How,
            Find,
        }

        /// <summary>The panel opened by one of the upper right's buttons.</summary>
        private Leaf _leaf;

        private readonly RectTransform _board, _pullLayer;
        private readonly List<(TechniquePlate Plate, string Id)> _seats = new List<(TechniquePlate, string)>();
        private TextMeshProUGUI _hint;

        /// <summary>The technique pressed on the board, which waits for the place to change with.</summary>
        private string _held;

        /// <summary>Why the last press or pull did nothing, said in the hint's place until the next one.</summary>
        private string _said = "";

        // The technique under the pressed pointer; once it has left its place the click that follows does nothing.
        private string _pressed;
        private Vector2 _pressedAt;
        private RectTransform _ghost;
        private bool _pulled;
        private int _over = -1;

        private PrepScene(RectTransform host, PrepCtx ctx)
        {
            _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
            _prep = ctx.Prep ?? throw new ArgumentNullException(nameof(ctx.Prep));
            _goal = ctx.Goal;
            _sound = MetaUtil.SoundOf(ctx);
            _root = MetaUtil.SceneRoot(host, "prep");
            _clock = MetaUtil.SceneClock((dt, now) => Pull(), ctx.Stage);
            _scope = Focus.PushScope("prep");

            TableBox page = PrepTable.Page;
            BoxGraphic.Make(_root, "background: #25292c;", page.X, page.Y, page.W, page.H, "ground");
            float shown = page.H / MetaUtil.H;
            ArtImage.Lay(_root, StoneArt.Part("stone-wide"), page.X, page.Y, page.W, page.H, 0f, (1f - shown) / 2f, 1f, shown, "stone");
            _content = Ui.Div(_root, "ocbg-meta-prep-page", page.X, page.Y, page.W, page.H);
            _board = BoxGraphic.Make(_root, "background: #23272a; box-shadow: 0 15px 21px -12px #000c;", page.X + PrepTable.BoardX, page.Y + PrepTable.BoardY, PrepTable.BoardW, PrepTable.BoardH, "ocbg-meta-prep-board").rectTransform;
            _foot = Ui.Div(_root, "ocbg-meta-prep-foot", 0f, 0f, MetaUtil.W, MetaUtil.H);
            _pop = Ui.Div(_root, "ocbg-meta-prep-pop", page.X, page.Y, page.W, page.H);
            _pullLayer = Ui.Div(_root, "ocbg-meta-prep-pull", 0f, 0f, MetaUtil.W, MetaUtil.H);
            UiNode.Of(_pullLayer).PointerEvents = PointerEvents.None;

            _header = HeaderBar.Create(_root, ctx.Band ?? HeaderContent.ForPrep(ctx.MaxHp, ctx.Light), new HeaderActions { OnBack = Back, OnMap = Back, OnTechniques = Back, OnJournal = OpenJournal, OnSettings = OpenSettings });
            if (ctx.OnJournal == null) _header.SetButton(HeaderButtonKind.Journal, HeaderButtonState.Off);
            if (ctx.OnSettings == null) _header.SetButton(HeaderButtonKind.Settings, HeaderButtonState.Off);

            Draw();
            _fade = Styler.Of(MetaStyle.Fade(_root), o: 1f);
            _clock.Tween(_fade, "o", 0f, 420f, Ease.Out).Forget();
            _popKeys = KeyStack.Push(OnKey);
        }

        public static IScene Mount(RectTransform host, PrepCtx ctx) => new PrepScene(host, ctx);

        // ================================================================================ the page

        private void Draw()
        {
            int focused = _scope.Items.ToList().IndexOf(Focus.InScope(_scope));
            _scope.Clear();
            foreach (Focusable f in _header.Focusables) _scope.Add(f);
            Ui.Clear(_content);
            Ui.Clear(_foot);
            Ui.Clear(_board);
            _seats.Clear();
            _rules = _ctx.Settings?.TraceWaits ?? true;

            DrawHead();
            IReadOnlyList<SchoolEntry> schools = _prep.Schools;
            for (int i = 0; i < schools.Count; i++) DrawSchool(schools[i], PrepTable.SchoolX(i));
            DrawDetails(schools.First(s => s.Id == _prep.Lineage));
            DrawBoard();
            for (int i = 0; i < PrepTable.Columns.Count; i++) DrawColumn(i);
            DrawNext();
            DrawPop();
            if (focused >= 0 && focused < _scope.Items.Count) Focus.Set(_scope.Items[focused]);
        }

        private static TextStyle Plain(Rgba color) => new TextStyle { Family = Family.Body, Weight = 400, Size = 22.5f, LineHeight = 36f, Color = color, WhiteSpace = WhiteSpace.PreLine };

        private void DrawHead()
        {
            const float mid = PrepTable.HeadY + PrepTable.HeadH / 2f;
            TextStyle title = StoneArt.Display(45f, StoneArt.Ink);
            Label.Make(_content, _ctx.Band == null ? PrepTable.Title : PrepTable.Tag, title, PrepTable.Left, mid - title.LineHeight / 2f, null, null);
            if (_ctx.Band != null) return;
            float x = PrepTable.GoalX;
            foreach (PrepGoal goal in new[] { PrepGoal.Explore, PrepGoal.Serpent })
            {
                bool on = goal == _goal;
                TextStyle name = StoneArt.Display(25.5f, on ? StoneArt.Paper : StoneArt.Ink);
                float tw = Ocb.TextWidth(PrepTable.GoalName(goal), name), w = tw + 2f * PrepTable.ButtonPadX;
                RectTransform el = Slab(_content, x, mid - PrepTable.ButtonH / 2f, w, PrepTable.ButtonH, on, () =>
                {
                    if (goal == _goal) return;
                    _goal = goal;
                    _sound.Play("uiClick");
                    Later(Draw);
                });
                Label.Make(el, PrepTable.GoalName(goal), name, PrepTable.ButtonPadX, (PrepTable.ButtonH - name.LineHeight) / 2f, tw + 2f, name.LineHeight);
                x += w + PrepTable.ButtonGap;
            }
        }

        // The buttons of the explanations and the one that is open, over the whole page: a press anywhere else closes it.
        private void DrawPop()
        {
            Ui.Clear(_pop);
            if (_leaf != Leaf.None) ClickArea.On(Ui.Div(_pop, "elsewhere", 0f, 0f, PrepTable.Page.W, PrepTable.Page.H)).Down += _ => Open(Leaf.None);
            float right = PrepTable.Left + PrepTable.Width;
            var buttons = new List<(string Word, bool On, Action Press)>
            {
                (PrepTable.HowWord, _leaf == Leaf.How, () => Open(Leaf.How)),
                (PrepTable.FindWord, _leaf == Leaf.Find, () => Open(Leaf.Find)),
            };
            if (_ctx.OnJournal != null) buttons.Add((PrepTable.JournalWord, false, OpenJournal));
            TextStyle words = Small(StoneArt.Ink);
            float x = right - buttons.Sum(b => Ocb.TextWidth(b.Word, words) + 2f * PrepTable.ButtonPadX) - (buttons.Count - 1) * PrepTable.ButtonGap;
            foreach ((string word, bool on, Action press) in buttons)
            {
                float tw = Ocb.TextWidth(word, words), w = tw + 2f * PrepTable.ButtonPadX;
                RectTransform el = Slab(_pop, x, PrepTable.HeadY + (PrepTable.HeadH - PrepTable.ButtonH) / 2f, w, PrepTable.ButtonH, on, press);
                Label.Make(el, word, words.WithColor(on ? StoneArt.Paper : StoneArt.Ink), PrepTable.ButtonPadX, (PrepTable.ButtonH - words.LineHeight) / 2f, tw + 2f, words.LineHeight);
                x += w + PrepTable.ButtonGap;
            }
            if (_leaf == Leaf.None) return;

            IReadOnlyList<TechniqueEntry> common = _prep.Common;
            List<string> held = common.Where(t => t.Held).Select(t => t.Id).ToList();
            List<TechniqueEntry> lapsed = PrepTable.Columns.SelectMany(_prep.OutOfUse).ToList();
            IReadOnlyList<string> feats = CommandText.FeatsLeft(held.Concat(lapsed.Select(t => t.Id)).ToList());
            IReadOnlyList<string> lines = _leaf == Leaf.How ? PrepTable.Rules(_rules) : PrepTable.Finding(held.Count, common.Count, lapsed, feats);
            TextStyle body = Plain(StoneArt.Ink);
            float inner = PrepTable.PopW - 2f * PrepTable.PopPadX, h = lines.Sum(l => Ocb.TextHeight(l, body, inner) + 9f) - 9f + 2f * PrepTable.PopPadY, y = PrepTable.PopPadY;
            BoxGraphic panel = BoxGraphic.Make(_pop, "box-sizing: border-box; background: #1a1e20; border: 3px solid #8b938f; box-shadow: 0 18px 39px #000c;", right - PrepTable.PopW, PrepTable.PopY, PrepTable.PopW, h, "panel");
            panel.raycastTarget = true;   // a press on it does not close it
            foreach (string line in lines)
            {
                float lh = Ocb.TextHeight(line, body, inner);
                Label.Make(panel.rectTransform, line, body, PrepTable.PopPadX, y, inner, lh);
                y += lh + 9f;
            }
        }

        private void Open(Leaf leaf)
        {
            _sound.Play("uiClick");
            _leaf = _leaf == leaf ? Leaf.None : leaf;
            Later(Draw);
        }

        private static TextStyle Small(Rgba color) => new TextStyle { Family = Family.Body, Weight = 400, Size = 21f, LineHeight = 31.5f, Color = color, WhiteSpace = WhiteSpace.PreLine };

        private void DrawSchool(SchoolEntry school, float x)
        {
            bool on = school.Id == _prep.Lineage;
            Rgba ink = on ? StoneArt.Paper : StoneArt.Ink;
            const float h = PrepTable.SchoolH;
            TextStyle name = StoneArt.Display(34f, ink);
            RectTransform el = Slab(_content, x, PrepTable.SchoolY, PrepTable.SchoolW, h, on, () =>
            {
                if (!_prep.Choose(school.Id)) return;
                _held = null;
                _sound.Play("uiConfirm");
                Changed();
            });
            string mark = PrepTable.MarkOf(school.Id);   // on the pale slab its colours are the darker ones
            ArtImage.Lay(el, StoneArt.Part(on ? mark + "-paper" : mark), PrepTable.MarkX, (h - PrepTable.MarkSize) / 2f, PrepTable.MarkSize, PrepTable.MarkSize, 0f, 0f, 1f, 1f, "mark");

            Label.Make(el, school.Name, name, PrepTable.NameX, (h - name.LineHeight) / 2f, PrepTable.SchoolW - PrepTable.NameX - 12f, name.LineHeight);
        }

        private void DrawDetails(SchoolEntry school)
        {
            TextStyle text = new TextStyle { Family = Family.Body, Weight = 400, Size = 21.75f, LineHeight = PrepTable.DetailLine, Color = StoneArt.Ink, WhiteSpace = WhiteSpace.PreLine, RichText = true };
            Label.Make(_content, Colored(school.StanceName, StoneArt.Gold) + "　" + school.Stance,
                text, PrepTable.Left + 6f, PrepTable.DetailY, PrepTable.Width - 12f, PrepTable.DetailH);
        }

        private static string Colored(string text, Rgba color) => Materials.ColorTag(color) + text + "</color>";

        // ================================================================================ the board

        private void DrawBoard()
        {
            float x = PrepTable.BoardPadX, mid = PrepTable.BoardHeadY + PrepTable.BoardHeadH / 2f;
            TextStyle head = StoneArt.Display(33f, StoneArt.Ink);
            Label.Make(_board, PrepTable.BoardHead, head, x, mid - head.LineHeight / 2f, null, null);
            x += Ocb.TextWidth(PrepTable.BoardHead, head) + 36f;
            foreach (CommandRole role in _roles)
            {
                int n = _prep.CountOf(role);
                TextStyle st = Plain(n < TechniquePrep.SeatsPerRole ? StoneArt.Gold : StoneArt.Ink);
                string text = PrepTable.RoleWord(role) + " " + n + "/" + TechniquePrep.SeatsPerRole;
                float w = Ocb.TextWidth(text, st) + 2f;
                Label.Make(_board, text, st, x, mid - st.LineHeight / 2f, w, st.LineHeight);
                x += w + 33f;
            }
            DrawSets(mid, x);
            DrawReset(mid);

            const float k = PrepTable.SeatScale;
            BoxGraphic.Make(_board, "box-sizing: border-box; border: 2px solid #000a; border-radius: 50%;", PrepTable.BoardPadX + CommandSeats.RingX * k,
                PrepTable.SeatsY + CommandSeats.RingY * k, CommandSeats.RingW * k, CommandSeats.RingH * k, "ring");
            for (int i = 0; i < CommandSeats.Count; i++) DrawSeat(i);

            TextStyle line = Plain(StoneArt.Ink).WithOverflow(TextOverflow.Ellipsis);
            line.WhiteSpace = WhiteSpace.NoWrap;
            line.RichText = true;
            _hint = Label.Make(_board, "", line, PrepTable.BoardPadX, PrepTable.HintY, PrepTable.Width, PrepTable.HintH);
            Tell(null);
        }

        // The arrangements kept for the 流派: one press takes one up, and every change stays in it by itself.
        private void DrawSets(float mid, float x)
        {
            TextStyle words = Small(StoneArt.Ink);
            float w = Ocb.TextWidth(PrepTable.SetsWord, words);
            Label.Make(_board, PrepTable.SetsWord, words, x, mid - words.LineHeight / 2f, w + 2f, words.LineHeight);
            x += w + 15f;
            for (int i = 0; i < TechniquePrep.Sets; i++)
            {
                int set = i;
                bool on = set == _prep.Set;
                RectTransform el = Slab(_board, x, mid - PrepTable.SetW / 2f, PrepTable.SetW, PrepTable.SetW, on, () =>
                {
                    if (!_prep.Open(set)) return;
                    _sound.Play("uiClick");
                    _held = null;
                    Changed();
                    _said = PrepTable.SetTaken(set);
                });
                TextStyle number = words.WithColor(on ? StoneArt.Paper : StoneArt.Ink);
                string text = (set + 1).ToString();
                float nw = Ocb.TextWidth(text, number);
                Label.Make(el, text, number, (PrepTable.SetW - nw) / 2f, (PrepTable.SetW - number.LineHeight) / 2f, nw + 2f, number.LineHeight);
                x += PrepTable.SetW + PrepTable.SetGap;
            }
        }

        private void DrawReset(float mid)
        {
            bool ready = _prep.Rearranged;
            const float h = 48f;
            RectTransform el = Ui.Div(_board, "reset", PrepTable.BoardW - PrepTable.BoardPadX - PrepTable.ResetW, mid - h / 2f, PrepTable.ResetW, h);
            ArtPlate plate = StoneArt.LayPlate(el, StonePlate.Plain, PrepTable.ResetW, h);
            TextStyle st = Plain(StoneArt.Ink);
            float w = Ocb.TextWidth(PrepTable.ResetWord, st);
            Label.Make(el, PrepTable.ResetWord, st, (PrepTable.ResetW - w) / 2f, (h - st.LineHeight) / 2f, w + 2f, st.LineHeight);
            if (!ready) UiNode.Of(el).Opacity = .45f;
            void Reset()
            {
                if (!ready) return;
                _sound.Play("uiClick");
                _prep.Reset();
                _held = null;
                Changed();
            }
            ClickArea area = ClickArea.On(el);
            area.HoverChanged += on => plate.Art = StoneArt.Plate(on && ready ? StonePlate.Hot : StonePlate.Plain);
            area.Click += _ => Press(Reset);
            _scope.Add(el, () => Press(Reset), on => plate.Art = StoneArt.Plate(on ? StonePlate.Hot : StonePlate.Plain), () => ready);
        }

        private void DrawSeat(int seat)
        {
            TableBox b = PrepTable.Seat(seat);
            string id = _prep.Seats[seat];
            RectTransform el = Ui.Div(_board, "seat " + seat, b.X, b.Y, b.W, b.H);
            TechniquePlate plate = null;
            BoxGraphic empty = null;
            if (id == null)
            {
                empty = BoxGraphic.Make(el, EmptyCss + "border-color: #8b938f;", 0f, 0f, b.W, b.H, "empty");
                TextStyle st = Small(StoneArt.Dim);
                float w = Ocb.TextWidth(PrepTable.EmptySeat, st);
                Label.Make(el, PrepTable.EmptySeat, st, (b.W - w) / 2f, (b.H - st.LineHeight) / 2f, w + 2f, st.LineHeight);
            }
            else plate = LayTechnique(el, _prep.Mine(id), b.W, b.H, id == _held);
            _seats.Add((plate, id));
            void Light(bool on)
            {
                LightSeat(seat, on);
                Tell(on && _held == null ? id : null);
            }
            Grip(el, id, () => PressSeat(seat), Light);
            _scope.Add(el, () => Press(() => PressSeat(seat)), Light);
        }

        private const string EmptyCss = "box-sizing: border-box; background: #14181a99; border: 2px dashed; ";

        // A technique's button as the battle has it, with the number it starts from.
        private TechniquePlate LayTechnique(RectTransform el, TechniqueEntry entry, float w, float h, bool held)
        {
            const float pad = TechniqueBadge.Pad * PrepTable.SeatScale;
            TechniquePlate plate = TechniquePlate.Lay(el, entry.Lineage, entry.Corners, w, h);
            StoneState state = held ? StoneState.Chosen : StoneState.Plain;
            plate.Show(state, _prep.RankOf(entry.Id));
            bool dark = TechniquePlate.DarkWords(entry.Lineage, state);
            TextStyle st = StoneArt.Display(25f * (entry.Name.Length >= 5 ? .8f : 1f), dark ? StoneArt.Paper : StoneArt.Ink);
            float room = TechniqueBadge.Lay(el, entry.Icon.ToString().ToLowerInvariant(), entry.Number, w, h, false, dark, PrepTable.SeatScale), wide = Ocb.TextWidth(entry.Name, st);
            if (wide > room) st = st.WithSize(st.Size * room / wide, st.LineHeight);
            TextStyle far = StoneArt.Body(PrepTable.SeatReachPx, st.Color, 600);
            far = far.WithSize(far.Size, far.Size * 1.1f);
            bool aimed = entry.Reach.Length > 0;
            float nameH = aimed ? st.Size * 1.05f : st.LineHeight, top = (h - nameH - (aimed ? PrepTable.SeatReachGap + far.LineHeight : 0f)) / 2f;
            Label.Make(el, entry.Name, st.WithSize(st.Size, nameH), pad, top, room + 4f, nameH);
            if (aimed) Label.Make(el, PrepTable.ReachWord(entry.Reach), far, pad, top + nameH + PrepTable.SeatReachGap, room + 4f, far.LineHeight);
            return plate;
        }

        private void LightSeat(int seat, bool on)
        {
            (TechniquePlate plate, string id) = _seats[seat];
            plate?.Show(id == _held ? StoneState.Chosen : on ? StoneState.Hot : StoneState.Plain, _prep.RankOf(id));
        }

        /// <summary>The line under the board: what a technique does, why the last press did nothing, or how the board is used.</summary>
        private void Tell(string id)
        {
            if (!_hint) return;
            TechniqueEntry entry = id == null ? null : _prep.Mine(id);
            MetaUtil.SetText(_hint, entry != null ? entry.Name + "　" + (entry.Condition.Length > 0 ? Colored(PrepTable.LapsedWords(entry.Condition), StoneArt.Gold) : "")
                + entry.Text + Colored(PrepTable.LitWords(entry.Lit), StoneArt.Gold) + Colored(PrepTable.Notes(CommandText.NotesOf(entry.Text + entry.Lit)), StoneArt.Dim) + Colored(PrepTable.GrowWords(entry.ToGrow), StoneArt.Dim) : _said.Length > 0 ? _said
                : _held != null ? PrepTable.HeldHint(CommandText.NameOf(_held)) : "");
        }

        private void Refuse(string why)
        {
            _sound.Play("refusal");
            _said = why;
            Tell(null);
            UiNode line = UiNode.Of(_hint);
            _clock.Run(360f, Ease.Linear, (_, t) => { if (line) line.PropTranslateX = Mathf.Sin(t * Mathf.PI * 6f) * 9f * (1f - t); }).Forget();
        }

        private void PressSeat(int seat)
        {
            string there = _prep.Seats[seat];
            if (_held != null && _held != there)
            {
                Stand(_held, seat);
                return;
            }
            if (there == null) return;
            _sound.Play("uiClick");
            _held = _held == null ? there : null;
            _said = "";
            Later(Draw);
        }

        private void PressInList(TechniqueEntry entry)
        {
            if (!entry.Held)
            {
                Refuse(entry.Name + "　" + PrepTable.LapsedWords(entry.Condition));
                return;
            }
            if (_held != null && !_prep.Has(entry.Id))
            {
                Stand(entry.Id, _prep.Seats.ToList().IndexOf(_held));
                return;
            }
            if (!_prep.Toggle(entry.Id))
            {
                Refuse(PrepTable.FullToTake(entry.Role));
                return;
            }
            _sound.Play("uiClick");
            _held = null;
            Changed();
        }

        private void Stand(string id, int seat)
        {
            if (!_prep.Stand(id, seat))
            {
                Refuse(PrepTable.FullToStand(TechniquePrep.Entry(id).Role));
                return;
            }
            _sound.Play("frameIn");
            _held = null;
            Changed();
        }

        // ---- pulling a technique ------------------------------------------------------------------------------------

        /// <summary>Makes a part take the pointer: a press, and with <paramref name="id"/> a pull of that technique.</summary>
        private void Grip(RectTransform el, string id, Action press, Action<bool> light)
        {
            ClickArea area = ClickArea.On(el);
            area.HoverChanged += on => { if (_ghost == null) light(on); };
            area.Down += e =>
            {
                _pulled = false;
                if (id == null || _busy || e.button != UnityEngine.EventSystems.PointerEventData.InputButton.Left) return;
                _pressed = Hit.PointerStage(out _pressedAt, _ctx.Stage) ? id : null;
            };
            area.Up += _ => LetGo();
            area.Click += _ => { if (!_pulled) Press(press); };
        }

        private void Pull()
        {
            if (_pressed == null || !Hit.PointerStage(out Vector2 at, _ctx.Stage)) return;
            TableBox b = PrepTable.Seat(0);
            if (_ghost == null)
            {
                if (Vector2.Distance(at, _pressedAt) < PrepTable.PullFrom) return;
                _pulled = true;
                _said = "";
                _ghost = Ui.Div(_pullLayer, "pulled", 0f, 0f, b.W, b.H);
                LayTechnique(_ghost, _prep.Mine(_pressed), b.W, b.H, false);
                _sound.Play("grab");
            }
            UiNode.Of(_ghost).Place(at.x - b.W / 2f, at.y - b.H * .6f);
            int over = SeatAt(at);
            if (over == _over) return;
            if (_over >= 0) LightSeat(_over, false);
            if (over >= 0) LightSeat(over, true);
            _over = over;
        }

        private void LetGo()
        {
            string id = _pressed;
            _pressed = null;
            if (_ghost == null) return;
            Ui.Remove(_ghost);
            _ghost = null;
            if (_over >= 0) LightSeat(_over, false);
            _over = -1;
            int seat = Hit.PointerStage(out Vector2 at, _ctx.Stage) ? SeatAt(at) : -1;
            if (seat >= 0 && _prep.Seats[seat] != id) Stand(id, seat);
            else Tell(null);
        }

        private int SeatAt(Vector2 at)
        {
            float x = at.x - PrepTable.Page.X - PrepTable.BoardX, y = at.y - PrepTable.Page.Y - PrepTable.BoardY;
            for (int i = 0; i < CommandSeats.Count; i++)
            {
                TableBox b = PrepTable.Seat(i);
                if (x >= b.X && x < b.Right && y >= b.Y && y < b.Bottom) return i;
            }
            return -1;
        }

        // ================================================================================ the list

        private void DrawColumn(int column)
        {
            CommandRole role = PrepTable.Columns[column];
            TextStyle head = Small(StoneArt.Dim), lack = StoneArt.Body(19.5f, StoneArt.Dim);
            head.Weight = 600;
            float x = PrepTable.ColumnX(column);
            Label.Make(_content, PrepTable.RoleWord(role), head, x, PrepTable.ListY, null, null);
            int unfound = _prep.Unfound(role);
            if (unfound > 0)
            {
                float w = Ocb.TextWidth(PrepTable.Unfound(unfound), lack) + 2f;
                Label.Make(_content, PrepTable.Unfound(unfound), lack, x + PrepTable.ColumnW - w, PrepTable.ListY + 1f, w, lack.LineHeight);
            }
            IReadOnlyList<TechniqueEntry> entries = _prep.InHand(role).Concat(_prep.OutOfUse(role)).ToList();
            bool full = _prep.CountOf(role) >= TechniquePrep.SeatsPerRole && (_held == null || TechniquePrep.Entry(_held).Role != role);
            for (int i = 0; i < entries.Count; i++) DrawChip(entries[i], PrepTable.Chip(column, i, entries.Count), full);
        }

        private void DrawChip(TechniqueEntry entry, TableBox b, bool full)
        {
            bool on = _prep.Has(entry.Id);
            RectTransform el = Ui.Div(_content, "technique", b.X, b.Y, b.W, b.H);
            if (full && !on && entry.Held) UiNode.Of(el).Opacity = .5f;
            TechniquePlate plate = TechniquePlate.Lay(el, entry.Lineage, entry.Corners, b.W, b.H);
            StoneState state = !entry.Held ? StoneState.Off : on ? StoneState.Chosen : StoneState.Plain;
            plate.Show(state, _prep.RankOf(entry.Id));
            TextStyle st = StoneArt.Display(24f, !entry.Held ? StoneArt.Dim : TechniquePlate.DarkWords(entry.Lineage, state) ? StoneArt.Paper : StoneArt.Ink);
            TextStyle far = StoneArt.Body(PrepTable.ChipReachPx, st.Color, 600);
            float farW = entry.Reach.Length > 0 ? Ocb.TextWidth(entry.Reach, far) : 0f, beside = farW > 0f ? farW + PrepTable.ChipReachGap : 0f;
            float room = b.W - 18f - beside, w = Ocb.TextWidth(entry.Name, st);
            if (w > room)
            {
                st = st.WithSize(st.Size * room / w, st.LineHeight);
                w = room;
            }
            float x = (b.W - w - beside) / 2f;
            Label.Make(el, entry.Name, st, x, (b.H - st.LineHeight) / 2f, w + 4f, st.LineHeight);
            if (farW > 0f) Label.Make(el, entry.Reach, far, x + w + PrepTable.ChipReachGap, (b.H - far.LineHeight) / 2f, farW + 2f, far.LineHeight);
            if (entry.New)
            {
                BoxGraphic tag = BoxGraphic.Make(el, "background: #ffd89a;", b.W - 24f, -3f, 30f, 27f, "new");
                TextStyle word = StoneArt.Body(18f, StoneArt.Paper, 700);
                float tw = Ocb.TextWidth(PrepTable.NewMark, word);
                Label.Make(tag.rectTransform, PrepTable.NewMark, word, (30f - tw) / 2f, (27f - word.LineHeight) / 2f, tw + 2f, word.LineHeight);
            }
            void Light(bool lit)
            {
                if (entry.Held) plate.Show(on ? StoneState.Chosen : lit ? StoneState.Hot : StoneState.Plain, _prep.RankOf(entry.Id));
                Tell(lit ? entry.Id : null);
            }
            Grip(el, entry.Held ? entry.Id : null, () => PressInList(entry), Light);
            _scope.Add(el, () => Press(() => PressInList(entry)), Light);
        }

        /// <summary>A stone to press: pale while it is the one chosen, its rim lit under the pointer or the focus.</summary>
        private RectTransform Slab(RectTransform parent, float x, float y, float w, float h, bool on, Action press)
        {
            RectTransform el = Ui.Div(parent, "slab", x, y, w, h);
            StonePlate plain = on ? StonePlate.Pale : StonePlate.Plain;
            ArtPlate plate = StoneArt.LayPlate(el, plain, w, h);
            void Light(bool lit)
            {
                if (plate) plate.Art = StoneArt.Plate(lit && !on ? StonePlate.Hot : plain);
            }
            Grip(el, null, press, Light);
            _scope.Add(el, () => Press(press), Light);
            return el;
        }

        private void Press(Action press)
        {
            if (!_busy) press();
        }

        private void DrawNext()
        {
            TableBox b = PrepTable.Next;
            string lacks = _prep.Lacks;
            bool ready = lacks.Length == 0;
            if (!ready)
            {
                TextStyle note = Plain(StoneArt.Ink).WithShadows(new TextShadow(0f, 0f, 6f, Rgba.Hex(0x000000)), new TextShadow(0f, 2f, 6f, Rgba.Hex(0x000000)));
                float w = Ocb.TextWidth(lacks, note) + 2f;
                Label.Make(_foot, lacks, note, PrepTable.NextNoteRight - w, b.Y + (b.H - note.LineHeight) / 2f, w, note.LineHeight);
            }
            RectTransform el = Ui.Div(_foot, "next", b.X, b.Y, b.W, b.H);
            StoneArt.LayPlate(el, ready ? StonePlate.Pale : StonePlate.Off, b.W, b.H, 24f);
            TextStyle st = StoneArt.Display(39f, ready ? StoneArt.Paper : StoneArt.Dim);
            string go = _ctx.GoWord ?? PrepTable.Go;
            float tw = Ocb.TextWidth(go, st);
            Label.Make(el, go, st, (b.W - tw) / 2f, (b.H - st.LineHeight) / 2f, tw + 2f, st.LineHeight);
            UiNode node = UiNode.Of(el).SetOrigin(.5f, .5f);
            ClickArea area = ClickArea.On(el);
            area.HoverChanged += on => node.PropScale = on && ready ? 1.03f : 1f;
            area.Click += _ => Go();
            _scope.Add(el, Go, ring => node.PropScale = ring ? 1.05f : 1f, () => _prep.Lacks.Length == 0);
        }

        // ================================================================================ what a press does

        private void Changed()
        {
            _said = "";
            _ctx.OnChange?.Invoke();
            Later(Draw);
        }

        // The pressed stone is drawn anew, so it is taken down once its own event is over.
        private void Later(Action then) => Microtasks.Post(() => { if (_alive) then(); });

        private void Go()
        {
            if (_busy) return;
            if (_prep.Lacks.Length > 0)
            {
                _sound.Play("refusal");
                return;
            }
            _sound.Play("uiConfirm");
            Leave(() => _ctx.OnGo?.Invoke(_goal));
        }

        // The page is not left with a choice no fight can be entered with.
        private void Back()
        {
            if (_busy) return;
            if (_ctx.Band != null || _prep.Lacks.Length > 0)
            {
                Go();
                return;
            }
            _sound.Play("uiCancel");
            Leave(() => _ctx.OnBack?.Invoke());
        }

        private void Leave(Action then)
        {
            _busy = true;
            _clock.Tween(_fade, "o", 1f, 420f, Ease.In).Then(() => { if (_alive) then(); }).Forget();
        }

        private void OpenSettings()
        {
            if (_busy || _ctx.OnSettings == null) return;
            _sound.Play("uiClick");
            _ctx.OnSettings();
        }

        private void OpenJournal()
        {
            if (!_busy) _ctx.OnJournal?.Invoke();
        }

        private bool OnKey(KeyEvent e)
        {
            if (_busy) return false;
            switch (e.Key)
            {
                case "Enter":
                case " ":
                    if (Focus.InScope(_scope) != null) return false;   // the focused stone takes it
                    if (!e.Repeat) Go();
                    return true;
                case "Escape":
                    if (e.Repeat) return true;
                    if (_leaf != Leaf.None) Open(Leaf.None);
                    else if (_held == null) OpenSettings();
                    else
                    {
                        _held = null;
                        Later(Draw);
                    }
                    return true;
                case "j":
                case "J":
                    if (!e.Repeat) OpenJournal();
                    return true;
                case "i":
                case "I":
                    if (!e.Repeat) HeaderShelf.OpenPack();
                    return true;
                case "t":
                case "T":
                    if (!e.Repeat) Back();
                    return true;
                default: return false;
            }
        }

        /// <summary>The settings closed: the 流派 and the way a line goes off may have been changed there.</summary>
        public void Refresh()
        {
            string chosen = _ctx.Settings?.Lineage;
            bool changed = chosen != null && CommandKit.IsLineage(chosen) && _prep.Choose(chosen);
            if (changed) _held = null;
            if (changed || _rules != (_ctx.Settings?.TraceWaits ?? _rules)) Draw();
        }

        public void Destroy()
        {
            _alive = false;
            _popKeys?.Invoke();
            _scope.Dispose();
            _clock.Stop();
            _header.Destroy();
            Ui.Remove(_root);
        }
    }
}
