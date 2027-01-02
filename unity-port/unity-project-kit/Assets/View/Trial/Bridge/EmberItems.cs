// The six items a 火種 is exchanged for at a 旅の拠点 (CAMP_FACILITIES_DESIGN.md §7.2), as the camp's card and the pack name them. What
// each does is the rules' (EmberGift), and the figures in the words are read from there.
using System.Collections.Generic;
using System.Linq;
using DungeonCore;
using InheritanceCore;

namespace Trial.Bridge
{
    public sealed class EmberItem
    {
        public EmberItem(EmberGift gift, string id, string name, string text)
        {
            Gift = gift;
            Id = id;
            Name = name;
            Text = text;
        }

        public EmberGift Gift { get; }

        /// <summary>The picture's id (Trial.Geometry.ItemArt).</summary>
        public string Id { get; }

        public string Name { get; }
        public string Text { get; }
    }

    public static class EmberItems
    {
        public static readonly IReadOnlyList<EmberItem> All = new[]
        {
            new EmberItem(EmberGift.Fire, "ember_flint", "火打ち石", "火で休むと、HPが全部戻る"),
            new EmberItem(EmberGift.FightAgain, "ember_charm", "お守り", "1回の探索で1度、負けた戦いをやり直せる"),
            new EmberItem(EmberGift.WinStamina, "ember_flask", "水筒", "戦いに勝つと戻るスタミナ " + StaminaRules.WinRecovery + " → " + StaminaRules.WinRecoveryRaised),
            new EmberItem(EmberGift.LongerStay, "ember_sundial", "日時計", "階層ボスが来る夜 " + LayerClock.UsualDays + "日目 → " + (LayerClock.UsualDays + 1) + "日目"),
            new EmberItem(EmberGift.Return, "ember_ladder", "縄ばしご", "1日に1度、行った場所へスタミナを使わずに戻れる"),
            new EmberItem(EmberGift.Treasures, "ember_map", "古い地図", "宝箱と石の祭壇の場所が、地図に出る"),
        };

        public static IEnumerable<EmberItem> HeldIn(DreamRecord dream) => All.Where(i => dream.Has(i.Gift));
    }
}
