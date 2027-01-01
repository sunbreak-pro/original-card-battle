// The explanation of a technique or of a found chain (ui-design-base-v1 §7): the name and its kind, the numbers with their
// pictures, and what it does. Over the button on a hover; on the hero's left for the technique a line joined last.
using System.Collections.Generic;
using Depiction;
using TMPro;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    public static class CommandPanel
    {
        private const string Css = "position: absolute; box-sizing: border-box; background: #12171af5; border: 1.5px solid #ecebf2a0;";
        private const float PadX = 20f, PadTop = 12f, PadBottom = 14f, IconSize = 28f, FactGap = 20f, FactRow = 36f, WordGap = 7f;

        public static RectTransform Of(RectTransform parent, CommandTile tile, float minW, float maxW)
        {
            string kind = tile.Role == CommandRole.Attack ? "アタック" : tile.Role == CommandRole.Guard ? "ガード" : "スキル";
            var lines = new List<(string, Rgba)> { (tile.Text, StoneArt.Ink) };
            if (tile.LitText.Length > 0) lines.Add((tile.LitText, tile.Lit ? StoneArt.Gold : StoneArt.Dim));
            foreach (string note in tile.Notes) lines.Add((note, StoneArt.Dim));
            if (tile.ChainName.Length > 0) lines.Add(("つながる派生技: " + tile.ChainName, StoneArt.Gold));
            if (tile.Refusal.Length > 0) lines.Add((tile.Refusal, StoneArt.Refusal));
            return Build(parent, tile.Name, kind, tile.Facts, lines, minW, maxW);
        }

        public static RectTransform Of(RectTransform parent, FoundChain chain, float minW, float maxW)
        {
            var facts = new List<CommandFact> { new CommandFact { Icon = CommandIcon.Stamina, Word = "スタミナ", Number = chain.Commands.Count.ToString() } };
            var lines = new List<(string, Rgba)> { (string.Join(" → ", chain.CommandNames), StoneArt.Ink), (chain.Text, StoneArt.Ink) };
            if (chain.Refusal.Length > 0) lines.Add((chain.Refusal, StoneArt.Refusal));
            return Build(parent, chain.Name, chain.TierWord, facts, lines, minW, maxW);
        }

        private static RectTransform Build(RectTransform parent, string title, string kind, IReadOnlyList<CommandFact> facts,
            IReadOnlyList<(string Text, Rgba Color)> lines, float minW, float maxW)
        {
            TextStyle head = StoneArt.Display(33f, StoneArt.Gold), small = StoneArt.Body(20f, StoneArt.Dim), body = StoneArt.Body(23f, StoneArt.Ink);
            TextStyle number = StoneArt.Body(23f, StoneArt.Ink, 700);
            small.WhiteSpace = WhiteSpace.NoWrap;
            float headW = Ocb.TextWidth(title, head), kindW = Ocb.TextWidth(kind, small);
            float widest = headW + 24f + kindW;
            foreach ((string text, _) in lines) widest = Mathf.Max(widest, Ocb.TextWidth(text, body) + 2f);
            float w = Mathf.Clamp(widest + 2f * PadX, minW, maxW), inner = w - 2f * PadX;

            RectTransform el = BoxGraphic.Make(parent, Css, 0f, 0f, w, 10f, "command-panel").rectTransform;
            UiNode.Of(el).PointerEvents = PointerEvents.None;
            float y = PadTop;
            Label.Make(el, title, head, PadX, y, headW + 2f, head.LineHeight);
            Label.Make(el, kind, small, w - PadX - kindW - 1f, y + 12f, kindW + 2f, small.LineHeight);
            y += head.LineHeight + 4f;

            float x = PadX;
            foreach (CommandFact f in facts)
            {
                float wordW = Ocb.TextWidth(f.Word, body) + WordGap, numW = Ocb.TextWidth(f.Number, number), all = (f.HasIcon ? IconSize + 6f : 0f) + wordW + numW;
                if (x > PadX && x + all > w - PadX)
                {
                    x = PadX;
                    y += FactRow;
                }
                if (f.HasIcon)
                {
                    CommandArt.LayIcon(el, f.Icon, IconInk.Color, x, y + (FactRow - IconSize) / 2f, IconSize);
                    x += IconSize + 6f;
                }
                Label.Make(el, f.Word, body, x, y, wordW + 2f, FactRow);
                Label.Make(el, f.Number, number, x + wordW, y, numW + 2f, FactRow);
                x += wordW + numW + FactGap;
            }
            y += FactRow + 6f;
            BoxGraphic.Make(el, "background: #ffffff24;", PadX, y, inner, 1f, "rule");
            y += 7f;
            foreach ((string text, Rgba color) in lines)
            {
                TextStyle st = body.WithColor(color);
                float h = Ocb.TextHeight(text, st, inner);
                Label.Make(el, text, st, PadX, y, inner, h);
                y += h;
            }
            UiNode.Of(el).H = y + PadBottom;
            return el;
        }
    }
}
