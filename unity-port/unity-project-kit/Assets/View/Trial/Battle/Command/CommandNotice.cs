// The name of a technique or a chain as it goes off, and the broken tablet a chain is found on: its letters kindle one after
// another, and the order it was drawn in stands under it (2026-12-31 こうだいさん: 「割れた石板」).
using System;
using System.Collections.Generic;
using Depiction;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    public sealed class CommandNotice
    {
        private const float NameY = 214f, NameMs = 750f;
        private const float TabletW = 1300f, TabletH = 520f, TabletY = 190f, KindleMs = 500f, LetterMs = 80f, StayMs = 1500f, OutMs = 320f;

        private readonly BattleViewEnv _env;
        private RectTransform _name, _tablet;

        public CommandNotice(BattleViewEnv env)
        {
            _env = env;
        }

        /// <param name="tier">0 for a technique; a chain's tier is written larger and gold.</param>
        public void Name(string text, int tier)
        {
            if (_name) Ui.Remove(_name);
            TextStyle st = CommandArt.Display(tier > 0 ? 64f + 8f * tier : 42f, tier > 0 ? CommandArt.Gold : CommandArt.Ink, 800)
                .WithShadows(new TextShadow(0f, 2f, 10f, Rgba.Hex(0x000000)), new TextShadow(0f, 0f, 4f, Rgba.Hex(0x000000)));
            float w = Ocb.TextWidth(text, st);
            RectTransform el = Label.Make(_env.Layer.Float, text, st, (L.W - w) / 2f, NameY, w + 4f, st.LineHeight).rectTransform;
            _name = el;
            UiNode node = UiNode.Of(el).SetOrigin(.5f, .5f);
            node.PointerEvents = PointerEvents.None;
            _env.Clock.Run(NameMs, Ease.Linear, t =>
            {
                if (!node) return;
                node.PropScale = 1f + .25f * Math.Max(0f, 1f - t * 6f);
                node.Opacity = t > .7f ? (1f - t) / .3f : 1f;
            }).Then(() => { if (el) Ui.Remove(el); }).Forget();
        }

        public Promise Found(DepictionEvent ev)
        {
            if (_name) Ui.Remove(_name);
            if (_tablet) Ui.Remove(_tablet);
            string tier = ev.ChainTier == 4 ? "神技" : ev.ChainTier == 3 ? "秘技" : ev.ChainTier == 2 ? "奥義" : "派生技";
            RectTransform el = Ui.Div(_env.Layer.Float, "command-found", (L.W - TabletW) / 2f, TabletY, TabletW, TabletH);
            _tablet = el;
            UiNode root = UiNode.Of(el);
            root.PointerEvents = PointerEvents.None;
            ArtImage.Lay(el, CommandArt.Part("relic"), 0f, 0f, TabletW, TabletH, 0f, 0f, 1f, 1f, "tablet");
            Centered(el, tier + "を見つけた", CommandArt.Display(30f, CommandArt.Ink), 118f);
            Centered(el, ev.ChainParts, CommandArt.Display(28f, CommandArt.Dim), 352f);

            TextStyle cold = CommandArt.Display(100f, Rgba.Hex(0x0c0f10), 800), hot = cold.WithColor(CommandArt.Gold)
                .WithShadows(new TextShadow(0f, 0f, 18f, Rgba.Hex(0xe8a84c)));
            float x = (TabletW - Ocb.TextWidth(ev.Title, cold)) / 2f;
            var letters = new List<UiNode>();
            foreach (char c in ev.Title)
            {
                string s = c.ToString();
                float w = Ocb.TextWidth(s, cold);
                Label.Make(el, s, cold, x, 185f, w + 4f, cold.LineHeight);
                UiNode lit = UiNode.Of(Label.Make(el, s, hot, x, 185f, w + 4f, cold.LineHeight).rectTransform);
                lit.Opacity = 0f;
                letters.Add(lit);
                x += w;
            }
            _env.Audio.Play("win");
            float kindled = KindleMs + LetterMs * letters.Count, all = kindled + StayMs + OutMs;
            return _env.Clock.Run(all, Ease.Linear, t =>
            {
                if (!root) return;
                float ms = t * all;
                for (int i = 0; i < letters.Count; i++) letters[i].Opacity = Mathf.Clamp01((ms - 120f - i * LetterMs) / KindleMs);
                root.Opacity = ms < 120f ? ms / 120f : Mathf.Clamp01((all - ms) / OutMs);
            }).Then(() => { if (el) Ui.Remove(el); });
        }

        private static void Centered(RectTransform el, string text, TextStyle st, float y)
        {
            float w = Ocb.TextWidth(text, st);
            Label.Make(el, text, st, (TabletW - w) / 2f, y, w + 4f, st.LineHeight);
        }

        public void Destroy()
        {
            if (_name) Ui.Remove(_name);
            if (_tablet) Ui.Remove(_tablet);
        }
    }
}
