using System.Collections.Generic;
using System.Linq;
using DungeonContent;
using NUnit.Framework;

namespace Trial.Bridge.Tests
{
    public sealed class SupplyTableTests
    {
        private static void AssertApartInside(TableBox outer, params TableBox[] boxes)
        {
            for (int i = 0; i < boxes.Length; i++)
            {
                Assert.That(boxes[i].Inside(outer), Is.True, i + " " + boxes[i]);
                for (int j = i + 1; j < boxes.Length; j++) Assert.That(boxes[i].Overlaps(boxes[j]), Is.False, boxes[i] + " overlaps " + boxes[j]);
            }
        }

        [Test]
        public void TheShelf_HoldsEveryToolAndConsumable_UnderItsHeading()
        {
            var boxes = new List<TableBox> { SupplyTable.ToolsHead, SupplyTable.ConsumablesHead };
            boxes.AddRange(Enumerable.Range(0, ItemCatalogue.Tools.Count).Select(SupplyTable.ToolItem));
            boxes.AddRange(Enumerable.Range(0, ItemCatalogue.Consumables.Count).Select(SupplyTable.ConsumableItem));
            AssertApartInside(SupplyTable.Shelf, boxes.ToArray());
            Assert.That(SupplyTable.Shelf.Overlaps(DepartTable.Pack) || SupplyTable.Shelf.Overlaps(DepartTable.Band), Is.False);
        }

        [Test]
        public void ACell_HoldsThePictureTheNameAndTheWholeEffect()
        {
            var cell = new TableBox(0f, 0f, SupplyTable.CellW, SupplyTable.CellH);
            AssertApartInside(cell, new TableBox(SupplyTable.SocketX, SupplyTable.SocketY, DepartTable.SocketSize, DepartTable.SocketSize), SupplyTable.ItemName, SupplyTable.ItemCount, SupplyTable.ItemEffect);
            foreach (ItemDef item in ItemCatalogue.Tools.Concat(ItemCatalogue.Consumables))
            {
                // A full-width letter is as wide as its size; a phrase carried to the next line leaves up to four behind.
                Assert.That(item.EffectLine.Length * 16f, Is.LessThanOrEqualTo(SupplyTable.EffectLines * (SupplyTable.ItemEffect.W - 4f * 16f)), item.EffectLine);
                Assert.That(item.Name.Length * 20f, Is.LessThanOrEqualTo(SupplyTable.ItemName.W), item.Name);
            }
        }

        [Test]
        public void ThePack_StandsWithoutThePileAndThePresets()
        {
            AssertApartInside(DepartTable.PackContent, SupplyTable.ToolHead, SupplyTable.ToolSlots, SupplyTable.ConsumableHead, SupplyTable.ConsumableSlots,
                SupplyTable.Reader, DepartTable.Status, DepartTable.SetOut);
            Assert.That(SupplyTable.ToolHead.Y, Is.EqualTo(DepartTable.PackContent.Y));
            Assert.That(SupplyTable.ReaderContent.Inside(SupplyTable.Reader), Is.True);
            Assert.That(SupplyTable.BandOf().OwnedCards, Is.EqualTo(HeaderButtonState.Hidden));
        }
    }
}
