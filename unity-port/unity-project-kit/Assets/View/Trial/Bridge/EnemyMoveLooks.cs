// What each enemy action looks like, in one line of the journal's enemy page (command_battle_v1 §8.3). Names and numbers are not
// here: they come from the core's action (EnemyPages.Page), so this line never has to follow a change of them.
// The lines of the enemies the prototype has are the ones of its foe-words.js.
//
// Engine-free (no UnityEngine).
using System;
using System.Collections.Generic;

namespace Trial.Bridge
{
    public static class EnemyMoveLooks
    {
        /// <summary>The line of an action, or null for one without (EnemyMoveLooksTests keeps every action of the core's enemies here).</summary>
        public static string Of(string enemyId, string actionId) =>
            Lines.TryGetValue(enemyId, out IReadOnlyDictionary<string, string> of) && of.TryGetValue(actionId, out string line) ? line : null;

        private static IReadOnlyDictionary<string, string> Set(params (string Id, string Line)[] of)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach ((string id, string line) in of) d.Add(id, line);
            return d;
        }

        private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Lines =
            new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal)
            {
                // ---- layer 1
                ["shadow_hound"] = Set(
                    ("bite", "首を低く伸ばし、牙で噛みつく。"),
                    ("lunge_in", "地を蹴って跳びかかる。"),
                    ("dash", "体を丸めて一気に駆け寄る。"),
                    ("crouch", "身を低くして、次に備える。")),
                ["mushroom_folk"] = Set(
                    ("spore_ball", "丸めた胞子を投げつける。"),
                    ("spore_smoke", "胞子の煙で包む。ダメージは受けない。"),
                    ("spore_shower", "近くで胞子をまともに浴びせる。"),
                    ("hop_away", "胞子をまき、その勢いで後ろへ跳ぶ。"),
                    ("toddle", "小さな歩幅で近づく。"),
                    ("spore_cloak", "胞子を身にまとい、力をためる。")),
                ["twig_imp"] = Set(
                    ("twig_poke", "手にした枝で突く。"),
                    ("imp_pounce", "跳びついてひっかく。"),
                    ("imp_hop", "跳ねながら近づく。"),
                    ("leaf_hide", "葉をかぶって身を隠す。")),
                ["sprout_stag"] = Set(
                    ("horn_thrust", "芽の出た角を、まっすぐ突き出す。"),
                    ("antler_toss", "頭を下げ、角で下からすくい上げる。"),
                    ("stamp", "前脚を上げて踏みつける。"),
                    ("charge_in", "角を下げて走り込み、そのままぶつかる。"),
                    ("trot", "軽い足取りで近づく。"),
                    ("lower_head", "頭を下げ、角を盾にする。")),
                ["sprout_stag_bud"] = Set(
                    ("root_prick", "細い根の先で刺す。"),
                    ("leaping_prick", "跳び上がり、根の先から落ちてくる。"),
                    ("hop", "根をばねにして跳ね寄る。"),
                    ("bud_close", "芽を固く閉じる。")),
                ["forest_slime"] = Set(
                    ("body_press", "伸び上がり、上からのしかかる。"),
                    ("stretch_lash", "体の一部を鞭のように伸ばして打つ。"),
                    ("reel_in", "伸ばした体でからめ取り、手元へ引く。"),
                    ("close_wound", "傷を寄せてふさぎながら、にじり寄る。"),
                    ("ooze", "地面に広がり、這って近づく。"),
                    ("harden", "体の表を固くする。")),
                ["snare_bloom"] = Set(
                    ("bloom_bite", "花の口を大きく開いて噛みつく。"),
                    ("vine_lash", "蔓を振って打つ。"),
                    ("vine_pull", "蔓を巻きつけ、花の口の前へ引き寄せる。"),
                    ("seed_spit", "花の奥から固い種を飛ばす。"),
                    ("petal_close", "花びらを閉じて身を守る。")),
                ["great_moth"] = Set(
                    ("gather_wind", "羽を広げ、風をためる。次の攻撃が重くなる。"),
                    ("great_gale", "大きく羽ばたき、風の刃を一面に放つ。"),
                    ("scale_flit", "鱗粉をまき散らし、後ろへ逃げる。"),
                    ("scale_dust", "頭の上から鱗粉を落とす。")),
                ["forest_pelter"] = Set(
                    ("seed_swell", "殻をふくらませ、転がって近づく。"),
                    ("seed_burst", "殻がはじけ、中の種が飛び散る。")),
                ["forest_piper"] = Set(
                    ("willow_song", "柳の枝を鳴らして歌い、味方を力づける。"),
                    ("willow_veil", "垂れた枝で味方を覆う。"),
                    ("branch_brush", "長い枝で払う。"),
                    ("willow_drift", "枝を揺らし、漂うように近づく。")),
                ["vine_crown_stag"] = Set(
                    ("crown_sweep", "大きな角を横に振り、なぎ払う。"),
                    ("antler_thrust", "枝角をまっすぐ突き出す。"),
                    ("hoof", "前脚を上げ、蹄で蹴り返す。"),
                    ("crown_charge", "角を下げて突き進む。"),
                    ("seed_light", "角に集めた光の種を撃つ。"),
                    ("stride", "構えたまま、ゆっくり近づく。"),
                    ("seed_sowing", "光の種を体に植えつける。ダメージは受けない。"),
                    ("morning_mist", "朝霧の中へ姿が溶ける。"),
                    ("mist_guard", "霧を集めて身を覆う。")),
                ["vine_crown_stag_sprout"] = Set(
                    ("leaf_wrap", "葉を巻きつけて締める。"),
                    ("leaf_rush", "葉が群れになってぶつかってくる。"),
                    ("seed_shot", "固い種を飛ばす。"),
                    ("drift", "風に乗って漂ってくる。"),
                    ("leaf_fold", "葉を閉じて丸くなる。")),

                // ---- the 竜兵 and the elites
                ["polearm_warped"] = Set(
                    ("sweep", "長い槍を横に払う。"),
                    ("shove", "槍を返し、柄尻で突き放す。"),
                    ("reach_thrust", "槍の穂先を上から斬り下ろす。"),
                    ("lunge_thrust", "大きく踏み込み、槍を振り下ろす。"),
                    ("guard_up", "柄を横に構えて受ける。"),
                    ("step_forward", "槍を構えたまま踏み込む。")),
                ["rusted_revenant"] = Set(
                    ("iron_body", "錆びた甲を固め、動かない構えを取る。"),
                    ("heavy_swing", "全身を使い、大きく振り下ろす。"),
                    ("press", "肩から当たり、押しながら寄る。"),
                    ("trudge", "甲を鳴らし、重い足で近づく。")),
                ["crossbow_hunter"] = Set(
                    ("bolt", "腰を据えて狙い、重い矢を放つ。"),
                    ("backstep", "近くへ撃ち、そのまま跳び下がる。"),
                    ("kick_off", "片足を上げ、懐の相手を蹴り離す。"),
                    ("load", "弦を引き絞り、次の矢をつがえる。"),
                    ("brace", "弩を縦に構え、その陰で受ける。")),
                ["mist_archer"] = Set(
                    ("mist_arrow", "靄をまとった矢を射る。"),
                    ("fade", "靄に溶け、触れた相手を弾く。"),
                    ("scatter", "矢を散らして射る。")),
                ["twin_blade_warped"] = Set(
                    ("twin_slash", "二本の刃で続けて斬る。"),
                    ("step_slash", "踏み込みながら斬る。"),
                    ("retreat_cut", "身を引きながら斬る。"),
                    ("cross_guard", "二本の刃を十字に組み、構えたまま詰める。")),
                ["polearm_crystal"] = Set(
                    ("great_thrust", "晶の大穂を深く突き出す。"),
                    ("crystal_rush", "穂先を前に、突き進んでくる。"),
                    ("recoil_thrust", "突いた反動で後ろへ退く。"),
                    ("short_jab", "短く持って突く。"),
                    ("haft_guard", "柄を立てて受ける。")),
                ["armored_warden"] = Set(
                    ("iron_wall", "大盾を地に据え、壁になる。"),
                    ("helm_splitter", "頭の上から武器を打ち下ろす。"),
                    ("push_shield", "盾を前に押し出しながら寄る。"),
                    ("shield_bash", "盾の面で打ちつける。"),
                    ("advance_guard", "盾を掲げて進む。"),
                    ("brace", "盾を構える。")),
                ["pack_alpha"] = Set(
                    ("hunt_stance", "低く身構え、隣に来た獲物を待つ。"),
                    ("rend", "爪と牙で引き裂く。"),
                    ("pounce", "遠くから飛びかかる。"),
                    ("herd", "体を当てて、端へ追い立てる。"),
                    ("howl", "遠吠えで気を高める。"),
                    ("crouch", "身を伏せてかわす。")),
                ["polearm_unyielding"] = Set(
                    ("set_spear", "穂先を前に据え、動かない構えを取る。"),
                    ("long_thrust", "長い穂で突く。"),
                    ("haft_shove", "柄で強く突き放す。"),
                    ("hook_in", "穂を引っかけ、手元へ引く。"),
                    ("plate_guard", "甲の厚い所で受ける。"),
                    ("clank_on", "甲を鳴らして進む。")),

                // ---- the bosses of the deeper layers
                ["miasma_priest"] = Set(
                    ("ward", "瘴気の帳で頭を覆う。"),
                    ("miasma_bolt", "口から瘴気の矢を放つ。"),
                    ("push_back", "首を振って、懐の相手を払いのける。"),
                    ("binding_word", "低い声で足を縛る。ダメージは受けない。"),
                    ("coil", "胴を締めて鱗を固める。"),
                    ("miasma_rite", "瘴気を濃くして息を奪う。ダメージは受けない。"),
                    ("staff_strike", "鎌首を高く上げ、噛みつきながら落ちてくる。")),
                ["abyss_angler"] = Set(
                    ("drown", "噛みついたまま、淵へ引きずり込む。"),
                    ("fathom_call", "低くうなり、足元を重くする。ダメージは受けない。"),
                    ("line_whip", "尾の先の糸で打つ。"),
                    ("deep_water", "まわりに淀みを張る。"),
                    ("reel_in", "糸を手繰り、手元へ引き寄せる。"),
                    ("slack_line", "糸を緩めて後ろへ下がる。"),
                    ("hook_cast", "糸の先の鉤を投げて引っかける。")),
                ["distortion_root"] = Set(
                    ("sweep", "太い根で横に払う。"),
                    ("thorn_volley", "棘をまとめて飛ばす。"),
                    ("bark", "樹皮を重ねて身を覆う。"),
                    ("wither_breath", "枯らす息を吹きかける。ダメージは受けない。"),
                    ("root_grip", "足元に根を張りめぐらせる。ダメージは受けない。"),
                    ("twist", "根でからめて捻じる。"),
                    ("creeping_root", "根を伸ばして立つ場所を動かす。")),
                ["unreturned_hero"] = Set(
                    ("hero_cleave", "体ごと浮き上がり、大剣の重みを叩きつける。"),
                    ("stitch_blade", "大剣を地に突き立て、影の刃を走らせる。"),
                    ("return_cut", "踏み込んだまま、剣を返してもう一度斬る。"),
                    ("parry", "突き立てた大剣の陰で受け、刃を返す。"),
                    ("oath_stance", "大剣の柄に両手を置き、動かない構えを取る。"),
                    ("fade_guard", "黒い霧に姿が紛れる。")),
                ["rotted_world_tree"] = Set(
                    ("root_lash", "根を鞭のように振る。"),
                    ("sap_burst", "爛れた樹液を吹き出す。"),
                    ("spore_rain", "上から胞子を降らせる。"),
                    ("branch_fall", "枯れた枝を落とす。"),
                    ("root_draw", "根でからめて引き寄せる。"),
                    ("bark_shell", "樹皮の殻に閉じこもる。"),
                    ("sap_guard", "樹液で傷口を塞ぐ。")),
                ["rotted_world_tree_core"] = Set(
                    ("core_bite", "むき出しの芯で喰らいつく。"),
                    ("creep", "根を引きずって這い、ぶつかる。"),
                    ("spore_puff", "胞子を吹きつける。ダメージは受けない。"),
                    ("reroot", "根を下ろして力を吸う。"),
                    ("skitter", "根で地を蹴り、後ろへ退く。")),
                ["wraith_king"] = Set(
                    ("soul_reap", "大鎌を引くように、魂を刈り取る。"),
                    ("wraith_lance", "霊の槍を放つ。"),
                    ("luring_voice", "招く声で足を引き寄せる。"),
                    ("frost_touch", "凍てつく手で触れる。"),
                    ("mist_veil", "霧の帳を下ろす。"),
                    ("bone_ward", "骨を組んで垣にする。"),
                    ("soul_torrent", "魂の群れを一気に押し流す。")),
            };
    }
}
