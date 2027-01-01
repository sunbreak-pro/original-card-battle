// The carved icons of the command battle's board (the stones are StoneArt's and TechniquePlate's).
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
        public static Sprite Icon(CommandIcon icon, IconInk ink) =>
            StoneArt.Part("i-" + icon.ToString().ToLowerInvariant() + (ink == IconInk.Color ? "" : "-" + ink.ToString().ToLowerInvariant()));

        public static RawImage LayIcon(RectTransform parent, CommandIcon icon, IconInk ink, float x, float y, float size) =>
            ArtImage.Lay(parent, Icon(icon, ink), x, y, size, size, 0f, 0f, 1f, 1f, "icon");
    }
}
