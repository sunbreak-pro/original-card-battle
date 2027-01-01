// The words of the command battle: what each technique and chain does, and the stances. Written by hand beside the numbers of
// CommandCatalog (the prototype's own sentences); CommandTextTests holds the two together.
using System;
using System.Collections.Generic;
using System.Linq;
using CommandCore;

namespace Depiction.Bridge
{
    public static class CommandText
    {
        private static readonly string[] TierWords = { "", "派生技", "奥義", "秘技", "神技" };

        /// <summary>By technique id: what it does, and what it gives while its 光る条件 holds ("" for none).</summary>
        private static readonly IReadOnlyDictionary<string, (string Does, string Lit)> Techniques = new Dictionary<string, (string, string)>(StringComparer.Ordinal)
        {
            ["kesa"] = ("1 マス踏み込んで斬る。8 ダメージ", "移動した直後なら +4"),
            ["over"] = ("7 ダメージ（2 連撃）", "相手が攻撃してこないなら +7"),
            ["rise"] = ("6 ダメージ（2 連撃）。斬ったあと 1 マス下がる", "隣（間合い 0）からなら +3"),
            ["sweep"] = ("届く敵すべてに 6 ダメージ（3 連撃）", "2 体以上に届くなら +3"),
            ["thrust"] = ("6 ダメージ", "間合いがちょうど 2 なら +5"),
            ["pommel"] = ("11 ダメージ。1 マス押す", "自分の Guard が 6 以上なら +5"),
            ["throw"] = ("6 ダメージ（3 連撃）", "間合い 3 以上なら +3"),
            ["trip"] = ("3 ダメージ（2 連撃）。ひび 1、移動を止める", "相手が動こうとしているなら +5"),
            ["iron"] = ("Guard 8", "攻撃が届く予兆なら +3"),
            ["parry"] = ("Guard 4。次に攻撃を受けたら 7 返す", "攻撃が届く予兆なら、返しが +4"),
            ["deflect"] = ("Guard 5。相手の次の攻撃を -3", "隣（間合い 0）なら Guard +3"),
            ["walk"] = ("Guard 5。前へ 1 マス", "間合い 2 以上からなら Guard +3"),
            ["yield"] = ("Guard 5。後ろへ 1 マス", "間合い 1 以下からなら Guard +3"),
            ["knot"] = ("Guard 3。先に使った技 1 つにつき +3（最大 +9）", "先に 3 つ使うと最大になる"),
            ["focus"] = ("次の攻撃が +5", ""),
            ["shadow"] = ("前へ 3 マス。Guard 2", "間合い 3 以上からなら Guard +4"),
            ["leap"] = ("後ろへ 3 マス。Guard 2", "隣（間合い 0）からなら Guard +4"),
            ["breath"] = ("次のターンのスタミナ回復 +1", "間合い 2 以上なら Guard +4"),
            ["remain"] = ("後ろへ 1 マス。次の攻撃が +2。Guard 2", "間合い 1 以下からなら Guard +3"),
            ["sew"] = ("相手を影縫いにする（次の番、攻撃の届く間合いが 1 短くなり、動けない）。Guard 2", "攻撃が届く予兆なら Guard +3"),
            ["veil"] = ("Guard 4", "移動した直後なら +5"),
            ["duck"] = ("Guard 3。前へ 2 マス", "攻撃が届く予兆なら +3"),
            ["brush"] = ("9 ダメージ。Guard 4", "攻撃が届く予兆なら Guard +3"),
            ["brace"] = ("Guard 4。次の攻撃が +3", "攻撃が届く予兆なら Guard +3"),
            ["draw"] = ("相手を 3 マス引き寄せる。Guard 3", "間合い 2 以上からなら Guard +3"),
            ["root"] = ("いまの Guard の半分を、次の攻撃に足す（+12 まで）。Guard は減らない", "自分の Guard が 12 以上"),
            ["skip"] = ("離れた敵すべてに 5 ダメージ（4 連撃）", "間合い 3 以上なら +3"),
            ["ford"] = ("間合いが 4 になるように、3 マスまで動く。Guard 3", "攻撃が届く予兆なら Guard +3"),
            ["still"] = ("流れを 1 ためる。Guard 4", "間合い 2 以上なら Guard +3"),
            ["divert"] = ("Guard 5。相手を 1 マス押す", "隣（間合い 0）なら Guard +3"),
            ["calm"] = ("Guard 7", "間合い 2 以上なら +4"),
            ["step"] = ("前へ 1 マス。次の攻撃が +3", "間合い 2 以上からなら さらに +3"),
            ["kindle"] = ("HP を 1 使い、次の攻撃が +10", "相手にひびがあるなら HP を使わない"),
            ["close"] = ("Guard 5。前へ 1 マス。相手にひび 1", "間合い 2 以上からなら Guard +3"),
            ["press"] = ("Guard 7", "相手にひびがあるなら +5"),
            ["flurry"] = ("5 ダメージ（3 連撃）", "残像があるなら +4"),
            ["fang"] = ("3 マスまで踏み込んで突く。6 ダメージ（2 連撃）", "間合い 3 以上からなら +3"),
            ["haze"] = ("Guard 3。後ろへ 2 マス", "攻撃が届く予兆なら Guard +3"),
            ["drop"] = ("13 ダメージ", "Guard で受けた力が 10 以上なら +5"),
            ["rain"] = ("6 ダメージ（6 連撃）", "相手にしずくが 4 個以上あるなら +3"),
            ["float"] = ("後ろへ 1 マス。流れを 1 ためる。Guard 2", "攻撃が届く予兆なら Guard +3"),
            ["eddy"] = ("Guard 5。相手の移動を止める", "間合い 2 以上なら Guard +3"),
            ["spark"] = ("5 ダメージ（3 連撃）", "次の攻撃の強化が 10 以上なら +4"),
            ["scorch"] = ("相手にひび 2。Guard 2", "隣（間合い 0）なら Guard +4"),
            ["ember"] = ("Guard 5。次の攻撃が +3", "攻撃が届く予兆なら Guard +3"),
            ["c_shadow"] = ("9 ダメージ（2 連撃）。相手の Guard を無視する", ""),
            ["c_swallow"] = ("9 ダメージ（2 連撃）。1 マス下がる", ""),
            ["c_split"] = ("11 ダメージ。先に相手の Guard を割る。ひび 1", ""),
            ["c_crush"] = ("11 ダメージ。ひび 2", ""),
            ["c_flash"] = ("10 ダメージ（4 連撃）", ""),
            ["c_after"] = ("14 ダメージ。Guard 3", ""),
            ["c_hilt"] = ("15 ダメージ。2 マス押し、次の攻撃を -5", ""),
            ["c_retreat"] = ("8 ダメージ（5 連撃）。相手の移動を止める", ""),
            ["c_whirl"] = ("近くの敵すべてに 6 ダメージ（2 連撃）。1 マス押す", ""),
            ["c_three"] = ("10 ダメージ", ""),
            ["c_arc"] = ("6 ダメージ（2 連撃）", "相手に Guard があれば +5"),
            ["c_toss"] = ("14 ダメージ。次の攻撃を -4、移動を止める。1 マス下がる", ""),
            ["c_pierce"] = ("13 ダメージ。相手の Guard を無視する", ""),
            ["c_oni"] = ("13 ダメージ", ""),
        };

