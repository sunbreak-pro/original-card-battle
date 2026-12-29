// The consumables carried into the battle as the screen shows them (battle_core_v4 §9.2, battle-visual-v1 §4.7.1): where the slots
// stand. A Unity addition. What each says is Depiction.Bridge.ItemSlots'.
using System;
using System.Collections.Generic;
using Depiction.Bridge;

namespace Trial.Battle
{
    /// <summary>hud.items: the row of slots.</summary>
    public interface IHudItems
    {
        void SetItems(IReadOnlyList<ItemSlot> items);
    }

    public static class ItemPlace
    {
        /// <summary>Over the stamina tag, whose top is y 826 with two rows of dots. The floor starts at x 300, the hand at x 292.</summary>
        public const float X = 32f, Y = 756f, Size = 64f, Gap = 8f, Picture = 52f;

        public const float ArrowW = 44f, ArrowH = 36f, ArrowGap = 6f;

        public const float TipW = 320f, TipGap = 10f;

        public static float Left(int index) => X + index * (Size + Gap);

        /// <summary>The arrow over slot <paramref name="index"/>: back on the left, forward on the right, inside the screen's edge.</summary>
        public static float ArrowLeft(int index, int dir)
        {
            float pair = Math.Max(X, Left(index) + Size / 2f - (ArrowW + ArrowGap / 2f));
            return dir < 0 ? pair : pair + ArrowW + ArrowGap;
        }

        public const float ArrowTop = Y - ArrowGap - ArrowH;
    }
}
