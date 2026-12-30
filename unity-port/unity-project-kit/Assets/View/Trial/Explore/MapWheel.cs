// The mouse wheel over the map (battle-visual-v1 §2.5): away from the player brings the map near, toward them shows it whole.
// It sits on the map layer, where the wheel's event ends up from any node or from the ground between them. Owned by EX-MAP.
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Trial.Explore
{
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class MapWheel : MonoBehaviour, IScrollHandler
    {
        /// <summary>Turned: true toward the near view.</summary>
        public event Action<bool> Turned;

        public static MapWheel On(RectTransform layer)
        {
            MapWheel w = layer.GetComponent<MapWheel>();
            return w ? w : layer.gameObject.AddComponent<MapWheel>();
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (Math.Abs(eventData.scrollDelta.y) < 1e-4f) return;
            Turned?.Invoke(eventData.scrollDelta.y > 0f);
            eventData.Use();
        }
    }
}
