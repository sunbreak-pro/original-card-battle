// 荷づくり (CAMP_FACILITIES_DESIGN.md §7.9): the crate of 最初の拠点 opened over the pack, as Trial.Meta's CampPackView draws it. A thing pressed
// on the sheet goes into the pack and one pressed in its frame comes out again; the run carries it once the pack is taken.
using System;
using System.Collections.Generic;
using System.Linq;
using DungeonContent;
using Exploration;
using Exploration.Bridge;

namespace Trial.Bridge
{
    /// <summary>A thing on the sheet.</summary>
    public sealed class CampPackItem
    {
        public string Id = "", Name = "", Effect = "";

        /// <summary>It waits for a 火種.</summary>
        public bool Locked;

        /// <summary>How many of it are in the pack.</summary>
        public int Count;
    }

    public sealed class CampPack
    {
        // ---- the board, which is the pack's page's -------------------------------------------------------------------

        public static readonly TableBox Board = new TableBox(160f, 132f, 1600f, 820f);

        // From here on, from the board's corner.
        public static readonly TableBox Sheet = new TableBox(56f, 112f, 1010f, 640f), Reader = new TableBox(1104f, 506f, 436f, 156f);
        public const float TitleX = 66f, TitleY = 36f, HintX = 290f, HintY = 58f;
        public const float FrameSize = 72f, FramePicture = 50f, SlotSize = 120f, SlotPicture = 84f;
        public const float ButtonY = 682f, ButtonH = 72f, TakeW = 262f, CloseW = 158f, TakeX = 1104f, CloseX = TakeX + TakeW + 16f;

        private const float ItemX = 90f, ItemStep = 318f, ItemW = 306f, RowStep = 84f, HeadLine = 44f, SlotX = 1110f, SlotRoom = 404f;
        public const float ToolsY = 132f, ConsumablesY = 440f, ToolSlotsY = 124f, ConsumableSlotsY = 316f;
        private const int Columns = 3;

        public static TableBox ToolItem(int index) => ItemAt(ToolsY, index);
        public static TableBox ConsumableItem(int index) => ItemAt(ConsumablesY, index);

        private static TableBox ItemAt(float y, int index) => new TableBox(ItemX + index % Columns * ItemStep, y + HeadLine + index / Columns * RowStep, ItemW, FrameSize);

        public static (float X, float Y) ToolsHead => (ItemX, ToolsY);
        public static (float X, float Y) ConsumablesHead => (ItemX, ConsumablesY);
        public static (float X, float Y) ToolSlotsHead => (SlotX, ToolSlotsY);
        public static (float X, float Y) ConsumableSlotsHead => (SlotX, ConsumableSlotsY);

        /// <summary>A frame of the pack: three stand in full size, and a fourth makes all of them smaller.</summary>
        public static TableBox Slot(bool tool, int index, int of)
        {
            float size = of <= 3 ? SlotSize : (SlotRoom - (of - 1) * 10f) / of, step = of <= 1 ? 0f : (SlotRoom - size) / (of - 1);
            return new TableBox(SlotX + index * step, (tool ? ToolSlotsY : ConsumableSlotsY) + HeadLine + (SlotSize - size) / 2f, size, size);
        }

        // ---- the words -----------------------------------------------------------------------------------------------

        public const string Title = "荷づくり", Hint = "荷箱の品を押すと、リュックに入ります。", ToolsWord = "道具", ConsumablesWord = "消耗品";
        public const string TakeWord = "この品を持つ", CloseWord = "閉じる", LockedLine = "火種で増やせる";
        public const string LockedNote = "灰の夢で石板に火種を納め、「旅の拠点の品を増やす」を選ぶと、持っていけます。";
        public const string ReaderHint = "カーソルを置いた品の説明が、ここに出ます。入れた品は、枠を押すと戻せます。";

        /// <summary>An item's effect in a few words.</summary>
        public static string EffectOf(string id) => ItemCatalogue.All.First(i => i.Id == id).EffectLine;

        public string ToolsCount => ToolsWord + "　" + _tools.Count + "/" + _stay.ToolSlots;
        public string ConsumablesCount => ConsumablesWord + "　" + _consumables.Count + "/" + ConsumableSlots;

        /// <summary>What the slip of paper says about the thing under the pointer: its name, then a line.</summary>
        public static string NoteOf(CampPackItem item) => item.Locked ? LockedNote : ExplorationText.PlayerNote(item.Id);

        // ---- what is chosen ------------------------------------------------------------------------------------------

        private readonly CampStay _stay;
        private readonly List<string> _tools, _consumables;

        public CampPack(CampStay stay)
        {
            _stay = stay ?? throw new ArgumentNullException(nameof(stay));
            _tools = stay.Tools.ToList();
            _consumables = stay.Consumables.ToList();
        }

        public int ToolSlots => _stay.ToolSlots;
        public static int ConsumableSlots => DungeonCore.RunLoadout.ConsumableSlots;

        /// <summary>What is in the pack, in the order it went in.</summary>
        public IReadOnlyList<string> Tools => _tools;
        public IReadOnlyList<string> Consumables => _consumables;

        public IReadOnlyList<CampPackItem> ToolItems => ItemCatalogue.Tools.Select(t => Of(t, _tools, false)).ToList();

        public IReadOnlyList<CampPackItem> ConsumableItems
        {
            get
            {
                IReadOnlyList<string> given = DreamRules.Supplies(_stay.Dream);
                return ItemCatalogue.Consumables.Select(c => Of(c, _consumables, !given.Contains(c.Id))).OrderBy(c => c.Locked).ToList();
            }
        }

        private static CampPackItem Of(ItemDef def, IEnumerable<string> held, bool locked) =>
            new CampPackItem { Id = def.Id, Name = def.Name, Effect = locked ? LockedLine : def.EffectLine, Locked = locked, Count = held.Count(h => h == def.Id) };

        /// <summary>Puts one in; false where it is locked or no frame is empty.</summary>
        public bool Add(string id)
        {
            bool tool = ItemCatalogue.Tools.Any(t => t.Id == id);
            if (!tool && ConsumableItems.Any(c => c.Id == id && c.Locked)) return false;
            List<string> into = tool ? _tools : _consumables;
            if (into.Count >= (tool ? ToolSlots : ConsumableSlots)) return false;
            into.Add(id);
            return true;
        }

        public void TakeOut(bool tool, int index) => (tool ? _tools : _consumables).RemoveAt(index);

        /// <summary>The run carries what is in the pack from here on.</summary>
        public void Take() => _stay.Pack(_tools, _consumables);
    }
}
