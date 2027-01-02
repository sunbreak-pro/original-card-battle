// The name of a technique or a chain as it goes off, and the broken tablet a chain is found on: its letters kindle one after
// another, and the order it was drawn in stands under it (2026-12-31 こうだいさん: 「割れた石板」).
using System;
using System.Collections.Generic;
using Depiction;
using Depiction.Bridge;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    public sealed class CommandNotice
    {
        private const float NameY = 214f, NameMs = 750f;
        private const float TabletW = 1300f, TabletH = 520f, TabletY = 190f, KindleMs = 500f, LetterMs = 80f, OutMs = 320f, NameH = 185f, MarkSize = 84f, MarkGap = 24f;

        private const string NextWord = "次へ";

        private readonly BattleViewEnv _env;
        private RectTransform _name, _tablet, _next;
        private Action _popKeys;

        public CommandNotice(BattleViewEnv env)
        {
            _env = env;
        }

        /// <param name="tier">0 for a technique; a chain's tier is written larger and gold.</param>
        /// <param name="under">What it must stand below: the row of the traced names, when that is shown.</param>
        public void Name(string text, int tier, float under)
        {
            if (_name) Ui.Remove(_name);
            TextStyle st = StoneArt.Display(tier > 0 ? 64f + 8f * tier : 42f, tier > 0 ? StoneArt.Gold : StoneArt.Ink)
                .WithShadows(new TextShadow(0f, 2f, 10f, Rgba.Hex(0x000000)), new TextShadow(0f, 0f, 4f, Rgba.Hex(0x000000)));
            float w = Ocb.TextWidth(text, st);
            RectTransform el = Label.Make(_env.Layer.Float, text, st, (L.W - w) / 2f, Math.Max(NameY, under + 4f), w + 4f, st.LineHeight).rectTransform;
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

        /// <summary>
        /// The tablet stays until 「次へ」, Space or Enter; pressed while the letters still kindle, they are all lit first
        /// (command_battle_v1 §5.2, §5.3).
        /// </summary>
        public async Promise Found(DepictionEvent ev)
        {
            if (_name) Ui.Remove(_name);
            TakeDown();
            string tier = ev.ChainTier == 4 ? "神技" : ev.ChainTier == 3 ? "秘技" : ev.ChainTier == 2 ? "奥義" : "派生技";
            RectTransform el = Ui.Div(_env.Layer.Float, "command-found", (L.W - TabletW) / 2f, TabletY, TabletW, TabletH);
            _tablet = el;
            UiNode root = UiNode.Of(el);
            root.PointerEvents = PointerEvents.None;
            ArtImage.Lay(el, StoneArt.Part("relic"), 0f, 0f, TabletW, TabletH, 0f, 0f, 1f, 1f, "tablet");
            Centered(el, tier + "を見つけた", StoneArt.Display(30f, StoneArt.Ink), 118f);
            Centered(el, ev.ChainParts, StoneArt.Display(28f, StoneArt.Dim), 352f);

            TextStyle cold = StoneArt.Display(100f, Rgba.Hex(0x0c0f10)), hot = cold.WithColor(StoneArt.Gold)
                .WithShadows(new TextShadow(0f, 0f, 18f, Rgba.Hex(0xe8a84c)));
            string lineage = TechniquePrep.LineageOfChain(ev.ChainId);
            float mark = lineage == null ? 0f : MarkSize + MarkGap, x = (TabletW - mark - Ocb.TextWidth(ev.Title, cold)) / 2f;
            if (lineage != null)
            {
                ArtImage.Lay(el, StoneArt.Part(PrepTable.MarkOf(lineage)), x, NameH + (cold.LineHeight - MarkSize) / 2f, MarkSize, MarkSize, 0f, 0f, 1f, 1f, "mark");
                x += mark;
            }
            var letters = new List<UiNode>();
            foreach (char c in ev.Title)
            {
                string s = c.ToString();
                float w = Ocb.TextWidth(s, cold);
                Label.Make(el, s, cold, x, NameH, w + 4f, cold.LineHeight);
                UiNode lit = UiNode.Of(Label.Make(el, s, hot, x, NameH, w + 4f, cold.LineHeight).rectTransform);
                lit.Opacity = 0f;
                letters.Add(lit);
                x += w;
            }
            float all = 120f + KindleMs + LetterMs * letters.Count;
            bool kindled = false;
            void Kindle(float ms)
            {
                if (!root) return;
                for (int i = 0; i < letters.Count; i++) letters[i].Opacity = Mathf.Clamp01((ms - 120f - i * LetterMs) / KindleMs);
                root.Opacity = Math.Min(1f, ms / 120f);
            }
            var read = new PromiseSource();
            LayNext(() =>
            {
                if (kindled)
                {
                    read.TryResolve();
                    return;
                }
                kindled = true;
                Kindle(all);
            });
            _env.Clock.Run(all, Ease.Linear, t => { if (!kindled) Kindle(t * all); }).Then(() => kindled = true).Forget();
            await read.Promise;
            DropNext();
            await _env.Clock.Run(OutMs, Ease.Linear, t => { if (root) root.Opacity = 1f - t; });
            if (el) Ui.Remove(el);
        }

        // Over everything, so that nothing of the battle is pressed meanwhile; the button stands where every 「次へ」 does.
        private void LayNext(Action press)
        {
            DropNext();
            RectTransform veil = Ui.Div(_env.Layer.Over, "command-found-next", 0f, 0f, L.W, L.H);
            _next = veil;
            ClickArea.On(veil).Click += _ => press();
            TableBox b = PrepTable.Next;
            RectTransform el = Ui.Div(veil, "next", b.X, b.Y, b.W, b.H);
            StoneArt.LayPlate(el, StonePlate.Pale, b.W, b.H, 24f);
            TextStyle st = StoneArt.Display(39f, StoneArt.Paper);
            float w = Ocb.TextWidth(NextWord, st);
            Label.Make(el, NextWord, st, (b.W - w) / 2f, (b.H - st.LineHeight) / 2f, w + 2f, st.LineHeight);
            UiNode node = UiNode.Of(el).SetOrigin(.5f, .5f);
            ClickArea area = ClickArea.On(el);
            area.HoverChanged += on => node.PropScale = on ? 1.03f : 1f;
            area.Click += _ => press();
            _popKeys = KeyStack.Push(e =>
            {
                if (e.Key == "Escape") return false;
                if (!e.Repeat && (e.Key == "Enter" || e.Key == " ")) press();
                return true;
            });
        }

        private void DropNext()
        {
            _popKeys?.Invoke();
            _popKeys = null;
            if (_next) Ui.Remove(_next);
            _next = null;
        }

        private void TakeDown()
        {
            DropNext();
            if (_tablet) Ui.Remove(_tablet);
        }

        private static void Centered(RectTransform el, string text, TextStyle st, float y)
        {
            float w = Ocb.TextWidth(text, st);
            Label.Make(el, text, st, (TabletW - w) / 2f, y, w + 4f, st.LineHeight);
        }

        public void Destroy()
        {
            if (_name) Ui.Remove(_name);
            TakeDown();
        }
    }
}
