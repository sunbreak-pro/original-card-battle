// The scenes round the fight with layer 1's boss (battle-visual-v1.md §4.16): draws BossShow's timetable in the battle's Over layer.
// The shadow is the boss's own standing picture in one dark colour at its own place, so it turns into the boss as the mist goes.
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
    public sealed class HudBossScenes
    {
        private const float GlowPx = 46f, LanternUp = .4f;

        private readonly BattleViewEnv _env;
        private RectTransform _root;
        private Action<float> _draw;
        private Action _onName, _offFrame;
        private float _at, _length, _rate;
        private PromiseSource _done;

        public HudBossScenes(BattleViewEnv env)
        {
            _env = env;
        }

        /// <summary>The opening. <paramref name="onName"/> is called as the name comes up.</summary>
        public Promise Open(string name, string artId, Action onName)
        {
            RectTransform root = Begin("ocbg-battle-boss-opening", BossShow.OpenMs);
            FigureGeom boss = _env.Geom.Figure?.Invoke(UnitSide.Enemy, -1);
            float cx = boss?.X ?? 1180f, feet = boss?.FeetY ?? 760f, height = boss?.Height ?? 330f;
            bool angry = _env.Raging;

            UiNode mist = UiNode.Of(Ui.Div(root, "mist", 0f, 0f, L.W, L.H));
            BoxGraphic.Make(mist.Rect, angry ? "background: linear-gradient(180deg, #0c0d18, #1b1a28 60%, #0c0c14);" : "background: linear-gradient(180deg, #18241e, #33463a 60%, #141d18);", 0f, 0f, L.W, L.H, "air");
            GradientGraphic.Css(mist.Rect, angry ? "radial-gradient(closest-side, rgba(120,70,80,.55), rgba(120,70,80,0))" : "radial-gradient(closest-side, rgba(176,204,170,.6), rgba(176,204,170,0))",
                cx - 620f, feet - height * .55f - 430f, 1240f, 860f, ellipse: true, name: "pale");

            UiNode shadow = UiNode.Of(Ui.Div(root, "shadow", 0f, 0f, L.W, L.H));
            Sprite art = FigureArtShelf.IdleOf(artId);
            if (art)
            {
                ArtRect r = ArtStand.Place(artId, art.rect.width, art.rect.height, height, 0f);
                RawImage laid = ArtImage.Lay(shadow.Rect, art, cx + r.X, feet - height + r.Y, r.W, r.H, 0f, 0f, 1f, 1f, "boss");
                if (laid) laid.color = Materials.VertexColor(Rgba.Hex(angry ? 0x08060c : 0x0b120e));
            }

            var drifts = new List<(UiNode Node, float X, float Speed)>();
            for (int i = 0; i < 6; i++)
            {
                float w = 760f + 130f * (i % 3), x = -200f + i * 340f;
                drifts.Add((UiNode.Of(GradientGraphic.Css(root, angry ? "radial-gradient(closest-side, rgba(70,62,84,.5), rgba(70,62,84,0))" : "radial-gradient(closest-side, rgba(150,178,150,.42), rgba(150,178,150,0))",
                    0f, feet - 190f + 60f * (i % 2), w, 260f, ellipse: true, name: "drift")), x, (i % 2 == 0 ? 1f : -1f) * (26f + 7f * i)));
            }

            Rgba lit = angry ? Rgba.Hex(0xff5a3c) : Rgba.Hex(0xc8f578);
            var lights = new List<UiNode>();
            foreach (SwayPoint bud in (FigureAura.Of(artId)?.Lights?.Buds ?? Array.Empty<SwayPoint>()).OrderByDescending(b => b.Y))
            {
                StagePoint p = ArtStand.FromFeet(artId, height, new StagePoint(bud.X, bud.Y));
                lights.Add(UiNode.Of(GradientGraphic.Glow(root, cx + p.X - GlowPx / 2f, feet - p.Y - GlowPx / 2f, GlowPx, GlowPx, lit, 1f, "light")));
            }

            TextStyle big = StoneArt.Display(BossShow.NameSize, StoneArt.Ink).WithShadows(new TextShadow(0f, 4f, 14f, Rgba.Hex(0x000000)));
            big.LetterSpacingEm = .14f;
            UiNode word = UiNode.Of(Label.Make(root, name, big, (L.W - Ocb.TextWidth(name, big)) / 2f, BossShow.NameY, null, null, "name").rectTransform);
            UiNode rule = UiNode.Of(BoxGraphic.Make(root, "background: linear-gradient(90deg, transparent, " + (angry ? "#ff5a3c" : "#c8f578") + ", transparent);",
                (L.W - BossShow.RuleW) / 2f, BossShow.NameY + big.LineHeight + 6f, BossShow.RuleW, 3f, "rule").rectTransform);
            rule.SetOrigin(.5f, .5f);

            _onName = onName;
            return Run(t =>
            {
                BossOpeningLook k = BossShow.OpeningAt(t);
                mist.Opacity = k.Mist;
                shadow.Opacity = k.Shadow;
                foreach ((UiNode node, float x, float speed) in drifts)
                {
                    node.TranslateX = x + speed * t / 1000f;
                    node.Opacity = k.Mist;
                }
                for (int i = 0; i < lights.Count; i++) lights[i].Opacity = BossShow.LightAt(i, t);
                word.Opacity = k.Name;
                rule.Opacity = k.Name;
                rule.ScaleX = k.Rule;
                if (t < BossShow.NameFrom) return;
                Action told = _onName;
                _onName = null;
                told?.Invoke();
            });
        }

        /// <summary>The 火種 rises where the boss fell and goes into the lantern. Without one (<paramref name="words"/> null) it only waits for the mist to go.</summary>
        public Promise Close(string words)
        {
            RectTransform root = Begin("ocbg-battle-boss-closing", BossShow.CloseLength(words != null));
            if (words == null) return Run(_ => { });
            FigureGeom boss = _env.Geom.Figure?.Invoke(UnitSide.Enemy, -1), hero = _env.Geom.Figure?.Invoke(UnitSide.Player, -1);
            (float X, float Y) from = (boss?.HomeX ?? 1180f, L.FeetY - 20f), to = hero != null ? (hero.X, hero.FeetY - hero.Height * LanternUp) : (600f, 700f);

            UiNode glow = UiNode.Of(GradientGraphic.Css(root, "radial-gradient(closest-side, rgba(240,160,70,.5), rgba(200,104,40,.16) 45%, rgba(160,70,30,0))", 0f, 0f, 420f, 420f, name: "glow"));
            glow.SetOrigin(.5f, .5f);
            var flame = new FlameSheet(root, 0f, 0f, BossShow.FlameW, BossShow.FlameH);
            flame.Node.SetOrigin(.5f, 1f);
            UiNode flash = UiNode.Of(GradientGraphic.Css(root, "radial-gradient(closest-side, rgba(255,214,140,.9), rgba(240,150,60,.3) 40%, rgba(240,150,60,0))", to.X - 180f, to.Y - 180f, 360f, 360f, name: "flash"));
            TextStyle style = StoneArt.Display(BossShow.WordsSize, StoneArt.Ink).WithShadows(new TextShadow(0f, 2f, 10f, Rgba.Hex(0x000000)), new TextShadow(0f, 0f, 22f, Rgba.Hex(0x000000)));
            UiNode said = UiNode.Of(Label.Make(root, words, style, (L.W - Ocb.TextWidth(words, style)) / 2f, BossShow.WordsY, null, null, "words").rectTransform);

            float last = 0f;
            return Run(t =>
            {
                BossClosingLook k = BossShow.ClosingAt(t);
                flame.Step(t - last);
                last = t;
                float x = Mathf.Lerp(from.X, to.X, k.FlameAt), y = Mathf.Lerp(from.Y, to.Y, k.FlameAt) - 130f * Mathf.Sin(Mathf.PI * k.FlameAt);
                flame.Node.Place(x - BossShow.FlameW / 2f, y - BossShow.FlameH);
                flame.Node.Scale = k.FlameScale;
                flame.Node.Opacity = k.Flame;
                glow.Place(x - 210f, y - BossShow.FlameH * .35f * k.FlameScale - 210f);
                glow.Scale = k.FlameScale * flame.Flicker;
                glow.Opacity = k.Flame;
                flash.Opacity = k.Flash;
                said.Opacity = k.Words;
            });
        }

        /// <summary>A press: the rest runs by.</summary>
        public void Hurry() => _rate = FallShow.HurryRate;

        private RectTransform Begin(string name, float length)
        {
            Destroy();
            _at = 0f;
            _rate = 1f;
            _length = length;
            _root = Ui.Div(_env.Layer.Over, name, 0f, 0f, L.W, L.H);
            _root.gameObject.AddComponent<RectMask2D>();
            UiNode node = UiNode.Of(_root);
            node.Z = 4;
            node.PointerEvents = PointerEvents.None;
            return _root;
        }

        private Promise Run(Action<float> draw)
        {
            _draw = draw;
            _done = new PromiseSource();
            UiNode.ResortSiblings(_env.Layer.Over);
            _offFrame = _env.Clock.OnFrame((_, real) => Step(real));
            Step(0f);
            return _done.Promise;
        }

        private void Step(float realMs)
        {
            if (!_root) return;
            _at = Math.Min(_length, _at + realMs * _rate);
            _draw(_at);
            if (_at < _length) return;
            PromiseSource done = _done;
            Destroy();
            done?.TryResolve();
        }

        public void Destroy()
        {
            _offFrame?.Invoke();
            _offFrame = null;
            _onName = null;
            if (_root) Ui.Remove(_root);
            _root = null;
        }
    }
}
