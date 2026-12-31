// The DS icons (vendor/ds/bundle.js:63-148) and the enemies' round faces. The icon paths, labels and the FILLED set live in
// Trial.Geometry's DsIcons (engine-free, parsed by the dotnet tests); the drawing is the kit's PathGraphic (icon) and
// HatchGraphic (hatch). Every icon here is `.ocb-icon`: flex: none in a flex row (NoShrink).
using System.Collections.Generic;
using Trial.Geometry;
using UnityEngine;

namespace Trial.Kit
{
    /// <summary>What an enemy's icon shows: its name, its picture (null: none on the shelf) and the square of it, in fractions from the top left.</summary>
    public sealed class OcbFace
    {
        public string Name = "";
        public Sprite Art;
        public RectF Crop = new RectF(0f, 0f, 1f, 1f);
    }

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

        /// <summary>The paint is made for a figure 200 px tall: at an icon's size it needs this much light to read.</summary>
        private const float FaceLight = 1.45f;

        /// <summary>
        /// An enemy's face, cut round, in a red rim with a dark one round it (battle-visual-v1 §4.2). At (0, 0) of parent, size ×
        /// size without the rims; flex: none. With no picture, the first letter of its name stands in it.
        /// </summary>
        public static RectTransform Face(RectTransform parent, OcbFace face, float size, float rim, float edge)
        {
            RectTransform el = Ui.Div(parent, "ocb-face", 0f, 0f, size, size);
            Fixed(el);
            BoxGraphic.Make(el, "border-radius: " + Num(size / 2f) + "px; background: " + FaceGround + ";", 0f, 0f, size, size, "ground");
            if (face != null && face.Art)
            {
                RectTransform lit = Ui.Div(el, "lit", 0f, 0f, size, size);
                UiNode.Of(lit).Filter = new ColorFilter(FaceLight);
                ArtFilter.On(ArtDisc.Make(lit, face.Art, 0f, 0f, size, face.Crop));
            }
            else if (face != null && !string.IsNullOrEmpty(face.Name))
            {
                TextStyle s = EdgedWord(Mathf.Round(size * 0.5f), DsTokens.Ink);
                RectTransform mid = El(el, "initial", InitialCss);
                Text(mid, face.Name.Substring(0, 1), s, "span");
                Flow(mid, InitialCss, null, size, size);
            }
            float w = size + 2f * rim;
            BoxGraphic.Make(el, "box-sizing: border-box; border-radius: " + Num(w / 2f) + "px; border: " + Num(rim) + "px solid " + CssColor.ToCss(DsTokens.ReachRed)
                + "; box-shadow: 0 0 0 " + Num(edge) + "px var(--ground);", -rim, -rim, w, w, "rim");
            return el;
        }

        private const string FaceGround = "#6a4147";
        private const string InitialCss = "display: flex; align-items: center; justify-content: center;";
    }
}
