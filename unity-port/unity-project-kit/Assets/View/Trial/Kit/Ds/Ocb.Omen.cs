// The enemy's omen as it stands on the picture (battle-visual-v1 §4.4, #1081): a solid icon and a white number, each with a
// dark edge of its own, and no panel. The DS's plate (vendor/ds/bundle.js:300-338) had one, and with it a kind word, a hit mark
// and a corner swatch; what each of those said is now in the shape, the grey struck look and the strip under it. The edged
// pieces are the number panels' too (§4.5).
using System.Collections.Generic;
using Trial.Geometry;
using UnityEngine;

namespace Trial.Kit
{
    /// <summary>What an omen draws. Every part may be missing: an enemy the journal has not read shows its icon alone.</summary>
    public sealed class OcbOmenData
    {
        /// <summary>The kind's icon and colour (Ocb.OmenKindOf); null draws none.</summary>
        public string Icon;
        public Rgba Color = DsTokens.Ink;
        public string Value;
        /// <summary>The statuses it puts on, drawn beside the icon in place of a number.</summary>
        public List<string> StatusIcons = new List<string>();
        /// <summary>Statuses with no icon (a boss's own), by name.</summary>
        public List<string> StatusWords = new List<string>();
        /// <summary>It will not reach: grey, unfilled and struck through.</summary>
        public bool Miss;
        /// <summary>The next action's size, beside the coming one.</summary>
        public bool Small;
        /// <summary>A white and phosphor light round it: the enemy is acting on it, or it has just changed.</summary>
        public bool Lit;
    }

    public static partial class Ocb
    {
        /// <summary>The coming action: icon, number, status icons, the gap between them; and the next one's.</summary>
        public const float OmenIconPx = 60f, OmenValuePx = 52f, OmenStatusPx = 32f, OmenGapPx = 6f, OmenNextIconPx = 34f, OmenNextValuePx = 28f, OmenNextStatusPx = 22f;

        /// <summary>The strip under an omen: the way its enemy's stripes run on the floor.</summary>
        public const float OmenStripW = 72f, OmenStripH = 12f;

        private const string OmenRowCss = "display: flex; align-items: center;";
        private static readonly Rgba MissInk = Rgba.Bytes(152, 160, 178), MissLine = Rgba.Bytes(201, 206, 219);
        private static readonly Rgba EdgeShade = Rgba.Black.WithAlpha(0.45f);

        /// <summary>The sword as a blade with a body: the DS's is an outline whose blade is too thin to fill.</summary>
        private const string SolidSword = "M21 3l-1.4 4.6-9.6 9.6-3.2-3.2 9.6-9.6zM4.4 12.8l6.8 6.8M7.8 16.2L3.8 20.2";
        /// <summary>An action that changed: a turning arrow (the DS has none).</summary>
        private const string SwapPath = "M20 12a8 8 0 11-2.4-5.7M20 3v4.6h-4.6";
        private const float SolidStroke = 2.6f;
        private static readonly HashSet<string> Solid = new HashSet<string> { "sword", "shield", "bleed", "star", "flag", "heart" };

        /// <summary>
        /// An icon that reads with no panel under it: its path `edge` px wider in the ground colour below it. `solid` fills the
        /// shapes that have a body; the open ones (an arrow, 休み) stay strokes.
        /// </summary>
        public static PathGraphic EdgedIcon(RectTransform parent, string name, float size, Rgba color, float edge, bool solid = true, bool dashed = false, bool lit = false)
        {
            bool fill = solid && Solid.Contains(name ?? "");
            string d = name == "swap" ? SwapPath : fill && name == "sword" ? SolidSword : DsIcons.Get(name).D;
            PathGraphic g = PathGraphic.Make(parent, 0f, 0f, size, size, "icon " + name);
            g.ViewBox = IconDef.Box24;
            float under = SolidStroke + 2f * edge * 24f / size;
            if (lit) g.Add(new PathLayer(d).WithStroke(DsTokens.Phosphor, under, Cap.Round, Join.Round).WithShadow(0f, 0f, 10f, DsTokens.Phosphor));
            g.Add(new PathLayer(d).WithStroke(DsTokens.Ground, under, Cap.Round, Join.Round).WithShadow(0f, 3f, 4f, EdgeShade));
            if (fill) g.AddFill(d, color);
            g.AddStroke(d, color, SolidStroke, Cap.Round, Join.Round, dashed ? new[] { IconDef.DashOn, IconDef.DashOff + 1f } : null);
            NoShrink(g);
            return g;
        }

