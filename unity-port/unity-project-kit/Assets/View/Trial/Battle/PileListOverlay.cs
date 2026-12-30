// The list a click on a pile opens (battle-visual-v1 §4.7.2): one face per kind of card, as the hand draws it, in the middle
// of the screen over a dark sheet, with the tabs 山札 / 捨札 / 除外 / ログ全文 over them. It takes the place of the JS's drawer
// (scenes/battle/hud/piles.js), which slid in from the left and wrote the names only. The battle waits while it is up
// (BattleOverlays.SyncPause). Esc, the close button and a click beside the cards close it.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Depiction;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    public sealed class PileListOverlay
    {
        private const string LogTab = "ログ全文";
        // js: scenes/battle/hud/piles.js:43
        private const string LogEmpty = "ログ全文は、まだ中身がありません。";

        /// <summary>Over the result card (z 3): a list can be opened once the battle is over.</summary>
        private const int OverlayZ = 4;

        private static readonly PileKind?[] Tabs = { PileKind.Draw, PileKind.Discard, PileKind.Exile, null };

        private static readonly string ScrimCss = "background: rgba(8,7,12," + Ocb.Num(PileListLayout.ScrimAlpha) + ");";
        private const string TabCss = "font: 700 24px/32px var(--font-body); color: var(--ink); padding: 8px 22px; border-bottom: 3px solid transparent; white-space: nowrap;";
        private const string TabOnCss = "border-bottom-color: var(--amber);";
        private const float TabGap = 8f, TabDim = 0.72f;
        private const string CloseCss =
            "padding: 12px 24px; font: 400 20px/24px var(--font-body); color: var(--ink); background: var(--card); "
            + "border: var(--stroke-rule) solid var(--rule); border-radius: var(--radius-panel); white-space: nowrap;";
        private const string CloseHoverCss = "border-color: var(--ink);";
        private const string CountCss = "font: 700 20px/28px var(--font-body); color: var(--ink); white-space: nowrap;";
        private const string EmptyCss = "font: 400 24px/32px var(--font-body); color: var(--ink); white-space: nowrap;";
        private const string LogLineCss = "font: 400 18px/30px var(--font-body); color: var(--ink); white-space: pre-wrap;";
        private const string LogHeadCss = "font-weight: 700;";
        private const float LogHeadGap = 8f;

        private const string MoreBelow = "linear-gradient(180deg, #000 92%, transparent)";
        private const string MoreAbove = "linear-gradient(0deg, #000 92%, transparent)";
        private const string MoreBoth = "linear-gradient(180deg, transparent, #000 8%, #000 92%, transparent)";

        private readonly BattleViewEnv _env;
        private readonly Action _onClosed;
        private readonly RectTransform _root;
        private readonly RectTransform _tabs;
        private readonly ScrollArea _body;
        private PileFrame _piles;
        private IReadOnlyList<string> _log;
        private string _drawn;

        /// <summary>The pile whose cards show; null for the log.</summary>
        public PileKind? Kind { get; private set; }

        public PileListOverlay(BattleViewEnv env, PileKind kind, PileFrame piles, IReadOnlyList<string> log, Action onClosed)
        {
            _env = env ?? throw new ArgumentNullException(nameof(env));
            _onClosed = onClosed;
            _piles = piles;
            _log = log;
            Kind = kind;

            _root = Ocb.El(env.Layer.Over, "ocbg-battle-pilelist", ScrimCss);
            UiNode node = UiNode.Of(_root);
            node.Place(0f, 0f, L.W, L.H);
            node.Z = OverlayZ;
            // The hand reads its own pointer: nothing under the sheet is pressed or hovered through it.
            BattleHitTag.Mark(_root, hit: true, stopPointerDown: true);
            ClickArea.On(_root).Click += _ => PressClose();

            _tabs = Ui.Div(_root, "tabs");
            _body = ScrollArea.Make(_root, "cards", 0f, PileListLayout.GridTop, L.W, PileListLayout.GridBottom - PileListLayout.GridTop);
            _body.SetFades(MoreBelow, MoreAbove, MoreBoth);
            MakeClose();
            UiNode.ResortSiblings(env.Layer.Over);
            Draw();
            CssAnimator.Play(_root, "ocbg-explore-fade " + Ocb.Num(PileListLayout.FadeMs) + "ms ease-out both");
        }

        public void Show(PileKind? kind)
        {
            if (Kind == kind) return;
            Kind = kind;
            _body.ScrollTop = 0f;
            Draw();
        }

        public void Bind(PileFrame piles)
        {
            _piles = piles;
            Draw();
        }

        public void SetLog(IReadOnlyList<string> lines)
        {
            _log = lines;
            Draw();
        }

        public void Destroy()
        {
            if (_root) Ui.Remove(_root);
        }

        private void PressClose()
        {
            _env.Audio.Play("uiClick");
            _onClosed?.Invoke();
        }

        private void MakeClose()
        {
            RectTransform el = Ocb.El(_root, "close", CloseCss);
            Vector2 size = PlaceText(el, PileList.CloseLabel, CloseCss);
            UiNode.Of(el).Place((L.W - size.x) / 2f, PileListLayout.CloseTop, size.x, size.y);
            ClickArea area = ClickArea.On(el);
            area.HoverChanged += on => { if (el) Ocb.Restyle(el, CloseCss + (on ? CloseHoverCss : "")); };
            area.Click += _ => PressClose();
        }

        /// <summary>One line of text inside the element's border and padding; answers the element's size round it.</summary>
        private static Vector2 PlaceText(RectTransform el, string text, string css)
        {
            BoxStyle box = Ocb.BoxOf(css);
            Insets b = box.BorderWidths, p = box.Padding;
            TextStyle ts = Ocb.TextOf(css);
            float w = Ocb.TextWidth(text, ts);
            Label.Make(el, text, ts, b.Left + p.Left, b.Top + p.Top, w + 1f, ts.LineHeightPx, "text");
            return new Vector2(w + b.Horizontal + p.Horizontal, ts.LineHeightPx + b.Vertical + p.Vertical);
        }

        /// <summary>The tabs and what the open one holds, only when either changed.</summary>
        private void Draw()
        {
            if (!_root) return;
            List<PileCard> cards = Kind.HasValue ? _piles?.CardsOf(Kind.Value) ?? new List<PileCard>() : null;
            string key = cards != null
                ? Kind + ":" + string.Join(",", cards.Select(c => c.Name + "/" + c.CountText))
                : "log:" + (_log?.Count ?? 0).ToString(CultureInfo.InvariantCulture);
            if (key == _drawn) return;
            _drawn = key;
            DrawTabs();
            Ui.Clear(_body.Content);
            if (cards != null) DrawCards(cards);
            else DrawLog();
        }

        private void DrawTabs()
        {
            Ui.Clear(_tabs);
            float x = 0f, h = 0f;
            foreach (PileKind? kind in Tabs)
            {
                bool on = kind == Kind;
                string css = TabCss + (on ? TabOnCss : "");
                RectTransform tab = Ocb.El(_tabs, on ? "tab is-on" : "tab", css);
                Vector2 size = PlaceText(tab, kind.HasValue ? PileList.TabLabel(kind.Value) : LogTab, css);
                UiNode node = UiNode.Of(tab);
                node.Place(x, 0f, size.x, size.y);
                node.Opacity = on ? 1f : TabDim;
                x += size.x + TabGap;
                h = size.y;
                ClickArea area = ClickArea.On(tab);
                area.HoverChanged += hover => { if (node) node.Opacity = on || hover ? 1f : TabDim; };
                area.Click += _ =>
                {
                    if (kind == Kind) return;
                    _env.Audio.Play("uiClick");
                    Show(kind);
                };
            }
            float w = x - TabGap;
            UiNode.Of(_tabs).Place((L.W - w) / 2f, PileListLayout.TabsTop, w, h);
        }

        private void DrawCards(List<PileCard> cards)
        {
            RectTransform content = _body.Content;
            if (cards.Count == 0)
            {
                Middle(PileList.Empty);
                return;
            }
            TextStyle count = Ocb.TextOf(CountCss);
            for (int i = 0; i < cards.Count; i++)
            {
                PileCard card = cards[i];
                (float x, float y) = PileListLayout.CardAt(i, cards.Count);
                RectTransform cell = Ui.Div(content, "card " + card.Name, x, y, PileListLayout.CardW, PileListLayout.CardH);
                // A click on a card is not one beside the cards.
                ClickArea.On(cell);
                CardFace face = card.Face();
                if (face != null) HandCard.BuildCard(face, cell, _env.Frame?.Card);
                else Centred(cell, card.Name, count, 0f, (PileListLayout.CardH - PileListLayout.CountH) / 2f, PileListLayout.CardW);
                Centred(content, card.CountText, count, x, y + PileListLayout.CardH + PileListLayout.CountGap, PileListLayout.CardW);
            }
            Fit(PileListLayout.ContentH(cards.Count));
        }

        private void DrawLog()
        {
            if (_log == null || _log.Count == 0)
            {
                Middle(LogEmpty);
                return;
            }
            const float x = (L.W - PileListLayout.LogW) / 2f;
            float y = PileListLayout.Pad;
            foreach (string text in _log)
            {
                string line = text ?? "";
                bool head = line.StartsWith("—", StringComparison.Ordinal);
                TextStyle style = Ocb.TextOf(LogLineCss + (head ? LogHeadCss : ""));
                if (head) y += LogHeadGap;
                float h = Ocb.TextHeight(line, style, PileListLayout.LogW);
                Label.Make(_body.Content, line, style, x, y, PileListLayout.LogW, h, "line");
                y += h;
            }
            Fit(y + PileListLayout.Pad);
            _body.ScrollTop = _body.MaxScroll;
        }

        private void Fit(float height)
        {
            Ui.Size(_body.Content, L.W, height);
            _body.ScrollHeight = height;
        }

        /// <summary>One line in the middle of the band: a list with nothing in it.</summary>
        private void Middle(string text)
        {
            TextStyle style = Ocb.TextOf(EmptyCss);
            Centred(_body.Content, text, style, 0f, (_body.ClientHeight - style.LineHeightPx) / 2f, L.W);
            Fit(_body.ClientHeight);
        }

        private static void Centred(RectTransform parent, string text, TextStyle style, float x, float y, float w)
        {
            float tw = Ocb.TextWidth(text, style);
            Label.Make(parent, text, style, x + (w - tw) / 2f, y, tw + 1f, style.LineHeightPx, "text");
        }
    }
}
