// The card face of battle-visual-v1 (#242): the value columns, the rows under them, the sentence of the
// conditional effect (#1039), the one line on hover, the right-click detail and the lit verdict for each enemy.
// Every word is written here from the card's data, so the View prints and judges nothing. Pure C#:
// BattleCore + Depiction.Script, no UnityEngine.
using System;
using System.Collections.Generic;
using BattleCore;

namespace Depiction.Bridge
{
    public static class CardFaceText
    {
        /// <summary>§6.1: at most two value columns on a face.</summary>
        public const int MaxValues = 2;

        /// <summary>§6.1: at most three rows under the values (four for a stance card, whose rows start where the values would).</summary>
        public const int MaxTextLines = 3;

        public const int MaxLastingLines = 4;

        /// <summary>#722: three statuses on one row only print below 16 px, so the third opens a row of its own.</summary>
        public const int MaxStatusesPerRow = 2;

        /// <summary>Fills the battle-visual-v1 fields of <paramref name="face"/> from the card's data.</summary>
        public static void Fill(CardFace face, CardDef def)
        {
            if (face == null) throw new ArgumentNullException(nameof(face));
            if (def == null) throw new ArgumentNullException(nameof(def));
            face.PrintedCost = def.Cost;
            face.Values = Values(def.Face, def.Attributes);
            face.Lasting = def.Face.Stance != null && def.Attribute.HasFlag(BattleAttribute.Stance);
            face.TextLines = face.Lasting ? LastingLines(def.Face) : TextLines(def.Face, def.Attributes, AimsAtAll(def));
            face.ConditionText = ConditionText(def);
            face.CutsRecovery = CutsRecovery(def);
            face.HoverLine = HoverLine(def);
            face.Detail = Detail(def);
        }

        // ---- §6.1 値 ----------------------------------------------------------------------------

        /// <summary>
        /// The value columns in the order the card resolves them (§2.2): the blow, the move, the
        /// push or pull, the Guard, the heal, the draw. Only the first two are printed as columns;
        /// <see cref="TextLines"/> writes the rest.
        /// </summary>
        public static List<CardValue> Values(Face face, BattleAttribute attributes)
        {
            List<CardValue> all = AllValues(face, attributes);
            return all.Count > MaxValues ? all.GetRange(0, MaxValues) : all;
        }

        private static List<CardValue> AllValues(Face face, BattleAttribute attributes)
        {
            var values = new List<CardValue>();
            if (face.Stance != null && attributes.HasFlag(BattleAttribute.Stance)) return values;
            if (attributes.HasFlag(BattleAttribute.Attack)) values.Add(Value(CardValueKind.Power, CoreText.FacePower(face).ToString(), "威力"));
            if (face.Move > 0) values.Add(Value(CardValueKind.Close, face.Move.ToString(), "詰める"));
            else if (face.Move < 0) values.Add(Value(CardValueKind.Back, (-face.Move).ToString(), "離れる"));
            if (face.Push > 0) values.Add(Value(CardValueKind.Push, face.Push.ToString(), "押す"));
            else if (face.Push < 0) values.Add(Value(CardValueKind.Pull, (-face.Push).ToString(), "引く"));
            if (face.Guard > 0) values.Add(Value(CardValueKind.Guard, face.Guard.ToString(), "Guard"));
            if (face.Heal > 0) values.Add(Value(CardValueKind.Heal, "+" + face.Heal, "回復"));
            if (face.Draw > 0) values.Add(Value(CardValueKind.Draw, face.Draw.ToString(), "ドロー"));
            return values;
        }

        private static CardValue Value(CardValueKind kind, string number, string word)
        {
            return new CardValue { Kind = kind, Number = number, Word = word };
        }

        private const string AllFoes = "届く敵すべて";

        /// <summary>The card lands on every enemy in reach (§7.4 all) and is released above the throw line.</summary>
        public static bool AimsAtAll(CardDef def) => def.Targets == TargetKind.All && Directed(def);

        // ---- §6.1 説明 ----------------------------------------------------------------------------

