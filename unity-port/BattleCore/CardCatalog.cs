using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleCore
{
    /// <summary>
    /// Card data, written as records from card_document/swordsman_cards_v4.md v4.19 (2026-12-29). The numbers
    /// are the canon's and are not derived here: the 素直 +2 and the band table of §1.4 (the attack power by
    /// column and reach width) are already inside them. The table's 系統 / 柱 / 役割 columns are the design's
    /// yardstick and are not copied (#898).
    ///
    /// The core carries the swordsman cards (#188) the canon keeps: the initial thirty (§2) live in
    /// CardCatalog.Initial.cs and the learned thirty-seven (§3) in CardCatalog.Learned.cs, the canon's
    /// sixty-seven with the two stances #826 added (#84 背水の陣, #85 覚醒) and v4.18's five (#86〜#90). The canon numbers are
    /// kept, so the list skips the twenty v4.10, v4.11 and v4.19 dropped and the dragon king's #81〜#83. This
    /// file keeps the shorthands those two are written with, the canon-order list and the lookup.
    /// </summary>
    public static partial class CardCatalog
    {
        /// <summary>
        /// Every card the core knows, in canon order (#2 first, #90 last).
        ///
        /// Assigned in the static constructor, not by a field initializer: the order the field
        /// initializers of partial files run in is undefined, but all of them have run before the
        /// constructor body does.
        /// </summary>
        public static readonly IReadOnlyList<CardDef> All;

        static CardCatalog()
        {
            All = new[]
            {
                // §2: the initial thirty (v4.10 dropped #1, #17, #18, #29, #35; v4.11 #7, #15, #20; v4.19 #10, #37).
                KesaCut, Overhead, WristCut, SideSweep,
                FlatStrike, Pierce, ThrowBlade,
                Brace, IronBlock, LowGuard, RiposteGuard,
                WaterStance, FirstAid,
                Focus, Observe, WarCry, SecondWind, Footwork,
                BackLeap, SlideStep, BreakOff, Feint,
                BoarRush, Rend, BodyCheck, StoneThrow,
                GuardThrust, StepOutGuard, IronWall, TwistAway,

                // §3: the learned (v4.10 dropped #46, #53, #65, #80; v4.11 #51, #54, #56, #59, #62, #70;
                // #826 added #84, #85).
                MiasmaBlade, PriestPrayer, PurgeFlash, LineLash, AbyssStance,
                RootStride, ThornShot, RootBind, Bulwark,
                PackHowl, RiposteStance,
                SpearWall, ShieldPush, LeapBack,
                RisingCut, DashIn, GuardWalk,
                CalmGuard, Deflect, CrescentCut, PommelStrike,
                KeenEye, Resolve, GaleThrust, AnchorStance, VitalThrust,
                EvadeCut, BloodDance, WolfStance, ShadowLunge,
                Backwater, Awakening,

                // v4.18: three that hit every enemy in reach and two that shove one.
                MowDown, BloodGale, WashBack, ThrustAway, KickAway,
            };
            Initial = All.Take(InitialCount).ToList();
            Starter = new[]
            {
                WristCut, KesaCut, SideSweep,
                Observe, Brace, IronBlock,
                Footwork, LeapBack, DashIn,
                WaterStance, IronWall,
            };
            StarterStances = new[] { WaterStance, IronWall };
            StarterTableTraits = new Dictionary<string, Trait>(StringComparer.Ordinal)
            {
                [WristCut.Id] = AtMost(0, TraitEffect.StaminaGain, 1),
                [KesaCut.Id] = AtMost(0, TraitEffect.PowerBonus, 5),
                [Observe.Id] = When(TraitCondition.Thin, TraitEffect.Draw, 1),
                [Brace.Id] = Reserve(6, TraitEffect.NextTurnRecovery, 1),
                [Footwork.Id] = When(TraitCondition.FirstPlay, TraitEffect.StaminaGain, 1),
                [LeapBack.Id] = Combo(BattleAttribute.Attack, TraitEffect.StaminaGain, 1),
                [DashIn.Id] = AtLeast(2, TraitEffect.Draw, 1),
                [WaterStance.Id] = When(TraitCondition.Moved, TraitEffect.CostDown, 1),
                [IronWall.Id] = SelfHas(StatusKind.Parry, TraitEffect.GuardBonus, 3),
            };

            var numbers = new List<int>();
            for (int n = 1; n <= LastNumber; n++)
            {
                if (Array.IndexOf(DroppedNumbers, n) < 0) numbers.Add(n);
            }
            if (numbers.Count != All.Count) throw new InvalidOperationException("The canon numbers do not match the catalog.");
            Numbers = numbers;
        }

        /// <summary>The highest canon number the catalog holds (#90 蹴り退け).</summary>
        private const int LastNumber = 90;

        /// <summary>
        /// The canon numbers up to <see cref="LastNumber"/> the catalog does not hold: the nine v4.10
        /// dropped (#824), the nine v4.11 dropped (#830), the two v4.19 dropped, and the dragon king's three (#81〜#83, §3.1, outside the
        /// sixty-seven), which the core does not carry yet. The rest keep their number, so the list has gaps.
        /// </summary>
        private static readonly int[] DroppedNumbers =
            { 1, 7, 10, 15, 17, 18, 20, 29, 35, 37, 46, 51, 53, 54, 56, 59, 62, 65, 70, 80, 81, 82, 83 };

        /// <summary>The canon number of each card of <see cref="All"/>, at the same index.</summary>
        private static readonly IReadOnlyList<int> Numbers;

        /// <summary>
        /// The card with this canon number (swordsman_cards_v4 §2 / §3), or null for a number the catalog
        /// does not hold: one v4.10, v4.11 or v4.19 dropped, the dragon king's #81〜#83, or one past #90. Since v4.10 a
        /// number is not an index into <see cref="All"/> (#825).
        /// </summary>
        public static CardDef? ByNumber(int number)
        {
            for (int i = 0; i < Numbers.Count; i++)
            {
                if (Numbers[i] == number) return All[i];
            }
            return null;
        }

        /// <summary>The canon number of a catalog card.</summary>
        public static int NumberOf(CardDef def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            for (int i = 0; i < All.Count; i++)
            {
                if (ReferenceEquals(All[i], def)) return Numbers[i];
            }
            throw new KeyNotFoundException($"\"{def.Id}\" is not a catalog card.");
        }

        /// <summary>
        /// §2: the initial thirty (#2-#40), the kinds every character owns from the start, in
        /// canon order. Counted by <see cref="InitialCount"/> alone (#648).
        /// </summary>
        public static readonly IReadOnlyList<CardDef> Initial;

        /// <summary>§2's count of the initial kinds (v4.19).</summary>
        public const int InitialCount = 30;

        /// <summary>
        /// §2.1 (v4.15, #1035): the eleven kinds the first expedition owns, in the order of §2.1's table — three
        /// attacks, three guards and three skills (costs 1, 2, 3 each), then the two stances a deck takes one of
        /// (<see cref="StarterStances"/>). #60 跳び退り and #63 駆け込み come from §3. None of the eleven carries a
        /// trait (§2.1, 2026-11-23).
        /// </summary>
        public static readonly IReadOnlyList<CardDef> Starter;

        /// <summary>§2.1: the starter's two stances (#16 水の構え, #39 鉄壁の構え). A deck holds one of them (<see cref="DeckRules"/>).</summary>
        public static readonly IReadOnlyList<CardDef> StarterStances;

        /// <summary>
        /// §2.1 (#1038): the trait the §2 / §3 tables still list for each starter card that had one, by card id. The
        /// core plays none of them. They stay for the 型替え steps that loosen them (<see cref="MasteryProfiles"/>)
        /// until #1022 redraws those, and so a test can still play one on a copy of its card.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, Trait> StarterTableTraits;

        /// <summary>
        /// swordsman_cards_v4 §1 素直な札: a card with no trait whose table values carry the +2. The starter cards that
        /// lost their trait in #1038 carry no +2 (§2.1), so having no trait is not enough. The card face, the deck
        /// detail and the sim's plain deck all ask here, so none of them calls those nine 素直.
        /// </summary>
        public static bool IsPlain(CardDef def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            return def.AllTraits.Count == 0 && !StarterTableTraits.ContainsKey(def.Id);
        }

        public static CardDef ById(string id)
        {
            if (id == null) throw new ArgumentNullException(nameof(id));
            foreach (var def in All)
            {
                if (string.Equals(def.Id, id, StringComparison.Ordinal)) return def;
            }
            throw new KeyNotFoundException($"Unknown card id \"{id}\".");
        }

        // ---- v4.4 (#258): attributes are four, movement is an effect ----
        // The five cards of movement only (後ろ跳び 摺り足 間合い切り 跳び退り 駆け込み) declare
        // no face: BattleAttribute.None. AttributeRule.Fold counts them as 防御 when they carry a Guard
        // (後ろ跳び 摺り足, and 間合い切り since v4.5) and as スキル otherwise. Declaring nothing keeps
        // 集中's column step where it was. The other cards that used to declare the move flag now
        // just carry Face.Move / Face.Push.
        //
        // The thirteen stance cards are stance only (v4.4 #257, written here by #333): they declare
        // BattleAttribute.Stance, carry nothing but the stance face and aim at nobody.

        // ---- Trait shorthands: the conditions of §1.2, one per helper ----
        // grant is only for the Status effect (「<語>を n 付与」 / 「<語> +n スタック」).

        /// <summary>間合い n 以下 (「間合い 0」 is 0 以下).</summary>
        private static Trait AtMost(int gap, TraitEffect effect, int amount = 0, StatusGrant? grant = null) =>
            new Trait(TraitCondition.GapAtMost, effect, amount, Threshold: gap, Grant: grant);

        /// <summary>間合い n 以上.</summary>
        private static Trait AtLeast(int gap, TraitEffect effect, int amount = 0, StatusGrant? grant = null) =>
            new Trait(TraitCondition.GapAtLeast, effect, amount, Threshold: gap, Grant: grant);

        /// <summary>温存(残 ≥ n).</summary>
        private static Trait Reserve(int threshold, TraitEffect effect, int amount = 0, StatusGrant? grant = null) =>
            new Trait(TraitCondition.Reserve, effect, amount, Threshold: threshold, Grant: grant);

        /// <summary>The conditions that carry no parameter: 死力 / 初手 / 締め / 崩し後 / 連打 / 手薄.</summary>
        private static Trait When(TraitCondition condition, TraitEffect effect, int amount = 0, StatusGrant? grant = null) =>
            new Trait(condition, effect, amount, Grant: grant);

        /// <summary>連動(X): X is one of the four attributes (v4.4). 連動(ムーブ) is 移動後: <c>When(TraitCondition.Moved, ...)</c>.</summary>
        private static Trait Combo(BattleAttribute attribute, TraitEffect effect, int amount = 0, StatusGrant? grant = null) =>
            new Trait(TraitCondition.Combo, effect, amount, Attribute: attribute, Grant: grant);

        /// <summary>予兆(攻撃 / 移動 / 防御).</summary>
        private static Trait OmenIs(OmenKind omen, TraitEffect effect, int amount = 0, StatusGrant? grant = null) =>
            new Trait(TraitCondition.OmenIs, effect, amount, Omen: omen, Grant: grant);

        /// <summary>相手の状態(語).</summary>
        private static Trait FoeHas(StatusKind watch, TraitEffect effect, int amount = 0, StatusGrant? grant = null) =>
            new Trait(TraitCondition.FoeHas, effect, amount, Watch: watch, Grant: grant);

        /// <summary>自分の状態(語).</summary>
        private static Trait SelfHas(StatusKind watch, TraitEffect effect, int amount = 0, StatusGrant? grant = null) =>
            new Trait(TraitCondition.SelfHas, effect, amount, Watch: watch, Grant: grant);

        // ---- Status shorthands: who a word lands on (battle_core_v4 §5) ----

        /// <summary>A word that lands on the opponent: 出血 / 脆化 / 鈍足 / 威圧 / 疲労.</summary>
        private static StatusGrant Foe(StatusKind kind, int stacks) => new StatusGrant(kind, stacks, OnSelf: false);

        /// <summary>A word that lands on the one playing: 強化 / 集中 / 見切り / 再生.</summary>
        private static StatusGrant Self(StatusKind kind, int stacks) => new StatusGrant(kind, stacks, OnSelf: true);
    }

    /// <summary>
    /// The player deck the slice fights the polearm with: ten kinds × 2 = 20 cards, the floor of §8.
    /// Why these ten is written on #71 and in the PR that added this file. They are named one by one
    /// because <see cref="CardCatalog.All"/> holds every kind since #188. #1 突き left the canon in
    /// v4.10 (#824), so its twin #5 横薙ぎ (column 3, 0〜2, 23, 素直) took its seat (#825). #51 盾打ち left in
    /// v4.11 (#830), so #76 躱し斬り, the card swordsman_cards_v4 §6 names for the same faces (column 2, 0〜1,
    /// 10 ／ Guard 6), took its seat (#898). #10 伸び突き and #37 足捌き・前 left in v4.19: #9 投げ刃 (column 2,
    /// reaches past 1) and #12 鉄の受け (column 3, Guard, 素直) took their seats.
    /// </summary>
    public static class PrototypeDeck
    {
        public const int Copies = 2;

        public static IReadOnlyList<CardDef> Kinds { get; } = new[]
        {
            CardCatalog.SideSweep,
            CardCatalog.KesaCut,
            CardCatalog.ThrowBlade,
            CardCatalog.Brace,
            CardCatalog.Feint,
            CardCatalog.BoarRush,
            CardCatalog.BodyCheck,
            CardCatalog.IronBlock,
            CardCatalog.StepOutGuard,
            CardCatalog.EvadeCut,
        };

        /// <summary>Laid out in the order above and not shuffled; the turn loop shuffles with its own RNG.</summary>
        public static List<CardInstance> Build() => Cards.BuildDeck(Kinds, Copies);
    }

    /// <summary>
    /// The deck the first expedition sets out with when nothing else is chosen (#1038): the nine kinds of
    /// <see cref="CardCatalog.Starter"/> that are no stance and one of its two stances, 20 cards
    /// (<see cref="CopiesOf"/>), the floor of §8. The slice's <see cref="PrototypeDeck"/> stays for the battle scenes.
    /// </summary>
    public static class StarterDeck
    {
        /// <summary>
        /// Two of each, but one 足運び and three 駆け込み: 2026-12-30's provisional easing of layer 1, for a deck short
        /// of cards that close in (swordsman_cards_v4 §2.1 keeps the 2 and 2 to go back to).
        /// </summary>
        public static int CopiesOf(CardDef def) =>
            def.Id == CardCatalog.Footwork.Id ? 1 : def.Id == CardCatalog.DashIn.Id ? 3 : 2;

        /// <summary>
        /// 水の構え is the stance the default deck takes; which of the two is not the canon's to say, and
        /// it pays off at the opening gap of 3 (§1.4 of the card table).
        /// </summary>
        public static IReadOnlyList<CardDef> Kinds { get; } = new[]
        {
            CardCatalog.WristCut,
            CardCatalog.KesaCut,
            CardCatalog.SideSweep,
            CardCatalog.Observe,
            CardCatalog.Brace,
            CardCatalog.IronBlock,
            CardCatalog.Footwork,
            CardCatalog.LeapBack,
            CardCatalog.DashIn,
            CardCatalog.WaterStance,
        };

        /// <summary>Laid out in the order above and not shuffled; the turn loop shuffles with its own RNG.</summary>
        public static List<CardInstance> Build() =>
            Kinds.SelectMany(d => Cards.BuildDeck(new[] { d }, CopiesOf(d))).ToList();
    }
}
