// The end of a life of techniques (battle-visual-v1 §5.19): draws FallShow's timetable in the battle's Over layer, over everything.
using System;
using System.Collections.Generic;
using System.Linq;
using Depiction;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Trial.Battle
{
    public sealed class HudFallCurtain
    {
        private const float IrisSize = 4400f, GlowSize = 900f;

        /// <summary>Where the lantern hangs on him while he stands, as a share of his height (FigureRig's picture).</summary>
        private const float LanternUp = .4f;

        private readonly BattleViewEnv _env;
        private RectTransform _root;
        private FallShow _show;
        private FlameSheet _flame;
        private UiNode _edge, _iris, _dark, _glow, _word, _rule, _light, _black;
        private readonly List<UiNode> _letters = new List<UiNode>(), _lines = new List<UiNode>(), _buttons = new List<UiNode>();
        private readonly List<(UiNode Node, GradientGraphic Dot)> _embers = new List<(UiNode, GradientGraphic)>();
        private (float X, float Y) _hero;
        private float _at, _rate = 1f;
        private float? _leaving;
        private Action _offFrame, _onWord;
        private PromiseSource _ready, _left;

        public HudFallCurtain(BattleViewEnv env)
        {
            _env = env;
        }

        /// <summary>Resolved once the button stands. <paramref name="onWord"/> is called as the word begins to rise.</summary>
        public Promise Fall(FallTold told, bool atOnce, Action onWord, Action onButton)
        {
            Destroy();
            FigureGeom hero = _env.Geom.Figure?.Invoke(UnitSide.Player, -1);
            _hero = hero != null ? (hero.X, hero.FeetY - hero.Height * LanternUp) : (600f, 700f);
            string again = told.Again?.Invoke();
            IReadOnlyList<string> lines = (told.Lines?.Invoke() ?? Array.Empty<string>()).Take(FallShow.MostLines).ToList();
            _show = new FallShow(told.Word.Length, lines.Count);
            _onWord = onWord;
            _at = atOnce ? _show.ReadyAt : 0f;
            _rate = 1f;
            _leaving = null;
            _ready = new PromiseSource();
            Build(told, again, lines, onButton);
            UiNode.ResortSiblings(_env.Layer.Over);
            _offFrame = _env.Clock.OnFrame((_, real) => Step(real));
            Step(0f);
            return _ready.Promise;
        }

        /// <summary>A press before the button stands: the rest runs by.</summary>
        public void Hurry() => _rate = FallShow.HurryRate;

        public Promise Leave(bool atOnce)
        {
            if (atOnce || !_root) return Promise.Resolved();
            _left = new PromiseSource();
            _leaving = 0f;
            return _left.Promise;
        }

        private void Build(FallTold told, string again, IReadOnlyList<string> lines, Action onButton)
        {
            _root = Ui.Div(_env.Layer.Over, "ocbg-battle-fall", 0f, 0f, L.W, L.H);
            _root.gameObject.AddComponent<RectMask2D>();
            UiNode.Of(_root).Z = 4;   // over the result card's place (3)

            UiNode Cover(string css, string name) => UiNode.Of(BoxGraphic.Make(_root, "background: " + css + ";", 0f, 0f, L.W, L.H, name).rectTransform);
            UiNode Round(string css, float cx, float cy, float w, float h, string name) =>
                UiNode.Of(GradientGraphic.Css(_root, "radial-gradient(closest-side, " + css + ")", cx - w / 2f, cy - h / 2f, w, h, name: name));

            _edge = Round("rgba(150,18,36,0) 52%, rgba(150,18,36,.38) 76%, rgba(120,10,26,.85) 100%", L.W / 2f, L.H / 2f, L.W * 1.16f, L.H * 1.2f, "edge");
            _iris = Round("rgba(4,5,7,0) 5%, rgba(4,5,7,.72) 14%, rgba(4,5,7,1) 27%, rgba(4,5,7,1) 100%", _hero.X, _hero.Y, IrisSize, IrisSize, "iris");
            _iris.SetOrigin(.5f, .5f);
            _dark = Cover("#040507", "dark");
            for (int i = 0; i < FallShow.Embers; i++)
            {
                GradientGraphic dot = GradientGraphic.Glow(_root, 0f, 0f, 16f, 16f, StoneArt.Amber, 1f, "ember");
                _embers.Add((UiNode.Of(dot), dot));
            }
            _glow = Round("rgba(232,148,64,.34), rgba(200,104,40,.12) 42%, rgba(160,70,30,0)", 0f, 0f, GlowSize, GlowSize, "glow");
            _glow.SetOrigin(.5f, .5f);
            _flame = new FlameSheet(_root, 0f, 0f, FallShow.FlameW, FallShow.FlameH);
            _flame.Node.SetOrigin(.5f, 1f);

            TextStyle big = StoneArt.Display(FallShow.WordSize, StoneArt.Ink).WithShadows(new TextShadow(0f, 0f, 34f, Rgba.Hex(0xc4511f)), new TextShadow(0f, 4f, 10f, Rgba.Hex(0x000000)));
            string[] letters = told.Word.Select(c => c.ToString()).ToArray();
            float[] widths = letters.Select(c => Ocb.TextWidth(c, big)).ToArray();
            float x = (L.W - widths.Sum() - FallShow.WordGap * (letters.Length - 1)) / 2f;
            RectTransform word = Ui.Div(_root, "word", 0f, FallShow.WordY, L.W, big.LineHeight);
            _word = UiNode.Of(word);
            _word.SetOrigin(.5f, .5f);
            for (int i = 0; i < letters.Length; i++)
            {
                _letters.Add(UiNode.Of(Label.Make(word, letters[i], big, x, 0f, widths[i] + 2f, big.LineHeight).rectTransform));
                x += widths[i] + FallShow.WordGap;
            }
            _rule = UiNode.Of(BoxGraphic.Make(_root, "background: linear-gradient(90deg, rgba(232,168,76,0), rgba(232,168,76,.8) 50%, rgba(232,168,76,0));",
                (L.W - FallShow.RuleW) / 2f, FallShow.RuleY, FallShow.RuleW, 2f, "rule").rectTransform);
            _rule.SetOrigin(.5f, .5f);
            TextStyle body = StoneArt.Body(26f, StoneArt.Ink);
            body.WhiteSpace = WhiteSpace.NoWrap;
            for (int i = 0; i < lines.Count; i++)
            {
                float w = Ocb.TextWidth(lines[i], body) + 2f;
                _lines.Add(UiNode.Of(Label.Make(_root, lines[i], body, (L.W - w) / 2f, FallShow.LinesY + i * FallShow.LineH, w, body.LineHeight).rectTransform));
            }

            float left = (L.W - FallShow.ButtonW) / 2f, aside = again == null ? 0f : (FallShow.ButtonW + FallShow.ButtonsGap) / 2f;
            if (again != null) Button(again, left - aside, () =>
            {
                if (_at < _show.ReadyAt || _leaving != null) return;
                told.TookAgain = true;
                onButton?.Invoke();
            });
            Button(told.Button, left + aside, onButton);

            _light = Cover("#f0b060", "light");
            _black = Cover("#040507", "black");
            foreach (UiNode cover in new[] { _edge, _iris, _dark, _light, _black }) cover.PointerEvents = PointerEvents.None;
        }

        private void Button(string word, float x, Action press)
        {
            RectTransform button = Ui.Div(_root, "button", x, FallShow.ButtonY, FallShow.ButtonW, FallShow.ButtonH);
            _buttons.Add(UiNode.Of(button));
            ArtPlate plate = StoneArt.LayPlate(button, StonePlate.Plain, FallShow.ButtonW, FallShow.ButtonH);
            TextStyle label = StoneArt.Display(34f, StoneArt.Ink);
            float lw = Ocb.TextWidth(word, label) + 2f;
            Label.Make(button, word, label, (FallShow.ButtonW - lw) / 2f, (FallShow.ButtonH - label.LineHeight) / 2f, lw, label.LineHeight);
            ClickArea area = ClickArea.On(button);
            area.HoverChanged += on => { if (plate) plate.Art = StoneArt.Plate(on ? StonePlate.Hot : StonePlate.Plain); };
            area.Click += _ => press?.Invoke();
        }

        private void Step(float realMs)
        {
            if (!_root) return;
            _at += realMs * _rate;
            FallLook k = _show.At(_at);
            (float swell, float light, float words, float black) = (1f, 0f, 1f, 0f);
            if (_leaving is float gone)
            {
                _leaving = gone + realMs;
                (swell, light, words, black) = FallShow.LeaveAt(_leaving.Value);
            }
            _edge.Opacity = k.Edge;
            _iris.Opacity = k.Iris;
            _iris.Scale = k.IrisScale;
            _dark.Opacity = k.Dark;
            _light.Opacity = light;
            _black.Opacity = black;

            _flame.Step(realMs);
            float fx = Mathf.Lerp(_hero.X, FallShow.FlameX, k.FlameAt), foot = Mathf.Lerp(_hero.Y, FallShow.FlameFootY, k.FlameAt), size = k.FlameScale * swell;
            _flame.Node.Place(fx - FallShow.FlameW / 2f, foot - FallShow.FlameH);
            _flame.Node.Scale = size;
            _flame.Node.Opacity = k.Flame;
            _glow.Place(fx - GlowSize / 2f, foot - FallShow.FlameH * .35f * size - GlowSize / 2f);
            _glow.Scale = size * _flame.Flicker;
            _glow.Opacity = k.Flame;

            _word.Scale = k.WordScale;
            _word.Opacity = words;
            for (int i = 0; i < _letters.Count; i++)
            {
                float o = _show.Letter(i, _at);
                _letters[i].Opacity = o;
                _letters[i].TranslateY = 18f * (1f - o);
            }
            _rule.ScaleX = k.Rule;
            _rule.Opacity = k.Rule * words;
            for (int i = 0; i < _lines.Count; i++) _lines[i].Opacity = _show.Line(i, _at) * words;
            foreach (UiNode button in _buttons) button.Opacity = k.Button * words;
            for (int i = 0; i < _embers.Count; i++)
            {
                (float x, float y, float s, float o, float ash) = FallShow.Ember(i, _at);
                _embers[i].Node.Place(x - 8f, y - 8f);
                _embers[i].Node.Scale = s / 8f;
                _embers[i].Node.Opacity = o * k.Dark;
                _embers[i].Dot.GlowColor = new Rgba(Mathf.Lerp(1f, .55f, ash), Mathf.Lerp(.6f, .55f, ash), Mathf.Lerp(.25f, .55f, ash), 1f);
            }

            if (_onWord != null && _at >= _show.WordAt)
            {
                Action word = _onWord;
                _onWord = null;
                word();
            }
            if (_at >= _show.ReadyAt)
            {
                _rate = 1f;
                _ready?.TryResolve();
            }
            if (_leaving >= FallShow.LeaveMs) _left?.TryResolve();
        }

        public void Destroy()
        {
            _offFrame?.Invoke();
            _offFrame = null;
            if (_root) Ui.Remove(_root);
            _root = null;
            _letters.Clear();
            _lines.Clear();
            _buttons.Clear();
            _embers.Clear();
        }
    }
}
