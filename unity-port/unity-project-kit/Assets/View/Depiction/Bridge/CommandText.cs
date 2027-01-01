// The words of the command battle: what each technique and chain does, and the stances. Written by hand beside the numbers of
// CommandCatalog (the prototype's own sentences); CommandTextTests holds the two together.
using System;
using System.Collections.Generic;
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
            ["over"] = ("7 ダメージ", "相手が攻撃してこないなら +7"),
            ["rise"] = ("6 ダメージ。斬ったあと 1 マス下がる", "隣（間合い 0）からなら +3"),
            ["sweep"] = ("届く敵すべてに 6 ダメージ", "2 体以上に届くなら +4"),
            ["thrust"] = ("6 ダメージ", "間合いがちょうど 2 なら +5"),
            ["pommel"] = ("5 ダメージ。1 マス押す", "自分の Guard が 6 以上なら +5"),
            ["throw"] = ("4 ダメージ", "間合い 3 以上なら +3"),
            ["trip"] = ("3 ダメージ。次の攻撃を -2、移動を止める", "相手が動こうとしているなら +5"),
            ["iron"] = ("Guard 8", "攻撃が届く予兆なら +3"),
            ["parry"] = ("Guard 4。次に攻撃を受けたら 7 返す", "攻撃が届く予兆なら、返しが +4"),
            ["deflect"] = ("Guard 5。相手の次の攻撃を -3", "隣（間合い 0）なら Guard +3"),
            ["walk"] = ("Guard 5。前へ 1 マス", "間合い 2 以上からなら Guard +3"),
            ["yield"] = ("Guard 5。後ろへ 1 マス", "間合い 1 以下からなら Guard +3"),
            ["knot"] = ("Guard 3。このターンに先に使った技 1 つにつき +3（最大 +9）", "先に 3 つ使うと最大になる"),
            ["focus"] = ("次の攻撃が +5", "相手が攻撃してこないなら さらに +3"),
            ["shadow"] = ("前へ 2 マス。Guard 2", "間合い 3 以上からなら Guard +4"),
            ["leap"] = ("後ろへ 2 マス。Guard 2", "隣（間合い 0）からなら Guard +4"),
            ["breath"] = ("次のターンのスタミナ回復 +1", "間合い 2 以上なら Guard +4"),
            ["remain"] = ("後ろへ 1 マス。次の攻撃が +3", "間合い 1 以下からなら さらに +3"),
            ["veil"] = ("Guard 4", "移動した直後なら +5"),
            ["duck"] = ("Guard 3。前へ 2 マス", "攻撃が届く予兆なら +3"),
            ["brush"] = ("5 ダメージ。Guard 4", "攻撃が届く予兆なら Guard +3"),
            ["brace"] = ("Guard 4。次の攻撃が +3", "攻撃が届く予兆なら Guard +3"),
            ["draw"] = ("相手を 2 マス引き寄せる。Guard 3", "間合い 2 以上からなら Guard +3"),
            ["skip"] = ("離れた敵すべてに 4 ダメージ", "間合い 3 以上なら +3"),
            ["still"] = ("流れを 1 ためる。Guard 4", "間合い 2 以上なら Guard +3"),
            ["divert"] = ("Guard 5。相手を 1 マス押す", "隣（間合い 0）なら Guard +3"),
            ["calm"] = ("Guard 7", "間合い 2 以上なら +4"),
            ["step"] = ("前へ 1 マス。次の攻撃が +3", "間合い 2 以上からなら さらに +3"),
            ["kindle"] = ("HP を 1 使い、次の攻撃が +9", "相手が弱っているなら HP を使わない"),
            ["close"] = ("Guard 5。前へ 1 マス。相手の移動を止める", "間合い 2 以上からなら Guard +3"),
            ["press"] = ("Guard 7", "相手が弱っているなら +5"),
            ["c_shadow"] = ("9 ダメージ（2 連撃）。相手の Guard を無視する", ""),
            ["c_swallow"] = ("9 ダメージ（2 連撃）。1 マス下がる", ""),
            ["c_split"] = ("11 ダメージ。先に相手の Guard を割る", ""),
            ["c_crush"] = ("11 ダメージ。次の攻撃を -5", ""),
            ["c_flash"] = ("10 ダメージ", ""),
            ["c_after"] = ("9 ダメージ。Guard 3", ""),
            ["c_hilt"] = ("10 ダメージ。2 マス押し、次の攻撃を -5", ""),
            ["c_retreat"] = ("8 ダメージ（3 連撃）。相手の移動を止める", ""),
            ["c_whirl"] = ("近くの敵すべてに 6 ダメージ（2 連撃）。1 マス押す", ""),
            ["c_three"] = ("10 ダメージ", ""),
            ["c_arc"] = ("6 ダメージ", "相手に Guard があれば +5"),
            ["c_toss"] = ("9 ダメージ。次の攻撃を -4、移動を止める。1 マス下がる", ""),
            ["c_pierce"] = ("8 ダメージ。相手の Guard を無視する", ""),
            ["c_oni"] = ("13 ダメージ", ""),
        };

        private static readonly IReadOnlyDictionary<string, string> Chains = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["c_shadow"] = "9 ダメージ（2 連撃）。相手の Guard を無視する",
            ["c_swallow"] = "9 ダメージ（2 連撃）。1 マス下がる",
            ["c_split"] = "11 ダメージ。大上段の前に、相手の Guard を割る",
            ["c_crush"] = "11 ダメージ。次の攻撃を -5",
            ["c_flash"] = "14 ダメージ",
            ["c_after"] = "9 ダメージ。Guard 3",
            ["c_hilt"] = "10 ダメージ。2 マス押し、次の攻撃を -5",
            ["c_retreat"] = "8 ダメージ（3 連撃）。相手の移動を止める",
            ["c_whirl"] = "近くの敵すべてに 6 ダメージ（2 連撃）。1 マス押す",
            ["c_three"] = "18 ダメージ。相手の次の行動を 1 つ止める",
            ["c_arc"] = "6 ダメージ。相手に Guard があれば +5。下がらずにその場に残る",
            ["c_moon"] = "11 ダメージ。相手の Guard を無視する",
            ["c_toss"] = "9 ダメージ。次の攻撃を -4、移動を止める",
            ["c_pierce"] = "8 ダメージ。相手の Guard を無視する",
            ["c_oni"] = "13 ダメージ",
            ["g_eclipse"] = "10 ダメージ（2 連撃）。相手の Guard を無視する",
            ["g_hien"] = "16 ダメージ（3 連撃）。相手の移動を止める",
            ["g_fall"] = "14 ダメージ（3 連撃）。次の攻撃を -6",
            ["g_storm"] = "近くの敵すべてに 12 ダメージ（4 連撃）",
            ["g_heaven"] = "16 ダメージ",
            ["g_sakuya"] = "敵すべてに 22 ダメージ（5 連撃）。相手の Guard を無視する",
            ["g_ebb"] = "12 ダメージ（3 連撃）。Guard 6",
            ["g_mirror"] = "22 ダメージ（4 連撃）。相手の次の行動を 1 つ止める",
            ["g_crag"] = "16 ダメージ。次の攻撃を -5",
            ["g_fudo"] = "14 ダメージ。Guard 12",
            ["g_kongo"] = "40 ダメージ。相手の Guard を無視する。Guard 12",
            ["g_blaze"] = "近くの敵すべてに 10 ダメージ。次の攻撃を -5",
            ["g_sun"] = "22 ダメージ（3 連撃）",
        };

        private static readonly IReadOnlyDictionary<CommandStance, (string Name, string Does)> Stances = new Dictionary<CommandStance, (string, string)>
        {
            [CommandStance.Water] = ("水の構え", "間合い 2 以上で始まるターンに、スタミナの回復 +1、流れが 1 たまる（最大 3）。流れ 1 つにつき、ターンの始めに Guard +4、間合い 2 以上からの攻撃 +4"),
            [CommandStance.IronWall] = ("鉄壁の構え", "各ターンの最初のガードに Guard +6。Guard で受けた分を、次の攻撃に上乗せ（最大 +25）"),
            [CommandStance.Shifting] = ("変幻の構え", "移動するたびに、次の攻撃 +4（1 ターンに +8 まで）。連撃なら 1 撃ごとに乗る"),
            [CommandStance.Moon] = ("烈火の構え", "弱った敵（威圧・鈍足）への技の攻撃 +5。つないで出した派生技と奥義は威力 1.75 倍"),
        };

        public static string Of(string commandId) => Techniques[commandId].Does;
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
