// The carved stone the command battle and its screens are made of: the plates, their colours and their letters (the look is
// .claude/docs/art_document/ui-design-base-v1.md's; the pictures in Resources/Trial/Command are the prototype's img/, §5 and §6 there).
using Trial.Geometry;
using UnityEngine;

namespace Trial.Kit
{
    public enum StonePlate
    {
        Plain,
        Hot,
        Lit,
        Pale,
        Off,
    }

    public static class StoneArt
    {
        public const string Folder = "Trial/Command/";

        /// <summary>The plate's corner, in px of the button and in fractions of its 528 x 168 px picture.</summary>
        private const float PlateCorner = 18f, PlateSlice = 54f / 528f, PlateSliceV = 54f / 168f;

        /// <summary>The same corner in the 636 x 720 px picture of a large board.</summary>
        private const float PanelSlice = 54f / 636f, PanelSliceV = 54f / 720f;

        public static readonly Rgba Ink = Rgba.Hex(0xecebe4), Dim = Rgba.Hex(0xaab0b2), Gold = Rgba.Hex(0xffd89a), Amber = Rgba.Hex(0xe8a84c),
            Guard = Rgba.Hex(0x86cdf0), Gain = Rgba.Hex(0xffae55), Loss = Rgba.Hex(0xff7088), Refusal = Rgba.Hex(0xff9a8c), Paper = Rgba.Hex(0x1f1a12),
            PaperDim = Rgba.Hex(0x4a2f17), PaperGuard = Rgba.Hex(0x17506b), PaperGain = Rgba.Hex(0x7d3f05), PaperLoss = Rgba.Hex(0x9c1431),
            LossOnStone = Rgba.Hex(0xff93a4);

        public static Sprite Plate(StonePlate plate) => Cut("plate", plate);

        /// <summary>A large board's stone, whose grain is not drawn out. It is only carved Plain, Hot and Pale.</summary>
        public static Sprite Panel(StonePlate plate) => Cut("panel", plate);

        private static Sprite Cut(string name, StonePlate plate) =>
            ArtImage.Load(Folder + (plate == StonePlate.Plain ? name : name + "-" + plate.ToString().ToLowerInvariant()));

        public static ArtPlate LayPlate(RectTransform parent, StonePlate plate, float w, float h, float corner = PlateCorner) =>
            ArtPlate.Make(parent, Plate(plate), 0f, 0f, w, h, corner, PlateSlice, sliceV: PlateSliceV);

        public static ArtPlate LayPanel(RectTransform parent, StonePlate plate, float w, float h, float corner) =>
            ArtPlate.Make(parent, Panel(plate), 0f, 0f, w, h, corner, PanelSlice, sliceV: PanelSliceV);

        /// <summary>A part laid whole: "slot", "slot-hot", "slot-off", "relic", "stone-wide", "mark-moon".</summary>
        public static Sprite Part(string name) => ArtImage.Load(Folder + name);

        private static readonly IconDef Shackle = new IconDef("lock", "M7 11V8a5 5 0 0 1 10 0v3", IconDef.Box24, false, 2.4f), LockBody = new IconDef("lock-body", "M4.5 10.5h15v11h-15z", IconDef.Box24, true);

        /// <summary>A place on a board of techniques that 灯の石板 has not opened yet (the prototype's .shut).</summary>
        public static RectTransform LayLocked(RectTransform parent, float x, float y, float w, float h, float icon)
        {
            RectTransform el = BoxGraphic.Make(parent, "box-sizing: border-box; background: #0e1112; border: 2px solid #3c4447; box-shadow: inset 0 2px 8px #000;", x, y, w, h, "locked").rectTransform;
            foreach (IconDef part in new[] { Shackle, LockBody })
                Ui.Place(PathGraphic.Icon(el, part, icon, Rgba.Hex(0x737d7f)).rectTransform, (w - icon) / 2f, (h - icon) / 2f);
            return el;
        }

        public static TextStyle Display(float size, Rgba color) =>
            new TextStyle { Family = Family.Carved, Weight = 800, Size = size, LineHeight = size * 1.3f, Color = color, WhiteSpace = WhiteSpace.NoWrap };

        /// <summary>Body whose lines break between phrases. For the game's own words: a '<' in it would be read as a tag.</summary>
        public static TextStyle Prose(float size, Rgba color, int weight = 400)
        {
            TextStyle s = Body(size, color, weight);
            s.AutoPhrase = true;
            return s;
        }

        public static TextStyle Body(float size, Rgba color, int weight = 400) =>
            new TextStyle { Family = Family.Body, Weight = weight, Size = size, LineHeight = size * 1.5f, Color = color };

        public static TextStyle Number(float size, Rgba color) =>
            new TextStyle { Family = Family.Body, Weight = 700, Size = size, LineHeight = size * 1.3f, Color = color, WhiteSpace = WhiteSpace.NoWrap };
    }
}
