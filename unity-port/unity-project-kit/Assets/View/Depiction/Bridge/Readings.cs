// How the names of the techniques and the enemies are read (command_battle_v1 §5.2.1 and §8.3). The technique list and the
// journal's index are put in the order of the syllabary by it, and searched by it. The readings are the prototype's
// (command-battle/game/pick.js, YOMI and FOE). A name said in two ways has both, the one it is ordered by first.
using System.Collections.Generic;

namespace Depiction.Bridge
{
    public static class Readings
    {
        private static readonly Dictionary<string, string> Techniques = new Dictionary<string, string>
        {
            ["kesa"] = "けさぎり", ["over"] = "だいじょうだん", ["rise"] = "きりあげ", ["sweep"] = "よこなぎ", ["thrust"] = "つき", ["pommel"] = "つかあて",
            ["throw"] = "なげやいば", ["trip"] = "あしばらい", ["iron"] = "てつのうけ", ["parry"] = "みきり", ["deflect"] = "はじき", ["walk"] = "うけあるき",
            ["yield"] = "ひきうけ のきうけ", ["knot"] = "むすびうけ", ["focus"] = "しゅうちゅう", ["shadow"] = "かげふみ", ["leap"] = "うしろとび", ["breath"] = "いきつぎ",
            ["remain"] = "のこりみ", ["sew"] = "かげぬい", ["veil"] = "かげのうけ", ["duck"] = "くぐりうけ", ["brush"] = "うちはらい", ["brace"] = "ふんばり",
            ["draw"] = "ひきよせ", ["root"] = "すえごし", ["skip"] = "みずきり", ["ford"] = "ながれあし", ["still"] = "すまし", ["divert"] = "おしながし",
            ["surge"] = "かえしなみ", ["wade"] = "せわたり", ["calm"] = "なぎのうけ", ["step"] = "おおぶみ", ["kindle"] = "たきつけ", ["close"] = "つめうけ",
            ["press"] = "おさえうけ", ["flurry"] = "ちらしぎり", ["fang"] = "かげきば", ["haze"] = "かすみのき かすみひき", ["drop"] = "うちおろし", ["rain"] = "あまだれ",
            ["float"] = "うきみ", ["eddy"] = "よどみうけ", ["spark"] = "ひばなぎり", ["scorch"] = "こがし", ["ember"] = "ひのこばらい", ["c_shadow"] = "かげぎり",
            ["c_swallow"] = "つばめがえし", ["c_split"] = "かぶとわり", ["c_crush"] = "くずしげさ", ["c_flash"] = "いっせん", ["c_after"] = "ごのせん", ["c_hilt"] = "かえしづか",
            ["c_retreat"] = "ひきやいば のきやいば", ["c_whirl"] = "つむじかぜ せんぷう", ["c_three"] = "さんだんくずし", ["c_arc"] = "こげつ", ["c_moon"] = "つきおとし", ["c_toss"] = "はねあげ",
            ["c_pierce"] = "つらぬき", ["c_oni"] = "おにたち おにだち", ["g_eclipse"] = "げっしょく", ["g_hien"] = "ひえん", ["g_fall"] = "つばめおとし", ["g_storm"] = "くろあらし",
            ["g_heaven"] = "てんちだち", ["g_sakuya"] = "さくや", ["g_ebb"] = "ひきしお", ["g_mirror"] = "めいきょう", ["g_crag"] = "やまくずし", ["g_fudo"] = "ふどう",
            ["g_kongo"] = "こんごう", ["g_blaze"] = "ひばしり", ["g_sun"] = "にちりん",
        };

        private static readonly Dictionary<string, string> Enemies = new Dictionary<string, string>
        {
            ["polearm_warped"] = "さびやりのりゅうへい", ["shadow_hound"] = "しょうがのそうりゅう", ["rusted_revenant"] = "しょうこうのりゅうへい",
            ["crossbow_hunter"] = "はいどのりゅうへい", ["mist_archer"] = "りんきゅうのりゅうへい", ["twin_blade_warped"] = "りんじんのりゅうへい",
            ["polearm_crystal"] = "しょうそうのりゅうへい", ["sprout_stag_bud"] = "おちづののめ", ["sprout_stag"] = "しょうかくのめじか",
            ["mushroom_folk"] = "きのこのこびと", ["forest_slime"] = "もりのすらいむ", ["snare_bloom"] = "とりばな",
            ["great_moth"] = "おおきなが", ["twig_imp"] = "えだのこおに", ["forest_pelter"] = "はじけだね",
            ["forest_piper"] = "やなぎのかんなぎ", ["armored_warden"] = "てっぺきのもんりゅう", ["pack_alpha"] = "とうがのちょうりゅう",
            ["polearm_unyielding"] = "ふたいのそうりゅう", ["miasma_priest"] = "だいこくじゃせるく", ["abyss_angler"] = "ごくりゅうがるど",
            ["distortion_root"] = "ゆがみのね", ["vine_crown_stag_sprout"] = "ちりばのめ", ["vine_crown_stag"] = "つるかんむりのおおじか",
            ["rotted_world_tree_core"] = "ただれたせかいじゅのしん", ["rotted_world_tree"] = "ただれたせかいじゅ", ["wraith_king"] = "しりょうおう",
            ["unreturned_hero"] = "かえらずのえいゆう",
        };

        /// <summary>A basic technique's or a 派生技's; "" for an id that has none.</summary>
        public static string OfTechnique(string id) => Techniques.TryGetValue(id, out string reading) ? reading : "";

        public static string OfEnemy(string id) => Enemies.TryGetValue(id, out string reading) ? reading : "";
    }
}
