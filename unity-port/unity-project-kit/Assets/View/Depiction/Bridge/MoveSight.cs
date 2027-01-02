// Which of an enemy's actions the player has seen (2026-12-29 Koudai-san: the journal writes an enemy's moves one by one,
// as they are seen). Read off the core's events alone, so the battle on screen and the expedition that brings its result
// home come to the same answer. Two things show an action: the enemy does it, or a 観察 is played while its omen stands.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;

namespace Depiction.Bridge
{
    public sealed class MoveSight
    {
        private sealed class Unit
        {
            public string EnemyId;
            public string Omen;
            public string Plan;
        }

        private readonly List<Unit> _units;
        private readonly Dictionary<string, List<string>> _known = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        /// <param name="enemyIds">The fight's enemies in the core's order.</param>
        /// <param name="known">What the journal held as the fight began, action ids by enemy id; null for nothing.</param>
        public MoveSight(IEnumerable<string> enemyIds, IReadOnlyDictionary<string, IReadOnlyList<string>> known = null)
        {
            if (enemyIds == null) throw new ArgumentNullException(nameof(enemyIds));
            _units = enemyIds.Select(id => new Unit { EnemyId = id }).ToList();
            if (known == null) return;
            foreach (KeyValuePair<string, IReadOnlyList<string>> pair in known) _known[pair.Key] = pair.Value.ToList();
        }

        /// <summary>The actions seen so far by enemy id, each enemy's in the order they were seen.</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> Known =>
            _known.ToDictionary(p => p.Key, p => (IReadOnlyList<string>)p.Value.ToList(), StringComparer.Ordinal);

        public bool Knows(string enemyId, string actionId) =>
            enemyId != null && _known.TryGetValue(enemyId, out List<string> seen) && seen.Contains(actionId);

        /// <summary>Every action of the enemy has been seen.</summary>
        public static bool KnowsAll(string enemyId, IReadOnlyCollection<string> seen) =>
            seen != null && Enemies.ById(enemyId).Actions.Keys.All(seen.Contains);

        public MoveSight Read(IEnumerable<BattleEvent> events)
        {
            foreach (BattleEvent ev in events) Read(ev);
            return this;
        }

        public void Read(BattleEvent ev)
        {
            switch (ev)
            {
                case OmenSet set:
                    At(set.Unit).Omen = set.Omen.ActionId;
                    if (set.Decided) At(set.Unit).Plan = null;
                    break;
                case PlanSet set:
                    At(set.Unit).Plan = set.Plan.ActionId;
                    break;
                case PlanChanged changed:
                    At(changed.Unit).Plan = changed.Now.ActionId;
                    break;
                case ActionExecuted done when done.Actor == Actor.Enemy:
                    See(At(done.Unit).EnemyId, done.Action.Id);
                    break;
                case ParasiteEmerged emerged:
                    var risen = new Unit { EnemyId = emerged.ParasiteId };
                    if (emerged.Unit < _units.Count) _units[emerged.Unit] = risen;
                    else _units.Add(risen);
                    break;
                case EnemyDefeated fallen:
                    At(fallen.Unit).Omen = At(fallen.Unit).Plan = null;
                    break;
                case CardPlayed played when played.Actor == Actor.Player && played.Card.Def.Id == CardCatalog.Observe.Id:
                    foreach (Unit unit in _units)
                    {
                        See(unit.EnemyId, unit.Omen);
                        See(unit.EnemyId, unit.Plan);
                    }
                    break;
            }
        }

        private Unit At(int unit) => _units[unit];

        /// <summary>A rest is no action of the enemy's, so it is never written down.</summary>
        private void See(string enemyId, string actionId)
        {
            if (string.IsNullOrEmpty(actionId) || !Enemies.ById(enemyId).Actions.ContainsKey(actionId)) return;
            if (!_known.TryGetValue(enemyId, out List<string> seen)) _known[enemyId] = seen = new List<string>();
            if (!seen.Contains(actionId)) seen.Add(actionId);
        }
    }
}
