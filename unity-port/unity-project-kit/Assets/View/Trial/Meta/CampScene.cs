// 旅の拠点 (CAMP_FACILITIES_DESIGN.md §7.9): one painted scene with its fire and the places to press. What stands where, the words and what a
// button does are Trial.Bridge's CampTable; what the explorer may do is CampStay's.
using System;
using System.Collections.Generic;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Header;
using Trial.Kit;
using UnityEngine;

namespace Trial.Meta
{
    public sealed class CampScene : IScene
    {
        private readonly CampCtx _ctx;
        private readonly CampStay _stay;
        private readonly MetaSound _sound;
        private readonly RectTransform _root, _view, _over;
        private readonly SceneClock _clock;
        private readonly HeaderBar _header;
        private readonly FocusScope _scope;
        private readonly Styler _fade;
        private readonly FlameSheet _flame;
        private readonly Action _popKeys;
        private DreamCardView _card;
        private CampPackView _pack;
        private RectTransform _pins;
        private bool _alive = true, _busy;

        private CampScene(RectTransform host, CampCtx ctx)
        {
            _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
            _stay = ctx.Stay ?? throw new ArgumentNullException(nameof(ctx.Stay));
            _sound = MetaUtil.SoundOf(ctx);
            _root = MetaUtil.SceneRoot(host, "camp");
            _clock = MetaUtil.SceneClock((dt, now) => Burn((float)dt), ctx.Stage);
            _scope = Focus.PushScope("camp");
            _view = Ui.Div(_root, "ocbg-meta-camp", 0f, 0f, MetaUtil.W, MetaUtil.H);
            _over = Ui.Div(_root, "ocbg-meta-camp-over", 0f, 0f, MetaUtil.W, MetaUtil.H);
            _header = HeaderBar.Create(_root, HeaderContent.ForCamp(_stay), new HeaderActions { OnMap = GoDown, OnTechniques = OpenTechniques, OnJournal = OpenJournal, OnSettings = OpenSettings });

            BoxGraphic.Make(_view, "background: #0b0c0e;", 0f, 0f, MetaUtil.W, MetaUtil.H, "ground");
            ArtImage.Lay(_view, ArtImage.Load("Hub/" + CampTable.Picture(_stay)), 0f, 0f, MetaUtil.W, MetaUtil.H, 0f, 0f, 1f, 1f, "camp");
            TableBox fire = CampTable.Flame(_stay);
            _flame = new FlameSheet(_view, fire.X, fire.Y, fire.W, fire.H);
            BoxGraphic.Make(_view, "background: linear-gradient(180deg, rgba(0,0,0,.45) 0%, rgba(0,0,0,0) 14%, rgba(0,0,0,0) 82%, rgba(0,0,0,.6) 100%);", 0f, 0f, MetaUtil.W, MetaUtil.H, "dusk");
            DrawPins();

            _fade = Styler.Of(MetaStyle.Fade(_root), o: 1f);
            _clock.Tween(_fade, "o", 0f, 700f, Ease.Out).Forget();
            _popKeys = KeyStack.Push(OnKey);
        }

        public static IScene Mount(RectTransform host, CampCtx ctx) => new CampScene(host, ctx);

        private void Burn(float dtMs)
        {
            if (_clock != null && !_clock.Reduced) _flame?.Step(dtMs);
        }

        // ================================================================================ the cards

        private void DrawPins()
        {
            _scope.Clear();
            foreach (Focusable f in _header.Focusables) _scope.Add(f);
            if (_pins) Ui.Remove(_pins);
            _pins = Ui.Div(_view, "pins", 0f, 0f, MetaUtil.W, MetaUtil.H);
            foreach (CampPlace place in CampTable.Places(_stay))
                PlacePin.Lay(_pins, place.Name, place.Art, place.Hit, place.PinX, place.PinY, false, CampTable.LeftAt(place.Spot, _stay), () => CampTable.LineOf(place.Spot, _stay), _scope, () => Open(place.Spot), () => Free);
        }

        /// <summary>The places' names stand back while a card is read; closing it draws them anew, with what is left to do.</summary>
        private void HidePins() => UiNode.Of(_pins).Visible = false;

        private bool Free => _card == null && _pack == null;

        private void Open(CampSpot spot)
        {
            if (_busy || !Free) return;
            DreamCard card = CampTable.CardOf(spot, _stay);
            if (card != null) Show(spot, card);
            else if (spot == CampSpot.Supplies) OpenCrate();
            else GoDown();
        }

        private void Show(CampSpot spot, DreamCard card)
        {
            _sound.Play("uiClick");
            _card = new DreamCardView(_over, card, _ctx.EnemyPicture, _clock, _sound, (button, chosen) => Pressed(spot, button, chosen), CloseCard);
            HidePins();
        }

        private void OpenCrate()
        {
            _sound.Play("uiClick");
            _pack = new CampPackView(_over, new CampPack(_stay), _clock, _sound, () =>
            {
                _ctx.OnChange?.Invoke();
                CloseCard();
                _header.SetStamina(_stay.Stamina, _stay.MaxStamina);
            }, CloseCard);
            HidePins();
        }

        private void CloseCard()
        {
            _card?.Destroy();
            _card = null;
            _pack?.Destroy();
            _pack = null;
            if (_alive) DrawPins();
        }

        private void Pressed(CampSpot spot, DreamButton button, IReadOnlyList<string> chosen)
        {
            if (_busy || !_alive) return;
            button.Act?.Invoke(chosen);
            _sound.Play(button.Act != null || button.Main ? "uiConfirm" : "uiClick");
            CloseCard();
            if (button.Act != null) _ctx.OnChange?.Invoke();
            if (button.Then != null)
            {
                Show(spot, button.Then());
                return;
            }
            switch (button.Go)
            {
                case DreamGo.Again: Open(spot); break;
                case DreamGo.Journal: OpenJournal(); break;
            }
        }

        // ================================================================================ ways out

        private void Leave(Action then)
        {
            if (then == null) return;
            _busy = true;
            _clock.Tween(_fade, "o", 1f, 400f, Ease.In).Then(() => { if (_alive) then(); }).Forget();
        }

        private void GoDown()
        {
            if (_busy) return;
            _sound.Play("uiConfirm");
            Leave(_ctx.OnDown);
        }

        private void OpenTechniques()
        {
            if (_busy || _ctx.OnTechniques == null) return;
            _sound.Play("uiClick");
            Leave(_ctx.OnTechniques);
        }

        private void OpenJournal()
        {
            if (!_busy) _ctx.OnJournal?.Invoke();
        }

        private void OpenSettings()
        {
            if (_busy || _ctx.OnSettings == null) return;
            _sound.Play("uiClick");
            _ctx.OnSettings();
        }

        private bool OnKey(KeyEvent e)
        {
            if (_busy || !Free) return false;
            switch (e.Key)
            {
                case "Escape":
                case "m":
                case "M":
                    if (!e.Repeat) GoDown();
                    return true;
                case "j":
                case "J":
                    if (!e.Repeat) OpenJournal();
                    return true;
                case "i":
                case "I":
                    if (!e.Repeat) HeaderShelf.OpenPack();
                    return true;
                case "t":
                case "T":
                    if (!e.Repeat) OpenTechniques();
                    return true;
                default: return false;
            }
        }

        public void Refresh()
        {
        }

        public void Destroy()
        {
            _alive = false;
            CloseCard();
            _popKeys?.Invoke();
            _scope.Dispose();
            _clock.Stop();
            _header.Destroy();
            Ui.Remove(_root);
        }
    }
}
