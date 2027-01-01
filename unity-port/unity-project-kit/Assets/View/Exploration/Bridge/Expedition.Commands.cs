// The command battle's side of an Expedition (ExpeditionOptions.StartCommands): what its fights grow and what a won one
// gives (command_battle_v1.md §6, §6.1). Without the option nothing here acts, and the cards play as before.
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using InheritanceCore;

namespace Exploration.Bridge
{
    /// <summary>What a won encounter gives: the 石板のかけら or the item, one of the two (command_battle_v1.md §6.1).</summary>
    public sealed class CommandReward
    {
        internal CommandReward(int shards, string itemId)
        {
            Shards = shards;
            ItemId = itemId;
        }

        public int Shards { get; }

        /// <summary>A consumable's catalogue id.</summary>
        public string ItemId { get; }
    }

    public sealed partial class Expedition
    {
        private readonly CommandRecord _startCommands;
        private CommandRecord _commands;
        private CommandReward _reward;

        /// <summary>The fights are fought with techniques, so nothing here deals, raises or teaches a card.</summary>
        public bool FightsWithCommands => _startCommands != null;

        /// <summary>What the explorer's techniques grew to so far; null in the card battle.</summary>
        public CommandRecord Commands
        {
            get
            {
                SyncLife();
                return _commands;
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

        /// <summary>Whether a slot is free for the reward's item.</summary>
        public bool CanTakeItem => Reward != null && !Session.State.IsOver && !Session.State.Loadout.ConsumableSlotsFull;

        /// <summary>
        /// The record with what the fight under way has set off so far, for the chains the screen may show and for the
        /// journal opened in the middle of it. <paramref name="history"/> is that fight's events.
        /// </summary>
        public CommandRecord CommandsDuring(IReadOnlyList<BattleEvent> history)
        {
            SyncLife();
            if (_commands == null) return null;
            IEnumerable<BattleEvent> earlier = Battle == null ? Enumerable.Empty<BattleEvent>() : Battle.Fought.SelectMany(f => f.History);
            return _commands.WithUses(CommandGrowth.ChainsIn(earlier.Concat(history)));
        }

        public bool TakeShards()
        {
            if (Reward == null) return false;
            _commands = _commands.WithShards(_commands.Shards + _reward.Shards);
            CloseReward();
            return true;
        }

        public bool TakeItem()
        {
            if (!CanTakeItem) return false;
            string id = _reward.ItemId;
            _consumables.Add(id);
            CloseReward();
            if (Trial) Session.Receive(new[] { id });
            else Stow(id);
            return true;
        }

        /// <summary>
        /// Learns a ready 派生技 at a rest: it spends the mark that RestChoice.Train leaves in place of the fire's rest,
        /// so a rest gives one or the other (§6). False without a mark or when it is not ready.
        /// </summary>
        public bool LearnChain(string chainId)
        {
            SyncLife();
            if (_commands == null || chainId == null || !CommandGrowth.CanLearn(_commands, chainId)) return false;
            if (!Session.SpendTrainingMark()) return false;
            _commands = _commands.WithLearned(chainId);
            return true;
        }

        /// <summary>Chooses the 流派 and the techniques of the next fight. False during a fight and on a choice that breaks §7.</summary>
        public bool ChooseCommands(IReadOnlyList<string> lineages, IReadOnlyList<string> commands)
        {
            SyncLife();
            if (_commands == null || Battle != null || !CommandGrowth.MayChoose(_commands, lineages, commands, Session.State.Profile.Layer)) return false;
            _commands = _commands.WithChoice(lineages, commands);
            return true;
        }

        private void CloseReward()
        {
            _reward = null;
            if (Trial) LearnedOnResult();
        }

        /// <summary>Return's part: the chains of every fight, won or lost, and the reward of a won encounter.</summary>
        private void GrowCommands(EncounterBattle battle)
        {
            _commands = _commands.WithUses(CommandGrowth.ChainsIn(battle.Fought.SelectMany(f => f.History)));
            if (!battle.Won) return;
            BattleHandIn handIn = battle.HandIn;
            var rng = new DungeonCore.SeededRng(RewardSeed(Session.RunSeed, handIn.Layer, Session.PendingBattleNode));
            _reward = new CommandReward(CommandGrowth.ShardsOf(handIn.Kind), BattleRewards.DrawConsumable(handIn.Layer, rng));
        }
    }
}
