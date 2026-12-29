// The field's effects (DepictionFx, docs/BATTLE_SCENE.md §6b, battle-views §2.4): the blows (their shapes are StrikeCut's, not
// the JS's), the grammar marks (盾 ring, 型 crest + light, 気 sigil), the trait accent, the burst, the floating
// numbers and words (dressed as the DS FloatNum, placed under the badges and the floats on screen, on runPaced), the
// shield block (whole or breaking) and the ghosts (a card to its pile, the discard sheet onto the draw pile). Layers fx and
// float. Port of scenes/battle/field/fx.js.
//
// js: scenes/battle/field/fx.js:1 — Transient effects of the battle: a port of DepictionFx.cs (and DepictionPlayer's
// FlyGhostTo / SlideDiscardOntoDraw) on the scene's clock. Strength comes in as the 1..4 tier the script decided; the shape
// as the system the script wrote. Every length is the nominal ms (EffectCatalog at ×1.25), run by env.clock, so the battle
// speed, 演出短縮 and fast-forward stretch it. Looks: the shapes are Unity's (ProceduralArt sprites as CSS); the floating
// numbers wear the design system's FloatNum (battle-visual-v1 §5.5: a black 80% tag, an icon with every number, HP in the
// HP ink, Guard in the Guard colour) at the size DepictionFx.NumberFont gives the tier.
//
// How the DOM becomes uGUI here:
// - piece(): a div with a UiNode (its box in stage px, its CSS transform, its opacity); its CSS background, the SVGs inside
//   it and its filter are kit graphics laid over its box as children, so the node's transform and opacity carry them.
// - svg(): the SVG elements (ringSvg, the shield) are PathGraphic layers with the same paths, strokes and gradients.
// - filter: drop-shadow() (no general form in the kit): the kit's stroke / fill shadow of each painted layer, weighted by that
//   layer's share of the content's alpha.
// - The float tags are the DS FloatNum rules (Ocb.Float*Css) cascaded with field.css's float rules in specificity order.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Depiction;
using TMPro;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    /// <summary>blowRoom's answer: how far a blow's shape may reach left and right of the chest (∞ = no limit).</summary>
    // js: scenes/battle/field.js:440
    public readonly struct BlowRoom
    {
        public readonly float Left;
        public readonly float Right;

        public BlowRoom(float left, float right)
        {
            Left = left;
            Right = right;
        }

        public static BlowRoom None => new BlowRoom(float.PositiveInfinity, float.PositiveInfinity);
    }

    /// <summary>fx.strike's o: { colorName, tier, towardLeft, system, ms, room, half }.</summary>
    // js: scenes/battle/field/fx.js:327
    public sealed class FxStrikeArgs
    {
        /// <summary>colorName: the token of the light's colour ('amber' for the player's blow, 'violet' for an enemy's; the wall's is 'ink').</summary>
        public string ColorName = "ink";
        /// <summary>tier: Cue.Intensity (clamped 1..4, default 2).</summary>
        public int Tier = 2;
        /// <summary>towardLeft: the blow travels right to left (the enemy's).</summary>
        public bool TowardLeft;
        public StrikeSystem System;
        public float Ms;
        /// <summary>It lands at once and only its light plays (a figure pushed into a wall).</summary>
        public bool Landed;
        /// <summary>room: field.js blowRoom (null: no limit).</summary>
        public BlowRoom? Room;
        /// <summary>half: the struck body's half width (0 = 50).</summary>
        public float Half;
    }

    /// <summary>fx.mark's p: { chest, head, feet, facing, fx, tier, ms, crestLight, warm, trackX }.</summary>
    // js: scenes/battle/field/fx.js:351
    public sealed class FxMarkArgs
    {
        public StagePoint Chest;
        public StagePoint Head;
        public StagePoint Feet;
        /// <summary>facing: +1 faces right (the player), −1 left.</summary>
        public int Facing = 1;
        public FxSystem? Fx;
        public int Tier = 2;
        public float Ms;
        public bool CrestLight = true;
        /// <summary>warm: the unit is the player's (amber / wick; violet / phosphor on the enemy).</summary>
        public bool Warm;
        /// <summary>trackX(): the figure's x now (the ring and the crest ride with it); null = they stay.</summary>
        public Func<float?> TrackX;
    }

    /// <summary>createFx(env) → { strike, mark, traitAccent, burst, floatText, shieldBlock, ghost, clear } (fx.js:801).</summary>
    // js: scenes/battle/field/fx.js:92
    public sealed class FieldFx
    {
        // ---- constants (fx.js:15-60) ------------------------------------------------------------------

        /// <summary>DepictionFx: the blow's length and thickness by tier 1..4.</summary>
        // js: scenes/battle/field/fx.js:16
        private static readonly float[] SlashLength = { 300f, 380f, 460f, 560f };
        // js: scenes/battle/field/fx.js:17
        private static readonly float[] SlashThickness = { 8f, 12f, 16f, 22f };
        /// <summary>Review 19: a blow's shape runs this far past the struck body's far edge, and reaches at least BLOW_MIN either side.</summary>
        // js: scenes/battle/field/fx.js:19
        private const float BlowPast = 48f;
        // js: scenes/battle/field/fx.js:20
        private const float BlowMin = 40f;
        /// <summary>DepictionFx.MarkScale (§5.3 大きさ): 0.6 / 1.0 / 1.3 / 1.7 by tier.</summary>
        // js: scenes/battle/field/fx.js:22
        private static readonly float[] MarkScale = { 0.6f, 1f, 1.3f, 1.7f };
        /// <summary>
        /// battle_ui_ux_v2 §5.0 / the DS Notices (浮かぶ数字; review 19): a floating number rises from the chest to the head in
        /// 600 ms (ease-out). The rise is the caller's (the figure's chest-to-head span); DEFAULT_RISE is the 226 px figure's
        /// (0.19 × 226).
        /// </summary>
        // js: scenes/battle/field/fx.js:29
        private const float FloatMs = 600f;
        // js: scenes/battle/field/fx.js:30
        private const float DefaultRise = 43f;
        /// <summary>DepictionFx.FloatRoutine: a float starts at 1.35 × its size and settles to 1 in its first 18 %.</summary>
        // js: scenes/battle/field/fx.js:32
        private const float PopScale = 1.35f;
        /// <summary>DepictionFx.BurstRoutine.</summary>
        // js: scenes/battle/field/fx.js:34
        private const float BurstMs = 320f;
        /// <summary>
        /// Scene addition (review fix): a float never crosses the path of a float still on screen. It stands this far under the
        /// lowest one in its way (and its widths count this much wider), so the floats of one action read top to bottom in the
        /// order they came.
        /// </summary>
        // js: scenes/battle/field/fx.js:42
        private const float FloatStackGap = 6f;
        // js: scenes/battle/field/fx.js:43
        private const float FloatStackMarginX = 4f;
        /// <summary>A float this faded (or more) no longer holds its place: what comes next may stand on it.</summary>
        // js: scenes/battle/field/fx.js:45
        private const float FloatStackMinAlpha = 0.15f;
        /// <summary>A float set beside the others (its column would reach under o.lowest) keeps this far from the stage's edges.</summary>
        // js: scenes/battle/field/fx.js:47
        private const float FloatStageW = 1920f;
        // js: scenes/battle/field/fx.js:48
        private const float FloatStageEdge = 16f;

        /// <summary>
        /// The blocked blow's shield (review 17): 100×114, about two thirds of Unity's 150×170, its face see-through; a broken
        /// one's crack (in the 64×72 box of SHIELD_PATH) and how its halves part.
        /// </summary>
        // js: scenes/battle/field/fx.js:54
        private const float ShieldW = 100f;
        private const float ShieldH = 114f;
        // js: scenes/battle/field/fx.js:55
        private const string ShieldCrack = "M33 3 L29 17 L36 29 L30 43 L35 56 L32 69";
        // js: scenes/battle/field/fx.js:56
        private const float ShieldPartDx = 52f, ShieldPartDy = 46f, ShieldPartDeg = 34f, ShieldCarry = 22f;
        private const float ShieldCrackMs = 40f, ShieldPartMs = 320f;

        /// <summary>The played card's ghost (o.card): the card is 216 wide (battle-visual-v1 §6), shrunk to the ghost; it starts at 90 %.</summary>
        // js: scenes/battle/field/fx.js:59
        private const float GhostCardW = 216f;
        // js: scenes/battle/field/fx.js:60
        private const float GhostCardAlpha = 0.9f;

        /// <summary>Review 17: the lines of the rings that read as light, not as prototype sprites (px at tier 2, MARK_SCALE 1).</summary>
        // js: scenes/battle/field/fx.js:90
        private const float RingLineStand = 4f;
        private const float RingLineCrestOuter = 3f;
        private const float RingLineCrestInner = 2f;
        // (RING_LINE.accentOuter 2.5 / accentInner 2: the trait accent's rings, which review 19 removed; nothing reads them.)

        // ---- the CSS of the floats (field.css:99-110; the DS rules are Ocb.Float*Css, bundle.css:159-163) ----------------

        /// <summary>field.css:99 <c>.ocbg-battle .ocbg-battle-float.is-word, .ocbg-battle .ocbg-battle-float.is-miss</c></summary>
        private const string FloatWordCss = "padding: 0 10px;";
        /// <summary>field.css:105 <c>.ocbg-battle .ocbg-battle-float</c></summary>
        private const string FloatSceneCss = "position: absolute; z-index: 1; will-change: transform, opacity;";
        /// <summary>field.css:106 <c>.ocbg-battle .ocbg-battle-float b</c></summary>
        private const string FloatSceneBCss = "font-family: var(--font-mono); font-weight: 700; white-space: nowrap;";
        /// <summary>field.css:107 <c>.ocbg-battle .ocbg-battle-float b.is-word</c></summary>
        private const string FloatSceneBWordCss = "font-family: var(--font-body);";
        /// <summary>field.css:108 <c>.ocbg-battle .ocbg-battle-float.is-miss b</c></summary>
        private const string FloatSceneMissBCss = "font-family: var(--font-body); color: var(--ink); text-decoration: line-through 3px var(--miss);";
        /// <summary>field.css:109 <c>.ocbg-battle .ocbg-battle-float small</c></summary>
        private const string FloatSceneSmallCss = "white-space: nowrap;";
        /// <summary>field.css:113 <c>.ocbg-battle .ocbg-battle-float .ocbg-battle-float-side</c></summary>
        private const string FloatSideCss = "font: 400 16px/1 var(--font-body); color: var(--ink); margin-left: 6px; white-space: nowrap;";
        /// <summary>field.css:113: the side label's margin-left (a flex item margin).</summary>
        private const float FloatSideMarginLeft = 6f;

        /// <summary>field.css:91 <c>.ocbg-battle .ocbg-battle-ghost</c></summary>
        private const string GhostCss = "border-radius: var(--radius-panel); background: color-mix(in srgb, var(--ink) 55%, transparent);";
        /// <summary>field.css:94 <c>.ocbg-battle .ocbg-battle-sheet</c></summary>
        private const string SheetCss = "box-sizing: border-box; border-radius: var(--radius-plate); background: var(--card); border: var(--stroke-rule) solid var(--steel);";

        /// <summary>fx.js dress: a cause and its number ("出血 −3", "Guard −2"); JS `\d` is ASCII.</summary>
        // js: scenes/battle/field/fx.js:508
        private static readonly Regex CauseAndNumber = new Regex(@"^(.*\S)\s+([+\-−]?[0-9]+)\z", RegexOptions.CultureInvariant);
        /// <summary>fx.js dress: a number alone.</summary>
        // js: scenes/battle/field/fx.js:509
        private static readonly Regex NumberOnly = new Regex(@"^[+\-−]?[0-9]+\z", RegexOptions.CultureInvariant);

        /// <summary>`(tier | 0 || 2)` clamped to 1..4, as an index.</summary>
        // js: scenes/battle/field/fx.js:62
        private static int Idx(int tier) => Math.Max(1, Math.Min(4, tier == 0 ? 2 : tier)) - 1;

        // js: scenes/battle/field/fx.js:63
        private static float Lerp(float a, float b, float t) => a + (b - a) * t;

        // ---- state ------------------------------------------------------------------------------------

        private readonly BattleViewEnv _env;
        /// <summary>live: every piece on screen (clear() removes them).</summary>
        private readonly HashSet<UiNode> _live = new HashSet<UiNode>();
        /// <summary>The floats on screen, oldest first: where each stands and where it is going (FLOAT_STACK_GAP).</summary>
        private readonly List<FloatRec> _floats = new List<FloatRec>();
        private int _shieldSeq;

        private FieldFx(BattleViewEnv env)
        {
            _env = env;
        }

        /// <summary>createFx(env).</summary>
        // js: scenes/battle/field/fx.js:92
        public static FieldFx Create(BattleViewEnv env) => new FieldFx(env);

        private BattleClock Clock => _env.Clock;
        private RectTransform LayerFx => _env.Layer.Fx;
        private RectTransform LayerFloat => _env.Layer.Float;

        // ---- svg helpers --------------------------------------------------------------------------------

        /// <summary>
        /// VisualArt.CircleRing as an ellipse drawn at its real size: w×h with a `stroke` px line all round (review 17). `glow`
        /// (px) adds a soft light of `glowColor` (the line's colour by default) around the line: the svg's filter
        /// drop-shadow(0 0 glow glowColor), the kit's stroke shadow (its alpha × the line's, as the filter takes the content's).
        /// An svg w × h at (0, 0) of parent (.ocbg-battle-fx-svg).
        /// </summary>
        // js: scenes/battle/field/fx.js:79
        private static PathGraphic RingSvg(RectTransform parent, float w, float ht, float stroke, Rgba color, float glow = 0f, Rgba? glowColor = null)
        {
            PathGraphic s = PathGraphic.Make(parent, 0f, 0f, w, ht, "ocbg-battle-fx-svg ring");
            // The ring is first meshed while its piece stands at its entrance scale (打 0.3, 型 0.3 / 0.6): the feather is
            // read then and kept, so a 3 px line would grow into a 3 px blur. The browser rasterises the line at every
            // scale; its settled scale (1) keeps it crisp where it is read.
            s.NodeScaleHint = 1f;
            float rx = Math.Max(0.5f, w / 2f - stroke / 2f);
            float ry = Math.Max(0.5f, ht / 2f - stroke / 2f);
            float cx = w / 2f, cy = ht / 2f;
            // <ellipse cx cy rx ry fill="none" stroke stroke-width>
            string d = "M" + N(cx - rx) + " " + N(cy) + " A" + N(rx) + " " + N(ry) + " 0 1 0 " + N(cx + rx) + " " + N(cy)
                       + " A" + N(rx) + " " + N(ry) + " 0 1 0 " + N(cx - rx) + " " + N(cy) + " Z";
            var layer = new PathLayer();
            layer.Paths.Add(PathData.Parse(d));
            layer.Stroke = new SolidPaint(color);
            layer.StrokeStyle = new StrokeStyle(stroke);
            if (glow > 0f) layer.Shadow = new DropShadow(0f, 0f, glow, (glowColor ?? color).MulAlpha(color.A));
            s.Add(layer);
            return s;
        }

        // ---- pieces ----------------------------------------------------------------------------------------

        /// <summary>A centre-anchored element in `host` at stage point `at`, w×h.</summary>
        // js: scenes/battle/field/fx.js:99
        private UiNode Piece(RectTransform host, string cls, StagePoint at, float w, float ht)
        {
            RectTransform rt = Ui.Div(host, "ocbg-battle-fx " + cls);
            UiNode el = UiNode.Of(rt);
            el.Place(at.X - w / 2f, at.Y - ht / 2f, w, ht);
            _live.Add(el);
            return el;
        }

        // js: scenes/battle/field/fx.js:109
        private void Drop(UiNode el)
        {
            _live.Remove(el);
            if (el) Ui.Remove(el);
        }

        /// <summary>DepictionFx.FadeAndDestroy: alpha → 0 over ms (ease in), then gone. Beside the flow.</summary>
        // js: scenes/battle/field/fx.js:114
        private Promise FadeAndDrop(UiNode el, float ms, float from = 1f)
        {
            return Clock.Run(ms, Ease.In, t => { if (el) el.Opacity = from * (1f - t); }).Then(() => Drop(el));
        }

        /// <summary>
        /// Review 17 (scene addition): `els` ride along with a figure for as long as they show — `trackX()` gives its x now
        /// (null: leave them), `x0` its x when they were placed. Each frame they move by however far it has gone since.
        /// </summary>
        // js: scenes/battle/field/fx.js:121
        private void Follow(UiNode[] els, Func<float?> trackX, float? x0)
        {
            if (trackX == null || x0 == null) return;
            var placed = new List<(UiNode El, float Left)>();
            foreach (UiNode el in els)
                if (el) placed.Add((el, el.X));
            Action off = null;
            off = Clock.OnFrame((dt, dtReal) =>
            {
                bool any = false;
                foreach ((UiNode El, float Left) p in placed)
                    if (_live.Contains(p.El)) { any = true; break; }
                if (!any) { off?.Invoke(); return; }
                float? x = trackX();
                if (x == null) return;
                foreach ((UiNode El, float Left) p in placed)
                    if (_live.Contains(p.El) && p.El) p.El.X = Fix(p.Left + x.Value - x0.Value, 1);
            });
        }

        // ---- blows (DepictionFx.Strike) ------------------------------------------------------------

        /// <summary>A blow's reach: `near` px toward the striker, `far` px past the chest.</summary>
        private struct Reach
        {
            public float Near;
            public float Far;
        }

        /// <summary>
        /// The blow's horizontal reach (review 19): `near` px toward the striker and `far` px past the chest. The far side stops
        /// BLOW_PAST beyond the struck body's edge; with two or three enemies both sides stop short of the other figures
        /// (field.js blowRoom: `room.left` / `room.right`).
        /// </summary>
        // js: scenes/battle/field/fx.js:139
        private static Reach ReachOf(bool towardLeft, float natural, BlowRoom? room, float half)
        {
            BlowRoom r = room ?? BlowRoom.None;
            float nearRoom = towardLeft ? r.Right : r.Left;
            float farRoom = towardLeft ? r.Left : r.Right;
            return new Reach
            {
                Near = Math.Max(BlowMin, Math.Min(nearRoom, natural)),
                Far = Math.Max(BlowMin, Math.Min(farRoom, (half != 0f && !float.IsNaN(half) ? half : 50f) + BlowPast)),
            };
        }

        /// <summary>The point of a blow lies this far in front of the chest.</summary>
        // js: scenes/battle/field/fx.js:288
        private const float ImpactIn = 36f;

        /// <summary>The piece around a blow, only so large that it is never culled while its light shows: the light may leave it.</summary>
        private const float CutBox = 400f;

        /// <summary>
        /// The blow's shape by system at the chest `at`: 斬 a crescent, 突 a needle, 払 a wide low crescent, 打 a front of air, each
        /// with a flash and sparks where it lands (StrikeCut). The promise ends as it lands, `a.Ms` in; the light runs out beside the flow.
        /// </summary>
        /// <remarks>
        /// `TowardLeft` when the blow travels right to left (the enemy's). `Room` / `Half`: how far it may reach beside the struck
        /// figure (field.js blowRoom) and that body's half width, so it reads as a hit on that figure alone.
        /// </remarks>
        // js: scenes/battle/field/fx.js:327
        public Promise Strike(StagePoint at, FxStrikeArgs a)
        {
            if (a == null) a = new FxStrikeArgs();
            float length = SlashLength[Idx(a.Tier)];
            Reach r = ReachOf(a.TowardLeft, length * (a.System == StrikeSystem.Thrust ? 0.85f : a.System == StrikeSystem.Sweep ? 0.7f : 1f), a.Room, a.Half);
            UiNode el = Piece(LayerFx, "ocbg-battle-strike", at, CutBox, CutBox);
            var cut = new StrikeCut(a.System, new StagePoint(CutBox / 2f, CutBox / 2f), a.TowardLeft, r.Near, r.Far, length, SlashThickness[Idx(a.Tier)], a.Landed ? 0f : a.Ms);
            Play(el, Col(a.ColorName ?? "ink"), a.ColorName == "violet" ? CutWhiteCold : CutWhiteWarm, cut.Build, cut.TotalMs).Forget();
            return Clock.Wait(a.Ms);
        }

        /// <summary>The white a blow's light rises to: warm on the player's side (as the light behind his blade), cold on the enemy's, icy off a Guard.</summary>
        private static readonly Rgba CutWhiteWarm = Rgba.Bytes(255, 251, 242), CutWhiteCold = Rgba.Bytes(245, 237, 255), CutWhiteGuard = Rgba.Bytes(237, 250, 255);

        private Promise Play(UiNode el, Rgba tone, Rgba white, Action<float, CutMesh> build, float ms)
        {
            StrikeCutView view = StrikeCutView.Make(el.Rect, CutBox, CutBox, tone, white, build);
            return Clock.Run(ms, Ease.Linear, t => { if (view) view.Show(t * ms); }).Then(() => Drop(el));
        }

        // ---- the shapes of the other systems (DepictionFx.Mark, §5.3) ------------------------------

        /// <summary>DepictionFx.Mark: 盾 a ring standing in front, 型 a crest at the feet (+ body light), 気 a sigil falling onto the chest; blows and 息 draw nothing.</summary>
        /// <remarks>
        /// `p` = { chest, head, feet, facing (+1 faces right), fx (FxSystem), tier, ms, crestLight, warm }. `warm` = the unit is
        /// the player's: the crest is amber / wick there and violet / phosphor on the enemy (README 色: warm colours belong to the
        /// player's side only; Unity draws amber for both).
        /// </remarks>
        // js: scenes/battle/field/fx.js:351
        public Promise Mark(FxMarkArgs p)
        {
            if (p == null) return Promise.Resolved();
            float s = MarkScale[Idx(p.Tier)];
            FxForm? form = null;
            try { form = p.Fx.HasValue ? EffectGrammar.FormOf(p.Fx.Value) : (FxForm?)null; }
            catch (Exception) { form = null; }
            float? x0 = p.TrackX != null ? p.TrackX() : null;
            switch (form)
            {
                case FxForm.Ring:
                    return StandingRing(new StagePoint(p.Chest.X + 70f * p.Facing, p.Chest.Y), s, p.Ms, p.TrackX, x0);
                case FxForm.Crest:
                    return Crest(p.Feet, s, p.Ms, p.CrestLight, p.Warm, p.TrackX, x0);
                case FxForm.Sigil:
                    return Sigil(new StagePoint(p.Head.X, p.Head.Y - 60f), p.Chest, s, p.Ms);
                default:
                    return Promise.Resolved();
            }
        }

        /// <summary>盾: a ring seen edge-on, rising to full height in front of the figure (and riding with it).</summary>
        // js: scenes/battle/field/fx.js:369
        private Promise StandingRing(StagePoint at, float s, float ms, Func<float?> trackX, float? x0)
        {
            UiNode el = Piece(LayerFx, "ocbg-battle-ring", at, 110f * s, 230f * s);
            RingSvg(el.Rect, 110f * s, 230f * s, Math.Max(2f, RingLineStand * s), Col("guard", 0.95f), 7f * s, Col("guard", 0.75f));
            Follow(new[] { el }, trackX, x0);
            Burst(at, "guard", 160f * s).Forget();
            el.SetTransform(0f, 0f, 0.6f, 0f, 0f);   // scale(0.6, 0)
            return Clock.Run(ms, Ease.Out, t =>
            {
                if (el) el.SetTransform(0f, 0f, Fix(Lerp(0.6f, 1f, t), 3), Fix(t, 3), 0f);
            }).Then(() => { FadeAndDrop(el, 220f).Forget(); });
        }

        /// <summary>
        /// 型: two flat rings open under the feet; the crest's light lingers 600 ms before it fades. Review 17: the rings are even
        /// lines with a soft light, the ground inside the outer one lit faintly, and they ride with the figure's feet.
        /// </summary>
        // js: scenes/battle/field/fx.js:385
        private Promise Crest(StagePoint feet, float s, float ms, bool withLight, bool warm, Func<float?> trackX, float? x0)
        {
            Rgba outerColor = warm ? Col("amber", 0.95f) : Col("violet", 0.95f);
            Rgba innerColor = warm ? Col("wick", 0.85f) : Col("phosphor", 0.85f);
            string lightName = warm ? "amber" : "violet";
            UiNode outer = Piece(LayerFx, "ocbg-battle-crest", feet, 280f * s, 72f * s);
            BoxGraphic.Make(outer.Rect, "border-radius: 50%; background: radial-gradient(closest-side, " + FieldArt.Tok(lightName, 0.22f) + ", " + FieldArt.Tok(lightName, 0f) + ");",
                0f, 0f, 280f * s, 72f * s, "background");
            RingSvg(outer.Rect, 280f * s, 72f * s, Math.Max(1.5f, RingLineCrestOuter * s), outerColor, 6f * s);
            UiNode inner = Piece(LayerFx, "ocbg-battle-crest", feet, 170f * s, 44f * s);
            RingSvg(inner.Rect, 170f * s, 44f * s, Math.Max(1.25f, RingLineCrestInner * s), innerColor, 4f * s);
            UiNode glow = null;
            if (withLight)
            {
                glow = Piece(LayerFx, "ocbg-battle-crest-glow", new StagePoint(feet.X, feet.Y - 140f * s), 200f * s, 320f * s);
                GradientGraphic.Glow(glow.Rect, 0f, 0f, 200f * s, 320f * s, Col(lightName), 0.35f, "background");
            }
            Follow(new[] { outer, inner, glow }, trackX, x0);
            outer.Scale = 0.3f;
            inner.Scale = 0.6f;
            return Clock.Run(ms, Ease.Out, t =>
            {
                float ko = Fix(Lerp(0.3f, 1f, t), 3), ki = Fix(Lerp(0.6f, 1f, t), 3);
                if (outer) outer.SetTransform(0f, 0f, ko, ko, 0f);
                if (inner) inner.SetTransform(0f, 0f, ki, ki, 0f);
            }).Then(() =>
            {
                FadeAndDrop(outer, 600f).Forget();
                FadeAndDrop(inner, 600f).Forget();
                if (glow) FadeAndDrop(glow, 600f).Forget();
            });
        }

        /// <summary>
        /// 気: a diamond drops from above the head onto the chest and bursts there. Review fix (a look call): the diamond is lit —
        /// a phosphor-to-violet gradient with a bright edge — carries the crest's soft Glow behind it, and leaves a short trail of
        /// fading copies along its fall, so it reads as a curse landing.
        /// </summary>
        // js: scenes/battle/field/fx.js:418
        private static readonly float[] SigilTrail = { 0.07f, 0.14f, 0.21f };

        // js: scenes/battle/field/fx.js:419
        private Promise Sigil(StagePoint from, StagePoint to, float s, float ms)
        {
            float size = 40f * s;
            StagePoint At(float t) => new StagePoint(Lerp(from.X, to.X, t), Lerp(from.Y, to.Y, t));
            float EaseIn(float t) => t * t * t; // the fall's 'in'
            UiNode glow = Piece(LayerFx, "ocbg-battle-sigil-glow", from, size * 3.2f, size * 3.2f);
            GradientGraphic.Glow(glow.Rect, 0f, 0f, size * 3.2f, size * 3.2f, Col("phosphor"), 0.55f, "background");
            var trail = new List<(UiNode El, float Lag, float W)>();
            for (int i = 0; i < SigilTrail.Length; i++)
            {
                float tw = size * (0.9f - 0.12f * i);
                UiNode tr = Piece(LayerFx, "ocbg-battle-sigil is-trail", from, tw, tw);
                BoxGraphic.Make(tr.Rect, "background: " + FieldArt.Tok("phosphor", 0.5f - 0.14f * i) + ";", 0f, 0f, tw, tw, "background");
                tr.Rotate = 45f;
                tr.Opacity = 0f;
                trail.Add((tr, SigilTrail[i], tw));
            }
            UiNode el = Piece(LayerFx, "ocbg-battle-sigil", from, size, size);
            BoxGraphic.Make(el.Rect,
                "background: linear-gradient(135deg, " + FieldArt.Tok("ink", 0.95f) + " 0%, " + FieldArt.Tok("phosphor", 0.98f) + " 38%, " + FieldArt.Tok("violet", 0.95f) + " 100%); "
                + "box-shadow: 0 0 " + F1(10f * s) + "px " + FieldArt.Tok("phosphor", 0.85f) + ", inset 0 0 0 2px " + FieldArt.Tok("ink", 0.55f) + ";",
                0f, 0f, size, size, "background");
            el.Rotate = 45f;
            void Place(UiNode node, StagePoint p, float w)
            {
                if (node) node.Place(p.X - w / 2f, p.Y - w / 2f);
            }
            return Clock.Run(ms, Ease.Linear, raw =>
            {
                StagePoint p = At(EaseIn(raw));
                Place(el, p, size);
                Place(glow, p, size * 3.2f);
                foreach ((UiNode El, float Lag, float W) tr in trail)
                {
                    float lt = Math.Max(0f, raw - tr.Lag);
                    Place(tr.El, At(EaseIn(lt)), tr.W);
                    if (tr.El) tr.El.Opacity = raw > tr.Lag ? 1f : 0f;
                }
            }).Then(() =>
            {
                Burst(to, "phosphor", 140f * s).Forget();
                FadeAndDrop(el, 150f).Forget();
                FadeAndDrop(glow, 220f).Forget();
                foreach ((UiNode El, float Lag, float W) tr in trail) FadeAndDrop(tr.El, 120f).Forget();
            });
        }

        /// <summary>
        /// DepictionFx.TraitAccent (§5.9 J2): a short flare laid over the blow where it lands. `warm`: the trait is the player's
        /// (wick and amber); an enemy's is drawn in phosphor and violet. Review 19: a burst of light — a soft core and eight short
        /// rays thrown out from the point of contact (the chest's edge toward the striker) — grows 0.5 → 1.35 and fades; no rings.
        /// </summary>
        // js: scenes/battle/field/fx.js:460
        private const int AccentRays = 8;

        /// <summary>DepictionFx.TraitAccent (§5.9 J2): a core and eight rays at the point of contact (warm: wick / amber; else phosphor / violet).</summary>
        // js: scenes/battle/field/fx.js:461
        public Promise TraitAccent(StagePoint at, bool warm, float ms, bool towardLeft)
        {
            int dir = towardLeft ? -1 : 1;
            var hit = new StagePoint(at.X - dir * ImpactIn, at.Y);
            string coreColor = warm ? "amber" : "phosphor";
            string rayColor = warm ? "wick" : "violet";
            UiNode core = Piece(LayerFx, "ocbg-battle-accent", hit, 96f, 96f);
            GradientGraphic.Css(core.Rect, "radial-gradient(closest-side, " + FieldArt.Tok("ink", 0.9f) + " 0%, " + FieldArt.Tok(coreColor, 0.75f) + " 30%, " + FieldArt.Tok(coreColor, 0f) + " 100%)",
                0f, 0f, 96f, 96f, false, "background");
            var rays = new List<(UiNode El, float Deg)>();
            for (int k = 0; k < AccentRays; k++)
            {
                UiNode el = Piece(LayerFx, "ocbg-battle-accent-ray", hit, 46f, 4f);
                el.Place(hit.X, hit.Y - 2f);
                el.SetOrigin(0f, 0.5f);
                BoxGraphic.Make(el.Rect, "border-radius: 2px; background: linear-gradient(90deg, " + FieldArt.Tok(rayColor, 0f) + ", " + FieldArt.Tok(rayColor, 0.95f) + " 45%, "
                                         + FieldArt.Tok("ink", 0.9f) + " 70%, " + FieldArt.Tok(rayColor, 0f) + ");", 0f, 0f, 46f, 4f, "background");
                rays.Add((el, k * (360f / AccentRays) + 22.5f));
            }
            return Clock.Run(ms, Ease.Out, t =>
            {
                float s2 = Fix(Lerp(0.5f, 1.35f, t), 3);
                if (core) core.SetTransform(0f, 0f, s2, s2, 0f);
                foreach ((UiNode El, float Deg) r in rays)
                    if (r.El) RotateTranslateScaleX(r.El, r.Deg, Fix(10f + 26f * t, 1), s2);
            }).Then(() =>
            {
                FadeAndDrop(core, 140f).Forget();
                foreach ((UiNode El, float Deg) r in rays) FadeAndDrop(r.El, 120f).Forget();
            });
        }

        /// <summary>DepictionFx.Burst: a soft glow (glowGradient at 0.8) growing 0.4 → 1.5 and fading over 320 (out). Fire and forget.</summary>
        // js: scenes/battle/field/fx.js:489
        public Promise Burst(StagePoint at, string colorName, float size)
        {
            UiNode el = Piece(LayerFx, "ocbg-battle-burst", at, size, size);
            GradientGraphic g = GradientGraphic.Glow(el.Rect, 0f, 0f, size, size, Col(colorName), 0.8f, "background");
            g.Shape = GradientGraphic.ShapeKind.Ellipse;   // .ocbg-battle-burst { border-radius: 50% }
            el.Scale = 0.4f;
            return Clock.Run(BurstMs, Ease.Out, t =>
            {
                if (!el) return;
                float k = Fix(Lerp(0.4f, 1.5f, t), 3);
                el.SetTransform(0f, 0f, k, k, 0f);
                el.Opacity = 1f - t;
            }).Then(() => Drop(el));
        }

        // ---- floating text (DepictionFx.FloatText, dressed as the DS FloatNum) ------------------------

        /// <summary>
        /// What a float says and how it is dressed. A number alone, or a cause and a number ("出血 -3", "Guard −2"), wears an icon
        /// by its role; anything else is a word on the tag. `plain` keeps the text whole as a word, with no icon: a fired trait's
        /// line ("間合い2以上 +3") is a cue, not an HP or Guard number. Built in layer.float (appended last).
        /// </summary>
        // js: scenes/battle/field/fx.js:507
        private UiNode DressFloat(string text, FxRole role, float fontSize, bool struck, bool plain, string side)
        {
            Match m = plain ? null : CauseAndNumber.Match(text);
            if (m != null && !m.Success) m = null;
            bool numberOnly = !plain && NumberOnly.IsMatch(text);
            bool isNumber = numberOnly || m != null;
            string main = numberOnly ? text : m != null ? m.Groups[2].Value : text;
            string label = !numberOnly && m != null ? m.Groups[1].Value : "";
            string kind = "word";
            string ink = "ink";
            string iconName = null;
            if (struck || role == FxRole.Whiff)
            {
                kind = "miss";
            }
            else if (isNumber && (role == FxRole.Ink || role == FxRole.Omen || role == FxRole.White))
            {
                kind = "hp"; ink = "hp-text"; iconName = "heart";
            }
            else if (isNumber && role == FxRole.Heal)
            {
                kind = "hp"; ink = "hp-text"; iconName = "heal";
            }
            else if (role == FxRole.Guard)
            {
                kind = "guard"; ink = "guard"; iconName = isNumber ? "shield" : null;
            }
            else if (role == FxRole.Warm)
            {
                ink = "amber";
            }
            else if (role == FxRole.Ink2)
            {
                ink = "ink-muted";
            }
            else if (role == FxRole.Omen)
            {
                ink = "phosphor";
            }
            // h('div', { class: 'ocb-float ocbg-battle-float is-' + kind })
            string boxCss = Ocb.FloatCss + (kind == "word" || kind == "miss" ? FloatWordCss : "") + FloatSceneCss;
            RectTransform rt = Ocb.El(LayerFloat, "ocb-float ocbg-battle-float is-" + kind, boxCss);
            UiNode el = UiNode.Of(rt);
            if (iconName != null)
            {
                float k = JsRound(fontSize * 0.62f);
                // opts = iconName === 'shield' ? { fill: 'var(--guard)', fillOpacity: 0.2 } : undefined
                if (iconName == "shield") Ocb.Icon(rt, iconName, k, Col(ink), Col("guard"), 0.2f);
                else Ocb.Icon(rt, iconName, k, Col(ink));
            }
            bool wordClass = !isNumber && !struck;   // b.classList.add('is-word')
            // The cascade of the b (specificity, then source order): the DS b, the scene's b, the DS .is-guard / .is-miss b,
            // the scene's b.is-word and .is-miss b, then the inline font-size / line-height / color.
            string bCss = Ocb.FloatCss + Ocb.FloatBCss + FloatSceneBCss
                          + (kind == "guard" ? Ocb.FloatGuardBCss : "")
                          + (kind == "miss" ? Ocb.FloatMissBCss : "")
                          + (wordClass ? FloatSceneBWordCss : "")
                          + (kind == "miss" ? FloatSceneMissBCss : "")
                          + "font-size: " + Ocb.Num(fontSize) + "px; line-height: " + Ocb.Num(JsRound(fontSize * 1.1f)) + "px; color: " + FieldArt.Tok(ink) + ";";
            // The text's own order (review fix: "Guard −3" read "−3 Guard"): a cause written before its number stays before it,
            // as a small word between the icon and the number.
            if (label.Length > 0)
                Ocb.Text(rt, label, Ocb.TextOf(Ocb.FloatCss + Ocb.FloatSmallCss + FloatSceneSmallCss), "small ocbg-battle-float-cause");
            TextMeshProUGUI b = Ocb.Text(rt, main, Ocb.TextOf(bCss), "b" + (wordClass ? " is-word" : ""));
            // §5.0 「主数字 + 脇ラベル」 (review 19): a side label after the number in 16 px body ink — a fired trait's 「+5 間合い」,
            // the wall's 「壁」.
            if (!string.IsNullOrEmpty(side))
            {
                TextMeshProUGUI small = Ocb.Text(rt, side, Ocb.TextOf(Ocb.FloatCss + Ocb.FloatSmallCss + FloatSceneSmallCss + FloatSideCss), "small ocbg-battle-float-side");
                FlexBox.Attrs(small.rectTransform).MarginL = FloatSideMarginLeft;
            }
            Ocb.Flow(rt, boxCss);
            if (kind == "miss") TextDecor.FromStyle(b);   // text-decoration: line-through 3px var(--miss)
            return el;
        }

        /// <summary>One float on screen: its span across, how far it has run, its pop and alpha, and the box it covers from now on.</summary>
        // js: scenes/battle/field/fx.js:578 (me)
        private sealed class FloatRec
        {
            public float X0;
            public float X1;
            public float T;
            public float Pop = PopScale;
            public float Alpha = 1f;
            /// <summary>swept(): the box it covers from now to its end (top, bottom).</summary>
            public Func<(float Top, float Bottom)> Swept;
        }

        /// <summary>
        /// DepictionFx.FloatText: the text rises o.Rise px over 600 (out, runPaced), pops 1.35 → 1 in its first 18 % and fades
        /// over its last 40 %; placed under the badges and the floats on screen (placeFloat). Fire and forget.
        /// </summary>
        // js: scenes/battle/field/fx.js:557
        public Promise FloatText(StagePoint at, string text, FxRole role, float fontSize, FloatOpts o = null)
        {
            if (o == null) o = new FloatOpts();
            UiNode el = DressFloat(text ?? "", role, fontSize, o.Struck, o.Plain, o.Side ?? "");
            // o.anchor (scene addition): 'left' / 'right' puts that edge of the tag on at.x (it grows away from it), so a tag
            // can stand beside something without reaching over it; the middle otherwise.
            float ax = o.Anchor == FloatAnchor.Left ? 0f : o.Anchor == FloatAnchor.Right ? -1f : -0.5f;
            if (o.Anchor == FloatAnchor.Left || o.Anchor == FloatAnchor.Right) el.SetOrigin(o.Anchor == FloatAnchor.Left ? 0f : 1f, 0.5f);
            el.Place(at.X, at.Y);
            el.SetTransform(0f, 0f, PopScale, PopScale, 0f, ax, -0.5f);   // translate(ax, -50%) scale(1.35)
            el.Z = 1;   // .ocbg-battle-float { z-index: 1 } (appended last: the newest of the raised)
            _live.Add(el);
            Placed pl = PlaceFloat(el, at, fontSize, o);
            float rise = pl.Rise;
            el.Place(pl.X, pl.Y0);
            // o.followY (scene addition, review 16): a function giving the middle y of the float it stands beside; it rides at
            // that height (its own rise is then 0), so a pair that started apart in time still reads side by side.
            Func<float> followY = o.FollowY;
            var me = new FloatRec { X0 = pl.Sx0, X1 = pl.Sx1, T = 0f, Pop = PopScale, Alpha = 1f };
            me.Swept = () =>
            {
                float hNow = pl.HalfS * me.Pop;
                if (followY != null)
                {
                    // It rides with the float beside it: from where it is now up to that float's end (its rise at most).
                    float c = followY();
                    return (c - hNow - o.FollowRise * (1f - me.T), c + hNow);
                }
                float cNow = pl.Y0 - rise * me.T;
                float cEnd = pl.Y0 - rise;
                return (Math.Min(cNow - hNow, cEnd - pl.HalfS), Math.Max(cNow + hNow, cEnd + pl.HalfS));
            };
            // o.onPlaced (scene addition): where it stands, settled — { x0, x1 } its span, y its start, yNow() its middle now
            // (the HP number lines up beside a "Guard −n" tag and rides with it).
            if (o.OnPlaced != null)
            {
                try { o.OnPlaced(new FloatSpan { X0 = pl.Sx0, X1 = pl.Sx1, Y = pl.Y0, Rise = pl.Rise, YNow = () => pl.Y0 - rise * me.T }); }
                catch (Exception) { /* geometry only */ }
            }
            _floats.Add(me);
            void ForgetFloat() => _floats.Remove(me);   // js: forget()
            // o.track (scene addition, review fix): a function giving the x of the figure the float is about; the float rides
            // along by however far that figure has moved since it rose (a shove carries its number and 「押し出し」 with it).
            Func<float?> track = o.Track;
            float? tx0 = track?.Invoke();
            float dxNow = 0f;
            // Paced (review 16): fast-forward speeds the floats up less than the motion, so its numbers stay readable.
            return Clock.RunPaced(FloatMs, Ease.Out, t =>
            {
                float pop = t < 0.18f ? Lerp(PopScale, 1f, t / 0.18f) : 1f;
                float alpha = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                me.T = t;
                me.Pop = pop;
                me.Alpha = alpha;
                if (track != null && tx0 != null)
                {
                    float? x = track();
                    float dx = x == null ? dxNow : x.Value - tx0.Value;
                    if (dx != dxNow)
                    {
                        me.X0 += dx - dxNow;
                        me.X1 += dx - dxNow;
                        dxNow = dx;
                        if (el) el.X = Fix(pl.X + dx, 1);
                    }
                }
                float up = followY != null ? pl.Y0 - followY() : rise * t;
                if (!el) return;
                el.SetTransform(0f, -Fix(up, 1), Fix(pop, 3), Fix(pop, 3), 0f, ax, -0.5f);   // translate(ax, calc(-50% - up px)) scale(pop)
                el.Opacity = alpha;
            }).Then(() => { ForgetFloat(); Drop(el); });
        }

        /// <summary>placeFloat's answer: where a float starts and how far it rises.</summary>
        private sealed class Placed
        {
            public float X;
            public float Y0;
            public float Rise;
            /// <summary>Its settled width's span.</summary>
            public float Sx0;
            public float Sx1;
            /// <summary>Its span at the first pop.</summary>
            public float Px0;
            public float Px1;
            public float HalfS;
        }

        /// <summary>
        /// Where a float starts and how far it rises (scene additions over DepictionFx's anchor and rise):
        /// - o.avoid: boxes ({ x, y, w, h }, the omen badges) it must stay under. Of those over its path (its width at the first
        ///   pop), the lowest bottom + o.avoidGap is its ceiling: it starts low enough that its first pop stays under it, and
        ///   rises only as far as the room allows.
        /// - the floats still on screen (FLOAT_STACK_GAP): it stands under every one whose path its own would cross.
        /// - o.lowest: the stage y its path must not reach under (the floor line). When standing under the others would take
        ///   it there, it stands beside them instead, at its own height — on the side of the figure's back (away from the
        ///   stage's middle) when there is room, else the other — and only when neither side has room does it go on down.
        /// Layout sizes: the transform does not count.
        /// </summary>
        // js: scenes/battle/field/fx.js:636
        private Placed PlaceFloat(UiNode el, StagePoint at, float fontSize, FloatOpts o)
        {
            float rise0 = o.Rise ?? DefaultRise;
            // offsetWidth / offsetHeight: the laid-out box in whole px (`|| fontSize` when it rounds to 0).
            float ow = JsRound(el.W), oh = JsRound(el.H);
            float wS = ow > 0f ? ow : fontSize;
            float halfS = (oh > 0f ? oh : fontSize * 1.2f) / 2f;
            float halfP = halfS * PopScale;
            (float, float) SpanAt(float x, float w) =>
                o.Anchor == FloatAnchor.Left ? (x, x + w) : o.Anchor == FloatAnchor.Right ? (x - w, x) : (x - w / 2f, x + w / 2f);
            IReadOnlyList<StageBox> badges = rise0 > 0f && o.Avoid != null ? (o.Avoid() ?? Array.Empty<StageBox>()) : Array.Empty<StageBox>();
            float? lowest = o.Lowest;
            (float Top, float Bottom) PathOf(Placed pl) => (
                Math.Min(pl.Y0 - halfP, pl.Y0 - Math.Max(pl.Rise, 0f) - halfS),
                Math.Max(pl.Y0 + halfP, pl.Y0 - Math.Min(pl.Rise, 0f) + halfS));
            void Under(Placed pl, float ceiling)
            {
                float start = Math.Max(pl.Y0, ceiling + halfP);
                if (pl.Rise > 0f) pl.Rise = Math.Max(0f, start - Math.Max(start - pl.Rise, ceiling + halfS));
                pl.Y0 = start;
            }
            // The floats on screen whose swept box its path would cross: side by side by its settled width (one under another:
            // the first pop's few px of overreach at an edge is let be), or (wide) by its width at the first pop (one beside
            // another: the pop would reach over the neighbour).
            List<(FloatRec F, (float Top, float Bottom) B)> InTheWay(Placed pl, bool wide)
            {
                (float Top, float Bottom) path = PathOf(pl);
                float x0 = wide ? pl.Px0 : pl.Sx0;
                float x1 = wide ? pl.Px1 : pl.Sx1;
                var hits = new List<(FloatRec F, (float Top, float Bottom) B)>();
                foreach (FloatRec f in _floats)
                {
                    if (f.Alpha <= FloatStackMinAlpha) continue;
                    if (f.X1 + FloatStackMarginX <= x0 || f.X0 >= x1 + FloatStackMarginX) continue;
                    (float Top, float Bottom) b = f.Swept();
                    if (b.Bottom + FloatStackGap <= path.Top || b.Top >= path.Bottom + FloatStackGap) continue;
                    hits.Add((f, b));
                }
                return hits;
            }
            // At x: under the badges, and (stack) under every float in its way.
            Placed PlaceAt(float x, bool stack)
            {
                (float px0, float px1) = SpanAt(x, wS * PopScale);
                (float sx0, float sx1) = SpanAt(x, wS);
                var pl = new Placed { X = x, Y0 = at.Y, Rise = rise0, Sx0 = sx0, Sx1 = sx1, Px0 = px0, Px1 = px1, HalfS = halfS };
                float ceiling = float.NegativeInfinity;
                foreach (StageBox bx in badges)
                    if (px1 > bx.X && px0 < bx.X + bx.W) ceiling = Math.Max(ceiling, bx.Y + bx.H + o.AvoidGap);
                if (ceiling > float.NegativeInfinity) Under(pl, ceiling);
                for (int pass = 0; stack && pass < 8; pass++)
                {
                    List<(FloatRec F, (float Top, float Bottom) B)> hits = InTheWay(pl, false);
                    if (hits.Count == 0) break;
                    float lowestBottom = float.NegativeInfinity;
                    foreach ((FloatRec F, (float Top, float Bottom) B) k in hits) lowestBottom = Math.Max(lowestBottom, k.B.Bottom);
                    Under(pl, lowestBottom + FloatStackGap);
                }
                return pl;
            }
            bool Fits(Placed pl) => lowest == null || PathOf(pl).Bottom <= lowest.Value;
            // Beside the floats in its way, toward dir (±1), at its own height; null when the stage has no room.
            Placed BesideAt(int dir)
            {
                float x = at.X;
                for (int pass = 0; pass < 6; pass++)
                {
                    Placed pl = PlaceAt(x, false);
                    List<(FloatRec F, (float Top, float Bottom) B)> hits = InTheWay(pl, true);
                    if (hits.Count == 0) return pl.Px0 >= FloatStageEdge && pl.Px1 <= FloatStageW - FloatStageEdge && Fits(pl) ? pl : null;
                    if (dir > 0)
                    {
                        float right = float.NegativeInfinity;
                        foreach ((FloatRec F, (float Top, float Bottom) B) k in hits) right = Math.Max(right, k.F.X1);
                        x += right + FloatStackGap - pl.Px0;
                    }
                    else
                    {
                        float left = float.PositiveInfinity;
                        foreach ((FloatRec F, (float Top, float Bottom) B) k in hits) left = Math.Min(left, k.F.X0);
                        x += left - FloatStackGap - pl.Px1;
                    }
                }
                return null;
            }
            Placed stacked = PlaceAt(at.X, true);
            if (Fits(stacked)) return stacked;
            int back = at.X >= FloatStageW / 2f ? 1 : -1;
            return BesideAt(back) ?? BesideAt(-back) ?? stacked;
        }

        // ---- the shield (DepictionFx.ShieldBlock) -----------------------------------------------------

        /// <summary>
        /// The shield's art: SHIELD_PATH (64×72) at 100×114 (meet), filled with a see-through guard gradient (.34 → .06 down
        /// its box), rimmed in guard .95 (2.5 px, non-scaling, round joins), an inner keyline of ink .35 at 0.84 about its
        /// middle, and the svg's drop-shadow(0 0 8px guard .7): the rim's stroke shadow (its α .95) and the face's (its own
        /// gradient) under it.
        /// </summary>
        // js: scenes/battle/field/fx.js:718
        private static PathGraphic ShieldArt(RectTransform parent, string id)
        {
            PathGraphic s = PathGraphic.Make(parent, 0f, 0f, ShieldW, ShieldH, "ocbg-battle-fx-svg " + id);
            s.ViewBox = new RectF(0f, 0f, 64f, 72f);
            // <linearGradient x1 0 y1 0 x2 0 y2 1> (objectBoundingBox: the path's box, y 2 → 70)
            Paint FaceOf(float k) => LinearGradient.Points(new Vec2(3f, 2f), new Vec2(3f, 70f),
                GradientStop.At(Col("guard", 0.34f * k), 0f), GradientStop.At(Col("guard", 0.06f * k), 1f));
            Rgba shadow = Col("guard", 0.7f);
            // the drop-shadow, under the art: the face's own (its alpha × .7) and the rim's soft band
            s.Add(new PathLayer(FieldArt.ShieldPath) { Fill = FaceOf(0.7f) });
            s.Add(new PathLayer(FieldArt.ShieldPath)
            {
                Stroke = new SolidPaint(Rgba.Transparent),
                StrokeStyle = new StrokeStyle(2.5f, Cap.Butt, Join.Round) { NonScaling = true },
                Shadow = new DropShadow(0f, 0f, 8f, shadow.MulAlpha(0.95f)),
            });
            s.Add(new PathLayer(FieldArt.ShieldPath)
            {
                Fill = FaceOf(1f),
                Stroke = new SolidPaint(Col("guard", 0.95f)),
                StrokeStyle = new StrokeStyle(2.5f, Cap.Butt, Join.Round) { NonScaling = true },
            });
            // an inner keyline, as light caught on the rim
            s.Add(new PathLayer(FieldArt.ShieldPath)
            {
                Stroke = new SolidPaint(Col("ink", 0.35f)),
                StrokeStyle = new StrokeStyle(1f) { NonScaling = true },
                Transform = Affine.ScaleAbout(0.84f, new Vec2(32f, 36f)),   // translate(32 36) scale(0.84) translate(-32 -36)
            });
            return s;
        }

        /// <summary>
        /// DepictionFx.ShieldBlock: a 100×114 shield of light pops (240), waits, fades 220; o.broken: a crack and its halves
        /// part. o.towardLeft (field.js passes it: the struck side is the enemy) is carried for the contract; the JS draws nothing by it.
        /// </summary>
        /// <remarks>
        /// A shield snaps up in front of the target as Guard takes the blow — pop 240 (1.2 → 0.8 → 1), 80 more, then it fades over
        /// 220 beside the flow. Review 17: a shield of light — a Guard-coloured rim with a soft glow over a faint see-through face,
        /// so the figure shows through it — with no number of its own (the "Guard −n" tag beside it says how much). `broken`: the
        /// blow took the Guard to 0 — a crack runs down it and its halves part as it fades (battle_ui_ux_v2 §5.6 順 1 割れる).
        /// </remarks>
        // js: scenes/battle/field/fx.js:732
        public Promise ShieldBlock(StagePoint at, string amountText, float ms, bool broken = false, bool towardLeft = false)
        {
            if (!(ms > 0f)) return Promise.Resolved();
            UiNode el = Piece(LayerFx, "ocbg-battle-shield", at, ShieldW, ShieldH);
            // Two halves (one piece unless it breaks): each clipped to its side, so a break can part them.
            var halves = new List<UiNode>();
            int count = broken ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                RectTransform hrt = Ui.Div(el.Rect, "ocbg-battle-shield-half");
                UiNode half = UiNode.Of(hrt);
                half.Place(0f, 0f, ShieldW, ShieldH);   // position: absolute; inset: 0
                half.SetOrigin(0.5f, 0.9f);             // transform-origin: 50% 90%
                PathGraphic art = ShieldArt(hrt, "ocbgShield" + (++_shieldSeq));
                if (broken)
                {
                    // clip-path: inset(0 50% 0 0) / inset(0 0 0 50%)
                    float cx0 = i == 0 ? 0f : ShieldW / 2f;
                    float cx1 = i == 0 ? ShieldW / 2f : ShieldW;
                    art.ClipConvex = new List<Vec2> { new Vec2(cx0, 0f), new Vec2(cx1, 0f), new Vec2(cx1, ShieldH), new Vec2(cx0, ShieldH) };
                }
                halves.Add(half);
            }
            PathGraphic crack = null;
            if (broken)
            {
                crack = PathGraphic.Make(el.Rect, 0f, 0f, ShieldW, ShieldH, "ocbg-battle-fx-svg crack");
                crack.ViewBox = new RectF(0f, 0f, 64f, 72f);
                crack.Add(new PathLayer(ShieldCrack)
                {
                    Stroke = new SolidPaint(Col("ink", 0.9f)),
                    StrokeStyle = new StrokeStyle(2f, Cap.Butt, Join.Round) { NonScaling = true },
                });
            }
            Burst(at, "guard", 220f).Forget();
            if (broken) return Shatter(el, halves, crack, at, ms, towardLeft);
            // Unity (2026-11-02, BattlePacing): the pop keeps 3/4 of the beat (240 of the JS 320), so a slower beat slows the pop too.
            float pop = ms * 0.75f;
            float rest = Math.Max(0f, ms - pop);
            return Clock.Run(pop, Ease.Out, t =>
            {
                float k = t < 0.5f ? Lerp(1.2f, 0.8f, t * 2f) : Lerp(0.8f, 1f, (t - 0.5f) * 2f);
                if (el) el.SetTransform(0f, 0f, Fix(k, 3), Fix(k, 3), 0f);
            }).Then((Func<Promise>)(() => Clock.Wait(rest))).Then(() => { FadeAndDrop(el, 220f).Forget(); });
        }

        /// <summary>The broken shield cracks as the blow lands and is thrown apart at once, so it plays beside the HP that drops with it.</summary>
        private Promise Shatter(UiNode el, List<UiNode> halves, PathGraphic crack, StagePoint at, float ms, bool struckFromLeft)
        {
            int on = struckFromLeft ? 1 : -1;
            Clock.Run(ShieldCrackMs, Ease.Out, t => { if (el) { float k = Fix(Lerp(1.25f, 1f, t), 3); el.SetTransform(0f, 0f, k, k, 0f); } }).Then(() =>
            {
                UiNode shards = Piece(LayerFx, "ocbg-battle-shards", at, CutBox, CutBox);
                Play(shards, Col("guard"), CutWhiteGuard, (now, mesh) => StrikeCut.BuildShards(new StagePoint(CutBox / 2f, CutBox / 2f), on < 0, now, mesh), StrikeCut.ShardMs).Forget();
                Clock.Run(ShieldPartMs, Ease.Linear, t =>
                {
                    float far = 1f - (1f - t) * (1f - t) * (1f - t);
                    for (int i = 0; i < halves.Count; i++)
                    {
                        if (!halves[i]) continue;
                        float d = i == 0 ? -1f : 1f;
                        halves[i].SetTransform(Fix((d * ShieldPartDx + on * ShieldCarry) * far, 1), Fix(ShieldPartDy * t * t, 1), 1f, 1f, Fix(d * ShieldPartDeg * far, 1));
                    }
                    if (crack) crack.Opacity = 1f - far;
                    if (el) el.Opacity = 1f - t * t;
                }).Then(() => Drop(el)).Forget();
            }).Forget();
            return Clock.Wait(ms);
        }

        // ---- cards in flight (FlyGhostTo / SlideDiscardOntoDraw) ---------------------------------------

        /// <summary>FlyGhostTo / SlideDiscardOntoDraw: the played card's ghost (76×104, or its own face via o.Card) or the 64×84 sheet, in layer.float.</summary>
        /// <remarks>
        /// kind 'discard' | 'exile': the played card's ghost, 76×104 ink at 55%, fading as it flies (FlyGhostTo). kind 'sheet':
        /// a card back of the piles' 64×84 crossing from the discard pile to the draw pile (§3.14). o.card (review fix: the plain
        /// 55 % sheet read as a missing texture): the played card's own face, shrunk to the ghost's 76 × 104, fading out late so
        /// it reads as the card going to its pile.
        /// </remarks>
        // js: scenes/battle/field/fx.js:777
        public Promise Ghost(StagePoint? from, StagePoint? to, GhostOpts o)
        {
            if (from == null || to == null) return Promise.Resolved();
            if (o == null) o = new GhostOpts();
            StagePoint a = from.Value, z = to.Value;
            bool sheet = o.Kind == GhostKind.Sheet;
            float w = sheet ? PileLayout.Width : 76f;
            float ht = sheet ? PileLayout.Height : 104f;
            RectTransform card = !sheet ? CardRectOf(o.Card) : null;
            UiNode el = Piece(LayerFloat, sheet ? "ocbg-battle-sheet" : card ? "ocbg-battle-ghost is-card" : "ocbg-battle-ghost", a, w, ht);
            StackAuto(el.Rect);
            // .ocbg-battle-fx { pointer-events: none }: the card face handed over may carry pointer targets of its own (the
            // hand's hold only suppressed them, and a refresh above would give them back); none of it takes the pointer.
            el.PointerEvents = PointerEvents.None;
            if (sheet) BoxGraphic.Make(el.Rect, SheetCss, 0f, 0f, w, ht, "background");
            else if (!card) BoxGraphic.Make(el.Rect, GhostCss, 0f, 0f, w, ht, "background");
            if (card)
            {
                float k = w / GhostCardW;
                card.SetParent(el.Rect, false);
                UiNode cn = UiNode.Of(card);
                cn.Place(0f, 0f);                     // .is-card > * { position: absolute; left: 0; top: 0 }
                cn.SetOrigin(0f, 0f);                 // transform-origin: 0 0
                cn.SetTransform(0f, 0f, Fix(k, 4), Fix(k, 4), 0f);   // scale(k)
            }
            EaseFn ease = o.Ease ?? (sheet ? Ease.Out : Ease.InOut);
            bool hasCard = card;
            return Clock.Run(o.Ms, ease, t =>
            {
                if (!el) return;
                el.Place(Lerp(a.X, z.X, t) - w / 2f, Lerp(a.Y, z.Y, t) - ht / 2f);
                if (hasCard) el.Opacity = Fix(GhostCardAlpha * (1f - t * t), 3);
                else if (!sheet) el.Opacity = 1f - t;
            }).Then(() => Drop(el));
        }

        /// <summary>clear(): every effect on screen goes.</summary>
        // js: scenes/battle/field/fx.js:803
        public void Clear()
        {
            foreach (UiNode el in _live)
                if (el) Ui.Remove(el);
            _live.Clear();
            _floats.Clear();
        }

        // ---- scene helpers (the DOM / CSS pieces the kit has no one call for) ---------------------------------

        /// <summary>The token `name` at `alpha` (art.js tok) as a colour; an unknown name is transparent, as an invalid CSS colour paints nothing.</summary>
        private static Rgba Col(string name, float? alpha = null)
        {
            return CssColor.TryParse(FieldArt.Tok(name, alpha), out Rgba c) ? c : Rgba.Transparent;
        }

        /// <summary>CSS `rotate(deg) translateX(d) scaleX(s)` (transform-origin set by the caller): the translation turns with the rotation.</summary>
        private static void RotateTranslateScaleX(UiNode el, float deg, float d, float sx)
        {
            double r = deg * Math.PI / 180.0;
            el.SetTransform((float)(d * Math.Cos(r)), (float)(d * Math.Sin(r)), sx, 1f, deg);
        }

        /// <summary>Number.prototype.toFixed(digits) as a number (the JS writes its styles rounded so).</summary>
        private static float Fix(float v, int digits) => (float)Math.Round(v, digits, MidpointRounding.AwayFromZero);

        /// <summary>toFixed(1) as SVG path text.</summary>
        private static string F1(float v) => Fix(v, 1).ToString("0.0", CultureInfo.InvariantCulture);

        /// <summary>A number as SVG attribute text (String(n)).</summary>
        private static string N(float v) => v.ToString("R", CultureInfo.InvariantCulture);

        /// <summary>Math.round (half up).</summary>
        private static float JsRound(float v) => (float)Math.Floor(v + 0.5f);

        /// <summary>
        /// The card view IHand.GhostCard handed over (o.card): a CardFaceView, a DS element, or any uGUI object; null when there
        /// is none (or it is gone).
        /// </summary>
        private static RectTransform CardRectOf(object card)
        {
            switch (card)
            {
                case null: return null;
                case CardFaceView v: return v.Root ? v.Root : null;
                case OcbElement e: return e.Root ? e.Root : null;
                case GameObject go: return go ? go.transform as RectTransform : null;
                case Component c: return c ? c.transform as RectTransform : null;
                default: return null;
            }
        }

        /// <summary>
        /// A z-index: auto child of layer.float appended now: it stands under the raised ones (the floats' z-index 1, the
        /// prediction tags'), as the browser stacks a positioned z-auto element under every positive z-index sibling.
        /// </summary>
        private static void StackAuto(RectTransform rt)
        {
            Transform parent = rt ? rt.parent : null;
            if (!parent) return;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c == rt) return;
                UiNode n = c.GetComponent<UiNode>();
                if (n && n.Z > 0) { rt.SetSiblingIndex(i); return; }
            }
        }
    }
}
