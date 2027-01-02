using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;

namespace CommandCore
{
    /// <summary>A technique or chain finished this turn: its id and the first and last technique of the turn it covers, from 1.</summary>
    public sealed record Finished(string Id, int From, int To);

    /// <summary>
    /// A command battle: BattleCore's battle (enemies, omens, line, statuses) and what the turn of
    /// techniques remembers. <see cref="CommandLoop"/> moves it forward. Everything from Pending on is this turn's.
    /// </summary>
    public sealed record CommandBattle(BattleState Core, IReadOnlyList<string> Commands, CommandStance Stance)
    {
        /// <summary>段 by technique id, 0〜<see cref="CommandRules.RankMax"/>.</summary>
        public IReadOnlyDictionary<string, int> Ranks { get; init; } = new Dictionary<string, int>();

        /// <summary>Uses by technique id, counted on by the battle, which raises <see cref="Ranks"/> with them; null for a fight of fixed 段.</summary>
        public IReadOnlyDictionary<string, int>? Uses { get; init; }

        /// <summary>The 流派 of this fight, the stance's first; null for no limit on the chains.</summary>
        public IReadOnlyList<string>? Lineages { get; init; }

        /// <summary>The chains whose 伝書 is at hand (<see cref="Scrolls.AtHand"/>), which alone go off; null for all.</summary>
        public IReadOnlyCollection<string>? Chains { get; init; }

        /// <summary>集中: added to the next technique with a blow. Stays from turn to turn.</summary>
        public int Focus { get; init; }

        /// <summary>The techniques since the last chain, which the next chain is matched on.</summary>
        public IReadOnlyList<string> Pending { get; init; } = Array.Empty<string>();
        public IReadOnlyList<Finished> Done { get; init; } = Array.Empty<Finished>();

        /// <summary>The chains set off this turn; each comes once a turn.</summary>
        public IReadOnlyList<string> SpentChains { get; init; } = Array.Empty<string>();
        public string? Last { get; init; }
        public int UsedThisTurn { get; init; }
        public bool GuardedThisTurn { get; init; }
        public bool JustMoved { get; init; }

        /// <summary>変幻の構え: 残像, 0〜<see cref="CommandRules.EchoMax"/>, from the last enemy phase and from techniques. Gone when the turn ends, but for <see cref="KeptEcho"/>.</summary>
        public int Echo { get; init; }

        /// <summary>The 残像 techniques gave this turn, which the next turn still has.</summary>
        public int KeptEcho { get; init; }

        /// <summary>鉄壁の構え: what Guard took, for the next blow. Stays from turn to turn.</summary>
        public int Bank { get; init; }

        /// <summary>灯の石板's 戦意: Guard the first turn opens with, and what the battle's first blow adds to its total, once.</summary>
        public int StartGuard { get; init; }
        public int FirstBlow { get; init; }

        /// <summary>水の構え: 流れ, 0〜<see cref="CommandRules.TideMax"/>. Stays from turn to turn.</summary>
        public int Tide { get; init; }

        public int RankOf(string id) => Ranks.TryGetValue(id, out int rank) ? rank : 0;
    }

    /// <summary>What an explorer grew for every fight (dungeon_exploration_v4.md §3.6, 戦意).</summary>
    public sealed record BattleBoons(int Guard, int FirstBlow, int Stamina);

    public enum CommandRefusal
    {
        None,
        BattleOver,
        NotPlayerTurn,
        NotCarried,
        NotEnoughStamina,

        /// <summary>command_battle_v1 §3: not twice in a row within a turn.</summary>
        JustUsed,
        NoSuchTarget,
        OutOfReach,

        /// <summary>呪縛: the technique only moves.</summary>
        Bound,
    }

    /// <summary>
    /// What a technique would do now. Chain is the last chain it would set off, null for none; the screen
    /// may name it only once the player has found it (command_battle_v1 §5). Power is the sum of the technique's own cuts;
    /// Buff, already in it, is what each cut of the chain's motion gets as well (command_battle_v1 §3.1). Extra, not in it, is
    /// what the target's ひび adds to the technique's own cuts.
    /// </summary>
    public sealed record CommandLook(bool Lit, int Power, int Guard, int Focus, int Riposte, int Dulls, ChainDef? Chain, int Buff = 0, int Extra = 0);

    /// <summary>The player used a technique. The core's events for it follow.</summary>
    public sealed record CommandUsed(CommandDef Command, bool Lit) : BattleEvent(Actor.Player);

    /// <summary>A chain was completed by techniques From〜To of this turn. Its blow follows, unless the battle is over or nobody stands in reach.</summary>
    public sealed record ChainSetOff(ChainDef Chain, int From, int To) : BattleEvent(Actor.Player);

    /// <summary>The enemy's Guard was broken before the blow.</summary>
    public sealed record GuardCracked(int Lost) : BattleEvent(Actor.Enemy);

    public sealed record FocusGained(int FocusAfter) : BattleEvent(Actor.Player);

    /// <summary>鉄壁の構え, 水の構え or 変幻の構え: what the stance holds now.</summary>
    public sealed record StanceCharged(CommandStance Stance, int Held) : BattleEvent(Actor.Player);

    /// <summary>焚きつけ: the HP a technique took from its user.</summary>
    public sealed record HpSpent(int Amount, int HpAfter) : BattleEvent(Actor.Player);

    public sealed record RiposteSet(int Amount) : BattleEvent(Actor.Player);

    /// <summary>次の攻撃を −n: Amount is what the enemy (Unit) holds now.</summary>
    public sealed record AttackDulled(int Amount) : BattleEvent(Actor.Enemy);

    /// <summary>ひび: Held is how many the enemy (Unit) has now.</summary>
    public sealed record FoeCracked(int Held) : BattleEvent(Actor.Enemy);

    /// <summary>影縫い on the enemy (Unit).</summary>
    public sealed record FoeSewn() : BattleEvent(Actor.Enemy);

    /// <summary>しずく: enough of them on the enemy (Unit) burst. The damage follows.</summary>
    public sealed record DropsBurst() : BattleEvent(Actor.Enemy);

    /// <summary>A technique reached a 段 by its uses.</summary>
    public sealed record TechniqueGrown(string CommandId, int Rank) : BattleEvent(Actor.Player);

    public sealed record CommandStep(CommandBattle State, IReadOnlyList<BattleEvent> Events);
}
