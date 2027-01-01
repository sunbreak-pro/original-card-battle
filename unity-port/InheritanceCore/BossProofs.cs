#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace InheritanceCore
{
    /// <summary>What a 証 is exchanged for (dungeon_exploration_v4.md §7.10). The names are saved.</summary>
    public enum ProofUse
    {
        MaxHp,
        MaxStamina,
    }

    /// <summary>One 証 the explorer holds: the boss it came from and, once exchanged, what for.</summary>
    public sealed class BossProof
    {
        public BossProof(string bossId, ProofUse? use = null)
        {
            if (string.IsNullOrEmpty(bossId)) throw new InheritanceRuleException("a proof needs its boss");
            BossId = bossId;
            Use = use;
        }

        public string BossId { get; }

        public ProofUse? Use { get; }

        internal JsonObject ToJson()
        {
            var o = new JsonObject { ["Boss"] = BossId };
            if (Use.HasValue) o["Use"] = JsonName.Of(Use);
            return o;
        }
    }

    /// <summary>
    /// The 証 of the bosses (2026-12-30 Koudai-san, dungeon_exploration_v4.md §7.10): the first defeat of a boss leaves
    /// one, once per explorer, and it stays through a fall. Between descents it is exchanged, for good, for a higher max HP
    /// or max stamina.
    /// </summary>
    public static class BossProofs
    {
        // The amounts are Claude's proposal; the two were measured to weigh about the same in layer 1.
        public const int MaxHpGain = 5;
        public const int MaxStaminaGain = 1;

        // Only the stag leaves one so far; another boss joins by its enemy id.
        private static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["vine_crown_stag"] = "大鹿の証",
        };

        public static bool Leaves(string enemyId) => enemyId != null && Names.ContainsKey(enemyId);

        // What the explorer brings home where 灰の夢 is played: the same record, under the name Koudai-san gave it (2027-01-01).
        private static readonly IReadOnlyDictionary<string, string> Embers = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["vine_crown_stag"] = "大鹿の火種",
        };

        public static string EmberNameOf(string bossId) => Embers.TryGetValue(bossId, out string? name) ? name : bossId;

        /// <summary>The 証's name, or the boss's id when this build does not know the boss.</summary>
        public static string NameOf(string bossId) => Names.TryGetValue(bossId, out string? name) ? name : bossId;

        public static int MaxHpOf(IEnumerable<BossProof>? proofs) => MaxHpGain * Count(proofs, ProofUse.MaxHp);

        public static int MaxStaminaOf(IEnumerable<BossProof>? proofs) => MaxStaminaGain * Count(proofs, ProofUse.MaxStamina);

        private static int Count(IEnumerable<BossProof>? proofs, ProofUse use) => proofs?.Count(p => p.Use == use) ?? 0;
    }

    public static partial class Inheritance
    {
        /// <summary>
        /// Exchanges the 証 of <paramref name="bossId"/> for <paramref name="use"/>. It works on the lineage alone, so any
        /// place of the base can offer it. Throws while a life is in progress (its start is fixed), without that 証, and on
        /// one already exchanged.
        /// </summary>
        public static Lineage ExchangeProof(Lineage lineage, string bossId, ProofUse use)
        {
            if (lineage == null) throw new ArgumentNullException(nameof(lineage));
            if (lineage.Current != null) throw new InheritanceRuleException("a proof is exchanged between descents");
            Carryover? carried = lineage.Carryover;
            BossProof? proof = carried?.Proofs.FirstOrDefault(p => p.BossId == bossId);
            if (carried == null || proof == null) throw new InheritanceRuleException($"no proof of {bossId}");
            if (proof.Use.HasValue) throw new InheritanceRuleException($"the proof of {bossId} is exchanged already");
            return lineage.WithCarryover(new Carryover(carried.Cards, carried.Owned, carried.Journal,
                carried.Proofs.Select(p => p.BossId == bossId ? new BossProof(bossId, use) : p), carried.Commands));
        }
    }
}
