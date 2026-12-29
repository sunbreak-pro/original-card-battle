// Where the prediction tag stands while a card is held (battle-visual-v1 §5.2, #1039). A unity addition: the JS leaves it on
// the frame's top edge, where a card held over a short enemy has its cost, picture and name under it.
using System;

namespace Trial.Battle
{
    public static class PredTagPlace
    {
        /// <summary>Between the tag and the held card.</summary>
        public const float Gap = 4f;

        /// <summary>The highest middle over an enemy: its omen, with the strip, still fits between OmenPlace.MinTop and the tag.</summary>
        public const float EnemyMinY = OmenPlace.MinTop + L.Omen.H + OmenPlace.StripRise + L.TagLiftGap + L.PredTagH / 2f;

        /// <summary>The highest middle over the player, who has no omen: under the 80 px header.</summary>
        public const float PlayerMinY = 80f + Gap + L.PredTagH / 2f;

        /// <summary>A card drawn onto an enemy keeps its top at or under this, so the tag always has room over it.</summary>
        public const float CardMinTop = EnemyMinY + L.PredTagH / 2f + Gap;

        /// <summary>
        /// How far the tag rises off its frame's top edge (`home`, its middle there) to stand clear over `card`. 0 where they do
        /// not meet; never past `minY`.
        /// </summary>
        public static float Rise(float home, float middleX, float width, StageBox? card, float minY)
        {
            if (!card.HasValue) return 0f;
            StageBox c = card.Value;
            const float half = L.PredTagH / 2f;
            if (middleX + width / 2f <= c.X || middleX - width / 2f >= c.X + c.W) return 0f;
            if (home + half + Gap <= c.Y || home - half >= c.Y + c.H) return 0f;
            return Math.Max(0f, home - Math.Max(minY, c.Y - Gap - half));
        }
    }
}
