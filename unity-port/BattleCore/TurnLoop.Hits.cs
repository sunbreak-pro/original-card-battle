using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleCore
{
    /// <summary>
    /// Moves and hits (#584): a mover's own move (<see cref="MoveSelf"/>), the push or pull of the
    /// foes a face hit and the order it takes them in, what the one hit does back (見切り and the
    /// OnHit stances), and who fell.
    /// </summary>
    public static partial class TurnLoop
    {
        /// <summary>
        /// §7.3: 前へ / 後ろへ n of the holder's own, as far as the line allows — a move face, or the
        /// 俊敏 free cell (#48). 呪縛 stops it outright and 鉤爪 catches a move back (#51); the mover's
        /// own 鈍足 takes one cell off. A cell that changes is 移動後 (§2.3) for the rest of the turn
        /// and records the way it went (LastMove, #51: root_m), and an enemy that moves itself pays
        /// each 根縛り the player holds.
        /// </summary>
        private static BattleState MoveSelf(BattleState state, Actor actor, int unit, int move, List<BattleEvent> events)
        {
            var self = Get(state, actor, unit);
            if (self.Statuses.Has(StatusKind.Binding))
            {
                // #51 (roster §4.1 呪縛): the holder's own movement effect does not resolve at all.
                events.Add(new MoveBlocked(actor, StatusKind.Binding) { Unit = unit });
                return state;
            }

            int cells = Combat.CellsAfterSlow(Math.Abs(move), self.Statuses);
            if (cells == 0)
            {
                events.Add(new MoveBlocked(actor, StatusKind.Slow) { Unit = unit });
                return state;
            }

            var shift = Field.Move(state, actor, Math.Sign(move) * cells, unit);
            if (shift.To == shift.From) return state;

            if (move < 0 && self.Statuses.Has(StatusKind.Hook))
            {
                // #51 (roster §5.1 鉤爪): a move back that would go is stopped at 0 cells and spends one
                // stack. One that 鈍足 already stopped, or that the edge of the line would stop anyway,
                // is not caught, and keeps the stack.
                state = Consume(state, actor, unit, StatusKind.Hook, events);
                events.Add(new MoveBlocked(actor, StatusKind.Hook) { Unit = unit });
                if (actor == Actor.Player) state = state with { PlayerHistory = state.History.WithHookSnag(state.Turn) };
                return state;
            }

            // 移動後 (§2.3): the holder's own cell changed, so the rest of this turn reads it.
            state = Set(state, actor, unit, self with { Cell = shift.To, Moved = true, LastMove = Math.Sign(move) });
            events.Add(new CellsMoved(actor, shift.From, shift.To, Pushed: false) { Unit = unit });

            // #962 (roster §15.1 影縫い): each own move that changed the cell costs HP, past Guard.
            if (self.Statuses.Has(StatusKind.Shadowstitch))
            {
                var stitched = Get(state, actor, unit);
                int hpAfter = Math.Max(0, stitched.Hp - Statuses.ShadowstitchHpPerMove);
                events.Add(new StatusHpChanged(actor, StatusKind.Shadowstitch, hpAfter - stitched.Hp, hpAfter) { Unit = unit });
                state = Set(state, actor, unit, stitched with { Hp = hpAfter });
            }

            // 根縛り: an enemy that moves itself pays for it for each such stance the player holds.
            if (actor == Actor.Enemy)
            {
                foreach (var bind in state.Player.StanceList)
                {
                    if (bind.Def.Hook != StanceHook.BreakOnFoeMove || bind.Def.Break <= 0 || bind.StoppedIn(state.Turn)) continue;
                    events.Add(new StanceFired(Actor.Player, bind.Source, StanceHook.BreakOnFoeMove) { Unit = unit });
                    state = Break(state, Actor.Player, Actor.Enemy, unit, bind.Def.Break, unit, events);
                }
            }
            return state;
        }

        /// <summary>
        /// §7.3: the push or pull of a face, on each foe it hit, in <see cref="PushOrder"/>. The
        /// caller has checked the face pushes and hit someone. Over is true when wall damage ended
        /// the battle; the caller stops resolving.
        /// </summary>
        private static BattleState PushFoes(BattleState state, Resolution r, List<BattleEvent> events, out bool over)
        {
            over = false;
            Actor actor = r.Actor;
            Actor foeSide = r.FoeSide;
            int push = r.Face.Push;

            // §7.3: push (away) / pull (in) the opponent; Guard does not stop it. A large opponent
            // refuses it, and so does one standing in 錨の構え. The cells a push could not take
            // become wall damage; a pull just stops.
            int cells = Combat.CellsAfterSlow(Math.Abs(push), Get(state, actor, r.Unit).Statuses);
            bool blockedBySlow = false;
            foreach (int foe in PushOrder(state, foeSide, r.Hit, push))
            {
                if (!r.Stands(state, foe)) continue;
                var other = Get(state, foeSide, foe);
                int eventUnit = r.EventUnit(foe);
                if (other.Size >= 2)
                {
                    events.Add(new PushRefused(foeSide, other.Size) { Unit = eventUnit });
                    continue;
                }

                // #962 (§7.5): a ghost refuses push and pull at size 1 too, and so takes no wall damage.
                if (foeSide == Actor.Enemy && state.Enemies[foe].Def.Lineage == EnemyLineage.Ghost)
                {
                    events.Add(new PushRefused(foeSide, other.Size) { Unit = eventUnit, ByLineage = true });
                    continue;
                }
                var immune = other.StanceList.FirstOrDefault(entry => entry.Def.Hook == StanceHook.PushImmune && !entry.StoppedIn(state.Turn));
                if (immune != null)
                {
                    events.Add(new StanceFired(foeSide, immune.Source, StanceHook.PushImmune) { Unit = eventUnit });
                    events.Add(new PushRefused(foeSide, other.Size) { Unit = eventUnit, ByStance = true });
                    continue;
                }
                if (cells == 0)
                {
                    if (!blockedBySlow) events.Add(new MoveBlocked(actor, StatusKind.Slow) { Unit = r.Unit });
                    blockedBySlow = true;
                    continue;
                }

                // A positive Push sends the opponent away from us, which is "away" from their foe (−).
                var shift = Field.Move(state, foeSide, -Math.Sign(push) * Math.Min(cells, other.PushLimit ?? cells), foe);
                if (shift.To != shift.From)
                {
                    other = other with { Cell = shift.To };
                    state = Set(state, foeSide, foe, other);
                    events.Add(new CellsMoved(foeSide, shift.From, shift.To, Pushed: true) { Unit = foe });
                }
                if (push > 0 && shift.Blocked > 0)
                {
                    state = RaiseScale(state, foeSide, events);
                    other = Get(state, foeSide, foe);
                    int raw = Field.WallDamage(shift.Blocked);
                    var (damage, guardAfter, absorbed) = Combat.ApplyGuard(raw, other.Guard);
                    other = other with { Guard = guardAfter, Hp = Math.Max(0, other.Hp - damage) };
                    state = Set(state, foeSide, foe, other);
                    events.Add(new WallHit(foeSide, shift.Blocked, raw, absorbed, damage, other.Guard, other.Hp) { Unit = foe });
                    state = OnFall(state, foeSide, foe, events, out over);
                    if (over) return state;
                }
            }
            return state;
        }

        /// <summary>
        /// What the one hit does back, once the blow has landed and it still stands: 見切り returns
        /// half of what its Guard absorbed (rounded up; spent only when there was something to
        /// return), then an OnHit stance reacts (司祭の祈り, 槍衾).
        /// </summary>
        private static BattleState OnHitReactions(
            BattleState state, Actor attacker, int attackerUnit, Actor victim, int victimUnit, int absorbed, List<BattleEvent> events)
        {
            int enemyUnit = victim == Actor.Enemy ? victimUnit : attackerUnit;

            var hurt = Get(state, victim, victimUnit);
            if (hurt.Statuses.Has(StatusKind.Parry) && absorbed > 0)
            {
                state = Consume(state, victim, victimUnit, StatusKind.Parry, events);
                int raw = Half(absorbed);
                var striker = Get(state, attacker, attackerUnit);
                var (damage, guardAfter, soaked) = Combat.ApplyGuard(raw, striker.Guard);
                striker = striker with { Guard = guardAfter, Hp = Math.Max(0, striker.Hp - damage) };
                state = Set(state, attacker, attackerUnit, striker);
                events.Add(new Reflected(victim, attacker, raw, soaked, damage, striker.Guard, striker.Hp) { Unit = enemyUnit });
            }

            hurt = Get(state, victim, victimUnit);
            if (hurt.Riposte > 0)
            {
                state = Set(state, victim, victimUnit, hurt with { Riposte = 0 });
                var striker = Get(state, attacker, attackerUnit);
                var (damage, guardAfter, soaked) = Combat.ApplyGuard(hurt.Riposte, striker.Guard);
                striker = striker with { Guard = guardAfter, Hp = Math.Max(0, striker.Hp - damage) };
                state = Set(state, attacker, attackerUnit, striker);
                events.Add(new Reflected(victim, attacker, hurt.Riposte, soaked, damage, striker.Guard, striker.Hp) { Unit = enemyUnit });
            }

            // §4 (v4.4): each OnHit stance on the list reacts on its own; OncePerTurn is counted per entry.
            int entries = Get(state, victim, victimUnit).StanceList.Count;
            for (int i = 0; i < entries; i++)
            {
                hurt = Get(state, victim, victimUnit);
                var entry = hurt.StanceList[i];
                var stance = entry.Def;
                if (stance.Hook != StanceHook.OnHit || entry.StoppedIn(state.Turn)) continue;
                if (stance.OncePerTurn && entry.ReactedTurn == state.Turn) continue;

                events.Add(new StanceFired(victim, entry.Source, StanceHook.OnHit) { Unit = enemyUnit });
                var reacted = new List<StanceEntry>(hurt.StanceList);
                reacted[i] = entry with { ReactedTurn = state.Turn };
                state = Set(state, victim, victimUnit, hurt with { Stances = reacted });
                if (stance.Stamina > 0) state = GainStamina(state, victim, victimUnit, stance.Stamina, events);
                if (stance.Guard > 0)
                {
                    hurt = Get(state, victim, victimUnit);
                    hurt = hurt with { Guard = hurt.Guard + stance.Guard };
                    state = Set(state, victim, victimUnit, hurt);
                    events.Add(new GuardGained(victim, stance.Guard, hurt.Guard) { Unit = enemyUnit });
                }
                if (stance.Status.HasValue && stance.StatusStacks > 0 && !Combat.IsDefeated(Get(state, attacker, attackerUnit).Hp))
                {
                    state = ApplyStatus(state, victim, attacker, attackerUnit, enemyUnit, stance.Status.Value, stance.StatusStacks, events);
                }
            }
            return state;
        }

        /// <summary>A push moves the farthest foe first, a pull the nearest first; the player is a single foe.</summary>
        private static IReadOnlyList<int> PushOrder(BattleState state, Actor foeSide, IReadOnlyList<int> hit, int push)
        {
            if (foeSide == Actor.Player || hit.Count < 2) return hit;
            var order = new List<int>(hit);
            order.Sort((a, b) => state.Enemies[a].Body.Cell.CompareTo(state.Enemies[b].Body.Cell));
            if (push > 0) order.Reverse();
            return order;
        }

        /// <summary>
        /// §17.6 F9: after a hit, see who fell. Over is true when that ended the battle (the player,
        /// or the last standing enemy); the caller stops resolving. An enemy that falls while others
        /// stand leaves its cells and its omen, and the card goes on.
        /// </summary>
        private static BattleState OnFall(BattleState state, Actor side, int unit, List<BattleEvent> events, out bool over)
        {
            over = false;
            if (!Combat.IsDefeated(Get(state, side, unit).Hp)) return state;
            if (side == Actor.Player)
            {
                over = true;
                return state;
            }

            // #962 (§7.5): a host does not fall for good. It leaves its omens and waits for the card or
            // the step that felled it to finish; then its parasite comes out (EmergeParasites).
            var enemy = state.Enemies[unit];
            if (enemy.EmergePending) return state;
            if (enemy.Def.Parasite != null && enemy.Host == null)
            {
                events.Add(new HostFell(Actor.Enemy, enemy.Def.Id) { Unit = unit });
                return state.WithUnit(unit, enemy with { Omen = null, Plan = null, Later = null, LaterPlan = null, EmergePending = true });
            }

            if (state.Living.Count == 0 && !AnyEmergePending(state))
            {
                over = true;
                return state;
            }
            events.Add(new EnemyDefeated(Actor.Enemy) { Unit = unit });
            return state.WithOmen(unit, null);
        }

        /// <summary>Half, rounded up: 転換 and 見切り.</summary>
        private static int Half(int value) => value <= 0 ? 0 : (value + 1) / 2;
    }
}
