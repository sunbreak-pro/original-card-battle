// Where a standing picture is laid over a figure (#772).
//
// The pictures are not cut alike: most enemies' are painted down to their bottom edge, but the swordsman's has 418 px over
// the head, where his upright sword stands, and about 100 px under the soles. Scaling a whole picture to the figure's height would leave the
// swordsman a third smaller and floating, so each picture names its own head top, sole row and body centre, and the
// soles are put on the figure's feet line (Koudai-san, 2026-11-25: the margins are absorbed by the soles, not cropped
// from the picture). A picture without marks is read as head at its top, soles at its bottom, body in its middle.
using System;
using System.Collections.Generic;

namespace Trial.Battle
{
    /// <summary>A picture's rect in the figure's own box: stage px, top-left origin, y down.</summary>
    public readonly struct ArtRect
    {
        public readonly float X, Y, W, H;

        public ArtRect(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; }

        public override string ToString() => "(" + X + ", " + Y + ", " + W + ", " + H + ")";
    }

    /// <summary>A picture's head top, sole row and body centre x, in the px of the picture they were measured on.</summary>
    public readonly struct ArtMarks
    {
        public readonly float Top, Sole, CenterX;
        /// <summary>The size of the picture the marks were measured on (0 = the marks are read on any size as they are).</summary>
        public readonly float PictureW, PictureH;

        public ArtMarks(float top, float sole, float centerX, float pictureW, float pictureH)
        {
            Top = top;
            Sole = sole;
            CenterX = centerX;
            PictureW = pictureW;
            PictureH = pictureH;
        }
    }

    /// <summary>
    /// Where the body lies in a picture whose shape is not a standing human's (a beast's face is off to one side, its back is the
    /// highest thing over its feet). Points and widths in the px of the picture its ArtMarks were measured on. A point left out
    /// is read as on a standing human: L.Chest and L.Head of the height over the feet, the omen over the head's middle.
    /// </summary>
    public sealed class ArtBody
    {
        /// <summary>The part that takes up room on the floor (0 = the silhouette's).</summary>
        public float Width;
        /// <summary>Of an enemy on two cells: from its foremost foot to its hindmost, which the two are made wide enough for (BattleCamera).</summary>
        public float Span;
        /// <summary>The painted part's edges, tail and leaves included.</summary>
        public float Left, Right;
        /// <summary>The point the omen's foot stands over: the horns' top, or a free place beside the head.</summary>
        public StagePoint? Omen;
        public StagePoint? Chest, Head;
    }

    /// <summary>The square of a picture that is cut round for the enemy's icon: its middle and its side, in the px its ArtMarks were measured on.</summary>
    public readonly struct ArtFace
    {
        public readonly float X, Y, Side;

        public ArtFace(float x, float y, float side) { X = x; Y = y; Side = side; }
    }

    public static class ArtStand
    {
        // Measured on the pictures in Assets/Art/Characters/<id>/chr_<id>_idle_stand.png. Kept with the measured size
        // so a picture imported smaller (a lower max size) still stands on its soles.
        private static readonly Dictionary<string, ArtMarks> Marks = new Dictionary<string, ArtMarks>(StringComparer.Ordinal)
        {
            ["polearm_warped"] = new ArtMarks(202f, 1534f, 320f, 640f, 1536f),
            // The middle of its four feet, which stand on two cells
            ["shadow_hound"] = new ArtMarks(20f, 630f, 648f, 1308f, 630f),
            ["sprout_stag"] = new ArtMarks(8f, 900f, 360f, 719f, 907f),
            // The middle of its four hooves
            ["vine_crown_stag"] = new ArtMarks(121f, 1515f, 745f, 1656f, 1656f),
            ["mushroom_folk"] = new ArtMarks(3f, 835f, 465f, 930f, 890f),
            ["forest_slime"] = new ArtMarks(4f, 787f, 441f, 882f, 850f),
            // Its near roots spread toward the viewer, under the feet line
            ["sprout_stag_bud"] = new ArtMarks(3f, 770f, 320f, 640f, 834f),
            // It floats: the feet line lies under the picture
            ["vine_crown_stag_sprout"] = new ArtMarks(3f, 854f, 357f, 714f, 790f),
            // The foot of its stem; the near leaves and the vine on the ground reach under the feet line
            ["snare_bloom"] = new ArtMarks(2f, 1007f, 740f, 1106f, 1075f),
            // It flies: the feet line lies far under its legs
            ["great_moth"] = new ArtMarks(5f, 1242f, 560f, 1112f, 1060f),
            // The middle of the two feet, the tail left out
            ["twig_imp"] = new ArtMarks(5f, 1063f, 220f, 777f, 1084f),
            // The foot it stands on is right of its middle
            ["twig_imp_b"] = new ArtMarks(4f, 1069f, 360f, 619f, 1080f),
            // It floats: the feet line lies under its roots
            ["forest_pelter"] = new ArtMarks(5f, 1286f, 410f, 800f, 1082f),
            // Between its root and its longest strands, so that they do not hang far over the next cell
            ["forest_piper"] = new ArtMarks(5f, 1061f, 600f, 926f, 1086f),
            // The whole picture leaves room for the kick and the bolt; its middle is between the feet
            ["crossbow_hunter"] = new ArtMarks(91f, 1480f, 980f, 1560f, 1560f),
            // It has no feet: the horns' tips, the floor under its chin, and the place on its head that stands in the middle of its two
            // cells. The picture is cut at its top and right edges, which lie off the screen
            ["miasma_priest"] = new ArtMarks(465f, 929f, 189f, 1944f, 1024f),
            // The middle of its two feet; the sword and the train of its cloak reach far to both sides
            ["rust_blade_wraith"] = new ArtMarks(5f, 1171f, 562f, 1117f, 1171f),
            ["stone_palm"] = new ArtMarks(5f, 1099f, 291f, 633f, 1099f),
            // It floats: the feet line lies under the censer
            ["censer_smoke"] = new ArtMarks(5f, 1065f, 521f, 728f, 993f),
            ["shade_child"] = new ArtMarks(5f, 1103f, 429f, 950f, 1103f),
            ["swordsman"] = new ArtMarks(418f, 1434f, 524f, 1152f, 1536f),
        };

