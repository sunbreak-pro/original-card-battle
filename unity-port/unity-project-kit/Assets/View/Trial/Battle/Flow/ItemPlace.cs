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

    /// <summary>One screen's row of slots: over the end-turn plate, and the tip that ends at the plate's right edge.</summary>
    public sealed class ItemPlace
    {
        /// <summary>As wide as the plate, in the hollow of the altar's right half (BattleFrameArt.AltarRight).</summary>
        public static readonly ItemPlace CardBattle = new ItemPlace(L.EndTurn.X, 876f, 64f, 16f, 52f, L.EndTurn.X + L.EndTurn.W);

        public static readonly ItemPlace CommandBattle = new ItemPlace(CommandLayout.ItemX, CommandLayout.ItemY, CommandLayout.ItemSize,
            CommandLayout.ItemStep - CommandLayout.ItemSize, 50f, CommandLayout.ItemX + 2f * CommandLayout.ItemStep + CommandLayout.ItemSize);

        /// <summary>The right edge of the 追撃 badge: left of the slots and clear of the hollow's edge.</summary>
        public static readonly float FollowUpRight = CardBattle.X - 16f, FollowUpTop = CardBattle.Y + (CardBattle.Size - Depiction.PlayedLayout.Size) / 2f;

        public const float ArrowW = 44f, ArrowH = 36f, ArrowGap = 6f;
        /// <summary>The leather strip under the frames reaches this far past them.</summary>
        public const float StripPad = 9f;
        public const float TipW = 320f, TipGap = 10f;

        public readonly float X, Y, Size, Gap, Picture;
        private readonly float _right;

        private ItemPlace(float x, float y, float size, float gap, float picture, float right)
        {
            (X, Y, Size, Gap, Picture, _right) = (x, y, size, gap, picture, right);
        }

        public float TipX => _right - TipW;

        public float Left(int index) => X + index * (Size + Gap);

        /// <summary>The arrow over slot <paramref name="index"/>: back on the left, forward on the right, inside the plate's edge.</summary>
        public float ArrowLeft(int index, int dir)
        {
            const float pairW = 2f * ArrowW + ArrowGap;
            float pair = Math.Min(_right - pairW, Left(index) + (Size - pairW) / 2f);
            return dir < 0 ? pair : pair + ArrowW + ArrowGap;
        }

        public float ArrowTop => Y - ArrowGap - ArrowH;
    }
}