        /// <summary>
        /// The rows under the values: the statuses first (「敵に 鈍足 2・疲労 2」, 「自分に 強化 2」),
        /// then what has no column (崩し, スタミナ, and any value past the second). At most three rows.
        /// A card that hits every enemy in reach says so first, on its status row when it has one: nothing else on the
        /// face tells it from a card aimed at one.
        /// </summary>
        public static List<string> TextLines(Face face, BattleAttribute attributes, bool everyone = false)
        {
            var lines = new List<string>();
            lines.AddRange(StatusRows(face, onSelf: false, head: everyone ? AllFoes + "に " : "敵に "));
            if (everyone && lines.Count == 0) lines.Add(AllFoes + "に当たる");
            lines.AddRange(StatusRows(face, onSelf: true, head: "自分に "));
            if (face.Break > 0) lines.Add("崩し " + face.Break);
            if (face.StaminaGain > 0) lines.Add("スタミナ +" + face.StaminaGain);
            List<CardValue> all = AllValues(face, attributes);
            for (int i = MaxValues; i < all.Count; i++) lines.Add(all[i].Word + " " + all[i].Number);
            return lines.Count > MaxTextLines ? lines.GetRange(0, MaxTextLines) : lines;
        }

        private static List<string> StatusRows(Face face, bool onSelf, string head)
        {
            var rows = new List<string>();
            var parts = new List<string>();
            foreach (StatusGrant grant in face.StatusList)
            {
                if (grant.OnSelf != onSelf) continue;
                parts.Add(grant.Kind.ToLabel() + " " + grant.Stacks);
                if (parts.Count < MaxStatusesPerRow) continue;
                rows.Add(head + string.Join("・", parts));
                parts.Clear();
            }
            if (parts.Count > 0) rows.Add(head + string.Join("・", parts));
            return rows;
        }

        /// <summary>§6.1 スタンスの札: one lasting effect per row; the View puts ∞ at the head of each.</summary>
        public static List<string> LastingLines(Face face)
        {
            var lines = new List<string>();
            string text = CoreText.StanceText(face.Stance);
            if (text.Length > 0) lines.Add(text);
            return lines.Count > MaxLastingLines ? lines.GetRange(0, MaxLastingLines) : lines;
        }

        // ---- 条件つきの効果 (#1039) ---------------------------------------------------------------

        /// <summary>
        /// The conditional effect as one sentence, in the wording of swordsman_cards_v4 §1.2 ("敵の予兆が攻撃なら、
        /// 威力 +6。その場合、次のターンの回復が 1 減る"). "" for a card without one. Two effects are two sentences.
        /// </summary>
        public static string ConditionText(CardDef def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            var parts = new List<string>();
            foreach (Trait trait in def.AllTraits) parts.Add(ConditionClause(trait, def) + "、" + Effect(trait));
            return string.Join("。", parts);
        }

        /// <summary>Whether the card's conditional effect takes stamina off the next turn's recovery.</summary>
        public static bool CutsRecovery(CardDef def)
        {
            foreach (Trait trait in def.AllTraits)
            {
                if (trait.Effect == TraitEffect.HeavyBlow) return true;
            }
            return false;
        }

        /// <summary>The effect in the wording of swordsman_cards_v4 §1.2 ("威力 +5", "脆化 2 も付ける").</summary>
        public static string Effect(Trait trait)
        {
            if (trait == null) throw new ArgumentNullException(nameof(trait));
            switch (trait.Effect)
            {
                case TraitEffect.PowerBonus: return "威力 +" + trait.Amount;
                case TraitEffect.GuardBonus: return "Guard +" + trait.Amount;
                case TraitEffect.NextTurnRecovery: return "次のターンの回復 +" + trait.Amount;
                case TraitEffect.HeavyBlow:
                    return "威力 +" + Constants.HeavyBlowPower + "。その場合、次のターンの回復が " + Constants.HeavyBlowRecoveryPenalty + " 減る";
                case TraitEffect.StaminaGain: return "スタミナ +" + trait.Amount;
                case TraitEffect.Draw: return "ドロー +" + trait.Amount;
                case TraitEffect.Status: return trait.Grant == null ? "" : GrantText(trait.Grant);
                case TraitEffect.CostDown: return "この札のコスト −" + trait.Amount;
                case TraitEffect.Convert: return "この札の Guard の半分（切り上げ）を威力に足す";
                case TraitEffect.FollowUp: return "このターンの次の攻撃の威力 +" + Constants.FollowUpPower;
                case TraitEffect.BreakBonus: return "崩し +" + trait.Amount;
                default: throw new ArgumentOutOfRangeException(nameof(trait), trait.Effect, "No words for the conditional effect " + trait.Effect);
            }
        }

