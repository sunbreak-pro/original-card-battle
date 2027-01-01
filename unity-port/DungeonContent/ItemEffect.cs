using System;

namespace DungeonContent
{
    /// <summary>
    /// What a carried item does. Every value here is something the 80% build can already
    /// honour: nothing depends on hidden rooms, shortcuts or traps, which are postponed
    /// (dungeon_exploration_v4.md §2.2), and nothing touches the frozen armour economy.
    /// </summary>
    public enum ItemEffect
    {
        /// <summary>The first day of every layer is LayerClock.LongerFirstDay moves longer (日読みの砂, tools_and_consumables_v4.md §2.4).</summary>
        EntryDayFree,

        /// <summary>A life that comes back alive hands over to the next heir in 1 day instead of 3 (帰り道の糸, §2.4).</summary>
        ShortHandover,

        /// <summary>The next new node costs no day (早駆けの丸薬, §3).</summary>
        NextStepFree,

        /// <summary>Lets the player pick which enemy a 情報収集 node raises to disclosure 2.</summary>
        ChooseSurveyTarget,

        /// <summary>Raises what 階層間の休憩 gives back, in points of the HP maximum.</summary>
        InterludeHeal,

        /// <summary>Restores HP, as a share of the maximum.</summary>
        HealHp,

        /// <summary>Raises max stamina for the rest of the life. Shares the −4..+10 range of the temporary changes.</summary>
        MaxStamina,

        /// <summary>Refills current stamina.</summary>
        RefillStamina,

        /// <summary>Moves to any unresolved node of the current layer. Still costs one day.</summary>
        Teleport,

        /// <summary>
        /// Moves the player's starting cell back by Amount, widening the opening gap from the
        /// default 3 (seven_layers_v4.md §2.4). The field keeps its width.
        /// </summary>
        WiderStart,

        /// <summary>Adds stamina at the start of a battle.</summary>
        OpeningStamina,

        /// <summary>Grants Guard once per battle, the first time it would matter.</summary>
        OpeningGuard,

        /// <summary>Holds a boss's own state one stack lower than it would otherwise sit.</summary>
        BluntBossState,

        /// <summary>In a wood, straying becomes less likely by Amount percent (dungeon_exploration_v4.md §3.4).</summary>
        SteadyPace,

        /// <summary>In a wood, the next Amount new places are entered without straying.</summary>
        MarkTrail,

        /// <summary>Used in battle: the next Amount attacks hit harder (強化, battle_core_v4.md §9.2).</summary>
        Empower,

        /// <summary>Used in battle: 威圧 Amount on every enemy, whatever the gap (§9.2).</summary>
        DauntAll,

        /// <summary>Used in battle: a move of Amount cells, forward or back (§9.2).</summary>
        Stride,
    }

    /// <summary>Which core reads the effect. The slots are shared, the plumbing is not.</summary>
    public enum EffectSide
    {
        /// <summary>DungeonCore reads it: the calendar, nodes, the interlude.</summary>
        Exploration,

        /// <summary>BattleCore reads it: position, stamina, Guard, enemy states.</summary>
        Battle,
    }

    public static class ItemEffects
    {
        /// <summary>battle_core_v4.md §9.2: the stamina <see cref="ItemEffect.RefillStamina"/> gives inside a battle, where a full refill would be a second turn.</summary>
        public const int StaminaInBattle = 3;

        public static EffectSide Side(this ItemEffect effect) => effect switch
        {
            ItemEffect.EntryDayFree => EffectSide.Exploration,
            ItemEffect.ShortHandover => EffectSide.Exploration,
            ItemEffect.NextStepFree => EffectSide.Exploration,
            ItemEffect.ChooseSurveyTarget => EffectSide.Exploration,
            ItemEffect.InterludeHeal => EffectSide.Exploration,
            ItemEffect.HealHp => EffectSide.Exploration,
            ItemEffect.MaxStamina => EffectSide.Exploration,
            ItemEffect.RefillStamina => EffectSide.Exploration,
            ItemEffect.Teleport => EffectSide.Exploration,
            ItemEffect.SteadyPace => EffectSide.Exploration,
            ItemEffect.MarkTrail => EffectSide.Exploration,
            ItemEffect.WiderStart => EffectSide.Battle,
            ItemEffect.OpeningStamina => EffectSide.Battle,
            ItemEffect.OpeningGuard => EffectSide.Battle,
            ItemEffect.BluntBossState => EffectSide.Battle,
            ItemEffect.Empower => EffectSide.Battle,
            ItemEffect.DauntAll => EffectSide.Battle,
            ItemEffect.Stride => EffectSide.Battle,
            _ => throw new ArgumentOutOfRangeException(nameof(effect), effect, null),
        };

