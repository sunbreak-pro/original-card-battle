// ExploreScene — the map opened from a battle's header band, only to read (battle-visual-v1 §4.12). It is this scene's own
// map, so what it shows cannot drift from the exploration's, with everything that acts left out: no step, no item, no card
// over the map, no other screen, no save and no change of the ambience. It opens on the whole map; the near view is a press
// away. The session waits on the battle all the while, so it refuses a step by itself; this file only takes the input.
using System;
using Trial.Kit;
using UnityEngine;

namespace Trial.Explore
{
    public sealed partial class ExploreScene
    {
        public static IOverlay MountReading(RectTransform host, ExploreSceneCtx ctx)
        {
            if (ctx?.Reading?.Header == null) throw new ArgumentException("ctx.Reading needs its header", nameof(ctx));
            return new ReadingOverlay((ExploreScene)Mount(host, ctx));
        }

        private bool Reading => Ctx.Reading != null;

        /// <summary>The map can be looked over: it takes steps, or it is up only to be read.</summary>
        private bool Readable => Screen != null && (Reading || Screen.MapIsLive);

        private void StartReading()
        {
            BoxGraphic.On(Root).raycastTarget = true; // no press falls through to the battle
            // A battle opened without the press on the entry leaves the session waiting for it: the map would offer 「戦闘を始める」.
            Session.StartEntryBattle();
            EndLifeBtn.Click += CloseReading;
            PopKeys = KeysWithFocus(OnReadingKey);
            HintOverride = ExploreText.ReadingHint;
            Render();
            CssAnimator.Play(Root, ExploreStyle.OvShadeAnim);
        }

        /// <summary>Every key stays here, but Shift and the like, which the battle knows to say nothing.</summary>
        private bool OnReadingKey(KeyEvent e)
        {
            if (!Alive || Screen == null) return false;
            if (e.CtrlKey || e.MetaKey || e.AltKey) return false;
            switch (e.Key.Length == 1 ? e.Key.ToLowerInvariant() : e.Key)
            {
                case "m":
                case "Escape":
                    if (!e.Repeat) CloseReading();
                    return true;
                case "z":
                    if (!e.Repeat) SetNear(!Near);
                    return true;
                case "ArrowLeft": MoveSelection(-1, 0); return true;
                case "ArrowRight": MoveSelection(1, 0); return true;
                case "ArrowUp": MoveSelection(0, -1); return true;
                case "ArrowDown": MoveSelection(0, 1); return true;
                case "Tab": Focus.MoveTab(e.ShiftKey); return true;
                default: return true;
            }
        }

        private void CloseReading()
        {
            if (!Alive) return;
            Sfx("uiClick");
            Ctx.Reading.OnClose?.Invoke();
        }

        private sealed class ReadingOverlay : IOverlay
        {
            private readonly ExploreScene _scene;

            public ReadingOverlay(ExploreScene scene) => _scene = scene;

            public void Close() => _scene.CloseReading();

            public void Destroy() => _scene.Destroy();

            public void Refresh() => _scene.Render();
        }
    }
}
