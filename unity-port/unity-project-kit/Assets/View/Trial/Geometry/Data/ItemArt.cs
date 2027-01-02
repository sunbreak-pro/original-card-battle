// The painted pictures of the tools and consumables (tools_and_consumables_v4.md §5.1): in colour with their own dark edge, so
// they are neither tinted nor edged by the code. Pure C#: which ids have a picture and where it lies. The kit loads them
// (ItemPicture) and the screens draw their line icon where a picture is missing.
using System;
using System.Collections.Generic;

namespace Trial.Geometry
{
    public static class ItemArt
    {
        /// <summary>The folder under Resources.</summary>
        public const string Prefix = "ItemIcon/";

        /// <summary>The ItemCatalogue ids with a picture, in its order.</summary>
        public static readonly IReadOnlyList<string> Ids = Array.AsReadOnly(new[]
        {
            "kaerimichi_no_ito", "hiyomi_no_suna", "utsushi_no_tobari", "toshin_no_kakera",
            "maai_no_kutsu", "ikitsugi_no_fue", "ryurin_no_kakera", "ryugo_no_fu", "ryukotsu_no_rashin",
            "hayagake_no_gan", "yakuso", "koi_hoshiniku", "wasuremizu", "shirube_no_ishi",
            "ryushi", "haidama", "kazakiribane", "mejirushi_no_himo",
        });

        /// <summary>The 強敵の戦利品 (Exploration.Bridge.Keepsakes).</summary>
        public static readonly IReadOnlyList<string> Keepsakes = Array.AsReadOnly(new[]
        {
            "keepsake_spear", "keepsake_fang", "keepsake_crown", "keepsake_cap", "keepsake_seed", "keepsake_wing", "keepsake_string", "keepsake_claw",
        });

        /// <summary>The items a 火種 is exchanged for (Trial.Bridge.EmberItems).</summary>
        public static readonly IReadOnlyList<string> EmberItems = Array.AsReadOnly(new[]
        {
            "ember_flint", "ember_charm", "ember_flask", "ember_sundial", "ember_ladder", "ember_map",
        });

        /// <summary>石板のかけら, which is no item: it is counted, not carried.</summary>
        public const string Shard = "shard";

        /// <summary>Under Resources, no extension; null for an id without a picture (an icon's name, no item).</summary>
        public static string PathOf(string id)
        {
            if (id == Shard) return Prefix + id;
            foreach (string known in Ids) if (known == id) return Prefix + id;
            foreach (string known in EmberItems) if (known == id) return Prefix + id;
            foreach (string known in Keepsakes) if (known == id) return Prefix + id;
            return null;
        }
    }
}