        private static string GrantText(StatusGrant grant)
        {
            bool stacks = grant.Kind == StatusKind.Bleed || grant.Kind == StatusKind.Regen;
            return grant.Kind.ToLabel() + (stacks ? " +" + grant.Stacks : " " + grant.Stacks + " も付ける");
        }

        // ---- §7.2 ホバーの 1 行 ---------------------------------------------------------------

        /// <summary>
        /// §7.2 / §9: the one line above a hovered card, the condition as a clause and the effect with
        /// the card's printed values ("間合いが 2 以上なら、この札の威力 13 → 18"). Two effects are two
        /// sentences. "" for a card without a conditional effect: its face already says everything.
        /// </summary>
        public static string HoverLine(CardDef def)
        {
            var parts = new List<string>();
            foreach (Trait trait in def.AllTraits) parts.Add(ConditionClause(trait, def) + "、" + EffectClause(trait, def));
            return string.Join("。", parts);
        }

        /// <summary>The condition as the clause before the comma, in the wording of swordsman_cards_v4 §1.2. A stance reads it once, when it is played.</summary>
        public static string ConditionClause(Trait trait, CardDef def)
        {
            if (trait == null) throw new ArgumentNullException(nameof(trait));
            return (IsStance(def) ? "出すとき、" : "") + ConditionWords.Of(trait.Condition).Clause(trait, def);
        }

        /// <summary>§9: what the trait does to the card's printed values ("この札の威力 13 → 18").</summary>
        public static string EffectClause(Trait trait, CardDef def)
        {
            int power = CoreText.FacePower(def.Face);
            switch (trait.Effect)
            {
                case TraitEffect.PowerBonus: return "この札の威力 " + power + " → " + (power + trait.Amount);
                case TraitEffect.GuardBonus:
                    return IsStance(def)
                        ? "その場で Guard +" + trait.Amount + "（1 回だけ）"
                        : "この札の Guard " + def.Face.Guard + " → " + (def.Face.Guard + trait.Amount);
                case TraitEffect.NextTurnRecovery:
                    return "次ターンの回復 " + Constants.StaminaRecovery + " → " + (Constants.StaminaRecovery + trait.Amount);
                case TraitEffect.HeavyBlow:
                    return "威力 " + power + " → " + (power + Constants.HeavyBlowPower) + "。ただし次ターンの回復 "
                        + Constants.StaminaRecovery + " → " + (Constants.StaminaRecovery - Constants.HeavyBlowRecoveryPenalty);
                case TraitEffect.StaminaGain: return "スタミナ +" + trait.Amount;
                case TraitEffect.Draw: return "さらに " + trait.Amount + " 枚引く";
                case TraitEffect.Status:
                    return trait.Grant == null ? "" : (trait.Grant.OnSelf ? "自分に" : "敵に") + trait.Grant.Kind.ToLabel() + " " + trait.Grant.Stacks + " も付ける";
                case TraitEffect.CostDown: return "この札のコスト " + def.Cost + " → " + Math.Max(0, def.Cost - trait.Amount);
                case TraitEffect.Convert: return "この札で得る Guard の半分（切り上げ）を威力に足す";
                case TraitEffect.FollowUp: return "このターンに次に出す攻撃の威力 +" + Constants.FollowUpPower;
                case TraitEffect.BreakBonus: return "崩し +" + trait.Amount;
                default: throw new ArgumentOutOfRangeException(nameof(trait), trait.Effect, "No clause for the trait effect " + trait.Effect);
            }
        }

        // ---- §7.4 右クリックの詳細 / §7.5 用語 ---------------------------------------------------

        /// <summary>§7.4: name, the kind line, the full text and the terms the card uses.</summary>
        public static CardDetail Detail(CardDef def)
        {
            var detail = new CardDetail
            {
                Name = def.Name,
                KindLine = KindLine(def),
                Body = Body(def),
            };
            foreach (string word in TermsOf(def))
            {
                string meaning;
                if (Glossary.TryGetValue(word, out meaning)) detail.Terms.Add(new TermDefinition { Word = word, Meaning = meaning });
            }
            return detail;
        }

        /// <summary>§7.4 2 行目: "攻撃 ・ 敵 1 体 ・ 間合い 0〜1", "防御 ・ 自分". One attribute, never joined by ＋.</summary>
        public static string KindLine(CardDef def)
        {
            string kind = AttributeWord(def.Attribute);
            if (!Directed(def)) return kind + " ・ 自分";
            string whom = def.Targets == TargetKind.All ? AllFoes : "敵 1 体";
            return kind + " ・ " + whom + " ・ 間合い " + def.Face.ReachOrDefault.ToText();
        }

