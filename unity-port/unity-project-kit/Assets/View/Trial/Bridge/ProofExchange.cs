// The exchange of a boss's 証 for max HP or max stamina (2026-12-30 Koudai-san, dungeon_exploration_v4.md §7.10): what one
// panel says and where its parts sit inside its own box. It knows no scene: the base's 「降り口の前」 lends it a corner
// (DepartGate.Proof) until the base has a facility for it, which then hands it another box. Trial.Meta's
// ProofExchangePanel draws it; the rule is Inheritance.ExchangeProof.
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using InheritanceCore;

namespace Trial.Bridge
{
    /// <summary>One thing a 証 can be exchanged for.</summary>
    public sealed class ProofOption
    {
        public ProofUse Use;

        /// <summary>「最大HP +5」.</summary>
        public string Label = "";

        /// <summary>「50 → 55」.</summary>
        public string Change = "";

        /// <summary>The line once it is chosen: what the second press does.</summary>
        public string Ask = "";
    }

    public sealed class ProofExchange
    {
        // ---- the parts, from the panel's top left (420 wide) -----------------------------------------------------

        public const float H = 176f;
        public const float PadX = 16f, PadY = 12f, Icon = 20f, IconGap = 8f;
        public const float TitleH = 30f, NoteH = 26f, Gap = 10f;

        public static TableBox Title(float w) => new TableBox(PadX + Icon + IconGap, PadY, w - 2f * PadX - Icon - IconGap, TitleH);

        public static TableBox Note(float w) => new TableBox(PadX, PadY + TitleH, w - 2f * PadX, NoteH);

        /// <summary>Choice <paramref name="index"/> of <paramref name="count"/>, side by side.</summary>
        public static TableBox Choice(float w, int index, int count)
        {
            float cw = (w - 2f * PadX - (count - 1) * Gap) / count, y = PadY + TitleH + NoteH + Gap;
            return new TableBox(PadX + index * (cw + Gap), y, cw, H - PadY - y);
        }

        /// <summary>Inside a choice: its label over its change.</summary>
        public const float ChoicePadX = 10f, LabelLine = 28f, ChangeLine = 26f;

        // ---- the words -------------------------------------------------------------------------------------------

        public const string PickNote = "どちらか 1 つと替えられる";

        /// <summary>The 証 waiting to be exchanged (the oldest first), or null: they all are.</summary>
        public string BossId;

        public string Heading = "";

        public string NoteText = "";

        /// <summary>Empty once nothing waits.</summary>
        public IReadOnlyList<ProofOption> Options = new ProofOption[0];

        /// <summary>The panel for <paramref name="lineage"/>, or null: the explorer has won no 証 yet.</summary>
        public static ProofExchange Of(Lineage lineage)
        {
            IReadOnlyList<BossProof> proofs = lineage?.Carryover?.Proofs;
            if (proofs == null || proofs.Count == 0) return null;
            BossProof open = proofs.FirstOrDefault(p => p.Use == null);
            if (open == null)
            {
                BossProof last = proofs[proofs.Count - 1];
                return new ProofExchange { Heading = BossProofs.NameOf(last.BossId), NoteText = LabelOf(last.Use.Value) + " に替えた" };
            }
            int hp = DepartGate.MaxHpOf(lineage), stamina = DepartGate.MaxStaminaOf(lineage);
            return new ProofExchange
            {
                BossId = open.BossId,
                Heading = BossProofs.NameOf(open.BossId),
                NoteText = PickNote,
                Options = new[]
                {
                    OptionOf(ProofUse.MaxHp, hp, hp + BossProofs.MaxHpGain),
                    OptionOf(ProofUse.MaxStamina, stamina, stamina + BossProofs.MaxStaminaGain),
                },
            };
        }

        private static ProofOption OptionOf(ProofUse use, int from, int to) => new ProofOption
        {
            Use = use,
            Label = LabelOf(use),
            Change = N(from) + " → " + N(to),
            Ask = "もう一度押すと決まる。取り消せない",
        };

        private static string LabelOf(ProofUse use) => use == ProofUse.MaxHp
            ? "最大HP +" + N(BossProofs.MaxHpGain)
            : "最大スタミナ +" + N(BossProofs.MaxStaminaGain);

        private static string N(int n) => n.ToString(CultureInfo.InvariantCulture);

        public static class Css
        {
            public const string Title = "font: 700 22px/30px var(--font-display); white-space: nowrap;";
            public const string Note = "font: 400 18px/26px var(--font-body); white-space: nowrap;";
            public const string Choice = "background: var(--panel-solid); border: 1px solid var(--steel); border-radius: var(--radius-panel); transition: border-color .14s, background .14s;";
            public const string ChoiceHover = "border-color: var(--ink);";
            public const string ChoiceChosen = "border: 2px solid var(--amber); background: color-mix(in srgb, var(--amber) 16%, transparent);";
            public const string ChoiceLabel = "font: 700 18px/28px var(--font-body); white-space: nowrap;";
            public const string ChoiceChange = "font: 700 18px/26px var(--font-mono); white-space: nowrap;";
        }
    }
}
