// 支度の卓 of the command battle (battle-visual-v1 §4.10). Its fights hold no cards and its techniques are chosen on the way
// down (PrepTable), so the table is the shelf of tools and consumables over the whole left, each thing beside its name and
// what it does, and the pack on the right. What it does not place is DepartTable's.
using System;
using InheritanceCore;

namespace Trial.Bridge
{
    public static class SupplyTable
    {
        public const int Columns = 3, Rows = 3;
        public const float CellGap = 12f, HeadH = 32f, GroupGap = 26f;

        public static readonly TableBox Shelf = new TableBox(DepartTable.CardsX, DepartTable.Pack.Y, DepartTable.CardsW, DepartTable.Pack.H);

        private const float PadX = 24f, PadY = 20f;

        private static readonly TableBox Inside = new TableBox(Shelf.X + PadX, Shelf.Y + PadY, Shelf.W - 2f * PadX, Shelf.H - 2f * PadY);

        public static readonly float CellW = (Inside.W - CellGap * (Columns - 1)) / Columns;

        /// <summary>Both groups share what their headings leave of the shelf's height.</summary>
        public static readonly float CellH = ((Inside.H - GroupGap) / 2f - HeadH - Rows * CellGap) / Rows;

        private static float GroupH => HeadH + Rows * (CellGap + CellH);

        public static readonly TableBox ToolsHead = new TableBox(Inside.X, Inside.Y, Inside.W, HeadH);
        public static readonly TableBox ConsumablesHead = new TableBox(Inside.X, Inside.Y + GroupH + GroupGap, Inside.W, HeadH);

        public static TableBox ToolItem(int index) => Cell(ToolsHead, index);

        public static TableBox ConsumableItem(int index) => Cell(ConsumablesHead, index);

        private static TableBox Cell(TableBox head, int index)
        {
            if (index < 0 || index >= Columns * Rows) throw new ArgumentOutOfRangeException(nameof(index), index, "0 to " + (Columns * Rows - 1) + ".");
            return new TableBox(head.X + index % Columns * (CellW + CellGap), head.Bottom + CellGap + index / Columns * (CellH + CellGap), CellW, CellH);
        }

        // ---- inside a cell ----

        public const float SocketX = 8f;
        public static readonly float SocketY = (CellH - DepartTable.SocketSize) / 2f;

        private const float TextGap = 14f, NameLine = 24f, EffectLine = 22f;
        public const int EffectLines = 2;
        public const string EffectCss = "font: 400 16px/22px var(--font-body);";

        private static readonly float TextX = SocketX + DepartTable.SocketSize + TextGap;
        private static readonly float TextY = (CellH - NameLine - 4f - EffectLines * EffectLine) / 2f;

        private static readonly float TextW = CellW - TextX - SocketX;
        private const float CountW = 28f;

        public static readonly TableBox ItemName = new TableBox(TextX, TextY, TextW - CountW, NameLine);

        /// <summary>×n, at the end of the name's line: at the socket's corner it ran into the name.</summary>
        public static readonly TableBox ItemCount = new TableBox(ItemName.Right, TextY, CountW, NameLine);

        public static readonly TableBox ItemEffect = new TableBox(TextX, ItemName.Bottom + 4f, TextW, EffectLines * EffectLine);

        // ---- the pack, moved up over the pile's place, its reading panel down over the preset decks' ----

        private static readonly float Up = DepartTable.ToolHead.Y - DepartTable.PackContent.Y;

        public static readonly TableBox ToolHead = Raised(DepartTable.ToolHead);
        public static readonly TableBox ToolSlots = Raised(DepartTable.ToolSlots);
        public static readonly TableBox ConsumableHead = Raised(DepartTable.ConsumableHead);
        public static readonly TableBox ConsumableSlots = Raised(DepartTable.ConsumableSlots);

        public static readonly TableBox Reader = new TableBox(DepartTable.Reader.X, DepartTable.Reader.Y - Up, DepartTable.Reader.W,
            DepartTable.Status.Y - DepartTable.PackGap - DepartTable.Reader.Y + Up);

        public static readonly TableBox ReaderContent = new TableBox(DepartTable.ReaderContent.X, DepartTable.ReaderContent.Y - Up, DepartTable.ReaderContent.W,
            DepartTable.ReaderContent.H + Reader.H - DepartTable.Reader.H);

        public static TableBox BonusTag(float contentW) => Raised(DepartTable.BonusTag(contentW));

        private static TableBox Raised(TableBox b) => new TableBox(b.X, b.Y - Up, b.W, b.H);

        // ---- words ----

        public const string ToolsWord = "道具";
        public const string ConsumablesWord = "消耗品";
        public const string PickHint = "品を押すと、荷に入ります。カーソルを置くと、ここに説明が出ます。";

        public static HeaderContent BandOf(Lineage lineage = null)
        {
            HeaderContent c = HeaderContent.ForTable(null, DepartGate.MaxHpOf(lineage, true), DepartGate.MaxStaminaOf(lineage, true), 0);
            c.WithLight(DepartGate.LightOf(lineage)).OwnedCards = HeaderButtonState.Hidden;
            return c;
        }
    }
}