        private static readonly Dictionary<string, ArtBody> Bodies = new Dictionary<string, ArtBody>(StringComparer.Ordinal)
        {
            // The spear reaches 55 screen px over the horns: the omen stands over the horns, a little right, clear of the spear.
            ["polearm_warped"] = new ArtBody { Left = 19f, Right = 637f, Omen = new StagePoint(390f, 433f), Head = new StagePoint(300f, 520f) },
            ["shadow_hound"] = new ArtBody
            {
                Width = 540f, Span = 910f, Left = 58f, Right = 1308f, Omen = new StagePoint(600f, 20f), Chest = new StagePoint(470f, 290f), Head = new StagePoint(140f, 320f),
            },
            // Over the leaves on its back, right of the miasma that rises from the antlers
            ["sprout_stag"] = new ArtBody
            {
                Width = 540f, Left = 4f, Right = 635f, Omen = new StagePoint(430f, 8f), Chest = new StagePoint(220f, 420f), Head = new StagePoint(50f, 200f),
            },
            // The antlers end under the omens' highest place, so the omen stands over the back, behind them. Left of the face
            // it would lie on the player once the two stand close.
            ["vine_crown_stag"] = new ArtBody
            {
                Width = 720f, Span = 800f, Left = 151f, Right = 1584f, Omen = new StagePoint(870f, 590f), Chest = new StagePoint(480f, 780f), Head = new StagePoint(300f, 440f),
            },
            // Over the cap, not the staff beside it
            ["mushroom_folk"] = new ArtBody
            {
                Width = 480f, Left = 3f, Right = 767f, Omen = new StagePoint(475f, 45f), Chest = new StagePoint(470f, 480f), Head = new StagePoint(395f, 312f),
            },
            ["forest_slime"] = new ArtBody
            {
                Width = 640f, Left = 4f, Right = 858f, Omen = new StagePoint(470f, 4f), Chest = new StagePoint(451f, 531f), Head = new StagePoint(451f, 480f),
            },
            ["sprout_stag_bud"] = new ArtBody
            {
                Width = 420f, Left = 13f, Right = 587f, Omen = new StagePoint(320f, 3f), Chest = new StagePoint(320f, 330f), Head = new StagePoint(318f, 140f),
            },
            ["vine_crown_stag_sprout"] = new ArtBody
            {
                Width = 500f, Left = 48f, Right = 711f, Omen = new StagePoint(357f, 3f), Chest = new StagePoint(354f, 372f), Head = new StagePoint(354f, 250f),
            },
            // It leans on the hero's side: hits land on the flower
            ["snare_bloom"] = new ArtBody
            {
                Width = 560f, Left = 5f, Right = 1101f, Omen = new StagePoint(690f, 5f), Chest = new StagePoint(640f, 300f), Head = new StagePoint(600f, 220f),
            },
            // Over the head, in the gap between the wings
            ["great_moth"] = new ArtBody
            {
                Width = 560f, Left = 6f, Right = 1107f, Omen = new StagePoint(470f, 60f), Chest = new StagePoint(460f, 720f), Head = new StagePoint(394f, 680f),
            },
            ["twig_imp"] = new ArtBody
            {
                Width = 460f, Left = 5f, Right = 773f, Omen = new StagePoint(240f, 5f), Chest = new StagePoint(250f, 620f), Head = new StagePoint(200f, 240f),
            },
            ["forest_pelter"] = new ArtBody
            {
                Width = 640f, Left = 5f, Right = 795f, Omen = new StagePoint(450f, 5f), Chest = new StagePoint(410f, 430f), Head = new StagePoint(390f, 430f),
            },
            ["forest_piper"] = new ArtBody
            {
                Width = 620f, Left = 4f, Right = 922f, Omen = new StagePoint(490f, 5f), Chest = new StagePoint(650f, 380f), Head = new StagePoint(447f, 125f),
            },
            // Over the hood, between the horns and the quiver
            ["crossbow_hunter"] = new ArtBody
            {
                Width = 560f, Left = 482f, Right = 1250f, Omen = new StagePoint(985f, 118f), Chest = new StagePoint(950f, 520f), Head = new StagePoint(915f, 240f),
            },
            ["miasma_priest"] = new ArtBody
            {
                Width = 400f, Left = 110f, Right = 560f, Omen = new StagePoint(250f, 560f), Chest = new StagePoint(330f, 730f), Head = new StagePoint(290f, 760f),
            },
            ["rust_blade_wraith"] = new ArtBody
            {
                Width = 560f, Left = 5f, Right = 1112f, Omen = new StagePoint(520f, 5f), Chest = new StagePoint(540f, 480f), Head = new StagePoint(520f, 190f),
            },
            ["stone_palm"] = new ArtBody
            {
                Width = 560f, Left = 5f, Right = 628f, Omen = new StagePoint(375f, 5f), Chest = new StagePoint(350f, 520f), Head = new StagePoint(370f, 260f),
            },
            // Over the cloud, left of its middle where the face looks out; hits land on the face, not the cloud
            ["censer_smoke"] = new ArtBody
            {
                Width = 460f, Left = 20f, Right = 723f, Omen = new StagePoint(400f, 5f), Chest = new StagePoint(480f, 440f), Head = new StagePoint(485f, 410f),
            },
            ["shade_child"] = new ArtBody
            {
                Width = 420f, Left = 5f, Right = 945f, Omen = new StagePoint(370f, 5f), Chest = new StagePoint(430f, 520f), Head = new StagePoint(330f, 150f),
            },
            ["twig_imp_b"] = new ArtBody
            {
                Width = 460f, Left = 5f, Right = 614f, Omen = new StagePoint(260f, 4f), Chest = new StagePoint(290f, 560f), Head = new StagePoint(190f, 210f),
            },
        };

