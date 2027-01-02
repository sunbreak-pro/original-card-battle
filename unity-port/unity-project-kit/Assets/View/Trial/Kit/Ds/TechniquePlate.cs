// A technique's button (ui-design-base-v1 §6.1): the stone tells its 流派, the corners how high it is, the frame its 段 and the
// light around it its state. Three whole pictures one over another, each 216 x 70 px over a 200 x 54 button.
using System;
using Trial.Geometry;
using UnityEngine;

namespace Trial.Kit
{
    public enum StoneState
    {
        Plain,
        Lit,
        Hot,
        /// <summary>The line runs through it: the light of a chosen one around the stone it was.</summary>
        Joined,
        Chosen,
        Off,
    }

    /// <summary>The number at the right of a technique's button and the icon before it. The icon keeps its white stone on the light buttons too (ui-design-base-v1 §6.6).</summary>
    public static class TechniqueBadge
    {
        public const float Pad = 12f;
        private const float Number = 28f, Gap = 1f, Icon = 36f, NameGap = 4f;

        /// <param name="icon">A CommandIcon by name, as the pictures are called: "attack".</param>
        /// <returns>The room left for the name, from <see cref="Pad"/> on.</returns>
        public static float Lay(RectTransform el, string icon, string number, float w, float h, bool off, bool paper, float scale = 1f)
        {
            TextStyle style = StoneArt.Number(Number * scale, off ? StoneArt.Dim : ToneOf(icon, paper));
            float right = w - Pad * scale, size = Icon * scale;
            if (number.Length > 0)
            {
                float numberW = Ocb.TextWidth(number, style);
                right -= numberW;
                Label.Make(el, number, style, right, (h - style.LineHeight) / 2f, numberW + 2f, style.LineHeight);
                right -= Gap * scale;
            }
            right -= size;
            ArtImage.Lay(el, StoneArt.Part("i-" + icon + (off ? "-grey" : "")), right, (h - size) / 2f, size, size, 0f, 0f, 1f, 1f, "icon");
            return right - (NameGap + Pad) * scale;
        }

        /// <summary>A number's colour by its icon, on a dark stone or a light one.</summary>
        public static Rgba ToneOf(string icon, bool paper)
        {
            switch (icon)
            {
                case "attack": return paper ? StoneArt.PaperLoss : StoneArt.LossOnStone;
                case "guard": return paper ? StoneArt.PaperGuard : StoneArt.Guard;
                default: return paper ? StoneArt.PaperGain : StoneArt.Gain;
            }
        }
    }

    public sealed class TechniquePlate
    {
        // 8 px to spare on every side of a button 200 px wide.
        private const float Spare = 8f / 200f, OffFrame = .4f;

        // The press of each 流派, and of the techniques they share (command-battle/game/index.html: prs, psh, pir, pwa, pfi).
        private const float PressMs = 170f, ShadowMs = 200f, IronMs = 200f, WaterMs = 420f, FireMs = 300f;
        private static readonly Rgba ShadowTint = Rgba.Hex(0x9c8ee6), FireTint = Rgba.Hex(0xff8a40);

        private readonly RectTransform _el;
        private readonly string _stone, _lineage;
        private readonly int _corners;
        private readonly ArtPlate _back, _far, _plate, _light, _frame, _flare;
        private float _pressed = -1f;

        private TechniquePlate(RectTransform el, string lineage, int corners, float w, float h)
        {
            _el = el;
            _lineage = lineage;
            _corners = corners;
            _stone = "t-" + (lineage.Length > 0 ? lineage : "common") + "-" + corners;
            float spare = w * Spare;
            ArtPlate Lay(string name) => ArtPlate.Make(el, null, -spare, -spare, w + 2f * spare, h + 2f * spare, name: name);
            if (lineage == "shadow") (_back, _far) = (Lay("shade"), Lay("shade"));
            _plate = Lay("stone");
            if (lineage == "moon") _flare = Lay("flare");
            _light = Lay("light");
            _frame = Lay("frame");
        }

        public static TechniquePlate Lay(RectTransform el, string lineage, int corners, float w, float h) => new TechniquePlate(el, lineage ?? "", corners, w, h);

        /// <param name="bright">The stone of a chosen one, whatever light is around it.</param>
        public void Show(StoneState state, int rank = 0, bool bright = false)
        {
            if (!_plate) return;
            bool off = state == StoneState.Off;
            _plate.Art = StoneArt.Part(_stone + (off ? "-off" : bright || state == StoneState.Chosen ? "-on" : ""));
            string light = state == StoneState.Lit ? "lit" : state == StoneState.Hot ? "hot" : state == StoneState.Joined || state == StoneState.Chosen ? "on" : null;
            _light.Art = light == null ? null : StoneArt.Part("ring-" + _corners + "-" + light);
            _frame.Art = rank <= 0 ? null : StoneArt.Part("grow-" + _corners + "-" + rank);
            _frame.Tint = Rgba.White.WithAlpha(off ? OffFrame : 1f);
        }

        /// <summary>Whether its words stand on a light stone and are dark.</summary>
        public static bool DarkWords(string lineage, StoneState state, bool bright = false) =>
            state != StoneState.Off && (string.IsNullOrEmpty(lineage) || bright || state == StoneState.Chosen);

        /// <summary>It is pressed at <paramref name="now"/> (ms); Frame plays the rest.</summary>
        public void Press(float now)
        {
            if (!CssTime.ReducedMotion) _pressed = now;
        }

        public void Frame(float now)
        {
            if (_pressed < 0f || !_el) return;
            float length = _lineage == "shadow" ? ShadowMs : _lineage == "iron" ? IronMs : _lineage == "water" ? WaterMs : _lineage == "moon" ? FireMs : PressMs;
            float t = Mathf.Clamp01((now - _pressed) / length), left = 1f - Mathf.Sin(t * Mathf.PI / 2f);
            UiNode node = UiNode.Of(_el);
            switch (_lineage)
            {
                case "shadow":
                    Shade(_back, -22f * left, .56f * left);
                    Shade(_far, 14f * left, .31f * left);
                    break;
                case "iron":
                    float sunk = t < .35f ? t / .35f : (1f - t) / .65f;
                    node.PropTranslateY = 4f * sunk;
                    _plate.Tint = Rgba.LerpStraight(Rgba.White, new Rgba(.7f, .7f, .7f, 1f), sunk);
                    break;
                case "water":
                    node.PropTranslateY = t < .3f ? 10f * t : t < .65f ? 3f - 5f * (t - .3f) / .35f : -2f * (1f - t) / .35f;
                    break;
                case "moon":
                    _flare.Art = left > 0f ? StoneArt.Part(_stone + "-on") : null;
                    _flare.Tint = FireTint.WithAlpha(.8f * left);
                    break;
                default:
                    node.PropScale = 1f - .06f * (t < .45f ? t / .45f : (1f - t) / .55f);
                    break;
            }
            if (t >= 1f) _pressed = -1f;
        }

        private void Shade(ArtPlate shade, float x, float alpha)
        {
            shade.Art = alpha > 0f ? StoneArt.Part(_stone + "-on") : null;
            shade.Tint = ShadowTint.WithAlpha(alpha);
            UiNode.Of(shade).PropTranslateX = x;
        }
    }
}
