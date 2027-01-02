// A visit to 灰の夢 as its screen sees it (CAMP_FACILITIES_DESIGN.md §7). The same scene stands between two runs, after a fall,
// and in the middle of one, by night or after a boss: the first acts on the lineage, the second on the running expedition,
// whose calls are logged. Nothing is ruled here; every refusal is DreamRules', DreamAtBase's or Expedition's.
using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCore;
using Exploration.Bridge;
using InheritanceCore;

namespace Trial.Bridge
{
    public enum DreamArrival
    {
        Fall,
        Night,
        Boss,
    }

    public abstract class DreamStay
    {
        public abstract DreamArrival Arrival { get; }
        public abstract CommandRecord Record { get; }
        public DreamRecord Dream => Record.Dream;

        public abstract int Hp { get; }
        public abstract int MaxHp { get; }
        public abstract int Stamina { get; }
        public abstract int MaxStamina { get; }

        /// <summary>The layer practice is fought on.</summary>
        public abstract int Layer { get; }

        public abstract bool Rested { get; }
        public abstract bool Pulled { get; }
        public bool MayWake => Arrival == DreamArrival.Fall || Rested || Pulled;

        /// <summary>The 派生技 whose swords glow.</summary>
        public IReadOnlyList<string> Ready => CommandGrowth.Ready(Record);

        /// <summary>How many of them may still be pulled on this visit.</summary>
        public abstract int SwordsLeft { get; }

        public abstract void Pull(string chainId);
        public abstract void Rest();
        public abstract void Pour();
        public abstract void Kindle(StoneColumn column);
        public abstract IReadOnlyList<string> EmbersWaiting { get; }
        public abstract void Place(string bossId, DreamFacility facility);

        /// <summary>The found techniques one of which may be kept through the fall, or none where there is nothing to choose.</summary>
        public virtual IReadOnlyList<string> Keepable => Array.Empty<string>();

        public virtual bool MustChooseKept => false;

        public virtual void Keep(IReadOnlyList<string> commandIds) => throw new InvalidOperationException("nothing is kept outside a fall");

        /// <summary>Supplies 薬棚の小屋 still gives here; after a fall they are chosen on the table.</summary>
        public virtual int SuppliesLeft => 0;

        public virtual void Stock(string itemId) => throw new InvalidOperationException("the supplies are chosen on the table");

        protected abstract IReadOnlyDictionary<string, IReadOnlyList<string>> Moves { get; }

        /// <summary>The enemies of which 手記の広間 can read a move, and how many moves it still reads on this visit.</summary>
        public IReadOnlyList<string> Readable => DreamRules.Readable(Moves);

        public abstract int ReadsLeft { get; }
        public abstract void Read(string enemyId);

        /// <summary>Whom the shades in the mist are: the bosses beaten, then the enemy fought last.</summary>
        public IReadOnlyList<string> Shades => Dream.Embers.Select(e => e.BossId).Concat(EmbersWaiting)
            .Concat(Dream.Foe == null ? Array.Empty<string>() : new[] { Dream.Foe }).Distinct(StringComparer.Ordinal).ToList();
    }

    /// <summary>The visit between two runs: after a fall, and before the first one.</summary>
    public sealed class FallStay : DreamStay
    {
        private readonly Func<Lineage> _read;
        private readonly Action<Lineage> _write;

        public FallStay(Func<Lineage> read, Action<Lineage> write)
        {
            _read = read ?? throw new ArgumentNullException(nameof(read));
            _write = write ?? throw new ArgumentNullException(nameof(write));
        }

        /// <summary>The lineage; one that has never fought with techniques has an empty record, which is kept with the first change made here.</summary>
        private Lineage Lineage
        {
            get
            {
                Lineage lineage = _read();
                return lineage.Carryover.Commands != null ? lineage : lineage.WithCarryover(lineage.Carryover.WithCommands(CommandRecord.Empty));
            }
        }

        /// <summary>Whether the explorer of <paramref name="lineage"/> stands in the dream: no run is under way (Koudai-san, 2027-01-02: 「はじめる」 opens the dream too).</summary>
        public static bool Holds(Lineage lineage) =>
            lineage != null && lineage.CarriesOver && lineage.Current == null;

