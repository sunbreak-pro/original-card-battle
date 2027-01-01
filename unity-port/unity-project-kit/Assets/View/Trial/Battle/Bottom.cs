// The lower right of the battle screen (DepictionPlayer's end-turn plate; docs/BATTLE_SCENE.md §6c, battle-views §3.6): the
// 追撃 badge and the end-turn plate (ターン終了, 40 % on the enemy's turn and at the end, Pop / Flash / Refuse). In layer.hud.
// The plate is `.ocbg-battle-endturn` (BattleHitTag.EndTurn: it counts as the arena while the flow runs). Port of
// scenes/battle/hud/bottom.js.
//
// - The attributes played this turn (four 40×40 frames in the JS) are not drawn: the item slots stand there (ItemRow.cs).
// - The 構えの予告 (x 1560, y 984 in the JS) is not drawn (#1079).
// - The end-turn plate at x 1672, y 976, 224×72: amber 2 px frame over amber 16 %, its label at 24 px; 40 % while the enemy
//   has the turn (EnemyTurnShadeLayout.EndTurnAlpha).
// The CSS strings are hud.css's (and the DS's Ocb.*Css) verbatim, composed in cascade order.
using System;
using System.Globalization;
using Depiction;
using TMPro;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    // js: scenes/battle/hud/bottom.js
    public static class HudBottom
    {
        /// <summary>END_TURN_LABEL: the plate's label (the Unity prefab's Text; DS EndTurnButton). scene text</summary>
        // js: scenes/battle/hud/bottom.js:25
        public const string EndTurnLabel = "ターン終了";
    }

    /// <summary>
    /// The 追撃 badge: "+5" in phosphor left of the item slots while a 追撃 waits. The JS stands it at the end of a row of the
    /// attributes played this turn (createPlayed, bottom.js:27); that row is gone here (battle-visual-v1 §4.9).
    /// </summary>
    public sealed class HudFollowUp
    {
        /// <summary>.ocbg-battle-followup (hud.css:131) on the DS .ocb-panel.</summary>
        private const string FollowCss =
            "position: absolute; box-sizing: border-box; min-width: 40px; height: 40px; padding: 0 6px; display: flex; align-items: center; "
            + "justify-content: center; transform-origin: 100% 0;";
        /// <summary>.ocbg-battle-followup b (hud.css:132).</summary>
        private const string FollowBCss = "font: 700 24px/1 var(--font-mono); color: var(--phosphor); white-space: nowrap;";

        private readonly BattleViewEnv _env;
        private readonly RectTransform _follow;
        private readonly TextMeshProUGUI _followText;
        private int _followShown;
        private int _followToken;

        public HudFollowUp(BattleViewEnv env)
        {
            _env = env;
            string followCss = Ocb.PanelCss + FollowCss;
            _follow = Ocb.El(env.Layer.Hud, "ocb-panel ocbg-battle-followup", followCss);
            _followText = Ocb.Text(_follow, "", Ocb.TextOf(followCss + FollowBCss), "b");
            UiNode fnode = UiNode.Of(_follow);
            // It hangs from its right edge, so a wider number grows away from the slots.
            fnode.SetOrigin(1f, 0f);   // transform-origin: 100% 0
            LayoutFollow();
            fnode.Visible = false;
        }

        /// <summary>The badge's box: right edge at FollowUpRight, min 40 wide, its number centred.</summary>
        private void LayoutFollow()
        {
            string followCss = Ocb.PanelCss + FollowCss;
            BoxStyle bs = Ocb.BoxOf(followCss);
            Insets bw = bs.BorderWidths, pad = bs.Padding;
            TextStyle ts = Ocb.TextOf(followCss + FollowBCss);
            float tw = Ocb.TextWidth(Label.StateOf(_followText).Text ?? "", ts);
            float w = Math.Max(40f, tw + pad.Horizontal + bw.Horizontal), h = 40f;
            UiNode.Of(_follow).Place(ItemPlace.FollowUpRight - w, ItemPlace.FollowUpTop, w, h);
            Ocb.Flow(_follow, followCss, null, w, h);
        }

        // js: scenes/battle/hud/bottom.js:53
        private void BindFollowUp(int n, bool animate)
        {
            if (!_follow) return;
            int before = _followShown;
            _followShown = n;
            if (n == before) return;
            int token = ++_followToken;
            UiNode follow = UiNode.Of(_follow);
            if (n > 0)
            {
                Label.SetText(_followText, PlayedLayout.FollowUpLabel(n));
                LayoutFollow();
                follow.Visible = true;
                follow.Opacity = 1f;
                follow.PropScale = 1f;
                if (animate && before <= 0) HudUtil.ScaleTo(_env.Clock, follow, 0.6f, 1f, PlayedLayout.FollowUpPopMs, Ease.Out).Forget();
                return;
            }
            if (!animate || !follow.Visible)
            {
                follow.Visible = false;
                return;
            }
            _env.Clock.Run(PlayedLayout.FollowUpVanishMs, Ease.Linear, t =>
                {
                    if (token == _followToken && follow) follow.Opacity = HudChrome.Fixed(1f - t, 3);
                })
                .Then(() =>
                {
                    if (token == _followToken && _followShown <= 0 && follow) follow.Visible = false;
                }).Forget();
        }

        /// <summary>`animate` false on a battle's opening frame.</summary>
        public void Bind(PlayedFrame played, bool animate) =>
            BindFollowUp(played != null && played.Shown ? played.FollowUp : 0, animate);

        public void Destroy()
        {
            if (_follow) Ui.Remove(_follow);
        }
    }

    /// <summary>createEndTurn(env, onClick) → { el, setEnemyTurn, setOff, pop, flash, refuse, box, destroy }. It is hud.endTurn too.</summary>
    // js: scenes/battle/hud/bottom.js:131
    public sealed class HudEndTurn : IHudEndTurn
    {
        /// <summary>FLASH_BRIGHT: the end-turn plate's one brightening (§3.5) — how much brighter at its peak.</summary>
        // js: scenes/battle/hud/bottom.js:128
        private const float FlashBright = 0.6f;
        /// <summary>FLASH_GLOW: its amber light's reach.</summary>
        // js: scenes/battle/hud/bottom.js:129
        private const float FlashGlow = 24f;

        /// <summary>.ocbg-battle-endturn.ocb-endturn (hud.css:135) on the DS .ocb-endturn.</summary>
        private const string EndTurnHudCss = "position: absolute; box-sizing: border-box; transform-origin: 50% 50%; user-select: none;";
        /// <summary>.ocbg-battle-endturn.ocb-endturn.is-off:hover (hud.css:136).</summary>
        private const string OffHoverCss = "background: color-mix(in srgb, var(--amber) 16%, transparent);";
        /// <summary>.ocbg-battle-endturn.ocb-endturn.is-over (and :hover) (hud.css:138-139).</summary>
        private const string OverCss = "border-color: var(--steel); background: transparent;";

        /// <summary>The hover light over the painted plate, inside its iron.</summary>
        private const string GlowCss = "background: rgba(232,168,76,.14); border-radius: var(--radius-panel);";

        private static readonly string ElCss = Ocb.EndTurnCss + EndTurnHudCss;
        private static readonly string StoneElCss = ElCss + "width: " + Ocb.Num(CommandLayout.EndTurn.W) + "px; height: " + Ocb.Num(CommandLayout.EndTurn.H)
            + "px; font: 800 27px/36px 'Kaisei Tokumin'; letter-spacing: 0; color: #ecebf2;";

        private readonly BattleViewEnv _env;
        private readonly Action _onClick;
        private readonly RectTransform _el;
        private readonly UiNode _node;
        private readonly bool _stone;
        private readonly ArtPlate _plate;
        private bool _enemyTurn;
        private bool _over;
        private bool _hover;
        /// <summary>The painted plate's hover light (null without the frame).</summary>
        private readonly UiNode _glow;
        /// <summary>el.style.boxShadow (the flash's amber light), or null.</summary>
        private string _shadow;

        // js: scenes/battle/hud/bottom.js:131
        private HudEndTurn(BattleViewEnv env, Action onClick, bool commands)
        {
            _env = env;
            _stone = commands;
            _onClick = onClick;
            _el = Ocb.El(env.Layer.Hud, "ocb-endturn ocbg-battle-endturn ocbg-battle-hit", _stone ? StoneElCss : ElCss);
            _node = UiNode.Of(_el);
            StageBox at = Box();
            _node.Place(at.X, at.Y);
            BoxStyle bs = Ocb.BoxOf(ElCss);
            Insets bw = bs.BorderWidths;
            TextStyle ts = Ocb.TextOf(_stone ? StoneElCss : ElCss);
            float tw = Ocb.TextWidth(HudBottom.EndTurnLabel, ts);
            // display: flex, centred: the text item (its trailing letter-spacing included) in the middle of the content box
            Label.Make(_el, HudBottom.EndTurnLabel, ts, (_node.W - tw) * 0.5f, bw.Top + (_node.H - bw.Vertical - ts.LineHeightPx) * 0.5f, null, null, "text");
            if (env.Frame != null || _stone)
            {
                BoxGraphic glow = BoxGraphic.Make(_el, GlowCss, 0f, 0f, _node.W, _node.H, "glow");
                glow.transform.SetAsFirstSibling();
                _glow = UiNode.Of(glow);
                if (_stone)
                {
                    _plate = CommandArt.LayPlate(_el, StonePlate.Plain, _node.W, _node.H, 24f);
                    _plate.transform.SetAsFirstSibling();
                }
                else env.Frame.EndTurnPlate(_el, _node.W, _node.H);
                Restate();
            }
            ClickArea area = ClickArea.On(_el);
            BattleHitTag.Mark(_el, hit: true, endTurn: true);
            area.HoverChanged += on =>
            {
                _hover = on;
                Restate();
            };
            area.Click += _ => { if (_onClick != null && !_over) _onClick(); };
        }

        /// <summary>The plate's declarations: the DS plate, :hover, .is-off (and its :hover), .is-over, the inline box-shadow.</summary>
        private string Css()
        {
            bool off = _enemyTurn || _over;
            string css = _stone ? StoneElCss : ElCss;
            if (_hover) css += Ocb.EndTurnHoverCss;
            if (off) css += Ocb.EndTurnOffCss;
            if (off && _hover) css += OffHoverCss;
            if (_over) css += OverCss;
            if (_env.Frame != null || _stone) css += BattleFrame.BareCss;
            if (_shadow != null) css += "box-shadow: " + _shadow + ";";
            return css;
        }

        private void Restate()
        {
            if (_el) Ocb.Restyle(_el, Css());
            bool lit = _hover && !_enemyTurn && !_over;
            if (_glow) _glow.Visible = lit && !_stone;
            if (_plate) _plate.Art = CommandArt.Plate(lit ? StonePlate.Hot : StonePlate.Plain);
        }

        // js: scenes/battle/hud/bottom.js:140
        private void Draw()
        {
            if (!_node) return;
            bool off = _enemyTurn || _over;
            _node.Opacity = off ? EnemyTurnShadeLayout.EndTurnAlpha : 1f;
            Restate();
        }

        /// <summary>createEndTurn(env, onClick): the plate at L.EndTurn in layer.hud; a click calls onClick unless the battle is over.</summary>
        // js: scenes/battle/hud/bottom.js:131
        public static HudEndTurn Create(BattleViewEnv env, Action onClick, bool commands = false) => new HudEndTurn(env, onClick, commands);

        /// <summary>el.</summary>
        // js: scenes/battle/hud/bottom.js:147
        public RectTransform El => _el ? _el : null;

        /// <summary>setEnemyTurn(on): ShowEnemyTurn's plate half — 40 % while the enemy acts.</summary>
        // js: scenes/battle/hud/bottom.js:149
        public void SetEnemyTurn(bool on)
        {
            _enemyTurn = on;
            Draw();
        }

        /// <summary>setOff(on): the battle is over — the plate is off for good, at 40 %, steel, no click.</summary>
        // js: scenes/battle/hud/bottom.js:154
        public void SetOff(bool on)
        {
            _over = on;
            Draw();
        }

        /// <summary>pop(ms) — Reserve: UiTween.Pop(endTurn, ms).</summary>
        // js: scenes/battle/hud/bottom.js:159
        public Promise Pop(float ms) => HudUtil.Pop(_env.Clock, _node ? _node : null, ms);

        /// <summary>
        /// flash(ms) — battle_ui_ux_v2 §3.5 「出せる札が 1 枚も無い … ターン終了ボタンが 1 回だけ明るくなる」 (review 16): the plate
        /// brightens once and settles over `ms` (out), an amber light around it.
        /// </summary>
        // js: scenes/battle/hud/bottom.js:164
        public Promise Flash(float ms)
        {
            if (_over || _enemyTurn) return Promise.Resolved();
            return _env.Clock.Run(ms, Ease.Out, t =>
            {
                if (!_node) return;
                float k = (float)Math.Sin(t * Math.PI);
                _node.Filter = t < 1f ? new ColorFilter(HudChrome.Fixed(1f + FlashBright * k, 3)) : ColorFilter.None;
                _shadow = t < 1f
                    ? "0 0 " + JsRound(FlashGlow * k).ToString(CultureInfo.InvariantCulture) + "px color-mix(in srgb, var(--amber) "
                        + JsRound(70f * k).ToString(CultureInfo.InvariantCulture) + "%, transparent)"
                    : null;
                Restate();
            });
        }

        /// <summary>
        /// refuse(ms) — review 21: a press the mash window swallowed (player.requestEndTurn) is seen: the plate shakes 6 px twice
        /// over `ms`, as a refused card does (ReturnToHand's shake), and dims for that moment.
        /// </summary>
        // js: scenes/battle/hud/bottom.js:176
        public Promise Refuse(float ms)
        {
            if (_over || _enemyTurn) return Promise.Resolved();
            if (_node) _node.Filter = new ColorFilter(0.75f);
            return HudUtil.Shake(_env.Clock, _node ? _node : null, 6f, 2f, ms).Then(() =>
            {
                if (_node) _node.Filter = ColorFilter.None;
            });
        }

        // js: scenes/battle/hud/bottom.js:181
        public StageBox Box() => _stone ? CommandLayout.EndTurn : new StageBox(L.EndTurn.X, L.EndTurn.Y, L.EndTurn.W, L.EndTurn.H);

        // js: scenes/battle/hud/bottom.js:182
        public void Destroy()
        {
            if (_el) Ui.Remove(_el);
        }

        /// <summary>Math.round: halves go up.</summary>
        private static int JsRound(float x) => (int)Math.Floor(x + 0.5);
    }
}
