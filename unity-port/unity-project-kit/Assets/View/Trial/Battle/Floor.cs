// The battle's floor of cells (FloorView, docs/BATTLE_SCENE.md §6b, battle-views §2.2): the tiles (FloorSpec, the layer's
// tile fill), the reach light, the enemies' aimed cells in red, with several enemies each one's face on them (brighter on the boundary), the move
// frames (in front of another enemy's red frame), the aim reveal / fade / retire, and the wall edge's flash. In
// layer.field (it slides with the arena). Port of scenes/battle/field/floor.js.
//
// The floor under the figures: a port of unity-project-kit/Assets/View/Depiction/FloorView.cs (battle-visual-v1 §4.2).
// The line of cells; the cells the omen aims at in solid red (brighter where they meet the boundary its action
// reads) with a red frame and an 8 px light; a violet dashed frame on the cell a moving omen takes the enemy to; and the
// cells a hovered or held card reaches in amber. Every cell comes from the script (DepictionFrame.Floor,
// CardFace.ReachCells); BattleCamera holds the arithmetic. Looks: OCB.FloorTile.
//
// Departs from the JS (2026-11-28 Koudai-san, #1079): the gap chip between the player and the enemy (its range icon, its
// number and its brackets) is not drawn; the range is read from the cells.
//
// Departs from the JS (2026-12-28 Koudai-san): the plain cells stand faint (LineRest) and come up to full only while a card
// is hovered, selected or held (ShowLine). The cells an omen aims at or moves to keep their full tile, so the red
// stands on the ground battle-visual-v1 §2.3 measures it on. The tiles are 20 px tall (L.FloorH), not the JS's 40 (2026-12-29).
//
// Departs from the JS (2026-12-31 Koudai-san): an aimed cell is solid red, not striped once per enemy, and with two or three
// enemies the face of each stands on every cell it aims at.
//
// In the command battle (Ocb.LeaningTile) a cell a living enemy stands on is not drawn (2027-01-01 Koudai-san).
using System;
using System.Collections.Generic;
using System.Globalization;
using Depiction;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    /// <summary>bind's o.reveal: { unit, ms } — an omen shown for enemy `unit` draws that enemy's new cells left to right, `ms` a cell.</summary>
    // js: scenes/battle/field/floor.js:216
    public sealed class FloorReveal
    {
        /// <summary>reveal.unit: the enemy the omen is for (−1: the frame's one enemy, JS undefined).</summary>
        public int Unit = -1;
        /// <summary>reveal.ms: per cell (null = AIM_DRAW_MS, 30; 0 = at once).</summary>
        public float? Ms;
    }

    /// <summary>floor.bind's o: { reveal, unread }, and the frame's enemies.</summary>
    // js: scenes/battle/field/floor.js:215
    public sealed class FloorBindOpts
    {
        /// <summary>
        /// The frame's enemies (#589's DepictionFrame.Enemies: each one's cells, its own N and the cells its shown omen aims
        /// at), which the JS writer kept on the floor (FloorFrame.Enemies). Null or empty: the floor's one enemy.
        /// </summary>
        public IReadOnlyList<EnemyFrame> Enemies;
        public FloorReveal Reveal;
        /// <summary>unread(unit) → the enemy is read to 開示度 0 (its cells are not drawn); −1 asks for the frame's one omen.</summary>
        public Func<int, bool> Unread;
    }

    /// <summary>createFloor(env, tile) → the floor's api (floor.js:206).</summary>
    // js: scenes/battle/field/floor.js:38
    public sealed class FieldFloor
    {
        // ---- floor.js constants -----------------------------------------------------------------------------

        /// <summary>TOP: FloorView: the floor's top (the feet less FeetBelowTop).</summary>
        // js: scenes/battle/field/floor.js:13
        private const float Top = L.FloorTop;
        /// <summary>
        /// UNFOCUSED_ALPHA: battle_ui_ux_v2 §2.2.2: while one enemy's omen badge is hovered, the other enemies' cells and marks stand at this.
        /// Departs from the JS's 0.2 (2026-11-03 Koudai-san, #909): battle-visual-v1 §4.2's 30%, the Depiction floor's own value.
        /// </summary>
        // js: scenes/battle/field/floor.js:21
        private const float UnfocusedAlpha = FloorStripes.FaintAlpha;
        /// <summary>REACH_IN_MS / REACH_OUT_MS: battle_ui_ux_v2 §5.2: the reach light comes up over 150 ms (out) and goes over 120 ms (linear).</summary>
        // js: scenes/battle/field/floor.js:23
        private const float ReachInMs = 150f;
        private const float ReachOutMs = 120f;
        /// <summary>The share of its own opacity a plain cell's fill and rule keep while no card is hovered or held (battle-visual-v1 §4.2).</summary>
        private const float LineRest = 0.2f;
        /// <summary>The enemies' faces on the cells stand over every figure (FieldView's Z).</summary>
        private const int MarksZ = 12;
        /// <summary>
        /// AIM_DRAW_MS / AIM_FADE_MS: battle_ui_ux_v2 §5.8 (review 16; Unity redraws the cells with each frame): as an omen is
        /// shown, its aimed cells are drawn left to right, AIM_DRAW_MS a cell; after the action has run, they fade over AIM_FADE_MS.
        /// </summary>
        // js: scenes/battle/field/floor.js:29
        private const float AimDrawMs = 30f;
        private const float AimFadeMs = 120f;
        /// <summary>WALL_EDGE: §5.7 順 7 壁: the lit end of the floor — 10 px wide, from 80 px over the floor to its bottom; it fades over `fade` after its 80 ms.</summary>
        // js: scenes/battle/field/floor.js:32
        private const float WallEdgeW = 10f;
        private const float WallEdgeUp = 80f;
        private const float WallEdgeFade = 160f;

        // ---- field.css (the floor's rules, verbatim) -----------------------------------------------------------

        /// <summary>field.css:18 .ocbg-battle .ocbg-battle-floor</summary>
        private const string FloorCss = "position: absolute; left: 0; top: 0;";
        /// <summary>field.css:21 .ocbg-battle .ocbg-battle-tile .ocb-tile-reach-line</summary>
        private const string ReachLineCss = "left: 4px; right: 4px;";
        /// <summary>field.css:24 .ocbg-battle .ocbg-battle-tile .ocb-tile-move.ocbg-battle-move-over</summary>
        private const string MoveOverCss = "inset: 4px; box-shadow: 0 0 0 2px var(--panel-solid), inset 0 0 0 2px var(--panel-solid);";
        /// <summary>field.css:111 .ocbg-battle .ocbg-battle-wall-edge</summary>
        private const string WallEdgeCss = "position: absolute; border-radius: 5px; background: linear-gradient(180deg, transparent, var(--ink) 55%, var(--ink)); box-shadow: 0 0 14px 4px color-mix(in srgb, var(--ink) 70%, transparent); pointer-events: none;";

        private static readonly List<int> NoCells = new List<int>();

        // ---- state ---------------------------------------------------------------------------------------

        private BattleCamera _camera;

        /// <summary>One tile: { el, key, lit, reachA, reachToken, threat, fade } (floor.js:101).</summary>
        private sealed class TileState
        {
            public OcbFloorTile El;
            public string Key = "";
            public bool Lit;
            public float ReachA;
            public int ReachToken;
            public float LineA = LineRest;
            public float LineTo = LineRest;
            public int LineToken;
            public Rgba Fill;
            public Rgba Rule;
            public bool Threat;
            /// <summary>A living enemy stands on it.</summary>
            public bool Held;
            public int Fade;
            /// <summary>The faces over the cell, in front of the feet that stand on it; null without one.</summary>
            public UiNode Marks;
            public readonly List<(int Unit, RectTransform El)> Icons = new List<(int, RectTransform)>();
        }

        /// <summary>One enemy's aim on a cell. Unit: -1, and no Face, while one enemy stands alone.</summary>
        private struct Threat
        {
            public int Unit;
            public OcbFace Face;
            public bool Boundary;
            public bool Faded;
        }

        /// <summary>
        /// One enemy on the floor (the JS writer's FloorEnemy): enemy `Unit` of the frame's EnemyFrame list (#589), its face,
        /// whether it is down, and its shown omen's cells.
        /// </summary>
        private sealed class EnemyCells
        {
            public int Unit;
            public OcbFace Face;
            public bool Down;
            public int Cell, Size;
            public List<int> AimCells = NoCells;
            public List<int> DenseCells = NoCells;
            public List<int> MoveCells = NoCells;
        }

        /// <summary>The frame's enemies as the floor reads them: enemy k is the k-th share.</summary>
        private static List<EnemyCells> CellsOf(IReadOnlyList<EnemyFrame> enemies)
        {
            var list = new List<EnemyCells>(enemies != null ? enemies.Count : 0);
            if (enemies == null) return list;
            OcbFace[] faces = EnemyFaces.Of(enemies);
            for (int k = 0; k < enemies.Count; k++)
            {
                EnemyFrame e = enemies[k];
                if (e == null) { list.Add(null); continue; }
                list.Add(new EnemyCells
                {
                    Unit = k,
                    Face = faces[k],
                    Down = e.Unit != null && e.Unit.Down,
                    Cell = e.Cell,
                    Size = e.Size,
                    AimCells = e.AimCells ?? NoCells,
                    DenseCells = e.DenseCells ?? NoCells,
                    MoveCells = e.MoveCells ?? NoCells,
                });
            }
            return list;
        }

        /// <summary>An enemy as bind reads it (an EnemyCells entry, or the one enemy of a frame with no enemy list: Unit −1).</summary>
        private sealed class Foe
        {
            public int Unit = -1;
            public OcbFace Face;
            public List<int> AimCells = NoCells;
            public List<int> DenseCells = NoCells;
            public List<int> MoveCells = NoCells;
        }

        private readonly BattleViewEnv _env;
        private readonly BattleClock _clock;
        private RectTransform _root;
        private UiNode _rootNode;
        /// <summary>tileFill: rgba(tile) or null for the DS default.</summary>
        private readonly string _tileFill;
        private readonly bool _leaning;

        private int _cells;
        private readonly List<TileState> _tiles = new List<TileState>();
        private List<int> _reach = new List<int>();
        private bool _lineOn;
        private FloorFrame _lastFloor;
        /// <summary>The enemies the last bind drew from (after the reveal kept the others' cells), beside _lastFloor.</summary>
        private List<EnemyCells> _lastEnemies = new List<EnemyCells>();
        /// <summary>focusUnit: the enemy whose aimed cells alone stay lit (its omen badge is hovered), or null.</summary>
        private int? _focusUnit;
        /// <summary>
        /// aimAlpha / aimRetired: the battle is over (review fix: on a loss with enemies standing, their aimed cells stayed red under
        /// the result card while their omen badges faded): the omens' floor half — the aimed, dense and move cells — retires with
        /// the badges. `aimAlpha` runs 1 → 0, then every cell is cleared and stays clear (`aimRetired`).
        /// </summary>
        private float _aimAlpha = 1f;
        private bool _aimRetired;
        private int _aimToken;
        /// <summary>
        /// retiredUnits / soloRetired: battle_ui_ux_v2 §5.15 順 5 (review fix: a fallen enemy's aimed cells stayed red through
        /// its whole fall, a second after its badge had gone): the enemies whose omen went with their fall (retireUnit). Their
        /// aimed, dense and move cells leave the floor as the fall starts (the 120 ms fade of §5.8), and stay off whatever a later
        /// frame says. `soloRetired`: the same for the one enemy of a frame that carries no enemy list.
        /// </summary>
        private readonly HashSet<int> _retiredUnits = new HashSet<int>();
        private bool _soloRetired;
        /// <summary>
        /// unreadOf: battle_ui_ux_v2 §7 / §5.8 提示 「斜線…（開示度 1 以上）」 (review 21): which enemies are read to 0 — their omen
        /// shows the kind alone, so their aimed, dense and move cells are not drawn. A function (unit → bool; the one enemy of a
        /// frame with no enemy list asks with −1), kept from the last bind that gave one.
        /// </summary>
        private Func<int, bool> _unreadOf = _ => false;
        private bool _destroyed;

        private FieldFloor(BattleViewEnv env, global::Backdrop.Rgba? tile, bool leaning)
        {
            _leaning = leaning;
            _env = env;
            _clock = env?.Clock;
            // js: scenes/battle/field/floor.js:42 (const tileFill = tile ? rgba(tile) : null; rgba is art.js's)
            _tileFill = tile.HasValue ? FieldArt.RgbaCss(tile.Value) : null;
            RectTransform layer = env != null ? env.Layer.Field : null;
            if (!layer) return;
            // js: scenes/battle/field/floor.js:40
            _root = Ocb.El(layer, "ocbg-battle-floor", FloorCss);
            _rootNode = UiNode.Of(_root);
        }

        /// <summary>createFloor(env, tile): the floor's root in layer.field; `tile` the layer's tile fill (null: the DS default); `leaning`: the command battle's cells (Ocb.LeaningTile).</summary>
        // js: scenes/battle/field/floor.js:38
        public static FieldFloor Create(BattleViewEnv env, global::Backdrop.Rgba? tile, bool leaning = false) => new FieldFloor(env, tile, leaning);

        // ---- api ---------------------------------------------------------------------------------------------

        /// <summary>cells: the line's cells (0 without a floor).</summary>
        // js: scenes/battle/field/floor.js:207
        public int Cells => _cells;

        /// <summary>shown: cells &gt; 0.</summary>
        // js: scenes/battle/field/floor.js:208
        public bool Shown => _cells > 0;

        /// <summary>Where the cells of the coming binds stand (BattleCamera). A camera of another line lays the tiles anew.</summary>
        public void SetCamera(BattleCamera camera)
        {
            if (camera.Same(_camera)) return;
            _camera = camera;
            if (_cells > 0) Build(0);
        }

        /// <summary>build(n): the tiles for a line of n cells (OCB.FloorTile each, in the layer's tile fill).</summary>
        // js: scenes/battle/field/floor.js:89
        private void Build(int n)
        {
            foreach (TileState t in _tiles)
            {
                t.El?.Remove();
                ClearMarks(t);
            }
            _tiles.Clear();
            _cells = n;
            float w = n > 0 ? _camera.TileWidth : 0f;
            for (int c = 1; c <= n; c++)
            {
                OcbFloorTile el = _leaning ? Ocb.LeaningTile(_root, w, L.FloorH) : Ocb.FloorTile(_root, w, L.FloorH);
                el.Root.name = "ocb-tile ocbg-battle-tile";
                el.Node.Place(_camera.TileLeft(c), Top);
                if (_tileFill != null && el.Box && !_leaning) el.Box.BackgroundColor = CssColor.Parse(_tileFill);
                // the tiles stand before anything else the root holds (the wall edges)
                el.Root.SetSiblingIndex(c - 1);
                // field.css:21 (ReachLineCss): the reach bar 4 px in from the tile's padding box on both sides
                if (el.Box && el.ReachLine != null)
                {
                    Insets bw = el.Box.Style.BorderWidths;
                    float pw = Math.Max(0f, w - bw.Horizontal);
                    el.ReachLine.Node.Place(bw.Left + 4f, bw.Top, Math.Max(0f, pw - 8f), el.ReachLine.H);
                }
                var t = new TileState { El = el };
                if (el.Box)
                {
                    t.Fill = el.Box.BackgroundColor;
                    t.Rule = el.Box.Style.Top.Color;
                }
                DrawReach(t);
                DrawLine(t);
                _tiles.Add(t);
            }
        }

        // js: scenes/battle/field/floor.js:107
        private static void DrawReach(TileState t)
        {
            if (t.El == null || !t.El.Alive) return;
            float a = t.ReachA > 0.001f ? Round3(t.ReachA) : 0f;
            t.El.ReachOpacity = a;
        }

        private static void DrawLine(TileState t)
        {
            if (t.El == null || !t.El.Alive || !t.El.Box || t.El.Leaning) return;
            t.El.Box.BackgroundColor = t.Fill.MulAlpha(t.LineA);
            t.El.Box.SetBorderColor(t.Rule.MulAlpha(t.LineA));
        }

        /// <summary>Each cell toward full (a card is hovered or held, or an omen marks the cell) or LineRest, at the reach light's pace.</summary>
        private void ApplyLine()
        {
            foreach (TileState tile in _tiles)
            {
                TileState t = tile;
                float to = _lineOn || t.Key.Length > 0 ? 1f : LineRest;
                if (to == t.LineTo) continue;
                t.LineTo = to;
                int mine = ++t.LineToken;
                float from = t.LineA;
                bool up = to > from;
                _clock.Run(up ? ReachInMs : ReachOutMs, up ? Ease.Out : Ease.Linear, k =>
                {
                    if (mine != t.LineToken) return;
                    t.LineA = from + (to - from) * k;
                    DrawLine(t);
                }).Forget();
            }
        }

        /// <summary>
        /// applyReach(): §4.2 届くマスの光, battle_ui_ux_v2 §5.2 (review 16; Unity switches it at once): a cell's light comes up over
        /// REACH_IN_MS (out) with the target frame and goes over REACH_OUT_MS (linear) when the card is let go or put back.
        /// </summary>
        // js: scenes/battle/field/floor.js:116
        private void ApplyReach()
        {
            for (int i = 0; i < _tiles.Count; i++)
            {
                TileState t = _tiles[i];
                bool lit = _reach.IndexOf(i + 1) >= 0;
                if (lit == t.Lit) continue;
                t.Lit = lit;
                int mine = ++t.ReachToken;
                float from = t.ReachA;
                float to = lit ? 1f : 0f;
                _clock.Run(lit ? ReachInMs : ReachOutMs, lit ? Ease.Out : Ease.Linear, k =>
                {
                    if (mine != t.ReachToken) return;
                    t.ReachA = from + (to - from) * k;
                    DrawReach(t);
                }).Forget();
            }
        }

        /// <summary>root.style.display = on ? '' : 'none'.</summary>
        private void SetRootDisplay(bool on)
        {
            if (_rootNode) _rootNode.Visible = on;
        }

        /// <summary>
        /// bind(floor, o) = FloorView.Bind: the cells, the aimed ones (dense where they meet the boundary) and the move frame.
        /// o.Reveal: the newly aimed cells drawn left to right; cells that stop being aimed fade over 120 ms.
        /// </summary>
        // js: scenes/battle/field/floor.js:215
        public void Bind(FloorFrame floor, FloorBindOpts o = null)
        {
            BindCells(floor, CellsOf(o != null ? o.Enemies : null), o);
        }

        /// <summary>Bind with the enemies already read (a rebind of the last floor passes the last enemies as they were drawn).</summary>
        private void BindCells(FloorFrame floor, List<EnemyCells> enemies, FloorBindOpts o)
        {
            if (_destroyed || !_root) return;
            FloorReveal reveal = o != null ? o.Reveal : null;
            if (o != null && o.Unread != null) _unreadOf = o.Unread;
            // §5.8 提示 (review 21: with two or three enemies the first omen drew every enemy's new cells, the back enemy's 240 ms
            // before its own badge dropped): an omen shown for enemy `reveal.unit` draws that enemy's new cells only; the others
            // keep the cells they showed until their own omen comes in (or the event's frame lands).
            if (reveal != null && reveal.Unit >= 0 && floor != null && enemies.Count > 1 && _lastFloor != null)
            {
                List<EnemyCells> was = _lastEnemies;
                var kept = new List<EnemyCells>(enemies.Count);
                foreach (EnemyCells e in enemies)
                {
                    if (e == null || e.Unit == reveal.Unit) { kept.Add(e); continue; }
                    EnemyCells p = was.Find(x => x != null && x.Unit == e.Unit);
                    kept.Add(p != null ? CopyEnemy(e, p.AimCells, p.DenseCells, p.MoveCells) : e);
                }
                enemies = kept;
            }
            _lastFloor = floor;
            _lastEnemies = enemies;
            int n = floor != null && floor.Cells > 0 ? floor.Cells : 0;
            SetRootDisplay(n > 0);
            if (n != _cells) Build(n);
            if (n == 0) return;
            var drawn = new List<(TileState T, int Mine)>();
            // battle-visual-v1 §4.2 (several enemies, #589's DepictionFrame.Enemies): each standing enemy's aimed cells with
            // its face on them, side by side where two overlap; one enemy's cells need none.
            // Review 19: a one-enemy frame carries its one share too, so the fallen one's cells went with `soloRetired`
            // nowhere and stayed red through its whole fall.
            bool several = enemies.Count > 1;
            List<Foe> foes = FoesOf(floor, enemies, several);
            if (_leaning) ShowCells(floor, enemies);
            for (int i = 0; i < _tiles.Count; i++)
            {
                TileState t = _tiles[i];
                int c = i + 1;
                var threats = new List<Threat>();
                bool moveTo = false;
                bool moveFaded = true;
                bool focusing = _focusUnit.HasValue && foes.Count > 1;
                foreach (Foe e in foes)
                {
                    bool faded = focusing && e.Unit != _focusUnit.Value;
                    if ((e.AimCells ?? NoCells).IndexOf(c) >= 0)
                    {
                        threats.Add(new Threat
                        {
                            Unit = several ? e.Unit : -1,
                            Face = several ? e.Face : null,
                            Boundary = (e.DenseCells ?? NoCells).IndexOf(c) >= 0,
                            Faded = faded,
                        });
                    }
                    if ((e.MoveCells ?? NoCells).IndexOf(c) >= 0) { moveTo = true; if (!faded) moveFaded = false; }
                }
                string key = KeyOf(threats, moveTo, moveFaded && focusing);
                if (key == t.Key) continue;
                bool had = t.Threat;
                t.Key = key;
                t.Threat = threats.Count > 0;
                RectTransform box = t.El.ThreatBox;
                int mine = ++t.Fade;
                if (box) t.El.ClearThreatClip();
                // §5.8 実行の後: red that goes with nothing in its place fades out (120, linear), then the cell is cleared.
                if (had && threats.Count == 0 && !moveTo && !_aimRetired && box && box.childCount > 0)
                {
                    float from = _aimAlpha;
                    TileState tt = t;
                    _clock.Run(AimFadeMs, Ease.Linear, k => { if (tt.Fade == mine) SetBoxOpacity(tt, Round3(from * (1f - k))); })
                        .Then(() =>
                        {
                            if (tt.Fade != mine || !tt.El.Alive) return;
                            tt.El.SetThreat(false, false, false);
                            ClearMarks(tt);
                            SetBoxOpacity(tt, 1f);
                        }).Forget();
                    continue;
                }
                bool allFaded = threats.TrueForAll(x => x.Faded);
                t.El.SetThreat(threats.Count > 0, threats.Exists(x => x.Boundary && (allFaded || !x.Faded)), moveTo);
                DrawMarks(t, c, enemies.Count, threats);
                // battle-visual-v1 §4.2 / §5.8 (review fix, two or three enemies): one enemy's move destination on a cell another
                // enemy aims at. The DS tile draws the violet dashed frame first and the red threat frame over it at the same rect,
                // so the destination vanished; it stands in front instead, 4 px inside the red frame, on a dark keyline.
                if (moveTo && threats.Count > 0 && box)
                {
                    OcbElement mv = t.El.MoveFrame;
                    if (mv != null && mv.Alive)
                    {
                        if (mv.Box) mv.Box.SetCss(Ocb.TileMoveCss + " " + MoveOverCss);
                        UiNode host = UiNode.Of(box);
                        mv.Node.Place(4f, 4f, Math.Max(0f, host.W - 8f), Math.Max(0f, host.H - 8f));   // inset: 4px
                        mv.Root.name = "ocb-tile-move ocbg-battle-move-over";
                        mv.Root.SetAsLastSibling();   // box.appendChild(mv)
                    }
                }
                if (reveal != null && !had && threats.Count > 0 && box) drawn.Add((t, mine));
                // §2.2.2: the hovered badge's enemy keeps its cells and marks; the others' fade.
                if (box) SetBoxOpacity(t, _aimAlpha < 1f ? Round3(_aimAlpha) : 1f);
                OcbElement threatEl = box ? t.El.ThreatFrame : null;
                OcbElement moveEl = box ? t.El.MoveFrame : null;
                if (moveEl != null && moveEl.Alive) moveEl.Node.Opacity = moveFaded && focusing ? UnfocusedAlpha : 1f;
                if (threatEl != null && threatEl.Alive) threatEl.Node.Opacity = allFaded ? UnfocusedAlpha : 1f;
            }
            // §5.8 提示: the new cells are drawn left to right, one cell after another (clip from the left edge).
            float per = reveal != null && reveal.Ms.HasValue ? reveal.Ms.Value : AimDrawMs;
            for (int k = 0; k < drawn.Count; k++)
            {
                if (!(per > 0f)) continue;
                TileState t = drawn[k].T;
                int mine = drawn[k].Mine;
                t.El.SetThreatClip(1f);   // inset(0 100% 0 0)
                if (t.Marks) t.Marks.Opacity = 0f;
                _clock.Wait(per * k).Then(() => _clock.Run(per, Ease.Linear, q =>
                {
                    if (t.Fade != mine || !t.El.Alive) return;
                    if (t.Marks) t.Marks.Opacity = Round3(q);
                    if (q >= 1f) t.El.ClearThreatClip();
                    else t.El.SetThreatClip(Round3(1f - q));   // inset(0 ((1 − q) × 100).toFixed(1)% 0 0)
                })).Forget();
            }
            ApplyReach();
            ApplyLine();
        }

        // command_battle_v1 §5.2.3: a cell a living enemy stands on is not drawn, and the ones before the nearest stand out.
        private void ShowCells(FloorFrame floor, List<EnemyCells> enemies)
        {
            var standing = new List<(int Cell, int Size)>();
            foreach (EnemyCells e in enemies)
                if (e != null && !e.Down && e.Cell > 0 && !_retiredUnits.Contains(e.Unit) && !(_soloRetired && enemies.Count == 1)) standing.Add((e.Cell, e.Size));
            if (enemies.Count == 0 && floor.EnemyCell > 0 && !_soloRetired) standing.Add((floor.EnemyCell, floor.EnemySize));
            int nearest = int.MaxValue;
            foreach ((int cell, int _) in standing) nearest = Math.Min(nearest, cell);
            for (int i = 0; i < _tiles.Count; i++)
            {
                TileState t = _tiles[i];
                int c = i + 1;
                t.Held = standing.Exists(s => c >= s.Cell && c < s.Cell + Math.Max(1, s.Size));
                t.El.Node.Visible = !t.Held;
                if (t.Marks) t.Marks.Visible = !t.Held;
                t.El.SetOpen(c < nearest);
            }
        }

        /// <summary>
        /// The standing enemies bind draws (floor.js:244-246): none once the aim is retired; each enemy of the frame's list that is
        /// not down nor retired (nor the retired one enemy of a one-enemy list); else the frame's one enemy at 45°, unless it is
        /// retired. An unread enemy (unreadFoe) keeps no aimed, dense or move cells.
        /// </summary>
        // js: scenes/battle/field/floor.js:242
        private List<Foe> FoesOf(FloorFrame floor, List<EnemyCells> enemies, bool several)
        {
            var foes = new List<Foe>();
            if (_aimRetired)
            {
                // aimRetired: []
            }
            else if (enemies.Count > 0)
            {
                foreach (EnemyCells e in enemies)
                {
                    if (e == null || e.Down || _retiredUnits.Contains(e.Unit) || (_soloRetired && enemies.Count == 1)) continue;
                    foes.Add(new Foe
                    {
                        Unit = e.Unit,
                        Face = e.Face,
                        AimCells = e.AimCells ?? NoCells,
                        DenseCells = e.DenseCells ?? NoCells,
                        MoveCells = e.MoveCells ?? NoCells,
                    });
                }
            }
            else if (!_soloRetired)
            {
                foes.Add(new Foe
                {
                    Unit = -1,
                    AimCells = floor.AimCells ?? NoCells,
                    DenseCells = floor.DenseCells ?? NoCells,
                    MoveCells = floor.MoveCells ?? NoCells,
                });
            }
            // unreadFoe: e && unreadOf(several ? e.Unit : undefined) → no aimed, dense or move cells
            foreach (Foe f in foes)
            {
                if (!_unreadOf(several ? f.Unit : -1)) continue;
                f.AimCells = NoCells;
                f.DenseCells = NoCells;
                f.MoveCells = NoCells;
            }
            return foes;
        }

        /// <summary>t.key: the threats' enemies (+d dense, +f faded) joined by ',', then m (+f) for a move destination.</summary>
        // js: scenes/battle/field/floor.js:260
        private static string KeyOf(List<Threat> threats, bool moveTo, bool moveFadedFocusing)
        {
            var parts = new string[threats.Count];
            for (int k = 0; k < threats.Count; k++)
            {
                Threat x = threats[k];
                parts[k] = x.Unit.ToString(CultureInfo.InvariantCulture) + (x.Boundary ? "d" : "") + (x.Faded ? "f" : "");
            }
            return string.Join(",", parts) + (moveTo ? "m" + (moveFadedFocusing ? "f" : "") : "");
        }

        /// <summary>
        /// Who aims at cell `c`: the face of each (battle-visual-v1 §4.2). They stand in front of the figures, whose feet would
        /// hide them.
        /// </summary>
        private void DrawMarks(TileState t, int c, int enemies, List<Threat> threats)
        {
            ClearMarks(t);
            if (!threats.Exists(x => x.Face != null)) return;
            float w = _camera.TileWidth, size = AimIcons.Size(enemies, w);
            RectTransform row = Ui.Div(_root.parent as RectTransform, "ocbg-battle-aim-marks", 0f, 0f, w, size);
            t.Marks = UiNode.Of(row);
            t.Marks.Place(_camera.TileLeft(c), AimIcons.Top(size));
            t.Marks.Z = MarksZ;
            t.Marks.Visible = !t.Held;
            for (int k = 0; k < threats.Count; k++)
            {
                RectTransform el = Ocb.Face(row, threats[k].Face, size, AimIcons.Rim, AimIcons.Edge);
                Ui.Place(el, AimIcons.Left(k, threats.Count, size, w), 0f);
                UiNode.Of(el).Opacity = threats[k].Faded ? UnfocusedAlpha : 1f;
                t.Icons.Add((threats[k].Unit, el));
            }
        }

        /// <summary>The enemy whose face on a cell is under the stage point, with that face's box; null for none.</summary>
        public (int Unit, StageBox Box)? AimIconAt(float x, float y)
        {
            foreach (TileState t in _tiles)
            {
                if (!t.Marks || t.Marks.Opacity <= 0f) continue;
                foreach ((int unit, RectTransform el) in t.Icons)
                {
                    if (!Hit.Contains(el, new Vector2(x, y), AimIcons.Rim)) continue;
                    RectF b = Hit.StageRect(el);
                    return (unit, new StageBox(b.X, b.Y, b.W, b.H));
                }
            }
            return null;
        }

        private static void ClearMarks(TileState t)
        {
            if (t.Marks) Ui.Remove(t.Marks.Rect);
            t.Marks = null;
            t.Icons.Clear();
        }

        /// <summary>box.style.opacity on a tile's threat host, and its marks with it.</summary>
        private static void SetBoxOpacity(TileState t, float a)
        {
            if (t.Marks) t.Marks.Opacity = a;
            if (t.El == null || !t.El.Alive || !t.El.ThreatBox) return;
            UiNode.Of(t.El.ThreatBox).Opacity = a;
        }

        /// <summary>
        /// focusAim(unit) (§2.2.2, two or more enemies): only enemy `unit`'s aimed cells stay lit; −1 lights them all.
        /// </summary>
        // js: scenes/battle/field/floor.js:314
        public void FocusAim(int unit)
        {
            int? u = unit >= 0 ? unit : (int?)null;
            if (u == _focusUnit) return;
            _focusUnit = u;
            if (_lastFloor == null || _cells == 0) return;
            BindCells(_lastFloor, _lastEnemies, null);
        }

        /// <summary>showReach(cells): the amber reach light on these cells (150 ms in, out).</summary>
        // js: scenes/battle/field/floor.js:325
        public void ShowReach(IReadOnlyList<int> cells)
        {
            _reach = cells != null ? new List<int>(cells) : new List<int>();
            ApplyReach();
        }

        /// <summary>hideReach(): the reach light goes (120 ms, linear).</summary>
        // js: scenes/battle/field/floor.js:329
        public void HideReach()
        {
            _reach = new List<int>();
            ApplyReach();
        }

        /// <summary>Every cell at full while a card is hovered, selected or held; back to LineRest after.</summary>
        public void ShowLine(bool on)
        {
            _lineOn = on;
            ApplyLine();
        }

        /// <summary>retireAim(ms): the battle is over — the aimed / dense / move cells fade (in) and stay clear.</summary>
        // js: scenes/battle/field/floor.js:378
        public Promise RetireAim(float ms)
        {
            if (_aimRetired) return Promise.Resolved();
            int mine = ++_aimToken;
            Action clear = () =>
            {
                if (mine != _aimToken) return;
                _aimRetired = true;
                _aimAlpha = 1f;
                foreach (TileState t in _tiles)
                {
                    t.Key = "";
                    t.Threat = false;
                    t.Fade++;
                    ClearMarks(t);
                    if (t.El == null || !t.El.Alive) continue;
                    t.El.SetThreat(false, false, false);
                    if (t.El.ThreatBox)
                    {
                        SetBoxOpacity(t, 1f);
                        t.El.ClearThreatClip();
                    }
                }
                ApplyLine();
            };
            if (!(ms > 0f) || _clock == null) { clear(); return Promise.Resolved(); }
            return _clock.Run(ms, Ease.In, t =>
            {
                if (mine != _aimToken) return;
                _aimAlpha = 1f - t;
                foreach (TileState tl in _tiles) SetBoxOpacity(tl, Round3(_aimAlpha));
            }).Then(clear);
        }

        /// <summary>
        /// retireUnit(unit, solo) (§5.15 順 5): enemy `unit` falls — its cells go now (`solo`: the battle's one enemy, whose frame
        /// may or may not carry its enemy list), with its omen badge (§5.8's 120 ms fade for cells it alone marked), instead of
        /// with the next frame a second later.
        /// </summary>
        // js: scenes/battle/field/floor.js:399
        public void RetireUnit(int unit, bool solo)
        {
            bool known = unit >= 0;
            int before = _retiredUnits.Count + (_soloRetired ? 1 : 0);
            if (known) _retiredUnits.Add(unit);
            if (solo || !known) _soloRetired = true;
            if (_retiredUnits.Count + (_soloRetired ? 1 : 0) == before) return;
            if (_lastFloor == null || _cells == 0) return;
            BindCells(_lastFloor, _lastEnemies, null);
        }

        /// <summary>
        /// edgeFlash(dir, ms) (§5.7 順 7, review 19): a pushed figure hit the end of the line toward `dir` (−1 left, +1 right) —
        /// that end of the floor lights for `ms` (out), then fades over 160 (in). Drawn in the floor (it slides with the arena).
        /// </summary>
        // js: scenes/battle/field/floor.js:422
        public Promise EdgeFlash(int dir, float ms)
        {
            if (_cells == 0 || !_root || _clock == null) return Promise.Resolved();
            float x = dir < 0 ? _camera.Left : _camera.Right;
            BoxGraphic el = BoxGraphic.Make(_root, WallEdgeCss, Round1(x - WallEdgeW / 2f), Top - WallEdgeUp, WallEdgeW,
                WallEdgeUp + L.FloorH, "ocbg-battle-wall-edge");
            return _clock.Run(Math.Max(1f, ms), Ease.Out, t => { if (el) el.Opacity = Round3(1f - 0.3f * t); })
                .Then(() => _clock.Run(WallEdgeFade, Ease.In, t => { if (el) el.Opacity = Round3(0.7f * (1f - t)); }))
                .Then(() => { if (el) Ui.Remove(el); });
        }

        /// <summary>feetX(cell, size) = FloorView.FeetOf's x: the middle of the cells a figure takes; null without a floor.</summary>
        // js: scenes/battle/field/floor.js:437
        public float? FeetX(int cell, int size) => _cells > 0 ? _camera.FeetX(cell, size) : (float?)null;

        /// <summary>cellBox(cell): tile `cell`'s box (before the arena's slide), or null.</summary>
        // js: scenes/battle/field/floor.js:441
        public StageBox? CellBox(int cell)
        {
            if (_cells <= 0 || cell < 1 || cell > _cells) return null;
            return new StageBox(_camera.TileLeft(cell), Top, _camera.TileWidth, L.FloorH);
        }

        /// <summary>destroy(): root.remove().</summary>
        // js: scenes/battle/field/floor.js:446
        public void Destroy()
        {
            _destroyed = true;
            foreach (TileState t in _tiles) ClearMarks(t);
            if (_root) Ui.Remove(_root);
            _root = null;
        }

        // ---- helpers ---------------------------------------------------------------------------------------

        /// <summary>The value a style write of toFixed(1) reads back as.</summary>
        private static float Round1(float v) => (float)Math.Round(v, 1, MidpointRounding.AwayFromZero);

        /// <summary>The value a style write of toFixed(3) reads back as.</summary>
        private static float Round3(float v) => (float)Math.Round(v, 3, MidpointRounding.AwayFromZero);

        /// <summary>Object.assign(Object.create(proto), e, { AimCells, DenseCells, MoveCells }): an enemy with another omen's cells.</summary>
        private static EnemyCells CopyEnemy(EnemyCells e, List<int> aim, List<int> dense, List<int> move) => new EnemyCells
        {
            Unit = e.Unit,
            Face = e.Face,
            Down = e.Down,
            Cell = e.Cell,
            Size = e.Size,
            AimCells = aim,
            DenseCells = dense,
            MoveCells = move,
        };
    }
}
