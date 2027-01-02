// What the pack holds, opened from the header's bag or with I (Koudai-san, 2027-01-02): the pack laid open, with a sheet of paper for
// each kind of thing. To read only: an item is used from its frame in the header or beside the fight's moves. What stands on the sheets is
// Trial.Bridge's PackContents.
using System;
using System.Collections.Generic;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Header;
using Trial.Kit;
using Trial.Script;
using UnityEngine;

namespace Trial.Meta
{
    public sealed class PackCtx : MetaCtx
    {
        public IReadOnlyList<PackSection> Sections;
        public Action OnClose;
    }

    public sealed class PackPage : IOverlay
    {
        private const float BoardX = 160f, BoardY = 132f, BoardW = 1600f, BoardH = 820f;
        private const float SheetY = 118f, SheetH = 590f, SheetW = 478f, SheetGap = 23f, SheetX = 60f, PadX = 30f, PadY = 26f;
        private const float ListFoot = 16f;
        private const string FadeBelow = "linear-gradient(180deg, #000 88%, transparent)", FadeAbove = "linear-gradient(0deg, #000 88%, transparent)", FadeBoth = "linear-gradient(180deg, transparent, #000 12%, #000 88%, transparent)";
        private const float FrameSize = 72f, PictureSize = 50f, FrameGap = 16f, EntryGap = 18f;
        private const float CloseW = 194f, CloseH = 60f;
        private static readonly Rgba Cream = Rgba.Hex(0xf3e6cf);

        private readonly PackCtx _ctx;
        private readonly MetaSound _sound;
        private readonly RectTransform _root;
        private readonly SceneClock _clock;
        private Action _popKeys;
        private bool _closing, _destroyed;

        private PackPage(RectTransform host, PackCtx ctx)
        {
            _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
            _sound = MetaUtil.SoundOf(ctx);
            _root = MetaUtil.SceneRoot(host, "pack");
            _clock = MetaUtil.SceneClock(null, ctx.Stage);

            BoxGraphic shade = BoxGraphic.Make(_root, "background: #080a0cb8;", 0f, HeaderBand.H, MetaUtil.W, MetaUtil.H - HeaderBand.H, "shade");
            ClickArea.On(shade).Click += _ => Close();
            RectTransform board = Ui.Div(_root, "pack-board", BoardX, BoardY, BoardW, BoardH);
            PackArt.LayBoard(board, BoardW, BoardH);
            Hit.Area(board);   // a press on the pack stays on it

            TextStyle title = StoneArt.Display(44f, Cream);
            Label.Make(board, HeaderBand.PackWord, title, SheetX + 6f, 40f, null, null, "title");
            for (int i = 0; i < _ctx.Sections.Count; i++) LaySheet(board, _ctx.Sections[i], SheetX + i * (SheetW + SheetGap));
            MakeClose(board);

            Styler into = Styler.Of(UiNode.Of(board), o: 0f, y: 14f);
            _clock.Tween(into, new[] { ("o", 1f), ("y", 0f) }, 220f, Ease.Out).Forget();
            _popKeys = KeyStack.Push(OnKey);
            HeaderOpen.Opened(HeaderButtonKind.Pack, Close);
        }

        public static IOverlay Mount(RectTransform host, PackCtx ctx) => new PackPage(host, ctx);

