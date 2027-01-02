// The battle's painted frame on the screen (BattleFrameArt holds the paths and the places). BattleViewEnv.Frame is null
// while a picture is missing, and every part then keeps the look it draws in code; with it, the parts set into the stone
// (the stamina, the piles, the item slots, the header) drop their own boxes, and the free ones (the stances, the
// cards, the end-turn plate) take the frame's iron. The omens and the units' numbers have no box to frame.
using System.Collections.Generic;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    public sealed class BattleFrame
    {
        /// <summary>Appended to a part's rule: its own ground and border give way to the stone (the widths stay, and so the layout).</summary>
        public const string BareCss = "background: transparent; border-color: transparent;";
        /// <summary>The same for a part that keeps its ground.</summary>
        public const string NoEdgeCss = "border-color: transparent;";

        /// <summary>The lintel: under the panels, over the field and its effects.</summary>
        private const int LintelZ = -10;
        /// <summary>The altar: over the backdrop, under the field. A long line's end cells and the feet on them lie over its corners.</summary>
        private const int AltarZ = 10;

        private readonly int _layer;
        private readonly Dictionary<string, Sprite> _art = new Dictionary<string, Sprite>();

        private BattleFrame(int layer) => _layer = layer;

        /// <summary>The frame of a layer's backdrop slot, or null while any of its pictures is missing (said once when only some are there).</summary>
        public static BattleFrame Load(int layer)
        {
            var frame = new BattleFrame(layer);
            var missing = new List<string>();
            foreach (string path in BattleFrameArt.PathsOf(layer))
            {
                Sprite art = ArtImage.Load(path);
                if (art) frame._art[path] = art;
                else missing.Add(path);
            }
            if (frame._art.Count == 0) return null;
            if (missing.Count > 0)
            {
                Debug.LogWarning("[BattleFrame] layer " + layer + " is drawn without its frame, missing: " + string.Join(", ", missing));
                return null;
            }
            frame.Card = new OcbCardSkin
            {
                Base = frame._art[BattleFrameArt.CardBase], Inlay = frame._art[BattleFrameArt.CardInlay], Cost = frame._art[BattleFrameArt.Cost],
                Outset = BattleFrameArt.CardOutset, CostOutset = BattleFrameArt.CostOutset,
            };
            return frame;
        }

        /// <summary>The cards' frame.</summary>
        public OcbCardSkin Card { get; private set; }

        public Sprite PileBack => _art[BattleFrameArt.PileBack];

        public Sprite PlateArt(FramePlate plate) => _art[BattleFrameArt.PlatePath(plate)];

        public void LayGate(RectTransform backdrop, RectTransform panels)
        {
            if (!backdrop || !panels) return;
            RectTransform altar = Ui.Div(backdrop, "ocbg-battle-altar", 0f, 0f, L.W, L.H);
            UiNode.Of(altar).Z = AltarZ;
            Lay(altar, BattleFrameArt.AltarLeftPath(_layer), BattleFrameArt.AltarLeft, false, "altar-left");
            Lay(altar, BattleFrameArt.AltarRightPath(_layer), BattleFrameArt.AltarRight, false, "altar-right");
            RectTransform lintel = Ui.Div(panels, "ocbg-battle-lintel", 0f, 0f, L.W, L.H);
            UiNode.Of(lintel).Z = LintelZ;
            Lay(lintel, BattleFrameArt.LintelPath(_layer), BattleFrameArt.LintelLeft, false, "lintel-left");
            Lay(lintel, BattleFrameArt.LintelPath(_layer), BattleFrameArt.LintelRight, true, "lintel-right");
        }

        private void Lay(RectTransform gate, string path, StageBox b, bool mirror, string name) =>
            ArtPlate.Make(gate, _art[path], b.X, b.Y, b.W, b.H, mirror: mirror, name: name);

        /// <summary>An iron plate round a w × h part, under what the part already holds.</summary>
        public ArtPlate Plate(RectTransform part, float w, float h, FramePlate plate)
        {
            const float o = BattleFrameArt.PlateOutset;
            ArtPlate p = ArtPlate.Make(part, PlateArt(plate), -o, -o, w + 2f * o, h + 2f * o, BattleFrameArt.PlateCorner, BattleFrameArt.PlateSlice);
            p.transform.SetAsFirstSibling();
            return p;
        }

        /// <summary>The plate follows its part's new size.</summary>
        public static void Fit(ArtPlate plate, float w, float h)
        {
            const float o = BattleFrameArt.PlateOutset;
            if (plate) Ui.Place(plate.rectTransform, -o, -o, w + 2f * o, h + 2f * o);
        }

        /// <summary>The end-turn plate round its w × h box, under its word.</summary>
        public ArtPlate EndTurnPlate(RectTransform part, float w, float h)
        {
            const float x = BattleFrameArt.EndTurnOutsetX, y = BattleFrameArt.EndTurnOutsetY;
            ArtPlate p = ArtPlate.Make(part, _art[BattleFrameArt.EndTurn], -x, -y, w + 2f * x, h + 2f * y);
            p.transform.SetAsFirstSibling();
            return p;
        }
    }
}