        public override DreamArrival Arrival => DreamArrival.Fall;
        public override CommandRecord Record => Lineage.Carryover.Commands;
        public override int Hp => MaxHp;
        public override int MaxHp => DepartGate.MaxHpOf(Lineage, true);
        public override int Stamina => MaxStamina;
        public override int MaxStamina => DepartGate.MaxStaminaOf(Lineage, true);
        public override int Layer => 1;
        public override bool Rested => false;
        public override bool Pulled => false;
        public override int SwordsLeft => Ready.Count;
        public override void Pull(string chainId) => _write(CommandGrowth.LearnAtBase(Lineage, chainId));
        public override void Rest() => throw new InvalidOperationException("the body is whole after a fall");
        public override void Pour() => _write(DreamAtBase.Pour(Lineage));
        public override void Kindle(StoneColumn column) => _write(DreamAtBase.LightMark(Lineage, column));
        public override IReadOnlyList<string> EmbersWaiting => DreamAtBase.EmbersWaiting(Lineage);
        public override void Place(string bossId, DreamFacility facility) => _write(DreamAtBase.PlaceEmber(Lineage, bossId, facility));
        public override IReadOnlyList<string> Keepable => Dream.Powers.Keeps > 0 && Record.Lost.Count > Dream.Powers.Keeps ? Record.Lost : Array.Empty<string>();
        public override bool MustChooseKept => DreamAtBase.MustChooseKept(Record);
        public override void Keep(IReadOnlyList<string> commandIds) => _write(DreamAtBase.Keep(Lineage, commandIds));
        protected override IReadOnlyDictionary<string, IReadOnlyList<string>> Moves => Lineage.Carryover.Journal.Moves;
        public override int ReadsLeft => Math.Max(0, Dream.ReadsPerVisit - Dream.Reads);
        public override void Read(string enemyId) => _write(DreamAtBase.Read(Lineage, enemyId));
    }

    /// <summary>The visit of a night's rest or of the rest after a boss.</summary>
    public sealed class RestStay : DreamStay
    {
        private readonly RecordedExpedition _run;

        public RestStay(RecordedExpedition run) => _run = run ?? throw new ArgumentNullException(nameof(run));

        private ExplorationState State => _run.Raw.Session.State;

        public override DreamArrival Arrival => State.Dream?.Cause == DreamCause.Boss ? DreamArrival.Boss : DreamArrival.Night;
        public override CommandRecord Record => _run.Raw.TechniqueRecord;
        public override int Hp => State.Hp;
        public override int MaxHp => State.MaxHp;
        public override int Stamina => State.Stamina;
        public override int MaxStamina => State.MaxStamina;
        public override int Layer => State.Profile.Layer;
        public override bool Rested => State.Dream is { Rested: true };
        public override bool Pulled => State.Dream is { Pulled: > 0 };
        public override int SwordsLeft => Math.Max(0, _run.SwordsLeft);
        public override void Pull(string chainId) => Did(_run.PullSword(chainId));
        public override void Rest() => Did(_run.RestAtFire());
        public override void Pour() => Did(_run.PourLight());
        public override void Kindle(StoneColumn column) => Did(_run.LightMark(column));
        public override IReadOnlyList<string> EmbersWaiting => _run.EmbersWaiting;
        public override void Place(string bossId, DreamFacility facility) => Did(_run.PlaceEmber(bossId, facility));
        public override int SuppliesLeft => Math.Max(0, _run.SuppliesLeft);
        public override void Stock(string itemId) => Did(_run.StockSupply(itemId));
        protected override IReadOnlyDictionary<string, IReadOnlyList<string>> Moves => _run.Raw.Moves;
        public override int ReadsLeft => _run.CanReadMove ? Dream.ReadsPerVisit - Dream.Reads : 0;
        public override void Read(string enemyId) => Did(_run.ReadMove(enemyId));

        private static void Did(bool done)
        {
            if (!done) throw new InvalidOperationException("the dream does not allow this now");
        }
    }
}
