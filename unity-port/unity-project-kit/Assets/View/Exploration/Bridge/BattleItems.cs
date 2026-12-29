// The consumables of the exploration's slots as a battle reads them (battle_core_v4.md §9.2): one BattleItem per slot in the
// slots' order, so the index a battle uses is the slot it empties. The one place an ItemEffect turns into a BattleItemKind.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using DungeonContent;
using DungeonCore;

namespace Exploration.Bridge
{
    public static class BattleItems
    {
        public static IReadOnlyList<BattleItem> Of(RunLoadout loadout)
        {
            if (loadout == null) throw new ArgumentNullException(nameof(loadout));
            return loadout.Consumables.Select(c => Of(c.Id)).ToList();
        }

        /// <summary>One consumable by catalogue id. An item of the map keeps its slot as <see cref="BattleItemKind.None"/>.</summary>
        public static BattleItem Of(string id)
        {
            ItemDef def = ItemCatalogue.Consumable(id);
            (BattleItemKind kind, int amount) = def.Effect switch
            {
                ItemEffect.HealHp => (BattleItemKind.Heal, def.Amount),
                ItemEffect.RefillStamina => (BattleItemKind.Stamina, ItemEffects.StaminaInBattle),
                ItemEffect.Empower => (BattleItemKind.Empower, def.Amount),
                ItemEffect.DauntAll => (BattleItemKind.Daunt, def.Amount),
                ItemEffect.Stride => (BattleItemKind.Move, def.Amount),
                _ => (BattleItemKind.None, 0),
            };
            return new BattleItem(id, kind, amount) { Name = def.Name, Line = def.BattleLine ?? def.EffectLine };
        }

        /// <summary>The slots a fight emptied, in the order of use (<see cref="ItemUsed.Index"/>).</summary>
        public static IEnumerable<int> SpentIn(IReadOnlyList<BattleEvent> history) => history.OfType<ItemUsed>().Select(u => u.Index);
    }
}
