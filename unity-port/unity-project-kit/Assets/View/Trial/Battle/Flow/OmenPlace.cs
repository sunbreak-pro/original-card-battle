// Where an enemy's omen stands (battle-visual-v1 §4.4, #1081): over its own head, whoever stands beside it. A unity addition:
// the JS hangs a 200 × 98 plate over the row's highest head, and over a tall enemy at a fixed y.
using System;

namespace Trial.Battle
{
    public static class OmenPlace
    {
        /// <summary>No omen stands higher: under the guide line and the stance lists' high place (y 144). A head above it has the omen across it.</summary>
        public const float MinTop = 150f;

        /// <summary>The strip under an omen, with the 6 px between them.</summary>
        public const float StripRise = 18f;

        /// <summary>The 説明パネル a hover opens: beside the omen, on the hero's side, where no figure stands under it.</summary>
        public const float DetailW = 400f, DetailGap = 12f, DetailEdge = 16f;

        /// <summary>Left of the omen; right of it where the screen leaves no room.</summary>
        public static float DetailLeft(StageBox omen)
        {
            float left = omen.X - DetailGap - DetailW;
            return left >= DetailEdge ? left : omen.X + omen.W + DetailGap;
        }

        /// <summary>
        /// Level with the omen's top, and up where its foot would reach the numbers under the feet, or where it would lie over
        /// the hero (`heroLeft` to `heroRight`, from `heroTop` down): it then ends above the hero's head.
        /// </summary>
        public static float DetailTop(StageBox omen, float height, float heroLeft, float heroRight, float heroTop)
        {
            float left = DetailLeft(omen), foot = L.PanelTop - DetailEdge;
            if (left < heroRight && left + DetailW > heroLeft) foot = Math.Min(foot, heroTop - DetailGap);
            return Math.Max(MinTop, Math.Min(omen.Y, foot - height));
        }

        /// <summary>An omen this far off its head's middle needs the ▼ to say whose it is.</summary>
        public const float TailFrom = 24f;

        /// <summary>The omen's top, its foot (the strip's, where it has one) 14 px over the head and `lift` px more.</summary>
        public static float Top(float headTop, bool strip, float lift = 0f) =>
            Math.Max(MinTop, headTop - L.Omen.OverHead - L.Omen.H - (strip ? StripRise : 0f) - lift);

        /// <summary>
        /// How far an omen over `omenOver` rises to stand clear of the prediction tag on the top edge of the frame round a figure
        /// whose highest point is `figureTop`: 0 when the whole omen already stands under the tag.
        /// </summary>
        public static float Lift(float figureTop, float omenOver, bool strip)
        {
            float tagTop = figureTop - L.MarkPad.Top - L.PredTagH / 2f;
            if (Top(omenOver, strip) >= tagTop + L.PredTagH + L.TagLiftGap) return 0f;
            // An omen over a lower point than the figure's top has that much further to go.
            float most = L.TagLift + Math.Max(0f, omenOver - figureTop);
            return Math.Max(0f, Math.Min(most, omenOver - L.Omen.OverHead - (tagTop - L.TagLiftGap)));
        }
    }
}