        private static readonly IReadOnlyDictionary<string, string> Chains = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["c_shadow"] = "9 ダメージ（2 連撃）。相手の Guard を無視する",
            ["c_swallow"] = "9 ダメージ（2 連撃）。1 マス下がる",
            ["c_split"] = "11 ダメージ。大上段の前に、相手の Guard を割る。ひび 1",
            ["c_crush"] = "11 ダメージ。ひび 2",
            ["c_flash"] = "14 ダメージ（4 連撃）",
            ["c_after"] = "14 ダメージ。Guard 3",
            ["c_hilt"] = "15 ダメージ。2 マス押し、次の攻撃を -5",
            ["c_retreat"] = "8 ダメージ（5 連撃）。相手の移動を止める",
            ["c_whirl"] = "近くの敵すべてに 6 ダメージ（2 連撃）。1 マス押す",
            ["c_three"] = "18 ダメージ。相手の次の行動を 1 つ止める",
            ["c_arc"] = "6 ダメージ（2 連撃）。相手に Guard があれば +5。下がらずにその場に残る",
            ["c_moon"] = "11 ダメージ。相手の Guard を無視する",
            ["c_toss"] = "14 ダメージ。次の攻撃を -4、移動を止める",
            ["c_pierce"] = "13 ダメージ。相手の Guard を無視する",
            ["c_oni"] = "13 ダメージ",
            ["g_eclipse"] = "10 ダメージ（2 連撃）。相手の Guard を無視する",
            ["g_hien"] = "16 ダメージ（7 連撃）。相手の移動を止める",
            ["g_fall"] = "14 ダメージ（3 連撃）。次の攻撃を -6",
            ["g_storm"] = "近くの敵すべてに 12 ダメージ（4 連撃）",
            ["g_heaven"] = "16 ダメージ",
            ["g_sakuya"] = "敵すべてに 22 ダメージ（5 連撃）。相手の Guard を無視する",
            ["g_ebb"] = "12 ダメージ（6 連撃）。Guard 6",
            ["g_mirror"] = "22 ダメージ（10 連撃）。相手の次の行動を 1 つ止める",
            ["g_crag"] = "16 ダメージ。次の攻撃を -5",
            ["g_fudo"] = "14 ダメージ。Guard 12",
            ["g_kongo"] = "40 ダメージ。相手の Guard を無視する。Guard 12",
            ["g_blaze"] = "近くの敵すべてに 10 ダメージ。ひび 2",
            ["g_sun"] = "22 ダメージ（3 連撃）",
        };

