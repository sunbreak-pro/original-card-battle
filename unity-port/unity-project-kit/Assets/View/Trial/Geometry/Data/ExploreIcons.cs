// The exploration screen's line icons (src/scenes/explore/icons.js:8-41), strings verbatim, and ico()'s rules.
using System;
using System.Collections.Generic;

namespace Trial.Geometry
{
    public static class ExploreIcons
    {
        // js: scenes/explore/icons.js:8 EXPLORE_ICONS (in the JS order)
        private static readonly string[,] Table =
        {
            // node kinds (dungeon_exploration_v4 §6.10: 戦・精・主・休・調・事・痕・彫)
            { "Battle", "M20 4l-1.5 5.5L9 19l-4-4 9.5-9.5zM6.5 13.5l4 4M3 21l3.5-3.5" },
            { "Elite", "M4 4l11 11M13.2 17.2l4-4M16.5 16.5L20 20M20 4L9 15M6.8 13.2l4 4M7.5 16.5L4 20" },
            { "Boss", "M12 21c-3.9 0-7-3.1-7-7V9.5L3 4l5 3h8l5-3-2 5.5V14c0 3.9-3.1 7-7 7zM9 12.5h.01M15 12.5h.01M10 17h4" },
            { "Rest", "M12 3c2.6 3 4 5.2 4 7.6a4 4 0 01-8 0C8 8.2 9.4 6 12 3zM4 21l16-4M20 21L4 17" },
            { "Survey", "M10.5 4a6.5 6.5 0 110 13a6.5 6.5 0 010-13zM15.3 15.3L20.5 20.5M7.5 10.5h6" },
            { "Event", "M12 3l9 9-9 9-9-9zM10 9.6a2 2 0 113 1.7c-.7.5-1 1-1 1.9M12 16.2h.01" },
            { "Trace", "M6 21V11a6 6 0 0112 0v10M3.5 21h17M12 10c1.3 1.5 2 2.6 2 3.8a2 2 0 01-4 0c0-1.2.7-2.3 2-3.8z" },
            { "Carving", "M6 3h12v18H6zM9 8c2-1.6 4 1.6 6 0M9 12.5c2-1.6 4 1.6 6 0M9 17h6" },
            // a place of a wood not entered yet (ours: the JS has none)
            { "Unknown", "M8.5 8.8a3.6 3.6 0 117 .9c0 2.4-3.5 2.8-3.5 5.3M12 18.6h.01" },
            // band and tools
            { "gear", "M12 8.6a3.4 3.4 0 110 6.8a3.4 3.4 0 010-6.8zM12 2.5v3M12 18.5v3M2.5 12h3M18.5 12h3M5.3 5.3l2.1 2.1M16.6 16.6l2.1 2.1M5.3 18.7l2.1-2.1M16.6 7.4l2.1-2.1" },
            { "cards", "M8 3h9v14H8zM5 7v14h9" },
            { "journal", "M4 5c3-1 6-1 8 1v14c-2-2-5-2-8-1zM20 5c-3-1-6-1-8 1v14c2-2 5-2 8-1z" },
            { "hourglass", "M7 3h10M7 21h10M8 3c0 5 8 6 8 9s-8 4-8 9M16 3c0 5-8 6-8 9s8 4 8 9" },
            { "stairs", "M3 20h5v-5h5v-5h5V5h3" },
            { "miasma", "M3 9c3-3 6 3 9 0s6 3 9 0M3 15c3-3 6 3 9 0s6 3 9 0" },
            { "heart", "M12 21s-8-5-8-11a4.5 4.5 0 018-2.8A4.5 4.5 0 0120 10c0 6-8 11-8 11z" },
            { "pip", "M12 6a6 6 0 110 12a6 6 0 010-12z" },
            { "person", "M12 4a3.5 3.5 0 110 7a3.5 3.5 0 010-7zM5 21c0-4 3-7 7-7s7 3 7 7" },
            { "seal", "M9 3h6v6H9zM9 9l-3 4h12l-3-4M4 13h16v4H4zM6 21h12" },
            { "tool", "M14.5 4a5 5 0 00-4.6 6.9L4 16.8 7.2 20l5.9-5.9A5 5 0 0019.9 9.5l-3 3-3.4-.9-.9-3.4 3-3z" },
            { "page", "M6 3h9l4 4v14H6zM15 3v4h4M9 12h7M9 16h5" },
            { "caution", "M12 4L21 20H3zM12 10v4.5M12 17.4h.01" },
            // consumables (DungeonContent ItemCatalogue ids)
            { "joka_no_ko", "M7 21h10M8.5 21c0-2.2 1.4-3.5 3.5-3.5s3.5 1.3 3.5 3.5M12 17.5V15M12 12c-2-1.6 2-3 0-4.6S12 4.6 12 3" },
            { "yakuso", "M12 21V10M12 10c0-4 3-6.5 7-6.5 0 4-3 6.5-7 6.5zM12 15c0-3-2.2-5-6-5 0 3 2.2 5 6 5z" },
            { "koi_hoshiniku", "M15 3.5a5.5 5.5 0 015.5 5.5c0 3.8-3.6 6.2-7.6 6.2L9.8 18.3 7.5 18 7.2 15.7l3-3C10.2 8 11.6 3.5 15 3.5zM5.6 17.2a1.6 1.6 0 11-2 2" },
            { "wasuremizu", "M9.5 3h5M10.5 3v5.5L5.4 17.4A2.4 2.4 0 007.5 21h9a2.4 2.4 0 002.1-3.6L13.5 8.5V3M7.6 15h8.8" },
            { "shirube_no_ishi", "M5 15.5L8 7l7-2.5 5 6.5-2 8.5H8zM9.5 13l3-2 3 2" },
            { "pouch", "M8 7h8l3 4v6a4 4 0 01-4 4H9a4 4 0 01-4-4v-6zM9 7L8 4h8l-1 3" },
        };

