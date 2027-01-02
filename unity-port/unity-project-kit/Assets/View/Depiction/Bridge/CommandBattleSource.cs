// The command battle (command_battle_v1), offered to the screen as the same source the cards' battle is: the figures, omens, HP
// and falls go through CoreBattleSource and its writer, CommandLoop takes the turn's moves in place of TurnLoop, and the
// "hand" holds one face per technique. The save by replay logs a technique as it logs a card (its id, zone and enemy).
//
// It works nothing out itself: a button's numbers are CommandLoop.Look's, and the prediction of a traced line is CommandLoop
// run on a copy. A chain the player has not found is kept out of both, so no number hints at it.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using CommandCore;

namespace Depiction.Bridge
{
    public sealed class CommandBattleSource : CoreBattleSource, ICommandDesk
    {
        private readonly HashSet<string> _known;
        private CommandBattle _command;

        private readonly IReadOnlyList<string> _seats;

        private CommandBattleSource(BattleSetup setup, CommandKit kit, Opening opening, int seed, bool suggestCards, int stopAfterTurns, int chainIndex,
            int chainTotal, int disclosure, IReadOnlyList<int> disclosures, IReadOnlyDictionary<string, IReadOnlyList<string>> moves)
            : base(setup, new SeededRng(seed), opening.Open, suggestCards, stopAfterTurns, chainIndex, chainTotal, disclosure, disclosures, moves)
        {
            _seats = kit.Seats;
            Slots = kit.Slots;
            _command = opening.Battle;
            _known = new HashSet<string>(kit.Known, StringComparer.Ordinal);
            Writer.Commands = true;
            Writer.KnownChains = new HashSet<string>(kit.Known, StringComparer.Ordinal);
            Dress(Frame, _command, null);
        }

