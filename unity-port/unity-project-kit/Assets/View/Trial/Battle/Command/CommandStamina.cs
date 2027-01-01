// The command battle's stamina (ui-design-base-v1 §7): the gem, the number, and one leaning slat a point, at the upper left. The
// points a traced line would spend are amber.
using System.Collections.Generic;
using TMPro;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    public sealed class CommandStamina : IHudStaminaTag
    {
        private const float X = 24f, Y = 92f, Gem = 38f, SlatW = 23f, SlatH = 40f, SlatGap = 7f, Lean = 8f, SlatsX = 92f;
        private static readonly Rgba Full = Rgba.Hex(0xa8d46f), Spent = Rgba.Hex(0xf0b44e), Empty = Rgba.Hex(0x0b0d12, .7f), Edge = Rgba.Hex(0x0b0d12),
            Rim = Rgba.Hex(0xa8d46f, .6f);

        private readonly BattleViewEnv _env;
        private readonly RectTransform _el;
        private readonly TextMeshProUGUI _number;
        private readonly List<PathGraphic> _slats = new List<PathGraphic>();
        private int _stamina, _max, _cost;

        public CommandStamina(BattleViewEnv env)
        {
            _env = env;
            _el = Ui.Div(env.Layer.Hud, "command-stamina", X, Y, 320f, 62f);
            UiNode.Of(_el).PointerEvents = PointerEvents.None;
            CommandArt.LayIcon(_el, Depiction.CommandIcon.Stamina, IconInk.Color, 0f, (62f - Gem) / 2f, Gem);
            TextStyle st = CommandArt.Number(48f, CommandArt.Ink).WithOutline(3f, Edge).WithAlign(TextAlign.Center);
            _number = Label.Make(_el, "", st, Gem + 6f, 0f, 42f, 62f);
        }

        private void Draw()
        {
            Label.SetText(_number, Mathf.Max(0, _stamina - _cost).ToString());
            int n = Mathf.Max(_max, _stamina);
            while (_slats.Count < n)
            {
                int i = _slats.Count;
                _slats.Add(PathGraphic.Make(_el, SlatsX + i * (SlatW + SlatGap), (62f - SlatH) / 2f, SlatW + Lean, SlatH, "slat"));
            }
            for (int i = 0; i < _slats.Count; i++)
            {
                _slats[i].gameObject.SetActive(i < n);
                _slats[i].Clear();
                Rgba fill = i >= _stamina ? Empty : i >= _stamina - _cost ? Spent : Full;
                string d = "M" + Ocb.Num(Lean) + " 0H" + Ocb.Num(SlatW + Lean) + "L" + Ocb.Num(SlatW) + " " + Ocb.Num(SlatH) + "H0Z";
                _slats[i].AddStroke(d, Edge, 5f);
                _slats[i].AddFill(d, fill);
                _slats[i].AddStroke(d, i >= _stamina ? Rim : Edge, 1.5f);
            }
        }

        public void SetStamina(int stamina, int max)
        {
            if (stamina == _stamina && max == _max) return;
            (_stamina, _max) = (stamina, max);
            Draw();
        }

        public void ShowCost(int n)
        {
            if (n == _cost) return;
            _cost = n;
            Draw();
        }

        // The command battle has neither the 構え's reserve nor its divider.
        public void SetDivider(int after) { }
        public void SetNextRecovery(int next) { }
        public Promise GlowReserve(float ms) => Promise.Resolved();

        public Promise LightPip(int index) =>
            index >= 0 && index < _slats.Count ? HudUtil.Pop(_env.Clock, _slats[index].rectTransform, 320f) : Promise.Resolved();

        public Promise PopNumber(float ms) => HudUtil.Pop(_env.Clock, _number.rectTransform, ms);

        public void Destroy()
        {
            if (_el) Ui.Remove(_el);
        }
    }
}