        private static string Body(CardDef def)
        {
            var sentences = new List<string>();
            if (def.Face.Stance != null && def.Attribute.HasFlag(BattleAttribute.Stance))
            {
                sentences.Add("スタンス。置いたあと、戦闘のあいだ効き続ける（永続）：" + CoreText.StanceText(def.Face.Stance) + "。");
            }
            string described = CoreText.Describe(def.Face, def.Attributes);
            if (def.Face.Stance != null)
            {
                // The stance clause is the sentence above; Describe's own 構え: clause would repeat it.
                int at = described.IndexOf("構え: ", StringComparison.Ordinal);
                if (at >= 0) described = described.Substring(0, at);
            }
            if (described.Length > 0) sentences.Add(described);
            foreach (Trait trait in def.AllTraits) sentences.Add(ConditionClause(trait, def) + "、" + EffectClause(trait, def) + "。");
            return string.Join("", sentences);
        }

        /// <summary>The glossary words the card's detail lists, in the order they first matter.</summary>
        public static List<string> TermsOf(CardDef def)
        {
            var words = new List<string>();
            if (Directed(def)) Add(words, "間合い");
            if (def.Face.Move != 0) Add(words, "詰める / 離れる");
            if (def.Face.Push != 0) Add(words, "押す / 引く");
            if (def.Face.Break > 0) Add(words, "崩し n");
            if (def.Face.Stance != null && def.Attribute.HasFlag(BattleAttribute.Stance)) Add(words, "永続");
            foreach (Trait trait in def.AllTraits)
            {
                if (trait.Condition == BattleCore.TraitCondition.GapAtMost || trait.Condition == BattleCore.TraitCondition.GapAtLeast) Add(words, "間合い");
                if (trait.Effect == TraitEffect.BreakBonus) Add(words, "崩し n");
            }
            return words;
        }

        private static void Add(List<string> words, string word)
        {
            if (!words.Contains(word)) words.Add(word);
        }

        /// <summary>battle-visual-v1 §7.5: the rule words the detail explains. A conditional effect has no word of its own (#1039).</summary>
        public static readonly IReadOnlyDictionary<string, string> Glossary = new Dictionary<string, string>
        {
            { "間合い", "自分と相手のあいだの空きマスの数。0 は隣り合っている" },
            { "構え", "ターン終了のときスタミナが " + Constants.ReserveThreshold + " 以上残っていれば Guard +" + Constants.ReserveGuard },
            { "崩し n", "相手のスタミナを n 減らす" },
            { "永続", "消えずに残る。スタンスの効果。重ねると重ねた数のぶん効く" },
            { "詰める / 離れる", "自分が動いて、相手との間合いを縮める / 広げる" },
            { "押す / 引く", "相手を動かして、相手との間合いを広げる / 縮める" },
        };

        // ---- §6.3 ランプ ----------------------------------------------------------------------

        /// <summary>
        /// §6.3: the lamp of a card in the hand, and the lamp for each enemy slot. A card aimed at one
        /// enemy lights when any enemy it reaches satisfies the trait (decision 6), and each slot
        /// carries that enemy's own verdict so the View can re-light it for the framed one. A card
        /// aimed at every enemy in reach reads the nearest of them, and a card aimed at nobody the
        /// nearest standing enemy — the core's own choice (TurnLoop.Preview). A card with no trait,
        /// or not in the hand, is never lit. The verdicts are the core's (Preview's TraitHolds and
        /// InReach); nothing is judged here.
        /// </summary>
        public static bool Lamps(BattleState state, string instanceId, out List<bool> perEnemy)
        {
            perEnemy = new List<bool>();
            if (state == null) throw new ArgumentNullException(nameof(state));
            CardInstance card = Find(state, instanceId);
            if (card == null || card.Def.AllTraits.Count == 0) return false;
            CardDef def = card.Def;

            if (Directed(def) && def.Targets == TargetKind.One)
            {
                bool any = false;
                var living = new HashSet<int>(state.Living);
                for (int i = 0; i < state.Enemies.Count; i++)
                {
                    bool lit = false;
                    if (living.Contains(i))
                    {
                        PlayPreview preview = TurnLoop.Preview(state, instanceId, i);
                        lit = preview != null && preview.InReach && preview.TraitHolds;
                    }
                    perEnemy.Add(lit);
                    any |= lit;
                }
                return any;
            }

            PlayPreview read = TurnLoop.Preview(state, instanceId);
            bool holds = read != null && read.TraitHolds && (!Directed(def) || read.InReach);
            return holds;
        }

