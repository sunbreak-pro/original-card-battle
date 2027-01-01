// 灰の夢 in the middle of a run (CAMP_FACILITIES_DESIGN.md §7) and the lantern on the map (dungeon_exploration_v4.md §3.6). Every
// call answers false, and changes nothing, where it does not apply. Nothing here acts in a run without RunStart.Lantern.
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using DungeonCore;
using InheritanceCore;

namespace Exploration.Bridge
{
    public sealed partial class Expedition
    {
        public bool Dreams => FightsWithCommands && Session.HasDreams;

        /// <summary>灯 the encounter fought last gave, after the lantern's cap.</summary>
        public int LightWon { get; private set; }

        private DreamVisit Visit => Dreams ? Session.State.Dream : null;

        private int GainLight(int light)
        {
            int had = _record.Dream.Light;
            _record = _record.WithDream(_record.Dream.Gain(light));
            return _record.Dream.Light - had;
        }

        public int LanternLight => Dreams ? TechniqueRecord.Dream.Light : 0;

        public void GiveLight(int light)
        {
            SyncLife();
            for (int i = 0; i < light; i++) _record = _record.WithDream(_record.Dream.SpendLight());
        }

        public bool CanGlimpse(int layer) => BossMove(layer, out _) != null;

        public string Glimpse(int layer)
        {
            string move = BossMove(layer, out string boss);
            Write(boss, move);
            return ExplorationText.Glimpsed(Enemies.ById(boss).Name, Enemies.ById(boss).Actions[move].Name);
        }

        /// <summary>The first move of the layer's boss the journal lacks, or null.</summary>
        private string BossMove(int layer, out string boss)
        {
            string id = boss = LayerEncounters.Of(layer).Boss[0].EnemyIds.First();
            IReadOnlyList<string> seen = Moves.TryGetValue(id, out IReadOnlyList<string> had) ? had : new string[0];
            return Enemies.Find(id)?.Actions.Keys.FirstOrDefault(m => !seen.Contains(m));
        }

        private void Write(string enemyId, string move)
        {
            var moves = _moves.ToDictionary(m => m.Key, m => m.Value, System.StringComparer.Ordinal);
            moves[enemyId] = (moves.TryGetValue(enemyId, out IReadOnlyList<string> had) ? had : new string[0]).Append(move).ToList();
            _moves = moves;
            OpenPagesOfMoves();
        }

        public bool CanLightLantern => Dreams && TechniqueRecord.Dream.Light > 0 && Session.CanLightLantern;

        public bool LightLantern()
        {
            if (!CanLightLantern || !Session.LightLantern()) return false;
            _record = _record.WithDream(_record.Dream.SpendLight());
            return true;
        }

        public bool RestAtFire() => Visit != null && Session.RestInDream(TechniqueRecord.Dream.RestPercent);

        /// <summary>How many swords may still be pulled on this visit, in place of the fire's rest.</summary>
        public int SwordsLeft => Visit is { Rested: false } visit ? System.Math.Min(TechniqueRecord.Dream.SwordsPerRest - visit.Pulled, CommandGrowth.Ready(TechniqueRecord).Count) : 0;

        public bool PullSword(string chainId)
        {
            if (Visit == null || chainId == null || !CommandGrowth.CanLearn(TechniqueRecord, chainId) || !Session.PullSword(_record.Dream.SwordsPerRest)) return false;
            _record = CommandGrowth.Learn(_record, chainId, Session.State.Profile.Layer);
            return true;
        }

        public bool Wake() => Visit != null && Session.Wake();

        public bool PourLight()
        {
            if (Visit == null || TechniqueRecord.Dream.Light == 0) return false;
            _record = _record.WithDream(_record.Dream.Pour());
            return true;
        }

        public bool LightMark(StoneColumn column)
        {
            if (Visit == null || TechniqueRecord.Dream.WhyNot(column, _record.Shards) != MarkRefusal.None) return false;
            StonePowers before = _record.Dream.Powers;
            _record = _record.LightMark(column);
            StonePowers after = _record.Dream.Powers;
            Session.Grow(after.MaxHp - before.MaxHp, after.MaxStamina - before.MaxStamina, CommandGrowth.LanternOf(_record));
            return true;
        }

        public IReadOnlyList<string> EmbersWaiting =>
            Dreams ? DreamRules.EmbersWaiting(_startProofs.Concat(ProofsWon), TechniqueRecord.Dream) : new string[0];

        public bool PlaceEmber(string bossId, DreamFacility facility)
        {
            if (Visit == null || !EmbersWaiting.Contains(bossId) || !TechniqueRecord.Dream.CanChoose(facility)) return false;
            _record = _record.WithDream(_record.Dream.Place(bossId, facility));
            return true;
        }

        /// <summary>
        /// How many supplies 薬棚の小屋 still gives on this visit, as far as there is room: one on a night once it is
        /// strengthened, and after a boss as many as the slots take.
        /// </summary>
        public int SuppliesLeft
        {
            get
            {
                if (Visit == null || !TechniqueRecord.Dream.HutOpen) return 0;
                int room = RunLoadout.ConsumableSlots - Session.State.Loadout.Consumables.Count;
                return Visit.Cause == DreamCause.Boss ? room : System.Math.Min(room, _record.Dream.SuppliesPerRest - _record.Dream.Stocked);
            }
        }

        public bool StockSupply(string itemId)
        {
            if (SuppliesLeft <= 0 || !DreamRules.Supplies(_record.Dream).Contains(itemId)) return false;
            if (!Session.TakeConsumable(RunStart.Consumable(itemId))) return false;
            if (Visit.Cause == DreamCause.Night) _record = _record.WithDream(_record.Dream.Stock());
            return true;
        }

        /// <summary>手記の広間 reads after a boss; by night the journal is only looked at (§7.2).</summary>
        public bool CanReadMove => Visit is { Cause: DreamCause.Boss } && TechniqueRecord.Dream.Reads < _record.Dream.ReadsPerVisit;

        public bool ReadMove(string enemyId)
        {
            if (!CanReadMove || enemyId == null) return false;
            string move = DreamRules.Unread(Moves, enemyId).FirstOrDefault();
            if (move == null) return false;
            _record = _record.WithDream(_record.Dream.Read());
            Write(enemyId, move);
            return true;
        }
    }
}
