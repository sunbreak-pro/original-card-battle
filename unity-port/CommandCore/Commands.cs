using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;

namespace CommandCore
{
    /// <summary>command_battle_v1 §2: the three kinds. A fight holds up to <see cref="CommandRules.SlotsPerKind"/> of each.</summary>
    public enum CommandKind
    {
        Attack,
        Skill,
        Guard,
    }

    /// <summary>What a technique's 光る条件 reads, from before the technique is used.</summary>
    public enum LitWhen
    {
        Never,

        /// <summary>The technique before this one moved the player.</summary>
        JustMoved,

        /// <summary>The target shows no attack.</summary>
        FoeNotAttacking,

        /// <summary>The target shows an attack, whether or not it reaches.</summary>
        FoeAttacking,

        /// <summary>The target shows a move.</summary>
        FoeMoving,

        /// <summary>The target holds Guard.</summary>
        FoeGuarded,

        /// <summary>The target has ひび.</summary>
        FoeCracked,

        /// <summary>Some enemy's shown attack reaches the player where they stand.</summary>
        UnderAttack,

        GapIs,
        GapAtLeast,
        GapAtMost,

        /// <summary>The player's Guard is at least the threshold.</summary>
        GuardAtLeast,

        /// <summary>The player holds 残像.</summary>
        EchoHeld,

        /// <summary>What Guard took for the next blow is at least the threshold.</summary>
        BankAtLeast,

        /// <summary>集中 is at least the threshold.</summary>
        FocusAtLeast,

        /// <summary>The target holds at least the threshold of しずく.</summary>
        DropsAtLeast,

        /// <summary>At least the threshold of enemies stand inside the technique's own reach.</summary>
        FoesInReach,

        /// <summary>At least the threshold of techniques were used before it this turn.</summary>
        UsedBefore,
    }

    /// <summary>What a blow does to an enemy it lands on, besides damage. Shared by techniques and chains.</summary>
    public sealed record BlowEffects(
        bool Pierces = false,
        bool CracksGuard = false,
        int Push = 0,
        int Dulls = 0,
        bool Slows = false,
        bool Stalls = false,
        int Cracks = 0)
    {
        public static readonly BlowEffects None = new BlowEffects();
    }

    /// <summary>What a technique gives on top while its 光る条件 holds. Power is for each cut, as the technique's own is.</summary>
    public sealed record LitBonus(int Power = 0, int Guard = 0, int Focus = 0, int Riposte = 0)
    {
        public static readonly LitBonus None = new LitBonus();
    }

    /// <summary>
    /// command_battle_v1 §2: one technique. It costs 1 stamina. Reach null is a technique aimed at nobody.
    /// Dash is taken before the blow, and only when there is a gap; Move after it (+ 前へ, − 後ろへ).
    /// ChainId is set on a technique learned from a chain: it is the chain's last blow alone.
    /// </summary>
    public sealed record CommandDef(string Id, string Name, CommandKind Kind)
    {
        public int Power { get; init; }

        /// <summary>command_battle_v1 §3.1: how many times Power lands.</summary>
        public int Hits { get; init; } = 1;
        public int ReachMin { get; init; }
        public int? ReachMax { get; init; }
        public bool HitsAll { get; init; }
        public int Dash { get; init; }
        public int Move { get; init; }

        /// <summary>Null for a technique with no Guard of its own: 段 then adds none.</summary>
        public int? Guard { get; init; }

        /// <summary>Guard on top for each technique used before it this turn, up to <see cref="CommandRules.GuardGrowthMax"/> of them.</summary>
        public int GuardPerUsed { get; init; }

        /// <summary>Added to the next technique with a blow.</summary>
        public int Focus { get; init; }

        public int Riposte { get; init; }

        /// <summary>A skill or guard's 次の攻撃を −n, on the target.</summary>
        public int Dulls { get; init; }
        public int NextRecovery { get; init; }

        /// <summary>A skill's draw: the target comes this many cells closer. A large enemy does not move, as with a push.</summary>
        public int Pull { get; init; }

        /// <summary>据え腰: half the Guard held is added to the next blow, up to this. The Guard stays.</summary>
        public int Heft { get; init; }

        /// <summary>流れ足: steps toward this gap from the nearest enemy, up to <see cref="CommandRules.SeekSteps"/> cells; null for none.</summary>
        public int? SeekGap { get; init; }

