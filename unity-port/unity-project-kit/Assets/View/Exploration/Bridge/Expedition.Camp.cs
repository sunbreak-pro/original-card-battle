// 旅の拠点 in a run (CAMP_FACILITIES_DESIGN.md §7.9): what an explorer may do before a layer's entry battle. Every call answers
// false, and changes nothing, where it does not apply.
using System.Collections.Generic;
using System.Linq;
using DungeonContent;
using DungeonCore;

namespace Exploration.Bridge
{
    public sealed partial class Expedition
    {
        public bool AtCamp => FightsWithCommands && Session.AtCamp;

        /// <summary>Chooses anew, at 最初の拠点, what the run carries; the next run sets out with it too.</summary>
        public bool PackSupplies(IReadOnlyList<string> tools, IReadOnlyList<string> consumables)
        {
            int slots = Session.State.Loadout.ToolSlotCount;
            if (!AtCamp || !Session.IsFirstCamp || tools.Count > slots || consumables.Count > RunLoadout.ConsumableSlots) return false;
            IReadOnlyList<string> given = DreamRules.Supplies(TechniqueRecord.Dream);
            if (!tools.All(id => ItemCatalogue.Tools.Any(t => t.Id == id)) || !consumables.All(given.Contains)) return false;
            if (!Session.Repack(Loadouts.ToRunLoadout(Loadout.Of(tools, consumables, slots), slots))) return false;
            Tools = BattleTools(_startDeck, tools.Where(id => ItemCatalogue.Tool(id).Side == EffectSide.Battle).ToList());
            _record = _record.WithDream(_record.Dream.Packed(tools.Concat(consumables)));
            return true;
        }

        /// <summary>How many supplies 石段の踊り場 still gives, as far as there is room.</summary>
        public int SuppliesLeft => !AtCamp || Session.IsFirstCamp ? 0
            : System.Math.Min(RunLoadout.ConsumableSlots - Session.State.Loadout.Consumables.Count, TechniqueRecord.Dream.SuppliesPerCamp - TechniqueRecord.Dream.Stocked);

        public bool StockSupply(string itemId)
        {
            if (SuppliesLeft <= 0 || !DreamRules.Supplies(_record.Dream).Contains(itemId)) return false;
            if (!Session.TakeConsumable(RunStart.Consumable(itemId))) return false;
            _record = _record.WithDream(_record.Dream.Stock());
            return true;
        }

        public bool CanReadMove => AtCamp && TechniqueRecord.Dream.Reads < _record.Dream.ReadsPerCamp;

        public bool ReadMove(string enemyId)
        {
            if (!CanReadMove || enemyId == null) return false;
            string move = DreamRules.Unread(Moves, enemyId).FirstOrDefault();
            if (move == null) return false;
            _record = _record.WithDream(_record.Dream.Read());
            Write(enemyId, move);
            return true;
        }

        public bool Overlook(int nodeId) => AtCamp && Session.Overlook(nodeId);

        public bool SeeBossWay() => AtCamp && Session.SeeBossWay();
    }
}
