// What lies open over a screen from one of its header's buttons (the journal, the settings, the owned cards). The overlay
// says so itself, whoever opened it, and the band of the screen under it lights that button and closes it from there.
using System;
using Trial.Bridge;
using UnityEngine;

namespace Trial.Header
{
    public static class HeaderOpen
    {
        private static Action _close;

        /// <summary>The button of the overlay that is open; null: none is.</summary>
        public static HeaderButtonKind? Kind { get; private set; }

        internal static event Action Changed;

        public static void Opened(HeaderButtonKind kind, Action close)
        {
            Kind = kind;
            _close = close;
            Changed?.Invoke();
        }

        /// <summary>The overlay that called <see cref="Opened"/> with <paramref name="close"/> is gone; another one opened since stays.</summary>
        public static void Gone(Action close)
        {
            if (!Equals(_close, close)) return;
            Kind = null;
            _close = null;
            Changed?.Invoke();
        }

        internal static void Close() => _close?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Kind = null;
            _close = null;
            Changed = null;
        }
    }
}