        // Unity addition (#1029): items the C# catalogue has and the JS table does not. Kept out of Table, whose names and
        // strings are pinned to the JS (DataTablesTests); drawn in the same 24 × 24 line style.
        private static readonly string[,] UnityTable =
        {
            // 早駆けの丸薬 (#888 replaced 浄化の香): a slanted capsule with its seam and three trailing speed lines
            { "hayagake_no_gan", "M7.9 11.9L13.9 5.9A3 3 0 0118.1 10.1L12.1 16.1A3 3 0 017.9 11.9zM10.9 8.9l4.2 4.2M6 18l-3 3M5 14.5l-2 2M9.5 19l-2 2" },
            // the consumables of a battle (battle_core_v4.md §9.2)
            { "ryushi", "M6 11h12l-1.5 9h-9zM5 8h14v3H5zM12 2c1.6 2 1.6 3.4 0 4.4c-1.6-1-1.6-2.4 0-4.4z" },
            { "haidama", "M18 14a6 6 0 11-12 0a6 6 0 0112 0zM12 8V5l3-2M8 14h3M13 17h2" },
            { "kazakiribane", "M4 20L9 15M9 15c-1-6 3-11 11-12c0 8-5 13-11 12zM9 15l7-8" },
            // against straying in a wood (dungeon_exploration_v4.md §3.4)
            { "ryukotsu_no_rashin", "M20 12a8 8 0 1 1-16 0a8 8 0 1 1 16 0zM15.5 8.5 13 13l-4.500 2.500L11 11zM12 4V2" },
            { "mejirushi_no_himo", "M17 8a5 3 0 1 1-10 0a5 3 0 1 1 10 0zM7 8v7c0 1.700 2.200 3 5 3s5-1.300 5-3V8M7 11.500c0 1.700 2.200 3 5 3s5-1.300 5-3M16 17l3 4M14 18l1 4" },
            // the events a place is known to hold before it is entered
            { "chest", "M4 11a5 5 0 015-5h6a5 5 0 015 5v8H4zM4 12h16M10.5 10.5h3v4h-3z" },
            { "altar", "M4 9h16v3H4zM7 12v6M17 12v6M4 18h16v3H4zM12 2c1.600 2 1.600 3.400 0 4.400c-1.600-1-1.600-2.400 0-4.400z" },
        };

        // js: scenes/explore/icons.js:41 FILLED
        private static readonly HashSet<string> FilledSet = new HashSet<string>(StringComparer.Ordinal) { "heart", "pip" };

        private static readonly Dictionary<string, string> PathMap = DsIcons.ToMap(Table);
        private static readonly string[] NameList = DsIcons.Column(Table);
        private static readonly Dictionary<string, string> UnityPathMap = DsIcons.ToMap(UnityTable);

        /// <summary>The fallback of an unknown name (icons.js:55 `EXPLORE_ICONS[name] || EXPLORE_ICONS.pouch`).</summary>
        public const string Fallback = "pouch";

        /// <summary>EXPLORE_ICONS' names in the JS order (the Unity additions are not among them).</summary>
        public static IReadOnlyList<string> Names => NameList;
        /// <summary>EXPLORE_ICONS, byte-identical to the JS (the Unity additions are not among them).</summary>
        public static IReadOnlyDictionary<string, string> Paths => PathMap;
        /// <summary>The Unity additions: icons for item ids the JS table lacks.</summary>
        public static IReadOnlyDictionary<string, string> UnityPaths => UnityPathMap;
        public static IReadOnlyCollection<string> Filled => FilledSet;

        public static bool Has(string name) => name != null && (PathMap.ContainsKey(name) || UnityPathMap.ContainsKey(name));
        public static bool IsFilled(string name) => name != null && FilledSet.Contains(name);

        /// <summary>
        /// js: scenes/explore/icons.js:47 ico(): the path of `name` (pouch when unknown), filled for heart / pip
        /// unless <paramref name="outline"/> (opts.outline draws them stroked). A Unity addition is found too.
        /// </summary>
        public static IconDef Get(string name, bool outline = false)
        {
            string d = name != null && (PathMap.TryGetValue(name, out string p) || UnityPathMap.TryGetValue(name, out p))
                ? p : PathMap[Fallback];
            return new IconDef(name, d, IconDef.Box24, IsFilled(name) && !outline);
        }

        /// <summary>js: scenes/explore/icons.js:73 itemIcon(): the icon of a consumable or tool id, falling back to the pouch.</summary>
        public static string ItemIcon(string id) => Has(id) ? id : Fallback;
    }
}
