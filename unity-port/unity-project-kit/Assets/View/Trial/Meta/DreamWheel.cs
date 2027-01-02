using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Trial.Meta
{
    /// <summary>The wheel over 灯の石板: one turn moves one band, however many notches it sends.</summary>
    [AddComponentMenu("")]
    public sealed class DreamWheel : MonoBehaviour, IScrollHandler
    {
        private const float RestS = .7f;
        private float _last = -RestS;

        /// <summary>Turned: +1 to the band above, −1 to the one below.</summary>
        public event Action<int> Turned;

        public void OnScroll(PointerEventData eventData)
        {
            float y = eventData.scrollDelta.y;
            if (y == 0f || Time.unscaledTime - _last < RestS) return;
            _last = Time.unscaledTime;
            Turned?.Invoke(y > 0f ? 1 : -1);
        }
    }
}