        /// <summary>
        /// battle-visual-v1 §4.5 HP の減る分 (#507): for each enemy slot, the HP card
        /// <paramref name="instanceId"/> would take off that enemy if it were played on it now. The
        /// number is the core's (Preview's Damage: every blow past the Guard, and the wall damage of a
        /// push the enemy cannot take, decision A of 2026-10-17), so a Guard card that pushes, such as
        /// 盾押し, has a stripe too although it does not attack. The preview keeps the enemy standing,
        /// so the number is cut to the HP the enemy has. 0 for a slot out of reach or fallen. Empty
        /// for a card aimed at nobody and a card not in the hand. A card aimed at every enemy in reach is read on each
        /// (TurnLoop.PreviewLanding).
        /// </summary>
        public static List<int> HpLoss(BattleState state, string instanceId)
        {
            var loss = new List<int>();
            if (state == null) throw new ArgumentNullException(nameof(state));
            CardInstance card = Find(state, instanceId);
            if (card == null || !Directed(card.Def) ) return loss;

            var living = new HashSet<int>(state.Living);
            for (int i = 0; i < state.Enemies.Count; i++)
            {
                int hp = 0;
                if (living.Contains(i))
                {
                    hp = Math.Min(TurnLoop.PreviewLanding(state, instanceId, i).Damage, state.Enemies[i].Body.Hp);
                }
                loss.Add(hp);
            }
            return loss;
        }

        private static CardInstance Find(BattleState state, string instanceId)
        {
            foreach (CardInstance card in state.Hand)
            {
                if (card.InstanceId == instanceId) return card;
            }
            return null;
        }

        // ---- words ------------------------------------------------------------------------------

        private static bool Directed(CardDef def)
        {
            return EnemyAi.IsOpponentDirected(def.Attributes, def.Face, def.Targets);
        }

        private static bool IsStance(CardDef def)
        {
            return def.Attribute.HasFlag(BattleAttribute.Stance);
        }

        /// <summary>
        /// battle-visual-v1 §2.2 (#575): the four attributes as the screen names them. The one place the
        /// words are written: the card's kind line, the deck screen, the result screen's breakdown and
        /// the trait's short line all read them here.
        /// </summary>
        public static string AttributeWord(BattleAttribute attribute)
        {
            if (attribute.HasFlag(BattleAttribute.Attack)) return "攻撃";
            if (attribute.HasFlag(BattleAttribute.Guard)) return "防御";
            if (attribute.HasFlag(BattleAttribute.Skill)) return "スキル";
            if (attribute.HasFlag(BattleAttribute.Stance)) return "スタンス";
            return "";
        }

        private static string OmenWord(OmenKind? kind)
        {
            return kind.HasValue ? CoreText.OmenKindWord(kind.Value) : "";
        }

        private static string WatchWord(Trait trait)
        {
            return trait.Watch.HasValue ? trait.Watch.Value.ToLabel() : "";
        }

        // ---- the words of a trait condition (#575) ---------------------------------------------

        /// <summary>
        /// One condition in each of the forms the screen words it (#575): the clause of the card's sentence and,
        /// for the signals inside the battle, the short line and the word (CoreText.ConditionWord, HitLabel; #1040
        /// takes these two off the screen). One row a condition in <see cref="Table"/>, so a condition added to
        /// BattleCore without a row stops at <see cref="Of"/> instead of leaving one of the forms empty.
        /// </summary>
        public sealed class ConditionWords
        {
            public ConditionWords(Func<Trait, string> shortForm, Func<Trait, CardDef, string> clause, string term)
            {
                Short = shortForm;
                Clause = clause;
                Term = term;
            }

            /// <summary>The fired trait's line, with no spaces ("間合い2以上", "残4").</summary>
            public Func<Trait, string> Short { get; }

            /// <summary>swordsman_cards_v4 §1.2: the clause before the comma ("間合いが 2 以上なら").</summary>
            public Func<Trait, CardDef, string> Clause { get; }

            /// <summary>The word a fired condition is signalled with ("間合い", "温存").</summary>
            public string Term { get; }

