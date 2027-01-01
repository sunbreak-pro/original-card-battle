// The status chips and their hover panel (battle-visual-v1 §7.3, #242): the family a word belongs to,
// and its 効き方 / 減り方 written from the status table's values (BattleCore Constants / Statuses), so
// the View prints the panel and computes nothing. Pure C#: BattleCore + Depiction.Script.
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BattleCore;

namespace Depiction.Bridge
{
    public static class StatusChipText
    {
        public const string OnFoeGroup = "相手に付ける系";
        public const string OnSelfGroup = "自分に付ける系";
        public const string LastingGroup = "永続";
        public const string BossGroup = "ボス専用";
        public const string BrokenLabel = "崩し中";

        // command_battle_v1 §3.2.
        private static readonly string BleedAtTurnEnd = "あなたのターンの終わりに、HP がスタックの " + Constants.BleedPerStack + " 倍減る";
        private static readonly string SlowAtTurnEnd = "自分が動くマスと、自分が押す / 引くマスが " + Statuses.SlowCellsPerMove + " 減る";
        private const string DecayAtTurnEnd = "付いた側のターンの終わりに 1 減る";

        /// <summary>§7.3: the chip for one status word and its stacks, panel text included.</summary>
        public static StatusChip Chip(StatusKind kind, int stacks, bool atTurnEnd = false)
        {
            ChipKind family = KindOf(kind);
            return new StatusChip
            {
                Label = kind.ToLabel(),
                Stacks = stacks,
                Kind = family,
                Title = kind.ToLabel() + " " + stacks,
                Group = GroupWord(family),
                Effect = Effect(kind, stacks, atTurnEnd),
                Decay = Decay(kind, atTurnEnd),
            };
        }

        /// <summary>§4.5 崩し中: no status of the core's, so it has no stacks; its number is the 崩し後 condition's own.</summary>
        public static StatusChip BrokenChip()
        {
            return new StatusChip
            {
                Label = BrokenLabel,
                Kind = ChipKind.OnFoe,
                Title = BrokenLabel,
                Group = "敵のようす",
                Effect = "スタミナが " + Constants.BrokenBelow + " より少ない。これを条件にした札の効果が効く",
                Decay = "スタミナが " + Constants.BrokenBelow + " 以上に戻ると消える",
            };
        }

        /// <summary>
        /// §7.3 永続の状態: the panel text of one stance held <paramref name="count"/> times, which works
        /// that many times ("×2" from two on). Its 効き方 is the stance's own clause when the card catalog
        /// knows the name, else the general one. It is not a status chip (#605): <see cref="StanceRows"/>
        /// copies its text onto the stance frame's row.
        /// </summary>
        public static StatusChip StanceChip(string name, int count)
        {
            string clause = StanceClause(name);
            string times = count > 1 ? "（" + count + " 枚ぶん、" + count + " 倍効く）" : "";
            return new StatusChip
            {
                Label = "構え・" + name,
                // A repeat keeps its count; one stance has none to print.
                Stacks = count > 1 ? count : 0,
                Kind = ChipKind.Lasting,
                Title = name + (count > 1 ? " ×" + count : ""),
                Group = LastingGroup,
                Effect = (clause.Length > 0 ? clause : "置いたスタンスの効果が、戦闘のあいだ効き続ける") + times,
                Decay = "減らない（永続）",
            };
        }

