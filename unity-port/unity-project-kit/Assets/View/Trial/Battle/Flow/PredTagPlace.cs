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

        /// <summary>The tag's middle with no card over it: on its frame's top edge, but a tall enemy's edge is up in the header.</summary>
        public static float Home(float frameTop) => Math.Max(PlayerMinY, frameTop);

        /// <summary>A card drawn onto an enemy keeps its top at or under this, so the tag always has room over it.</summary>
        public const float CardMinTop = EnemyMinY + L.PredTagH / 2f + Gap;

        /// <summary>
        /// The top a card drawn onto an enemy keeps at or under. An omen the tag does not push up (beside a tall enemy's head,
        /// under the tag on its frame's top edge at `tagY`) would be behind the card, so a card across it stands under it: the
        /// whole way from OmenEase px of overlap, so that sliding past the omen does not jump the card.
        /// </summary>
        public static float CardTop(float tagY, StageBox? omen, float cardX, float cardHalfW)
        {
            if (!omen.HasValue) return CardMinTop;
            StageBox o = omen.Value;
            if (o.Y < tagY + L.PredTagH / 2f) return CardMinTop;
            float across = Math.Min(cardX + cardHalfW, o.X + o.W) - Math.Max(cardX - cardHalfW, o.X);
            float share = Math.Max(0f, Math.Min(1f, across / OmenEase));
            return CardMinTop + Math.Max(0f, o.Y + o.H + Gap - CardMinTop) * share;
        }

        private const float OmenEase = 40f;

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