        /// <summary>影縫い: the target's reach is a cell shorter in its next phase, and it is slowed.</summary>
        public bool Sews { get; init; }

        /// <summary>水の構え's 流れ, gained at once.</summary>
        public int Tide { get; init; }

        /// <summary>変幻の構え's 残像, gained at once in any stance. It lasts through the next turn.</summary>
        public int Echo { get; init; }

        /// <summary>HP it takes, never the last one. Nothing while its 光る条件 holds.</summary>
        public int HpCost { get; init; }

        /// <summary>command_battle_v1 §2: an enemy that cannot be pushed drives the user back by as many cells, so the gap grows all the same.</summary>
        public bool Yields { get; init; }

        /// <summary>For a skill or a guard, only its push, 鈍足 and ひび are read, on the target.</summary>
        public BlowEffects Blow { get; init; } = BlowEffects.None;
        public LitWhen LitWhen { get; init; }
        public int LitThreshold { get; init; }
        public LitBonus Lit { get; init; } = LitBonus.None;
        public string? ChainId { get; init; }

        public bool InReach(int gap) => ReachMax == null || (gap >= ReachMin && gap <= ReachMax.Value);
    }

    /// <summary>
    /// command_battle_v1 §4: a 派生技. Parts are technique ids, or chain ids for a chain set off by chains.
    /// Its blow comes at no cost once the last part is done, and lands up to gap Far.
    /// Stays: the last technique's step back is not taken. GuardedBonus: more power for each cut on a target that held Guard before the last technique.
    /// </summary>
    public sealed record ChainDef(string Id, string Name, IReadOnlyList<string> Parts, int Power, int Far)
    {
        public bool HitsAll { get; init; }

        /// <summary>command_battle_v1 §3.1: how many times Power lands.</summary>
        public int Hits { get; init; } = 1;
        public int Guard { get; init; }
        public bool Stays { get; init; }
        public int GuardedBonus { get; init; }
        public BlowEffects Blow { get; init; } = BlowEffects.None;
    }

    public enum CommandStance
    {
        None,
        Water,
        IronWall,
        Shifting,
        Moon,
    }

    /// <summary>
    /// command_battle_v1 §7: a 流派. In its stance the derived techniques it holds gain <see cref="CommandRules.LineagePower"/>.
    /// Commands are the basic techniques only it may use; the others are in <see cref="LineageCatalog.Common"/>.
    /// First are those of its own it starts with, next to <see cref="LineageCatalog.Start"/>; the rest is found on the road.
    /// </summary>
    /// <param name="First">What a life with it begins with, next to LineageCatalog.Start.</param>
    /// <param name="Six">What it takes along by itself while a fight holds CommandRules.FirstSlots: two of each kind, with a chain's first technique among them.</param>
    public sealed record LineageDef(
        string Id, string Name, CommandStance Stance, IReadOnlyList<string> Chains, IReadOnlyList<string> Commands, IReadOnlyList<string> First, IReadOnlyList<string> Six);

    public static class CommandRules
    {
        /// <summary>command_battle_v1 §3.4: the line, for nine gaps (0〜8).</summary>
        public const int FieldCells = 10;

        /// <summary>How many cells the player starts further right than in a card battle.</summary>
        public const int StartShift = 2;

        /// <summary>From this gap on an enemy comes on faster (<see cref="FarReach"/>).</summary>
        public const int FarGap = 5;

        public const int MaxStamina = 6;

        /// <summary>Stamina on turn 1, its recovery included.</summary>
        public const int FirstTurnStamina = 4;

        /// <summary>command_battle_v1 §3: the map's stamina from which a battle opens with one more, and up to which it opens with one less.</summary>
        public const int FreshFrom = 8, TiredTo = 3;

        /// <summary>How far a run's rests, meals and chests move the battle's maximum, and where growth ends (dungeon_exploration_v4 §3.6).</summary>
        public const int RunSwing = 2, GrownMaxStamina = 10;

        /// <summary><paramref name="grown"/> is the part of the map's maximum that stays from run to run; only it is counted whole.</summary>
        public static int MaxStaminaFor(int mapMax, int grown = 0) =>
            Math.Min(GrownMaxStamina, MaxStamina + grown + Math.Clamp(mapMax - Constants.BaseMaxStamina - grown, -RunSwing, RunSwing));

