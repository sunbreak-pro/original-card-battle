// 灰の夢 (CAMP_FACILITIES_DESIGN.md §7): the plain of ash with the fire, the ring of swords, 灯の石板, the shades in the mist and
// the buildings the 火種 opened. A place pressed opens its card, the stone its own screen (StoneView). What stands where, the
// words and what a button does are Trial.Bridge's DreamTable; what the explorer may do is DreamStay's.
using System;
using System.Collections.Generic;
using System.Linq;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Header;
using Trial.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Meta
{
    public sealed class DreamScene : IScene
    {
        private const string PinCss = "box-sizing: border-box; background: rgba(17,18,21,.85); border: 1px solid #8c8a82;";
        private const string PinHotCss = "box-sizing: border-box; background: rgba(17,18,21,.95); border: 2px solid #f4f2ea;";
        private const string PinCallCss = "box-sizing: border-box; background: #e8a84c; border: 1px solid #fff3d6; box-shadow: 0 0 0 4px rgba(232,168,76,.35);";

        private readonly DreamCtx _ctx;
        private readonly DreamStay _stay;
        private readonly MetaSound _sound;
        private readonly RectTransform _root, _plain, _over;
        private readonly SceneClock _clock;
        private readonly HeaderBar _header;
        private readonly FocusScope _scope;
        private readonly Styler _fade;
        private readonly Action _popKeys;
        private readonly List<UiNode> _breathing = new List<UiNode>();
        private DreamCardView _card;
        private StoneView _stone;
        private bool _alive = true, _busy;

        private DreamScene(RectTransform host, DreamCtx ctx)
        {
            _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
            _stay = ctx.Stay ?? throw new ArgumentNullException(nameof(ctx.Stay));
            _sound = MetaUtil.SoundOf(ctx);
            _root = MetaUtil.SceneRoot(host, "dream");
            _clock = MetaUtil.SceneClock((dt, now) => Breathe(now), ctx.Stage);
            _scope = Focus.PushScope("dream");
            _plain = Ui.Div(_root, "ocbg-meta-dream-plain", 0f, 0f, MetaUtil.W, MetaUtil.H);
            _over = Ui.Div(_root, "ocbg-meta-dream-over", 0f, 0f, MetaUtil.W, MetaUtil.H);
            _header = HeaderBar.Create(_root, HeaderContent.ForDream(_stay), new HeaderActions { OnTechniques = OpenTechniques, OnJournal = OpenJournal, OnSettings = OpenSettings });
            Draw();
            _fade = Styler.Of(MetaStyle.Fade(_root), o: 1f);
            _clock.Tween(_fade, "o", 0f, 900f, Ease.Out).Forget();
            _popKeys = KeyStack.Push(OnKey);
        }

        public static IScene Mount(RectTransform host, DreamCtx ctx) => new DreamScene(host, ctx);

        // ================================================================================ the plain

        private void Draw()
        {
            _scope.Clear();
            Ui.Clear(_plain);
            _breathing.Clear();
            _header.SetHp(_stay.Hp, _stay.MaxHp);
            _header.SetStamina(_stay.Stamina, _stay.MaxStamina);
            _header.SetLight(HeaderBand.LightOf(_stay.Dream));
            foreach (Focusable f in _header.Focusables) _scope.Add(f);

            BoxGraphic.Make(_plain, "background: #0b0c0e;", 0f, 0f, MetaUtil.W, MetaUtil.H, "ground");
            IReadOnlyList<DreamPicture> pictures = DreamTable.Pictures(_stay);
            foreach (DreamPicture p in pictures)
            {
                if (p.Name == DreamTable.GlowingSword) LayShade();
                RawImage laid = ArtImage.Lay(_plain, ArtImage.Load("Hub/" + p.Name), p.Box.X, p.Box.Y, p.Box.W, p.Box.H, 0f, 0f, 1f, 1f, p.Name);
                if (laid && p.Breathes) _breathing.Add(UiNode.Of(laid));
            }
            if (pictures.All(p => p.Name != DreamTable.GlowingSword)) LayShade();
            TableBox h = DreamTable.Hero;
            GradientGraphic.Css(_plain, "radial-gradient(closest-side, rgba(0,0,0,.65), rgba(0,0,0,0))", h.X - 60f, h.Bottom - 32f, h.W + 120f, 64f, ellipse: true, name: "foot");
            RawImage hero = ArtImage.Lay(_plain, ArtImage.Load("Hub/hero"), h.X, h.Y, h.W, h.H, 0f, 0f, 1f, 1f, "hero");
            if (hero) hero.color = Materials.VertexColor(new Rgba(DreamTable.HeroBrightness, DreamTable.HeroBrightness, DreamTable.HeroBrightness, 1f));
            BoxGraphic.Make(_plain, "background: linear-gradient(180deg, rgba(0,0,0,.55) 0%, rgba(0,0,0,0) 14%, rgba(0,0,0,0) 80%, rgba(0,0,0,.6) 100%);", 0f, 0f, MetaUtil.W, MetaUtil.H, "dusk");

            DreamSpot? called = DreamTable.Called(_stay);
            foreach (DreamPlace place in DreamTable.Places(_stay.Dream)) DrawPlace(place, place.Spot == called);

            TextStyle hint = StoneArt.Body(24f, StoneArt.Ink).WithShadows(new TextShadow(0f, 0f, 8f, Rgba.Hex(0x000000)), new TextShadow(0f, 2f, 8f, Rgba.Hex(0x000000)));
            string words = DreamTable.HintOf(_stay);
            float w = Ocb.TextWidth(words, hint) + 2f;
            Label.Make(_plain, words, hint, (MetaUtil.W - w) / 2f, 1026f, w, hint.LineHeight);
        }

        // Between the stone's lights and the swords, as the pictures are ordered.
        private void LayShade()
        {
            string id = DreamTable.ShadeOf(_stay);
            Sprite art = id == null ? null : _ctx.EnemyPicture?.Invoke(id);
            if (!art) return;
            float w = DreamTable.ShadeH * art.rect.width / art.rect.height;
            RawImage laid = ArtImage.Lay(_plain, art, DreamTable.ShadeX - w / 2f, DreamTable.ShadeY - DreamTable.ShadeH, w, DreamTable.ShadeH, 0f, 0f, 1f, 1f, "shade");
            if (!laid) return;
            laid.color = Materials.VertexColor(new Rgba(0f, 0f, 0f, DreamTable.ShadeOpacity));
            _breathing.Add(UiNode.Of(laid));
        }

        private void Breathe(double now)
        {
            if (_clock == null || _clock.Reduced) return;
            float o = .84f + .16f * Mathf.Sin((float)(now / 2600.0 * 2.0 * Math.PI));
            foreach (UiNode n in _breathing) if (n) n.Opacity = o;
        }

        private void DrawPlace(DreamPlace place, bool called)
        {
            TextStyle name = StoneArt.Display(25f, called ? StoneArt.Paper : StoneArt.Ink);
            float tw = Ocb.TextWidth(place.Name, name), w = tw + 36f, h = 48f;
            BoxGraphic pin = BoxGraphic.Make(_plain, called ? PinCallCss : PinCss, place.PinX - w / 2f, place.PinY - h / 2f, w, h, "pin");
            Label.Make(pin.rectTransform, place.Name, name, (w - tw) / 2f, (h - name.LineHeight) / 2f, tw + 2f, name.LineHeight);
            void Light(bool on) => pin.SetCss(called ? PinCallCss : on ? PinHotCss : PinCss);
            void Press() => Open(place.Spot);
            RectTransform hit = Ui.Div(_plain, "place " + place.Spot, place.Hit.X, place.Hit.Y, place.Hit.W, place.Hit.H);
            foreach (ClickArea area in new[] { ClickArea.On(hit), ClickArea.On(pin) })
            {
                area.HoverChanged += Light;
                area.Click += _ => Press();
            }
            _scope.Add(pin.rectTransform, Press, Light, () => _card == null && _stone == null);
        }

        // ================================================================================ the cards

        private void Open(DreamSpot spot)
        {
            if (_busy || _card != null || _stone != null) return;
            DreamCard card = DreamTable.CardOf(spot, _stay, _ctx.Supplies?.Invoke());
            if (card == null) OpenStone();
            else Show(spot, card);
        }

        private void Show(DreamSpot spot, DreamCard card)
        {
            _sound.Play("uiClick");
            CloseCard();
            _card = new DreamCardView(_over, card, _clock, _sound, (button, chosen) => Pressed(spot, button, chosen), CloseCard);
        }

        private void CloseCard()
        {
            _card?.Destroy();
            _card = null;
        }

        private void Pressed(DreamSpot spot, DreamButton button, IReadOnlyList<string> chosen)
        {
            if (_busy || !_alive) return;
            button.Act?.Invoke(chosen);
            _sound.Play(button.Act != null || button.Main ? "uiConfirm" : "uiClick");
            CloseCard();
            if (button.Act != null) Draw();
            switch (button.Go)
            {
                case DreamGo.Again: Open(spot); break;
                case DreamGo.Swords:
                    Show(DreamSpot.Swords, _stay.Keepable.Count > 0 ? DreamTable.Keep(_stay) : DreamTable.CardOf(DreamSpot.Swords, _stay));
                    break;
                case DreamGo.Stone: Open(DreamSpot.Stone); break;
                case DreamGo.Journal: OpenJournal(); break;
                case DreamGo.Table: Leave(_ctx.OnTable); break;
                case DreamGo.Practice: Leave(() => _ctx.OnPractice?.Invoke(chosen[0])); break;
                case DreamGo.Wake: Leave(_ctx.OnWake); break;
            }
        }

        private void OpenStone()
        {
            _sound.Play("uiClick");
            _stone = new StoneView(_over, _stay, _clock, _sound, () => _header.SetHp(_stay.Hp, _stay.MaxHp), () => _header.SetStamina(_stay.Stamina, _stay.MaxStamina), () => _header.SetLight(HeaderBand.LightOf(_stay.Dream)), () =>
            {
                _stone?.Destroy();
                _stone = null;
                Draw();
            });
        }

        // ================================================================================ ways out

        private void Leave(Action then)
        {
            if (then == null) return;
            _busy = true;
            _clock.Tween(_fade, "o", 1f, 700f, Ease.In).Then(() => { if (_alive) then(); }).Forget();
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
            if (_busy || _card != null || _stone != null) return false;
            switch (e.Key)
            {
                case "Escape":
                    if (!e.Repeat) OpenSettings();
                    return true;
                case "j":
                case "J":
                    if (!e.Repeat) OpenJournal();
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
            _stone?.Destroy();
            _stone = null;
            _popKeys?.Invoke();
            _scope.Dispose();
            _clock.Stop();
            _header.Destroy();
            Ui.Remove(_root);
        }
    }
}
