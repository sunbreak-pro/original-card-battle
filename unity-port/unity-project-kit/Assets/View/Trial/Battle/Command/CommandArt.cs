// The carved pictures of the command battle's board (Resources/Trial/Command; made from the prototype's img/, whose sources are
// .claude/docs/art_document/ui-design-base-v1.md §5 and §6).
using Depiction;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Battle
{
    public enum StonePlate
    {
        Plain,
        Hot,
        Lit,
        Pale,
        Off,
    }

    public enum IconInk
    {
        Color,
        Grey,
        Paper,
    }

    public static class CommandArt
    {
        private const string Folder = "Trial/Command/";

        /// <summary>The plate's corner, in px of the button and in fractions of its 528 x 168 px picture.</summary>
        private const float PlateCorner = 18f, PlateSlice = 54f / 528f, PlateSliceV = 54f / 168f;

        public static readonly Rgba Ink = Rgba.Hex(0xecebe4), Dim = Rgba.Hex(0xaab0b2), Gold = Rgba.Hex(0xffd89a), Amber = Rgba.Hex(0xe8a84c),
            Guard = Rgba.Hex(0x86cdf0), Gain = Rgba.Hex(0xffae55), Loss = Rgba.Hex(0xff7088), Refusal = Rgba.Hex(0xff9a8c), Paper = Rgba.Hex(0x1f1a12),
            PaperGuard = Rgba.Hex(0x17506b), PaperGain = Rgba.Hex(0x7d3f05), PaperLoss = Rgba.Hex(0x9c1431);

        public static Sprite Plate(StonePlate plate) =>
            ArtImage.Load(Folder + (plate == StonePlate.Plain ? "plate" : "plate-" + plate.ToString().ToLowerInvariant()));

        public static ArtPlate LayPlate(RectTransform parent, StonePlate plate, float w, float h, float corner = PlateCorner)
        {
            return ArtPlate.Make(parent, Plate(plate), 0f, 0f, w, h, corner, PlateSlice, sliceV: PlateSliceV);
        }

        // The fittings reach past the button on every side: 216 x 70 px over its 200 x 54.
        private const float RankSpare = 8f;

        /// <summary>The metal a technique's 段 (1〜3) puts on its button. From the second it covers the rim, so what the rim says is on the metal too.</summary>
        public static Sprite Rank(int rank, StonePlate plate) =>
            rank <= 0 ? null : ArtImage.Load(Folder + "rank-" + rank + (rank > 1 && plate == StonePlate.Hot ? "-hot" : rank > 1 && plate == StonePlate.Lit ? "-lit" : ""));

        public static ArtPlate LayRank(RectTransform parent, float w, float h) =>
            ArtPlate.Make(parent, null, -RankSpare, -RankSpare, w + 2f * RankSpare, h + 2f * RankSpare, name: "rank");

        /// <summary>A part laid whole: "slot", "slot-hot", "slot-off", "relic".</summary>
        public static Sprite Part(string name) => ArtImage.Load(Folder + name);

        public static Sprite Icon(CommandIcon icon, IconInk ink) =>
            ArtImage.Load(Folder + "i-" + icon.ToString().ToLowerInvariant() + (ink == IconInk.Color ? "" : "-" + ink.ToString().ToLowerInvariant()));

        public static RawImage LayIcon(RectTransform parent, CommandIcon icon, IconInk ink, float x, float y, float size) =>
            ArtImage.Lay(parent, Icon(icon, ink), x, y, size, size, 0f, 0f, 1f, 1f, "icon");

        public static TextStyle Display(float size, Rgba color) =>
            new TextStyle { Family = Family.Carved, Weight = 800, Size = size, LineHeight = size * 1.3f, Color = color, WhiteSpace = WhiteSpace.NoWrap };

        public static TextStyle Body(float size, Rgba color, int weight = 400) =>
            new TextStyle { Family = Family.Body, Weight = weight, Size = size, LineHeight = size * 1.5f, Color = color };

        public static TextStyle Number(float size, Rgba color) =>
            new TextStyle { Family = Family.Body, Weight = 700, Size = size, LineHeight = size * 1.3f, Color = color, WhiteSpace = WhiteSpace.NoWrap };
    }
}
