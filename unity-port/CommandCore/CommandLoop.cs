using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;

namespace CommandCore
{
    /// <summary>
    /// command_battle_v1 §3 and §4: the turn of techniques. Pure, like <see cref="TurnLoop"/>, which it stands on: a
    /// technique or a chain's blow is handed to it as a card of one use, so enemies, omens, statuses, pushes and the
    /// end of the battle are the core's own. There is no deck, hand or discard pile.
    /// </summary>
    public static class CommandLoop
    {
        /// <summary>The setup's deck and maximum stamina are not read: a command battle has its own.</summary>
        public static CommandStep Start(
            BattleSetup setup, IReadOnlyList<string> commands, IRng rng,
            CommandStance stance = CommandStance.None, IReadOnlyDictionary<string, int>? ranks = null)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));
            if (commands == null) throw new ArgumentNullException(nameof(commands));
            if (CommandRules.OverfullKinds(commands).Count > 0)
            {
                throw new ArgumentException($"A fight holds {CommandRules.SlotsPerKind} techniques of each kind.", nameof(commands));
            }

            // Turn 1 recovers like any other turn, so the battle opens that much short.
            var core = TurnLoop.Start(
                setup with
                {
                    Deck = Array.Empty<CardInstance>(),
                    PlayerMaxStamina = CommandRules.MaxStamina,
                    PlayerStartStamina = CommandRules.FirstTurnStamina - Constants.StaminaRecovery,
                },
                rng);
            var state = core.State;
            if (stance == CommandStance.Water)
            {
                var water = new StanceDef(StanceHook.TurnStart, StanceWhen.GapAtLeast, CommandRules.WaterGap, Recovery: CommandRules.WaterRecovery);
                state = state with { Player = state.Player.WithStance(water, "stance_water") };
            }
            var battle = new CommandBattle(state, commands.Distinct(StringComparer.Ordinal).ToList(), stance);
            return new CommandStep(ranks == null ? battle : battle with { Ranks = ranks }, core.Events);
        }

        public static CommandStep BeginTurn(CommandBattle battle, IRng rng)
        {
            if (battle == null) throw new ArgumentNullException(nameof(battle));
            var step = TurnLoop.BeginPlayerTurn(battle.Core, rng);
            return new CommandStep(battle with { Core = step.State }, step.Events);
        }

        public static CommandStep EndTurn(CommandBattle battle, IRng rng)
        {
            if (battle == null) throw new ArgumentNullException(nameof(battle));
            var step = TurnLoop.EndTurn(battle.Core, rng);
            return new CommandStep(
                battle with
                {
                    Core = step.State,
                    Pending = Array.Empty<string>(),
                    Done = Array.Empty<Finished>(),
                    SpentChains = Array.Empty<string>(),
                    Last = null,
                    UsedThisTurn = 0,
                    GuardedThisTurn = false,
                    JustMoved = false,
                    Shifted = false,
                },
                step.Events);
        }

        public static CommandRefusal CanUse(CommandBattle battle, string commandId, int target = 0)
        {
            if (battle == null) throw new ArgumentNullException(nameof(battle));
            var core = battle.Core;
            if (core.Result != GameResult.Ongoing) return CommandRefusal.BattleOver;
            if (core.Phase != BattlePhase.PlayerAction) return CommandRefusal.NotPlayerTurn;
            if (!battle.Commands.Contains(commandId)) return CommandRefusal.NotCarried;
            if (core.Player.Stamina < CommandRules.CommandCost) return CommandRefusal.NotEnoughStamina;
            if (battle.Last == commandId) return CommandRefusal.JustUsed;

            var def = CommandCatalog.Get(commandId);
            if (!IsStanding(core, target)) return CommandRefusal.NoSuchTarget;
            if (!def.InReach(core.GapTo(target))) return CommandRefusal.OutOfReach;
            if (def.Move != 0 && def.Kind == CommandKind.Skill && core.Player.Statuses.Has(StatusKind.Binding)) return CommandRefusal.Bound;
            return CommandRefusal.None;
        }

        /// <summary>
        /// The numbers on the technique's button. <paramref name="known"/> limits the chains it may answer with; null for all.
        /// </summary>
        public static CommandLook Look(CommandBattle battle, string commandId, int target = 0, IReadOnlyCollection<string>? known = null)
        {
            if (battle == null) throw new ArgumentNullException(nameof(battle));
            var def = CommandCatalog.Get(commandId);
            var core = battle.Core;
            bool lit = IsStanding(core, target) && IsLit(battle, def, target);
            var bonus = lit ? def.Lit : LitBonus.None;
            int grown = battle.RankOf(commandId) * CommandRules.RankAdd;

            int power = 0;
            if (def.Power > 0)
            {
                bool dashes = def.Dash > 0 && IsStanding(core, target) && core.GapTo(target) > 0;
                bool shifted = battle.Shifted || (battle.Stance == CommandStance.Shifting && dashes);
                power = def.Power + grown + battle.Focus + bonus.Power + (shifted ? CommandRules.ShiftingPower : 0)
                    + (battle.Stance == CommandStance.Moon && IsStanding(core, target) && IsWeakened(core.Enemies[target].Body) ? CommandRules.MoonPower : 0)
                    + (def.ChainId != null ? LineageCatalog.PowerFor(battle.Stance, def.ChainId) : 0);
            }
            int guard = 0;
            if (def.ChainId != null)
            {
                guard = def.Guard ?? 0;
            }
            else if ((def.Guard ?? 0) + bonus.Guard > 0)
            {
                bool wall = battle.Stance == CommandStance.IronWall && def.Kind == CommandKind.Guard && !battle.GuardedThisTurn;
                guard = (def.Guard ?? 0) + bonus.Guard + (def.Guard != null ? grown : 0) + (wall ? CommandRules.IronWallGuard : 0);
            }
            var match = def.ChainId == null ? MatchOfCommands(battle, commandId, known) : null;
            var last = match == null
                ? LastOfChains(battle, commandId, battle.UsedThisTurn + 1, known)
                : LastOfChains(battle, match.Id, battle.UsedThisTurn + 2 - match.Parts.Count, known) ?? match;
            return new CommandLook(
                lit, power, guard,
                Focus: def.Focus > 0 ? def.Focus + grown + bonus.Focus : 0,
                Riposte: def.Riposte > 0 ? def.Riposte + grown + bonus.Riposte : 0,
                Dulls: def.Dulls > 0 ? def.Dulls + battle.RankOf(commandId) + bonus.Dulls : 0,
                last);
        }

        public static CommandStep Use(CommandBattle battle, string commandId, IRng rng, int target = 0)
        {
            var refusal = CanUse(battle, commandId, target);
            if (refusal != CommandRefusal.None) throw new InvalidOperationException($"\"{commandId}\" cannot be used: {refusal}.");

            var def = CommandCatalog.Get(commandId);
            var look = Look(battle, commandId, target);
            var chain = def.ChainId == null ? MatchOfCommands(battle, commandId, null) : null;
            bool wasGuarded = battle.Core.Enemies[target].Body.Guard > 0;
            var turn = new Turn(battle, rng);
            turn.Events.Add(new CommandUsed(def, look.Lit) { Unit = target });

            // The stamina is paid by the first card handed over; a dash is a card of its own before the blow.
            int cost = CommandRules.CommandCost;
            bool dashes = def.Dash > 0 && turn.Core.GapTo(target) > 0;
            if (dashes)
            {
                turn.Play(new CardDef(def.Id + "_dash", def.Name, BattleAttribute.None, 1, new Face(Move: def.Dash), Targets: TargetKind.Self, FixedCost: cost), target);
                cost = 0;
            }
            if (def.Blow.CracksGuard || (chain?.Blow.CracksGuard ?? false)) turn.Crack(target);

            int move = chain != null && chain.Stays && def.Move < 0 ? 0 : def.Move;
            turn.Strike(def.Id, def.Name, look.Power, def.ReachMin, def.ReachMax ?? 0, def.HitsAll, look.Guard, move, def.Blow, target, cost);

            var after = turn.Battle;
            if (def.Power > 0) after = after with { Focus = 0, Shifted = false };
            if (look.Focus > 0)
            {
                after = after with { Focus = look.Focus };
                turn.Events.Add(new FocusGained(look.Focus));
            }
            after = after with
            {
                GuardedThisTurn = after.GuardedThisTurn || def.Kind == CommandKind.Guard,
                JustMoved = def.Move != 0 || dashes,
                Shifted = after.Shifted || (battle.Stance == CommandStance.Shifting && def.Move != 0),
                Last = commandId,
                UsedThisTurn = after.UsedThisTurn + 1,
                Pending = def.ChainId != null ? new List<string>() : new List<string>(after.Pending) { commandId },
            };
            turn.Battle = after;

            if (look.Dulls > 0)
            {
                foreach (int unit in turn.Core.Living.Where(u => def.DullsAll || u == target)) turn.Dull(unit, look.Dulls);
            }
            if (look.Riposte > 0) turn.Riposte(look.Riposte);
            if (def.NextRecovery > 0) turn.RecoverMoreNextTurn(def.NextRecovery);

            if (chain == null)
            {
                SetOffChainsOfChains(turn, commandId, after.UsedThisTurn, target);
            }
            else
            {
                int from = after.UsedThisTurn + 1 - chain.Parts.Count;
                turn.Battle = turn.Battle with { Pending = Array.Empty<string>() };
                SetOff(turn, chain, from, target, wasGuarded ? chain.GuardedBonus : 0);
                SetOffChainsOfChains(turn, chain.Id, from, target);
            }
            return new CommandStep(turn.Battle, turn.Events);
        }

        // ---- Chains ----

        private static bool MayCome(CommandBattle battle, ChainDef chain, IReadOnlyCollection<string>? known) =>
            !battle.SpentChains.Contains(chain.Id) && (known == null || known.Contains(chain.Id));

        /// <summary>The chain this technique would complete, the longest first.</summary>
        private static ChainDef? MatchOfCommands(CommandBattle battle, string commandId, IReadOnlyCollection<string>? known)
        {
            ChainDef? best = null;
            foreach (var chain in ChainCatalog.OfCommands)
            {
                int before = chain.Parts.Count - 1;
                if (chain.Parts[before] != commandId || before > battle.Pending.Count || !MayCome(battle, chain, known)) continue;
                if (best != null && chain.Parts.Count <= best.Parts.Count) continue;
                if (battle.Pending.Skip(battle.Pending.Count - before).SequenceEqual(chain.Parts.Take(before))) best = chain;
            }
            return best;
        }

        /// <summary>The chain that <paramref name="id"/>, starting at technique <paramref name="from"/> of the turn, completes with the chain right before it.</summary>
        private static (ChainDef Chain, int From)? MatchOfChains(CommandBattle battle, string id, int from, IReadOnlyCollection<string>? known)
        {
            foreach (var done in battle.Done)
            {
                if (done.To != from - 1) continue;
                foreach (var chain in ChainCatalog.OfChains)
                {
                    if (chain.Parts[0] == done.Id && chain.Parts[1] == id && MayCome(battle, chain, known)) return (chain, done.From);
                }
            }
            return null;
        }

        private static ChainDef? LastOfChains(CommandBattle battle, string id, int from, IReadOnlyCollection<string>? known)
        {
            ChainDef? last = null;
            for (var next = MatchOfChains(battle, id, from, known); next != null && next.Value.Chain != last; next = MatchOfChains(battle, last.Id, from, known))
            {
                last = next.Value.Chain;
                from = next.Value.From;
            }
            return last;
        }

        private static void SetOffChainsOfChains(Turn turn, string id, int from, int target)
        {
            while (true)
            {
                var next = MatchOfChains(turn.Battle, id, from, null);
                turn.Battle = turn.Battle with { Done = new List<Finished>(turn.Battle.Done) { new Finished(id, from, turn.Battle.UsedThisTurn) } };
                if (next == null) return;
                (id, from) = (next.Value.Chain.Id, next.Value.From);
                SetOff(turn, next.Value.Chain, from, target, 0);
            }
        }

        private static void SetOff(Turn turn, ChainDef chain, int from, int target, int bonus)
        {
            turn.Battle = turn.Battle with { SpentChains = new List<string>(turn.Battle.SpentChains) { chain.Id } };
            turn.Events.Add(new ChainSetOff(chain, from, turn.Battle.UsedThisTurn) { Unit = target });
            if (turn.Core.Result != GameResult.Ongoing) return;

            int power = chain.Power + LineageCatalog.PowerFor(turn.Battle.Stance, chain.Id) + bonus + (ChainCatalog.Flatten(chain).Sum(turn.Battle.RankOf) * CommandRules.RankAdd);
            var near = turn.Core.Living.Where(u => turn.Core.GapTo(u) <= chain.Far).OrderBy(u => turn.Core.GapTo(u)).ToList();
            if (near.Count > 0)
            {
                turn.Strike(chain.Id, chain.Name, power, 0, chain.Far, chain.HitsAll, chain.Guard, 0, chain.Blow, near.Contains(target) ? target : near[0], 0);
            }
            else if (chain.Guard > 0)
            {
                turn.Strike(chain.Id, chain.Name, 0, 0, 0, false, chain.Guard, 0, BlowEffects.None, target, 0);
            }
        }

        // ---- 光る条件 ----

        private static bool IsLit(CommandBattle battle, CommandDef def, int target)
        {
            var core = battle.Core;
            int gap = core.GapTo(target);
            return def.LitWhen switch
            {
                LitWhen.Never => false,
                LitWhen.JustMoved => battle.JustMoved,
                LitWhen.FoeNotAttacking => !Shown(core, target).Any(IsAttack),
                LitWhen.FoeMoving => Shown(core, target).Any(a => a.Face.Move != 0),
                LitWhen.FoeGuarded => core.Enemies[target].Body.Guard > 0,
                LitWhen.UnderAttack => core.Living.Any(u => Shown(core, u).Any(a => IsAttack(a) && a.Face.ReachOrDefault.Contains(core.GapTo(u)))),
                LitWhen.GapIs => gap == def.LitThreshold,
                LitWhen.GapAtLeast => gap >= def.LitThreshold,
                LitWhen.GuardAtLeast => core.Player.Guard >= def.LitThreshold,
                LitWhen.FoesInReach => core.Living.Count(u => def.InReach(core.GapTo(u))) >= def.LitThreshold,
                LitWhen.FoesStanding => core.Living.Count >= def.LitThreshold,
                _ => throw new ArgumentOutOfRangeException(nameof(def), def.LitWhen, "Unknown condition."),
            };
        }

        private static bool IsWeakened(CombatantState body) => body.Dulled > 0 || body.Statuses.Has(StatusKind.Slow);

        private static bool IsAttack(EnemyActionDef action) => action.Attribute == BattleAttribute.Attack;

        /// <summary>The actions an enemy shows for its next phase, less the one that is stopped.</summary>
        private static IEnumerable<EnemyActionDef> Shown(BattleState core, int unit)
        {
            var enemy = core.Enemies[unit];
            var active = EnemyAi.SwitchById(enemy.Def, enemy.ActiveSwitch);
            foreach (var omen in new[] { enemy.Body.Stalled ? null : enemy.Omen, enemy.Plan })
            {
                if (omen != null && omen.Label.Kind != OmenKind.Rest) yield return EnemyAi.ActionOf(enemy.Def, omen.ActionId, active);
            }
        }

        private static bool IsStanding(BattleState core, int unit) => unit >= 0 && unit < core.Enemies.Count && core.Enemies[unit].Alive;

        /// <summary>One technique being carried out: the battle so far and what happened.</summary>
        private sealed class Turn
        {
            /// <summary>鈍足 loses a stack at the enemy's turn start, before it moves, so 2 slows its next phase.</summary>
            private const int SlowStacks = Constants.StatusApplyDefault;

            private readonly IRng _rng;

            public Turn(CommandBattle battle, IRng rng)
            {
                Battle = battle;
                _rng = rng;
            }

            public CommandBattle Battle { get; set; }

            public BattleState Core
            {
                get => Battle.Core;
                private set => Battle = Battle with { Core = value };
            }

            public List<BattleEvent> Events { get; } = new List<BattleEvent>();

            public void Play(CardDef def, int target)
            {
                if (Core.Result != GameResult.Ongoing) return;
                Core = Core with { Hand = new List<CardInstance> { new CardInstance(def.Id, def) } };
                var step = TurnLoop.PlayCard(Core, def.Id, _rng, target);
                Core = step.State with { Hand = new List<CardInstance>(), DiscardPile = new List<CardInstance>() };
                Events.AddRange(step.Events);
            }

            /// <summary>Power 0 is a technique with no blow. The rest of what a blow does goes on the enemies it left standing.</summary>
            public void Strike(
                string id, string name, int power, int min, int max, bool all, int guard, int move, BlowEffects blow, int target, int cost)
            {
                bool attacks = power > 0;
                var hit = !attacks ? new List<int>()
                    : all ? Core.Living.Where(u => Core.GapTo(u) >= min && Core.GapTo(u) <= max).ToList()
                    : new List<int> { target };
                var bodies = hit.ToDictionary(u => u, u => Core.Enemies[u].Def.Id);

                var attributes = (attacks ? BattleAttribute.Attack : BattleAttribute.None)
                    | (guard > 0 ? BattleAttribute.Guard : BattleAttribute.None);
                if (attributes == BattleAttribute.None && move == 0) attributes = BattleAttribute.Skill;
                var face = new Face(
                    Power: power, Guard: guard, Move: move, Push: attacks ? blow.Push : 0,
                    Reach: attacks ? new Reach(min, max) : null,
                    Statuses: attacks && blow.Slows ? new[] { new StatusGrant(StatusKind.Slow, SlowStacks) } : null)
                {
                    Pierces = blow.Pierces,
                };
                var targets = !attacks ? TargetKind.Self : all ? TargetKind.All : TargetKind.One;
                Play(new CardDef(id, name, attributes, 1, face, Targets: targets, FixedCost: cost), target);

                // A host's parasite stands in its place by now: the blow was not on it.
                foreach (int unit in hit)
                {
                    if (!Core.Enemies[unit].Alive || Core.Enemies[unit].Def.Id != bodies[unit]) continue;
                    if (blow.Dulls > 0) Dull(unit, blow.Dulls);
                    if (blow.Stalls) Core = Core.WithEnemy(unit, Core.Enemies[unit].Body with { Stalled = true });
                }
            }

            public void Crack(int unit)
            {
                var body = Core.Enemies[unit].Body;
                if (body.Guard <= 0) return;
                Core = Core.WithEnemy(unit, body with { Guard = 0 });
                Events.Add(new GuardCracked(body.Guard) { Unit = unit });
            }

            /// <summary>The larger one stays: two of them do not add up.</summary>
            public void Dull(int unit, int amount)
            {
                var body = Core.Enemies[unit].Body;
                if (body.Dulled >= amount) return;
                Core = Core.WithEnemy(unit, body with { Dulled = amount });
                Events.Add(new AttackDulled(amount) { Unit = unit });
            }

            public void Riposte(int amount)
            {
                if (Core.Player.Riposte >= amount) return;
                Core = Core with { Player = Core.Player with { Riposte = amount } };
                Events.Add(new RiposteSet(amount));
            }

            public void RecoverMoreNextTurn(int amount) =>
                Core = Core with { Player = Core.Player with { NextTurnRecoveryBonus = Core.Player.NextTurnRecoveryBonus + amount } };
        }
    }
}