        /// <summary>
        /// What the effect does at <paramref name="amount"/>, short enough for one line of 出立's reading panel
        /// (DepartTableTests holds the length).
        /// </summary>
        public static string ToLine(this ItemEffect effect, int amount) => effect switch
        {
            ItemEffect.EntryDayFree => "各層の 1 日目の昼が 2 回分長い",
            ItemEffect.ShortHandover => "踏んだ場所へ戻っても時間がたたない",
            ItemEffect.NextStepFree => $"次の新しい場所 {amount} つで時間がたたない",
            ItemEffect.ChooseSurveyTarget => "情報収集の相手を自分で選ぶ",
            ItemEffect.InterludeHeal => $"階層間の休憩で戻る HP が {amount}% 増える",
            ItemEffect.HealHp => $"HP が最大の {amount}% 回復",
            ItemEffect.MaxStamina => $"最大スタミナが {amount} 増える",
            ItemEffect.RefillStamina => "スタミナが全回復",
            ItemEffect.Teleport => $"未踏のノードへ {amount} 度だけ跳ぶ",
            ItemEffect.SteadyPace => $"森で道をそれる見込みが {amount}% 減る",
            ItemEffect.MarkTrail => $"森で {amount} 回、道をそれずに進む",
            ItemEffect.WiderStart => $"開始の間合いが {amount} 広い",
            ItemEffect.OpeningStamina => $"開始のスタミナが {amount} 多い",
            ItemEffect.OpeningGuard => $"最初の 1 撃の前に Guard {amount}",
            ItemEffect.BluntBossState => $"ボス専用の状態が {amount} 弱く付く",
            ItemEffect.Empower => $"戦闘中、次の攻撃 {amount} 回が 1.5 倍",
            ItemEffect.DauntAll => $"戦闘中、敵全員に威圧 {amount}",
            ItemEffect.Stride => $"戦闘中、前か後ろへ {amount} マス動く",
            _ => throw new ArgumentOutOfRangeException(nameof(effect), effect, null),
        };

        /// <summary>
        /// What using the consumable inside a battle does (battle_core_v4.md §9.2), for the battle screen's slots; null
        /// when it acts on the map only.
        /// </summary>
        public static string? ToBattleLine(this ItemEffect effect, int amount) => effect switch
        {
            ItemEffect.HealHp => $"HP が最大の {amount}% 回復",
            ItemEffect.RefillStamina => $"スタミナが {StaminaInBattle} 戻る",
            ItemEffect.Empower => $"次の攻撃 {amount} 回の威力が 1.5 倍",
            ItemEffect.DauntAll => $"敵全員に威圧 {amount}（攻撃の威力が 3 下がる）",
            ItemEffect.Stride => $"前か後ろへ {amount} マス動く",
            _ => null,
        };

        /// <summary>Stable lowercase token, for saves and for the loadout screen's bindings.</summary>
        public static string ToToken(this ItemEffect effect) => effect switch
        {
            ItemEffect.EntryDayFree => "entry_day_free",
            ItemEffect.ShortHandover => "short_handover",
            ItemEffect.NextStepFree => "next_step_free",
            ItemEffect.ChooseSurveyTarget => "choose_survey_target",
            ItemEffect.InterludeHeal => "interlude_heal",
            ItemEffect.HealHp => "heal_hp",
            ItemEffect.MaxStamina => "max_stamina",
            ItemEffect.RefillStamina => "refill_stamina",
            ItemEffect.Teleport => "teleport",
            ItemEffect.SteadyPace => "steady_pace",
            ItemEffect.MarkTrail => "mark_trail",
            ItemEffect.WiderStart => "wider_start",
            ItemEffect.OpeningStamina => "opening_stamina",
            ItemEffect.OpeningGuard => "opening_guard",
            ItemEffect.BluntBossState => "blunt_boss_state",
            ItemEffect.Empower => "empower",
            ItemEffect.DauntAll => "daunt_all",
            ItemEffect.Stride => "stride",
            _ => throw new ArgumentOutOfRangeException(nameof(effect), effect, null),
        };
    }
}
