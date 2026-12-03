// What a UiNode writes into its RectTransform (pivot, size, anchored position, scale, z rotation) as plain floats, and
// which of those parts the RectTransform does not hold yet. UiNode.Apply runs for every channel a tween or a hand layout
// sets, most often with values that did not move, and every RectTransform write dirties the canvas (#790). The parts
// are compared bit for bit: Unity's Vector2 == lets a 1e-5 px move pass as equal, and a moved element is a different
// picture however small the move. NaN never equals anything, so a NaN part is written as it was before.
using System;

namespace Trial.Geometry
{
    /// <summary>The parts of a NodePose, one flag each.</summary>
    [Flags]
    public enum PoseParts
    {
        None = 0,
        Pivot = 1,
        Size = 2,
        Position = 4,
        Scale = 8,
        Rotation = 16,
    }

    public readonly struct NodePose
    {
        public readonly float PivotX, PivotY;
        public readonly float W, H;
        public readonly float PosX, PosY;
        public readonly float ScaleX, ScaleY, ScaleZ;
        /// <summary>localEulerAngles.z in degrees (counter-clockwise; CSS rotate is clockwise).</summary>
        public readonly float RotZ;

        public NodePose(float pivotX, float pivotY, float w, float h, float posX, float posY, float scaleX, float scaleY, float scaleZ, float rotZ)
        {
            PivotX = pivotX;
            PivotY = pivotY;
            W = w;
            H = h;
            PosX = posX;
            PosY = posY;
            ScaleX = scaleX;
            ScaleY = scaleY;
            ScaleZ = scaleZ;
            RotZ = rotZ;
        }

        /// <summary>The parts of want that held does not hold exactly (the writes Apply still has to make).</summary>
        public static PoseParts Stale(in NodePose want, in NodePose held)
        {
            PoseParts p = PoseParts.None;
            if (!(want.PivotX == held.PivotX && want.PivotY == held.PivotY)) p |= PoseParts.Pivot;
            if (!(want.W == held.W && want.H == held.H)) p |= PoseParts.Size;
            if (!(want.PosX == held.PosX && want.PosY == held.PosY)) p |= PoseParts.Position;
            if (!(want.ScaleX == held.ScaleX && want.ScaleY == held.ScaleY && want.ScaleZ == held.ScaleZ)) p |= PoseParts.Scale;
            if (!(want.RotZ == held.RotZ)) p |= PoseParts.Rotation;
            return p;
        }
    }
}