            /// <summary>The row of <paramref name="condition"/>. A condition BattleCore added without a row stops here.</summary>
            public static ConditionWords Of(BattleCore.TraitCondition condition)
            {
                ConditionWords words;
                if (Table.TryGetValue(condition, out words)) return words;
                throw new ArgumentOutOfRangeException(nameof(condition), condition, "No words for the trait condition " + condition);
            }

            /// <summary>The attribute in the short line: the same word as everywhere, in brackets ("(攻撃)").</summary>
            private static string Bracketed(BattleAttribute attribute) => "(" + AttributeWord(attribute) + ")";

            /// <summary>Every condition BattleCore knows, one row each.</summary>
            public static readonly IReadOnlyDictionary<BattleCore.TraitCondition, ConditionWords> Table =
                new Dictionary<BattleCore.TraitCondition, ConditionWords>
                {
                    {
                        BattleCore.TraitCondition.GapAtMost, new ConditionWords(
                            t => t.Threshold == 0 ? "間合い0" : "間合い" + t.Threshold + "以下",
                            (t, d) => t.Threshold == 0 ? "間合いが 0 なら" : "間合いが " + t.Threshold + " 以下なら",
                            "間合い")
                    },
                    {
                        BattleCore.TraitCondition.GapAtLeast, new ConditionWords(
                            t => "間合い" + t.Threshold + "以上",
                            (t, d) => "間合いが " + t.Threshold + " 以上なら",
                            "間合い")
                    },
                    {
                        BattleCore.TraitCondition.Unguarded, new ConditionWords(
                            t => "無防備",
                            (t, d) => "敵の Guard が 0 なら",
                            "無防備")
                    },
                    {
                        BattleCore.TraitCondition.Reserve, new ConditionWords(
                            t => "残" + t.Threshold,
                            (t, d) => "出した後のスタミナが " + t.Threshold + " 以上なら",
                            "温存")
                    },
                    {
                        BattleCore.TraitCondition.Combo, new ConditionWords(
                            t => "連動" + Bracketed(t.Attribute),
                            (t, d) => "このターンに先に" + AttributeWord(t.Attribute) + "の札を出していれば",
                            "連動")
                    },
                    {
                        BattleCore.TraitCondition.Moved, new ConditionWords(
                            t => "移動後",
                            (t, d) => "このターンに自分が動いた後なら",
                            "移動後")
                    },
                    {
                        BattleCore.TraitCondition.OmenIs, new ConditionWords(
                            t => "予兆" + OmenWord(t.Omen),
                            (t, d) => "敵の予兆が" + OmenWord(t.Omen) + "なら",
                            "予兆")
                    },
                    {
                        BattleCore.TraitCondition.Desperate, new ConditionWords(
                            t => "死力",
                            (t, d) => "出す前のスタミナが " + Constants.DesperateThreshold + " 以下なら",
                            "死力")
                    },
                    {
                        BattleCore.TraitCondition.FirstPlay, new ConditionWords(
                            t => "初手",
                            (t, d) => "このターンに最初に出す札なら",
                            "初手")
                    },
                    {
                        BattleCore.TraitCondition.Finisher, new ConditionWords(
                            t => "締め",
                            (t, d) => "このターンに " + Constants.FinisherPlayNumber + " 枚目以降に出すなら",
                            "締め")
                    },
                    {
                        BattleCore.TraitCondition.Broken, new ConditionWords(
                            t => "崩し後",
                            (t, d) => "敵のスタミナが " + Constants.BrokenBelow + " 未満なら",
                            "崩し後")
                    },
                    {
                        BattleCore.TraitCondition.Chain, new ConditionWords(
                            t => "連打",
                            (t, d) => "直前に出した札も" + AttributeWord(d.Attribute) + "の札なら",
                            "連打")
                    },
                    {
                        BattleCore.TraitCondition.Thin, new ConditionWords(
                            t => "手薄",
                            (t, d) => "出した後の手札が " + Constants.ThinHandMax + " 枚以下なら",
                            "手薄")
                    },
                    {
                        BattleCore.TraitCondition.FoeHas, new ConditionWords(
                            t => "相手" + WatchWord(t),
                            (t, d) => "敵に" + WatchWord(t) + "が付いていれば",
                            "敵の状態")
                    },
                    {
                        BattleCore.TraitCondition.SelfHas, new ConditionWords(
                            t => "自分" + WatchWord(t),
                            (t, d) => "自分に" + WatchWord(t) + "が付いていれば",
                            "自分の状態")
                    },
                };
        }
    }
}
