// What a landmark's own event asks of the record (encounters_and_rewards_v4.md §5.1; ExplorationSession.Landmarks.cs decides when).
using System;
using System.Collections.Generic;
using System.Linq;
using CommandCore;
using DungeonCore;
using InheritanceCore;

namespace Exploration.Bridge
{
    public sealed partial class Expedition : ILandmarkKeeper
    {
        private const ulong LandmarkSalt = 0x3C6EF372FE94F82BUL, ScrollSalt = 0xA54FF53A5F1D36F1UL;

        private static readonly int FullyGrown = CommandRules.UsesToGrow[CommandRules.UsesToGrow.Count - 1];

        private int _blessing;

        private DungeonCore.IRng LandmarkRng(int layer, int nodeId) => new DungeonCore.SeededRng(RewardSeed(Session.RunSeed, layer, nodeId) ^ LandmarkSalt);

        public bool LacksTechnique(int layer) => CommandGrowth.FindTechnique(TechniqueRecord, layer, LandmarkRng(layer, 0)) != null;

        public string LearnAt(int layer, int nodeId)
        {
            SyncLife();
            return FindTechnique(layer, LandmarkRng(layer, nodeId));
        }

        public bool LacksScroll(int layer) => CommandGrowth.LacksScroll(TechniqueRecord, layer);

        public string FindScrollPartAt(int layer, int nodeId)
        {
            SyncLife();
            return Keep(CommandGrowth.FindScrollPart(_record, layer, ScrollRng(layer, nodeId)));
        }

        // Its own draw, so that what else a place gives is as it was.
        private DungeonCore.IRng ScrollRng(int layer, int nodeId) => new DungeonCore.SeededRng(RewardSeed(Session.RunSeed, layer, nodeId) ^ ScrollSalt);

        private string Keep(ScrollFind find)
        {
            if (find == null) return null;
            _record = find.Record;
            return ExplorationText.FoundScroll(find.Words, find.Whole);
        }

        public void Bless(int guard)
        {
            SyncLife();
            _blessing = guard;
        }

        public IReadOnlyList<TechniqueName> CarvedAt(int layer, int nodeId, int count)
        {
            CommandRecord record = TechniqueRecord;
            List<string> left = CommandGrowth.KitFor(record, layer).Commands.Where(id => !record.Practice.TryGetValue(id, out int uses) || uses < FullyGrown).ToList();
            DungeonCore.IRng rng = LandmarkRng(layer, nodeId);
            var shown = new List<TechniqueName>();
            while (shown.Count < count && left.Count > 0)
            {
                int at = rng.NextInt(0, left.Count);
                shown.Add(new TechniqueName(left[at], CommandCatalog.Get(left[at]).Name));
                left.RemoveAt(at);
            }
            return shown;
        }

        public void Practise(string techniqueId, int uses)
        {
            SyncLife();
            _record = _record.WithPractice(Enumerable.Repeat(techniqueId, uses));
        }

        public string ItemAt(int layer, int nodeId) => BattleRewards.DrawConsumable(layer, LandmarkRng(layer, nodeId));
    }
}
