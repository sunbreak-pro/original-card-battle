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
        public int SwordsLeft => Visit is { Rested: false } visit ? System.Math.Min(DreamRecord.SwordsPerRest - visit.Pulled, CommandGrowth.Ready(TechniqueRecord).Count) : 0;

        public bool PullSword(string chainId)
        {
            if (Visit == null || chainId == null || !CommandGrowth.CanLearn(TechniqueRecord, chainId) || !Session.PullSword(DreamRecord.SwordsPerRest)) return false;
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

        /// <summary>Whether beating this boss gives its 火種: the first time only.</summary>
        public bool LeavesEmber(string bossId) => Dreams && !_startProofs.Contains(bossId) && DreamRules.EmbersWaiting(new[] { bossId }, TechniqueRecord.Dream).Count > 0;

        /// <summary>The techniques found since this run began, then the chains, in the order they were.</summary>
        public IReadOnlyList<string> FoundThisRun =>
            TechniqueRecord.Techniques.Except(_startRecord.Techniques)
                .Concat(TechniqueRecord.Found.Select(f => f.ChainId).Except(_startRecord.Found.Select(f => f.ChainId))).ToList();

        public bool PlaceEmber(string bossId, EmberGift gift)
        {
            if (Visit == null || !EmbersWaiting.Contains(bossId) || TechniqueRecord.Dream.Has(gift)) return false;
            _record = _record.WithDream(_record.Dream.Place(bossId, gift));
            Session.Grow(0, 0, CommandGrowth.LanternOf(_record));
            return true;
        }

        private bool _foughtAgain;

        /// <summary>The encounter was lost, and a 火種 lets it be fought from its start once a run. <see cref="Return"/> gives that up.</summary>
        public bool CanFightAgain => Dreams && Battle is { Over: true, Lost: true } && TechniqueRecord.Dream.Has(EmberGift.FightAgain) && !_foughtAgain;

        /// <summary>
        /// Drops the lost encounter, so that StartEncounter begins it anew with the HP, the stamina and the items it was
        /// entered with. Only the moves seen in it stay in the journal.
        /// </summary>
        public bool FightAgain()
        {
            if (!CanFightAgain) return false;
            if (Trial) WriteMoves(Battle);
            _foughtAgain = true;
            Battle = null;
            return true;
        }
    }
}
