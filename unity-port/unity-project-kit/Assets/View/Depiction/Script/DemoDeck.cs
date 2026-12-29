// The five card faces the fixed filming script prints. Pure C#: no UnityEngine, no BattleCore.
// The numbers are the §18 draft scale the slice was recorded at (attack 6 / 13, guard 4 / 9); they
// are print, not rules. A played battle takes its cards and rules from BattleCore (#571).
using System;
using System.Collections.Generic;

namespace Depiction
{
    /// <summary>When a card's printed trait adds its bonus.</summary>
    public enum TraitCondition
    {
        None,
        /// <summary>Nothing has been played yet this turn ("初手 +3").</summary>
        FirstCardOfTurn,
        /// <summary>The enemy's declared next action is an attack ("予兆 +3").</summary>
        AgainstAttackOmen,
    }

    /// <summary>One card kind: what its face prints. It holds no rule.</summary>
    public sealed class DemoCard
    {
        public string DefId = "";
        public string Name = "";
        public int Cost;
        public CardKind Kind;
        public CardAim Aim;
        public UnitSide? Affects;
        public string TypeLabel = "";
        public string Description = "";
        public string ValueText = "";
        public string ConditionText = "";
        public TraitCondition Trait = TraitCondition.None;
        /// <summary>The reach printed on the card ("近", as the slice was recorded); empty when it reads none.</summary>
        public string RequiredRangeGlyph = "";
    }

    public static class DemoDeck
    {
        public const string Kesagiri = "kesagiri";
        public const string Daijodan = "daijodan";
        public const string Ushirotobi = "ushirotobi";
        public const string TetsuNoUke = "tetsu-no-uke";
        public const string Kansatsu = "kansatsu";

        /// <summary>The reach the recorded slice printed on its three near cards (v4.2's 近, N 0〜1 since v4.3).</summary>
        public const string NearGlyph = "近";

        public static readonly IList<DemoCard> All = new List<DemoCard>
        {
            new DemoCard
            {
                DefId = Kesagiri, Name = "袈裟斬り", Cost = 1, Kind = CardKind.Attack, Aim = CardAim.Single,
                TypeLabel = "攻撃・敵単体", Description = "敵に 6 ダメージ。ターン最初なら +3。",
                ValueText = "6", ConditionText = "このターンに最初に出す札なら、威力 +3", Trait = TraitCondition.FirstCardOfTurn,
                RequiredRangeGlyph = NearGlyph,
            },
            new DemoCard
            {
                DefId = Daijodan, Name = "大上段", Cost = 2, Kind = CardKind.Attack, Aim = CardAim.Single,
                TypeLabel = "攻撃・敵単体", Description = "敵に 13 ダメージ。振りかぶる一撃。",
                ValueText = "13", RequiredRangeGlyph = NearGlyph,
            },
            new DemoCard
            {
                DefId = Ushirotobi, Name = "後ろ跳び", Cost = 1, Kind = CardKind.Move, Aim = CardAim.Self,
                Affects = UnitSide.Player,
                TypeLabel = "ムーブ・自分", Description = "遠間へ下がる。Guard 4 を得る。予兆が攻撃なら +3。",
                ValueText = "4", ConditionText = "敵の予兆が攻撃なら、+3", Trait = TraitCondition.AgainstAttackOmen,
                RequiredRangeGlyph = NearGlyph,
            },
            new DemoCard
            {
                DefId = TetsuNoUke, Name = "鉄の受け", Cost = 2, Kind = CardKind.Guard, Aim = CardAim.Self,
                Affects = UnitSide.Player,
                TypeLabel = "防御・自分", Description = "Guard 9 を得る。重い一撃に備える。",
                ValueText = "9",
            },
            new DemoCard
            {
                // Its text follows swordsman_cards_v4 (draw 1 at the first tier).
                DefId = Kansatsu, Name = "観察", Cost = 1, Kind = CardKind.Skill, Aim = CardAim.Single,
                TypeLabel = "技・敵単体", Description = "カードを 1 枚引く。相手をよく見る。",
            },
        };

        /// <summary>The kind an instance id belongs to ("kesagiri#1" -> "kesagiri").</summary>
        public static string DefIdOf(string instanceId)
        {
            int hash = instanceId.IndexOf('#');
            return hash < 0 ? instanceId : instanceId.Substring(0, hash);
        }

        /// <summary>
        /// The face of one dealt card. <paramref name="instanceId"/> tells copies apart, so the hand
        /// can hold two of a kind and the screen still knows which one was dragged.
        /// </summary>
        public static CardFace Face(DemoCard def, string instanceId, bool traitLit)
        {
            return new CardFace
            {
                Id = instanceId,
                Name = def.Name,
                Cost = def.Cost,
                Kind = def.Kind,
                Aim = def.Aim,
                Affects = def.Affects,
                TypeLabel = def.TypeLabel,
                Description = def.Description,
                ValueText = def.ValueText,
                ConditionText = def.ConditionText,
                TraitLit = traitLit && def.Trait != TraitCondition.None,
                RequiredRangeGlyph = def.RequiredRangeGlyph,
            };
        }
    }
}
