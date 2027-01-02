// The depiction's effects by id: how long each one plays, whether it is switched on, and a
// record of what actually played for the measurement of #78. Pure C#, like the rest of Script/:
// the View asks these types how long to animate and whether to animate at all, so `dotnet test`
// holds the same numbers the screen plays.
//
// Every effect can be switched off on its own (#75-#77). Off means "settle at once": the View sets
// the end state immediately and waits 0 ms, so a switched-off effect never holds the flow up.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Depiction
{
    /// <summary>
    /// One effect the screen plays (battle_ui_ux_v2 §3.2 / §5). The ids are stable names #78's
    /// measurement reports under; the lengths live in <see cref="EffectCatalog"/>.
    /// </summary>
    public enum EffectId
    {
        // ---- Card motion (#75, battle_ui_ux_v2 §3.2 / §5.2) ----

        /// <summary>One card flies from the draw pile into the fan. Cards leave one stagger apart.</summary>
        CardDraw,

        /// <summary>The other cards slide to their new fan places (HandFan.Place) after the hand changed.</summary>
        HandFan,

        /// <summary>The card under the pointer rises 28 px and grows to 1.05.</summary>
        CardHover,

        /// <summary>A picked-up card stands upright and grows to 1.08.</summary>
        CardGrab,

        /// <summary>The receiver fades in over the target while a single-target card is held.</summary>
        ReceiverShow,

        /// <summary>The throw line fades in above the hand while a self card is held.</summary>
        ThrowLineShow,

        /// <summary>A held card over the receiver is drawn toward the dish's middle.</summary>
        ReceiverSnap,

        /// <summary>The released card is swallowed by the dish (or tossed upward for a self card).</summary>
        CardRelease,

        /// <summary>The played card's ghost settles on the discard pile, beside the event's beats.</summary>
        CardToDiscard,

        /// <summary>A played stance card's ghost flies to the exile pile, beside the event's beats (#455).</summary>
        CardToExile,

        /// <summary>The draw pile ran out mid-draw: the discard pile slides onto it before the cards fly (#455).</summary>
        PileRebuild,

        /// <summary>A card released elsewhere slides back to its fan place.</summary>
        CardReturn,

        /// <summary>A card refused by a rule shakes once it is home.</summary>
        RefusalShake,

        /// <summary>Turn end: the whole hand flies to the discard pile, one stagger apart.</summary>
        HandDiscard,

        /// <summary>A card the stamina cannot pay for darkens (the reason line is the source's text).</summary>
        UnpayableDim,

        // ---- Attack and defence (#76, battle_ui_ux_v2 §5.5 / §5.6) ----

        /// <summary>The player steps toward the enemy before the blow.</summary>
        AttackLunge,

        /// <summary>The enemy steps toward the player before its blow (#288); it draws back with EnemyReturn.</summary>
        EnemyLunge,

        /// <summary>The blow's shape (Cue.System: arc, line, band, ripple) across the target.</summary>
        StrikeShape,

        /// <summary>Both sides freeze for a moment after a normal blow (intensity 1-2).</summary>
        HitStop,

        /// <summary>The longer freeze after a strong blow (intensity 3-4).</summary>
        HitStopStrong,

        /// <summary>The struck figure blinks white or red.</summary>
        HitFlash,

        /// <summary>The struck figure reels back and shakes.</summary>
        TargetRecoil,

        /// <summary>The damage number rises from the chest.</summary>
        DamageNumber,

        /// <summary>The HP bar shrinks to its new width.</summary>
        HpDrain,

        /// <summary>The grey band left behind follows the bar down, late.</summary>
        HpTrail,

        /// <summary>A strong blow shakes the arena.</summary>
        ScreenShake,

        /// <summary>The player steps back after a blow that landed.</summary>
        AttackReturn,

        /// <summary>The enemy's move into its action, shaped by Cue.System (sweep, thrust, shove, guard, step).</summary>
        EnemyMotion,

        /// <summary>The spent omen fades once its blow has landed on the player.</summary>
        OmenSpend,

        /// <summary>The enemy steps back to where it stood.</summary>
        EnemyReturn,

        /// <summary>The shield snaps up and shows how much Guard stopped.</summary>
        GuardBlock,

        /// <summary>"Guard −n" rises in the Guard colour.</summary>
        GuardNumber,

        /// <summary>The Guard badge cracks when a blow takes it to 0.</summary>
        GuardBreak,

        /// <summary>The Guard badge pops with the Guard just gained.</summary>
        GuardGain,

        // ---- The other beats (lengths as the View plays them; #77 works them out) ----

        /// <summary>The omen badge drops in over the enemy.</summary>
        OmenShow,

        /// <summary>A trait's condition held: the burst and its label.</summary>
        TraitFire,

        /// <summary>The stamina pips change.</summary>
        StaminaChange,

        /// <summary>構え: the shield and "+3" at turn end.</summary>
        StanceCue,

        /// <summary>Without a floor, the player moves to the stand point N maps to.</summary>
        RangeSwitch,

        /// <summary>Without a floor, the 近 / 遠 tag at the player's feet flips over once the move has landed (#495).</summary>
        RangeTagFlip,

        /// <summary>On the floor, the side that moves walks one cell after another, 160 ms a cell (battle_ui_ux_v2 §5.7 順 1, #586).</summary>
        FloorMove,

        /// <summary>On the floor, the gap number is counted again on arrival: the old one leaves upward, the new one comes in from below (§5.7 順 2, #586).</summary>
        GapRecount,

        /// <summary>A bonus the enemy did not get (or a whiffed blow) is struck off the omen.</summary>
        SideBonusMiss,

        // ---- The effect grammar (#57, battle_ui_ux_v2 §5.3 / §5.9) ----

        /// <summary>The shape of a beat's system that is not a blow (Cue.Fx): 盾 ring, 型 crest, 気 mark.</summary>
        GrammarMark,

        /// <summary>A trait fired: a short cue layered on the blow, the tier unchanged (§5.9 順 1, J2).</summary>
        TraitAccent,

        /// <summary>息 on a heal: the chest rises and settles once beside the HP beat (§5.3).</summary>
        BreathHeave,

        /// <summary>型 (#501): the body's light fades in with the first stance and out when the list empties (§5.11 順 2).</summary>
        StanceGlow,

        // ---- Status and turn (#77, battle_ui_ux_v2 §5.1 / §5.10 / §5.13) ----

        /// <summary>A status word appears: its chip pops in.</summary>
        StatusApply,

        /// <summary>A chip's stacks grow.</summary>
        StatusStack,

        /// <summary>A chip loses a stack at its holder's turn start (or when used).</summary>
        StatusTick,

        /// <summary>A chip's last stack goes and the chip fades away.</summary>
        StatusVanish,

        /// <summary>At the player's turn start, the standing omen blinks once.</summary>
        OmenBlink,

        /// <summary>The omen flares the moment the enemy carries it out.</summary>
        OmenExecute,

        /// <summary>"押し出し" rises on the figure the other side moved.</summary>
        PushMark,

        /// <summary>"あなたの番": the banner that opens the player's turn.</summary>
        TurnBanner,

        /// <summary>"敵の番": the banner that hands the turn to the enemy.</summary>
        EnemyTurnBanner,

        /// <summary>The recovered pips light one by one.</summary>
        StaminaRecover,

        /// <summary>構え's 息 (#501): pips 1-3 glow at turn end before the shield and "+3" (§5.13 順 1).</summary>
        ReservePips,

        /// <summary>The one card at the end: 勝ち or 負け.</summary>
        ResultCard,

        /// <summary>A fallen unit tilts, sinks, darkens and is gone; its cell is left empty (#288).</summary>
        Defeat,

        // ---- The floor's stripes (#766, battle_ui_ux_v2 §5.8). Appended, so the ids before keep their values ----

        /// <summary>提示: the stripes of the aimed cells are drawn in, left to right, one cell a stagger after the other.</summary>
        StripeDraw,

        /// <summary>実行の後: the stripes of the cells the spent omen aimed at fade away.</summary>
        StripeFade,

        /// <summary>A technique's second cut to its last, within its one motion (Depiction.CutRun): held for CutRun.WholeMs.</summary>
        CutRun,
    }

    /// <summary>
    /// How one effect plays. <see cref="Ms"/> is the length of one item; an effect that plays per card
    /// starts each next item <see cref="StaggerMs"/> later. A blocking effect is waited for by the
    /// event it belongs to; the others run beside the flow and never lengthen an event.
    /// </summary>
    public sealed class EffectSpec
    {
        public EffectSpec(EffectId id, float ms, float staggerMs, bool blocking, string source)
        {
            Id = id;
            Ms = ms;
            StaggerMs = staggerMs;
            Blocking = blocking;
            Source = source;
        }

        public EffectId Id { get; }
        public float Ms { get; }
        public float StaggerMs { get; }
        public bool Blocking { get; }

        /// <summary>Where the length is written: "battle_ui_ux_v2 §3.2", or the issue that chose it.</summary>
        public string Source { get; }

        /// <summary>Start to finish for <paramref name="count"/> items: the last one starts after count − 1 staggers.</summary>
        public float TotalMs(int count)
        {
            if (count <= 0) return 0f;
            return Ms + StaggerMs * (count - 1);
        }
    }

    /// <summary>
    /// The nominal length of every effect, written at the default battle speed of 1.25 times. The View
    /// hands exactly these to UiTween; another speed stretches them through UiTween.Speed (BattleSpeed).
    /// </summary>
    public static class EffectCatalog
    {
        private static readonly Dictionary<EffectId, EffectSpec> Specs = Build();

        /// <summary>
        /// battle_ui_ux_v2 §5.11 順 4 (#455): a stance card leaves for the exile pile on the beat 600 ms
        /// after it is released, once its 型 (順 2, 300 from 300) has shown.
        /// </summary>
        public const float CardToExileDelayMs = 600f;

        public static IReadOnlyCollection<EffectSpec> All => Specs.Values;

        public static EffectSpec Of(EffectId id)
        {
            if (!Specs.TryGetValue(id, out EffectSpec spec))
            {
                throw new KeyNotFoundException("No length is written for effect " + id + ".");
            }
            return spec;
        }

        private static Dictionary<EffectId, EffectSpec> Build()
        {
            var list = new[]
            {
                new EffectSpec(EffectId.CardDraw, 260f, 60f, blocking: true, "battle_ui_ux_v2 §3.2 ドロー"),
                new EffectSpec(EffectId.HandFan, 120f, 0f, blocking: false, "battle_ui_ux_v2 §3.2 手札の扇"),
                new EffectSpec(EffectId.CardHover, 90f, 0f, blocking: false, "battle_ui_ux_v2 §3.2 ホバー"),
                new EffectSpec(EffectId.CardGrab, 90f, 0f, blocking: false, "battle_ui_ux_v2 §3.2 掴む"),
                new EffectSpec(EffectId.ReceiverShow, 150f, 0f, blocking: false, "battle_ui_ux_v2 §3.2 受け皿が出る"),
                new EffectSpec(EffectId.ThrowLineShow, 150f, 0f, blocking: false, "battle_ui_ux_v2 §3.2 投げ上げ線が出る"),
                new EffectSpec(EffectId.ReceiverSnap, 80f, 0f, blocking: false, "#75 受け皿への吸い付き"),
                new EffectSpec(EffectId.CardRelease, 160f, 0f, blocking: true, "battle_ui_ux_v2 §3.2 離す（皿の上 / 線より上）"),
                new EffectSpec(EffectId.CardToDiscard, 200f, 0f, blocking: false, "#75 捨て札への移動"),
                new EffectSpec(EffectId.CardToExile, 220f, 0f, blocking: false, "battle_ui_ux_v2 §5.11 順 4 除外の束へ飛ぶ 220 in（拍 600。面の拍と並行）"),
                new EffectSpec(EffectId.PileRebuild, 200f, 0f, blocking: true, "battle_ui_ux_v2 §3.14 / §5.1 順 6 山札の作り直し 200（#453 で 300 から詰めた仮の値）"),
                new EffectSpec(EffectId.CardReturn, 200f, 0f, blocking: false, "battle_ui_ux_v2 §3.2 離す（それ以外）"),
                new EffectSpec(EffectId.RefusalShake, 160f, 0f, blocking: false, "#75 出せない札の揺れ"),
                new EffectSpec(EffectId.HandDiscard, 240f, 60f, blocking: true, "battle_ui_ux_v2 §3.2 全捨て"),
                new EffectSpec(EffectId.UnpayableDim, 120f, 0f, blocking: false, "#75 出せない札の暗い幕"),

                // #76: the waits are the slice's (the 2.0 s budget is already spent to 1990 ms by 牽制),
                // and what the issue adds runs beside them.
                new EffectSpec(EffectId.AttackLunge, 100f, 0f, blocking: true, "#76 踏み込み（§5.5 順 1 は 180。2.0 s の予算に合わせて 100）"),
                new EffectSpec(EffectId.EnemyLunge, 100f, 0f, blocking: true, "#288 敵の踏み込み（§5.5 は自分 → 敵の左右反転。自分の踏み込みと同じ 100）"),
                new EffectSpec(EffectId.StrikeShape, 120f, 0f, blocking: true, "#76 系統の形（§5.3。長さは系統で変えず 120）"),
                new EffectSpec(EffectId.HitStop, 30f, 0f, blocking: true, "#76 ヒットストップ・通常（強弱 2 段の仮置き）"),
                new EffectSpec(EffectId.HitStopStrong, 90f, 0f, blocking: true, "#76 ヒットストップ・強（強弱 2 段の仮置き）"),
                new EffectSpec(EffectId.HitFlash, 260f, 0f, blocking: false, "#76 被弾の点滅"),
                new EffectSpec(EffectId.TargetRecoil, 260f, 0f, blocking: false, "#76 のけぞり"),
                new EffectSpec(EffectId.DamageNumber, 1000f, 0f, blocking: false, "#76 ダメージ数字の湧き（上昇して消えるまで）"),
                new EffectSpec(EffectId.HpDrain, 300f, 0f, blocking: true, "battle_ui_ux_v2 §5.5 順 7 HP バー"),
                new EffectSpec(EffectId.HpTrail, 500f, 0f, blocking: false, "battle_ui_ux_v2 §5.5 順 7 灰の残像"),
                new EffectSpec(EffectId.ScreenShake, 180f, 0f, blocking: false, "#76 画面の揺れ（強だけ）"),
                new EffectSpec(EffectId.AttackReturn, 120f, 0f, blocking: true, "#76 戻り（§5.5 順 8 は 220。予算に合わせて 120）"),
                new EffectSpec(EffectId.CutRun, 1200f, 0f, blocking: true, "command_battle_v1 §5.2.4 多段の技（長さは技ごとの刃の時刻。ここは上限）"),
                new EffectSpec(EffectId.EnemyMotion, 220f, 0f, blocking: true, "#76 敵の動き（系統ごとに形を変え、長さは同じ）"),
                new EffectSpec(EffectId.OmenSpend, 200f, 0f, blocking: true, "#76 予兆の消え方"),
                new EffectSpec(EffectId.EnemyReturn, 140f, 0f, blocking: true, "#76 敵の戻り"),
                new EffectSpec(EffectId.GuardBlock, 320f, 0f, blocking: true, "battle_ui_ux_v2 §5.6 被弾（盾が受ける 240 + 止め 80）"),
                new EffectSpec(EffectId.GuardNumber, 1000f, 0f, blocking: false, "#76 Guard の数字（上昇して消えるまで）"),
                new EffectSpec(EffectId.GuardBreak, 200f, 0f, blocking: false, "battle_ui_ux_v2 §5.6 順 1 盾バッジが割れる"),
                new EffectSpec(EffectId.GuardGain, 260f, 0f, blocking: true, "#76 盾バッジのポップ"),

                new EffectSpec(EffectId.OmenShow, 240f, 0f, blocking: true, "縦切りの長さ（#77 で詰める）"),
                new EffectSpec(EffectId.TraitFire, 200f, 0f, blocking: true, "#76 特性の合図（光は 260 で並行。待つのは 200）"),
                new EffectSpec(EffectId.StaminaChange, 220f, 0f, blocking: true, "縦切りの長さ（#77 で詰める）"),
                new EffectSpec(EffectId.StanceCue, 460f, 0f, blocking: true, "縦切りの長さ（#77 で詰める）"),
                // #495: the move and the flip are two beats, because on the floor there is no tag to flip.
                new EffectSpec(EffectId.RangeSwitch, 320f, 0f, blocking: true, "battle_ui_ux_v2 §10.6 移動 320（床の無い画面だけ）"),
                new EffectSpec(EffectId.RangeTagFlip, 150f, 0f, blocking: true, "battle_ui_ux_v2 §10.6 一字札の裏返し 150（床の無い画面だけ）"),
                // #586: each cell is 160 and the next starts as it ends, so TotalMs(cells) = 160 × cells.
                new EffectSpec(EffectId.FloorMove, 160f, 160f, blocking: true, "battle_ui_ux_v2 §5.7 順 1 床の上の移動 160 × マス数"),
                new EffectSpec(EffectId.GapRecount, 150f, 0f, blocking: true, "battle_ui_ux_v2 §5.7 順 2 到着の拍で間合いの数字を数え直す 150"),
                new EffectSpec(EffectId.SideBonusMiss, 260f, 0f, blocking: true, "縦切りの長さ"),

                // #57: both run beside the beat they belong to, so the grammar adds no wait to any event.
                new EffectSpec(EffectId.GrammarMark, 300f, 0f, blocking: false, "battle_ui_ux_v2 §5.3 盾 / 型 / 気 の形（大きさ 1.0 で 300。型の紋と光はこの後 600 で薄れる。面の拍と並行）"),
                new EffectSpec(EffectId.TraitAccent, 150f, 0f, blocking: false, "battle_ui_ux_v2 §5.9 順 1 発火の合図 150（一撃に重ね、段は変えない）"),
                new EffectSpec(EffectId.BreathHeave, 400f, 0f, blocking: false, "battle_ui_ux_v2 §5.3 息 HP 回復の面だけ胸の上下 400（HP の拍と並行。息のほかの形はピップの点灯 StaminaRecover）"),
                // #501: the light itself stays for as long as the stance list holds one; only its fade is timed.
                new EffectSpec(EffectId.StanceGlow, 300f, 0f, blocking: false, "battle_ui_ux_v2 §5.11 順 2 身体に薄い光 300（型の紋と並行。消えるときも同じ 300）"),

                // #77
                new EffectSpec(EffectId.StatusApply, 200f, 0f, blocking: true, "battle_ui_ux_v2 §5.10 順 2 チップが膨らんで収まる"),
                new EffectSpec(EffectId.StatusStack, 150f, 0f, blocking: true, "battle_ui_ux_v2 §5.10 順 3"),
                new EffectSpec(EffectId.StatusTick, 120f, 0f, blocking: true, "#77 スタックの減少（§5.10 順 4 は 150。敵の番の予算に合わせて 120）"),
                new EffectSpec(EffectId.StatusVanish, 150f, 0f, blocking: true, "battle_ui_ux_v2 §5.10 順 6 薄くなって消える"),
                new EffectSpec(EffectId.OmenBlink, 250f, 0f, blocking: false, "battle_ui_ux_v2 §5.1 順 8 予兆の札が明滅 1 回"),
                new EffectSpec(EffectId.OmenExecute, 200f, 0f, blocking: false, "battle_ui_ux_v2 §5.8 実行（札が一瞬塗られる）"),
                new EffectSpec(EffectId.PushMark, 1000f, 0f, blocking: false, "battle_ui_ux_v2 §5.7 順 6 押し出し（上昇して消えるまで）"),
                new EffectSpec(EffectId.TurnBanner, 300f, 0f, blocking: true, "battle_ui_ux_v2 §5.1 順 1 ターン開始のバナー"),
                new EffectSpec(EffectId.EnemyTurnBanner, 400f, 0f, blocking: true, "battle_ui_ux_v2 §5.13 順 5 敵の番のバナー"),
                new EffectSpec(EffectId.StaminaRecover, 80f, 80f, blocking: true, "battle_ui_ux_v2 §5.1 順 3 回復ピップ 1 個ずつ 80 × n"),
                new EffectSpec(EffectId.ReservePips, 250f, 0f, blocking: true, "battle_ui_ux_v2 §5.13 順 1 構え ピップ 1〜3 が光る（息）250"),
                new EffectSpec(EffectId.ResultCard, 400f, 0f, blocking: false, "battle_ui_ux_v2 §5.19 順 5 せり上がり（勝ち / 負けの 1 枚）"),

                // #288: its own beat, so the blow that fells the enemy keeps its 2.0 s.
                new EffectSpec(EffectId.Defeat, 800f, 0f, blocking: true, "battle_ui_ux_v2 §2.2 の 6 / §5.18 倒れ（800。薄れて消えるまでを含む）"),

                // #766: both run beside the beats, so the stripes add no wait to any event. A cell is drawn
                // in its 30 and the next starts as it ends, so TotalMs(cells) = 30 × cells.
                new EffectSpec(EffectId.StripeDraw, 30f, 30f, blocking: false, "battle_ui_ux_v2 §5.8 提示 床の狙うマスに斜線が左から右へ 1 マス 30 ずつ引かれる（札が降りる 260 と並行）"),
                new EffectSpec(EffectId.StripeFade, 120f, 0f, blocking: false, "battle_ui_ux_v2 §5.8 実行 / battle-visual-v1 の色の表 実行の後、斜線は 120 で消える"),
            };
            var map = new Dictionary<EffectId, EffectSpec>();
            foreach (EffectSpec spec in list) map.Add(spec.Id, spec);
            return map;
        }
    }

    /// <summary>
    /// Which effects play. Everything is on until switched off. A switched-off effect settles at once:
    /// <see cref="WaitMs"/> answers 0, so nothing that waits on it can stall.
    /// </summary>
    public sealed class EffectSwitches
    {
        private readonly HashSet<EffectId> _off = new HashSet<EffectId>();
        private readonly Dictionary<EffectId, (float Ms, float StaggerMs)> _lengths = new Dictionary<EffectId, (float Ms, float StaggerMs)>();

        public static EffectSwitches AllOn() => new EffectSwitches();

        public static EffectSwitches AllOff()
        {
            var switches = new EffectSwitches();
            foreach (EffectId id in Enum.GetValues(typeof(EffectId))) switches.Set(id, false);
            return switches;
        }

        /// <summary>
        /// Switches off the effects named (the Inspector's list). Names that are not effects are handed
        /// back in <paramref name="unknown"/> so the caller can say so instead of ignoring a typo.
        /// </summary>
        public static EffectSwitches WithOff(IEnumerable<string> names, out List<string> unknown)
        {
            var switches = new EffectSwitches();
            unknown = new List<string>();
            if (names == null) return switches;
            foreach (string raw in names)
            {
                string name = (raw ?? "").Trim();
                if (name.Length == 0) continue;
                // Names only: Enum.TryParse would also take "7" and switch off whichever effect sits at 7.
                if (Array.IndexOf(Enum.GetNames(typeof(EffectId)), name) >= 0) switches.Set((EffectId)Enum.Parse(typeof(EffectId), name), false);
                else unknown.Add(name);
            }
            return switches;
        }

        public bool IsOn(EffectId id) => !_off.Contains(id);

        public void Set(EffectId id, bool on)
        {
            if (on) _off.Remove(id);
            else _off.Add(id);
        }

        /// <summary>
        /// Opt-in: plays <paramref name="id"/> over its own length instead of the catalog's (the Trial battle's pacing,
        /// 2026-11-02). An effect never given one keeps the catalog length, so a caller that never calls this sees no change.
        /// </summary>
        public EffectSwitches SetLength(EffectId id, float ms, float staggerMs = 0f)
        {
            if (!(ms >= 0f)) throw new ArgumentOutOfRangeException(nameof(ms));
            if (!(staggerMs >= 0f)) throw new ArgumentOutOfRangeException(nameof(staggerMs));
            _lengths[id] = (ms, staggerMs);
            return this;
        }

        private float BaseMs(EffectId id) => _lengths.TryGetValue(id, out var l) ? l.Ms : EffectCatalog.Of(id).Ms;

        private float BaseStaggerMs(EffectId id) => _lengths.TryGetValue(id, out var l) ? l.StaggerMs : EffectCatalog.Of(id).StaggerMs;

        /// <summary>How long to animate one item: the catalog length (or the one set) when on, 0 when off.</summary>
        public float Ms(EffectId id) => IsOn(id) ? BaseMs(id) : 0f;

        /// <summary>How long to wait between items: the catalog stagger (or the one set) when on, 0 when off.</summary>
        public float StaggerMs(EffectId id) => IsOn(id) ? BaseStaggerMs(id) : 0f;

        /// <summary>How long the flow waits for <paramref name="count"/> items of the effect.</summary>
        public float WaitMs(EffectId id, int count = 1)
        {
            if (!IsOn(id) || count <= 0) return 0f;
            return BaseMs(id) + BaseStaggerMs(id) * (count - 1);
        }

        /// <summary>
        /// Opt-in (#832): the turn start's rows play one after another, as before §5.1's rows were played
        /// together. The Trial battle keeps the JS trial's turn start this way (BattlePacing); a caller that
        /// never sets it plays the rows together.
        /// </summary>
        public bool TurnStartEndToEnd { get; private set; }

        public EffectSwitches SetTurnStartEndToEnd(bool endToEnd)
        {
            TurnStartEndToEnd = endToEnd;
            return this;
        }

        /// <summary>
        /// Opt-in: a blow that breaks through Guard takes the HP while the shield breaks, not after it (§5.6). A caller that
        /// never sets it plays the shield first.
        /// </summary>
        public bool GuardBesideHp { get; private set; }

        public EffectSwitches SetGuardBesideHp(bool beside)
        {
            GuardBesideHp = beside;
            return this;
        }
    }

    /// <summary>One effect an event waits for, with how many items it plays.</summary>
    public sealed class EffectStep
    {
        public EffectStep(EffectId id, int count, float? leadMs = null, bool joinsLeads = false, bool turnStartRow = false, bool guardBesideHp = false)
        {
            if (leadMs < 0f) throw new ArgumentOutOfRangeException(nameof(leadMs));
            // A step that plays on beside the flow cannot also hold the flow until the others have played out.
            if (leadMs.HasValue && joinsLeads) throw new ArgumentException("A step with a lead does not join the leads.", nameof(joinsLeads));
            Id = id;
            Count = count;
            LeadMs = leadMs;
            JoinsLeads = joinsLeads;
            TurnStartRow = turnStartRow;
            GuardBesideHp = guardBesideHp;
        }

        public EffectId Id { get; }
        public int Count { get; }

        /// <summary>
        /// §5.4 (#499): when set, the next step starts this long after this one does, and this one plays
        /// on beside it. The flow is held for the lead only (or the whole effect, if that is shorter).
        /// Null holds the whole effect.
        /// </summary>
        public float? LeadMs { get; }

        /// <summary>
        /// §5.1 (#832): after its own wait, the flow stays here until every step with a lead since the
        /// last join (or the event's start) has played out, so rows that play together end with the
        /// longest of them. See <see cref="EffectPlan.Joins"/>.
        /// </summary>
        public bool JoinsLeads { get; }

        /// <summary>
        /// §5.1 (#832): the lead or the join comes from the turn start's rows that play together, which
        /// <see cref="EffectSwitches.TurnStartEndToEnd"/> can lay end to end again.
        /// </summary>
        public bool TurnStartRow { get; }

        /// <summary>
        /// §5.6: the lead is the Guard's beat with the HP loss of the same blow right after it. It counts only with
        /// <see cref="EffectSwitches.GuardBesideHp"/>.
        /// </summary>
        public bool GuardBesideHp { get; }
    }

    /// <summary>§5.10: which of the four chip beats a StatusChange cue is, read off its change and what is left.</summary>
    public static class StatusBeat
    {
        public static EffectId Of(Cue cue)
        {
            if (cue == null) throw new ArgumentNullException(nameof(cue));
            if (cue.StacksAfter <= 0) return EffectId.StatusVanish;
            if (cue.Amount > 0) return cue.StacksAfter == cue.Amount ? EffectId.StatusApply : EffectId.StatusStack;
            return EffectId.StatusTick;
        }
    }

    /// <summary>
    /// §5.3 強弱, held at two steps for now (#76): intensity 3 and 4 are strong. Since #30 every
    /// script writes only <see cref="Uniform"/> (2, not strong), so beats play the normal step.
    /// </summary>
    public static class EffectStrength
    {
        /// <summary>
        /// The one intensity every script writes (§5.3, decided 2026-10-03, #30): the strength stays
        /// the same for every beat until each card gets its own animation. Tier 2 is the size-1.0
        /// step, so the shapes play at the lengths §5.3 lists. The View still reads 1..4 from the cue.
        /// This is the one place the strength is set (#57): the effect grammar's systems never move it,
        /// and the four steps of §5.3 come back by replacing this constant when #30 settles them.
        /// </summary>
        public const int Uniform = 2;

        public static bool IsStrong(int intensity) => intensity >= 3;
    }

    /// <summary>
    /// The blocking effects an event plays, in order, read off its kind and its cues. The View waits
    /// for exactly these (#495): DepictionPlayer takes the event's steps from <see cref="StepsOf"/> and
    /// holds the flow at each one for <see cref="WaitMs"/>, so the tests that hold the event lengths
    /// against the 2.0 s budget sum the same waits the screen holds. Effects that run beside the flow
    /// (numbers, flashes, the HP trail) are not listed: they never lengthen an event.
    /// </summary>
    public static class EffectPlan
    {
        /// <summary>
        /// Who swings a Slash: its Source, or the side opposite its target when a script left the
        /// Source out (DepictionPlayer logs that as a script bug and still plays the beat this way).
        /// </summary>
        public static UnitSide AttackerOf(Cue cue)
        {
            if (cue == null) throw new ArgumentNullException(nameof(cue));
            return cue.Source ?? (cue.Target == UnitSide.Enemy ? UnitSide.Player : UnitSide.Enemy);
        }

        /// <summary>
        /// A RangeSwitch drawn on the floor (battle-visual-v1 §4.2): the source gave the cells after the
        /// move, so the figure walks to its cell and the gap number changes with no tag to flip. Every
        /// source draws the floor since the near / far slots went (#577); a move without it is a script
        /// bug, and <see cref="CellsOf"/> stops on it.
        /// </summary>
        public static bool MovesOnFloor(Cue cue)
        {
            if (cue == null) throw new ArgumentNullException(nameof(cue));
            return cue.PlayerCellAfter > 0;
        }

        /// <summary>
        /// How many cells a move on the floor walks (Cue.CellsMoved, §5.7 順 1). A source that draws the
        /// floor always writes it, so a missing count is a script bug and stops here, not a 0 ms walk.
        /// </summary>
        public static int CellsOf(Cue cue)
        {
            if (cue == null) throw new ArgumentNullException(nameof(cue));
            if (!MovesOnFloor(cue)) throw new ArgumentException("A move without a floor walks no cells.", nameof(cue));
            if (cue.CellsMoved < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(cue), cue.CellsMoved, "A move on the floor must say how many cells it walks (Cue.CellsMoved).");
            }
            return cue.CellsMoved;
        }

        /// <summary>
        /// §5.4 順 2: the second face (or the move) starts this long after the first face's result beat
        /// (the number of a blow appearing) and overlaps the first face's tail.
        /// </summary>
        public const float NextFaceLeadMs = 80f;

        /// <summary>
        /// §5.4 順 2 / §5.5 順 8 (#499): the cue right after this blow (the Slash that settles the HP, or
        /// the Hit of a blow Guard took part of) is a move, so the player does not step back first; the
        /// move carries the figure on from where the lunge left it, and it starts
        /// <see cref="NextFaceLeadMs"/> after the number while the HP bar drains beside it. The screen
        /// (DepictionPlayer.Attack and the Hit beat) and the plan both ask here, so they leave out the
        /// same return and hold the same lead.
        /// </summary>
        public static bool MoveFollows(DepictionEvent ev, Cue blow)
        {
            if (ev == null) throw new ArgumentNullException(nameof(ev));
            int index = ev.Cues.IndexOf(blow);
            return index >= 0 && index + 1 < ev.Cues.Count && ev.Cues[index + 1].Kind == CueKind.RangeSwitch;
        }

        /// <summary>
        /// §5.4 順 2 (#587): the enemy's own move right after its blow on the player (退き撃ち, 踏み込み斬り,
        /// 飛びかかり …): the cue right after the blow's Hit is a RangeSwitch that is not a push or a pull.
        /// The enemy does not draw back first (§5.5 順 8's return is left out): the move carries the
        /// figure on from where the lunge left it, and starts <see cref="NextFaceLeadMs"/> after the
        /// number. The omen fades beside the move. A push or a pull moves the player, not the enemy, so
        /// the enemy still draws back before it. The screen (DepictionPlayer's Hit beat) and the plan
        /// both ask here.
        /// </summary>
        public static bool EnemyMoveFollows(DepictionEvent ev, Cue blow)
        {
            if (ev == null) throw new ArgumentNullException(nameof(ev));
            if (blow == null) throw new ArgumentNullException(nameof(blow));
            if (blow.Target != UnitSide.Player) return false;
            int index = ev.Cues.IndexOf(blow);
            if (index < 0 || index + 1 >= ev.Cues.Count) return false;
            Cue next = ev.Cues[index + 1];
            return next.Kind == CueKind.RangeSwitch && !next.Pushed;
        }

        /// <summary>
        /// roster §17.1 宿り種: the HP an enemy's attack gives it back is the last cue of its action. The bar
        /// rises beside the flow, so the action stays inside the 2.0 s (§5.0).
        /// </summary>
        private static bool RisesBeside(DepictionEvent ev, Cue cue)
        {
            if (ev == null) throw new ArgumentNullException(nameof(ev));
            if (cue == null) throw new ArgumentNullException(nameof(cue));
            return ev.Kind == DepictionEventKind.EnemyAction && cue.Kind == CueKind.HpChange && cue.Target == UnitSide.Enemy && cue.Amount > 0
                && ev.Cues.Count > 1 && ReferenceEquals(ev.Cues[ev.Cues.Count - 1], cue);
        }

        /// <summary>How long the flow is held at one step with these switches: the one wait both the screen and the tests use.</summary>
        public static float WaitMs(EffectStep step, EffectSwitches switches)
        {
            if (step == null) throw new ArgumentNullException(nameof(step));
            if (switches == null) throw new ArgumentNullException(nameof(switches));
            float whole = switches.WaitMs(step.Id, step.Count);
            return Leads(step, switches) ? Math.Min(whole, step.LeadMs.Value) : whole;
        }

        /// <summary>Whether the step holds the flow for its lead only and plays on beside what follows (EffectStep.LeadMs).</summary>
        public static bool Leads(EffectStep step, EffectSwitches switches)
        {
            if (step == null) throw new ArgumentNullException(nameof(step));
            if (switches == null) throw new ArgumentNullException(nameof(switches));
            return step.LeadMs.HasValue && !(step.TurnStartRow && switches.TurnStartEndToEnd) && (!step.GuardBesideHp || switches.GuardBesideHp);
        }

        /// <summary>Whether the flow, after this step's wait, stays until the steps with a lead before it have played out (EffectStep.JoinsLeads).</summary>
        public static bool Joins(EffectStep step, EffectSwitches switches)
        {
            if (step == null) throw new ArgumentNullException(nameof(step));
            if (switches == null) throw new ArgumentNullException(nameof(switches));
            return step.JoinsLeads && !(step.TurnStartRow && switches.TurnStartEndToEnd);
        }

        /// <summary>
        /// battle_ui_ux_v2 §3.14 / §5.1 順 6 (#455): when the discard pile starts to slide onto the draw
        /// pile, counted from the start of the draw: one stagger after the last card the old pile held
        /// has left (at 0 when the old pile was already empty).
        /// </summary>
        public static float RebuildStartMs(int rebuildAfter, EffectSwitches switches)
        {
            if (switches == null) throw new ArgumentNullException(nameof(switches));
            return Math.Max(0, rebuildAfter) * switches.StaggerMs(EffectId.CardDraw);
        }

        /// <summary>
        /// When card <paramref name="index"/> of a draw leaves the draw pile, counted from the start of
        /// the draw. The cards keep one stagger apart. In a draw that ran the pile out
        /// (<paramref name="rebuildAfter"/> ≥ 0, Cue.RebuildAfter) the cards from the new pile wait for
        /// the slide, so the last card lands on PileRebuild's wait + CardDraw's wait (#455).
        /// </summary>
        public static float DrawCardStartMs(int index, int rebuildAfter, EffectSwitches switches)
        {
            if (switches == null) throw new ArgumentNullException(nameof(switches));
            float at = Math.Max(0, index) * switches.StaggerMs(EffectId.CardDraw);
            if (rebuildAfter >= 0 && index >= rebuildAfter) at += switches.WaitMs(EffectId.PileRebuild);
            return at;
        }

        /// <summary>
        /// battle_ui_ux_v2 §5.8 提示 (#766): when the stripes of the <paramref name="order"/>-th cell to be
        /// drawn in (0 = the leftmost, StripeSweep.DrawnIn's order) start, counted from the omen's drop.
        /// The cells keep one stagger apart, so the stripes run from left to right.
        /// </summary>
        public static float StripeDrawStartMs(int order, EffectSwitches switches)
        {
            if (switches == null) throw new ArgumentNullException(nameof(switches));
            return Math.Max(0, order) * switches.StaggerMs(EffectId.StripeDraw);
        }

        /// <summary>
        /// §5.8 提示 (#766): how much of the <paramref name="order"/>-th cell's stripes is drawn
        /// <paramref name="elapsedMs"/> after the omen's drop: 0 before its start, 1 once its StripeDraw
        /// length has passed. Switched off, every cell is drawn at once.
        /// </summary>
        public static float StripeDrawShare(int order, float elapsedMs, EffectSwitches switches)
        {
            if (switches == null) throw new ArgumentNullException(nameof(switches));
            float ms = switches.Ms(EffectId.StripeDraw);
            if (ms <= 0f) return 1f;
            float share = (elapsedMs - StripeDrawStartMs(order, switches)) / ms;
            return share < 0f ? 0f : share > 1f ? 1f : share;
        }

        /// <summary>§5.8 提示 (#766): from the omen's drop until the last of <paramref name="cells"/> cells is drawn.</summary>
        public static float StripeDrawMs(int cells, EffectSwitches switches)
        {
            if (switches == null) throw new ArgumentNullException(nameof(switches));
            return switches.WaitMs(EffectId.StripeDraw, cells);
        }

        /// <summary>No enemy is left to act when the turn's end itself decided the battle (the last one bled out).</summary>
        public static bool HandsTheTurnOver(DepictionEvent ev) =>
            ev.Kind == DepictionEventKind.TurnEnd && (ev.After == null || ev.After.Outcome == BattleOutcome.Ongoing);

        /// <summary>§5.8 実行 (#766): from the end of the enemy's action until its stripes are gone.</summary>
        public static float StripeFadeMs(EffectSwitches switches)
        {
            if (switches == null) throw new ArgumentNullException(nameof(switches));
            return switches.Ms(EffectId.StripeFade);
        }

        public static List<EffectStep> StepsOf(DepictionEvent ev)
        {
            if (ev == null) throw new ArgumentNullException(nameof(ev));
            var steps = new List<EffectStep>();
            // The cue each step was planned for (null for the banners), so the turn start can find its rows.
            var owners = new List<Cue>();
            if (ev.Kind == DepictionEventKind.PlayCard && !ev.Technique) steps.Add(new EffectStep(EffectId.CardRelease, 1));
            if (ev.Kind == DepictionEventKind.TurnStart) steps.Add(new EffectStep(EffectId.TurnBanner, 1));
            while (owners.Count < steps.Count) owners.Add(null);
            CutRun run = CutRun.Of(ev);
            foreach (Cue cue in ev.Cues)
            {
                if (run == null || !run.Has(cue)) AddSteps(steps, ev, cue);
                else if (cue == run.Swings[0]) AddRun(steps, ev, run);
                while (owners.Count < steps.Count) owners.Add(cue);
            }
            if (HandsTheTurnOver(ev)) steps.Add(new EffectStep(EffectId.EnemyTurnBanner, 1));
            // §5.4 順 0 / §5.9 順 1 (#499): a trait that fires before the first face is shown as the card
            // is released, beside the card's flight, so the release holds nothing of its own.
            if (ev.Kind == DepictionEventKind.PlayCard && !ev.Technique && steps.Count > 1 && steps[1].Id == EffectId.TraitFire)
            {
                steps[0] = new EffectStep(EffectId.CardRelease, 1, leadMs: 0f);
            }
            if (ev.Kind == DepictionEventKind.TurnStart) PlayRowsTogether(steps, owners);
            return steps;
        }

        /// <summary>
        /// §5.1 (#832): 順 4 (the stances' turn-start Guard) starts with 順 3 (the recovery pips), and 順 5
        /// (the status ticks) with 順 6 (the deal). Each pair's beats but the last start at once (lead 0),
        /// and the last joins them, so the pair ends with its longest beat instead of their sum.
        /// </summary>
        private static void PlayRowsTogether(List<EffectStep> steps, List<Cue> owners)
        {
            int first = owners.FindIndex(IsRecoveryOrStanceGuard);
            if (first >= 0)
            {
                int end = first;
                while (end < steps.Count && IsRecoveryOrStanceGuard(owners[end])) end++;
                bool guards = false;
                for (int k = first; k < end; k++) guards |= owners[k].Kind == CueKind.GuardGain;
                if (guards && end - first >= 2)
                {
                    // Every stance lights at once (§5.1 順 4 一斉に), so the Guard pops start together too.
                    for (int k = first; k < end - 1; k++) steps[k] = Together(steps[k]);
                    steps[end - 1] = Joining(steps[end - 1]);
                }
            }

            int deal = owners.FindIndex(c => c != null && c.Kind == CueKind.DrawHand);
            if (deal < 0) return; // 出血 took the last HP (§5.1 順 5): nothing is dealt for the ticks to play beside
            int ticks = deal;
            while (ticks > 0 && IsTurnStartTick(owners[ticks - 1])) ticks--;
            if (ticks == deal) return;
            for (int k = ticks; k < deal; k++)
            {
                // Two HP changes (再生 and 出血) drain the same bar under the same figure's number, so each
                // but the last keeps its whole wait; the chips are each their own and start together.
                bool anotherHpLater = false;
                if (owners[k].Kind == CueKind.HpChange)
                {
                    for (int j = k + 1; j < deal; j++) anotherHpLater |= owners[j].Kind == CueKind.HpChange;
                }
                if (!anotherHpLater) steps[k] = Together(steps[k]);
            }
            int lastOfDeal = owners.FindLastIndex(c => ReferenceEquals(c, owners[deal]));
            steps[lastOfDeal] = Joining(steps[lastOfDeal]);
        }

        private static bool IsRecoveryOrStanceGuard(Cue cue) =>
            cue != null && cue.Target == UnitSide.Player
            && ((cue.Kind == CueKind.StaminaChange && cue.Amount > 0) || cue.Kind == CueKind.GuardGain);

        private static bool IsTurnStartTick(Cue cue) =>
            cue != null && (cue.Kind == CueKind.HpChange || cue.Kind == CueKind.StatusChange);

        private static EffectStep Together(EffectStep step) => new EffectStep(step.Id, step.Count, 0f, turnStartRow: true);

        private static EffectStep Joining(EffectStep step) => new EffectStep(step.Id, step.Count, joinsLeads: true, turnStartRow: true);

        /// <summary>The blows of a technique that cuts several times or reaches several enemies: one step in, the cuts, one drain and one step back.</summary>
        private static void AddRun(List<EffectStep> steps, DepictionEvent ev, CutRun run)
        {
            steps.Add(new EffectStep(EffectId.AttackLunge, 1));
            steps.Add(new EffectStep(EffectId.StrikeShape, 1));
            steps.Add(new EffectStep(EffectStrength.IsStrong(run.Swings[0].Intensity) ? EffectId.HitStopStrong : EffectId.HitStop, 1));
            if (run.Several) steps.Add(new EffectStep(EffectId.CutRun, 1, run.WholeMs));
            bool movesOn = MoveFollows(ev, run.Last);
            steps.Add(new EffectStep(EffectId.HpDrain, 1, movesOn ? NextFaceLeadMs : (float?)null));
            if (!movesOn) steps.Add(new EffectStep(EffectId.AttackReturn, 1));
        }

        private static void AddSteps(List<EffectStep> steps, DepictionEvent ev, Cue cue)
        {
            switch (cue.Kind)
            {
                // Both hand cues carry how many cards move: the ones drawn, the ones thrown away. No card
                // moving is no beat at all, as on screen (#495).
                case CueKind.DrawHand:
                    // §3.14 / §5.1 順 6 (#455): a draw that ran the pile out holds 200 for the discard pile
                    // to slide onto it. The slide plays in the middle of the draw, once the old pile is
                    // empty (DrawCardStartMs), and the draw is 260 + (n − 1) × 60 + 200, as §5.1 counts it.
                    if (cue.Amount > 0 && cue.RebuildAfter >= 0) steps.Add(new EffectStep(EffectId.PileRebuild, 1));
                    if (cue.Amount > 0) steps.Add(new EffectStep(EffectId.CardDraw, cue.Amount));
                    break;
                case CueKind.DiscardHand:
                    if (cue.Amount > 0) steps.Add(new EffectStep(EffectId.HandDiscard, cue.Amount));
                    break;
                case CueKind.StaminaChange:
                    // A gain lights its pips one by one; a spend pops beside the card's beats.
                    if (cue.Amount > 0) steps.Add(new EffectStep(EffectId.StaminaRecover, cue.Amount));
                    break;
                case CueKind.OmenShow:
                    steps.Add(new EffectStep(EffectId.OmenShow, 1));
                    break;
                case CueKind.TraitFire:
                    steps.Add(new EffectStep(EffectId.TraitFire, 1));
                    break;
                case CueKind.Slash:
                {
                    // A slash with no settled HP is the swing alone: the GuardBlock / Hit cues carry the rest.
                    bool byPlayer = AttackerOf(cue) == UnitSide.Player;
                    if (cue.Burst)
                    {
                        steps.Add(new EffectStep(EffectId.StrikeShape, 1));
                        steps.Add(new EffectStep(EffectId.HpDrain, 1));
                        break;
                    }
                    steps.Add(new EffectStep(byPlayer ? EffectId.AttackLunge : EffectId.EnemyLunge, 1));
                    steps.Add(new EffectStep(EffectId.StrikeShape, 1));
                    steps.Add(new EffectStep(EffectStrength.IsStrong(cue.Intensity) ? EffectId.HitStopStrong : EffectId.HitStop, 1));
                    if (cue.HpAfter != Cue.Unchanged)
                    {
                        if (byPlayer && MoveFollows(ev, cue)) steps.Add(new EffectStep(EffectId.HpDrain, 1, NextFaceLeadMs));
                        else
                        {
                            steps.Add(new EffectStep(EffectId.HpDrain, 1));
                            if (byPlayer) steps.Add(new EffectStep(EffectId.AttackReturn, 1));
                        }
                    }
                    break;
                }
                case CueKind.GuardGain:
                    steps.Add(new EffectStep(EffectId.GuardGain, 1));
                    break;
                case CueKind.RangeSwitch:
                    // §5.7 順 1〜2 (#586): on the floor, 160 a cell, then the gap number is counted again
                    // for 150. Every source draws the floor (#577): CellsOf stops on a move without one.
                    steps.Add(new EffectStep(EffectId.FloorMove, CellsOf(cue)));
                    steps.Add(new EffectStep(EffectId.GapRecount, 1));
                    break;
                case CueKind.StanceCue:
                    // §5.13 順 1-2 (#501): the pips 1-3 glow (構え's 息), then the shield and "+3".
                    steps.Add(new EffectStep(EffectId.ReservePips, 1));
                    steps.Add(new EffectStep(EffectId.StanceCue, 1));
                    break;
                case CueKind.EnemyWindup:
                    steps.Add(new EffectStep(EffectId.EnemyMotion, 1));
                    break;
                case CueKind.SideBonusMiss:
                    steps.Add(new EffectStep(EffectId.SideBonusMiss, 1));
                    break;
                case CueKind.GuardBlock:
                {
                    bool hpNext = FloatNumberSpec.GuardPairsWithHp(ev.Cues, ev.Cues.IndexOf(cue));
                    steps.Add(new EffectStep(EffectId.GuardBlock, 1, hpNext ? 0f : (float?)null, guardBesideHp: hpNext));
                    break;
                }
                case CueKind.Hit:
                {
                    // The player's blow Guard took part of: a move right after it starts on the number too.
                    // So does the enemy's own move after its blow on the player (#587).
                    bool enemyMoves = EnemyMoveFollows(ev, cue);
                    bool movesOn = (cue.Target == UnitSide.Enemy && MoveFollows(ev, cue)) || enemyMoves;
                    steps.Add(new EffectStep(EffectId.HpDrain, 1, movesOn ? NextFaceLeadMs : (float?)null));
                    if (cue.Target == UnitSide.Player)
                    {
                        // The blow on the player is the enemy's own: its omen is spent and it draws back.
                        // With its own move next, the omen fades beside the move and there is no return (#587).
                        steps.Add(new EffectStep(EffectId.OmenSpend, 1, enemyMoves ? 0f : (float?)null));
                        if (!enemyMoves) steps.Add(new EffectStep(EffectId.EnemyReturn, 1));
                    }
                    break;
                }
                case CueKind.StatusChange:
                    steps.Add(new EffectStep(StatusBeat.Of(cue), 1));
                    break;
                case CueKind.HpChange:
                    // The number rises beside it; the bar is what is waited for (#188).
                    steps.Add(new EffectStep(EffectId.HpDrain, 1, RisesBeside(ev, cue) ? 0f : (float?)null));
                    break;
                case CueKind.Defeat:
                    steps.Add(new EffectStep(EffectId.Defeat, 1));
                    break;
                case CueKind.GuardReset:
                    break; // settles with the frame
                default:
                    throw new ArgumentOutOfRangeException(nameof(cue), cue.Kind, "No effect is planned for this cue.");
            }
        }

        /// <summary>
        /// The time the event waits on its effects with these switches: the waits one after another,
        /// except that a step that joins (§5.1, #832) holds until the steps with a lead before it have
        /// played out, so rows played together count as their longest beat.
        /// </summary>
        public static float BlockingMs(DepictionEvent ev, EffectSwitches switches)
        {
            if (switches == null) throw new ArgumentNullException(nameof(switches));
            float ms = 0f;
            float besideEndsAt = 0f;
            foreach (EffectStep step in StepsOf(ev))
            {
                if (Leads(step, switches)) besideEndsAt = Math.Max(besideEndsAt, ms + switches.WaitMs(step.Id, step.Count));
                ms += WaitMs(step, switches);
                if (Joins(step, switches))
                {
                    ms = Math.Max(ms, besideEndsAt);
                    besideEndsAt = 0f;
                }
            }
            return ms;
        }

        /// <summary>
        /// The time the screen really waits on the event's effects at this battle speed (#348). For the
        /// measurement only: the View never rescales a length, it hands UiTween the written ms and
        /// UiTween.Speed (BattleSpeed.TweenSpeed) stretches them by the same factor.
        /// </summary>
        public static float BlockingMs(DepictionEvent ev, EffectSwitches switches, BattleSpeedStep speed) =>
            BattleSpeed.WallMs(BlockingMs(ev, switches), speed);
    }

    /// <summary>
    /// What played, when and for how long (#78 reads it). The clock is injected, so the View passes
    /// the unscaled game time and a test passes its own. A switched-off effect is recorded as skipped
    /// with 0 s, so the measurement can tell "off" from "never happened".
    /// </summary>
    public sealed class EffectTrace
    {
        public sealed class Entry
        {
            public EffectId Id;
            public int EventOrder;
            public double StartSeconds;
            public double Seconds;
            public float NominalMs;
            public bool Skipped;
            public bool Finished;
        }

        private readonly Func<double> _clock;
        private readonly List<Entry> _entries = new List<Entry>();

        public EffectTrace(Func<double> clock)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        public IReadOnlyList<Entry> Entries => _entries;

        /// <summary>
        /// The battle speed in force when <see cref="Begin"/> records an effect's nominal length (#348),
        /// so the nominal and the measured length are read on the same clock.
        /// </summary>
        public BattleSpeedStep Speed { get; set; } = BattleSpeed.Default;

        /// <summary>Starts timing one effect; hand the returned number to <see cref="End"/>.</summary>
        public int Begin(EffectId id, int eventOrder, int count = 1)
        {
            _entries.Add(new Entry
            {
                Id = id,
                EventOrder = eventOrder,
                StartSeconds = _clock(),
                NominalMs = BattleSpeed.WallMs(EffectCatalog.Of(id).TotalMs(count), Speed),
            });
            return _entries.Count - 1;
        }

        public void End(int handle)
        {
            if (handle < 0 || handle >= _entries.Count) throw new ArgumentOutOfRangeException(nameof(handle));
            Entry entry = _entries[handle];
            if (entry.Finished) return;
            entry.Seconds = _clock() - entry.StartSeconds;
            entry.Finished = true;
        }

        public void Skip(EffectId id, int eventOrder)
        {
            _entries.Add(new Entry { Id = id, EventOrder = eventOrder, StartSeconds = _clock(), Skipped = true, Finished = true });
        }

        /// <summary>One line per effect: id, event, start, measured ms, nominal ms, skipped.</summary>
        public string ToCsv()
        {
            var sb = new StringBuilder("effect,event,start_s,measured_ms,nominal_ms,skipped\n");
            foreach (Entry e in _entries)
            {
                sb.Append(e.Id).Append(',')
                  .Append(e.EventOrder.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(e.StartSeconds.ToString("0.000", CultureInfo.InvariantCulture)).Append(',')
                  .Append((e.Seconds * 1000.0).ToString("0", CultureInfo.InvariantCulture)).Append(',')
                  .Append(e.NominalMs.ToString("0", CultureInfo.InvariantCulture)).Append(',')
                  .Append(e.Skipped ? "1" : "0").Append('\n');
            }
            return sb.ToString();
        }
    }
}
