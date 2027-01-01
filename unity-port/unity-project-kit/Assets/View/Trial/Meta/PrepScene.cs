// The command battle's preparation: what to set out to, the 流派, and the techniques to take (ui-design-base-v1 §6.8). The page is
// the prototype's first one (command-battle/game: game.js prep, next.js); its words and places are PrepTable's, its rules are
// TechniquePrep's. A choice redraws the whole page at the same scroll.
//
// The board of the twelve places lies over the page, in its own place until that is scrolled past and then at the top. A
// technique is moved by pulling it there, from the board or from the list, or by pressing it and then the other place.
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
        private readonly RectTransform _root, _content, _foot;
        private readonly SceneClock _clock;
        private readonly ScrollArea _scroll;
        private readonly HeaderBar _header;
        private readonly FocusScope _scope;
        private readonly Styler _fade;
        private readonly Action _popKeys;
        private readonly CommandRole[] _roles = { CommandRole.Attack, CommandRole.Skill, CommandRole.Guard };
        private PrepGoal _goal;
        private bool _alive = true, _busy, _rules;

        private readonly RectTransform _board, _pullLayer;
        private readonly List<(TechniquePlate Plate, string Id)> _seats = new List<(TechniquePlate, string)>();
        private float _boardY;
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
            _scroll = ScrollArea.Make(_root, "ocbg-meta-prep-page", page.X, page.Y, page.W, page.H);
            _content = _scroll.Content;
            _board = BoxGraphic.Make(_scroll.Viewport, "background: #23272a; box-shadow: 0 15px 21px -12px #000c;", PrepTable.BoardX, 0f, PrepTable.BoardW, PrepTable.BoardH, "ocbg-meta-prep-board").rectTransform;
            _board.GetComponent<BoxGraphic>().raycastTarget = true;   // the list under it takes no press through it
            _scroll.Scrolled += PlaceBoard;
            _foot = Ui.Div(_root, "ocbg-meta-prep-foot", 0f, 0f, MetaUtil.W, MetaUtil.H);

            _pullLayer = Ui.Div(_root, "ocbg-meta-prep-pull", 0f, 0f, MetaUtil.W, MetaUtil.H);
            UiNode.Of(_pullLayer).PointerEvents = PointerEvents.None;

            _header = HeaderBar.Create(_root, HeaderContent.ForPrep(ctx.MaxHp), new HeaderActions { OnBack = Back, OnJournal = OpenJournal, OnSettings = OpenSettings });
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

            float y = DrawPage(PrepTable.PadTop) + PrepTable.PadBottom;
            _content.sizeDelta = new Vector2(PrepTable.Page.W, y);
            _scroll.ScrollHeight = y;
            _scroll.Refresh();
            PlaceBoard();
            DrawNext();
            if (focused >= 0 && focused < _scope.Items.Count) Focus.Set(_scope.Items[focused]);
        }

        private float DrawPage(float y)
        {
            y = Words(PrepTable.Title, StoneArt.Display(69f, StoneArt.Ink), y) + 21f;
            y = DrawGoals(y) + 6f;
            foreach (string rule in PrepTable.Rules(_rules)) y = Words(rule, Plain(StoneArt.Ink), y) + 10f;
            if (_ctx.Taught.Count > 0) y = Words(PrepTable.Taught(_ctx.Taught.Select(CommandText.NameOf)), Plain(StoneArt.Amber), y) + 10f;

            y = Words(PrepTable.SchoolsHead, StoneArt.Display(33f, StoneArt.Ink), y + PrepTable.SectionGap) + 10f;
            y = Words(PrepTable.SchoolsNote(_goal), Plain(StoneArt.Ink), y) + 10f;
            IReadOnlyList<SchoolEntry> schools = _prep.Schools;
            foreach (SchoolEntry school in schools) y = DrawSchool(school, y) + PrepTable.RowGap;

            _boardY = y + PrepTable.SectionGap - PrepTable.RowGap;
            DrawBoard();
            y = _boardY + PrepTable.BoardH;
            SchoolEntry own = schools.First(s => s.Id == _prep.Lineage);
            y = DrawTechniques(own.Name + "の技", PrepTable.MarkOf(own.Id), own.Own, y + 27f);
            y = DrawTechniques(PrepTable.CommonHead, null, _ctx.Prep.Common, y + PrepTable.SectionGap);
            IReadOnlyList<string> feats = CommandText.FeatsLeft(_ctx.Prep.Common.Where(t => t.Held).Select(t => t.Id).ToList());
            if (feats.Count == 0) return y;
            y = Words(PrepTable.FeatsHead, Plain(StoneArt.Dim), y + 24f) + 6f;
            foreach (string feat in feats) y = Words(feat, Plain(StoneArt.Ink), y) + 4f;
            return Words(PrepTable.FeatsNote, Plain(StoneArt.Dim), y);
        }

        private static TextStyle Plain(Rgba color) => new TextStyle { Family = Family.Body, Weight = 400, Size = 22.5f, LineHeight = 36f, Color = color, WhiteSpace = WhiteSpace.PreLine };

        /// <summary>A heading or a paragraph down the page's left side; the y under it.</summary>
        private float Words(string text, TextStyle style, float y)
        {
            float h = Ocb.TextHeight(text, style, PrepTable.TextW);
            Label.Make(_content, text, style, PrepTable.Left, y, PrepTable.TextW, h);
            return y + h;
        }

        private float DrawGoals(float y)
        {
            TextStyle name = StoneArt.Display(28.5f, StoneArt.Ink), note = Small(StoneArt.Dim);
            float inner = PrepTable.GoalW - 2f * PrepTable.CardPadX;
            PrepGoal[] goals = { PrepGoal.Explore, PrepGoal.Serpent };
            float h = goals.Max(g => Ocb.TextHeight(PrepTable.GoalNote(g), note, inner)) + name.LineHeight + 2f * PrepTable.CardPadY;
            for (int i = 0; i < goals.Length; i++)
            {
                PrepGoal goal = goals[i];
                bool on = goal == _goal;
                RectTransform el = Slab(PrepTable.Left + i * (PrepTable.GoalW + PrepTable.GoalGap), y, PrepTable.GoalW, h, on, false, null, () =>
                {
                    if (goal == _goal) return;
                    _goal = goal;
                    _sound.Play("uiClick");
                    Later(Draw);
                });
                Label.Make(el, PrepTable.GoalName(goal), name.WithColor(on ? StoneArt.Paper : StoneArt.Ink), PrepTable.CardPadX, PrepTable.CardPadY, inner, name.LineHeight);
                Label.Make(el, PrepTable.GoalNote(goal), note.WithColor(on ? StoneArt.PaperDim : StoneArt.Dim), PrepTable.CardPadX, PrepTable.CardPadY + name.LineHeight, inner, h - name.LineHeight - 2f * PrepTable.CardPadY);
            }
            return y + h;
        }

        private static TextStyle Small(Rgba color) => new TextStyle { Family = Family.Body, Weight = 400, Size = 21f, LineHeight = 31.5f, Color = color, WhiteSpace = WhiteSpace.PreLine };

        // One 流派 to a row, so that each is read by itself.
        private float DrawSchool(SchoolEntry school, float y)
        {
            bool on = school.Id == _prep.Lineage;
            Rgba ink = on ? StoneArt.Paper : StoneArt.Ink;
            TextStyle name = StoneArt.Display(42f, ink), tell = Plain(ink), names = tell.WithColor(ink);
            tell.LineHeight = names.LineHeight = 35f;
            names.Weight = 700;
            float stanceH = Ocb.TextHeight(school.Stance, tell, PrepTable.TellW), ownH = Ocb.TextHeight(school.OwnNames, names, PrepTable.TellW);
            float h = tell.LineHeight + stanceH + ownH + 2f * PrepTable.RowPadY;
            RectTransform el = Slab(PrepTable.Left, y, PrepTable.Width, h, on, true, null, () =>
            {
                if (!_prep.Choose(school.Id)) return;
                _held = null;
                _sound.Play("uiConfirm");
                Changed();
            });
            var mark = ArtImage.Lay(el, StoneArt.Part(PrepTable.MarkOf(school.Id)), PrepTable.MarkX, (h - PrepTable.MarkSize) / 2f, PrepTable.MarkSize, PrepTable.MarkSize, 0f, 0f, 1f, 1f, "mark");
            if (mark && on) mark.color = Materials.VertexColor(Rgba.Hex(0x6b6b6b));   // the prototype's brightness(.42), light enough to keep the carving

            float nameY = (h - name.LineHeight - tell.LineHeight) / 2f;
            Label.Make(el, school.Name, name, PrepTable.NameX, nameY, PrepTable.NameW, name.LineHeight);
            Label.Make(el, school.Way, tell, PrepTable.NameX, nameY + name.LineHeight, PrepTable.NameW, tell.LineHeight);
            float ty = PrepTable.RowPadY;
            Label.Make(el, school.SuitedTo, tell.WithColor(on ? Rgba.Hex(0x5a3208) : StoneArt.Amber), PrepTable.TellX, ty, PrepTable.TellW, tell.LineHeight);
            Label.Make(el, school.Stance, tell, PrepTable.TellX, ty + tell.LineHeight, PrepTable.TellW, stanceH);
            Label.Make(el, school.OwnNames, names, PrepTable.TellX, ty + tell.LineHeight + stanceH, PrepTable.TellW, ownH);
            string[] counts = { PrepTable.TechniquesLead + school.Techniques + "/" + school.AllTechniques, PrepTable.ChainsLead + school.Found + "/" + school.Chains };
            for (int i = 0; i < counts.Length; i++)
            {
                float w = Ocb.TextWidth(counts[i], tell) + 2f;
                Label.Make(el, counts[i], tell, PrepTable.Width - PrepTable.ChainsRight - w, h / 2f + (i - 1) * tell.LineHeight, w, tell.LineHeight);
            }
            return y + h;
        }

        // ================================================================================ the board

        private void PlaceBoard() => UiNode.Of(_board).Y = Mathf.Max(0f, _boardY - _scroll.ScrollTop);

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
            DrawReset(mid);

            const float k = PrepTable.SeatScale;
            BoxGraphic.Make(_board, "box-sizing: border-box; border: 2px solid #000a; border-radius: 50%;", PrepTable.BoardPadX + CommandSeats.RingX * k,
                PrepTable.SeatsY + CommandSeats.RingY * k, CommandSeats.RingW * k, CommandSeats.RingH * k, "ring");
            for (int i = 0; i < CommandSeats.Count; i++) DrawSeat(i);

            _hint = Label.Make(_board, "", Plain(StoneArt.Ink), PrepTable.BoardPadX, PrepTable.HintY, PrepTable.Width, PrepTable.HintH);
            Tell(null);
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
            else plate = LayTechnique(el, TechniquePrep.Entry(id), b.W, b.H, id == _held);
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

        // A technique's button as the battle has it, with the picture of its kind in the number's place.
        private TechniquePlate LayTechnique(RectTransform el, TechniqueEntry entry, float w, float h, bool held)
        {
            const float icon = 36f * PrepTable.SeatScale, pad = 12f * PrepTable.SeatScale;
            TechniquePlate plate = TechniquePlate.Lay(el, entry.Lineage, entry.Corners, w, h);
            StoneState state = held ? StoneState.Chosen : StoneState.Plain;
            plate.Show(state, _prep.RankOf(entry.Id));
            bool dark = TechniquePlate.DarkWords(entry.Lineage, state);
            TextStyle st = StoneArt.Display(25f * (entry.Name.Length >= 5 ? .8f : 1f), dark ? StoneArt.Paper : StoneArt.Ink);
            float room = w - 2f * pad - icon - 6f, wide = Ocb.TextWidth(entry.Name, st);
            if (wide > room) st = st.WithSize(st.Size * room / wide, st.LineHeight);
            Label.Make(el, entry.Name, st, pad, (h - st.LineHeight) / 2f, room + 4f, st.LineHeight);
            string kind = entry.Role == CommandRole.Attack ? "i-attack" : entry.Role == CommandRole.Guard ? "i-guard" : "i-focus";
            ArtImage.Lay(el, StoneArt.Part(dark ? kind + "-paper" : kind), w - pad - icon, (h - icon) / 2f, icon, icon, 0f, 0f, 1f, 1f, "icon");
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
            TechniqueEntry entry = id == null ? null : TechniquePrep.Entry(id);
            MetaUtil.SetText(_hint, entry != null ? entry.Name + "　" + entry.Text : _said.Length > 0 ? _said
                : _held != null ? PrepTable.HeldHint(CommandText.NameOf(_held)) : PrepTable.BoardHint);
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
                LayTechnique(_ghost, TechniquePrep.Entry(_pressed), b.W, b.H, false);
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
            float x = at.x - PrepTable.Page.X - PrepTable.BoardX, y = at.y - PrepTable.Page.Y - UiNode.Of(_board).Y;
            if (at.y < PrepTable.Page.Y) return -1;
            for (int i = 0; i < CommandSeats.Count; i++)
            {
                TableBox b = PrepTable.Seat(i);
                if (x >= b.X && x < b.Right && y >= b.Y && y < b.Bottom) return i;
            }
            return -1;
        }

        // ================================================================================ the list

        private float DrawTechniques(string title, string mark, IReadOnlyList<TechniqueEntry> entries, float y)
        {
            TextStyle head = StoneArt.Display(36f, StoneArt.Ink);
            float x = PrepTable.Left;
            if (mark != null && ArtImage.Lay(_content, StoneArt.Part(mark), x, y - 3f, 54f, 54f, 0f, 0f, 1f, 1f, "mark")) x += 72f;
            Label.Make(_content, title, head, x, y, null, null);
            y += head.LineHeight + 9f;
            BoxGraphic.Make(_content, "background: #ffffff2b;", PrepTable.Left, y, PrepTable.Width, 1.5f, "rule");
            y += 16f;
            float bottom = y;
            for (int i = 0; i < _roles.Length; i++)
            {
                float cx = PrepTable.Left + PrepTable.ColumnX(i), cy = y;
                TextStyle kind = Plain(StoneArt.Dim);
                kind.Weight = 600;
                Label.Make(_content, PrepTable.RoleWord(_roles[i]), kind, cx, cy, PrepTable.ColumnW, kind.LineHeight);
                cy += kind.LineHeight + 10f;
                foreach (TechniqueEntry entry in entries.Where(e => e.Held && e.Role == _roles[i])) cy = DrawTechnique(entry, cx, cy) + PrepTable.CardGap;
                int unfound = entries.Count(e => !e.Held && e.Role == _roles[i]);
                if (unfound > 0)
                {
                    TextStyle lack = Plain(StoneArt.Dim);
                    Label.Make(_content, PrepTable.Unfound(unfound), lack, cx, cy, PrepTable.ColumnW, lack.LineHeight);
                    cy += lack.LineHeight + PrepTable.CardGap;
                }
                bottom = Mathf.Max(bottom, cy - PrepTable.CardGap);
            }
            return bottom;
        }

        private float DrawTechnique(TechniqueEntry entry, float x, float y)
        {
            bool on = _prep.Has(entry.Id), full = !on && _prep.CountOf(entry.Role) >= TechniquePrep.SeatsPerRole;
            float w = PrepTable.ColumnW, inner = w - 2f * PrepTable.CardPadX;
            TextStyle name = StoneArt.Display(28.5f, on ? StoneArt.Paper : StoneArt.Ink), text = Small(on ? StoneArt.PaperDim : StoneArt.Dim);
            string body = entry.Text + (entry.Lit.Length > 0 ? "\n" + PrepTable.LitLead + entry.Lit : "");
            float bodyH = Ocb.TextHeight(body, text, inner), h = name.LineHeight + bodyH + 2f * PrepTable.CardPadY;
            RectTransform el = Slab(x, y, w, h, on, false, entry.Id, () => PressInList(entry));
            if (full) UiNode.Of(el).Opacity = .5f;
            Label.Make(el, entry.Name, name, PrepTable.CardPadX, PrepTable.CardPadY, inner, name.LineHeight);
            Label.Make(el, body, text, PrepTable.CardPadX, PrepTable.CardPadY + name.LineHeight, inner, bodyH);
            return y + h;
        }

        /// <summary>A stone to press: pale while it is the one chosen, its rim lit under the pointer or the focus.</summary>
        private RectTransform Slab(float x, float y, float w, float h, bool on, bool large, string id, Action press)
        {
            RectTransform el = Ui.Div(_content, "slab", x, y, w, h);
            StonePlate plain = on ? StonePlate.Pale : StonePlate.Plain;
            ArtPlate plate = large ? StoneArt.LayPanel(el, plain, w, h, PrepTable.Corner) : StoneArt.LayPlate(el, plain, w, h, PrepTable.Corner);
            void Light(bool lit)
            {
                StonePlate now = lit && !on ? StonePlate.Hot : plain;
                if (plate) plate.Art = large ? StoneArt.Panel(now) : StoneArt.Plate(now);
            }
            Grip(el, id, press, Light);
            float over = 20f + (id == null ? 0f : PrepTable.BoardH);   // the list lies under the board
            _scope.Add(el, () => Press(press), ring =>
            {
                Light(ring);
                if (ring) _scroll.ScrollIntoView(y - over, h + over + 20f, true);
            });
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
            float tw = Ocb.TextWidth(PrepTable.Go, st);
            Label.Make(el, PrepTable.Go, st, (b.W - tw) / 2f, (b.H - st.LineHeight) / 2f, tw + 2f, st.LineHeight);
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

        private void Back()
        {
            if (_busy) return;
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
                    if (_held == null) OpenSettings();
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
                case "ArrowDown": _scroll.ScrollBy(100f, true); return true;
                case "ArrowUp": _scroll.ScrollBy(-100f, true); return true;
                case "PageDown": _scroll.ScrollBy(PrepTable.Page.H - 120f, true); return true;
                case "PageUp": _scroll.ScrollBy(120f - PrepTable.Page.H, true); return true;
                case "Home": _scroll.ScrollTo(0f, true); return true;
                case "End": _scroll.ScrollTo(_scroll.MaxScroll, true); return true;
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