        private static readonly IReadOnlyDictionary<CommandStance, (string Name, string Does)> Stances = new Dictionary<CommandStance, (string, string)>
        {
            [CommandStance.Water] = ("水の構え", "間合い 2 以上で始まるターンに、スタミナの回復 +1、流れが 1 たまる（最大 3）。流れ 1 つにつき、ターンの始めに Guard +5、間合い 2 以上からの攻撃が 1 撃ごとに +1。1 撃当てるたびに相手に「しずく」が付き、7 個で弾けて 15 ダメージ"),
            [CommandStance.IronWall] = ("鉄壁の構え", "各ターンの最初のガードに Guard +4。Guard で受けた分の半分を、次の攻撃に足す（最大 +25）。押されても 1 マスで踏みとどまる。攻撃を Guard で受け切ると、相手に「刃こぼれ」が付く（攻撃 -3、3 回まで。戦いの間ずっと続く）"),
            [CommandStance.Shifting] = ("変幻の構え", "敵の攻撃を間合いで外すたびに「残像」が付く（最大 3）。次のターンの攻撃は、残像 1 つにつき、1 撃ごとに +3"),
            [CommandStance.Moon] = ("烈火の構え", "スタミナを 1 以上残してターンを終えると、次の攻撃が +5。「次の攻撃」の強化が、消えずに重なる（最大 +24）"),
        };

        private static readonly IReadOnlyDictionary<string, string> Feats = new Dictionary<string, string>
        {
            ["kesa"] = "移動した直後の攻撃で、敵を倒す",
            ["thrust"] = $"1 つの技で、敵 1 体の HP を {CommandFeats.ThrustHp} 以上減らす",
            ["breath"] = $"1 つの戦いで {CommandFeats.BreathTurns} 回、スタミナを使い切ってターンを終える",
            ["yield"] = $"1 つの戦いで {CommandFeats.YieldMisses} 回、敵の攻撃を間合いで外す",
            ["knot"] = $"1 ターンに {CommandFeats.KnotTechniques} つの技を使う",
        };

        /// <summary>What to do in a fight to find the common techniques still lacking (command_battle_v1 §7.3). The screen never says which one it gives.</summary>
        public static IReadOnlyList<string> FeatsLeft(IReadOnlyCollection<string> found) =>
            LineageCatalog.Common.Where(id => !found.Contains(id)).Select(id => Feats[id]).ToList();

        public static string Of(string commandId) => Techniques[commandId].Does;

        /// <summary>The same words with the numbers that grow with use as they stand at <paramref name="rank"/> (command_battle_v1 §6.2).</summary>
        public static string Of(string commandId, int rank)
        {
            string does = Of(commandId);
            if (rank <= 0) return does;
            CommandDef def = CommandCatalog.Get(commandId);
            int grown = rank * CommandRules.RankAdd;
            string Grow(string text, int number, string before, string after, int add) =>
                number > 0 ? text.Replace(before + number + after, before + (number + add) + after) : text;
            does = Grow(does, def.Power, "", " ダメージ", grown);
            if (def.ChainId == null) does = Grow(does, def.Guard ?? 0, "Guard ", "", grown);
            does = Grow(does, def.Focus, "次の攻撃が +", "", grown);
            does = Grow(does, def.Riposte, "受けたら ", " 返す", grown);
            return Grow(does, def.Dulls, "次の攻撃を -", "", rank);
        }
        public static string LitOf(string commandId) => Techniques[commandId].Lit;
        public static string OfChain(string chainId) => Chains[chainId];
        public static string StanceName(CommandStance stance) => Stances.TryGetValue(stance, out var s) ? s.Name : "";
        public static string StanceText(CommandStance stance) => Stances.TryGetValue(stance, out var s) ? s.Does : "";

        /// <summary>command_battle_v1 §4: 1 for a chain of techniques, one more than the highest chain it is made of otherwise.</summary>
        public static int TierOf(ChainDef chain)
        {
            int below = 0;
            foreach (string part in chain.Parts)
                if (ChainCatalog.IsChain(part)) below = Math.Max(below, TierOf(ChainCatalog.Get(part)));
            return below + 1;
        }

        public static string TierWord(int tier) => TierWords[tier];

        /// <summary>A technique's or a chain's name, for the line that says what a chain was made of.</summary>
        public static string NameOf(string id) => ChainCatalog.IsChain(id) ? ChainCatalog.Get(id).Name : CommandCatalog.Get(id).Name;
    }
}
