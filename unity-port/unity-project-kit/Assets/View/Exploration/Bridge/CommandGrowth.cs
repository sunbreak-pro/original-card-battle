// What the command battle's fights grow (command_battle_v1.md §6, §6.1, §7): the 派生技 found and learned, and the
// 流派 and the techniques a fight is entered with. The rules of a fight are CommandCore's; the record that is saved is
// InheritanceCore's CommandRecord.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using CommandCore;
using Depiction.Bridge;
using DungeonCore;
using InheritanceCore;

namespace Exploration.Bridge
{
    public static class CommandGrowth
    {
        /// <summary>石板のかけら of a won encounter (§6.1; the amounts are provisional).</summary>
        public static int ShardsOf(NodeKind kind) => kind == NodeKind.Elite || kind == NodeKind.Boss ? 2 : 1;

        /// <summary>灯 of a won encounter (dungeon_exploration_v4.md §3.6).</summary>
        public static int LightOf(NodeKind kind, StonePowers powers) => kind == NodeKind.Boss ? 3 : kind == NodeKind.Elite ? 2 : powers.WinLight;

        /// <summary>What the stone's 戦意 gives each fight.</summary>
        public static BattleBoons BoonsOf(CommandRecord record)
        {
            StonePowers p = record.Dream.Powers;
            return new BattleBoons(p.StartGuard, p.FirstBlow, p.StartStamina);
        }

        /// <summary>What the stone's 明るさ lets the lantern show.</summary>
        public static Lantern LanternOf(CommandRecord record)
        {
            StonePowers p = record.Dream.Powers;
            return new Lantern(p.Sight, p.DeadEnds, p.Steady, p.Lasts, p.Straight, p.BossWay,
                WinStamina: record.Dream.Has(EmberGift.WinStamina) ? StaminaRules.WinRecoveryRaised : StaminaRules.WinRecovery,
                LongerStay: record.Dream.Has(EmberGift.LongerStay), Returns: record.Dream.Has(EmberGift.Return));
        }

        /// <summary>The 派生技 that came out, in order. History is a fight's events, over or under way.</summary>
        public static IEnumerable<string> ChainsIn(IEnumerable<BattleEvent> history) =>
            history.OfType<ChainSetOff>().Select(e => e.Chain.Id);

        /// <summary>
        /// The record after the events of one fight: its chains found, its techniques counted (§6, §6.2), and what it earned:
        /// the common techniques not found yet (§7.3) and the lapsed ones of the 流派 in use (§7.4), each carried at once where
        /// its kind has a place left.
        /// </summary>
        public static CommandRecord After(CommandRecord record, IReadOnlyList<BattleEvent> fight, int layer)
        {
            record = record.WithUses(ChainsIn(fight)).WithPractice(fight.OfType<CommandUsed>().Select(e => e.Command.Id));
            List<string> lineages = LineagesOf(record, layer);
            return CommandFeats.Earned(fight).Where(id => !LineageCatalog.IsHeld(lineages, id, record.Techniques)
                && (record.Lapsed.Contains(id) ? LineageCatalog.MayTake(lineages, id) : LineageCatalog.Common.Contains(id))).ToList().Aggregate(record, (r, id) => WithFound(r, id, layer));
        }

        /// <summary>The 派生技 that came out often enough to be learned and are not learned yet, in the order found.</summary>
        public static IReadOnlyList<string> Ready(CommandRecord record) =>
            record.Found.Where(f => CanLearn(record, f.ChainId)).Select(f => f.ChainId).ToList();

        public static bool CanLearn(CommandRecord record, string chainId) =>
            record.UsesOf(chainId) >= CommandRules.UsesToLearn && !record.Learned.Contains(chainId) && IsTechnique(chainId);

        /// <summary>
        /// The record with a 派生技 learned. It is carried at once where アタック has a place left, as a technique found on the
        /// road is; before anything is chosen it only joins the learned ones.
        /// </summary>
        internal static CommandRecord Learn(CommandRecord record, string chainId, int layer)
        {
            CommandRecord learned = record.WithLearned(chainId);
            List<string> lineages = LineagesOf(record, layer);
            if (record.Carried.Count == 0 || !MayTake(learned, lineages, chainId)) return learned;
            IReadOnlyList<string> held = KitFor(record, layer).Commands;
            return CommandRules.OverfullKinds(held.Append(chainId)).Count > 0 ? learned : learned.WithChoice(record.Lineages, record.Carried.Append(chainId));
        }

        /// <summary>What a life is being prepared with (§7): the techniques of the record, on the places kept for each 流派.</summary>
        public static TechniquePrep PrepFor(CommandRecord record, string lineage, IReadOnlyDictionary<string, IReadOnlyList<string>> seats,
            IReadOnlyDictionary<string, int> sets = null) =>
            new TechniquePrep(lineage, seats, record.Found.Select(f => f.ChainId), record.Techniques.Concat(record.Learned).ToList(), record.Practice, record.Lapsed, sets);

        /// <summary>
        /// Learns a ready 派生技 at the base, as many as are ready one after another (§6). Throws while a life is in
        /// progress, on a lineage of the card battle and on one that is not ready.
        /// </summary>
        public static Lineage LearnAtBase(Lineage lineage, string chainId)
        {
            CommandRecord record = RecordAtBase(lineage);
            if (!CanLearn(record, chainId)) throw new InheritanceRuleException($"{chainId} cannot be learned yet");
            return lineage.WithCarryover(lineage.Carryover.WithCommands(record.WithLearned(chainId)));
        }

