// What an omen's hover says (battle-visual-v1 §4.4, 2026-12-29): the action's name and one plain line for each thing it does,
// written from the core's own values so the View prints them and works nothing out. OmenDisclosure takes the lines off
// for an enemy the journal has not read. Pure C#: BattleCore + Depiction.Script.
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BattleCore;

namespace Depiction.Bridge
{
    public static class OmenText
    {
        public const string RestLine = "このターンは何もしない";
        public const string TooTiredLine = "スタミナが足りず、このままなら何もしない";
        /// <summary>Whom an action done for another enemy helps (TurnLoop.AllyOf).</summary>
        private const string Ally = "最大 HP がいちばん高い味方";
        public const string FuseLine = "次のターンに自爆する。先に倒せば爆発しない";
        public const string SelfDestructLine = "自爆する。当たっても外れても、この敵は倒れる";
        public const string ReloadLine = "次のターンは、必ず矢をつがえ直す";
        public const string OutOfReachLine = "いまの間合いには届かない";

        /// <summary>
        /// The lines for <paramref name="action"/> (null: a rest). <paramref name="preview"/> is the core's reading of it on
        /// the board as it stands, null for a plan, whose numbers are the face's own.
        /// </summary>
        public static List<string> Lines(EnemyActionDef action, OmenPreview preview, bool atTurnEnd = false)
        {
            var lines = new List<string>();
            if (action == null)
            {
                lines.Add(RestLine);
                return lines;
            }
            if (preview != null && preview.Rests)
            {
                lines.Add(TooTiredLine);
                return lines;
            }

            Face face = action.Face;
            bool directed = EnemyAi.IsOpponentDirected(action.Attributes, face, action.Targets);
            string reach = directed ? "間合い " + face.ReachOrDefault.ToText() + " に届く" : "";
            if (action.Attributes.HasFlag(BattleAttribute.Attack)) lines.Add(reach + "攻撃。" + PowerOf(face, preview));
            else if (directed) lines.Add(reach + "技");
            if (directed && preview != null && !preview.Lands) lines.Add(OutOfReachLine);

            if (face.Break > 0) lines.Add("あなたのスタミナを " + face.Break + " 減らす");
            if (face.Move > 0) lines.Add("前へ " + face.Move + " マス動く");
            else if (face.Move < 0) lines.Add("後ろへ " + -face.Move + " マス下がる");
            if (face.Push != 0) lines.Add(PushOf(action));
            if (face.Guard > 0) lines.Add(action.ForAlly ? Ally + "に Guard " + face.Guard + " を付ける" : "Guard を " + face.Guard + " 得る");
            if (face.Heal > 0) lines.Add("HP を " + face.Heal + " 回復する");
            if (face.StaminaGain > 0) lines.Add("スタミナを " + face.StaminaGain + " 回復する");
            foreach (StatusGrant grant in face.StatusList)
            {
                lines.Add((!grant.OnSelf ? "あなたに" : action.ForAlly ? Ally + "に" : "この敵に") + grant.Kind.ToLabel() + " " + grant.Stacks + " を付ける");
                lines.Add(grant.Kind.ToLabel() + "：" + StatusChipText.Effect(grant.Kind, grant.Stacks, atTurnEnd));
            }
            if (action.Fuse) lines.Add(FuseLine);
            if (action.Then != null) lines.Add(ReloadLine);
            if (action.SelfDestruct) lines.Add(SelfDestructLine);
            if (face.StopStance) lines.Add("あなたがいちばん後に置いたスタンスを、次のターンの終わりまで止める");
            if (face.Stance != null) lines.Add("戦闘のあいだ効き続ける構え：" + StanceOf(face.Stance));
            if (action.Trait != null) lines.Add(ConditionOf(action.Trait) + "、" + EffectOf(action.Trait));
            return lines;
        }

        private static string PowerOf(Face face, OmenPreview preview)
        {
            int own = CoreText.FacePower(face), now = preview != null ? preview.RawPower : own;
            string text = "威力 " + now;
            if (now != own) text += "（もとは " + own + "）";
            else if (face.Hits > 1) text += "（" + face.Power + " を " + face.Hits + " 回）";
            return text;
        }

        /// <summary>伸びる根 pushes up to a gap and pulls past it (EnemyAi.FaceAt), so the line says both ways.</summary>
        private static string PushOf(EnemyActionDef action)
        {
            int cells = Math.Abs(action.Face.Push);
            if (action.PullBeyond.HasValue)
            {
                return "間合いが " + action.PullBeyond.Value + " 以下ならあなたを " + cells + " マス押し、それより遠ければ " + cells + " マス引き寄せる";
            }
            return "あなたを " + cells + (action.Face.Push > 0 ? " マス押す" : " マス引き寄せる");
        }

        /// <summary>command_battle_v1 §3.2: an amount is told in words, with no sign.</summary>
        private static readonly Regex Gains = new Regex(@"(?<what>威力|Guard ?|スタミナ回復) ?\+(?<by>\d+)");

        /// <summary>CoreText's clause is a player card's, so its 敵 is the player here.</summary>
        private static string StanceOf(StanceDef stance)
        {
            if (stance.Hook == StanceHook.AttackBonus && stance.When == StanceWhen.GapAtLeast)
            {
                return "間合い " + stance.Threshold + " 以上で、威力が " + stance.Power + " 増える";
            }
            return Gains.Replace(CoreText.StanceText(stance).Replace("敵", "あなた"), "${what}が ${by} 増える");
        }

        private static string ConditionOf(Trait trait)
        {
            switch (trait.Condition)
            {
                case BattleCore.TraitCondition.GapAtMost:
                    return trait.Threshold == 0 ? "間合いが 0 なら" : "間合いが " + trait.Threshold + " 以下なら";
                case BattleCore.TraitCondition.GapAtLeast: return "間合いが " + trait.Threshold + " 以上なら";
                case BattleCore.TraitCondition.Unguarded: return "あなたの Guard が 0 なら";
                case BattleCore.TraitCondition.Broken: return "あなたのスタミナが " + Constants.BrokenBelow + " 未満なら";
                case BattleCore.TraitCondition.FoeHas:
                    return "あなたに" + (trait.Watch.HasValue ? trait.Watch.Value.ToLabel() : "") + "が付いていれば";
                case BattleCore.TraitCondition.Combo:
                    return "同じターンに先に" + CardFaceText.AttributeWord(trait.Attribute) + "を使っていれば";
                case BattleCore.TraitCondition.Reserve: return "使った後のこの敵のスタミナが " + trait.Threshold + " 以上なら";
                default:
                    throw new ArgumentOutOfRangeException(nameof(trait), trait.Condition, "No omen clause for the condition " + trait.Condition);
            }
        }

        private static string EffectOf(Trait trait)
        {
            switch (trait.Effect)
            {
                case TraitEffect.PowerBonus: return "威力が " + trait.Amount + " 増える";
                case TraitEffect.GuardBonus: return "Guard が " + trait.Amount + " 増える";
                case TraitEffect.NextTurnRecovery: return "次のターンのスタミナ回復が " + trait.Amount + " 増える";
                case TraitEffect.BreakBonus: return "減らすスタミナが " + trait.Amount + " 増える";
                case TraitEffect.Status when trait.Grant != null:
                    return (trait.Grant.OnSelf ? "この敵に" : "あなたに") + trait.Grant.Kind.ToLabel() + " " + trait.Grant.Stacks + " も付ける";
                default:
                    throw new ArgumentOutOfRangeException(nameof(trait), trait.Effect, "No omen clause for the effect " + trait.Effect);
            }
        }
    }
}