        private static readonly Dictionary<string, ArtFace> Faces = new Dictionary<string, ArtFace>(StringComparer.Ordinal)
        {
            ["polearm_warped"] = new ArtFace(300f, 515f, 240f),
            ["shadow_hound"] = new ArtFace(154f, 312f, 275f),
            ["sprout_stag"] = new ArtFace(88f, 186f, 302f),
            ["vine_crown_stag"] = new ArtFace(317f, 455f, 360f),
            ["mushroom_folk"] = new ArtFace(458f, 258f, 572f),
            ["forest_slime"] = new ArtFace(452f, 486f, 565f),
            ["sprout_stag_bud"] = new ArtFace(322f, 142f, 278f),
            ["vine_crown_stag_sprout"] = new ArtFace(362f, 375f, 395f),
            ["snare_bloom"] = new ArtFace(666f, 227f, 505f),
            ["great_moth"] = new ArtFace(433f, 642f, 428f),
            ["twig_imp"] = new ArtFace(217f, 217f, 422f),
            ["twig_imp_b"] = new ArtFace(244f, 216f, 421f),
            ["forest_pelter"] = new ArtFace(390f, 430f, 740f),
            ["forest_piper"] = new ArtFace(447f, 125f, 360f),
            ["crossbow_hunter"] = new ArtFace(950f, 245f, 290f),
            ["rust_blade_wraith"] = new ArtFace(520f, 170f, 330f),
            ["stone_palm"] = new ArtFace(320f, 560f, 620f),
            ["censer_smoke"] = new ArtFace(485f, 415f, 330f),
            ["shade_child"] = new ArtFace(345f, 150f, 300f),
            ["miasma_priest"] = new ArtFace(300f, 745f, 400f),
        };

