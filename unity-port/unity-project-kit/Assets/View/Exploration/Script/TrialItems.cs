// Trial extension (port of the browser trial's src/bridge/explorationScript/TrialItems.js; docs/EXTENSIONS.md
// 「探索の持ち物とイベント」): the catalogue's items as the exploration core carries them. The C# RunLoadout holds
// the calendar tools and the consumables RunStart.Consumable maps (#651, #888); trial mode carries
// every tool and consumable of tools_and_consumables_v4.md §2 / §3, each as the ReliefKind that says what the core
// does with it. The amounts are the catalogue's.
using DungeonContent;
using DungeonCore;

namespace Exploration
{
    public static class TrialItems
    {
        /// <summary>ItemEffect → the ReliefKind the exploration core reads.</summary>
        // js: bridge/explorationScript/TrialItems.js:10
        private static ReliefKind KindOf(ItemEffect effect)
        {
            switch (effect)
            {
                case ItemEffect.EntryDayFree: return ReliefKind.EntryDay;
                case ItemEffect.ShortHandover: return ReliefKind.Return;
                case ItemEffect.NextStepFree: return ReliefKind.Haste;
                case ItemEffect.ChooseSurveyTarget: return ReliefKind.Survey;
                case ItemEffect.InterludeHeal: return ReliefKind.Interlude;
                case ItemEffect.HealHp: return ReliefKind.HealHp;
                case ItemEffect.MaxStamina: return ReliefKind.MaxStamina;
                case ItemEffect.RefillStamina: return ReliefKind.RefillStamina;
                case ItemEffect.Teleport: return ReliefKind.Teleport;
                case ItemEffect.SteadyPace: return ReliefKind.Compass;
                case ItemEffect.MarkTrail: return ReliefKind.Marker;
                // 間合いの履 / 息継ぎの笛 / 竜鱗の欠片 / 竜語の符 act in battle (Expedition's battleToolIds); the
                // exploration carries them for the slot count and the list of tools only. 竜脂 / 灰玉 / 風切り羽 are used
                // inside a battle (BattleItems) and only fill a slot here.
                default: return ReliefKind.Battle;
            }
        }

        /// <summary>One catalogue item (ItemDef) as the core's ReliefItem.</summary>
        // js: bridge/explorationScript/TrialItems.js:29
        public static ReliefItem ReliefOf(ItemDef def) => new ReliefItem(def.Id, KindOf(def.Effect), def.Amount);

        /// <summary>A consumable by catalogue id, as the core's ReliefItem.</summary>
        // js: bridge/explorationScript/TrialItems.js:34
        public static ReliefItem Consumable(string id) => ReliefOf(ItemCatalogue.Consumable(id));

        /// <summary>A tool by catalogue id, as the core's ReliefItem.</summary>
        // js: bridge/explorationScript/TrialItems.js:39
        public static ReliefItem Tool(string id) => ReliefOf(ItemCatalogue.Tool(id));
    }
}
