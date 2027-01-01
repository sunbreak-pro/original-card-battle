// The command battle's board in the hand's place (IHand): twelve techniques on an oval, drawn through with one line. It decides
// nothing: what each button says and whether it can follow is the source's desk (ICommandDesk), how a line is read is TraceLine's,
// where things stand CommandLayout's. A line let go hands its techniques to the player one at a time, each when the flow is ready
// for it, through the same OnRelease a card is played with.
using System;
using System.Collections.Generic;
using System.Linq;
using Depiction;
using TMPro;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    public sealed class CommandPad : IHand
    {
        private const string BoardCss = "background: linear-gradient(#14181a, #191e20);";
        private const string OvalCss = "border: 2px solid #000000aa; border-radius: 50%; box-shadow: 0 1px 0 #ffffff1f;";
        private const string SayCss = "background: #2a0f0d; border: 1px solid #d9574a;", SayOkCss = "background: #1b1f1c; border: 1px solid #8b9384;";
        private const float TilePad = 16f, TileIcon = 30f, FoundIcon = 20f;
        private const float EnemyTurnAlpha = .5f, FoundTracingAlpha = .22f, FoundArmedAlpha = .4f;

        private sealed class Tile
        {
            public CommandTile Of;
            public StageBox Box;
            public RectTransform El;
            public ArtPlate Plate, Fittings;
            public int Rank;
            public StonePlate Shown;
            public RectTransform Words;
            public string Key = "";
        }

        private sealed class Chain
        {
            public FoundChain Of;
            public StageBox Box;
            public RectTransform El;
            public ArtPlate Plate;
        }

        private readonly BattleViewEnv _env;
        private readonly HandOpts _opts;
        private readonly ICommandDesk _desk;
        private readonly Func<DepictionFrame> _frame;
        private readonly RectTransform _ground, _board, _foundRow;
        private readonly CommandStroke _stroke;
        private readonly CommandStrip _strip;
        private readonly CommandNotice _notice;
        private readonly Action _offFrame;
        private readonly List<Tile> _tiles = new List<Tile>();
        private readonly List<Chain> _found = new List<Chain>();
        private string _foundKey = "";
        private List<CardFace> _faces = new List<CardFace>();

        private TraceLine _trace;
        private bool _drawing;
        private TracePlan _plan;
        private CommandTile _told;
        private CardFace _held;
        private readonly List<string> _queue = new List<string>();
        private List<string> _running = new List<string>();
        private IReadOnlyList<ChainMark> _runningMarks = Array.Empty<ChainMark>();
        private int _ran = -1, _aim = -1, _shownRest = -1;

        private bool _interactable, _blocked, _resolving;
        private Action _onTry, _onGrab;
        private StagePoint _pointer = new StagePoint(-9999f, -9999f);
        private string _hovered;
        private RectTransform _tip, _explain, _fire, _quit, _say, _refusal;
        private float _sayUntil, _refusalUntil;

        public CommandPad(BattleViewEnv env, HandOpts opts, ICommandDesk desk, Func<DepictionFrame> frame)
        {
            _env = env ?? throw new ArgumentNullException(nameof(env));
            _opts = opts ?? throw new ArgumentNullException(nameof(opts));
            _desk = desk ?? throw new ArgumentNullException(nameof(desk));
            _frame = frame ?? throw new ArgumentNullException(nameof(frame));
            _ground = BoxGraphic.Make(env.Layer.Panels, BoardCss, 0f, CommandLayout.BoardTop, L.W, L.H - CommandLayout.BoardTop, "command-ground").rectTransform;
            UiNode.Of(_ground).Z = -5;
            BoxGraphic.Make(_ground, "background: #e8a84c66;", 0f, 0f, L.W, 2f, "edge");
            StageBox ring = CommandLayout.Ring;
            BoxGraphic.Make(_ground, OvalCss, ring.X, ring.Y - CommandLayout.BoardTop, ring.W, ring.H, "oval");
            // Under the buttons, so the line never covers their words.
            _stroke = new CommandStroke(env.Layer.Hand, () => env.Real.Now);
            _board = Ui.Div(env.Layer.Hand, "command-board", 0f, 0f, L.W, L.H);
            _foundRow = Ui.Div(_board, "command-found", 0f, 0f, L.W, L.H);
            _strip = new CommandStrip(env.Layer.Hud);
            _notice = new CommandNotice(env);
            env.Geom.HandCard = id => _tiles.Where(t => t.Of.Id == id).Select(t => (StagePoint?)Middle(t.Box)).FirstOrDefault();
            _offFrame = env.Clock.OnFrame((dt, real) => Frame());
        }

        private static StagePoint Middle(StageBox b) => new StagePoint(b.X + b.W / 2f, b.Y + b.H / 2f);

        private static bool Within(StageBox b, StagePoint p) => p.X >= b.X && p.X <= b.X + b.W && p.Y >= b.Y && p.Y <= b.Y + b.H;

        private int Rest => _opts.RestingUnit != null ? _opts.RestingUnit() : -1;

        private bool Armed => _trace != null && !_drawing;

        private IReadOnlyList<string> Line => _trace != null ? _trace.Line : Array.Empty<string>();

        private bool WaitsForPress => !(_env.Settings is TrialBattleSettings own) || own.Settings.TraceWaits;

        private void Play(string name) => _env.Audio.Play(name);

        // ---- the frame ------------------------------------------------------------------------------------------

        public bool SameHand(IReadOnlyList<CardFace> faces) => _faces.Count == faces.Count && _faces.Zip(faces, (a, b) => a.Id == b.Id).All(same => same);

        public void Build(IReadOnlyList<CardFace> faces) => Bind(faces);

        public void Bind(IReadOnlyList<CardFace> faces)
        {
            _faces = faces.ToList();
            Refresh();
        }

        public void Layout() { }

        public void Clear()
        {
            Drop(false);
            _queue.Clear();
            _faces.Clear();
        }

        // No card is drawn or discarded: the flow's beats for them count the hand.
        public int Count() => 0;

        public IReadOnlyList<CardFace> Faces() => _faces;

        /// <summary>The buttons as the battle stands, or as it will stand once the line is done.</summary>
        private void Refresh()
        {
            _shownRest = Rest;
            IReadOnlyList<CommandTile> now = _plan != null && Line.Count > 0 ? _plan.Tiles : _desk.Tiles(Rest);
            if (_tiles.Count != now.Count || _tiles.Where((t, i) => t.Of.Id != now[i].Id).Any()) Build(now);
            for (int i = 0; i < now.Count; i++) Show(_tiles[i], now[i]);
            ShowFound();
        }

        private void Build(IReadOnlyList<CommandTile> tiles)
        {
            foreach (Tile t in _tiles) Ui.Remove(t.El);
            _tiles.Clear();
            IReadOnlyList<StageBox> boxes = CommandLayout.Tiles(tiles);
            for (int i = 0; i < tiles.Count; i++)
            {
                StageBox b = boxes[i];
                RectTransform el = Ui.Div(_board, "command " + tiles[i].Id, b.X, b.Y, b.W, b.H);
                _tiles.Add(new Tile { Of = tiles[i], Box = b, El = el, Plate = CommandArt.LayPlate(el, StonePlate.Plain, b.W, b.H), Fittings = CommandArt.LayRank(el, b.W, b.H) });
            }
        }

        private void Show(Tile tile, CommandTile now)
        {
            bool joined = Line.Contains(now.Id);
            StonePlate plate = joined ? StonePlate.Hot : !now.Usable ? StonePlate.Off : now.ChainName.Length > 0 ? StonePlate.Pale
                : _hovered == now.Id ? StonePlate.Hot : now.Lit ? StonePlate.Lit : StonePlate.Plain;
            if (plate != tile.Shown || now.Rank != tile.Rank)
            {
                tile.Shown = plate;
                tile.Rank = now.Rank;
                tile.Plate.Art = CommandArt.Plate(plate);
                tile.Fittings.Art = CommandArt.Rank(now.Rank, plate);
                UiNode.Of(tile.Fittings).Opacity = plate == StonePlate.Off ? .45f : 1f;
            }
            // What was chosen keeps the words it was chosen by; only its plate tells it is on the line.
            if (joined) return;
            tile.Of = now;
            bool paper = plate == StonePlate.Pale;
            string key = now.Name + "|" + now.Number + "|" + now.Icon + "|" + (now.Usable ? paper ? 2 : now.Lit ? 3 : 1 : 0);
            if (key == tile.Key) return;
            tile.Key = key;
            if (tile.Words) Ui.Remove(tile.Words);
            tile.Words = Ui.Div(tile.El, "words", 0f, 0f, tile.Box.W, tile.Box.H);
            Rgba ink = !now.Usable ? CommandArt.Dim : paper ? CommandArt.Paper : now.Lit ? CommandArt.Gold : CommandArt.Ink;
            TextStyle number = CommandArt.Number(20f, !now.Usable ? CommandArt.Dim : ToneOf(now.Icon, paper));
            float right = tile.Box.W - TilePad;
            if (now.Number.Length > 0)
            {
                float w = Ocb.TextWidth(now.Number, number);
                right -= w + 3f;
                Label.Make(tile.Words, now.Number, number, right + 3f, (tile.Box.H - number.LineHeight) / 2f, w + 2f, number.LineHeight);
            }
            right -= TileIcon;
            CommandArt.LayIcon(tile.Words, now.Icon, !now.Usable ? IconInk.Grey : paper ? IconInk.Paper : IconInk.Color, right, (tile.Box.H - TileIcon) / 2f, TileIcon);
            Fitted(tile.Words, now.Name, CommandArt.Display(24f, ink), TilePad, right - 4f - TilePad, tile.Box.H);
        }

        private static Rgba ToneOf(CommandIcon icon, bool paper)
        {
            switch (icon)
            {
                case CommandIcon.Attack: return paper ? CommandArt.PaperLoss : CommandArt.Loss;
                case CommandIcon.Guard: return paper ? CommandArt.PaperGuard : CommandArt.Guard;
                default: return paper ? CommandArt.PaperGain : CommandArt.Gain;
            }
        }

        /// <summary>A name on one line, smaller when it is longer than its place.</summary>
        private static TextMeshProUGUI Fitted(RectTransform parent, string text, TextStyle style, float x, float room, float h)
        {
            float w = Ocb.TextWidth(text, style);
            if (w > room) style = style.WithSize(style.Size * room / w, style.LineHeight);
            return Label.Make(parent, text, style, x, (h - style.LineHeight) / 2f, room + 4f, style.LineHeight);
        }

        private void ShowFound()
        {
            List<FoundChain> chains = _desk.Found(Rest).Take(CommandLayout.FoundMax).Reverse().ToList();
            string key = string.Join("|", chains.Select(c => c.Id + (c.Refusal.Length > 0 ? "-" : "+")));
            UiNode.Of(_foundRow).Opacity = _drawing ? FoundTracingAlpha : Armed ? FoundArmedAlpha : 1f;
            if (key == _foundKey)
            {
                for (int i = 0; i < chains.Count; i++) _found[i].Of = chains[i];
                return;
            }
            _foundKey = key;
            foreach (Chain c in _found) Ui.Remove(c.El);
            _found.Clear();
            IReadOnlyList<StageBox> boxes = CommandLayout.Found(chains.Count);
            for (int i = 0; i < chains.Count; i++)
            {
                StageBox b = boxes[i];
                bool off = chains[i].Refusal.Length > 0, slim = b.W < 135f;
                RectTransform el = Ui.Div(_foundRow, "found " + chains[i].Id, b.X, b.Y, b.W, b.H);
                var made = new Chain { Of = chains[i], Box = b, El = el, Plate = CommandArt.LayPlate(el, off ? StonePlate.Off : StonePlate.Pale, b.W, b.H) };
                TextStyle number = CommandArt.Number(18f, off ? CommandArt.Dim : CommandArt.PaperGain);
                string n = chains[i].Commands.Count.ToString();
                float right = b.W - 11f - Ocb.TextWidth(n, number);
                Label.Make(el, n, number, right, (b.H - number.LineHeight) / 2f, 20f, number.LineHeight);
                if (!slim)
                {
                    right -= FoundIcon + 3f;
                    CommandArt.LayIcon(el, CommandIcon.Stamina, off ? IconInk.Grey : IconInk.Paper, right, (b.H - FoundIcon) / 2f, FoundIcon);
                }
                Fitted(el, chains[i].Name, CommandArt.Display(21f, off ? CommandArt.Dim : CommandArt.Paper), 11f, right - 14f, b.H);
                _found.Add(made);
            }
        }

        private void Frame()
        {
            if (!_board) return;
            float now = _env.Real.Now;
            if (_drawing) _trace.Due(now);
            if (_shownRest != Rest && _trace == null && _queue.Count == 0) Refresh();
            _stroke.Frame();
            if (_say && now > _sayUntil) Gone(ref _say);
            if (_refusal && now > _refusalUntil) HideRefusal();
            if (_queue.Count == 0 || !_interactable || _blocked) return;
            string id = _queue[0];
            _queue.RemoveAt(0);
            CardFace face = DepictionText.Find(_faces, id);
            if (face == null)
            {
                StopRun();
                return;
            }
            int unit = face.Aim == CardAim.Single ? _desk.AimAt(id, _aim) : -1;
            _opts.OnRelease?.Invoke(id, DepictionText.RequiredZone(face.Aim), unit);
        }

        private static void Gone(ref RectTransform el)
        {
            if (el) Ui.Remove(el);
            el = null;
        }

        // ---- the line -------------------------------------------------------------------------------------------

        private TraceLine NewTrace()
        {
            var trace = new TraceLine(_tiles.Select(t => (t.Of.Id, t.Box)).ToList(), (line, id) => _tiles.First(t => t.Of.Id == id).Of.Refusal);
            trace.Joined += id =>
            {
                _told = _tiles.First(t => t.Of.Id == id).Of;
                Play("frameIn");
                LineChanged();
            };
            trace.Cut += id =>
            {
                Play("frameOut");
                _told = null;
                LineChanged();
                Say(id, "取り消した", true);
            };
            trace.Refused += (id, why) =>
            {
                Play("refusal");
                Say(id, why, false);
                Unwaited(HudUtil.Shake(_env.Clock, _tiles.First(t => t.Of.Id == id).El, 6f, 2f, 240f));
            };
            return trace;
        }

        private static void Unwaited(Promise beat) { }

        private void LineChanged()
        {
            IReadOnlyList<string> line = Line;
            _plan = line.Count > 0 ? _desk.Plan(line, Rest) : null;
            Refresh();
            Hold(_plan != null ? HeldOf(line, _plan) : null);
            if (_plan != null) _strip.Show(line.Select(NameOf).ToList(), _plan.Marks, _plan.Damage, -1);
            else _strip.Clear();
            Draw();
            Explain();
        }

        private string NameOf(string id) => _tiles.First(t => t.Of.Id == id).Of.Name;

        private void Draw()
        {
            List<Vec2> points = Line.Select(id => Middle(_tiles.First(t => t.Of.Id == id).Box)).Select(p => new Vec2(p.X, p.Y)).ToList();
            Vec2? tail = _drawing && _trace.Loose ? new Vec2(_trace.X, _trace.Y) : (Vec2?)null;
            _stroke.Set(points, _plan != null ? (IReadOnlyList<ChainMark>)_plan.Marks : Array.Empty<ChainMark>(), tail);
        }

        /// <summary>The traced techniques as one held card: what they cost, the HP they take, and the cell they end on.</summary>
        private CardFace HeldOf(IReadOnlyList<string> line, TracePlan plan)
        {
            DepictionFrame frame = _frame();
            CardFace last = DepictionText.Find(_faces, line[line.Count - 1]);
            var face = new CardFace { Id = last?.Id ?? "", Name = last?.Name ?? "", Aim = CardAim.Self, Cost = line.Count, Kind = last?.Kind ?? CardKind.Skill };
            if (frame != null)
            {
                for (int k = 0; k < frame.Enemies.Count; k++)
                    face.HpLossOn.Add(k < plan.EnemyHpAfter.Count ? Math.Max(0, frame.Enemies[k].Unit.Hp - plan.EnemyHpAfter[k]) : 0);
                face.ReachCells = frame.Floor != null && plan.PlayerCellAfter != frame.Floor.PlayerCell ? new List<int> { plan.PlayerCellAfter }
                    : new List<int>();
            }
            return face;
        }

        private void Hold(CardFace face)
        {
            CardFace was = _held;
            _held = face;
            if (face != null) _opts.OnHoldStart?.Invoke(face, -1);
            else if (was != null) _opts.OnHoldEnd?.Invoke(was);
        }

        private void Arm()
        {
            Play("grab");
            Gone(ref _fire);
            Gone(ref _quit);
            _fire = Button(CommandLayout.Fire, "発動", 38f, StonePlate.Pale, CommandArt.Paper);
            _quit = Button(CommandLayout.Quit, "やめる", 24f, StonePlate.Plain, CommandArt.Ink);
            Draw();
            ShowFound();
        }

        private RectTransform Button(StageBox b, string word, float size, StonePlate plate, Rgba ink)
        {
            RectTransform el = Ui.Div(_board, "command-button", b.X, b.Y, b.W, b.H);
            CommandArt.LayPlate(el, plate, b.W, b.H);
            TextStyle st = CommandArt.Display(size, ink);
            float w = Ocb.TextWidth(word, st);
            Label.Make(el, word, st, (b.W - w) / 2f, (b.H - st.LineHeight) / 2f, w + 2f, st.LineHeight);
            Unwaited(HudUtil.ScaleTo(_env.Clock, el, .8f, 1f, 160f));
            return el;
        }

        private void Fire()
        {
            _running = Line.ToList();
            _runningMarks = _plan != null ? (IReadOnlyList<ChainMark>)_plan.Marks : Array.Empty<ChainMark>();
            _ran = -1;
            _aim = Rest;
            _queue.Clear();
            _queue.AddRange(_running);
            EndTrace();
            _stroke.Release();
            if (_running.Count < 2) _strip.Clear();
            Hold(null);
            Refresh();
        }

        private void Drop(bool sound = true)
        {
            if (_trace == null) return;
            if (sound) Play("cancel");
            EndTrace();
            _stroke.Clear();
            _strip.Clear();
            Hold(null);
            Refresh();
        }

        private void EndTrace()
        {
            _trace = null;
            _drawing = false;
            _plan = null;
            _told = null;
            _env.Grabbing = false;
            Gone(ref _fire);
            Gone(ref _quit);
            Gone(ref _explain);
        }

        private void StopRun()
        {
            _queue.Clear();
            _running = new List<string>();
            _strip.Clear();
        }

        // ---- words ----------------------------------------------------------------------------------------------

        private void Say(string id, string text, bool ok)
        {
            Gone(ref _say);
            StageBox b = _tiles.First(t => t.Of.Id == id).Box;
            TextStyle st = CommandArt.Body(24f, ok ? CommandArt.Ink : Rgba.Hex(0xffd9d2), 700);
            float w = Ocb.TextWidth(text, st) + 28f, h = 42f, x = Mathf.Clamp(b.X + b.W / 2f - w / 2f, 12f, L.W - 12f - w);
            _say = BoxGraphic.Make(_env.Layer.Over, ok ? SayOkCss : SayCss, x, b.Y - h * .62f, w, h, "command-say").rectTransform;
            UiNode.Of(_say).PointerEvents = PointerEvents.None;
            Label.Make(_say, text, st, 14f, (h - st.LineHeight) / 2f, w, st.LineHeight);
            _sayUntil = _env.Real.Now + (ok ? 700f : 1100f);
        }

        /// <summary>The technique joined last, as it stood when it was joined, on the hero's left.</summary>
        private void Explain()
        {
            Gone(ref _explain);
            if (_told == null) return;
            FigureGeom hero = _env.Geom.Figure?.Invoke(UnitSide.Player, -1);
            float right = (hero != null ? hero.X : 620f) - 100f, w = Mathf.Clamp(right - 16f, 270f, 420f);
            _explain = CommandPanel.Of(_env.Layer.Held, _told, w, w);
            UiNode.Of(_explain).Place(Math.Max(16f, right - w), Math.Max(200f, L.FeetY - 30f - UiNode.Of(_explain).H));
        }

        private void HoverOver(StagePoint p, bool on)
        {
            bool reads = on && !_blocked && !_drawing && _queue.Count == 0;
            Tile tile = reads ? _tiles.FirstOrDefault(t => Within(t.Box, p) && !Line.Contains(t.Of.Id)) : null;
            Chain chain = reads && tile == null && _trace == null ? _found.FirstOrDefault(c => Within(c.Box, p)) : null;
            string id = tile?.Of.Id ?? chain?.Of.Id;
            if (id == _hovered) return;
            _hovered = id;
            Gone(ref _tip);
            Refresh();
            if (_trace == null && _interactable)
            {
                IReadOnlyList<string> line = tile != null && tile.Of.Usable ? new[] { tile.Of.Id } : chain != null && chain.Of.Refusal.Length == 0 ? chain.Of.Commands : null;
                Hold(line != null ? HeldOf(line, _desk.Plan(line, Rest)) : null);
            }
            if (id == null) return;
            Play("hover");
            _tip = tile != null ? CommandPanel.Of(_env.Layer.Over, tile.Of, 380f, 560f) : CommandPanel.Of(_env.Layer.Over, chain.Of, 380f, 560f);
            StageBox b = tile != null ? tile.Box : chain.Box;
            UiNode n = UiNode.Of(_tip);
            n.Place(Mathf.Clamp(b.X + b.W / 2f - n.W / 2f, 16f, L.W - 16f - n.W), Math.Max(92f, b.Y - 10f - n.H));
        }

        // ---- input ----------------------------------------------------------------------------------------------

        public void OnPointerDown(BattlePointer p)
        {
            var at = new StagePoint(p.X, p.Y);
            _pointer = at;
            if (p.Button != 0)
            {
                Drop();
                return;
            }
            if (p.Outside || p.Layer == BattleLayer.Over) return;
            Tile tile = _tiles.FirstOrDefault(t => Within(t.Box, at));
            if (_blocked || _onGrab != null)
            {
                if (tile != null) (_blocked ? _onTry : _onGrab)?.Invoke();
                return;
            }
            if (!_interactable || _queue.Count > 0) return;
            if (Armed)
            {
                if (Within(CommandLayout.Fire, at)) { Fire(); return; }
                if (Within(CommandLayout.Quit, at)) { Drop(); return; }
                if (tile == null) return;
                if (Line.Contains(tile.Of.Id))
                {
                    Gone(ref _fire);
                    Gone(ref _quit);
                    _trace.Resume(tile.Of.Id, p.X, p.Y);
                    Begin();
                    LineChanged();
                    return;
                }
                Drop(false);
            }
            if (tile != null)
            {
                _trace = NewTrace();
                Begin();
                _trace.Move(p.X, p.Y, _env.Real.Now);
                ShowFound();
                return;
            }
            int chain = _found.FindIndex(c => Within(c.Box, at));
            if (chain >= 0) TakeChain(chain);
        }

        private void Begin()
        {
            _drawing = true;
            _env.Grabbing = true;
            _hovered = null;
            Gone(ref _tip);
        }

        private bool TakeChain(int index)
        {
            FoundChain chain = _found[index].Of;
            if (chain.Refusal.Length > 0)
            {
                Play("refusal");
                ShowRefusal(chain.Refusal);
                return false;
            }
            Gone(ref _tip);
            _hovered = null;
            if (_trace != null) Drop(false);
            _trace = NewTrace();
            _trace.Take(chain.Commands);
            _told = null;
            LineChanged();
            if (WaitsForPress) Arm();
            else Fire();
            return true;
        }

        public void OnPointerMove(BattlePointer p)
        {
            _pointer = new StagePoint(p.X, p.Y);
            if (!_drawing)
            {
                HoverOver(_pointer, !p.Outside && p.Layer != BattleLayer.Over);
                return;
            }
            if (p.IsMouse && p.Buttons == 0)
            {
                Drop();
                return;
            }
            _trace.Move(p.X, p.Y, _env.Real.Now);
            Draw();
        }

        public void OnPointerUp(BattlePointer p)
        {
            if (!_drawing || p.Button != 0) return;
            _trace.Move(p.X, p.Y, _env.Real.Now);
            _trace.Release(_env.Real.Now);
            _drawing = false;
            _env.Grabbing = false;
            if (Line.Count == 0) Drop(false);
            else if (WaitsForPress) Arm();
            else Fire();
        }

        public void OnPointerCancel()
        {
            if (_drawing) Drop();
        }

        public void OnContext(BattlePointer p) { }

        public void OnLeave() => HoverOver(_pointer, false);

        public void OnBlur() => OnPointerCancel();

        /// <summary>1〜8: the found chain in that place.</summary>
        public bool Select(int index, SelectOpts o = null) =>
            index >= 0 && index < _found.Count && _interactable && !_blocked && !_drawing && _queue.Count == 0 && TakeChain(index);

        public bool Confirm()
        {
            if (!Armed || !_interactable || _blocked) return false;
            Fire();
            return true;
        }

        public bool Cancel()
        {
            if (_trace == null) return false;
            Drop();
            return true;
        }

        public int SelectedIndex() => -1;
        public bool CycleTarget(int dir) => false;
        public bool ToggleSelectedDetail() => false;
        public bool HasSelection() => Armed;
        public bool DetailOpen() => false;
        public bool IsHolding() => _drawing;
        public CardFace HeldFace() => _held;
        public CardFace HoveredFace() => null;
        public int FramedUnit() => -1;
        public IReadOnlyList<int> TaggedUnits() => Array.Empty<int>();

        public HandDebugState DebugState() => new HandDebugState
        {
            Interactable = _interactable, Blocked = _blocked, GrabLock = _onGrab != null, Held = _drawing, Sel = Armed, Hovered = _hovered,
            Modes = Line.ToList(), Ptr = _pointer,
        };

        // ---- the player's side ------------------------------------------------------------------------------------

        public void SetInteractable(bool on)
        {
            _interactable = on;
            if (!on)
            {
                Gone(ref _tip);
                _hovered = null;
                if (_trace != null) Drop(false);
                else Hold(null);
            }
            else
            {
                _resolving = false;
                if (_queue.Count == 0) StopRun();
                Refresh();
            }
            if (_board) UiNode.Of(_board).Opacity = on || _resolving || _queue.Count > 0 ? 1f : EnemyTurnAlpha;
        }

        public void RefreshPlayable(Func<string, bool> dimOf, string guide) { }

        public void SetStatusMarks(StatusMarks marks) { }

        public bool MoreToCome => _queue.Count > 0;

        public ReleaseResult Release(string cardId, DepictionEvent ev, StagePoint? to, ReleaseOpts o)
        {
            CardFace face = DepictionText.Find(_faces, cardId);
            _resolving = true;
            if (_board) UiNode.Of(_board).Opacity = 1f;
            Play(face == null || face.Kind == CardKind.Attack ? "releaseAttack" : face.Kind == CardKind.Guard ? "releaseDefense" : "releaseSkill");
            _ran++;
            if (_running.Count > 1 && _ran < _running.Count) _strip.Show(_running.Select(NameOf).ToList(), _runningMarks, 0, _ran);
            else _notice.Name(ev.Title, 0);
            return new ReleaseResult { Done = Promise.Resolved(), VanishedAt = () => default, Face = face };
        }

        public Promise ShowChain(DepictionEvent ev)
        {
            if (ev.ChainFound) return _notice.Found(ev);
            _notice.Name(ev.Title, ev.ChainTier);
            return Promise.Resolved();
        }

        public Promise ReturnToHand(string cardId, bool shake)
        {
            StopRun();
            return _env.Clock.Wait(120f);
        }

        public async Promise AutoDrag(string cardId, DropZone zone, int unit = -1)
        {
            await _env.Clock.Wait(120f);
            if (_board) _opts.OnRelease?.Invoke(cardId, zone, unit);
        }

        public void LetGo()
        {
            Drop(false);
            HoverOver(_pointer, false);
        }

        public void SetBlocked(bool on, bool hover, Action onTry)
        {
            _blocked = on;
            _onTry = onTry;
            if (on) LetGo();
        }

        public void SetGrabLock(Action onTry) => _onGrab = onTry;

        public void ShowRefusal(string text)
        {
            HideRefusal();
            if (string.IsNullOrEmpty(text)) return;
            TextStyle st = CommandArt.Body(24f, CommandArt.Refusal, 700);
            float w = Ocb.TextWidth(text, st) + 36f;
            _refusal = BoxGraphic.Make(_env.Layer.Over, SayCss, (L.W - w) / 2f, CommandLayout.BoardTop - 56f, w, 44f, "command-refusal").rectTransform;
            UiNode.Of(_refusal).PointerEvents = PointerEvents.None;
            Label.Make(_refusal, text, st, 18f, (44f - st.LineHeight) / 2f, w, st.LineHeight);
            _refusalUntil = _env.Real.Now + 2500f;
        }

        public void HideRefusal() => Gone(ref _refusal);

        public Promise FadeAll(float ms)
        {
            if (!_board) return Promise.Resolved();
            return _env.Clock.Run(Math.Max(1f, ms), Ease.Out, t => { if (_board) UiNode.Of(_board).Opacity = 1f - .65f * t; });
        }

        // No card flies in the command battle.
        public Promise FlyDrawn(int first, int rebuildAfter, FlyDrawnOpts o) => Promise.Resolved();
        public Promise DiscardAll(StagePoint to) => Promise.Resolved();
        public object GhostCard(CardFace face) => null;
        public void DropCard(string cardId) { }
        public Promise Settle(float ms) => Promise.Resolved();

        public void Destroy()
        {
            _offFrame?.Invoke();
            _stroke.Destroy();
            _strip.Clear();
            _notice.Destroy();
            Gone(ref _tip);
            Gone(ref _explain);
            Gone(ref _say);
            Gone(ref _refusal);
            if (_ground) Ui.Remove(_ground);
            if (_board) Ui.Remove(_board);
        }
    }
}
