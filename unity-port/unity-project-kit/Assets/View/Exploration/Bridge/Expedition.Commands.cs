// The command battle's side of an Expedition (ExpeditionOptions.StartCommands): what its fights grow and what a won one
// gives (command_battle_v1.md §6, §6.1, §7.3). Without the option nothing here acts, and the cards play as before.
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using CommandCore;
using Depiction.Bridge;
using DungeonCore;
using InheritanceCore;

namespace Exploration.Bridge
{
    /// <summary>What a won encounter gives: the 石板のかけら or the item, one of the two; a 精鋭 gives both and a 戦利品 of its own (command_battle_v1.md §6.1).</summary>
    public sealed class CommandReward
    {
        internal CommandReward(int shards, string itemId, Keepsake keepsake = null)
        {
            Keepsake = keepsake;
            Shards = shards;
            ItemId = itemId;
        }

        public int Shards { get; }

        /// <summary>Nothing is chosen: <see cref="Expedition.TakeShards"/> takes all of it, and the item waits when no slot is free.</summary>
        public bool Both => Keepsake != null;

        /// <summary>Null but for a 精鋭.</summary>
        public Keepsake Keepsake { get; }

        /// <summary>A consumable's catalogue id.</summary>
        public string ItemId { get; }
    }

    public sealed partial class Expedition
    {
        private readonly CommandRecord _startRecord;
        private CommandRecord _record;
        private CommandReward _reward;
        private IReadOnlyList<string> _seats;
        private readonly List<Keepsake> _keepsakes = new List<Keepsake>();

        /// <summary>The 強敵の戦利品 taken in this run, in the order taken; the same one may come twice.</summary>
        public IReadOnlyList<Keepsake> HeldKeepsakes
        {
            get
            {
                SyncLife();
                return _keepsakes;
            }
        }

        /// <summary>The fights are fought with techniques, so nothing here deals, raises or teaches a card.</summary>
        public bool FightsWithCommands => _startRecord != null;

        /// <summary>What the explorer's techniques grew to so far; null without ExpeditionOptions.StartCommands.</summary>
        public CommandRecord TechniqueRecord
        {
            get
            {
                SyncLife();
                return _record;
            }
        }

        /// <summary>
        /// The reward of the encounter won last, until <see cref="TakeShards"/>, <see cref="TakeItem"/> or CloseResult,
        /// which gives it up. Null when none waits.
        /// </summary>
        public CommandReward Reward
        {
            get
            {
                SyncLife();
                return _reward;
            }
        }

        public bool CanTakeItem => Reward is { Both: false } && !Session.State.IsOver;

        /// <summary>
        /// The record with what the fight under way has set off so far, for the chains the screen may show and for the
        /// journal opened in the middle of it. <paramref name="history"/> is that fight's events.
        /// </summary>
        public CommandRecord TechniquesDuring(IReadOnlyList<BattleEvent> history)
        {
            SyncLife();
            if (_record == null) return null;
            CommandRecord record = Battle == null ? _record : After(Battle);
            return CommandGrowth.After(record, history, Session.State.Profile.Layer);
        }

        public bool TakeShards()
        {
            if (Reward == null) return false;
            CommandReward reward = _reward;
            _record = _record.WithShards(_record.Shards + reward.Shards);
            CloseReward();
            if (!reward.Both) return true;
            _keepsakes.Add(reward.Keepsake);
            Keep(reward.ItemId);
            return true;
        }

        /// <summary>Takes the reward's item in place of the shards. With every slot full it waits for the swap or 「諦める」, as a found one does.</summary>
        public bool TakeItem()
        {
            if (!CanTakeItem) return false;
            string id = _reward.ItemId;
            CloseReward();
            Keep(id);
            return true;
        }

        private void Keep(string itemId)
        {
            _consumables.Add(itemId);
            if (Trial) Session.Receive(new[] { itemId });
            else Stow(itemId);
        }

        /// <summary>
        /// Learns a ready 派生技 at a rest: it spends the mark that RestChoice.Train leaves in place of the fire's rest,
        /// so a rest gives one or the other (§6). False without a mark or when it is not ready.
        /// </summary>
        public bool LearnChain(string chainId)
        {
            SyncLife();
            if (_record == null || chainId == null || !CommandGrowth.CanLearn(_record, chainId)) return false;
            if (!Session.SpendTrainingMark()) return false;
            _record = CommandGrowth.Learn(_record, chainId, Session.State.Profile.Layer);
            return true;
        }

