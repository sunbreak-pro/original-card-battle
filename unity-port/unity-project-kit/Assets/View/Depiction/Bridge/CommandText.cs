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
            ["kesa"] = ("1 マス踏み込んで斬る。8 ダメージ", "移動した直後ならダメージが 4 増える"),
            ["over"] = ("4 ダメージを 2 回（合計 8）", "相手が攻撃してこないなら 1 撃ごとに 3 増える"),
            ["rise"] = ("9 ダメージ。斬ったあと 1 マス下がる", "隣（間合い 0）からならダメージが 3 増える"),
            ["sweep"] = ("届く敵すべてに 4 ダメージを 3 回（合計 12）", "2 体以上に届くなら 1 撃ごとに 1 増える"),
            ["thrust"] = ("6 ダメージ", "間合いがちょうど 2 ならダメージが 5 増える"),
            ["pommel"] = ("11 ダメージ。1 マス押す", "自分の Guard が 6 以上ならダメージが 5 増える"),
            ["throw"] = ("2 ダメージを 3 回（合計 6）", "間合い 3 以上なら 1 撃ごとに 1 増える"),
            ["trip"] = ("2 ダメージを 2 回（合計 4）。ひび 1、移動を止める", "相手が動こうとしているなら 1 撃ごとに 2 増える"),
            ["iron"] = ("Guard 8", "攻撃が届く予兆なら Guard が 3 増える"),
            ["parry"] = ("Guard 4。次に攻撃を受けたら 7 返す", "攻撃が届く予兆なら、返しが 4 増える"),
            ["deflect"] = ("Guard 5。相手に威圧 3", "隣（間合い 0）なら Guard が 3 増える"),
            ["walk"] = ("Guard 5。前へ 1 マス", "間合い 2 以上からなら Guard が 3 増える"),
            ["yield"] = ("Guard 5。後ろへ 1 マス", "間合い 1 以下からなら Guard が 3 増える"),
            ["knot"] = ("Guard 3。先に使った技 1 つにつき 3 増える（増えるのは 9 まで）", "先に 3 つ使うと最大になる"),
            ["focus"] = ("剣気 5", ""),
            ["shadow"] = ("前へ 3 マス", "相手が攻撃の予兆なら 剣気 5"),
            ["leap"] = ("後ろへ 3 マス。Guard 2", "隣（間合い 0）からなら Guard が 4 増える"),
            ["breath"] = ("次のターンのスタミナ回復が 1 増える", "間合い 2 以上なら Guard が 4 増える"),
            ["remain"] = ("後ろへ 1 マス。剣気 3。Guard 2", "間合い 1 以下からなら Guard が 5 増える"),
            ["sew"] = ("相手を影縫いにする（次の番、攻撃の届く間合いが 1 短くなり、動けない）。Guard 5", "攻撃が届く予兆なら Guard が 5 増える"),
            ["veil"] = ("Guard 4", "移動した直後なら Guard が 6 増える"),
            ["duck"] = ("Guard 3。前へ 2 マス", "攻撃が届く予兆なら Guard が 5 増える"),
            ["brush"] = ("9 ダメージ。Guard 4", "攻撃が届く予兆なら Guard が 3 増える"),
            ["brace"] = ("Guard 4。剣気 3", "攻撃が届く予兆なら Guard が 3 増える"),
            ["draw"] = ("相手を 3 マス引き寄せる。Guard 3", "間合い 2 以上からなら Guard が 3 増える"),
            ["root"] = ("いまの Guard の半分だけ、剣気を得る（12 まで）。Guard は減らない", "自分の Guard が 12 以上"),
            ["skip"] = ("離れた敵すべてに 1 ダメージを 4 回（合計 4）", "間合い 3 以上なら 1 撃ごとに 1 増える"),
            ["ford"] = ("間合いが 4 になるように、3 マスまで動く。Guard 3", "攻撃が届く予兆なら Guard が 3 増える"),
            ["still"] = ("流れを 1 ためる。Guard 4", "間合い 2 以上なら Guard が 3 増える"),
            ["divert"] = ("Guard 5。相手を 2 マス押す。押せない敵なら、自分が 2 マス押し戻される", "隣（間合い 0）なら Guard が 3 増える"),
            ["surge"] = ("7 ダメージ。相手を 2 マス押す。押せない敵なら、自分が 2 マス押し戻される", "隣（間合い 0）ならダメージが 4 増える"),
            ["wade"] = ("前へ 2 マス。Guard 3", "間合い 4 以上からなら Guard が 3 増える"),
            ["calm"] = ("Guard 7", "間合い 2 以上なら Guard が 4 増える"),
            ["step"] = ("前へ 1 マス。剣気 3", "間合い 2 以上からなら剣気が 3 増える"),
            ["kindle"] = ("HP を 1 使い、剣気 10", "相手にひびがあるなら HP を使わない"),
            ["close"] = ("Guard 5。前へ 1 マス。相手にひび 1", "間合い 2 以上からなら Guard が 3 増える"),
            ["press"] = ("Guard 7", "相手にひびがあるなら Guard が 5 増える"),
            ["flurry"] = ("4 ダメージを 3 回（合計 12）", "残像があるなら 1 撃ごとに 1 増える"),
            ["fang"] = ("2 マスまで踏み込んで突く。5 ダメージを 2 回（合計 10）", "間合い 3 以上からなら 1 撃ごとに 4 増える"),
            ["haze"] = ("Guard 4。後ろへ 2 マス。残像 1", "攻撃が届く予兆なら Guard が 4 増える"),
            ["drop"] = ("13 ダメージ", "受けた力が 10 以上ならダメージが 5 増える"),
            ["rain"] = ("1 ダメージを 6 回（合計 6）", "相手にしずくが 4 個以上あるなら 1 撃ごとに 1 増える"),
            ["float"] = ("後ろへ 1 マス。流れを 1 ためる。Guard 2", "攻撃が届く予兆なら Guard が 3 増える"),
            ["eddy"] = ("Guard 5。相手の移動を止める", "間合い 2 以上なら Guard が 3 増える"),
            ["spark"] = ("2 ダメージを 3 回（合計 6）", "剣気が 10 以上なら 1 撃ごとに 1 増える"),
            ["scorch"] = ("相手にひび 2。Guard 2", "隣（間合い 0）なら Guard が 4 増える"),
            ["ember"] = ("Guard 5。剣気 3", "攻撃が届く予兆なら Guard が 3 増える"),
            ["c_shadow"] = ("5 ダメージを 2 回（合計 10）。相手の Guard を無視する", ""),
            ["c_swallow"] = ("5 ダメージを 2 回（合計 10）。1 マス下がる", ""),
            ["c_split"] = ("11 ダメージ。先に相手の Guard を割る。ひび 1", ""),
            ["c_crush"] = ("11 ダメージ。ひび 2", ""),
            ["c_flash"] = ("3 ダメージを 4 回（合計 12）", ""),
            ["c_after"] = ("14 ダメージ。Guard 3", ""),
            ["c_hilt"] = ("15 ダメージ。2 マス押し、威圧 5", ""),
            ["c_retreat"] = ("2 ダメージを 5 回（合計 10）。相手の移動を止める", ""),
            ["c_whirl"] = ("近くの敵すべてに 3 ダメージを 2 回（合計 6）。1 マス押す", ""),
            ["c_three"] = ("10 ダメージ", ""),
            ["c_arc"] = ("3 ダメージを 2 回（合計 6）", "相手に Guard があれば 1 撃ごとに 3 増える"),
            ["c_toss"] = ("14 ダメージ。威圧 4、移動を止める。1 マス下がる", ""),
            ["c_pierce"] = ("13 ダメージ。相手の Guard を無視する", ""),
            ["c_oni"] = ("13 ダメージ", ""),
        };

        private static readonly IReadOnlyDictionary<string, string> Chains = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["c_shadow"] = "5 ダメージを 2 回（合計 10）。相手の Guard を無視する",
            ["c_swallow"] = "5 ダメージを 2 回（合計 10）。1 マス下がる",
            ["c_split"] = "11 ダメージ。大上段の前に、相手の Guard を割る。ひび 1",
            ["c_crush"] = "11 ダメージ。ひび 2",
            ["c_flash"] = "4 ダメージを 4 回（合計 16）",
            ["c_after"] = "14 ダメージ。Guard 3",
            ["c_hilt"] = "15 ダメージ。2 マス押し、威圧 5",
            ["c_retreat"] = "2 ダメージを 5 回（合計 10）。相手の移動を止める",
            ["c_whirl"] = "近くの敵すべてに 3 ダメージを 2 回（合計 6）。1 マス押す",
            ["c_three"] = "18 ダメージ。相手の次の行動を 1 つ止める",
            ["c_arc"] = "3 ダメージを 2 回（合計 6）。相手に Guard があれば 1 撃ごとに 3 増える。下がらずにその場に残る",
            ["c_moon"] = "11 ダメージ。相手の Guard を無視する",
            ["c_toss"] = "14 ダメージ。威圧 4、移動を止める",
            ["c_pierce"] = "13 ダメージ。相手の Guard を無視する",
            ["c_oni"] = "13 ダメージ",
            ["g_eclipse"] = "5 ダメージを 2 回（合計 10）。相手の Guard を無視する",
            ["g_hien"] = "2 ダメージを 7 回（合計 14）。相手の移動を止める",
            ["g_fall"] = "5 ダメージを 3 回（合計 15）。威圧 6",
            ["g_storm"] = "近くの敵すべてに 3 ダメージを 4 回（合計 12）",
            ["g_heaven"] = "16 ダメージ",
            ["g_sakuya"] = "敵すべてに 4 ダメージを 5 回（合計 20）。相手の Guard を無視する",
            ["g_ebb"] = "2 ダメージを 6 回（合計 12）。Guard 6",
            ["g_mirror"] = "2 ダメージを 10 回（合計 20）。相手の次の行動を 1 つ止める",
            ["g_crag"] = "16 ダメージ。威圧 5",
            ["g_fudo"] = "14 ダメージ。Guard 12",
            ["g_kongo"] = "40 ダメージ。相手の Guard を無視する。Guard 12",
            ["g_blaze"] = "近くの敵すべてに 10 ダメージ。ひび 2",
            ["g_sun"] = "7 ダメージを 3 回（合計 21）",
        };

        private static readonly IReadOnlyDictionary<CommandStance, (string Name, string Does)> Stances = new Dictionary<CommandStance, (string, string)>
        {
            [CommandStance.Water] = ("水の構え", "間合い 2 以上で始まるターンに、スタミナの回復が 1 増え、流れが 1 たまる（最大 3）。流れ 1 つにつき、ターンの始めに Guard 5、間合い 2 以上からの攻撃が 1 撃ごとに 1 増える。1 撃当てるたびに相手に「しずく」が付き、7 個で弾けて 15 ダメージ"),
            [CommandStance.IronWall] = ("鉄壁の構え", "各ターンの最初のガードは、Guard が 4 増える。Guard で受けた分の半分が「受けた力」としてたまり、攻撃のダメージに 1 回だけ足される（最大 25）。押されても 1 マスで踏みとどまる。攻撃を Guard で受け切ると、相手に「刃こぼれ」が付く（攻撃のダメージが 3 減る。3 回まで。戦いの間ずっと続く）"),
            [CommandStance.Shifting] = ("変幻の構え", "敵の攻撃を間合いで外すたびに「残像」が付く（最大 3）。次のターンの攻撃は、残像 1 つにつき、1 撃ごとに 3 増える"),
            [CommandStance.Moon] = ("烈火の構え", "スタミナを 1 以上残してターンを終えると、剣気 5。剣気が、消えずに重なる（最大 24）"),
        };

        private static readonly IReadOnlyDictionary<string, string> Feats = new Dictionary<string, string>
        {
            ["kesa"] = "移動した直後の攻撃で、敵を倒す",
            ["thrust"] = $"1 つの技で、敵 1 体の HP を {CommandFeats.ThrustHp} 以上減らす",
            ["focus"] = $"1 つの戦いで {CommandFeats.FocusTurns} 回、アタックの技を使わずにターンを終える",
            ["breath"] = $"1 つの戦いで {CommandFeats.BreathTurns} 回、スタミナを使い切ってターンを終える",
            ["yield"] = $"1 つの戦いで {CommandFeats.YieldMisses} 回、敵の攻撃を間合いで外す",
            ["knot"] = $"1 ターンに {CommandFeats.KnotTechniques} つの技を使う",
            ["sew"] = $"1 つの戦いで {CommandFeats.SewMisses} 回、敵の攻撃を間合いで外す",
            ["fang"] = $"1 ターンに、自分から合わせて {CommandFeats.FangCells} マス以上動く",
            ["haze"] = "攻撃を当てたターンに、敵の攻撃を間合いで外す",
            ["drop"] = $"受けた力を {CommandFeats.DropBank} 以上のせて攻撃する",
            ["draw"] = $"1 ターンに {CommandFeats.DrawAttacks} 回、アタックの技を使う",
            ["root"] = $"1 つの戦いで {CommandFeats.RootBlocks} 回、敵の攻撃を Guard で受け切る",
            ["rain"] = $"1 つの戦いで {CommandFeats.RainBursts} 回、しずくを弾けさせる",
            ["ford"] = $"間合い {CommandFeats.FordGap} 以上の敵に攻撃を当てる",
            ["wade"] = $"1 ターンに、敵との間合いを合わせて {CommandFeats.WadeCells} マス以上広げる",
            ["float"] = "後ろへ動いたターンに、敵の攻撃を間合いで外す",
            ["eddy"] = $"流れを {CommandFeats.EddyTide} までためる",
            ["scorch"] = "剣気をのせた攻撃で、敵を倒す",
            ["ember"] = $"1 つの戦いで {CommandFeats.EmberTurns} 回、スタミナを残してターンを終える",
        };

        /// <summary>What to do in a fight to find the common techniques still lacking (command_battle_v1 §7.3). The screen never says which one it gives.</summary>
        public static IReadOnlyList<string> FeatsLeft(IReadOnlyCollection<string> found) =>
            LineageCatalog.Common.Except(LineageCatalog.Start).Where(id => !found.Contains(id)).Select(id => Feats[id]).ToList();

        /// <summary>What to do in a fight to have a technique back after a fall (command_battle_v1 §7.4), with its name beside it.</summary>
        public static string ConditionOf(string commandId) => Feats[commandId];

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
            does = def.Hits > 1 ? Grow(does, def.Power * def.Hits, "合計 ", "）", grown) : Grow(does, def.Power, "", " ダメージ", grown);
            if (def.ChainId == null) does = Grow(does, def.Guard ?? 0, "Guard ", "", grown);
            does = Grow(does, def.Focus, "剣気 ", "", grown);
            does = Grow(does, def.Riposte, "受けたら ", " 返す", grown);
            return Grow(does, def.Dulls, "威圧 ", "", rank);
        }

        /// <summary>What 剣気, 威圧 and 残像 mean, one line for each of them that <paramref name="does"/> names (command_battle_v1 §2).</summary>
        public static IReadOnlyList<string> NotesOf(string does) => Words.Where(word => does.Contains(word.Name)).Select(word => word.Name + ": " + word.Means).ToList();

        private static readonly (string Name, string Means)[] Words =
        {
            ("剣気", "攻撃のダメージが、1 撃ごとにその数だけ増える。攻撃すると消える"),
            ("威圧", "敵の攻撃のダメージがその数だけ減る。敵が攻撃すると消える"),
            ("残像", $"攻撃のダメージが、残像 1 つにつき、1 撃ごとに {CommandRules.EchoPower} 増える。次のターンの終わりまで残る"),
        };

        public static string LitOf(string commandId) => Techniques[commandId].Lit;
        public static string OfChain(string chainId) => Chains[chainId];
        public static string StanceName(CommandStance stance) => Stances.TryGetValue(stance, out var s) ? s.Name : "";
        public static string StanceText(CommandStance stance) => Stances.TryGetValue(stance, out var s) ? s.Does : "";

        /// <summary>command_battle_v1 §4: 1 for a chain of techniques, one more than the highest chain it is made of otherwise.</summary>
        public static int TierOf(ChainDef chain) => ChainCatalog.TierOf(chain);

        /// <summary>A 伝書 as the journal writes it: 「影踏み ＋ ○○ → 影斬り」 with its last step missing.</summary>
        public static string ScrollOf(string chainId, bool whole)
        {
            ChainDef chain = ChainCatalog.Get(chainId);
            List<string> parts = chain.Parts.Select(NameOf).ToList();
            if (!whole) parts[parts.Count - 1] = "○○";
            return string.Join(" ＋ ", parts) + " → " + chain.Name;
        }

        public static string TierWord(int tier) => TierWords[tier];

        /// <summary>A technique's or a chain's name, for the line that says what a chain was made of.</summary>
        public static string NameOf(string id) => ChainCatalog.IsChain(id) ? ChainCatalog.Get(id).Name : CommandCatalog.Get(id).Name;
    }
}
