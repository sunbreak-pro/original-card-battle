// The battle's painted icons (battle-visual-v1 §4.4 / §4.5, #1081): the omens' and the statuses', in colour with their own dark
// edge, so they are neither tinted nor edged by the code. Pure C#: which picture stands for which icon or word. The kit loads
// them (Ocb.GameIcon) and draws the line icon where a picture is missing.
using System;
using System.Collections.Generic;

namespace Trial.Geometry
{
    public static class BattleIcons
    {
        /// <summary>The folder under Resources.</summary>
        public const string Prefix = "BattleIcon/";

        // DS icon → picture. Both arrows are the one boot, stepping right as drawn.
        private static readonly Dictionary<string, string> ByIcon = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "sword", "attack" }, { "shield", "guard" }, { "star", "skill" }, { "flag", "stance" }, { "rest", "rest" },
            { "seal", "inflict" }, { "back", "move" }, { "forward", "move" },
        };

        /// <summary>The statuses the DS table has under the same id, and 崩し中.</summary>
        private static readonly string[] Shared =
        {
            "bleed", "brittle", "slow", "intimidate", "fatigue", "empower", "focus", "insight", "agile", "regen", "broken",
        };

        // The bosses' words, which the DS has no icon for.
        private static readonly Dictionary<string, string> ByBossWord = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "瘴気纏い", "miasma-cloak" }, { "呪縛", "binding" }, { "鉤爪", "hook" }, { "深み", "depths" }, { "根張り", "rooting" },
            { "枯らし", "withering" }, { "芽吹き", "sprouting" }, { "爛れ", "festering" }, { "惑い", "bewildered" }, { "凍て", "frost" },
            { "影縫い", "shadowstitch" }, { "朝霧", "morning-mist" }, { "宿り種", "lodged-seed" },
        };

        // What the command battle puts on a body (Depiction.Bridge.CommandChips), and the stances that count something.
        private static readonly Dictionary<string, string> ByCommandWord = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "剣気", "focus" }, { "ひび", "crack" }, { "しずく", "drops" }, { "刃こぼれ", "chip" }, { "変幻の構え", "echo" }, { "水の構え", "tide" }, { "崩し", "broken" }, { "息継ぎ", "rest" },
        };

        // The stance of a 流派 → that 流派's own mark, in Resources/Trial/Command (2027-01-02 Koudai-san, in place of one flag for all).
        private static readonly Dictionary<string, string> ByStance = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "変幻の構え", "mark-moon" }, { "鉄壁の構え", "mark-iron" }, { "水の構え", "mark-water" }, { "烈火の構え", "mark-fire" },
        };

        /// <summary>The mark of the 流派 a stance belongs to, or null.</summary>
        public static string MarkOfStance(string word) => word != null && ByStance.TryGetValue(word, out string id) ? id : null;

        /// <summary>Every picture's id, once each; its grey twin is <see cref="PathOf"/> with miss.</summary>
        public static readonly IReadOnlyList<string> Ids = AllIds();

        /// <summary>The picture for a DS icon name or a picture's own id, or null when there is none.</summary>
        public static string IdOf(string icon)
        {
            if (string.IsNullOrEmpty(icon)) return null;
            if (ByIcon.TryGetValue(icon, out string id)) return id;
            foreach (string known in Ids) if (known == icon) return known;
            return null;
        }

        /// <summary>The boot faces right as drawn; a step to the left turns it.</summary>
        public static bool Mirrored(string icon) => icon == "back";

        /// <summary>The picture of a boss's status word, or null.</summary>
        public static string BossWordId(string word) => word != null && ByBossWord.TryGetValue(word, out string id) ? id : null;

        /// <summary>Under Resources, no extension. The grey twin is for an omen that will not reach: a tint cannot take a picture's colour away.</summary>
        public static string PathOf(string id, bool miss = false) => Prefix + id + (miss ? "-grey" : "");

        public static string CommandWordId(string word) => word != null && ByCommandWord.TryGetValue(word, out string id) ? id : null;

        private static List<string> AllIds()
        {
            var ids = new List<string>();
            foreach (string id in ByIcon.Values) if (!ids.Contains(id)) ids.Add(id);
            ids.AddRange(Shared);
            ids.AddRange(ByBossWord.Values);
            foreach (string id in ByCommandWord.Values) if (!ids.Contains(id)) ids.Add(id);
            return ids;
        }
    }
}
