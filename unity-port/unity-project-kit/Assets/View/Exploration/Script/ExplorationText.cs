// Every word the exploration screen prints about a node kind, an item or a number. UI text is
// Japanese (CLAUDE.md); the numbers are passed in, never worked out here.
using System;
using System.Linq;
using System.Text.RegularExpressions;
using DungeonContent;
using DungeonCore;

namespace Exploration
{
    public static partial class ExplorationText
    {
        /// <summary>The one-character stand-in for a node's icon until #90's art arrives.</summary>
        public static string Glyph(NodeKind kind) => kind switch
        {
            NodeKind.Battle => "戦",
            NodeKind.Elite => "精",
            NodeKind.Boss => "主",
            NodeKind.Rest => "休",
            NodeKind.Survey => "調",
            NodeKind.Event => "事",
            NodeKind.Trace => "痕",
            NodeKind.Carving => "彫",
            NodeKind.Unknown => "？",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        public static string KindLabel(NodeKind kind) => kind switch
        {
            NodeKind.Battle => "通常戦闘",
            NodeKind.Elite => "精鋭",
            NodeKind.Boss => "階層ボス",
            NodeKind.Rest => "休息",
            NodeKind.Survey => "情報収集",
            NodeKind.Event => "イベント",
            NodeKind.Trace => "死亡地点の痕跡",
            NodeKind.Carving => "秘跡の彫り",
            NodeKind.Unknown => "まだ見ぬ場所",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        /// <summary>The threat word a combat node shows (dungeon_exploration_v4.md §6.3). Empty for the rest.</summary>
        public static string Threat(NodeKind kind) => kind switch
        {
            NodeKind.Battle => "通常",
            NodeKind.Elite => "精鋭",
            NodeKind.Boss => "階層の主",
            _ => "",
        };

        public static string LayerTitle(int layer, string name) => $"第 {layer} 層　{name}";

        public const string UnknownEnemy = "？";

        public const string EmptySlot = "（空き）";

        public const string JournalButton = "手記（J）";

        /// <summary>The battle band's button for reading the map.</summary>
        public const string MapButton = "地図（M）";

        public const string CardsButton = "所持カード（C）";

        /// <summary>The gear of 設定・セーブ, in words until the design lane draws the icon.</summary>
        public const string SettingsButton = "設定（Esc）";

        public const string EndLifeButton = "この生を終える";

        public const string FarNode = "遠いノードは種別しか分かりません";

        /// <summary>The depth column's heading and the word under the layer the player is on (#1050).</summary>
        public const string DepthHeading = "深さ";

        public const string DepthHere = "今いる";

        /// <summary>A layer no life has reached: its number in the depth column, and the one line its card says.</summary>
        public const string UnknownLayer = "？";

        public const string LayerNotReached = "まだ到達していない";

        /// <summary>A layer of the regions an earlier life reached: which place it is depends on the region taken.</summary>
        public const string RegionLayerLine = "選んだ領域で、行き先が変わる";

        /// <summary>The sheet on the map's right (#1085): its heading and its foot.</summary>
        public const string KindSheetHeading = "この層の部屋";

        public const string KindSheetFoot = "琥珀の枠の部屋へ進めます";

        /// <summary>What waits in a kind of room, in one line of the sheet.</summary>
        public static string KindNote(NodeKind kind) => kind switch
        {
            NodeKind.Battle => "敵と戦う",
            NodeKind.Elite => "手ごわい敵と戦う。避けて通れる",
            NodeKind.Boss => "層の主と戦う。倒すと先へ進める",
            NodeKind.Rest => "体を休めるか、カードを鍛える",
            NodeKind.Survey => "この層の敵 1 種を、手記に詳しく書く",
            NodeKind.Event => "泉・宝箱・食事のどれかに出会う",
            NodeKind.Trace => "前の生の遺産を受け取る",
            NodeKind.Carving => "岩に彫られた、層の名を読む",
            NodeKind.Unknown => "入るまで、何があるか分からない",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        /// <summary>Over the calendar's bar while it runs (#1050).</summary>
        public const string CalendarHeading = "崩壊まで";

        /// <summary>An item's name from the catalogue. An id the catalogue does not know throws.</summary>
        public static string ItemName(string id) => Item(id).Name;

        /// <summary>The catalogue's note without the design-document pointers it carries for the team. An unknown id throws.</summary>
        public static string ItemNote(string id) => DocPointer.Replace(Item(id).Note ?? "", "").Trim();

        // Every id the screen holds comes from ItemCatalogue, so an unknown one is a bug upstream: it stops here, as
        // ItemCatalogue.Tool and Consumable do, rather than printing the raw id on screen (#598).
        private static ItemDef Item(string id) =>
            ItemCatalogue.All.FirstOrDefault(i => i.Id == id)
            ?? throw new ArgumentOutOfRangeException(nameof(id), id, "no such item in ItemCatalogue");

        private static readonly Regex DocPointer = new Regex(@"（[^（）]*\.md[^（）]*）");

        /// <summary>「7 → 6」.</summary>
        public static string Change(int before, int after) => $"{before} → {after}";
    }
}
