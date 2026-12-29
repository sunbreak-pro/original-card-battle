// The battle's painted frame 「封印の門」 (battle-visual-v1 §4.13): one gate of stone and iron round the screen, whose stone and
// ornament are the layer's and whose shape and places are the same on every layer. Here are the pictures' Resources paths
// and where they lie in stage px; Trial.Battle.BattleFrame loads and lays them. A unity addition: the JS has no frame.
//
// The frame is all or nothing: while a picture of the layer or a shared one is missing, the battle draws as before.
using System.Collections.Generic;
using Backdrop;

namespace Trial.Battle
{
    /// <summary>The iron plate's groove: whose part it is, or its state.</summary>
    public enum FramePlate { Steel, Amber, Violet, Crimson, Phosphor }

    public static class BattleFrameArt
    {
        /// <summary>The folder under Resources.</summary>
        public const string Prefix = "BattleFrame/";

        public const string EndTurn = Prefix + "endturn", Cost = Prefix + "cost", PileBack = Prefix + "pile-back",
            CardBase = Prefix + "card-base", CardInlay = Prefix + "card-inlay";

        /// <summary>The altar's halves, 960 × 360: the screen's bottom corners, the hand's space open between them.</summary>
        public static readonly StageBox AltarLeft = new StageBox(0f, 720f, 960f, 360f), AltarRight = new StageBox(960f, 720f, 960f, 360f);

        /// <summary>The lintel's halves over the header (the right one mirrored). They share the edge at x 960: over one another their soft shadows would draw a dark line there.</summary>
        public static readonly StageBox LintelLeft = new StageBox(0f, -10f, 960f, 200f), LintelRight = new StageBox(960f, -10f, 960f, 200f);

        /// <summary>A plate reaches this far outside its part's box; its corner in px, and as a fraction of the picture.</summary>
        public const float PlateOutset = 6f, PlateCorner = 22f, PlateSlice = 88f / 384f;

        /// <summary>The card's frame outside the 216 × 304 face, and the ring round the 44 px cost circle.</summary>
        public const float CardOutset = 8f, CostOutset = 8f;

        /// <summary>The end-turn plate outside its 224 × 72 box.</summary>
        public const float EndTurnOutsetX = 8f, EndTurnOutsetY = 6f;

        /// <summary>An empty stance slot: its plate is there, a little faint; any fainter and it is lost on layer 2, the brightest place.</summary>
        public const float EmptySlotAlpha = 0.85f;

        public static bool HasSlot(int layer) => BackdropArt.HasSlot(layer);

        public static string AltarLeftPath(int layer) => LayerPath(layer, "altar-left");
        public static string AltarRightPath(int layer) => LayerPath(layer, "altar-right");
        public static string LintelPath(int layer) => LayerPath(layer, "lintel");

        private static string LayerPath(int layer, string part) => HasSlot(layer) ? Prefix + "layer-" + layer + "-" + part : null;

        public static string PlatePath(FramePlate plate)
        {
            switch (plate)
            {
                case FramePlate.Amber: return Prefix + "plate-amber";
                case FramePlate.Violet: return Prefix + "plate-violet";
                case FramePlate.Crimson: return Prefix + "plate-crimson";
                case FramePlate.Phosphor: return Prefix + "plate-phosphor";
                default: return Prefix + "plate-steel";
            }
        }

        /// <summary>Every picture the frame of a layer needs; empty for what is not a layer.</summary>
        public static IReadOnlyList<string> PathsOf(int layer)
        {
            var paths = new List<string>();
            if (!HasSlot(layer)) return paths;
            paths.Add(AltarLeftPath(layer));
            paths.Add(AltarRightPath(layer));
            paths.Add(LintelPath(layer));
            foreach (FramePlate p in new[] { FramePlate.Steel, FramePlate.Amber, FramePlate.Violet, FramePlate.Crimson, FramePlate.Phosphor })
                paths.Add(PlatePath(p));
            paths.AddRange(new[] { EndTurn, Cost, PileBack, CardBase, CardInlay });
            return paths;
        }

        /// <summary>A number panel's groove: a beaten one loses its colour, the focus and an elite come before the side.</summary>
        public static FramePlate PanelPlate(bool foe, bool elite, bool focus, bool down) =>
            down ? FramePlate.Steel : focus ? FramePlate.Amber : elite ? FramePlate.Phosphor : foe ? FramePlate.Violet : FramePlate.Amber;

        /// <summary>A stance slot's groove: an empty one is bare iron.</summary>
        public static FramePlate StancePlate(bool foe, bool empty) => empty ? FramePlate.Steel : foe ? FramePlate.Violet : FramePlate.Crimson;
    }
}
