// A place to press on the painted scene of a base (灰の夢 and 旅の拠点): a plate of stone with its picture and name, which lights with the
// place itself. An amber number on it says how many things are still to be done there, and a hover says what in a slip of paper.
using System;
using System.Globalization;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Meta
{
    internal static class PlacePin
    {
        private const float H = 60f, PadLeft = 12f, PadRight = 24f, Icon = 40f, IconGap = 8f, BadgeSize = 32f, BadgeOut = 12f;
        private const float SlipW = 460f, SlipPadX = 22f, SlipPadY = 16f, SlipGap = 10f, Edge = 20f;
        private const string BadgeCss = "box-sizing: border-box; background: #e8a84c; border-radius: 16px; box-shadow: 0 0 0 2px #1c140c;";

        /// <param name="called">The plate is the pale stone, because something waits on the place.</param>
        /// <param name="line">What the slip says, read when it opens.</param>
        public static void Lay(RectTransform parent, string word, PlaceArt art, TableBox hit, float x, float y, bool called, int left, Func<string> line, FocusScope scope, Action press, Func<bool> open)
        {
            TextStyle name = StoneArt.Display(25f, called ? StoneArt.Paper : StoneArt.Ink);
            float tw = Ocb.TextWidth(word, name), w = PadLeft + Icon + IconGap + tw + PadRight;
            RectTransform area = Ui.Div(parent, "place " + word, hit.X, hit.Y, hit.W, hit.H);
            RectTransform pin = Ui.Div(parent, "pin " + word, x - w / 2f, y - H / 2f, w, H);
            ArtPlate plate = StoneArt.LayPlate(pin, called ? StonePlate.Pale : StonePlate.Plain, w, H);
            CardPictures.Icon(pin, art, PadLeft, (H - Icon) / 2f, Icon);
            Label.Make(pin, word, name, PadLeft + Icon + IconGap, (H - name.LineHeight) / 2f, tw + 2f, name.LineHeight);
            if (left > 0)
            {
                RectTransform badge = Ui.Div(pin, "left", w + BadgeOut - BadgeSize, -BadgeOut, BadgeSize, BadgeSize);
                BoxGraphic.Make(badge, BadgeCss, 0f, 0f, BadgeSize, BadgeSize, "disc");
                string n = left.ToString(CultureInfo.InvariantCulture);
                TextStyle st = StoneArt.Number(20f, StoneArt.Paper);
                float nw = Ocb.TextWidth(n, st);
                Label.Make(badge, n, st, (BadgeSize - nw) / 2f, (BadgeSize - st.LineHeight) / 2f, nw + 2f, st.LineHeight);
            }

            RectTransform slip = null;
            void Light(bool on)
            {
                if (plate && !called) plate.Art = StoneArt.Plate(on ? StonePlate.Hot : StonePlate.Plain);
                else if (pin) UiNode.Of(pin).Filter = new ColorFilter(on ? 1.08f : 1f);
                // Not detached: this also runs while the whole scene is taken down, and its children must not change then.
                if (slip) UnityEngine.Object.Destroy(slip.gameObject);
                slip = on && parent ? Slip(parent, line(), x, y) : null;
            }
            foreach (ClickArea a in new[] { ClickArea.On(area), ClickArea.On(pin) })
            {
                a.HoverChanged += Light;
                a.Click += _ => press();
            }
            scope.Add(pin, press, Light, open);
        }

        private static RectTransform Slip(RectTransform parent, string words, float x, float y)
        {
            TextStyle st = StoneArt.Prose(20f, PackArt.PaperInk);
            float inner = Math.Min(SlipW - 2f * SlipPadX, Ocb.TextWidth(words, st) + 2f), th = Ocb.TextHeight(words, st, inner), w = inner + 2f * SlipPadX, h = th + 2f * SlipPadY;
            float top = y + H / 2f + SlipGap;
            if (top + h > MetaUtil.H - Edge) top = y - H / 2f - SlipGap - h;
            RectTransform slip = Ui.Div(parent, "slip", Mathf.Clamp(x - w / 2f, Edge, MetaUtil.W - Edge - w), top, w, h);
            PackArt.LayPaper(slip, w, h);
            Label.Make(slip, words, st, SlipPadX, SlipPadY, inner, th);
            UiNode.Of(slip).PointerEvents = PointerEvents.None;
            slip.SetAsLastSibling();
            return slip;
        }
    }
}
