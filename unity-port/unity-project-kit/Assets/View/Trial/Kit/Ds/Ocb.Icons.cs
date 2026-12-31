// The DS icons, the enemies' marks (vendor/ds/bundle.js:63-148). The icon paths, labels and the FILLED set live in
// Trial.Geometry's DsIcons (engine-free, parsed by the dotnet tests); the drawing is the kit's PathGraphic (icon) and
// HatchGraphic (hatch). Every icon here is `.ocb-icon`: flex: none in a flex row (NoShrink).
using System.Collections.Generic;
using Trial.Geometry;
using UnityEngine;

namespace Trial.Kit
{
    public static partial class Ocb
    {
        /// <summary>OCB.ICONS (bundle.js:64): name → 24×24 path.</summary>
        public static IReadOnlyDictionary<string, string> Icons => DsIcons.Paths;

        /// <summary>OCB.ICON_LABELS (bundle.js:102): name → what it means.</summary>
        public static IReadOnlyDictionary<string, string> IconLabels => DsIcons.Labels;

        /// <summary>FILLED (bundle.js:110): the icons drawn filled in their colour (heart, pip).</summary>
        public static IReadOnlyCollection<string> FilledIcons => DsIcons.Filled;

        // js: vendor/ds/bundle.js:113
        /// <summary>
        /// icon(name, size = 24, color = currentColor, { fill, fillOpacity, dashed, width }) as a size × size graphic at
        /// (0, 0) of parent: a filled icon (heart, pip) is its path in `color` (the options ignored); any other is
        /// stroked in `color`, `width` viewBox units (2.2) with round caps and joins, filled with `fill` at `fillOpacity`
        /// (only when a fill is given), dashed 2.4 2.4 when asked. An unknown name draws `plus`. `color` null =
        /// currentColor, which in every DS element is --ink (.ocb-root).
        /// </summary>
        public static PathGraphic Icon(RectTransform parent, string name, float size = 24f, Rgba? color = null, Rgba? fill = null,
            float? fillOpacity = null, bool dashed = false, float? width = null)
        {
            Rgba? f = fill;
            if (f.HasValue && fillOpacity.HasValue) f = f.Value.MulAlpha(fillOpacity.Value);   // fill-opacity
            float? sw = width.HasValue && (width.Value > 0f || width.Value < 0f) ? width : null;   // `opts.width || 2.2`
            PathGraphic g = PathGraphic.Icon(parent, name, size, color ?? DsTokens.Ink, f, sw, dashed);
            NoShrink(g);
            return g;
        }

        private static readonly string[] EnemyMarks = { "M12 4A8 8 0 1 1 12 20A8 8 0 1 1 12 4Z", "M12 3.5L21 19.5H3Z", "M12 2.5L21.5 12L12 21.5L2.5 12Z" };

        /// <summary>
        /// The mark of one of several enemies, 0 ● 1 ▲ 2 ◆, in body ink with a dark edge so it reads on the red cells and on the
        /// bare field alike (battle-visual-v1 §4.2). At (0, 0) of parent; flex: none.
        /// </summary>
        public static PathGraphic EnemyMark(RectTransform parent, int mark, float size)
        {
            const float edge = 2.5f;
            string d = EnemyMarks[Mathf.Clamp(mark, 0, EnemyMarks.Length - 1)];
            PathGraphic g = PathGraphic.Make(parent, 0f, 0f, size, size, "ocb-enemy-mark");
            g.ViewBox = IconDef.Box24;
            g.Add(new PathLayer(d).WithStroke(DsTokens.Ground, 2f * edge * 24f / size, Cap.Round, Join.Round));
            g.AddFill(d, DsTokens.Ink);
            NoShrink(g);
            return g;
        }
    }
}