        /// <summary>A number that reads with no panel under it: 700 mono on a line as tall as itself, `edge` px of the ground colour round it.</summary>
        public static TextStyle EdgedNumber(float px, float edge, Rgba color) =>
            TextOf("font: 700 " + Num(px) + "px/" + Num(px) + "px var(--font-mono); font-variant-numeric: tabular-nums; white-space: nowrap;")
                .WithColor(color).WithOutline(edge, DsTokens.Ground);

        /// <summary>Words that read with no panel under them. The spacing keeps one character's edge off the next one's strokes.</summary>
        public static TextStyle EdgedWord(float px, Rgba color) =>
            TextOf("font: 700 " + Num(px) + "px/" + Num(px + 8f) + "px var(--font-body); letter-spacing: .06em; white-space: nowrap;")
                .WithColor(color).WithOutline(2.5f, DsTokens.Ground);

        /// <summary>The omen's row at (0, 0) of parent, as wide as what it holds and as tall as its icon.</summary>
        public static OcbElement Omen(RectTransform parent, OcbOmenData d)
        {
            float icon = d.Small ? OmenNextIconPx : OmenIconPx, value = d.Small ? OmenNextValuePx : OmenValuePx, status = d.Small ? OmenNextStatusPx : OmenStatusPx;
            float edge = d.Small ? 2.5f : 4f, statusEdge = d.Small ? 2f : 2.5f;
            string css = OmenRowCss + "gap: " + Num(OmenGapPx) + "px;";
            OcbElement row = Make<OcbElement>(parent, "ocb-omen", css);
            if (!string.IsNullOrEmpty(d.Icon)) EdgedIcon(row.Root, d.Icon, icon, d.Miss ? MissInk : d.Color, edge, !d.Miss, lit: d.Lit);
            foreach (string s in d.StatusIcons) EdgedIcon(row.Root, s, status, d.Miss ? MissInk : DsTokens.Ink, statusEdge, !d.Miss);
            foreach (string w in d.StatusWords) Text(row.Root, w, EdgedWord(d.Small ? 16f : 22f, d.Miss ? MissInk : DsTokens.Ink), "word");
            TMPro.TextMeshProUGUI b = null;
            if (!string.IsNullOrEmpty(d.Value)) b = Text(row.Root, d.Value, EdgedNumber(value, edge, d.Miss ? MissInk : DsTokens.Ink), "b");
            Flow(row.Root, css, null, null, icon);
            // Made after the row is laid out: the glow is the number's sibling and would take a place in it.
            if (b != null && d.Lit) TextGlow.For(b, new[] { new TextShadow(0f, 0f, 18f, DsTokens.Phosphor) });
            if (d.Miss) StrikeThrough(row);
            return row;
        }

        private static void StrikeThrough(OcbElement row)
        {
            const float over = 8f, h = 4f, edge = 2.5f;
            RectTransform line = El(row.Root, "strike", "background: " + CssColor.ToCss(MissLine) + "; border-radius: 2px; box-shadow: 0 0 0 " + Num(edge) + "px var(--ground);");
            Absolute(line);
            UiNode n = UiNode.Of(line);
            n.Place(-over, (row.H - h) * 0.5f, row.W + 2f * over, h);
            n.SetStyleTransform(rot: -14f);
        }

        /// <summary>The strip at (0, 0) of parent: red stripes at `angle`, as its enemy's cells on the floor have them.</summary>
        public static OcbElement OmenStrip(RectTransform parent, float angle)
        {
            const float border = 2f;
            OcbElement el = Make<OcbElement>(parent, "ocb-omen-strip", "width: " + Num(OmenStripW) + "px; height: " + Num(OmenStripH)
                + "px; border: " + Num(border) + "px solid var(--reach-red); border-radius: 3px; background: rgba(16,20,29,.85); box-shadow: 0 0 0 2px var(--ground);");
            HatchGraphic hatch = Hatch(el.Root, border, border, OmenStripW - 2f * border, OmenStripH - 2f * border, angle, 6f, null, 2.5f);
            hatch.ClipRect = new RectF(0f, 0f, OmenStripW - 2f * border, OmenStripH - 2f * border);
            hatch.ClipRadius = 1f;
            return el;
        }
    }
}