        /// <param name="setup">As for a battle of cards; its deck and stamina are not read, and its enemies are scaled here (§8).</param>
        public static CommandBattleSource Start(BattleSetup setup, CommandKit kit, int seed, bool suggestCards = false, int stopAfterTurns = 0, int chainIndex = 1,
            int chainTotal = 1, int disclosure = OmenDisclosure.Full, IReadOnlyList<int> disclosures = null, IReadOnlyDictionary<string, IReadOnlyList<string>> moves = null)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));
            if (kit == null) throw new ArgumentNullException(nameof(kit));
            BattleSetup scaled = EnemyScale.Widened(setup with
            {
                Enemy = Scaled(setup.Enemy),
                MoreEnemies = setup.MoreEnemies?.Select(Scaled).ToList(),
            });
            return new CommandBattleSource(scaled, kit, new Opening(kit), seed, suggestCards, stopAfterTurns, chainIndex, chainTotal, disclosure, disclosures, moves);
        }

        private static EnemyDef Scaled(EnemyDef def) => EnemyScale.For(def.Rank).Apply(def);

        /// <summary>Keeps what CommandLoop.Start answers while the base source is being built.</summary>
        private sealed class Opening
        {
            private readonly CommandKit _kit;

            public Opening(CommandKit kit)
            {
                _kit = kit;
            }

            public CommandBattle Battle { get; private set; }

            public StepResult Open(BattleSetup setup, IRng rng)
            {
                CommandStep step = CommandLoop.Start(setup, _kit.Commands, rng, _kit.Stance, _kit.Ranks, _kit.Lineages, _kit.Uses, _kit.Boons, _kit.Chains);
                Battle = step.State;
                return new StepResult(step.State.Core, step.Events);
            }
        }

        public override ICommandDesk Commands => this;

        public int Slots { get; }

        /// <summary>The battle with the core as it stands: an item used goes through the core alone.</summary>
        private CommandBattle Now => ReferenceEquals(_command.Core, State) ? _command : _command with { Core = State };

        // ---- the turn -----------------------------------------------------------------------------------

        private StepResult Took(CommandStep step)
        {
            _before = _command;
            _command = step.State;
            return new StepResult(step.State.Core, step.Events);
        }

        private CommandBattle _before;

        protected override StepResult BeginTurnStep() => Took(CommandLoop.BeginTurn(Now, Rng));

        protected override StepResult EndTurnStep() => Took(CommandLoop.EndTurn(Now, Rng));

        protected override StepResult PlayStep(string cardId, int target) => Took(CommandLoop.Use(Now, cardId, Rng, target));

        protected override void Written(IReadOnlyList<DepictionEvent> events)
        {
            _command = Now;
            CommandBattle before = _before ?? _command;
            _before = null;
            bool foesAct = events.Any(e => e.Kind == DepictionEventKind.TurnEnd);
            var answered = new HashSet<int>();
            for (int i = 0; i < events.Count; i++)
            {
                DepictionEvent ev = events[i];
                if (ev.Kind == DepictionEventKind.NextOmen) answered.Add(ev.Unit);
                bool last = i == events.Count - 1;
                // What the enemies' phase spends (威圧, 見切り) stays up until the enemy has acted: the frames between are read on the turn before it.
                Dress(ev.After, foesAct && !last ? before : _command, foesAct && !last ? answered : null);
                if (ev.Kind == DepictionEventKind.Chain) _known.Add(ev.ChainId);
            }
        }

        /// <summary>The cards' half of a frame out, the techniques' in. <paramref name="answered"/>: the enemies that have acted already, when the rest is read on the turn before.</summary>
        private void Dress(DepictionFrame frame, CommandBattle battle, ISet<int> answered)
        {
            frame.Hand.Clear();
            foreach (CommandTile tile in TilesOf(_command, _command, -1)) frame.Hand.Add(FaceOf(tile, frame));
            frame.Piles = new PileFrame { Shown = false };
            frame.Played = new PlayedFrame { Shown = false };
            frame.StanceHint = "";
            frame.Player.Stances = new List<StanceRow>();
            frame.Player.Statuses.InsertRange(0, CommandChips.OfPlayer(battle));
            frame.Player.Strengthened = battle.Focus > 0;
            frame.Player.Tone = battle.Stance == CommandStance.Water ? StrengthTone.Water : battle.Stance == CommandStance.Shifting ? StrengthTone.Moon : StrengthTone.Ember;
            for (int k = 0; k < frame.Enemies.Count && k < battle.Core.Enemies.Count; k++)
            {
                CombatantState body = (answered != null && answered.Contains(k) ? _command : battle).Core.Enemies[k].Body;
                if (!frame.Enemies[k].Unit.Down) frame.Enemies[k].Unit.Statuses.InsertRange(0, CommandChips.OfEnemy(body));
            }
        }

        // ---- verdicts -----------------------------------------------------------------------------------

        public override int TargetFor(string cardId) => AimAt(cardId, -1);

        public override PlayVerdict Inspect(string cardId, int target)
        {
            if (!WaitingForPlayer) return PlayVerdict.NotWaiting;
            return VerdictOf(CommandLoop.CanUse(Now, cardId, target >= 0 ? target : AimAt(cardId, -1)));
        }

        private static PlayVerdict VerdictOf(CommandRefusal refusal)
        {
            switch (refusal)
            {
                case CommandRefusal.None: return PlayVerdict.Accepted;
                case CommandRefusal.NotCarried: return PlayVerdict.NotInHand;
                case CommandRefusal.NotEnoughStamina: return PlayVerdict.NotEnoughStamina;
                case CommandRefusal.OutOfReach: return PlayVerdict.OutOfRange;
                case CommandRefusal.JustUsed: return PlayVerdict.JustUsed;
                case CommandRefusal.Bound: return PlayVerdict.Bound;
                default: return PlayVerdict.NotWaiting;
            }
        }

        private static string RefusalWord(PlayVerdict verdict)
        {
            switch (verdict)
            {
                case PlayVerdict.NotEnoughStamina: return "スタミナが足りない";
                case PlayVerdict.OutOfRange: return "届かない";
                case PlayVerdict.JustUsed: return "続けては出せない";
                case PlayVerdict.Bound: return "動けない";
                default: return "";
            }
        }

        public override string RefusalText(string cardId, PlayVerdict verdict, int target) => RefusalWord(verdict);

        public override string PreviewFor(string cardId, int target)
        {
            int aimed = target >= 0 ? target : AimAt(cardId, -1);
            if (Inspect(cardId, aimed) != PlayVerdict.Accepted) return "";
            CommandLook look = CommandLoop.Look(Now, cardId, aimed, _known);
            return look.Power > 0 ? (look.Power + look.Extra).ToString() : look.Guard > 0 ? look.Guard.ToString() : "";
        }

        public override string GuideText => "";

        protected override bool HasPlayableCard() => _command.Commands.Any(id => Inspect(id, -1) == PlayVerdict.Accepted);

        /// <summary>For unattended runs: guard first, once a turn, against a blow that lands, else the strongest blow in reach, else a step toward the enemy, else nothing.</summary>
        public override string AutoCardId
        {
            get
            {
                if (!WaitingForPlayer) return "";
                CommandBattle now = Now;
                var open = now.Commands.Where(id => Inspect(id, -1) == PlayVerdict.Accepted)
                    .Select(id => (Id: id, Def: CommandCatalog.Get(id), Look: CommandLoop.Look(now, id, AimAt(id, -1), _known))).ToList();
                int coming = now.Core.Living.Select(u => TurnLoop.PreviewOmen(now.Core, u)).Where(o => o != null && o.Lands).Sum(o => o.RawPower);
                var guard = open.Where(o => o.Def.Kind == CommandKind.Guard).OrderByDescending(o => o.Look.Guard).FirstOrDefault();
                if (now.UsedThisTurn == 0 && coming > now.Core.Player.Guard && guard.Id != null) return guard.Id;
                var blow = open.Where(o => o.Look.Power > 0).OrderByDescending(o => o.Look.Power).FirstOrDefault();
                if (blow.Id != null) return blow.Id;
                var step = open.Where(o => o.Def.Move > 0 && now.Core.GapTo(now.Core.Nearest) > 0).OrderByDescending(o => o.Def.Move).FirstOrDefault();
                return step.Id ?? "";
            }
        }

        // ---- the desk -----------------------------------------------------------------------------------

        public string LineageName => string.Join("・", (_command.Lineages ?? Array.Empty<string>()).Select(id => LineageCatalog.Get(id).Name));
        public string StanceName => CommandText.StanceName(_command.Stance);
        public string StanceText => CommandText.StanceText(_command.Stance);

        public int AimAt(string commandId, int preferred) => AimOn(Now, commandId, preferred);

        private static int AimOn(CommandBattle battle, string commandId, int preferred)
        {
            BattleState core = battle.Core;
            CommandDef def = CommandCatalog.Get(commandId);
            bool Reaches(int unit) => unit >= 0 && unit < core.Enemies.Count && core.Enemies[unit].Alive && def.InReach(core.GapTo(unit));
            if (Reaches(preferred)) return preferred;
            for (int k = 0; k < core.Enemies.Count; k++)
                if (def.ReachMax != null && Reaches(k)) return k;
            return core.Nearest;
        }

        public IReadOnlyList<CommandTile> Tiles(int preferred) => TilesOf(Now, Now, preferred);

        /// <param name="shown">The battle as the player knows it: its numbers.</param>
        /// <param name="truth">The battle as it is: whether the technique can be used.</param>
        private List<CommandTile> TilesOf(CommandBattle shown, CommandBattle truth, int preferred)
        {
            List<CommandTile> tiles = shown.Commands.Select(CommandCatalog.Get)
                .OrderBy(def => def.Kind == CommandKind.Guard ? 0 : def.Kind == CommandKind.Skill ? 1 : 2).ThenBy(def => def.Move)
                .Select(def => TileOf(shown, truth, def, preferred)).ToList();
            IReadOnlyList<string> seats = TechniquePrep.SeatsOf(_seats, tiles.Select(t => t.Id), Slots);
            foreach (CommandTile tile in tiles)
                for (int i = 0; i < seats.Count; i++)
                    if (seats[i] == tile.Id) tile.Seat = i;
            return tiles;
        }

        private CommandTile TileOf(CommandBattle shown, CommandBattle truth, CommandDef def, int preferred)
        {
            int target = AimOn(shown, def.Id, preferred);
            CommandLook look = CommandLoop.Look(shown, def.Id, Math.Max(0, target), _known);
            CommandRefusal refusal = CommandLoop.CanUse(truth, def.Id, AimOn(truth, def.Id, preferred));
            int rank = shown.RankOf(def.Id);
            var tile = new CommandTile
            {
                Id = def.Id, Name = def.Name, Rank = rank, Lineage = TechniquePrep.LineageOf(def.Id), Corners = TechniquePrep.CornersOf(def.Id), Role = RoleOf(def.Kind), Target = target,
                Lit = look.Lit, ChainName = look.Chain?.Name ?? "", Verdict = VerdictOf(refusal), Refusal = RefusalWord(VerdictOf(refusal)),
                Text = CommandText.Of(def.Id, rank), LitText = CommandText.LitOf(def.Id), Notes = CommandText.NotesOf(CommandText.Of(def.Id) + CommandText.LitOf(def.Id)),
            };
            int steps = CommandLoop.MoveOf(shown.Core, def);
            (tile.Icon, tile.Number) = BadgeOf(def, look, steps);
            tile.Facts.Add(new CommandFact { Icon = CommandIcon.Stamina, Word = "スタミナ", Number = CommandRules.CommandCost.ToString() });
            if (look.Power > 0) tile.Facts.Add(new CommandFact { Icon = CommandIcon.Attack, Word = "ダメージ", Number = (look.Power + look.Extra).ToString() });
            if (look.Guard > 0) tile.Facts.Add(new CommandFact { Icon = CommandIcon.Guard, Word = "Guard", Number = look.Guard.ToString() });
            if (look.Focus > 0) tile.Facts.Add(new CommandFact { Icon = CommandIcon.Focus, Word = CommandChips.Focus, Number = look.Focus.ToString() });
            if (steps == 0) steps = def.Dash;
            if (steps != 0) tile.Facts.Add(new CommandFact { Icon = steps > 0 ? CommandIcon.Forward : CommandIcon.Back, Word = steps > 0 ? "前へ" : "後ろへ", Number = Math.Abs(steps).ToString() });
            if (def.ReachMax != null) tile.Facts.Add(new CommandFact { HasIcon = false, Word = "届く間合い", Number = ReachText(def) });
            return tile;
        }

        /// <summary>The one number of the button, and the picture that says what it counts; no number has a sign, and no technique is without one (ui-design-base-v1 §6.1).</summary>
        internal static (CommandIcon, string) BadgeOf(CommandDef def, CommandLook look, int steps)
        {
            if (look.Power > 0) return (CommandIcon.Attack, (look.Power + look.Extra).ToString());
            if (look.Focus > 0 || def.Heft > 0) return (CommandIcon.Focus, look.Focus.ToString());
            if (def.Sews) return (CommandIcon.Sew, CommandRules.SewCut.ToString());
            if (def.Tide > 0) return (CommandIcon.Tide, def.Tide.ToString());
            if (def.Kind == CommandKind.Skill && steps != 0) return (steps > 0 ? CommandIcon.Forward : CommandIcon.Back, Math.Abs(steps).ToString());
            if (def.Pull > 0) return (CommandIcon.Back, def.Pull.ToString());
            if (def.NextRecovery > 0) return (CommandIcon.Breath, def.NextRecovery.ToString());
            return (CommandIcon.Guard, look.Guard > 0 ? look.Guard.ToString() : "");
        }

        private static string ReachText(CommandDef def) => def.ReachMin == def.ReachMax ? def.ReachMin.ToString() : def.ReachMin + "〜" + def.ReachMax;

        private static CommandRole RoleOf(CommandKind kind) =>
            kind == CommandKind.Attack ? CommandRole.Attack : kind == CommandKind.Guard ? CommandRole.Guard : CommandRole.Skill;

        internal static CardAim AimOf(CommandDef def) => def.ReachMax != null && !def.HitsAll ? CardAim.Single : CardAim.Self;

        private static CardFace FaceOf(CommandTile tile, DepictionFrame frame)
        {
            CommandDef def = CommandCatalog.Get(tile.Id);
            CardAim aim = AimOf(def);
            var face = new CardFace
            {
                Id = tile.Id, ArtId = tile.Id, Name = tile.Name, Cost = CommandRules.CommandCost, PrintedCost = CommandRules.CommandCost, Aim = aim,
                Kind = tile.Role == CommandRole.Attack ? CardKind.Attack : tile.Role == CommandRole.Guard ? CardKind.Guard : def.Move != 0 ? CardKind.Move : CardKind.Skill,
                Affects = aim == CardAim.Self ? (UnitSide?)(def.HitsAll ? UnitSide.Enemy : UnitSide.Player) : null,
                ValueText = tile.Number, Description = tile.Text, TraitLit = tile.Lit, TargetUnit = aim == CardAim.Single ? tile.Target : -1,
                RequiredRangeGlyph = def.ReachMax != null ? ReachText(def) : "",
            };
            if (def.Move != 0) face.Values.Add(new CardValue { Kind = def.Move > 0 ? CardValueKind.Close : CardValueKind.Back, Number = Math.Abs(def.Move).ToString() });
            if (def.ReachMax != null) face.ReachCells = FloorCells.ReachOf(new Reach(def.ReachMin, def.ReachMax.Value), frame.Floor.PlayerCell, frame.Floor.PlayerSize, frame.Floor.Cells);
            return face;
        }

        /// <summary>A copy in which every chain not found yet counts as spent, so that none of them goes off in a prediction.</summary>
        private CommandBattle AsKnown(CommandBattle battle) =>
            battle with { SpentChains = battle.SpentChains.Concat(ChainCatalog.All.Select(c => c.Id).Where(id => !_known.Contains(id))).Distinct().ToList() };

        public TracePlan Plan(IReadOnlyList<string> line, int preferred)
        {
            if (line == null) throw new ArgumentNullException(nameof(line));
            CommandBattle truth = Now, shown = AsKnown(truth);
            var plan = new TracePlan();
            int used = truth.UsedThisTurn;
            for (int i = 0; i < line.Count; i++)
            {
                truth = Ahead(truth, line[i], preferred)?.State ?? truth;
                CommandStep step = Ahead(shown, line[i], preferred);
                if (step == null) continue;
                shown = step.State;
                plan.Damage += step.Events.OfType<DamageDealt>().Where(d => d.Actor == Actor.Player).Sum(d => d.Damage);
                plan.Damage += step.Events.OfType<WallHit>().Where(w => w.Actor == Actor.Enemy).Sum(w => w.Damage);
                foreach (ChainSetOff off in step.Events.OfType<ChainSetOff>())
                {
                    int from = Math.Max(0, off.From - used - 1);
                    int row = plan.Marks.Where(m => m.To >= from).Select(m => m.Row + 1).DefaultIfEmpty(0).Max();
                    plan.Marks.Add(new ChainMark { From = from, To = i, Id = off.Chain.Id, Name = off.Chain.Name, Tier = CommandText.TierOf(off.Chain), Row = row });
                }
            }
            plan.StaminaAfter = shown.Core.Player.Stamina;
            plan.PlayerCellAfter = shown.Core.Player.Cell;
            plan.PlayerHpAfter = shown.Core.Player.Hp;
            plan.PlayerGuardAfter = shown.Core.Player.Guard;
            for (int k = 0; k < Frame.Enemies.Count && k < shown.Core.Enemies.Count; k++)
            {
                // A parasite that came out stands in its host's place: the one on screen is down.
                bool same = shown.Core.Enemies[k].Def.Id == State.Enemies[k].Def.Id;
                plan.EnemyHpAfter.Add(same ? Math.Max(0, shown.Core.Enemies[k].Body.Hp) : 0);
            }
            plan.Tiles = TilesOf(shown, truth, preferred);
            return plan;
        }

        /// <summary>The technique used on a copy; null when it cannot be. The dice are a prediction's own, so the battle's stay where they are.</summary>
        private static CommandStep Ahead(CommandBattle battle, string id, int preferred)
        {
            int target = AimOn(battle, id, preferred);
            return CommandLoop.CanUse(battle, id, target) == CommandRefusal.None ? CommandLoop.Use(battle, id, new SeededRng(0), target) : null;
        }

        public IReadOnlyList<FoundChain> Found(int preferred)
        {
            var found = new List<FoundChain>();
            CommandBattle now = Now;
            foreach (ChainDef chain in ChainCatalog.All.Reverse())
            {
                if (!_known.Contains(chain.Id) || (now.Lineages != null && !LineageCatalog.MaySetOff(now.Lineages, chain.Id))) continue;
                List<string> line = chain.Parts.SelectMany(part => Pressed(now, part)).ToList();
                if (line.Any(id => !now.Commands.Contains(id))) continue;
                int tier = CommandText.TierOf(chain);
                string refusal = now.SpentChains.Contains(chain.Id) ? "このターンは使った"
                    : now.Core.Player.Stamina < line.Count * CommandRules.CommandCost ? "スタミナが足りない"
                    : Plan(line, preferred).Marks.Any(m => m.Id == chain.Id) ? "" : "いまは続かない";
                found.Add(new FoundChain
                {
                    Id = chain.Id, Name = chain.Name, Tier = tier, TierWord = CommandText.TierWord(tier), Text = CommandText.OfChain(chain.Id),
                    Commands = line, CommandNames = line.Select(CommandText.NameOf).ToList(), Refusal = refusal,
                });
            }
            return found.OrderByDescending(c => c.Tier).ToList();
        }

        /// <summary>A part as it is traced: a chain learned as a technique stands for its whole order.</summary>
        private static IEnumerable<string> Pressed(CommandBattle battle, string part) =>
            !ChainCatalog.IsChain(part) || battle.Commands.Contains(part) ? new[] { part } : ChainCatalog.Get(part).Parts.SelectMany(p => Pressed(battle, p));
    }
}
