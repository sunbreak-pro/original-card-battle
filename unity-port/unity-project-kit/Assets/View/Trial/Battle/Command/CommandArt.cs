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
    }

    /// <summary>An icon keeps its white stone on the light buttons too (ui-design-base-v1 §6.6).</summary>
    public static class CommandArt
    {
        public static string NameOf(CommandIcon icon) => icon.ToString().ToLowerInvariant();

        public static Sprite Icon(CommandIcon icon, IconInk ink) =>
            StoneArt.Part("i-" + NameOf(icon) + (ink == IconInk.Color ? "" : "-" + ink.ToString().ToLowerInvariant()));

        public static RawImage LayIcon(RectTransform parent, CommandIcon icon, IconInk ink, float x, float y, float size) =>
            ArtImage.Lay(parent, Icon(icon, ink), x, y, size, size, 0f, 0f, 1f, 1f, "icon");
    }
}
