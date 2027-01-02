// CoreScriptWriter (see CoreScriptWriter.cs): the command battle's own events (command_battle_v1). A technique is one screen
// event and every chain it sets off is another, whatever cards CommandLoop handed the core for them.
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using CommandCore;

namespace Depiction.Bridge
{
    public sealed partial class CoreScriptWriter
    {
        /// <summary>The battle is fought with techniques: CommandUsed and ChainSetOff open the screen events, and a CardPlayed opens none.</summary>
        internal bool Commands { get; set; }

        /// <summary>The chains the player has found; one set off for the first time is added as it is written.</summary>
        internal ISet<string> KnownChains { get; set; }

        private DepictionEvent OpenCommand(CommandUsed used)
        {
            DepictionEvent ev = NewEvent(DepictionEventKind.PlayCard, used.Command.Name);
            ev.Technique = true;
            ev.CardId = used.Command.Id;
            ev.Aim = CommandBattleSource.AimOf(used.Command);
            if (ev.Aim == CardAim.Single) ev.Unit = used.Unit;
            return ev;
        }

        private DepictionEvent OpenChain(ChainSetOff off)
        {
            DepictionEvent ev = NewEvent(DepictionEventKind.Chain, off.Chain.Name);
            ev.Unit = off.Chain.HitsAll ? -1 : off.Unit;
            ev.ChainId = off.Chain.Id;
            ev.ChainTier = CommandText.TierOf(off.Chain);
            ev.ChainParts = string.Join(" → ", off.Chain.Parts.Select(CommandText.NameOf));
            ev.ChainFound = KnownChains != null && KnownChains.Add(off.Chain.Id);
            return ev;
        }

        private bool ApplyCommandEvent(BattleEvent e, DepictionEvent ev)
        {
            switch (e)
            {
                case CommandUsed _:
                case ChainSetOff _:
                case StanceCharged _:
                case TechniqueGrown _:
                    return true;
                case DropsBurst _:
                    _dropsBurst = true;
                    return true;
                case FoeCracked rift:
                    ev.Cues.Add(Word(UnitSide.Enemy, rift.Unit, CommandChips.Cracks, rift.Held));
                    return true;
                case FoeSewn sewn:
                    ev.Cues.Add(Word(UnitSide.Enemy, sewn.Unit, CommandChips.Sewn, 0));
                    return true;
                case AttackBlunted blunted:
                    ev.Cues.Add(Word(UnitSide.Enemy, blunted.Unit, CommandChips.Blunted, blunted.Amount));
                    return true;
                case HpSpent spent:
                    SetHp(ev, Actor.Player, 0, -spent.Amount, spent.HpAfter, "");
                    return true;
                case GuardCracked cracked:
                    _tracks[cracked.Unit].Model.Guard = 0;
                    ev.Cues.Add(new Cue { Kind = CueKind.GuardBlock, Target = UnitSide.Enemy, Amount = cracked.Lost, GuardAfter = 0, Unit = cracked.Unit });
                    return true;
                case FocusGained focus:
                    ev.Cues.Add(Word(UnitSide.Player, 0, CommandChips.Focus, focus.FocusAfter));
                    return true;
                case RiposteSet riposte:
                    ev.Cues.Add(Word(UnitSide.Player, 0, CommandChips.Riposte, riposte.Amount));
                    return true;
                case AttackDulled dulled:
                    ev.Cues.Add(Word(UnitSide.Enemy, dulled.Unit, CommandChips.Dulled, dulled.Amount));
                    return true;
                default:
                    return false;
            }
        }

        private static Cue Word(UnitSide side, int unit, string word, int held) =>
            new Cue { Kind = CueKind.StatusChange, Target = side, Unit = unit, Text = word, Amount = held, StacksAfter = held, Fx = FxSystem.Spirit, Intensity = EffectStrength.Uniform };

        private bool _dropsBurst;
        private readonly List<(DamageDealt Sum, List<CutLanding> Cuts)> _cutsOfSums = new List<(DamageDealt, List<CutLanding>)>();

        private List<CutLanding> CutsOf(DamageDealt sum)
        {
            foreach ((DamageDealt of, List<CutLanding> cuts) in _cutsOfSums)
                if (ReferenceEquals(of, sum)) return cuts;
            return null;
        }

        private static CutLanding LandingOf(DamageDealt cut) => new CutLanding(cut.Damage, cut.TargetHpAfter, cut.TargetGuardAfter, cut.Absorbed > 0);

        /// <summary>
        /// The cuts of one technique or chain on an enemy as one blow with their sum (the screen plays one motion for a technique),
        /// and what each of them left kept beside it, for the screen to land them one after another within that motion (CutRun).
        /// </summary>
        private IReadOnlyList<BattleEvent> OneBlowEach(IReadOnlyList<BattleEvent> events)
        {
            _cutsOfSums.Clear();
            var merged = new List<BattleEvent>();
            for (int i = 0; i < events.Count; i++)
            {
                if (!(events[i] is DamageDealt cut) || cut.Actor != Actor.Player)
                {
                    merged.Add(events[i]);
                    continue;
                }
                int at = merged.Count;
                while (at > 0 && (merged[at - 1] is DamageDealt || merged[at - 1] is StatusConsumed)) at--;
                int first = merged.FindIndex(at, e => e is DamageDealt d && d.Actor == Actor.Player && d.Unit == cut.Unit);
                if (first < 0)
                {
                    merged.Add(cut);
                    continue;
                }
                var before = (DamageDealt)merged[first];
                merged.RemoveAt(first);
                DamageDealt sum = cut with
                {
                    Raw = before.Raw + cut.Raw, Absorbed = before.Absorbed + cut.Absorbed, Damage = before.Damage + cut.Damage,
                    Multiplier = before.Multiplier ?? cut.Multiplier, TakenStance = before.TakenStance ?? cut.TakenStance,
                };
                merged.Add(sum);
                List<CutLanding> cuts = CutsOf(before) ?? new List<CutLanding> { LandingOf(before) };
                cuts.Add(LandingOf(cut));
                _cutsOfSums.RemoveAll(c => ReferenceEquals(c.Sum, before));
                _cutsOfSums.Add((sum, cuts));
            }
            return merged;
        }
    }
}