        private static void LaySheet(RectTransform board, PackSection section, float x)
        {
            const float inner = SheetW - 2f * PadX, textX = PadX + FrameSize + FrameGap, textW = SheetW - PadX - textX;
            RectTransform sheet = Ui.Div(board, "sheet", x, SheetY, SheetW, SheetH);
            PackArt.LayPaper(sheet, SheetW, SheetH, 34f);
            TextStyle head = StoneArt.Display(30f, PackArt.PaperInk), hint = StoneArt.Prose(18f, PackArt.PaperSub), name = StoneArt.Display(25f, PackArt.PaperInk).WithLineHeight(34f),
                count = StoneArt.Number(24f, PackArt.PaperRust).WithLineHeight(34f), text = StoneArt.Prose(19f, PackArt.PaperInk).WithLineHeight(27f);
            text.WhiteSpace = WhiteSpace.PreLine;
            float y = PadY;
            Label.Make(sheet, section.Name, head, PadX, y, null, null, "name");
            y += head.LineHeight;
            Label.Make(sheet, section.Hint, hint, PadX, y, inner, hint.LineHeight, "hint");
            y += hint.LineHeight + 8f;
            BoxGraphic.Make(sheet, "background: #76664a;", PadX, y, inner, 1.5f, "rule");
            y += 18f;
            if (section.Entries.Count == 0) Label.Make(sheet, section.Empty, text, PadX, y, inner, text.LineHeight, "none");
            // more than the sheet holds rolls under the pointer's wheel
            ScrollArea list = ScrollArea.Make(sheet, "entries", 0f, y - 4f, SheetW, SheetH - y + 4f - ListFoot);
            y = 4f;
            foreach (PackEntry entry in section.Entries)
            {
                RectTransform frame = Ui.Div(list.Content, "frame", PadX, y, FrameSize, FrameSize);
                Sprite leather = PackArt.Slot(false, true);
                if (leather) ArtPlate.Make(frame, leather, 0f, 0f, FrameSize, FrameSize, name: "leather");
                else BoxGraphic.Make(frame, HeaderBand.Css.Slot, 0f, 0f, FrameSize, FrameSize, "leather");
                const float at = (FrameSize - PictureSize) / 2f;
                if (entry.Id.Length == 0 || !ItemPicture.Make(frame, entry.Id, at, at, PictureSize)) LayIcon(frame, entry.Id == PackContents.PageArt, at);

                float countW = entry.Count.Length > 0 ? Ocb.TextWidth(entry.Count, count) + 2f : 0f, wide = Ocb.TextWidth(entry.Name, name), room = textW - countW - 8f;
                TextStyle fitted = wide > room ? name.WithSize(name.Size * room / wide, name.LineHeight) : name;
                Label.Make(list.Content, entry.Name, fitted, textX, y - 2f, room + 2f, name.LineHeight, "entry");
                if (countW > 0f) Label.Make(list.Content, entry.Count, count, textX + textW - countW, y - 2f, countW, count.LineHeight, "count");
                float th = Ocb.TextHeight(entry.Text, text, textW);
                Label.Make(list.Content, entry.Text, text, textX, y + name.LineHeight, textW, th, "text");
                y += Math.Max(FrameSize, name.LineHeight + th) + EntryGap;
            }
            list.ScrollHeight = y;
            list.SetFades(FadeBelow, FadeAbove, FadeBoth);
        }

        /// <summary>What is no item and has no picture: a flame for a 火種, an open book for the pages.</summary>
        private static void LayIcon(RectTransform frame, bool pages, float at)
        {
            var icon = new IconDef(pages ? "pack-pages" : "pack-ember", pages ? HeaderBand.Icons.Journal : Flame, IconDef.Box24, !pages);
            Ui.Place(PathGraphic.Icon(frame, icon, PictureSize, pages ? Cream : StoneArt.Amber).rectTransform, at, at);
        }

        private const string Flame = "M12 3c1 4 5 6 5 11a5 5 0 0 1-10 0c0-3 2-4 2-7c2 1 3 2 3 4c1-2 1-5 0-8z";

        private void MakeClose(RectTransform board)
        {
            RectTransform el = Ui.Div(board, "close", BoardW - SheetX - CloseW, BoardH - CloseH - 32f, CloseW, CloseH);
            ArtPlate plate = StoneArt.LayPlate(el, StonePlate.Plain, CloseW, CloseH);
            TextStyle st = StoneArt.Display(27f, StoneArt.Ink);
            float w = Ocb.TextWidth(MetaText.Close, st);
            Label.Make(el, MetaText.Close, st, (CloseW - w) / 2f, (CloseH - st.LineHeight) / 2f, w + 2f, st.LineHeight);
            ClickArea area = ClickArea.On(el);
            area.HoverChanged += on => { if (plate) plate.Art = StoneArt.Plate(on ? StonePlate.Hot : StonePlate.Plain); };
            area.Click += _ => Close();
        }

        private bool OnKey(KeyEvent e)
        {
            if (_closing) return true;
            switch (e.Key)
            {
                case "Escape": case "i": case "I": case "Enter":
                    if (!e.Repeat) Close();
                    return true;
                default: return MetaUtil.ModalSwallow(e);
            }
        }

        public void Close()
        {
            if (_closing || _destroyed) return;
            _closing = true;
            _sound.Play("uiClick");
            // The press came from a part this takes away.
            Microtasks.Post(() => _ctx.OnClose?.Invoke());
        }

        public void Destroy()
        {
            HeaderOpen.Gone(Close);
            if (_destroyed) return;
            _destroyed = true;
            _popKeys?.Invoke();
            _popKeys = null;
            _clock.Stop();
            Ui.Remove(_root);
        }

        public void Refresh() { }
    }
}
