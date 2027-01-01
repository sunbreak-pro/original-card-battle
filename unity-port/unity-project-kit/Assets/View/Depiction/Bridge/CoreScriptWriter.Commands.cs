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
                case DropsBurst _:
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

        /// <summary>
        /// The cuts of one technique or chain on an enemy as one blow with their sum: the screen plays one motion and one number
        /// for a technique (2026-12-31-command-battle.md), and an event of five blows would run past the 2.0 s it may take.
        /// </summary>
        private static IReadOnlyList<BattleEvent> OneBlowEach(IReadOnlyList<BattleEvent> events)
        {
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
                merged.Add(cut with
                {
                    Raw = before.Raw + cut.Raw, Absorbed = before.Absorbed + cut.Absorbed, Damage = before.Damage + cut.Damage,
                    Multiplier = before.Multiplier ?? cut.Multiplier, TakenStance = before.TakenStance ?? cut.TakenStance,
                });
            }
            return merged;
        }
    }
}
