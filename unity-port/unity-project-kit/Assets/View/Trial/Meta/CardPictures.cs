// The pictures of a base's cards and names (Trial.Bridge's PlaceArt), laid as each kind is shown.
using System;
using System.Collections.Generic;
using System.Globalization;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Meta
{
    internal static class CardPictures
    {
        private const float ShadeOpacity = .85f;

        public static void Icon(RectTransform parent, PlaceArt art, float x, float y, float size)
        {
            if (art.Kind == PlaceArtKind.Item) ItemPicture.Make(parent, art.Id, x, y, size);
            else if (art.Kind == PlaceArtKind.Icon) ArtImage.Lay(parent, ArtImage.Load(art.Id), x, y, size, size, 0f, 0f, 1f, 1f, "icon");
        }

        public static void Frame(RectTransform parent, float x, float y, float size, bool lit, bool open)
        {
            Sprite leather = PackArt.Slot(lit, open);
            if (leather) ArtPlate.Make(parent, leather, x, y, size, size, name: "leather");
            else BoxGraphic.Make(parent, "background: #4a3020; border: 1px solid #8a5c34; border-radius: 8px;", x, y, size, size, "leather");
        }

        /// <summary>A picture in its box: an enemy stands on the box's foot, a place of the wood fills it from the middle.</summary>
        public static void Boxed(RectTransform parent, PlaceArt art, EnemyLooks enemies, float x, float y, float w, float h, bool dark)
        {
            bool scene = art.Kind == PlaceArtKind.Scene;
            string ground = scene ? "#0d1011" : dark ? "#3a4144" : "#59636a";
            BoxGraphic.Make(parent, "box-sizing: border-box; background: " + ground + "; border: 1px solid #454d50;", x, y, w, h, "ground");
            Sprite sprite = scene ? ArtImage.Load(art.Id) : enemies.Picture?.Invoke(art.Id);
            float pad = scene ? 4f : 8f;
            if (!sprite)
            {
                if (!scene) enemies.Figure?.Invoke(parent, art.Id, new RectF(x + pad, y + pad, w - 2f * pad, h - pad - 1f), art.Kind == PlaceArtKind.Shade);
                return;
            }
            float scale = Math.Min((w - 2f * pad) / sprite.rect.width, (h - (scene ? 2f : 1f) * pad - 1f) / sprite.rect.height);
            float pw = sprite.rect.width * scale, ph = sprite.rect.height * scale;
            RawImage laid = ArtImage.Lay(parent, sprite, x + (w - pw) / 2f, scene ? y + (h - ph) / 2f : y + h - 1f - ph, pw, ph, 0f, 0f, 1f, 1f, "picture");
            if (laid && art.Kind == PlaceArtKind.Shade) laid.color = Materials.VertexColor(new Rgba(0f, 0f, 0f, ShadeOpacity));
        }

        /// <summary>The line around what the keys stand on: the plates' own lighting is a hover's too, and too faint on the pale stone.</summary>
        public static Action<bool> Ring(RectTransform el)
        {
            const float outside = 4f;
            BoxGraphic ring = null;
            return on =>
            {
                if (!el || !on && !ring) return;
                UiNode node = UiNode.Of(el);
                if (!ring) ring = BoxGraphic.Make(el, "box-sizing: border-box; border: 3px solid #e8a84c; border-radius: 10px; box-shadow: 0 0 0 2px #1c140c;", -outside, -outside, node.W + 2f * outside, node.H + 2f * outside, "ring");
                ring.gameObject.SetActive(on);
            };
        }

        private static readonly Dictionary<float, IconDef> Arrows = new Dictionary<float, IconDef>();

        /// <summary>An arrow turned <paramref name="degrees"/> from the east, clockwise.</summary>
        public static void Arrow(RectTransform parent, float degrees, float x, float y, float size, Rgba ink)
        {
            if (!Arrows.TryGetValue(degrees, out IconDef arrow))
            {
                double a = degrees * Math.PI / 180.0;
                string At(float u, float v) => (12.0 + u * Math.Cos(a) - v * Math.Sin(a)).ToString("0.###", CultureInfo.InvariantCulture) + " " + (12.0 + u * Math.Sin(a) + v * Math.Cos(a)).ToString("0.###", CultureInfo.InvariantCulture);
                arrow = new IconDef("arrow", "M" + At(-8f, 0f) + "L" + At(8f, 0f) + "M" + At(2f, -6f) + "L" + At(8f, 0f) + "L" + At(2f, 6f), IconDef.Box24, false);
                Arrows.Add(degrees, arrow);
            }
            Ui.Place(PathGraphic.Icon(parent, arrow, size, ink).rectTransform, x, y);
        }

        private static readonly IconDef Check = new IconDef("check", "M5 13l5 5L19 7", IconDef.Box24, false, 3f);

        public static void Tick(RectTransform parent, float x, float y, float size, Rgba ink) => Ui.Place(PathGraphic.Icon(parent, Check, size, ink).rectTransform, x, y);

        private static readonly IconDef Full = new IconDef("diamond", "M12 3L21 12L12 21L3 12Z", IconDef.Box24, true), Empty = new IconDef("diamond-empty", "M12 4L20 12L12 20L4 12Z", IconDef.Box24, false);
        private const float DiamondStep = 19f, DiamondSize = 18f;

        /// <summary>A row of diamonds about <paramref name="middle"/>, or the two numbers where they would be wider than <paramref name="room"/>.</summary>
        public static void Diamonds(RectTransform parent, int full, int of, float middle, float y, float room, Rgba lit, Rgba ink)
        {
            if (of * DiamondStep > room)
            {
                string n = full.ToString(CultureInfo.InvariantCulture) + "/" + of.ToString(CultureInfo.InvariantCulture);
                TextStyle st = StoneArt.Number(18f, ink);
                float w = Ocb.TextWidth(n, st);
                Label.Make(parent, n, st, middle - w / 2f, y + (DiamondSize - st.LineHeight) / 2f, w + 2f, st.LineHeight);
                return;
            }
            for (int i = 0; i < of; i++)
                Ui.Place(PathGraphic.Icon(parent, i < full ? Full : Empty, DiamondSize, i < full ? lit : ink).rectTransform, middle - of * DiamondStep / 2f + i * DiamondStep, y);
        }

        /// <summary>A name about <paramref name="middle"/>, smaller where it is wider than <paramref name="room"/>.</summary>
        public static void Centred(RectTransform parent, string words, TextStyle style, float middle, float y, float room)
        {
            float w = Ocb.TextWidth(words, style);
            if (w > room)
            {
                style = style.WithSize(style.Size * room / w, style.LineHeight);
                w = room;
            }
            Label.Make(parent, words, style, middle - w / 2f, y, w + 2f, style.LineHeight);
        }
    }
}
