// One enemy's omen (battle-visual-v1 §4.4, #1081), in layer.panels: a solid icon and a white number over
// the enemy's own head, with no panel under them. It began as a port of scenes/battle/hud/omen.js (OmenBadgeView): the
// contract, the beats and their times are still that file's, the look is Unity's own. What the 200×98 plate said in words
// and marks is now said this way:
//   the kind word        the icon alone
//   the hit mark         an attack that will not reach is grey and struck through; one that will has no mark
//   the corner swatch    with several enemies, a strip under the omen, striped as this enemy's cells on the floor
//   the acting edge      the omen grows, over a violet light
//   「予定」, 「予定変更」  not said: an elite's second action is not drawn until its first is done, then as the omen itself
//   the ▼                every omen stands over its own head; the ▼ comes only when a drawer has pushed it off
// What the journal has not read is already off the frame (OmenDisclosure): this draws what is there.
//
// The wrap holds the place, the scale and the z; under it the face (the omen itself with its light and
// strip), which hud.flyOmenToStances copies. `visibility: hidden` and `display: none` are both SetActive(false).
using System;
using System.Collections.Generic;
using Depiction;
using TMPro;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    /// <summary>createOmenBadge(env) → the badge's api (omen.js:151). Implements hud.omenOf(unit)'s contract.</summary>
    // js: scenes/battle/hud/omen.js:44
    public sealed class HudOmenBadge : IOmenBadge
    {
        public const float BadgeW = L.Omen.W;
        public const float BadgeH = L.Omen.H;

        private const float ActingScale = 1.18f;
        /// <summary>The ▼: 16 wide, 9 tall, in the 14 px between the omen and the head.</summary>
        private const float TailW = 16f;
        private const float TailH = 9f;
        private const string TailPath = "M0 0 L16 0 L8 9 Z";
        /// <summary>DROP_PX — §5.8 提示 「頭上へ降りる」: how far over its place an omen starts its drop (scene choice).</summary>
        // js: scenes/battle/hud/omen.js:28
        private const float DropPx = 24f;
        /// <summary>An elite's second action fades in this long once its first is done.</summary>
        private const float SecondInMs = 150f;
        /// <summary>§5.9 順 12: an enemy's fired trait's word stands this long after swelling in, then fades over the next (scene choice).</summary>
        // js: scenes/battle/hud/omen.js:30
        private const float TraitWordHoldMs = 900f;
        // js: scenes/battle/hud/omen.js:31
        private const float TraitWordFadeMs = 200f;
        private const float TraitWordPx = 22f;
        private const float TraitWordGap = 4f;

        private const int WrapZ = 2;
        private const int WrapBehindZ = 1;
        private const int WrapTraitZ = 4;

        // ---- state (omen.js:54) ----------------------------------------------------------------------------------------

        private readonly BattleViewEnv _env;
        private RectTransform _wrap;
        private UiNode _wrapNode;
        /// <summary>The omen's face: its light, its row (icon, number, strike), its strip, the ▼.</summary>
        private RectTransform _badge;
        private UiNode _badgeNode;
        private PathGraphic _tail;
        /// <summary>The trait words standing over the omen now.</summary>
        private readonly List<RectTransform> _traitTags = new List<RectTransform>();

        private OmenFrame _frame;
        private bool _shown;
        private float _badgeAlpha;
        /// <summary>The frame has a second action behind the omen on screen.</summary>
        private bool _planDue;
        private float _comeIn = 1f;
        private float _x;
        private float _y;
        private bool _acting;
        private float _blink = 1f;
        private int _moveDir;
        private bool _swatches;
        private bool _aimed;
        /// <summary>The way this omen's strip turns: its enemy's EnemyFrame.StripeDirection (#589).</summary>
        private int _stripe;
        private float? _tailAt;
        private float _drop;
        private bool _behind;
        /// <summary>wrap.style.left was written once (place()'s early return needs it).</summary>
        private bool _placed;
        /// <summary>wrap.style.display (show()).</summary>
        private bool _display = true;
        /// <summary>wrap.style.visibility = 'hidden' (drawAlpha: nothing of the omen shows).</summary>
        private bool _hidden;
        private bool _traitClass;

        // js: scenes/battle/hud/omen.js:44
        private HudOmenBadge(BattleViewEnv env)
        {
            _env = env;
            RectTransform panels = env != null ? env.Layer.Panels : null;
            if (!panels) return;
            _wrap = Ui.Div(panels, "ocbg-battle-omenwrap");
            _wrapNode = UiNode.Of(_wrap);
            _wrapNode.Place(0f, 0f, BadgeW, BadgeH);
            _wrapNode.Z = WrapZ;
            _badge = Ui.Div(_wrap, "ocbg-battle-omen");
            _badgeNode = UiNode.Of(_badge);
            _badgeNode.Place(0f, 0f, BadgeW, BadgeH);
            _tail = PathGraphic.Make(_badge, 0f, 0f, TailW, TailH, "ocbg-battle-omen-tail");
            _tail.AddStroke(TailPath, DsTokens.Ground, 5f, Cap.Round, Join.Round);
            _tail.AddFill(TailPath, DsTokens.Ink);
            UiNode.Of(_tail.rectTransform).Visible = false;
            DrawAlpha();
        }

        /// <summary>createOmenBadge(env): the wrap in layer.panels, hidden until bound.</summary>
        // js: scenes/battle/hud/omen.js:44
        public static HudOmenBadge Create(BattleViewEnv env) => new HudOmenBadge(env);

        /// <summary>el: the wrap (badge, tail) — the hud fades it.</summary>
        // js: scenes/battle/hud/omen.js:152
        public RectTransform El => _wrap;

        /// <summary>The omen itself: hud.flyOmenToStances flies a copy of it.</summary>
        // js: scenes/battle/hud.js:619 (v.omen.el.querySelector('.ocbg-battle-omen'))
        public RectTransform Face => _badge ? _badge : _wrap;

        // ---- helpers ----------------------------------------------------------------------------------------------------

        /// <summary>Number.prototype.toFixed(digits) read back as a number (the style string the JS writes).</summary>
        private static float Fixed(float x, int digits) => (float)Math.Round((double)x, digits, MidpointRounding.AwayFromZero);

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;

        /// <summary>Whether the strip that ties this omen to its enemy's cells stands under it.</summary>
        private bool Strip
        {
            get
            {
                OmenFrame o = _frame;
                // An enemy read to 0 hatches no cells (battle_ui_ux_v2 §7), a move's and a rest's cells are no attack's (§2.3).
                return o != null && _swatches && o.Disclosure >= 1 && o.Icon != OmenIcon.Rest && (_aimed || o.Hit != OmenHit.None);
            }
        }

        /// <summary>The omen's top for a head at `headTop`, raised by `lift` (OmenPlace).</summary>
        public float TopOver(float headTop, float lift) => OmenPlace.Top(headTop, Strip, lift);

        private void PlaceTail()
        {
            if (_tail && _tailAt.HasValue) UiNode.Of(_tail.rectTransform).Place(Fixed(_tailAt.Value - TailW / 2f, 1), BadgeH + (Strip ? OmenPlace.StripRise : 0f) + 3f, TailW, TailH);
        }

        /// <summary>wrap shown = display (show) and visibility (drawAlpha).</summary>
        private void ApplyShown()
        {
            if (!_wrap) return;
            bool on = _display && !_hidden;
            if (_wrap.gameObject.activeSelf != on) _wrap.gameObject.SetActive(on);
        }

        /// <summary>The wrap's z-index: 2; .is-behind 1; .is-trait 4 (the later rule of the same weight wins).</summary>
        private void ApplyZ()
        {
            if (!_wrapNode) return;
            _wrapNode.Z = _traitClass ? WrapTraitZ : _behind ? WrapBehindZ : WrapZ;
        }

        /// <summary>badge.innerHTML = '': every child goes but the tail.</summary>
        private void ClearBadge()
        {
            for (int i = _badge.childCount - 1; i >= 0; i--)
            {
                Transform c = _badge.GetChild(i);
                if (!_tail || c != _tail.transform) Ui.Remove(c);
            }
        }

        /// <summary>OmenBadgeView.StatusRow: at most two statuses, by icon, or by name where the design system has none.</summary>
        // js: scenes/battle/hud/omen.js:34
        private static void AddStatuses(OcbOmenData d, IReadOnlyList<OmenStatus> statuses)
        {
            if (statuses == null) return;
            for (int i = 0; i < statuses.Count && i < 2; i++)
            {
                OmenStatus s = statuses[i];
                if (s == null) continue;
                if (s.Glyph != StatusGlyph.None && HudUtil.GlyphIcon.TryGetValue(s.Glyph, out string icon)) d.StatusIcons.Add(icon);
                else if (!string.IsNullOrEmpty(s.Label)) d.StatusWords.Add(s.Label);
            }
        }

        // ---- omen.js:66-149 ---------------------------------------------------------------------------------------------

        /// <summary>The badge's place on the stage, with the drop it is coming in from (popIn).</summary>
        // js: scenes/battle/hud/omen.js:66
        private void PlaceNow()
        {
            if (!_wrapNode) return;
            _wrapNode.Place(Fixed(_x, 1), Fixed(_y + _drop, 1));
            _placed = true;
        }

        // js: scenes/battle/hud/omen.js:71
        private void DrawAlpha()
        {
            if (!_wrap) return;
            _badgeNode.Opacity = Fixed(_badgeAlpha * _blink * _comeIn, 3);
            _hidden = _badgeAlpha <= 0.001f;
            ApplyShown();
        }

        /// <summary>
        /// The kind's icon. A move points the way the enemy moves on screen (battle-visual-v1 §4.4; review fix: every move drew
        /// ←, and Unity always draws 前へ →): the frame's own destination cells (FloorFrame.MoveCells) against the enemy's cell
        /// give the way (setMoveDir); with none known it keeps the design system's ← (an enemy's step in).
        /// </summary>
        // js: scenes/battle/hud/omen.js:85
        private static OcbOmenKind IconOf(OmenIcon icon, int moveDir)
        {
            if (!HudUtil.OmenIconLook.TryGetValue(icon, out OcbOmenKind look)) return null;
            return icon == OmenIcon.Move && moveDir > 0 ? new OcbOmenKind("forward", look.ColorCss) : look;
        }

        /// <summary>One omen's icon with its statuses or its number.</summary>
        private static OcbOmenData DataOf(OcbOmenKind look, IReadOnlyList<OmenStatus> statuses, string value)
        {
            var d = new OcbOmenData();
            if (look != null)
            {
                d.Icon = look.Icon;
                d.Color = look.Color;
            }
            if (statuses != null && statuses.Count > 0) AddStatuses(d, statuses);
            else d.Value = value;
            return d;
        }

        // js: scenes/battle/hud/omen.js:91
        private void DrawBadge(OmenFrame o)
        {
            if (!_badge || o == null) return;
            ClearBadge();
            if (_acting) GradientGraphic.Glow(_badge, BadgeW / 2f - 130f, BadgeH - 104f, 260f, 130f, DsTokens.Phosphor, 0.75f, "acting");
            RectTransform body = Ui.Div(_badge, "body", 0f, 0f, BadgeW, BadgeH);
            UiNode bn = UiNode.Of(body);
            bn.SetOrigin(0.5f, 1f);
            if (_acting) bn.SetStyleTransform(sx: ActingScale, sy: ActingScale);
            OcbOmenData d = DataOf(IconOf(o.Icon, _moveDir), o.Statuses, o.ValueText);
            d.Miss = o.Hit == OmenHit.Misses;
            d.Lit = _acting;
            OcbElement row = Ocb.Omen(body, d);
            row.Place((BadgeW - row.W) / 2f, 0f);
            if (Strip)
            {
                OcbElement strip = Ocb.OmenStrip(_badge, BattleLayout.HatchAngle(_stripe));
                strip.Place((BadgeW - strip.W) / 2f, BadgeH + OmenPlace.StripRise - strip.H);
            }
            PlaceTail();
        }

        /// <summary>The frame promotePlan draws: the plan's words and number as the badge's (no side glyph, no hit mark, no plan).</summary>
        // js: scenes/battle/hud/omen.js:216
        private static OmenFrame Promoted(OmenFrame o) => new OmenFrame
        {
            Visible = true,
            Icon = o.PlanIcon,
            KindLabel = o.PlanKindLabel,
            SideGlyph = "",
            ValueText = o.PlanValueText,
            Hit = OmenHit.None,
            Statuses = o.PlanStatuses ?? new List<OmenStatus>(),
            Disclosure = o.Disclosure,
            PlanVisible = false,
        };

        // ---- api (omen.js:151) ------------------------------------------------------------------------------------------

        /// <summary>
        /// OmenBadgeView.Bind: the omen as the frame has it. A frame whose first action is spent and whose second still waits
        /// has the second as its omen (2026-12-29 Koudai-san: only the coming action shows).
        /// </summary>
        // js: scenes/battle/hud/omen.js:154
        public void Bind(OmenFrame o)
        {
            if (o == null) return;
            _planDue = o.PlanVisible;
            if (!o.Visible && _planDue)
            {
                bool standing = _badgeAlpha > 0.001f;
                Promote(o);
                if (!standing) ComeIn(SecondInMs).Forget();
                return;
            }
            _frame = o;
            _shown = o.Visible;
            _badgeAlpha = _shown ? 1f : 0f;
            DrawBadge(o);
            DrawAlpha();
        }

        /// <summary>
        /// The second action becomes the omen. The frame says neither whether it hits nor which cells it aims at (OmenFrame has
        /// no PlanHit, the floor no plan cells), so it is neither struck nor striped until a frame has it as its omen.
        /// </summary>
        private void Promote(OmenFrame o)
        {
            _frame = Promoted(o);
            _planDue = false;
            _shown = true;
            _badgeAlpha = 1f;
            DrawBadge(_frame);
            DrawAlpha();
        }

        private Promise ComeIn(float ms)
        {
            if (!(ms > 0f) || _env == null) return Promise.Resolved();
            _comeIn = 0f;
            DrawAlpha();
            return _env.Clock.Run(ms, Ease.Out, t =>
            {
                _comeIn = t;
                DrawAlpha();
            }).Then(() =>
            {
                _comeIn = 1f;
                DrawAlpha();
            });
        }

        /// <summary>
        /// Several enemies (EnemyFrame.Swatch): the strip stands under the omen while `aimed` — this enemy's omen hatches cells on
        /// the floor (EnemyFrame.AimCells). `stripe` is the enemy's EnemyFrame.StripeDirection, the way the strip turns.
        /// </summary>
        // js: scenes/battle/hud/omen.js:169
        public void SetSwatchShown(bool on, bool aimed, int stripe = 0)
        {
            if (on == _swatches && aimed == _aimed && stripe == _stripe) return;
            _swatches = on;
            _aimed = aimed;
            _stripe = stripe;
            if (_frame != null) DrawBadge(_frame);
        }

        /// <summary>
        /// Where the enemy's head stands, from the omen's left edge, or null for none. The ▼ is drawn there only while the omen is
        /// off its head by more than OmenPlace.TailFrom.
        /// </summary>
        // js: scenes/battle/hud/omen.js:181
        public void SetTail(float? dx)
        {
            float? want = dx.HasValue && Math.Abs(dx.Value - BadgeW / 2f) >= OmenPlace.TailFrom
                ? HudUtil.Clamp(dx.Value, TailW / 2f, BadgeW - TailW / 2f) : (float?)null;
            if (want == _tailAt || (want.HasValue && _tailAt.HasValue && Math.Abs(want.Value - _tailAt.Value) < 0.25f)) return;
            _tailAt = want;
            if (!_tail) return;
            UiNode.Of(_tail.rectTransform).Visible = want.HasValue;
            PlaceTail();
        }

        /// <summary>A walking enemy's badge stands behind the other badges until it arrives (hud.follow; z-order only).</summary>
        // js: scenes/battle/hud/omen.js:190
        public void SetBehind(bool on)
        {
            if (on == _behind) return;
            _behind = on;
            ApplyZ(); // wrap.classList.toggle('is-behind', on)
        }

        /// <summary>The way a move omen's enemy goes on screen: −1 left, +1 right, 0 unknown (the icon keeps ←).</summary>
        // js: scenes/battle/hud/omen.js:197
        public void SetMoveDir(int dir)
        {
            int d = dir > 0 ? 1 : dir < 0 ? -1 : 0;
            if (d == _moveDir) return;
            _moveDir = d;
            if (_frame != null) DrawBadge(_frame);
        }

        /// <summary>
        /// battle_ui_ux_v2 §3.10: the enemy acts on its second action before a frame made it the omen (Bind). Resolves true when it
        /// promoted it, false when there was nothing to promote.
        /// </summary>
        // js: scenes/battle/hud/omen.js:210
        public Promise<bool> PromotePlan(float ms)
        {
            if (!_planDue || _frame == null || _badgeAlpha > 0.001f) return Promise<bool>.FromResult(false);
            Promote(_frame);
            var done = new PromiseSource<bool>();
            ComeIn(ms).Then(() => done.Resolve(true)).Forget();
            return done.Promise;
        }

        /// <summary>
        /// The omen comes in (battle_ui_ux_v2 §5.8 提示 「敵ごとの札が頭上へ降りる」 260 out, §5.16 順 1 the two rows together;
        /// review 16 — Unity's PopIn scales 0.6 → 1): the badge drops DROP_PX into place and fades in over `ms` (Ease.Out).
        /// </summary>
        // js: scenes/battle/hud/omen.js:244
        public Promise PopIn(float ms)
        {
            float to = _shown ? 1f : 0f;
            if (!(ms > 0f) || _env == null)
            {
                _badgeAlpha = to;
                _drop = 0f;
                DrawAlpha();
                PlaceNow();
                return Promise.Resolved();
            }
            // From the first frame on: over its place and clear (the bind just before put it up whole).
            _drop = -DropPx;
            _badgeAlpha = 0f;
            DrawAlpha();
            PlaceNow();
            return _env.Clock.Run(ms, Ease.Out, t =>
            {
                _drop = -DropPx * (1f - t);
                _badgeAlpha = to * t;
                DrawAlpha();
                PlaceNow();
            }).Then(() =>
            {
                _drop = 0f;
                _badgeAlpha = to;
                DrawAlpha();
                PlaceNow();
            });
        }

        /// <summary>Blink: the standing omen dips to 25 % and back once (Ease.InOut).</summary>
        // js: scenes/battle/hud/omen.js:263
        public Promise Blink(float ms)
        {
            if (_env == null) return Promise.Resolved();
            return _env.Clock.Run(ms, Ease.InOut, t =>
            {
                _blink = Lerp(1f, 0.25f, (float)Math.Sin(t * Math.PI));
                DrawAlpha();
            }).Then(() =>
            {
                _blink = 1f;
                DrawAlpha();
            });
        }

        /// <summary>Flare: the omen swells 18 % and back as the enemy carries it out, flashing white (Ease.Out).</summary>
        // js: scenes/battle/hud/omen.js:268
        public Promise Flare(float ms)
        {
            if (_env == null) return Promise.Resolved();
            return _env.Clock.Run(ms, Ease.Out, t =>
            {
                if (_wrapNode) _wrapNode.PropScale = Fixed(1f + 0.18f * (float)Math.Sin(t * Math.PI), 4);
                if (_badgeNode) _badgeNode.Filter = t < 1f ? new ColorFilter(Fixed(Lerp(1.6f, 1f, t), 3)) : ColorFilter.None;
            }).Then(() =>
            {
                if (_wrapNode) _wrapNode.PropScale = 1f;
                if (_badgeNode) _badgeNode.Filter = ColorFilter.None;
            });
        }

        /// <summary>
        /// Scene addition: the badge was read further (OmenFrame.Disclosure rose between two frames, the journal's 開示度 handed
        /// in mid-battle): it swells once as its numbers come in. Unity has no such beat.
        /// </summary>
        // js: scenes/battle/hud/omen.js:278
        public Promise Reveal(float ms)
        {
            if (_env == null) return Promise.Resolved();
            return _env.Clock.Run(ms, Ease.Out, t =>
            {
                if (_wrapNode) _wrapNode.PropScale = Fixed(1f + 0.12f * (float)Math.Sin(t * Math.PI), 4);
                if (_badgeNode) _badgeNode.Filter = t < 1f ? new ColorFilter(Fixed(Lerp(1.5f, 1f, t), 3)) : ColorFilter.None;
            }).Then(() =>
            {
                if (_wrapNode) _wrapNode.PropScale = 1f;
                if (_badgeNode) _badgeNode.Filter = ColorFilter.None;
            });
        }

        /// <summary>
        /// battle_ui_ux_v2 §5.9 順 12 (review 19; Unity floats the line over the enemy's head): the enemy's action fires a trait —
        /// its condition word swells in over the omen during `ms` (out), stands while the action plays and fades.
        /// </summary>
        // js: scenes/battle/hud/omen.js:289
        public Promise TraitWord(string word, float ms)
        {
            if (string.IsNullOrEmpty(word)) return Promise.Resolved();
            if (_env == null || !_wrap) return Promise.Resolved();
            RectTransform tag = Ocb.Text(_wrap, word, Ocb.EdgedWord(TraitWordPx, DsTokens.Ink), "ocbg-battle-omen-trait").rectTransform;
            UiNode tn = UiNode.Of(tag);
            tn.PointerEvents = PointerEvents.None;
            tn.Place((BadgeW - tn.W) / 2f, -tn.H - TraitWordGap);
            _traitTags.Add(tag);
            _traitClass = true; // wrap.classList.add('is-trait')
            ApplyZ();
            BattleClock clock = _env.Clock;
            Promise grow = ms > 0f
                ? clock.Run(ms, Ease.Out, t =>
                {
                    if (!tag) return;
                    tn.PropScale = Fixed(0.6f + 0.4f * t, 3);
                    tn.Opacity = Fixed(t, 3);
                })
                : Promise.Resolved();
            return grow.Then(() => clock.Wait(TraitWordHoldMs))
                .Then(() => clock.Run(TraitWordFadeMs, Ease.In, t => { if (tag) tn.Opacity = Fixed(1f - t, 3); }))
                .Then(() =>
                {
                    _traitTags.Remove(tag);
                    if (tag) Ui.Remove(tag);
                    if (!HasTraitTag())
                    {
                        _traitClass = false; // wrap.classList.remove('is-trait')
                        ApplyZ();
                    }
                });
        }

        /// <summary>A trait word still stands over the omen.</summary>
        private bool HasTraitTag()
        {
            _traitTags.RemoveAll(t => !t || t.parent != _wrap);
            return _traitTags.Count > 0;
        }

        /// <summary>§4.4 敵の番: larger, over a violet light, while the enemy acts on this omen.</summary>
        // js: scenes/battle/hud/omen.js:302
        public void SetActing(bool on)
        {
            if (_acting == on) return;
            _acting = on;
            if (_frame != null) DrawBadge(_frame);
        }

        /// <summary>FadeOut: the badge fades (Ease.In).</summary>
        // js: scenes/battle/hud/omen.js:307
        public Promise FadeOut(float ms)
        {
            float from = _badgeAlpha;
            if (_env == null)
            {
                _badgeAlpha = 0f;
                DrawAlpha();
                return Promise.Resolved();
            }
            return _env.Clock.Run(ms, Ease.In, t =>
            {
                _badgeAlpha = Lerp(from, 0f, t);
                DrawAlpha();
            });
        }

        // js: scenes/battle/hud/omen.js:311
        public void HideNow()
        {
            _badgeAlpha = 0f;
            DrawAlpha();
        }

        /// <summary>FadeOutAll: a fall takes the badge, and the second action with it.</summary>
        // js: scenes/battle/hud/omen.js:313
        public Promise FadeOutAll(float ms)
        {
            float b = _badgeAlpha;
            _planDue = false;
            if (_env == null)
            {
                HideAllNow();
                return Promise.Resolved();
            }
            return _env.Clock.Run(ms, Ease.In, t =>
            {
                _badgeAlpha = Lerp(b, 0f, t);
                DrawAlpha();
            });
        }

        // js: scenes/battle/hud/omen.js:318
        public void HideAllNow()
        {
            _badgeAlpha = 0f;
            _planDue = false;
            DrawAlpha();
        }

        /// <summary>StrikeSide: the punished side did not apply. The float over the enemy says so; the omen shakes with it.</summary>
        // js: scenes/battle/hud/omen.js:320
        public Promise StrikeSide(float ms) => _env == null ? Promise.Resolved() : HudUtil.Shake(_env.Clock, _badgeNode, 6f, 2f, ms);

        // js: scenes/battle/hud/omen.js:326
        public void StrikeSideNow() { }

        /// <summary>place(left, top) = KeepX / KeepBottom: the badge's top left (the caller's clamp).</summary>
        // js: scenes/battle/hud/omen.js:331
        public void Place(float left, float top)
        {
            if (Math.Abs(left - _x) < 0.05f && Math.Abs(top - _y) < 0.05f && _placed) return;
            _x = left;
            _y = top;
            PlaceNow();
        }

        // js: scenes/battle/hud/omen.js:337
        public StageBox Box() => new StageBox(_x, _y, BadgeW, BadgeH + (Strip ? OmenPlace.StripRise : 0f));

        /// <summary>show(on): the wrap shown or not (display).</summary>
        // js: scenes/battle/hud/omen.js:338
        public void Show(bool on)
        {
            _display = on;
            ApplyShown();
        }

        // js: scenes/battle/hud/omen.js:339
        public bool Visible => _badgeAlpha > 0.001f;

        /// <summary>destroy().</summary>
        // js: scenes/battle/hud/omen.js:340
        public void Destroy()
        {
            if (_wrap) Ui.Remove(_wrap);
            _wrap = null;
        }
    }
}
