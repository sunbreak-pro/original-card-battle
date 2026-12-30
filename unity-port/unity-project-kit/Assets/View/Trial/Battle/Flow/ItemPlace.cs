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
        /// <summary>Over the end-turn plate, as wide as it, in the hollow of the altar's right half (BattleFrameArt.AltarRight).</summary>
        public const float X = L.EndTurn.X, Y = 876f, Size = 64f, Gap = 16f, Picture = 52f;

        /// <summary>The right edge of the 追撃 badge: left of the slots and clear of the hollow's edge.</summary>
        public const float FollowUpRight = X - 16f, FollowUpTop = Y + (Size - Depiction.PlayedLayout.Size) / 2f;

        public const float ArrowW = 44f, ArrowH = 36f, ArrowGap = 6f;

        /// <summary>The tip ends at the slots' right edge.</summary>
        public const float TipW = 320f, TipGap = 10f, TipX = L.EndTurn.X + L.EndTurn.W - TipW;

        public static float Left(int index) => X + index * (Size + Gap);

        /// <summary>The arrow over slot <paramref name="index"/>: back on the left, forward on the right, inside the screen's edge.</summary>
        public static float ArrowLeft(int index, int dir)
        {
            const float pairW = 2f * ArrowW + ArrowGap;
            float pair = Math.Min(L.EndTurn.X + L.EndTurn.W - pairW, Left(index) + (Size - pairW) / 2f);
            return dir < 0 ? pair : pair + ArrowW + ArrowGap;
        }

        public const float ArrowTop = Y - ArrowGap - ArrowH;
    }
}
