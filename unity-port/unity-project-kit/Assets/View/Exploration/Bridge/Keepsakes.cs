// 強敵の戦利品 (command_battle_v1.md §6.1): what a beaten 精鋭 leaves, which works by itself until this run ends. The kinds, the
// names and the numbers are Claude's proposal (Koudai-san asked for one reward more on 2027-01-02, and named none).
using System;
using System.Collections.Generic;
using System.Linq;
using CommandCore;

namespace Exploration.Bridge
{
    /// <summary>The four fight numbers add to the same ones of the stone's 戦意 (CAMP_FACILITIES_DESIGN.md §7).</summary>
    public sealed class Keepsake
    {
        internal Keepsake(string id, string name, string text, int startGuard = 0, int firstBlow = 0, int startStamina = 0, int winHeal = 0, int winLight = 0)
        {
            Id = id;
            Name = name;
            Text = text;
            StartGuard = startGuard;
            FirstBlow = firstBlow;
            StartStamina = startStamina;
            WinHeal = winHeal;
            WinLight = winLight;
        }

        public string Id { get; }
        public string Name { get; }
        public string Text { get; }
        public int StartGuard { get; }
        public int FirstBlow { get; }
        public int StartStamina { get; }
        public int WinHeal { get; }
        public int WinLight { get; }
    }

    public static class Keepsakes
    {
        /// <summary>A company met again leaves the same one, and it counts again.</summary>
        private static readonly IReadOnlyDictionary<string, Keepsake> ByCompany = new Dictionary<string, Keepsake>(StringComparer.Ordinal)
        {
            [Key("polearm_warped", "forest_piper")] = new Keepsake("keepsake_spear", "折れた穂先", "戦いごとに、最初の攻撃の威力 +6。", firstBlow: 6),
            [Key("shadow_hound", "forest_piper")] = new Keepsake("keepsake_fang", "走竜の牙", "戦いを、スタミナ 1 多く始める。", startStamina: 1),
            [Key("twig_imp", "forest_slime")] = new Keepsake("keepsake_crown", "スライムの冠", "戦いに勝つたび、HP が 4 回復する。", winHeal: 4),
            [Key("twig_imp", "twig_imp", "mushroom_folk")] = new Keepsake("keepsake_cap", "大きな茸の傘", "戦いを、Guard 6 で始める。", startGuard: 6),
            [Key("snare_bloom", "forest_piper")] = new Keepsake("keepsake_seed", "大きな花の種", "戦いに勝つたび、HP が 4 回復する。", winHeal: 4),
            [Key("twig_imp", "twig_imp", "great_moth")] = new Keepsake("keepsake_wing", "大きな蛾の羽", "戦いに勝つたび、灯が 1 増える。", winLight: 1),
            [Key("twig_imp", "crossbow_hunter")] = new Keepsake("keepsake_string", "弩の弦", "戦いごとに、最初の攻撃の威力 +6。", firstBlow: 6),
        };

        private static readonly Keepsake Nameless = new Keepsake("keepsake_claw", "折れた爪", "戦いを、Guard 6 で始める。", startGuard: 6);

        public static IReadOnlyList<Keepsake> All { get; } = ByCompany.Values.Append(Nameless).ToArray();

        public static Keepsake Of(IEnumerable<string> enemyIds) => ByCompany.TryGetValue(Key(enemyIds.ToArray()), out Keepsake own) ? own : Nameless;

        public static BattleBoons With(BattleBoons stone, IReadOnlyCollection<Keepsake> held, int guard = 0) => held.Count == 0 && guard == 0 ? stone
            : new BattleBoons((stone?.Guard ?? 0) + guard + held.Sum(k => k.StartGuard), (stone?.FirstBlow ?? 0) + held.Sum(k => k.FirstBlow), (stone?.Stamina ?? 0) + held.Sum(k => k.StartStamina));

        private static string Key(params string[] ids) => string.Join("+", ids.OrderBy(id => id, StringComparer.Ordinal));
    }
}