        /// <summary>
        /// The square of `id`'s picture (`pictureW` × `pictureH` px) its icon shows, in fractions of the picture from its top left;
        /// it may reach past the edges. A picture nobody measured is read as a standing human's: the head, at its top.
        /// </summary>
        public static ArtRect FaceOf(string id, float pictureW, float pictureH)
        {
            if (!(pictureW > 0f) || !(pictureH > 0f)) return new ArtRect(0f, 0f, 1f, 1f);
            ArtMarks m = MarksOf(id, pictureW, pictureH);
            float side = HeadShare * (m.Sole - m.Top), x = m.CenterX, y = m.Top + side / 2f;
            if (id != null && Faces.TryGetValue(id, out ArtFace f) && Marks.TryGetValue(id, out ArtMarks measured))
            {
                float k = pictureW / measured.PictureW;
                side = f.Side * k;
                x = f.X * k;
                y = f.Y * k;
            }
            return new ArtRect((x - side / 2f) / pictureW, (y - side / 2f) / pictureH, side / pictureW, side / pictureH);
        }

        private const float HeadShare = 0.24f;

        /// <summary>What is known of the body in `id`'s picture, or null: then it is a standing human's.</summary>
        public static ArtBody BodyOf(string id) => id != null && Bodies.TryGetValue(id, out ArtBody body) ? body : null;

        /// <summary>Screen px per px of the measured picture for a figure `height` px tall; 0 without marks.</summary>
        public static float ScaleOf(string id, float height) =>
            id != null && Marks.TryGetValue(id, out ArtMarks m) && m.Sole > m.Top ? height / (m.Sole - m.Top) : 0f;

        /// <summary>A point of the measured picture as seen from the feet of a figure `height` px tall: px right of them, px above them.</summary>
        public static StagePoint FromFeet(string id, float height, StagePoint at)
        {
            float k = ScaleOf(id, height);
            return k > 0f ? new StagePoint((at.X - Marks[id].CenterX) * k, (Marks[id].Sole - at.Y) * k) : new StagePoint(0f, 0f);
        }

        /// <summary>The marks of `id`'s picture at `pictureW` × `pictureH` px; a picture without marks spans its whole height.</summary>
        public static ArtMarks MarksOf(string id, float pictureW, float pictureH)
        {
            if (id != null && Marks.TryGetValue(id, out ArtMarks m) && m.PictureW > 0f && m.PictureH > 0f)
            {
                float sx = pictureW / m.PictureW, sy = pictureH / m.PictureH;
                return new ArtMarks(m.Top * sy, m.Sole * sy, m.CenterX * sx, pictureW, pictureH);
            }
            return new ArtMarks(0f, pictureH, pictureW / 2f, pictureW, pictureH);
        }

        /// <summary>
        /// The rect that lays `id`'s picture (`pictureW` × `pictureH` px) over a figure `height` px tall whose feet stand at
        /// `footX` of its box: head top to soles is `height`, the soles on the box's bottom edge, the body centre on footX.
        /// The picture keeps its aspect; what lies above the head or below the soles reaches out of the box.
        /// </summary>
        public static ArtRect Place(string id, float pictureW, float pictureH, float height, float footX)
        {
            ArtMarks m = MarksOf(id, pictureW, pictureH);
            float span = m.Sole - m.Top;
            // Marks that name no body (sole at or above the head) cannot be stood on: the whole picture is the body.
            if (!(span > 0f)) m = new ArtMarks(0f, pictureH, pictureW / 2f, pictureW, pictureH);
            span = m.Sole - m.Top;
            float k = span > 0f ? height / span : 0f;
            return new ArtRect(footX - m.CenterX * k, height - m.Sole * k, pictureW * k, pictureH * k);
        }

        /// <summary>
        /// The rect of a pose's picture (`pictureW` × `pictureH` px) for a figure whose standing picture (`standingH` px tall)
        /// lies at `standing`. Both are painted at one scale with the feet in the same place from the bottom centre, so the
        /// body keeps its size and its feet when a lunge needs a wider or taller picture.
        /// </summary>
        public static ArtRect PlacePose(ArtRect standing, float standingH, float pictureW, float pictureH)
        {
            float k = standingH > 0f ? standing.H / standingH : 0f;
            float w = pictureW * k, h = pictureH * k;
            return new ArtRect(standing.X + (standing.W - w) / 2f, standing.Y + standing.H - h, w, h);
        }
    }
}
