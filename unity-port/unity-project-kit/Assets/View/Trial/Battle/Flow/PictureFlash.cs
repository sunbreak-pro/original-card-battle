// How a struck figure's painted picture flashes (#772). The JS fades one flat colour off its silhouette; over a dark painting
// the same fade is a grey veil for most of its time and the body looks see-through. So the flat colour is gone by the time the
// flash is a third left, and the paint itself, lit up, carries the rest.
using System;

namespace Trial.Battle
{
    public static class PictureFlash
    {
        private const float GoneAt = 0.35f, WholeAt = 0.8f, Cover = 0.9f, Lift = 1.8f;

        /// <summary>The flat colour's opacity while `flash` (1 at the blow, 0 when over) is left.</summary>
        public static float Fill(float flash)
        {
            float t = Math.Max(0f, Math.Min(1f, (flash - GoneAt) / (WholeAt - GoneAt)));
            return Cover * t * t * (3f - 2f * t);
        }

        /// <summary>The paint's brightness.</summary>
        public static float Bright(float flash) => 1f + Lift * Math.Max(0f, Math.Min(1f, flash));
    }
}
