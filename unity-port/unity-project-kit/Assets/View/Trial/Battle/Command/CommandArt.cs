// The pictures only the command battle's board carries: the metal of a technique's 段 and the carved icons (the plates are StoneArt's).
using Depiction;
using Trial.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Battle
{
    public enum IconInk
    {
        Color,
        Grey,
        Paper,
    }

    public static class CommandArt
    {
        // The fittings reach past the button on every side: 216 x 70 px over its 200 x 54.
        private const float RankSpare = 8f;

        /// <summary>The metal a technique's 段 (1〜3) puts on its button. From the second it covers the rim, so what the rim says is on the metal too.</summary>
        public static Sprite Rank(int rank, StonePlate plate) =>
            rank <= 0 ? null : StoneArt.Part("rank-" + rank + (rank > 1 && plate == StonePlate.Hot ? "-hot" : rank > 1 && plate == StonePlate.Lit ? "-lit" : ""));

        public static ArtPlate LayRank(RectTransform parent, float w, float h) =>
            ArtPlate.Make(parent, null, -RankSpare, -RankSpare, w + 2f * RankSpare, h + 2f * RankSpare, name: "rank");

        public static Sprite Icon(CommandIcon icon, IconInk ink) =>
            StoneArt.Part("i-" + icon.ToString().ToLowerInvariant() + (ink == IconInk.Color ? "" : "-" + ink.ToString().ToLowerInvariant()));

        public static RawImage LayIcon(RectTransform parent, CommandIcon icon, IconInk ink, float x, float y, float size) =>
            ArtImage.Lay(parent, Icon(icon, ink), x, y, size, size, 0f, 0f, 1f, 1f, "icon");
    }
}