        /// <summary>
        /// The preparation for the next fight: what the last one was entered with, among everything in hand now.
        /// <paramref name="seats"/> and <paramref name="sets"/> are the arrangements the player keeps (CommandGrowth.PrepFor).
        /// Null when the life fights with the deck.
        /// </summary>
        public TechniquePrep PrepareNext(IReadOnlyDictionary<string, IReadOnlyList<string>> seats = null, IReadOnlyDictionary<string, int> sets = null)
        {
            CommandKit kit = Commands;
            if (_record == null) return null;
            string lineage = kit.Lineages[0];
            var kept = new Dictionary<string, IReadOnlyList<string>>();
            if (seats != null)
                foreach (KeyValuePair<string, IReadOnlyList<string>> pair in seats) kept[pair.Key] = pair.Value;
            int set = sets != null && sets.TryGetValue(lineage, out int used) ? used : 0;
            kept[TechniquePrep.KeyOf(lineage, set)] = TechniquePrep.SeatsOf(kit.Seats, kit.Commands, kit.Slots);
            return CommandGrowth.PrepFor(_record, lineage, kept, sets);
        }

        /// <summary>
        /// Chooses the 流派 and the techniques of the next fight, and where they stand on the board (null: where they stood).
        /// False during a fight and on a choice that breaks §7.
        /// </summary>
        public bool ChooseCommands(IReadOnlyList<string> lineages, IReadOnlyList<string> commands, IReadOnlyList<string> seats = null)
        {
            SyncLife();
            if (_record == null || Battle != null || !CommandGrowth.MayChoose(_record, lineages, commands, Session.State.Profile.Layer)) return false;
            _record = _record.WithChoice(lineages, commands);
            if (seats != null) _seats = seats.ToArray();
            return true;
        }

        /// <summary>A technique found in a chest or at a shrine joins the record: its name, or null when none is lacking.</summary>
        private string FindTechnique(int layer, DungeonCore.IRng rng)
        {
            CommandRecord found = CommandGrowth.FindTechnique(_record, layer, rng);
            if (found == null) return null;
            _record = found;
            return CommandCatalog.Get(found.Techniques[found.Techniques.Count - 1]).Name;
        }

        /// <summary>The names of the techniques the encounter fought last taught by what was done in it (§7.3), won or lost.</summary>
        public IReadOnlyList<string> TaughtByFight { get; private set; } = new string[0];

        private CommandRecord After(EncounterBattle battle) =>
            battle.Fought.Aggregate(_record, (record, fought) => CommandGrowth.After(record, fought.History, battle.HandIn.Layer));

        private void CloseReward()
        {
            _reward = null;
            if (Trial) LearnedOnResult();
        }

        /// <summary>Return's part: the chains and the uses of every fight, won or lost, and the reward of a won encounter.</summary>
        private void GrowCommands(EncounterBattle battle)
        {
            int had = _record.Techniques.Count;
            _record = After(battle);
            TaughtByFight = _record.Techniques.Skip(had).Select(id => CommandCatalog.Get(id).Name).ToList();
            LightWon = 0;
            if (Dreams) _record = _record.WithDream(_record.Dream.Met(battle.HandIn.Encounter.EnemyIds.Last()));
            if (!battle.Won) return;
            BattleHandIn handIn = battle.HandIn;
            if (Dreams) LightWon = GainLight(CommandGrowth.LightOf(handIn.Kind, _record.Dream.Powers) + _keepsakes.Sum(k => k.WinLight));
            var rng = new DungeonCore.SeededRng(RewardSeed(Session.RunSeed, handIn.Layer, Session.PendingBattleNode));
            _reward = new CommandReward(CommandGrowth.ShardsOf(handIn.Kind), BattleRewards.DrawConsumable(handIn.Layer, rng), handIn.Kind == NodeKind.Elite ? Keepsakes.Of(handIn.Encounter.EnemyIds) : null);
        }
    }
}