        /// <summary>Turn 1's stamina for what the map left. Null, a battle with no map before it, is the usual.</summary>
        public static int FirstTurnFor(int? mapStamina) =>
            mapStamina >= FreshFrom ? FirstTurnStamina + 1 : mapStamina <= TiredTo ? FirstTurnStamina - 1 : FirstTurnStamina;

        public const int CommandCost = 1;
        public const int SlotsPerKind = 4;

        /// <summary>command_battle_v1 §7: the techniques a fight holds at first, and once 灯の石板 has opened every place.</summary>
        public const int FirstSlots = 6, AllSlots = 12;
        public const int GuardGrowthMax = 3;
        public const int RankMax = 3;
        public const int RankAdd = 1;

        /// <summary>影縫い: the cells the reach of the target loses on its next turn.</summary>
        public const int SewCut = 1;

        /// <summary>command_battle_v1 §6.2: the uses that bring a technique to 段 1, 2 and 3.</summary>
        public static readonly IReadOnlyList<int> UsesToGrow = new[] { 10, 30, 70 };

        public static int RankAt(int uses) => UsesToGrow.Count(n => uses >= n);

        /// <summary>command_battle_v1 §6: a chain set off this many times can be learned at a rest or the base.</summary>
        public const int UsesToLearn = 3;

        public const int WaterGap = 2;
        public const int WaterRecovery = 1;
        public const int IronWallGuard = 4;

        /// <summary>鉄壁の構え: this percent of what the player's Guard took from each attack is added to the next blow, up to BankMax.</summary>
        public const int BankPercent = 50;
        public const int BankMax = 25;

        /// <summary>鉄壁の構え: one push moves the player no further.</summary>
        public const int IronWallPush = 1;

        /// <summary>鉄壁の構え: 刃こぼれ, off every attack of an enemy for each attack Guard took whole, up to ChipsMax of them.</summary>
        public const int ChipPower = 3;
        public const int ChipsMax = 3;

        /// <summary>変幻の構え: 残像, one for each enemy attack the gap made miss; each adds EchoPower to every cut of the next turn.</summary>
        public const int EchoPower = 3;
        public const int EchoMax = 3;

        /// <summary>水の構え: a turn begun at WaterGap or more adds one 流れ, any other takes one.</summary>
        public const int TideMax = 3;
        public const int TideGuard = 5;
        public const int TidePower = 1;

        /// <summary>水の構え: しずく, one for each cut that lands; BurstAt of them burst for BurstPower past Guard.</summary>
        public const int BurstAt = 7;
        public const int BurstPower = 15;

        /// <summary>烈火の構え: 集中 adds up instead of being replaced, up to this.</summary>
        public const int PileMax = 24;

        /// <summary>烈火の構え: 集中 gained at the end of a turn that leaves stamina.</summary>
        public const int StokeFocus = 5;

        /// <summary>ひび: each adds this to every cut on the enemy that has it, for the rest of the battle.</summary>
        public const int CrackPower = 1;
        public const int CracksMax = 5;
        public const int SeekSteps = 3;
        public const int LineagePower = 3;

        /// <summary>command_battle_v1 §7: from this layer on a fight may use two 流派. The stance is the first one's.</summary>
        public const int TwoLineagesFrom = 5;

        public static int LineagesAt(int layer) => layer >= TwoLineagesFrom ? 2 : 1;

        /// <summary>Whether a fight of this many places takes these techniques together.</summary>
        public static bool Fits(IEnumerable<string> commandIds, int slots)
        {
            List<string> ids = commandIds.Distinct(StringComparer.Ordinal).ToList();
            return ids.Count <= slots && OverfullKinds(ids).Count == 0;
        }

        /// <summary>The kinds that hold more techniques than a fight takes; empty when the choice is allowed.</summary>
        public static IReadOnlyList<CommandKind> OverfullKinds(IEnumerable<string> commandIds)
        {
            if (commandIds == null) throw new ArgumentNullException(nameof(commandIds));
            return commandIds.Distinct(StringComparer.Ordinal).Select(CommandCatalog.Get).GroupBy(c => c.Kind)
                .Where(g => g.Count() > SlotsPerKind).Select(g => g.Key).OrderBy(k => (int)k).ToList();
        }
    }
}
