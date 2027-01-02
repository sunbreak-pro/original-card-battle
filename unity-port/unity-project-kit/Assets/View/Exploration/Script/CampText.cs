// 旅の拠点 on the map (CAMP_FACILITIES_DESIGN.md §7.9): its mark beside the entry, and the words the map says of it.
using DungeonCore;

namespace Exploration
{
    public sealed class CampMark
    {
        public CampMark(string name, bool first, MapPoint at)
        {
            Name = name;
            First = first;
            At = at;
        }

        public string Name { get; }
        public bool First { get; }

        /// <summary>The mark's middle, in the whole view's px.</summary>
        public MapPoint At { get; }

        /// <summary>The mark's picture: a camp's tent, or the 踊り場's stone arch.</summary>
        public string Art => First ? "ExploreMap/camp/first" : "ExploreMap/camp/landing";
    }

    public static class CampText
    {
        public const string MapName = "拠点";

        public static string NameOf(bool first) => first ? "森の入り口の野営地" : "石段の踊り場";

        public static string Hint(bool first) => NameOf(first) + "の印を押すと、支度ができます。入口の部屋を押すと、戦闘が始まります。";

        public static string SeenFromTheCamp(EventKind kind) => "拠点の見張り台から、「" + ExplorationText.EventName(kind) + "」があると分かった";

        public static string MarkedOnTheOldMap(EventKind kind) => "「古い地図」で、ここに「" + ExplorationText.EventName(kind) + "」があると分かっている";
    }
}
