// An event of a life that fights with techniques (encounters_and_rewards_v4.md §5; the look is battle-visual-v1.md §2.6):
// a slab of carved stone over the map, with the place on its left, and on its right what is there and what one can do.
// What the choice did is shown on the same slab.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Exploration;
using TMPro;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Explore
{
    public sealed partial class ExploreScene
    {
        // Stage px, from the slab's corner. The slab keeps the proportions of its picture.
        private const float DeedW = 1400f, DeedH = 888f, DeedPicX = 56f, DeedPicW = 560f, DeedX = 664f, DeedTextW = 656f, DeedTop = 62f,
            DeedBottom = 62f, DeedRowH = 88f, DeedGap = 12f, DeedPad = 40f;

        /// <summary>The slab with the place's picture and the title; returns where the words go on.</summary>
        private RectTransform OpenDeedSlab(string plateKind, int? nodeId, string title, IReadOnlyList<LegendEntry> legend, Func<KeyEvent, bool> keys, out float y)
        {
            RectTransform el = OpenPlate(new PlateOpts
            {
                Cls = "is-stone",
                W = DeedW,
                Ht = DeedH,
                X = (ExploreStyle.StageW - DeedW) / 2f,
                Y = HeaderBand.H + (ExploreStyle.StageH - HeaderBand.H - DeedH) / 2f,
                Kind = plateKind,
                HidesCarried = true,
                Legend = legend,
                Keys = keys,
            });
            if (!ArtImage.Lay(el, StoneArt.Part("stone-slab"), 0f, 0f, DeedW, DeedH, 0f, 0f, 1f, 1f, "stone"))
                BoxGraphic.Make(el, "background: #23292c; border: 2px solid #7f898d;", 0f, 0f, DeedW, DeedH, "ground").raycastTarget = false;
            LayPlace(el, nodeId);
            TextStyle head = StoneArt.Display(52f, StoneArt.Ink);
            Label.Make(el, title, head, DeedX, DeedTop, DeedTextW, head.LineHeight, "h2");
            y = DeedTop + head.LineHeight + 10f;
            return el;
        }

        private void LayPlace(RectTransform el, int? nodeId)
        {
            DungeonCore.Wood wood = Session.State.Map.Wood;
            MapArt art = MapArt.ForLayer(Session.State.Profile.BackdropLayer);
            if (nodeId == null || wood == null || art == null) return;
            int mark = wood.Place(nodeId.Value).Mark;
            Sprite large = ArtImage.Load(art.Large(mark));
            float h = DeedPicW * MapArt.LargeH / MapArt.LargeW;
            if (large) ArtImage.Lay(el, large, DeedPicX, (DeedH - h) / 2f, DeedPicW, h, 0f, 0f, 1f, 1f, "place");
            else ArtImage.Lay(el, ArtImage.Load(art.Mark(mark)), DeedPicX, (DeedH - DeedPicW) / 2f - 60f, DeedPicW, DeedPicW, 0f, 0f, 1f, 1f, "place");
        }

        private float DeedLine(RectTransform el, string text, TextStyle style, float y, float gap)
        {
            float h = Ocb.TextHeight(text, style, DeedTextW);
            Label.Make(el, text, style, DeedX, y, DeedTextW, h);
            return y + h + gap;
        }

        private void DrawDeeds(ScreenCard card, string key, Action<CardButton> act)
        {
            var legend = card.Buttons.Select((b, i) => new LegendEntry(b.Label, (i + 1).ToString(CultureInfo.InvariantCulture))).ToList();
            CardButton leave = card.Buttons[card.Buttons.Count - 1];
            RectTransform el = OpenDeedSlab(ExploreStyle.PlateChoice, Session.PendingEvent?.NodeId, card.Title, legend, e =>
            {
                int n = ResKeyNumber(e);
                CardButton pressed = n >= 1 && n <= card.Buttons.Count ? card.Buttons[n - 1] : e.Key == "Escape" ? leave : null;
                if (pressed != null) act(pressed);
                return pressed != null;
            }, out float y);
            Plate.Key = key;
            for (int i = 0; i < card.Lines.Count; i++)
                y = DeedLine(el, card.Lines[i], i == 0 ? StoneArt.Body(26f, StoneArt.Ink) : StoneArt.Body(22f, StoneArt.Dim), y, i == 0 ? 12f : 4f);
            int count = card.Buttons.Count;
            float room = DeedH - DeedBottom - y - 14f, h = Math.Min(DeedRowH, (room - (count - 1) * DeedGap) / count);
            float top = DeedH - DeedBottom - count * h - (count - 1) * DeedGap;
            for (int i = 0; i < count; i++)
            {
                CardButton b = card.Buttons[i];
                DeedButton(el, b.Label, b.Note, top + i * (h + DeedGap), h, () => act(b));
            }
            EventMusic(true);
            Heard(EventSounds.Of(Session.PendingEvent?.Kind), "uiClick");
        }

        private void DeedButton(RectTransform parent, string label, string note, float y, float h, Action press)
        {
            RectTransform el = Ui.Div(parent, "deed", DeedX, y, DeedTextW, h);
            ArtPlate plate = StoneArt.LayPlate(el, StonePlate.Plain, DeedTextW, h, 24f);
            TextStyle name = Narrowed(label, StoneArt.Display(29f, StoneArt.Ink)), text = Narrowed(note, StoneArt.Body(20f, StoneArt.Dim));
            float top = (h - name.LineHeight - (string.IsNullOrEmpty(note) ? 0f : text.LineHeight)) / 2f;
            TMP_Text n = Label.Make(el, label, name, DeedPad, top, DeedTextW - 2f * DeedPad, name.LineHeight, "strong");
            TMP_Text t = string.IsNullOrEmpty(note) ? null : Label.Make(el, note, text, DeedPad, top + name.LineHeight, DeedTextW - 2f * DeedPad, text.LineHeight);
            bool over = false, on = false;
            void Paint()
            {
                if (!plate) return;
                plate.Art = StoneArt.Plate(on ? StonePlate.Pale : over ? StonePlate.Hot : StonePlate.Plain);
                n.color = Materials.VertexColor(on ? StoneArt.Paper : StoneArt.Ink);
                if (t) t.color = Materials.VertexColor(on ? StoneArt.PaperDim : StoneArt.Dim);
            }
            ClickArea area = ClickArea.On(el);
            area.HoverChanged += v => { over = v; Paint(); };
            area.Click += _ => press();
            AddFocus(el, press, v => { on = v; Paint(); }, null, () => label);
        }

        /// <summary>A line too long for the button is set smaller, not broken.</summary>
        private static TextStyle Narrowed(string line, TextStyle style)
        {
            style.WhiteSpace = WhiteSpace.NoWrap;
            while (style.Size > 15f && !string.IsNullOrEmpty(line) && Ocb.TextWidth(line, style) > DeedTextW - 2f * DeedPad) style = style.WithSize(style.Size - 1f);
            return style;
        }

        private Promise DeedResult(EventOutcome outcome)
        {
            var src = new PromiseSource();
            bool closed = false;
            void Finish()
            {
                if (closed) return;
                closed = true;
                Expedition.CloseResult();
                EventMusic(false);
                Persist();
                ClosePlate();
                Render();
                Timeout(Dur(240), () => src.TryResolve());
            }
            RectTransform el = OpenDeedSlab(ExploreStyle.PlateResult, outcome.NodeId, outcome.Name, new[] { LegendEntry.Of(ExploreText.KeyEnter, ExploreText.BackToMap) }, e =>
            {
                if (e.Key != "Enter" && e.Key != "Escape") return false;
                Finish();
                return true;
            }, out float y);
            foreach (string line in outcome.Lines) y = DeedLine(el, line, StoneArt.Body(28f, StoneArt.Ink), y + 6f, 6f);
            DeedButton(el, ExploreText.BackToMap, null, DeedH - DeedBottom - 72f, 72f, Finish);
            Sfx("eventResolve", 80);
            return src.Promise;
        }

        /// <summary>A recorded sound, or a synthesised one while it has no recording.</summary>
        private void Heard(string recorded, string instead)
        {
            bool heard = false;
            try { heard = Audio != null && recorded != null && Audio.Play(recorded); }
            catch (Exception) { /* sound is optional */ }
            if (!heard) Sfx(instead);
        }

        private void EventMusic(bool on)
        {
            string map = MusicOf.Exploring(Session.State.Clock is { IsNight: true });
            try { Audio?.SetMusic(on ? MusicOf.Event : map, map); }
            catch (Exception) { /* sound is optional */ }
        }
    }
}