        /// <summary>§7.3: the square chips (put on the opponent), the round ones (put on oneself), the bosses' words.</summary>
        public static ChipKind KindOf(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Bleed:
                case StatusKind.Fragile:
                case StatusKind.Slow:
                case StatusKind.Intimidate:
                case StatusKind.Fatigue:
                    return ChipKind.OnFoe;
                case StatusKind.Empower:
                case StatusKind.Focus:
                case StatusKind.Parry:
                case StatusKind.Swift:
                case StatusKind.Regen:
                    return ChipKind.OnSelf;
                case StatusKind.MiasmaShroud:
                case StatusKind.Binding:
                case StatusKind.Hook:
                case StatusKind.Depths:
                case StatusKind.Rooting:
                case StatusKind.Withering:
                // The lineage bosses' words (#962).
                case StatusKind.Sprouting:
                case StatusKind.Festering:
                case StatusKind.Bewildered:
                case StatusKind.Frost:
                case StatusKind.Shadowstitch:
                // 蔓冠の大鹿's two (roster §17.1).
                case StatusKind.MorningMist:
                case StatusKind.LodgedSeed:
                    return ChipKind.Boss;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "No chip family for the status " + kind);
            }
        }

        public static string GroupWord(ChipKind kind)
        {
            switch (kind)
            {
                case ChipKind.OnFoe: return OnFoeGroup;
                case ChipKind.OnSelf: return OnSelfGroup;
                case ChipKind.Lasting: return LastingGroup;
                case ChipKind.Boss: return BossGroup;
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "No group word for the chip family " + kind);
            }
        }

        /// <summary>
        /// §7.3 効き方, with the numbers of battle_core_v4 §5 (Constants). The word that moves HP each
        /// turn also says what it does at the stacks held now. The bosses' words are provisional until
        /// #88 writes them; they follow the core's own reading (BattleCore Types / Statuses).
        /// </summary>
        /// <param name="atTurnEnd">BattleState.TicksAtTurnEnd of the battle it is read in.</param>
        public static string Effect(StatusKind kind, int stacks, bool atTurnEnd = false)
        {
            if (atTurnEnd && kind == StatusKind.Bleed) return BleedAtTurnEnd + "（いまは " + Constants.BleedPerStack * stacks + "）";
            if (atTurnEnd && kind == StatusKind.Slow) return SlowAtTurnEnd;
            if (atTurnEnd && kind == StatusKind.Festering) return "出血が減らない";
            string text = CardText(kind, stacks);
            return atTurnEnd ? Unsigned(text) : text;
        }

        /// <summary>command_battle_v1 §3.2: a command battle tells every amount in words, with no sign.</summary>
        private static string Unsigned(string text)
        {
            text = Regex.Replace(text, @"HP ([+−])(\d+)×スタック（いまは [+−](\d+)）", m => "HP がスタックの " + m.Groups[2].Value + " 倍" + Word(m) + "（いまは " + m.Groups[3].Value + "）");
            text = Regex.Replace(text, @"HP ([+−])(\d+)×スタック", m => "HP がスタックの " + m.Groups[2].Value + " 倍" + Word(m));
            return Regex.Replace(text, @"(が|HP) ([+−])(\d+)", m => (m.Groups[1].Value == "が" ? "が " : "HP が ") + m.Groups[3].Value + (m.Groups[2].Value == "+" ? " 増える" : " 減る"));

            string Word(Match m) => m.Groups[1].Value == "+" ? "増える" : "減る";
        }

        private static string CardText(StatusKind kind, int stacks)
        {
            switch (kind)
            {
                case StatusKind.Bleed:
                    return "ターン開始に HP −" + Constants.BleedPerStack + "×スタック（いまは −" + Constants.BleedPerStack * stacks + "）";
                case StatusKind.Fragile:
                    return "次に受ける攻撃の威力が " + Mult(Constants.FragileMult) + " 倍（Guard で引く前の値）";
                case StatusKind.Slow:
                    return "次のターン、自分が動くマスと、自分が押す / 引くマスが " + Statuses.SlowCellsPerMove + " 減る";
                case StatusKind.Intimidate:
                    return "次の行動の威力と Guard が −" + Constants.IntimidatePenalty;
                case StatusKind.Fatigue:
                    return "次のターン開始のスタミナ回復が −" + Constants.FatiguePenalty;
                case StatusKind.Empower:
                    return "次の攻撃の威力が " + Mult(Constants.EmpowerMult) + " 倍";
                case StatusKind.Focus:
                    return "次に出す札の値が 1 段強くなる（コストは変わらない。いちばん強い段は超えない）";
                case StatusKind.Parry:
                    return "次に攻撃を受けたとき、Guard で防いだ分の半分を相手に返す";
                case StatusKind.Swift:
                    return "ターン開始に、" + Statuses.SwiftFreeCells + " マスだけ無料で前か後ろへ動ける";
                case StatusKind.Regen:
                    return "ターン開始に HP +" + Constants.RegenPerStack + "×スタック（いまは +" + Constants.RegenPerStack * stacks + "）";
                case StatusKind.MiasmaShroud:
                    return "最大スタミナが スタック 1 につき " + Statuses.MiasmaShroudMaxStaminaPerStack + " 下がる";
                case StatusKind.Binding:
                    return "自分で動く効果が起きない。移動だけの札は出せない";
                case StatusKind.Hook:
                    return "自分で後ろへ下がれない（前へは動ける）";
                case StatusKind.Depths:
                    return "間合い 0 でターンを始めると、スタミナ回復が スタック 1 につき " + Statuses.DepthsRecoveryPerStack + " 減る";
                case StatusKind.Rooting:
                    return "2 ターン続けて同じマスで終えると、次のターン開始に HP −" + Statuses.RootingHpPerStack + "×スタック";
                case StatusKind.Withering:
                    // roster §6.2 (#575): 疲労 included, the recovery never goes below the floor.
                    return "ターン開始のスタミナ回復が スタック 1 につき " + Statuses.WitheringRecoveryPerStack + " 減る（疲労と重なっても " + Statuses.WitheringRecoveryFloor + " より下がらない）";
                // The lineage bosses' words (#962, roster §13.1 / §14.1 / §15.1).
                case StatusKind.Sprouting:
                    return "札を 1 枚出すたびに HP −" + Statuses.SproutingHpPerCard + "（Guard では減らない）";
                case StatusKind.Festering:
                    return "ターン開始に出血が減らない";
                case StatusKind.Bewildered:
                    return "敵の予兆の狙うマスが床に出ない（種別は見える）";
                case StatusKind.Frost:
                    return "スタンスの札を出せない";
                case StatusKind.Shadowstitch:
                    return "自分のマスを動かすたびに HP −" + Statuses.ShadowstitchHpPerMove + "（Guard では減らない）";
                case StatusKind.MorningMist:
                    return "間合い " + Statuses.MorningMistFromGap + " 以上から受ける攻撃の威力が半分になる（近づけば効かない）";
                case StatusKind.LodgedSeed:
                    return "攻撃を受けて HP が減るたびに、攻撃した側の HP が " + Statuses.LodgedSeedHeal + " 回復する（Guard で全部防げば回復しない）";
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "No panel text for the status " + kind);
            }
        }

        /// <summary>§7.3 減り方, from the word's decay type (Statuses.DecayOf). 見切り keeps its stack when no Guard took the blow.</summary>
        public static string Decay(StatusKind kind, bool atTurnEnd = false)
        {
            if (atTurnEnd && Statuses.DecayOf(kind) == StatusDecay.OnTurn && !Statuses.IsOwn(kind)) return DecayAtTurnEnd;
            if (kind == StatusKind.Parry) return "効くと 1 減る（Guard 0 で受けたときは減らない）";
            switch (Statuses.DecayOf(kind))
            {
                case StatusDecay.OnTurn: return "ターンごとに 1 減る";
                case StatusDecay.OnUse: return "効くと 1 減る";
                default: return "減らない（戦闘のあいだ残る）";
            }
        }

        /// <summary>
        /// The chips of one unit: the status words in their fixed order. The stances are not chips
        /// (battle-visual-v1 §4.5 / §4.6, #605): the stance frames at the screen's edge carry them
        /// (<see cref="StanceRows"/>).
        /// </summary>
        public static List<StatusChip> Chips(StatusSet statuses)
        {
            var chips = new List<StatusChip>();
            foreach (StatusKind kind in statuses.Kinds) chips.Add(Chip(kind, statuses.Stacks(kind)));
            return chips;
        }

        /// <summary>
        /// §4.6 / §7.3 永続の状態 (#605): a side's stance list (StanceList.Rows: the order put down, a
        /// repeat counted on one row) with each row's hover panel text, 効き方 and 減り方, from
        /// <see cref="StanceChip"/>.
        /// </summary>
        public static List<StanceRow> StanceRows(IReadOnlyList<string> stanceNames)
        {
            List<StanceRow> rows = StanceList.Rows(stanceNames);
            foreach (StanceRow row in rows)
            {
                StatusChip text = StanceChip(row.Name, row.Count);
                row.Effect = text.Effect;
                row.Decay = text.Decay;
            }
            return rows;
        }

        /// <summary>1.5 as "1.5" whatever the machine's culture (a comma would read as a list).</summary>
        private static string Mult(double value)
        {
            return value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string StanceClause(string name)
        {
            foreach (CardDef def in CardCatalog.All)
            {
                if (def.Name == name && def.Face.Stance != null) return CoreText.StanceText(def.Face.Stance);
            }
            return "";
        }
    }
}