        /// <summary>Chooses at the base which of the techniques lost by the last fall 灯の石板 lets through (§7.4), again as often as wanted until the life begins.</summary>
        public static Lineage KeepAtBase(Lineage lineage, IReadOnlyCollection<string> commandIds, int keeps) =>
            lineage.WithCarryover(lineage.Carryover.WithCommands(RecordAtBase(lineage).Keeping(commandIds, keeps)));

        /// <summary>Keeps the choice made at the base for the life about to begin, which starts on <paramref name="layer"/>.</summary>
        public static Lineage ChooseAtBase(Lineage lineage, IReadOnlyList<string> lineages, IReadOnlyList<string> commands, int layer = 1)
        {
            CommandRecord record = RecordAtBase(lineage);
            if (!MayChoose(record, lineages, commands, layer)) throw new InheritanceRuleException("these techniques cannot be taken together");
            return lineage.WithCarryover(lineage.Carryover.WithCommands(record.WithChoice(lineages, commands)));
        }

        /// <summary>
        /// Whether a fight on <paramref name="layer"/> may be entered with these (§7): one 流派, two from
        /// CommandRules.TwoLineagesFrom; techniques of those or common that are in hand, learned ones only once learned, and no kind over its slots.
        /// </summary>
        public static bool MayChoose(CommandRecord record, IReadOnlyList<string> lineages, IReadOnlyList<string> commands, int layer)
        {
            if (lineages == null || commands == null || commands.Count == 0) return false;
            if (lineages.Count == 0 || lineages.Count > CommandRules.LineagesAt(layer) || lineages.Any(l => !IsLineage(l))) return false;
            if (lineages.Distinct().Count() != lineages.Count || commands.Distinct().Count() != commands.Count) return false;
            return commands.All(c => MayTake(record, lineages, c)) && CommandRules.OverfullKinds(commands).Count == 0;
        }

        /// <summary>The 流派 a fight on <paramref name="layer"/> is fought with: the ones chosen last, or the first of the catalogue.</summary>
        private static List<string> LineagesOf(CommandRecord record, int layer)
        {
            List<string> lineages = record.Lineages.Where(IsLineage).Take(CommandRules.LineagesAt(layer)).ToList();
            if (lineages.Count == 0) lineages.Add(LineageCatalog.All[0].Id);
            return lineages;
        }

        /// <summary>
        /// The record with one basic technique more, drawn from those the 流派 in use have never held (§7.3), from the lapsed
        /// ones when there is none such, or null when they hold them all. It is carried at once where its kind has a place left.
        /// </summary>
        public static CommandRecord FindTechnique(CommandRecord record, int layer, DungeonCore.IRng rng)
        {
            IReadOnlyList<string> lacking = LineageCatalog.Lacking(LineagesOf(record, layer), record.Techniques);
            if (lacking.Count == 0) return null;
            List<string> unseen = lacking.Where(id => !record.Lapsed.Contains(id)).ToList();
            if (unseen.Count > 0) lacking = unseen;
            return WithFound(record, lacking[(int)(rng.NextDouble() * lacking.Count)], layer);
        }

        private static CommandRecord WithFound(CommandRecord record, string id, int layer) =>
            record.WithTechnique(id, record.Carried.Count > 0 && CommandRules.OverfullKinds(KitFor(record, layer).Commands.Append(id)).Count == 0);

        /// <summary>
        /// The record's last choice as a fight on <paramref name="layer"/> takes it. On a layer that allows one 流派 the
        /// second stays behind, and the slots it leaves are filled as the first one starts out. With nothing chosen
        /// yet, the first 流派 of the catalogue as it starts out.
        /// </summary>
        /// <param name="seats">Where the techniques stood when the life set out; one got since takes an empty place.</param>
        public static CommandKit KitFor(CommandRecord record, int layer, IReadOnlyList<string> seats = null)
        {
            List<string> lineages = LineagesOf(record, layer);
            List<string> commands = record.Carried.Where(c => MayTake(record, lineages, c)).ToList();
            if (commands.Count == 0 || commands.Count < record.Carried.Count)
            {
                foreach (string id in LineageCatalog.DeckOf(LineageCatalog.Get(lineages[0]), record.Techniques))
                {
                    if (!commands.Contains(id) && CommandRules.OverfullKinds(commands.Append(id)).Count == 0) commands.Add(id);
                }
            }
            return new CommandKit(lineages, commands, record.Found.Select(f => f.ChainId), uses: record.Practice,
                seats: seats == null ? null : TechniquePrep.SeatsOf(seats, commands));
        }

        internal static CommandRecord RecordAtBase(Lineage lineage)
        {
            if (lineage == null) throw new ArgumentNullException(nameof(lineage));
            if (lineage.Current != null) throw new InheritanceRuleException("the base is open between descents");
            return lineage.Carryover?.Commands ?? throw new InheritanceRuleException("the explorer fights with cards");
        }

        private static bool MayTake(CommandRecord record, IReadOnlyList<string> lineages, string commandId) =>
            IsTechnique(commandId) ? record.Learned.Contains(commandId) && LineageCatalog.MayTake(lineages, commandId)
                : CommandCatalog.Basic.Any(c => c.Id == commandId) && LineageCatalog.IsHeld(lineages, commandId, record.Techniques);

        private static bool IsTechnique(string chainId) => CommandCatalog.Learned.Any(c => c.Id == chainId);

        private static bool IsLineage(string id) => LineageCatalog.All.Any(l => l.Id == id);
    }
}
