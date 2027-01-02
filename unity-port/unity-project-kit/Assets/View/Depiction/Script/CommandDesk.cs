// What the command battle's buttons, the traced line and the prediction show. Engine-free: the source writes every word and
// number (Depiction.Bridge.CommandBattleSource), the View only places them. A battle of cards has no desk.
using System.Collections.Generic;

namespace Depiction
{
    public enum CommandRole
    {
        Guard,
        Skill,
        Attack,
    }

    /// <summary>The one picture on a button, which says what its number counts.</summary>
    public enum CommandIcon
    {
        Attack,
        Guard,
        Focus,
        Forward,
        Back,
        Breath,
        Intimidate,
        Stamina,

        /// <summary>影縫い.</summary>
        Sew,

        /// <summary>流れ.</summary>
        Tide,
    }

    /// <summary>One labelled number of the explanation: 「Guard 8」.</summary>
    public sealed class CommandFact
    {
        public CommandIcon Icon;
        /// <summary>False for a fact that prints no picture (the reach).</summary>
        public bool HasIcon = true;
        public string Word = "";
        public string Number = "";
    }

    /// <summary>One technique's button, as the battle stands (or as it will stand once a traced line is done).</summary>
    public sealed class CommandTile
    {
        public string Id = "";
        public string Name = "";
        /// <summary>段, 0〜3: the button is dressed up with it (command_battle_v1 §6.2).</summary>
        public int Rank;
        public CommandRole Role;
        /// <summary>Its place on the board (<see cref="CommandSeats"/>).</summary>
        public int Seat;
        /// <summary>The 流派 whose plate it is carved on; empty for a technique any 流派 may take.</summary>
        public string Lineage = "";
        /// <summary>How high it is, as its button's corners tell it: 4 a 基本技, 8 a learned 派生技, 12 a learned 奥義.</summary>
        public int Corners = 4;
        public CommandIcon Icon;
        public string Number = "";
        /// <summary>Its 光る条件 holds now.</summary>
        public bool Lit;
        /// <summary>The found chain it would set off now; empty for none. A chain not found yet is never named.</summary>
        public string ChainName = "";
        public PlayVerdict Verdict = PlayVerdict.Accepted;
        /// <summary>Why it cannot be used now, short enough for the button's own line; empty when it can.</summary>
        public string Refusal = "";
        public List<CommandFact> Facts = new List<CommandFact>();
        public string Text = "";
        /// <summary>What it gives while <see cref="Lit"/>; empty for a technique without a condition.</summary>
        public string LitText = "";
        /// <summary>What the named statuses in <see cref="Text"/> mean, one line each.</summary>
        public IReadOnlyList<string> Notes = new string[0];
        /// <summary>The enemy it would go to now, or −1 when none stands.</summary>
        public int Target = -1;

        public bool Usable => Verdict == PlayVerdict.Accepted;
    }

    /// <summary>A chain the player has found, in the order it is traced with what this fight carries.</summary>
    public sealed class FoundChain
    {
        public string Id = "";
        public string Name = "";
        /// <summary>1 派生技, 2 奥義, 3 秘技, 4 神技.</summary>
        public int Tier = 1;
        public string TierWord = "";
        public string Text = "";
        public List<string> Commands = new List<string>();
        public List<string> CommandNames = new List<string>();
        /// <summary>Why it cannot be used now; empty when it can.</summary>
        public string Refusal = "";
    }

    /// <summary>A found chain inside a traced line: the techniques From〜To of the line (from 0) set it off.</summary>
    public sealed class ChainMark
    {
        public int From;
        public int To;
        public string Id = "";
        public string Name = "";
        public int Tier = 1;
        /// <summary>The row under the line's names it is written on, so that marks that overlap stand apart.</summary>
        public int Row;
    }

    /// <summary>
    /// The battle once a traced line is done, as far as the player knows it: a chain not found yet is left out, so the
    /// numbers say nothing about it.
    /// </summary>
    public sealed class TracePlan
    {
        public int StaminaAfter;
        public int PlayerCellAfter;
        public int PlayerHpAfter;
        public int PlayerGuardAfter;
        /// <summary>By the enemy's index in <see cref="DepictionFrame.Enemies"/>.</summary>
        public List<int> EnemyHpAfter = new List<int>();
        /// <summary>The HP the whole line takes off the enemies.</summary>
        public int Damage;
        public List<ChainMark> Marks = new List<ChainMark>();
        /// <summary>The buttons once the line is done, for the next technique of the line.</summary>
        public List<CommandTile> Tiles = new List<CommandTile>();
    }

    /// <summary>The command battle's side of a source. Every call only reads.</summary>
    public interface ICommandDesk
    {
        /// <summary>How many of the board's twelve places this fight has (CommandSeats.IsOpen); the rest are drawn with a lock.</summary>
        int Slots { get; }

        /// <summary>The fight's techniques: guards, skills, attacks, each kind from the one that steps back to the one that steps forward.</summary>
        IReadOnlyList<CommandTile> Tiles(int preferred);

        /// <summary>The found chains this fight can set off, the highest tier first.</summary>
        IReadOnlyList<FoundChain> Found(int preferred);

        TracePlan Plan(IReadOnlyList<string> line, int preferred);

        /// <summary>The enemy a technique goes to: <paramref name="preferred"/> when it is in reach, else the first one that is, else the nearest.</summary>
        int AimAt(string commandId, int preferred);

        string LineageName { get; }
        string StanceName { get; }
        string StanceText { get; }
    }
}
