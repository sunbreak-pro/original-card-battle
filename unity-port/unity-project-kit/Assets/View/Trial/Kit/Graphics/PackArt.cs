// The leather of the explorer's pack and the slips a hover opens (Resources/Pack/, drawn by 「アイテムとボタンのアイコンを作る」 on 2027-01-02):
// the frames and the strip they are sewn to are the same in the header and in the battle.
using Trial.Geometry;
using UnityEngine;

namespace Trial.Kit
{
    public static class PackArt
    {
        public const string Folder = "Pack/";

        /// <summary>A corner of the strip's 480 x 264 px picture and of a slip's 540 x 360 px one.</summary>
        private const float StripCorner = 72f, SlipCorner = 60f;

        private const string StripCss = "background: #4a3020; border: 1px solid #8a5c34; border-radius: 12px;",
            PaperCss = "background: #d9cba6; border: 1px solid #8a6a3c; box-shadow: var(--shadow-tip);";

        private const string StoneCss = "background: var(--panel-solid); border: 1px solid var(--rule); border-radius: var(--radius-panel); box-shadow: var(--shadow-card);";

        /// <summary>The words on a slip of paper.</summary>
        public static readonly Rgba PaperInk = Rgba.Hex(0x2a1d10), PaperSub = Rgba.Hex(0x4a3620), PaperRust = Rgba.Hex(0x7a2a10);

        public static Sprite Part(string name) => ArtImage.Load(Folder + name);

        /// <summary>A frame: lit under the pointer, plain while its item can be used, else shut or empty.</summary>
        public static Sprite Slot(bool lit, bool open) => Part(lit ? "bag-slot-hot" : open ? "bag-slot" : "bag-slot-off");

        public static void LayStrip(RectTransform parent, float x, float y, float w, float h, float edge)
        {
            Sprite art = Part("bag-strip");
            if (art) ArtPlate.Make(parent, art, x, y, w, h, edge, StripCorner / 480f, name: "strip", sliceV: StripCorner / 264f);
            else BoxGraphic.Make(parent, StripCss, x, y, w, h, "strip");
        }

        /// <summary>The pack laid open: a picture drawn for its page at the size it is shown, whose grain the strip's small one would blow up.</summary>
        public static void LayBoard(RectTransform parent, float w, float h)
        {
            Sprite art = Part("bag-board");
            if (art) ArtImage.Lay(parent, art, 0f, 0f, w, h, 0f, 0f, 1f, 1f, "board");
            else LayStrip(parent, 0f, 0f, w, h, 56f);
        }

        // On a slip of one line the torn sides between the corners would be squeezed into a few px and show as a notch: the upper and
        // the lower half of the picture meet in the middle there.
        private static void LaySlip(RectTransform parent, Sprite art, float w, float h, float edge, string name)
        {
            bool low = h < 3f * edge;
            ArtPlate.Make(parent, art, 0f, 0f, w, h, low ? h / 2f : edge, SlipCorner / 540f, name: name, sliceV: low ? 0.5f : SlipCorner / 360f);
        }

        /// <summary>The ground of a slip of paper, over the whole of its box.</summary>
        public static void LayPaper(RectTransform parent, float w, float h, float edge = 24f)
        {
            Sprite art = Part("tip-paper");
            if (art) LaySlip(parent, art, w, h, edge, "paper");
            else BoxGraphic.Make(parent, PaperCss, 0f, 0f, w, h, "paper");
        }

        /// <summary>The ground of a slab of dark stone, for what is pressed and for the fight.</summary>
        public static void LayStone(RectTransform parent, float w, float h, float edge = 24f)
        {
            Sprite art = Part("tip-stone");
            if (art) LaySlip(parent, art, w, h, edge, "stone");
            else BoxGraphic.Make(parent, StoneCss, 0f, 0f, w, h, "stone");
        }
    }
}
