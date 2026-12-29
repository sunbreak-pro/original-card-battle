// The scale a moving node comes to rest at. A VectorGraphic keeps the feather it was meshed with, so a card first drawn
// at the draw pile's 0.3 kept lines 3.3 px soft once dealt. Under a node with this mark the feather leaves the node's
// own scale out, as if it already stood at 1; the scales below and above it are measured as before.
using System;
using UnityEngine;

namespace Trial.Kit
{
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class RestScale : MonoBehaviour
    {
        /// <summary>The scale from `root` down to `node` with every marked node's own scale read as 1; 0 when it cannot be read.</summary>
        internal static float Of(Transform node, Transform root)
        {
            double area = 1.0;
            for (Transform t = node; t && t != root; t = t.parent)
            {
                if (t.TryGetComponent(out RestScale _)) continue;
                Vector3 s = t.localScale;
                area *= Math.Abs((double)s.x * s.y);
            }
            return (float)Math.Sqrt(area);
        }
    }
}
