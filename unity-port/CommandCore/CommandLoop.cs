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
        /// <summary>The setup's deck is not read. Its stamina is the map's, which <see cref="CommandRules.MaxStaminaFor"/> and <see cref="CommandRules.FirstTurnFor"/> turn into the battle's.</summary>
        public static CommandStep Start(
            BattleSetup setup, IReadOnlyList<string> commands, IRng rng,
            CommandStance stance = CommandStance.None, IReadOnlyDictionary<string, int>? ranks = null, IReadOnlyList<string>? lineages = null,
            IReadOnlyDictionary<string, int>? uses = null, BattleBoons? boons = null, IReadOnlyCollection<string>? chains = null)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));
            if (commands == null) throw new ArgumentNullException(nameof(commands));
            if (CommandRules.OverfullKinds(commands).Count > 0)
            {
                throw new ArgumentException($"A fight holds {CommandRules.SlotsPerKind} techniques of each kind.", nameof(commands));
            }
            string? foreign = lineages == null ? null : commands.FirstOrDefault(c => !LineageCatalog.MayTake(lineages, c));
            if (foreign != null) throw new ArgumentException($"\"{foreign}\" is not of the chosen lineages.", nameof(commands));

            // Turn 1 recovers like any other turn, so the battle opens that much short.
            int most = CommandRules.MaxStaminaFor(setup.PlayerMaxStamina, setup.GrownStamina);
            var core = TurnLoop.Start(
                setup with
                {
                    Deck = Array.Empty<CardInstance>(),
                    PlayerMaxStamina = most,
                    TicksAtTurnEnd = true,
                    PlayerStartStamina = Math.Min(most, CommandRules.FirstTurnFor(setup.PlayerStartStamina) + (boons?.Stamina ?? 0)) - Constants.StaminaRecovery,
                },
                rng);
            var state = core.State;
            if (stance == CommandStance.Water)
            {
                var water = new StanceDef(StanceHook.TurnStart, StanceWhen.GapAtLeast, CommandRules.WaterGap, Recovery: CommandRules.WaterRecovery);
                state = state with { Player = state.Player.WithStance(water, "stance_water") };
            }
            if (stance == CommandStance.IronWall)
            {
                state = state with
                {
                    Player = state.Player with
                    {
                        PushLimit = CommandRules.IronWallPush, Blunting = CommandRules.ChipPower, BluntingMax = CommandRules.ChipPower * CommandRules.ChipsMax,
                    },
                };
            }
            if (uses != null) ranks = uses.ToDictionary(u => u.Key, u => CommandRules.RankAt(u.Value), StringComparer.Ordinal);
            var battle = new CommandBattle(state, commands.Distinct(StringComparer.Ordinal).ToList(), stance) { Lineages = lineages, Chains = chains, Uses = uses, StartGuard = boons?.Guard ?? 0, FirstBlow = boons?.FirstBlow ?? 0 };
            return new CommandStep(ranks == null ? battle : battle with { Ranks = ranks }, core.Events);
        }

        public static CommandStep BeginTurn(CommandBattle battle, IRng rng)
        {
            if (battle == null) throw new ArgumentNullException(nameof(battle));
            bool first = battle.Core.Turn == 0;
            var step = TurnLoop.BeginPlayerTurn(battle.Core, rng);
            battle = battle with { Core = step.State };
            if (first && battle.StartGuard > 0 && step.State.Result == GameResult.Ongoing)
            {
                var opener = step.State.Player;
                int guarded = opener.Guard + battle.StartGuard;
                return new CommandStep(battle with { Core = step.State with { Player = opener with { Guard = guarded } } },
                    new List<BattleEvent>(step.Events) { new GuardGained(Actor.Player, battle.StartGuard, guarded) });
            }
            if ((battle.Stance != CommandStance.Water && battle.Tide == 0) || first || step.State.Result != GameResult.Ongoing) return new CommandStep(battle, step.Events);

            var player = step.State.Player;
            bool away = battle.Stance == CommandStance.Water && step.State.GapTo(step.State.Nearest) >= CommandRules.WaterGap;
            int tide = Math.Clamp(battle.Tide + (away ? 1 : -1), 0, CommandRules.TideMax);
            var events = new List<BattleEvent>(step.Events);
            if (tide != battle.Tide) events.Add(new StanceCharged(CommandStance.Water, tide));
            int guard = tide * CommandRules.TideGuard;
            if (guard > 0) events.Add(new GuardGained(Actor.Player, guard, player.Guard + guard));
            return new CommandStep(battle with { Tide = tide, Core = step.State with { Player = player with { Guard = player.Guard + guard } } }, events);
        }

        public static CommandStep EndTurn(CommandBattle battle, IRng rng)
        {
            if (battle == null) throw new ArgumentNullException(nameof(battle));
            var step = TurnLoop.EndTurn(battle.Core, rng);
            var events = step.Events;
            int bank = battle.Bank;
            if (battle.Stance == CommandStance.IronWall)
            {
                bank = Math.Min(CommandRules.BankMax, bank + events.OfType<DamageDealt>().Where(d => d.Actor == Actor.Enemy).Sum(d => d.Absorbed * CommandRules.BankPercent / 100));
                if (bank != battle.Bank) events = new List<BattleEvent>(events) { new StanceCharged(battle.Stance, bank) };
            }
            int echo = Math.Min(CommandRules.EchoMax, battle.KeptEcho + (battle.Stance == CommandStance.Shifting ? MissedByGap(events) : 0));
            if (echo > battle.KeptEcho) events = new List<BattleEvent>(events) { new StanceCharged(CommandStance.Shifting, echo) };
            int focus = battle.Focus;
            if (battle.Stance == CommandStance.Moon && battle.Core.Player.Stamina > 0 && step.State.Result == GameResult.Ongoing)
            {
                focus = Math.Min(CommandRules.PileMax, focus + CommandRules.StokeFocus);
                events = new List<BattleEvent>(events) { new FocusGained(focus) };
            }
            return new CommandStep(
                battle with
                {
                    Core = step.State,
                    Focus = focus,
                    Pending = Array.Empty<string>(),
                    Done = Array.Empty<Finished>(),
                    SpentChains = Array.Empty<string>(),
                    Last = null,
                    UsedThisTurn = 0,
                    GuardedThisTurn = false,
                    JustMoved = false,
                    Echo = echo,
                    KeptEcho = 0,
                    Bank = bank,
                },
                events);
        }

        internal static int MissedByGap(IReadOnlyList<BattleEvent> events)
        {
            int missed = 0;
            EnemyActionDef? action = null;
            foreach (var e in events)
            {
                if (e is ActionExecuted executed) action = executed.Action;
                if (e is ActionWhiffed && action != null && IsAttack(action)) missed++;
            }
            return missed;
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
            if (MoveOf(core, def) != 0 && def.Kind == CommandKind.Skill && core.Player.Statuses.Has(StatusKind.Binding)) return CommandRefusal.Bound;
            return CommandRefusal.None;
        }

        /// <summary>The cells the technique moves its user after the blow.</summary>
        public static int MoveOf(BattleState core, CommandDef def)
        {
            if (core == null) throw new ArgumentNullException(nameof(core));
            if (def == null) throw new ArgumentNullException(nameof(def));
            if (def.SeekGap == null || core.Nearest < 0) return def.Move;
            return Math.Clamp(core.GapTo(core.Nearest) - def.SeekGap.Value, -CommandRules.SeekSteps, CommandRules.SeekSteps);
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

            var match = def.ChainId == null ? MatchOfCommands(battle, commandId, known) : null;
            var last = match == null
                ? LastOfChains(battle, commandId, battle.UsedThisTurn + 1, known)
                : LastOfChains(battle, match.Id, battle.UsedThisTurn + 2 - match.Parts.Count, known) ?? match;

            int gap = IsStanding(core, target) ? core.GapTo(target) : 0;
            int buff = battle.Focus + (battle.Echo * CommandRules.EchoPower)
                + (gap >= CommandRules.WaterGap ? battle.Tide * CommandRules.TidePower : 0);
            int power = 0;
            if (def.Power > 0)
            {
                power = ((def.Power + bonus.Power) * def.Hits) + grown + (buff * CutsOf(def, last)) + battle.Bank + battle.FirstBlow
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
                guard = (def.Guard ?? 0) + bonus.Guard + (def.GuardPerUsed * Math.Min(CommandRules.GuardGrowthMax, battle.UsedThisTurn)) + (def.Guard != null ? grown : 0) + (wall ? CommandRules.IronWallGuard : 0);
            }
            return new CommandLook(
                lit, power, guard,
                Focus: def.Heft > 0 ? Math.Min(def.Heft, (core.Player.Guard / 2) + grown) : def.Focus + bonus.Focus > 0 ? def.Focus + grown + bonus.Focus : 0,
                Riposte: def.Riposte > 0 ? def.Riposte + grown + bonus.Riposte : 0,
                Dulls: def.Dulls > 0 ? def.Dulls + battle.RankOf(commandId) : 0,
                last,
                buff,
                Extra: power > 0 && IsStanding(core, target) ? core.Enemies[target].Body.Cracks * CommandRules.CrackPower * CutsOf(def, last) : 0);
        }

        /// <summary>What a technique gives by itself, before any fight: its 段 and 流派 count, its condition and the 構え do not. 据え腰 gives its most.</summary>
        public static CommandLook AtRest(string commandId, int rank = 0, CommandStance stance = CommandStance.None)
        {
            var def = CommandCatalog.Get(commandId);
            int grown = rank * CommandRules.RankAdd;
            return new CommandLook(
                Lit: false,
                Power: def.Power == 0 ? 0 : (def.Power * def.Hits) + grown + (def.ChainId != null ? LineageCatalog.PowerFor(stance, def.ChainId) : 0),
                Guard: def.Guard is int guard && guard > 0 ? guard + (def.ChainId == null ? grown : 0) : 0,
                Focus: def.Heft > 0 ? def.Heft : def.Focus > 0 ? def.Focus + grown : 0,
                Riposte: def.Riposte > 0 ? def.Riposte + grown : 0,
                Dulls: def.Dulls > 0 ? def.Dulls + rank : 0,
                null,
                0);
        }

        /// <summary>A chain that follows takes over the motion, so the technique before it strikes once.</summary>
        private static int CutsOf(CommandDef def, ChainDef? chain) => chain == null ? def.Hits : 1;

        /// <summary>command_battle_v1 §3.1: the last cut takes what does not divide.</summary>
        private static IReadOnlyList<int> Share(int power, int hits) =>
            Enumerable.Range(0, hits).Select(k => k < hits - 1 ? power / hits : power - (power / hits * (hits - 1))).ToList();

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

            // The stamina is paid by the first card handed over; a dash is a card of its own before the blow, which then reaches the cell beside.
            int cost = CommandRules.CommandCost;
            bool dashes = def.Dash > 0 && turn.Core.GapTo(target) > 0 && !turn.Core.Player.Statuses.Has(StatusKind.Binding);
            if (dashes)
            {
                turn.Play(new CardDef(def.Id + "_dash", def.Name, BattleAttribute.None, 1, new Face(Move: def.Dash), Targets: TargetKind.Self, FixedCost: cost), target);
                cost = 0;
            }
            if (def.Blow.CracksGuard || (chain?.Blow.CracksGuard ?? false)) turn.Crack(target);

            int walk = MoveOf(turn.Core, def);
            int move = chain != null && chain.Stays && walk < 0 ? 0 : walk;
            turn.Strike(def.Id, def.Name, Share(look.Power, CutsOf(def, look.Chain)), def.Power > 0, dashes ? 0 : def.ReachMin, def.ReachMax ?? 0, def.HitsAll, look.Guard, move, def.Blow, target, cost);

            var after = turn.Battle;
            if (def.Power > 0) after = after with { Focus = 0, Bank = 0, FirstBlow = 0 };
            if (def.Power == 0)
            {
                turn.Shift(def, target);
                after = after with { Core = turn.Core };
            }
            if (def.Yields && turn.GiveWay(def, target)) after = after with { Core = turn.Core };
            if (def.Tide > 0)
            {
                after = after with { Tide = Math.Min(CommandRules.TideMax, after.Tide + def.Tide) };
                turn.Events.Add(new StanceCharged(CommandStance.Water, after.Tide));
            }
            if (def.Echo > 0)
            {
                after = after with { Echo = Math.Min(CommandRules.EchoMax, after.Echo + def.Echo), KeptEcho = Math.Min(CommandRules.EchoMax, after.KeptEcho + def.Echo) };
                turn.Events.Add(new StanceCharged(CommandStance.Shifting, after.Echo));
            }
            if (def.HpCost > 0 && !look.Lit)
            {
                var player = after.Core.Player;
                int paid = Math.Min(player.Hp - 1, def.HpCost);
                after = after with { Core = after.Core with { Player = player with { Hp = player.Hp - paid } } };
                turn.Events.Add(new HpSpent(paid, player.Hp - paid));
            }
            if (look.Focus > 0)
            {
                after = after with { Focus = battle.Stance == CommandStance.Moon ? Math.Min(CommandRules.PileMax, after.Focus + look.Focus) : look.Focus };
                turn.Events.Add(new FocusGained(after.Focus));
            }
            after = after with
            {
                GuardedThisTurn = after.GuardedThisTurn || def.Kind == CommandKind.Guard,
                JustMoved = walk != 0 || dashes,
                Last = commandId,
                UsedThisTurn = after.UsedThisTurn + 1,
                Pending = def.ChainId != null ? new List<string>() : new List<string>(after.Pending) { commandId },
            };
            turn.Battle = after;

            if (look.Dulls > 0 && turn.Core.Living.Contains(target)) turn.Dull(target, look.Dulls);
            if (look.Riposte > 0) turn.Riposte(look.Riposte);
            if (def.NextRecovery > 0) turn.RecoverMoreNextTurn(def.NextRecovery);

            var ending = look.Chain == null ? null : new Ending(look.Chain, look.Buff, Alone: def.Power == 0);
            if (chain == null)
            {
                SetOffChainsOfChains(turn, commandId, after.UsedThisTurn, target, ending);
            }
            else
            {
                int from = after.UsedThisTurn + 1 - chain.Parts.Count;
                turn.Battle = turn.Battle with { Pending = Array.Empty<string>() };
                SetOff(turn, chain, from, target, wasGuarded ? chain.GuardedBonus : 0, ending);
                SetOffChainsOfChains(turn, chain.Id, from, target, ending);
            }
            if (battle.Uses != null) turn.Count(commandId);
            return new CommandStep(turn.Battle, turn.Events);
        }

        // ---- Chains ----

        /// <summary>
        /// The last chain a technique sets off, whose motion is the one shown: only it cuts more than once, and its cuts carry the
        /// technique's buff. The first cut does so only when the technique had no blow of its own to carry it (Alone).
        /// </summary>
        private sealed record Ending(ChainDef Chain, int Buff, bool Alone);

        private static bool MayCome(CommandBattle battle, ChainDef chain, IReadOnlyCollection<string>? known) =>
            (battle.Lineages == null || LineageCatalog.MaySetOff(battle.Lineages, chain.Id)) && (battle.Chains == null || battle.Chains.Contains(chain.Id)) && !battle.SpentChains.Contains(chain.Id) && (known == null || known.Contains(chain.Id));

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

        /// <summary>The chain that <paramref name="id"/>, starting at technique <paramref name="from"/> of the turn, completes with what was finished right before it.</summary>
        private static (ChainDef Chain, int From)? MatchOfChains(CommandBattle battle, string id, int from, IReadOnlyCollection<string>? known)
        {
            foreach (var chain in ChainCatalog.OfChains)
            {
                if (chain.Parts[chain.Parts.Count - 1] != id || !MayCome(battle, chain, known)) continue;
                int? start = StartOf(battle, chain.Parts, chain.Parts.Count - 1, from);
                if (start != null) return (chain, start.Value);
            }
            return null;
        }

        /// <summary>Where the first <paramref name="count"/> parts begin when they end right before technique <paramref name="at"/>; null when they were not finished in that order.</summary>
        private static int? StartOf(CommandBattle battle, IReadOnlyList<string> parts, int count, int at)
        {
            if (count == 0) return at;
            foreach (var done in battle.Done)
            {
                if (done.To != at - 1 || done.Id != parts[count - 1]) continue;
                int? start = StartOf(battle, parts, count - 1, done.From);
                if (start != null) return start;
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

        private static void SetOffChainsOfChains(Turn turn, string id, int from, int target, Ending? ending)
        {
            while (true)
            {
                var next = MatchOfChains(turn.Battle, id, from, null);
                turn.Battle = turn.Battle with { Done = new List<Finished>(turn.Battle.Done) { new Finished(id, from, turn.Battle.UsedThisTurn) } };
                if (next == null) return;
                (id, from) = (next.Value.Chain.Id, next.Value.From);
                SetOff(turn, next.Value.Chain, from, target, 0, ending);
            }
        }

        private static void SetOff(Turn turn, ChainDef chain, int from, int target, int bonus, Ending? ending)
        {
            bool ends = ending?.Chain == chain;
            bool alone = ends && ending!.Alone;
            if (alone) turn.Battle = turn.Battle with { Focus = 0 };
            turn.Battle = turn.Battle with { SpentChains = new List<string>(turn.Battle.SpentChains) { chain.Id } };
            turn.Events.Add(new ChainSetOff(chain, from, turn.Battle.UsedThisTurn) { Unit = target });
            if (turn.Core.Result != GameResult.Ongoing) return;

            int power = ((chain.Power + bonus) * chain.Hits) + LineageCatalog.PowerFor(turn.Battle.Stance, chain.Id) + (ChainCatalog.Flatten(chain).Sum(turn.Battle.RankOf) * CommandRules.RankAdd);
            var near = turn.Core.Living.Where(u => turn.Core.GapTo(u) <= chain.Far).OrderBy(u => turn.Core.GapTo(u)).ToList();
            if (near.Count > 0)
            {
                var cuts = Share(power, ends ? chain.Hits : 1).Select((p, k) => p + (ends && (k > 0 || alone) ? ending!.Buff : 0)).ToList();
                turn.Strike(chain.Id, chain.Name, cuts, true, 0, chain.Far, chain.HitsAll, chain.Guard, 0, chain.Blow, near.Contains(target) ? target : near[0], 0);
            }
            else if (chain.Guard > 0)
            {
                turn.Strike(chain.Id, chain.Name, Array.Empty<int>(), false, 0, 0, false, chain.Guard, 0, BlowEffects.None, target, 0);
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
                LitWhen.FoeAttacking => Shown(core, target).Any(IsAttack),
                LitWhen.FoeMoving => Shown(core, target).Any(a => a.Face.Move != 0),
                LitWhen.FoeGuarded => core.Enemies[target].Body.Guard > 0,
                LitWhen.FoeCracked => core.Enemies[target].Body.Cracks > 0,
                LitWhen.UnderAttack => core.Living.Any(u => Shown(core, u).Any(a => IsAttack(a) && core.Enemies[u].Body.ReachNow(a.Face.ReachOrDefault).Contains(core.GapTo(u)))),
                LitWhen.GapIs => gap == def.LitThreshold,
                LitWhen.GapAtLeast => gap >= def.LitThreshold,
                LitWhen.GapAtMost => gap <= def.LitThreshold,
                LitWhen.UsedBefore => battle.UsedThisTurn >= def.LitThreshold,
                LitWhen.GuardAtLeast => core.Player.Guard >= def.LitThreshold,
                LitWhen.EchoHeld => battle.Echo > 0,
                LitWhen.BankAtLeast => battle.Bank >= def.LitThreshold,
                LitWhen.FocusAtLeast => battle.Focus >= def.LitThreshold,
                LitWhen.DropsAtLeast => core.Enemies[target].Body.Drops >= def.LitThreshold,
                LitWhen.FoesInReach => core.Living.Count(u => def.InReach(core.GapTo(u))) >= def.LitThreshold,
                _ => throw new ArgumentOutOfRangeException(nameof(def), def.LitWhen, "Unknown condition."),
            };
        }

        internal static bool IsAttack(EnemyActionDef action) => action.Attribute == BattleAttribute.Attack;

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
            /// <summary>鈍足 loses a stack at the end of the enemy's phase, so 1 slows its next one (command_battle_v1 §3.2).</summary>
            private const int SlowStacks = 1;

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

            /// <summary>Cuts is the power of each cut before the enemy's ひび, read only when it attacks. The rest of what a blow does goes on the enemies it left standing.</summary>
            public void Strike(
                string id, string name, IReadOnlyList<int> cuts, bool attacks, int min, int max, bool all, int guard, int move, BlowEffects blow, int target, int cost)
            {
                var hit = !attacks ? new List<int>()
                    : all ? Core.Living.Where(u => Core.GapTo(u) >= min && Core.GapTo(u) <= max).ToList()
                    : new List<int> { target };
                var bodies = hit.ToDictionary(u => u, u => Core.Enemies[u].Def.Id);

                var attributes = (attacks ? BattleAttribute.Attack : BattleAttribute.None)
                    | (guard > 0 ? BattleAttribute.Guard : BattleAttribute.None);
                if (attributes == BattleAttribute.None && move == 0) attributes = BattleAttribute.Skill;
                var cutsOn = hit.ToDictionary(u => u, u => (IReadOnlyList<int>)cuts.Select(c => c + (Core.Enemies[u].Body.Cracks * CommandRules.CrackPower)).ToList());
                var face = new Face(
                    Power: hit.Count > 0 ? cutsOn[hit[0]].Sum() : 0, Guard: guard, Move: move, Push: attacks ? blow.Push : 0,
                    Reach: attacks ? new Reach(min, max) : null,
                    Statuses: attacks && blow.Slows ? new[] { new StatusGrant(StatusKind.Slow, SlowStacks) } : null)
                {
                    Pierces = blow.Pierces,
                    Cuts = attacks ? cutsOn : null,
                };
                var targets = !attacks ? TargetKind.Self : all ? TargetKind.All : TargetKind.One;
                int before = Events.Count;
                Play(new CardDef(id, name, attributes, 1, face, Targets: targets, FixedCost: cost), target);
                var landed = Events.Skip(before).OfType<DamageDealt>().Where(d => d.Actor == Actor.Player).Select(d => d.Unit).ToList();

                // A host's parasite stands in its place by now: the blow was not on it.
                foreach (int unit in hit)
                {
                    if (!Core.Enemies[unit].Alive || Core.Enemies[unit].Def.Id != bodies[unit]) continue;
                    if (blow.Dulls > 0) Dull(unit, blow.Dulls);
                    if (blow.Stalls) Core = Core.WithEnemy(unit, Core.Enemies[unit].Body with { Stalled = true });
                    if (blow.Cracks > 0) Rift(unit, blow.Cracks);
                    if (Battle.Stance == CommandStance.Water) Drip(unit, landed.Count(u => u == unit));
                }
            }

            /// <summary>The ひび, the 影縫い, the push, the pull and the 鈍足 of a technique without a blow.</summary>
            public void Shift(CommandDef def, int target)
            {
                if (def.Blow.Cracks > 0) Rift(target, def.Blow.Cracks);
                if (def.Sews)
                {
                    Core = Core.WithEnemy(target, Core.Enemies[target].Body with { ReachCut = CommandRules.SewCut });
                    Events.Add(new FoeSewn { Unit = target });
                }
                int push = def.Blow.Push - def.Pull;
                bool slows = def.Blow.Slows || def.Sews;
                if (push == 0 && !slows) return;
                var face = new Face(
                    Push: push, Reach: new Reach(0, Constants.MoveStepMax * 8),
                    Statuses: slows ? new[] { new StatusGrant(StatusKind.Slow, SlowStacks) } : null);
                Play(new CardDef(def.Id + "_shift", def.Name, BattleAttribute.Skill, 1, face, Targets: TargetKind.One, FixedCost: 0), target);
            }

            /// <summary>The user is driven back by the push the target refused. It is not a step of the user's own: 光る条件 that ask for one do not count it.</summary>
            public bool GiveWay(CommandDef def, int target)
            {
                if (Core.Result != GameResult.Ongoing || !IsStanding(Core, target) || Core.Player.Statuses.Has(StatusKind.Binding)) return false;
                if (!Events.OfType<PushRefused>().Any(r => r.Actor == Actor.Enemy && r.Unit == target)) return false;
                Play(new CardDef(def.Id + "_yield", def.Name, BattleAttribute.None, 1, new Face(Move: -def.Blow.Push), Targets: TargetKind.Self, FixedCost: 0), target);
                return true;
            }

            public void Crack(int unit)
            {
                var body = Core.Enemies[unit].Body;
                if (body.Guard <= 0) return;
                Core = Core.WithEnemy(unit, body with { Guard = 0 });
                Events.Add(new GuardCracked(body.Guard) { Unit = unit });
            }

            private void Rift(int unit, int count)
            {
                var body = Core.Enemies[unit].Body;
                int held = Math.Min(CommandRules.CracksMax, body.Cracks + count);
                Core = Core.WithEnemy(unit, body with { Cracks = held });
                Events.Add(new FoeCracked(held) { Unit = unit });
            }

            private void Drip(int unit, int cuts)
            {
                var body = Core.Enemies[unit].Body;
                Core = Core.WithEnemy(unit, body with { Drops = body.Drops + cuts });
                while (Core.Result == GameResult.Ongoing && Core.Enemies[unit].Body.Hp > 0 && Core.Enemies[unit].Body.Drops >= CommandRules.BurstAt) Burst(unit);
            }

            private void Burst(int unit)
            {
                var body = Core.Enemies[unit].Body;
                Core = Core.WithEnemy(unit, body with { Drops = body.Drops - CommandRules.BurstAt });
                Events.Add(new DropsBurst { Unit = unit });

                // The player's own statuses (強化, 威圧) belong to the techniques: the burst neither reads nor spends them.
                var words = Core.Player.Statuses;
                Core = Core with { Player = Core.Player with { Statuses = StatusSet.Empty } };
                var face = new Face(Power: CommandRules.BurstPower, Reach: new Reach(0, Constants.MoveStepMax * 8)) { Pierces = true };
                Play(new CardDef("drops_burst", "しずく", BattleAttribute.Attack, 1, face, Targets: TargetKind.One, FixedCost: 0), unit);
                Core = Core with { Player = Core.Player with { Statuses = words } };
            }

            /// <summary>One more use of the technique, and the 段 it brings.</summary>
            public void Count(string commandId)
            {
                int uses = (Battle.Uses!.TryGetValue(commandId, out int n) ? n : 0) + 1;
                Battle = Battle with { Uses = new Dictionary<string, int>(Battle.Uses!, StringComparer.Ordinal) { [commandId] = uses } };
                int rank = CommandRules.RankAt(uses);
                if (rank <= Battle.RankOf(commandId)) return;
                Battle = Battle with { Ranks = new Dictionary<string, int>(Battle.Ranks, StringComparer.Ordinal) { [commandId] = rank } };
                Events.Add(new TechniqueGrown(commandId, rank));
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
