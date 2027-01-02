// A place to press on the painted scene of a base (灰の夢 and 旅の拠点): its name on a plate, which lights with the place itself.
using System;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Meta
{
    internal static class PlacePin
    {
        private const string PinCss = "box-sizing: border-box; background: rgba(17,18,21,.85); border: 1px solid #8c8a82;";
        private const string HotCss = "box-sizing: border-box; background: rgba(17,18,21,.95); border: 2px solid #f4f2ea;";
        private const string CallCss = "box-sizing: border-box; background: #e8a84c; border: 1px solid #fff3d6; box-shadow: 0 0 0 4px rgba(232,168,76,.35);";

        /// <param name="called">The name stands in amber, because something waits on the place.</param>
        public static void Lay(RectTransform parent, string word, TableBox hit, float x, float y, bool called, FocusScope scope, Action press, Func<bool> open)
        {
            TextStyle name = StoneArt.Display(25f, called ? StoneArt.Paper : StoneArt.Ink);
            float tw = Ocb.TextWidth(word, name), w = tw + 36f, h = 48f;
            BoxGraphic pin = BoxGraphic.Make(parent, called ? CallCss : PinCss, x - w / 2f, y - h / 2f, w, h, "pin");
            Label.Make(pin.rectTransform, word, name, (w - tw) / 2f, (h - name.LineHeight) / 2f, tw + 2f, name.LineHeight);
            void Light(bool on) => pin.SetCss(called ? CallCss : on ? HotCss : PinCss);
            RectTransform area = Ui.Div(parent, "place " + word, hit.X, hit.Y, hit.W, hit.H);
            foreach (ClickArea a in new[] { ClickArea.On(area), ClickArea.On(pin) })
            {
                a.HoverChanged += Light;
                a.Click += _ => press();
            }
            scope.Add(pin.rectTransform, press, Light, open);
        }

        /// <summary>The line at the scene's foot.</summary>
        public static void Hint(RectTransform parent, string words)
        {
            TextStyle hint = StoneArt.Body(24f, StoneArt.Ink).WithShadows(new TextShadow(0f, 0f, 8f, Rgba.Hex(0x000000)), new TextShadow(0f, 2f, 8f, Rgba.Hex(0x000000)));
            float w = Ocb.TextWidth(words, hint) + 2f;
            Label.Make(parent, words, hint, (MetaUtil.W - w) / 2f, 1026f, w, hint.LineHeight);
        }
    }
}
