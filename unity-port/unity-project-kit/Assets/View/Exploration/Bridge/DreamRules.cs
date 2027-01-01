// What 灰の夢 allows, shared by a visit in the middle of a run (Expedition.Dream.cs) and one between two runs, after a fall
// (DreamAtBase here). CAMP_FACILITIES_DESIGN.md §7.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using DungeonContent;
using InheritanceCore;

namespace Exploration.Bridge
{
    public static class DreamRules
    {
        // Which supplies need 薬棚の小屋 is not decided (§7.2); this split is provisional.
        private static readonly IReadOnlyList<string> FromHut = new[] { "shirube_no_ishi", "haidama", "kazakiribane", "mejirushi_no_himo" };

        /// <summary>The consumables the explorer may take from the dream, by id, in the catalogue's order.</summary>
        public static IReadOnlyList<string> Supplies(DreamRecord dream) =>
            ItemCatalogue.Consumables.Select(c => c.Id).Where(id => dream.HutOpen || !FromHut.Contains(id)).ToList();

        /// <summary>An enemy's actions the journal does not hold yet, by id.</summary>
        public static IReadOnlyList<string> Unread(IReadOnlyDictionary<string, IReadOnlyList<string>> moves, string enemyId)
        {
            EnemyDef def = Enemies.Find(enemyId);
            if (def == null || !moves.TryGetValue(enemyId, out IReadOnlyList<string> seen)) return Array.Empty<string>();
            return def.Actions.Keys.Where(id => !seen.Contains(id)).ToList();
        }

        /// <summary>The enemies met whose actions are not all known: the ones 手記の広間 can read.</summary>
        public static IReadOnlyList<string> Readable(IReadOnlyDictionary<string, IReadOnlyList<string>> moves) =>
            moves.Keys.Where(id => Unread(moves, id).Count > 0).ToList();

        /// <summary>The bosses whose 火種 the explorer holds and has not put into the stone.</summary>
        public static IReadOnlyList<string> EmbersWaiting(IEnumerable<string> held, DreamRecord dream) =>
            held.Where(id => dream.Embers.All(e => e.BossId != id)).ToList();
    }

    /// <summary>灰の夢 after a fall. Every change is made on the lineage, between two runs, and throws where it does not apply.</summary>
    public static class DreamAtBase
    {
        private static Lineage Change(Lineage lineage, Func<CommandRecord, CommandRecord> change) =>
            lineage.WithCarryover(lineage.Carryover.WithCommands(change(CommandGrowth.RecordAtBase(lineage))));

        public static Lineage Pour(Lineage lineage) => Change(lineage, r => r.WithDream(r.Dream.Pour()));

        /// <summary>A mark that lets more techniques through a fall keeps them at once where no choice is left.</summary>
        public static Lineage LightMark(Lineage lineage, StoneColumn column) => Change(lineage, r =>
        {
            CommandRecord lit = r.LightMark(column);
            int keeps = lit.Dream.Powers.Keeps;
            return keeps > r.Dream.Powers.Keeps && lit.Lost.Count > 0 && lit.Lost.Count <= keeps ? lit.Keeping(lit.Lost, keeps) : lit;
        });

        public static IReadOnlyList<string> EmbersWaiting(Lineage lineage) =>
            lineage.Carryover?.Commands is CommandRecord record ? DreamRules.EmbersWaiting(lineage.Carryover.Proofs.Select(p => p.BossId), record.Dream) : Array.Empty<string>();

        public static Lineage PlaceEmber(Lineage lineage, string bossId, DreamFacility facility)
        {
            if (!EmbersWaiting(lineage).Contains(bossId)) throw new InheritanceRuleException($"no 火種 of {bossId} waits");
            return Change(lineage, r => r.WithDream(r.Dream.Place(bossId, facility)));
        }

        /// <summary>More techniques were in hand at the fall than the stone lets through, and none of them is chosen.</summary>
        public static bool MustChooseKept(CommandRecord record)
        {
            int keeps = record.Dream.Powers.Keeps;
            return keeps > 0 && record.Lost.Count > keeps && !record.Lost.Any(record.Techniques.Contains);
        }

        public static Lineage Keep(Lineage lineage, IReadOnlyCollection<string> commandIds) =>
            CommandGrowth.KeepAtBase(lineage, commandIds, CommandGrowth.RecordAtBase(lineage).Dream.Powers.Keeps);

        public static bool CanRead(Lineage lineage) => lineage.Carryover?.Commands is CommandRecord r && r.Dream.Reads < r.Dream.ReadsPerVisit;

        /// <summary>手記の広間: the first action of an enemy the journal does not hold is written into it.</summary>
        public static Lineage Read(Lineage lineage, string enemyId)
        {
            InheritanceCore.Journal j = lineage.Carryover.Journal;
            string move = DreamRules.Unread(j.Moves, enemyId).FirstOrDefault() ?? throw new InheritanceRuleException($"nothing of {enemyId} is left to read");
            Lineage read = Change(lineage, r => r.WithDream(r.Dream.Read()));
            Carryover c = read.Carryover;
            var moves = j.Moves.ToDictionary(m => m.Key, m => m.Key == enemyId ? m.Value.Append(move).ToList() : m.Value, StringComparer.Ordinal);
            var known = j.Disclosure.ToDictionary(d => d.Key, d => d.Value, StringComparer.Ordinal);
            if (Depiction.Bridge.MoveSight.KnowsAll(enemyId, moves[enemyId])) known[enemyId] = Depiction.OmenDisclosure.Full;
            return read.WithCarryover(new Carryover(c.Cards, c.Owned, new InheritanceCore.Journal(known, j.Pages, j.Memo, j.Scribbles, moves: moves, events: j.Events), c.Proofs, c.Commands));
        }
    }
}
