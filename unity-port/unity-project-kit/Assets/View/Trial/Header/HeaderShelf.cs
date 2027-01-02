// What every screen's band shows besides its own: the pack with the items at hand, and how much in the journal is new. The
// router knows both (HeaderShelf.Use), so a screen says nothing of them, and a band asks again whenever it is shown anew or the
// router says they changed. Without a router (the dev boots) no pack stands.
using System;
using System.Collections.Generic;
using Trial.Bridge;
using UnityEngine;

namespace Trial.Header
{
    public sealed class HeaderShelfState
    {
        public IReadOnlyList<PackSlot> Items;
        public int News;
    }

    public static class HeaderShelf
    {
        private static Func<HeaderScreen, HeaderShelfState> _read;
        private static Action _openPack;

        internal static event Action Changed;

        /// <param name="read">What stands on the band of a screen now.</param>
        /// <param name="openPack">Opens the pack's page over a screen that does not open it itself (HeaderActions.OnPack).</param>
        public static void Use(Func<HeaderScreen, HeaderShelfState> read, Action openPack)
        {
            _read = read;
            _openPack = openPack;
            Refresh();
        }

        public static void Refresh() => Changed?.Invoke();

        internal static void OpenPack() => _openPack?.Invoke();

        internal static void Fill(HeaderContent content)
        {
            HeaderShelfState state = _read?.Invoke(content.Screen);
            if (state == null) return;
            content.Items = state.Items;
            content.News = state.News;
            if (!content.Pack.Shown) content.Pack = HeaderButtonState.Ready;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            _read = null;
            _openPack = null;
            Changed = null;
        }
    }
}
