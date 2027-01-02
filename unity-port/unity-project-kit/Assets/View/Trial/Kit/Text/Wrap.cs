// text-wrap: balance, which TMP has no rule for (kit.md §4.9, §6 gaps): the narrowest width that keeps the line count
// (Chrome balances up to 6 lines), applied as side margins so the box itself keeps its width and alignment.
using System;
using TMPro;
using UnityEngine;

namespace Trial.Kit
{
    public static class Wrap
    {
        /// <summary>Chrome balances blocks of at most this many lines.</summary>
        public const int BalanceMaxLines = 6;

        /// <summary>
        /// text-wrap: balance on a wrapped label: finds the narrowest wrap width that keeps the line count and moves
        /// the free room into the margins (right for left-aligned text, left for right-aligned, both for centred).
        /// </summary>
        public static void Balance(TMP_Text t)
        {
            if (!t || string.IsNullOrEmpty(t.text)) return;
            if (t.textWrappingMode == TextWrappingModes.NoWrap || t.textWrappingMode == TextWrappingModes.PreserveWhitespaceNoWrap) return;
            Vector4 m = t.margin;
            float top = m.y, bottom = m.w;
            LabelState st = t.GetComponent<LabelState>();
            float baseRight = st ? st.MarginRight : 0f; // the trailing letter-spacing (Label)
            float full = t.rectTransform.rect.width;
            if (full <= 0f) return;
            // Counted without the clamp: TMP counts only the lines it shows, so a clamped text seemed to fit any width.
            int clamp = t.maxVisibleLines;
            TextOverflowModes overflow = t.overflowMode;
            t.maxVisibleLines = 99999;
            t.overflowMode = TextOverflowModes.Overflow;
            int lines = LinesAt(t, full, top, bottom, baseRight);
            if (lines <= 1 || lines > BalanceMaxLines || lines > clamp)
            {
                t.maxVisibleLines = clamp;
                t.overflowMode = overflow;
                t.margin = new Vector4(0f, top, baseRight, bottom);
                t.ForceMeshUpdate(true, true);
                return;
            }
            float lo = full / lines * 0.5f, hi = full;
            for (int i = 0; i < 14 && hi - lo > 0.25f; i++)
            {
                float mid = (lo + hi) * 0.5f;
                if (LinesAt(t, mid, top, bottom, baseRight) <= lines) hi = mid; else lo = mid;
            }
            t.maxVisibleLines = clamp;
            t.overflowMode = overflow;
            float extra = Math.Max(0f, full - hi);
            switch (t.horizontalAlignment)
            {
                case HorizontalAlignmentOptions.Right: t.margin = new Vector4(extra, top, baseRight, bottom); break;
                case HorizontalAlignmentOptions.Center: t.margin = new Vector4(extra * 0.5f, top, baseRight + extra * 0.5f, bottom); break;
                default: t.margin = new Vector4(0f, top, baseRight + extra, bottom); break;
            }
            t.ForceMeshUpdate(true, true);
        }

        private static int LinesAt(TMP_Text t, float width, float top, float bottom, float baseRight)
        {
            float full = t.rectTransform.rect.width;
            t.margin = new Vector4(0f, top, baseRight + Math.Max(0f, full - width), bottom);
            t.ForceMeshUpdate(true, true);
            return t.textInfo.lineCount;
        }
    }
}
