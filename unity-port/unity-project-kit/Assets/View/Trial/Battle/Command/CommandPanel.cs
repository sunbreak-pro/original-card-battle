// The words on a technique, on a found chain or on an item: a slab of pale stone right above its button, with a point to it
// (ui-design-base-v1 §6.9; the look is the prototype's, command-battle/say-trial/main/say-add.css). Clicks and the traced line pass
// through it.
using System.Collections.Generic;
using Depiction;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    public static class CommandPanel
    {
        private const float PadX = 26f, PadY = 16f, Corner = 26f, IconSize = 30f, IconGap = 4f, FactGap = 14f, FactRow = 34f, WordGap = 5f, NoseW = 40f, NoseH = 18f;
        private const string Nose = "M0 0L40 0L20 18Z";
        private const string Shade = "background: #000000b0; border-radius: 12px; box-shadow: 0 3px 5px #000000cc;",
            ShadeOver = "background: #000000b0; border-radius: 12px; box-shadow: 0 0 3px #000, 0 4px 14px #000;";
        private static readonly Rgba Ink = Rgba.Hex(0x17191a), Head = Rgba.Hex(0x15181a), Quiet = Rgba.Hex(0x55524a), Waits = Rgba.Hex(0x504d45), NoseInk = Rgba.Hex(0xa59d88);

        private readonly struct Line
        {
            public readonly string Text;
            public readonly Rgba Color;
            public readonly bool Bold, Small;

            public Line(string text, Rgba color, bool bold = false, bool small = false)
            {
                (Text, Color, Bold, Small) = (text, color, bold, small);
            }
        }

        public static RectTransform Of(RectTransform parent, CommandTile tile, StageBox over, bool armed)
        {
            string kind = tile.Role == CommandRole.Attack ? "アタック" : tile.Role == CommandRole.Guard ? "ガード" : "スキル";
            var lines = new List<Line> { new Line(tile.Text, Ink) };
            if (tile.LitText.Length > 0) lines.Add(new Line(tile.LitText, tile.Lit ? StoneArt.PaperGain : Waits, tile.Lit));
            foreach (string note in tile.Notes) lines.Add(new Line(note, Quiet, small: true));
            if (tile.ChainName.Length > 0) lines.Add(new Line("つながる派生技: " + tile.ChainName, StoneArt.PaperGain, true));
            if (tile.Refusal.Length > 0) lines.Add(new Line(tile.Refusal, StoneArt.PaperLoss, true));
            return Build(parent, tile.Name, kind, tile.Facts, lines, over, armed);
        }

        public static RectTransform Of(RectTransform parent, FoundChain chain, StageBox over, bool armed)
        {
            var facts = new List<CommandFact> { new CommandFact { Icon = CommandIcon.Stamina, Word = "スタミナ", Number = chain.Commands.Count.ToString() } };
            var lines = new List<Line> { new Line(string.Join(" → ", chain.CommandNames), Ink), new Line(chain.Text, Ink) };
            if (chain.Refusal.Length > 0) lines.Add(new Line(chain.Refusal, StoneArt.PaperLoss, true));
            return Build(parent, chain.Name, chain.TierWord, facts, lines, over, armed);
        }

        public static RectTransform Item(RectTransform parent, string name, string line, string why, StageBox over)
        {
            var lines = new List<Line> { new Line(line, Ink) };
            if (why.Length > 0) lines.Add(new Line(why, StoneArt.PaperLoss, true));
            return Build(parent, name, "", new List<CommandFact>(), lines, over, false);
        }

        private static RectTransform Build(RectTransform parent, string title, string kind, IReadOnlyList<CommandFact> facts, IReadOnlyList<Line> lines, StageBox over, bool armed)
        {
            TextStyle head = StoneArt.Display(32f, Head).WithLineHeight(38f), small = StoneArt.Body(19f, Quiet).WithLineHeight(28f), word = StoneArt.Body(20f, Ink).WithLineHeight(FactRow);
            TextStyle number = StoneArt.Number(26f, Ink).WithLineHeight(FactRow);
            small.WhiteSpace = WhiteSpace.NoWrap;
            float w = CommandLayout.SlabW, inner = w - 2f * PadX;

            RectTransform el = Ui.Div(parent, "command-slab", 0f, 0f, w, 10f);
            UiNode.Of(el).PointerEvents = PointerEvents.None;
            RectTransform words = Ui.Div(el, "words", 0f, 0f, w, 10f);
            float y = PadY;
            Label.Make(words, title, head, PadX, y, Ocb.TextWidth(title, head) + 2f, head.LineHeight);
            float kindW = Ocb.TextWidth(kind, small);
            if (kind.Length > 0) Label.Make(words, kind, small, w - PadX - kindW - 1f, y + 9f, kindW + 2f, small.LineHeight);
            y += head.LineHeight + 2f;

            if (facts.Count > 0)
            {
                float x = PadX;
                foreach (CommandFact f in facts)
                {
                    float wordW = Ocb.TextWidth(f.Word, word) + WordGap, numW = Ocb.TextWidth(f.Number, number), all = (f.HasIcon ? IconSize + IconGap : 0f) + wordW + numW;
                    if (x > PadX && x + all > w - PadX)
                    {
                        x = PadX;
                        y += FactRow;
                    }
                    if (f.HasIcon)
                    {
                        CommandArt.LayIcon(words, f.Icon, IconInk.Color, x, y + (FactRow - IconSize) / 2f, IconSize);
                        x += IconSize + IconGap;
                    }
                    Label.Make(words, f.Word, word, x, y, wordW + 2f, FactRow);
                    Label.Make(words, f.Number, number, x + wordW, y, numW + 2f, FactRow);
                    x += wordW + numW + FactGap;
                }
                y += FactRow + 4f;
                BoxGraphic.Make(words, "background: #00000033;", PadX, y, inner, 1.5f, "rule");
                y += 6f;
            }
            foreach (Line line in lines)
            {
                float px = line.Small ? 20.6f : 24f;
                TextStyle st = StoneArt.Prose(px, line.Color, line.Bold ? 700 : 400).WithLineHeight(px * 1.38f);
                float h = Ocb.TextHeight(line.Text, st, inner);
                Label.Make(words, line.Text, st, PadX, y, inner, h);
                y += h;
            }
            float tall = y + PadY;

            (float left, float foot, float nose) = CommandLayout.Slab(over, armed);
            RectTransform ground = Ui.Div(el, "stone", 0f, 0f, w, tall);
            BoxGraphic.Make(ground, CommandLayout.Low(over) ? ShadeOver : Shade, 6f, 6f, w - 12f, tall - 12f, "shade");
            PathGraphic.Make(ground, nose - NoseW / 2f, tall - 3f, NoseW, NoseH, "nose").AddFill(Nose, NoseInk);
            StoneArt.LayPanel(ground, StonePlate.Pale, w, tall, Corner);
            ground.SetAsFirstSibling();
            UiNode.Of(el).Place(left, foot - tall, w, tall);
            return el;
        }
    }
}
