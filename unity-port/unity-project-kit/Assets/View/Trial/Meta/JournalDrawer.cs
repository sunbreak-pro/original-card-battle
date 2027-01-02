// 手記 (ui-design-base-v1 §6.4; what stands on its pages is JournalMarks' and JournalBookOf's): an open paper book under the
// header band, the same in the battle, on the map and at the base. Cloth bookmarks stand out of its right edge, one to a
// kind of record; the open one shows the slips of its pages. Words that do not fit the two pages go on overleaf. It closes
// with its button, J, Esc or a click beside the book.
//
// It departs from scenes/meta/journal.js, whose drawer and tabs it replaces; the memo sheet is still that file's.
//
// The memo sheet (the JS textarea) is a TMP_InputField: Japanese input goes through the IME. TMP_InputField reads the
// composition from the input module's BaseInput, whose stock implementation is the legacy Input class; while the sheet
// has the focus, JournalMemoIme (below) stands in for it with the Input System's own IME API (Keyboard.
// onIMECompositionChange / SetIMEEnabled / SetIMECursorPosition), so composition shows in the sheet under the
// "Input System only" setting. KeyStack already keeps every key but Escape away from the screens while the sheet is
// focused (journal.js:260 stopPropagation) and turns the IME on for it.
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Header;
using Trial.Kit;
using Trial.Script;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Trial.Meta
{
    public sealed class JournalDrawer : IOverlay
    {
        /// <summary>meta.css:428-431 .ocbg-meta-memo-sheet (the textarea).</summary>
        public const string MemoSheetCss = "display: block; width: 100%; flex: 1; min-height: 360px; margin-top: 12px; padding: 4px 6px; resize: none; border: 0; outline: none; border-radius: 0; background-color: transparent; color: var(--washi-ink); caret-color: var(--washi-ink); font: 400 20px/36px var(--font-display); letter-spacing: .04em; background-image: linear-gradient(180deg, transparent 35px, color-mix(in srgb, var(--washi-ink) 22%, transparent) 35px, color-mix(in srgb, var(--washi-ink) 22%, transparent) 36px); background-size: 100% 36px; background-attachment: local;";
        /// <summary>meta.css:433 .ocbg-meta-memo-sheet:focus.</summary>
        public const string MemoFocusCss = "background-color: color-mix(in srgb, var(--washi-ink) 4%, transparent);";

        /// <summary>The colour the memo sheet's text inherits (meta.css:268 .ocbg-meta-washi).</summary>
        private const string WashiColorCss = "color: var(--washi-ink);";

        // The prototype's index.html .jr, in stage px.
        private const float MarkX = 1588f, MarksY = 134f, GroupW = 260f, GroupH = 68f, GroupStep = 78f, GroupPad = 54f, GroupIcon = 38f, GroupOut = 22f;
        private const float SlipW = 220f, SlipOnW = 250f, SlipH = 52f, SlipStep = 58f, SlipPad = 58f, SlipIcon = 30f, SlipsGap = 10f, HoverOut = 8f;
        private const float CloseX = 1690f, CloseY = 988f, CloseW = 194f, CloseH = 66f;
        private const float RanksY = 374f, RankGap = 36f, RankRowH = 134f, RowGap = 12f;
        private const float LeavesY = 966f, LeavesH = 40f, PictureH = 300f, ItemSize = 76f, LinkH = 54f;

        private static readonly Rgba Ink = Rgba.Hex(0x1e1810), Sub = Rgba.Hex(0x382e21), Rust = Rgba.Hex(0x5a2702), Cloth = Rgba.Hex(0xf3ecda), Engraved = Rgba.Hex(0x6b6b6b);
        private const string FrameCss = "box-sizing: border-box; border: 2px solid #76664a; background: #ece0c280;", EmptyCss = "box-sizing: border-box; border: 2px dashed #76664aaa;", LackingCss = "box-sizing: border-box; border: 2px dashed #76664a; background: #ece0c240;";

        private readonly JournalCtx _ctx;
        private readonly MetaSound _sound;
        private readonly RectTransform _root, _marks, _words;
        private readonly SceneClock _clock;
        private readonly IReadOnlyList<JournalGroup> _groups;
        private readonly Dictionary<JournalGroup, JournalSpread> _last = new Dictionary<JournalGroup, JournalSpread>();
        private readonly Styler _bookIn, _shadeIn;
        private bool _alive = true, _destroyed, _closing;
        private JournalSpread _spread;
        private int _leaf, _leaves = 1;
        private Action _popKeys;

        // the memo (js: scenes/meta/journal.js:233-238)
        private string _memoText;
        private bool _memoTimer;
        private int _memoToken;
        private MemoSheet _sheet;

        private JournalDrawer(RectTransform host, JournalCtx ctx)
        {
            _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
            _sound = MetaUtil.SoundOf(ctx);
            _root = MetaUtil.SceneRoot(host, "journal");
            _clock = MetaUtil.SceneClock(null, ctx.Stage);
            _memoText = ctx.Memo ?? "";
            global::Trial.Script.JournalCtx script = ScriptCtx(ctx);
            global::Journal.JournalBook book = JournalBookOf.BookOf(script);
            _groups = JournalMarks.Of(script, book);
            _spread = First(book);

            BoxGraphic shade = BoxGraphic.Make(_root, "background: #080a0cb8;", 0f, HeaderBand.H, MetaUtil.W, MetaUtil.H - HeaderBand.H, "shade");
            shade.raycastTarget = true;
            ClickArea.On(shade).Click += _ => Close();

            RectTransform all = Ui.Div(_root, "journal-book", 0f, 0f, MetaUtil.W, MetaUtil.H);
            RectTransform paper = Ui.Div(all, "paper", JournalBookOf.BookX, JournalBookOf.BookY, JournalBookOf.BookW, JournalBookOf.BookH);
            if (!LaySheet(paper, "book")) BoxGraphic.Make(paper, "background: #b8a67c; border: 2px solid #3a2c1c;", 0f, 0f, JournalBookOf.BookW, JournalBookOf.BookH, "ground");
            Hit.Area(paper);   // a press on the pages stays on them
            _marks = Ui.Div(all, "marks", 0f, 0f, MetaUtil.W, MetaUtil.H);
            LaySheet(Ui.Div(all, "sheet", JournalBookOf.BookX, JournalBookOf.BookY, JournalBookOf.BookW, JournalBookOf.BookH), "sheet");
            _words = Ui.Div(all, "words", 0f, 0f, MetaUtil.W, MetaUtil.H);
            MakeClose(all);
            Draw(false);

            _bookIn = Styler.Of(UiNode.Of(all), o: 0f, y: 14f);
            _shadeIn = Styler.Of(UiNode.Of(shade.rectTransform), o: 0f);
            _clock.Tween(_bookIn, new[] { ("o", 1f), ("y", 0f) }, 220f, Ease.Out).Forget();
            _clock.Tween(_shadeIn, "o", 1f, 220f, Ease.Out).Forget();
            _sound.Play("journalOpen");
            _popKeys = KeyStack.Push(OnKey);
            HeaderOpen.Opened(HeaderButtonKind.Journal, Close);
            KeyStack.KeyDownCapture += OnKeyCapture;
        }

        /// <summary>
        /// The journal over `host` (the router's overlay layer, or the battle's journal host). ctx.OnClose runs when the
        /// closing ends; ctx.OnMemo gets the memo 400 ms after typing stops, on close and on destroy.
        /// </summary>
        public static IOverlay Mount(RectTransform host, JournalCtx ctx) => new JournalDrawer(host, ctx);

        /// <summary>The ctx JournalBookOf.BookOf reads; one without the enemies' pages gets Trial.Bridge's.</summary>
        private static global::Trial.Script.JournalCtx ScriptCtx(JournalCtx ctx)
        {
            global::Trial.Script.JournalCtx s = ctx.ToScript();
            if (s.HasEnemyPage == null && s.EnemyPage == null)
            {
                s.HasEnemyPage = EnemyPages.Has;
                s.EnemyPage = EnemyPages.Page;
            }
            return s;
        }

        /// <summary>The page asked for; in a battle its first enemy; else the 流派 in use, or the first page there is.</summary>
        private JournalSpread First(global::Journal.JournalBook book)
        {
            List<JournalSpread> all = _groups.SelectMany(g => g.Spreads).ToList();
            string enemy = book.Context == global::Journal.JournalContext.Battle ? book.Pages.FirstOrDefault(p => p.Tab == global::Journal.JournalTab.Enemy)?.Id : null;
            return all.FirstOrDefault(s => s.Id == _ctx.PageId) ?? all.FirstOrDefault(s => s.Id == enemy)
                ?? all.FirstOrDefault(s => _ctx.Commands && s.Id == JournalMarks.SchoolId(_ctx.School ?? "")) ?? all.First();
        }

        private static RawImage LaySheet(RectTransform parent, string name) =>
            ArtImage.Lay(parent, StoneArt.Part(name), 0f, 0f, JournalBookOf.BookW, JournalBookOf.BookH, 0f, 0f, 1f, 1f, name);

        private static TextStyle Body(float size, Rgba color, int weight = 400, float line = 1.45f) =>
            new TextStyle { Family = Family.Body, Weight = weight, Size = size, LineHeight = size * line, Color = color, WhiteSpace = WhiteSpace.PreLine, AutoPhrase = true };

        private static TextStyle TextOf(string css) => MetaStyle.Text(WashiColorCss + css);

        // ---- the bookmarks --------------------------------------------------------------------------------------------

        private JournalGroup GroupOf(JournalSpread spread) => _groups.First(g => g.Spreads.Contains(spread));

        /// <summary>What was written since the last look, until its page is turned to.</summary>
        private bool IsNew(JournalSpread spread) => _ctx.News != null && _ctx.News.ContainsKey(spread.Id) && !_turned.Contains(spread.Id);

        private readonly HashSet<string> _turned = new HashSet<string>();
        private const float SealSize = 24f;

        private void DrawMarks()
        {
            Ui.Clear(_marks);
            JournalGroup open = GroupOf(_spread);
            List<JournalSpread> slips = open.Slips.ToList();
            float room = CloseY - 12f - MarksY - _groups.Count * GroupStep - SlipsGap, step = Math.Min(SlipStep, room / Math.Max(1, slips.Count)), y = MarksY;
            foreach (JournalGroup g in _groups)
            {
                JournalGroup group = g;
                bool on = g == open;
                TextStyle name = StoneArt.Display(28f, Cloth);
                Mark("cloth-" + g.Cloth, g.Icon, g.Name, name, MarkX + (on ? GroupOut : 0f), y, GroupW, GroupH, GroupPad, GroupIcon, on, false,
                    !on && group.Spreads.Any(IsNew), () => Go(_last.TryGetValue(group, out JournalSpread last) ? last : group.Slips.First()));
                y += GroupStep;
                if (!on || slips.Count < 2) continue;
                foreach (JournalSpread s in slips)
                {
                    JournalSpread slip = s;
                    bool here = s == _spread || _spread.Under == s.Id, wordy = s.Name.Length > 5;
                    Mark("slip-" + g.Cloth + (here ? "-on" : ""), wordy ? "" : s.Icon, s.Name, StoneArt.Display(wordy ? 18f : 22f, here ? Ink : Cloth), MarkX, y,
                        here ? SlipOnW : SlipW, SlipH, wordy ? 50f : SlipPad, SlipIcon, false, here, IsNew(slip) || open.Spreads.Any(u => u.Under == slip.Id && IsNew(u)), () => Go(slip));
                    y += step;
                }
                y += SlipsGap;
            }
        }

        private void Mark(string art, string icon, string word, TextStyle style, float x, float y, float w, float h, float pad, float iconSize, bool bright, bool paper, bool news, Action press)
        {
            RectTransform el = Ui.Div(_marks, "bookmark", x, y, w, h);
            RawImage cloth = ArtImage.Lay(el, StoneArt.Part(art), 0f, 0f, w, h, 0f, 0f, 1f, 1f, art);
            if (!cloth) BoxGraphic.Make(el, paper ? "background: #d8cba8;" : "background: #3b4f66;", 0f, 0f, w, h, "ground");
            void Light(float k) { if (cloth) ArtFilter.On(cloth).SetInheritedFilter(new ColorFilter(k, 0f)); }
            if (bright) Light(1.25f);
            if (icon.Length > 0)
            {
                LayIcon(el, icon, pad, (h - iconSize) / 2f, iconSize, paper);
                pad += iconSize + 9f;
            }
            float room = w - pad - 16f, wide = Ocb.TextWidth(word, style);
            if (wide > room) style = style.WithSize(style.Size * room / wide, style.LineHeight);
            Label.Make(el, word, style, pad, (h - style.LineHeight) / 2f, room + 2f, style.LineHeight);
            if (news)
            {
                Sprite wax = PackArt.Part("seal");
                if (wax) ArtPlate.Make(el, wax, w - SealSize - 8f, -6f, SealSize, SealSize, name: "news");
                else BoxGraphic.Make(el, HeaderBand.Css.Seal, w - SealSize - 8f, -6f, SealSize, SealSize, "news");
            }
            ClickArea area = ClickArea.On(el);
            area.HoverChanged += over =>
            {
                if (bright || paper || !el) return;
                Ui.Place(el, x + (over ? HoverOut : 0f), y);
                Light(over ? 1.35f : 1f);
            };
            area.Click += _ => press();
        }

        private static void LayIcon(RectTransform parent, string icon, float x, float y, float size, bool engraved = false)
        {
            if (icon.StartsWith("item:", StringComparison.Ordinal))
            {
                ItemPicture.Make(parent, icon.Substring("item:".Length), x, y, size);
                return;
            }
            RawImage art = ArtImage.Lay(parent, StoneArt.Part(icon), x, y, size, size, 0f, 0f, 1f, 1f, "icon");
            if (art && engraved) art.color = Materials.VertexColor(Engraved);
        }

        private void MakeClose(RectTransform parent)
        {
            RectTransform el = Ui.Div(parent, "close", CloseX, CloseY, CloseW, CloseH);
            ArtPlate plate = StoneArt.LayPlate(el, StonePlate.Plain, CloseW, CloseH);
            TextStyle st = StoneArt.Display(27f, StoneArt.Ink);
            float w = Ocb.TextWidth(MetaText.Close, st);
            Label.Make(el, MetaText.Close, st, (CloseW - w) / 2f, (CloseH - st.LineHeight) / 2f, w + 2f, st.LineHeight);
            ClickArea area = ClickArea.On(el);
            area.HoverChanged += on => { if (plate) plate.Art = StoneArt.Plate(on ? StonePlate.Hot : StonePlate.Plain); };
            area.Click += _ => Close();
        }

        // ---- turning --------------------------------------------------------------------------------------------------

        private void Go(JournalSpread to, int leaf = 0)
        {
            if (to == null || _closing || (to == _spread && leaf == _leaf)) return;
            _spread = to;
            _leaf = leaf;
            _sound.Play("nodeHover");
            // The press came from a part this takes away.
            Microtasks.Post(() => { if (_alive) Draw(true); });
        }

        /// <summary>The next or the previous pages: the spread's other leaves first, then the spread beside it, over the groups.</summary>
        private void Step(int by)
        {
            if (_leaf + by >= 0 && _leaf + by < _leaves)
            {
                Go(_spread, _leaf + by);
                return;
            }
            List<JournalSpread> all = _groups.SelectMany(g => g.Spreads).ToList();
            int at = all.IndexOf(_spread) + by;
            if (at >= 0 && at < all.Count) Go(all[at]);
        }

        private void Draw(bool animate)
        {
            _last[GroupOf(_spread)] = _spread;
            _turned.Add(_spread.Id);
            DrawMarks();
            _sheet?.Dispose();
            _sheet = null;
            Ui.Clear(_words);
            RectTransform words = Ui.Div(_words, "spread", 0f, 0f, MetaUtil.W, MetaUtil.H);
            List<List<(JournalBlock Block, float Y)>> columns = Flow();
            _leaves = Math.Max(1, (columns.Count + 1) / 2);
            _leaf = Math.Min(_leaf, _leaves - 1);
            for (int side = 0; side < 2; side++)
            {
                int column = _leaf * 2 + side;
                if (column >= columns.Count) break;
                foreach ((JournalBlock block, float y) in columns[column]) Lay(words, block, side == 0 ? JournalBookOf.LeftX : JournalBookOf.RightX, y);
            }
            if (_spread.Ranks != null) DrawRanks(words);
            if (_leaves > 1) DrawLeaves(words);
            if (animate)
            {
                Styler s = Styler.Of(words, o: 0f, y: 8f);
                _clock.Tween(s, new[] { ("o", 1f), ("y", 0f) }, 200f, Ease.Out).Forget();
            }
        }

        private void DrawLeaves(RectTransform words)
        {
            TextStyle st = Body(22f, Sub, 700);
            string at = JournalMarks.LeafOf(_leaf + 1, _leaves);
            float right = JournalBookOf.RightX + JournalBookOf.PageW, atW = Ocb.TextWidth(at, st);
            void Turn(string word, float x, float w, int by)
            {
                bool can = _leaf + by >= 0 && _leaf + by < _leaves;
                RectTransform el = Ui.Div(words, "turn", x, LeavesY, w, LeavesH);
                if (!can) UiNode.Of(el).Opacity = .35f;
                TextMeshProUGUI text = Label.Make(el, word, st, 0f, (LeavesH - st.LineHeight) / 2f, w + 2f, st.LineHeight);
                if (!can) return;
                ClickArea area = ClickArea.On(el);
                area.HoverChanged += over => { if (text) text.color = Materials.VertexColor(over ? Rust : Sub); };
                area.Click += _ => Go(_spread, _leaf + by);
            }
            float nextW = Ocb.TextWidth(JournalMarks.NextLeaf, st), prevW = Ocb.TextWidth(JournalMarks.PreviousLeaf, st);
            Turn(JournalMarks.NextLeaf, right - nextW, nextW, 1);
            Label.Make(words, at, st, right - nextW - 26f - atW, LeavesY + (LeavesH - st.LineHeight) / 2f, atW + 2f, st.LineHeight);
            Turn(JournalMarks.PreviousLeaf, right - nextW - atW - 52f - prevW, prevW, -1);
        }

        // ---- laying the words out -------------------------------------------------------------------------------------

        /// <summary>The spread's blocks with their tops, page by page: left, right, and on overleaf.</summary>
        private List<List<(JournalBlock Block, float Y)>> Flow()
        {
            const float bottom = LeavesY - 8f;
            var columns = new List<List<(JournalBlock, float)>> { new List<(JournalBlock, float)>() };
            float y = JournalBookOf.PageTop;
            void Turn()
            {
                if (columns.Count == 1 && _spread.Right != null) columns.Add(RightPage());
                columns.Add(new List<(JournalBlock, float)>());
                y = JournalBookOf.PageTop;
            }
            for (int i = 0; i < _spread.Blocks.Count; i++)
            {
                JournalBlock b = _spread.Blocks[i];
                bool first = columns[columns.Count - 1].Count == 0;
                float gap = first ? 0f : GapOver(b), h = HeightOf(b);
                // A section's name does not stand alone at the foot of a page.
                float with = b.Kind == JournalBlockKind.Heading && i + 1 < _spread.Blocks.Count ? GapOver(_spread.Blocks[i + 1]) + HeightOf(_spread.Blocks[i + 1]) : 0f;
                if (!first && y + gap + h + with > bottom)
                {
                    Turn();
                    gap = 0f;
                }
                columns[columns.Count - 1].Add((b, y + gap));
                y += gap + h;
            }
            if (columns.Count == 1 && _spread.Right != null) columns.Add(RightPage());
            return columns;
        }

        private List<(JournalBlock, float)> RightPage()
        {
            var page = new List<(JournalBlock, float)>();
            float y = JournalBookOf.PageTop;
            foreach (JournalBlock b in _spread.Right)
            {
                if (page.Count > 0) y += GapOver(b);
                page.Add((b, y));
                y += HeightOf(b);
            }
            return page;
        }

        private static float GapOver(JournalBlock b) => b.Kind == JournalBlockKind.Heading ? 20f : b.Kind == JournalBlockKind.Entry ? 10f : 12f;

        private static readonly TextStyle TitleStyle = StoneArt.Display(50f, Ink).WithLineHeight(62f), HeadingStyle = StoneArt.Display(24f, Ink).WithLineHeight(30f),
            EntryName = StoneArt.Display(26f, Ink).WithLineHeight(34f), EntryAside = Body(19f, Sub, 700), EntryText = Body(20f, Ink), EntryStrong = Body(20f, Rust, 700), Prose = Body(22f, Ink, 400, 1.55f), SchoolProse = Body(19f, Ink, 400, 1.4f);
        private const float EntryPadX = 14f, EntryPadY = 9f;

        private static float EntryTextW(JournalBlock b) => JournalBookOf.PageW - EntryPadX * 2f - (b.Icon.Length > 0 ? ItemSize + 14f : 0f);

        // A 流派's page keeps its room for the frames under the words.
        private TextStyle TextStyleHere => _spread.Ranks != null ? SchoolProse : Prose;

        private float HeightOf(JournalBlock b)
        {
            switch (b.Kind)
            {
                case JournalBlockKind.Title: return TitleStyle.LineHeightPx;
                case JournalBlockKind.Heading: return HeadingStyle.LineHeightPx + 8f;
                case JournalBlockKind.Text: return Ocb.TextHeight(b.Text, TextStyleHere, JournalBookOf.PageW);
                case JournalBlockKind.Picture: return PictureOf(b) ? PictureH : 0f;
                case JournalBlockKind.Link: return LinkH;
                case JournalBlockKind.Memo: return LeavesY - JournalBookOf.PageTop;
                default:
                    float w = EntryTextW(b), h = EntryName.LineHeightPx + Lines(b.Text, EntryText, w) + Lines(b.Strong, EntryStrong, w);
                    return EntryPadY * 2f + (b.Icon.Length > 0 ? Math.Max(h, ItemSize) : h);
            }
        }

        private static float Lines(string text, TextStyle style, float w) => text.Length == 0 ? 0f : Ocb.TextHeight(text, style, w);

        private Sprite PictureOf(JournalBlock b) => b.Icon.Length > 0 ? _ctx.EnemyPicture?.Invoke(b.Icon) : null;

        private void Lay(RectTransform words, JournalBlock b, float x, float y)
        {
            const float w = JournalBookOf.PageW;
            switch (b.Kind)
            {
                case JournalBlockKind.Title:
                {
                    float left = 0f, asideW = b.Aside.Length == 0 ? 0f : Ocb.TextWidth(b.Aside, EntryAside) + 2f;
                    if (b.Icon.Length > 0)
                    {
                        LayIcon(words, b.Icon, x, y, 60f, true);
                        left = 76f;
                    }
                    Fitted(words, b.Name, TitleStyle, x + left, y, w - left - (asideW > 0f ? asideW + 16f : 0f));
                    if (asideW > 0f) Label.Make(words, b.Aside, EntryAside, x + w - asideW, y + 26f, asideW, EntryAside.LineHeightPx);
                    return;
                }
                case JournalBlockKind.Heading:
                    Head(words, b.Name, x, y, w);
                    return;
                case JournalBlockKind.Text:
                    Label.Make(words, b.Text, TextStyleHere, x, y, w, Ocb.TextHeight(b.Text, TextStyleHere, w));
                    return;
                case JournalBlockKind.Picture:
                {
                    Sprite art = PictureOf(b);
                    if (!art || !(art.rect.width > 0f) || !(art.rect.height > 0f)) return;
                    float k = Math.Min(w / art.rect.width, PictureH / art.rect.height), pw = art.rect.width * k, ph = art.rect.height * k;
                    ArtImage.Lay(words, art, x + (w - pw) / 2f, y + PictureH - ph, pw, ph, 0f, 0f, 1f, 1f, "enemy");
                    return;
                }
                case JournalBlockKind.Link:
                {
                    RectTransform el = Ui.Div(words, "link", x, y, w, LinkH);
                    BoxGraphic ground = BoxGraphic.Make(el, FrameCss, 0f, 0f, w, LinkH, "frame");
                    float asideW = Ocb.TextWidth(b.Aside, EntryAside) + 2f;
                    Fitted(el, b.Name, EntryName, EntryPadX, (LinkH - EntryName.LineHeightPx) / 2f, w - EntryPadX * 2f - asideW - 12f);
                    Label.Make(el, b.Aside, EntryAside, w - EntryPadX - asideW, (LinkH - EntryAside.LineHeightPx) / 2f, asideW, EntryAside.LineHeightPx);
                    ClickArea area = ClickArea.On(el);
                    area.HoverChanged += over => { if (ground) ground.SetCss(FrameCss + (over ? "background: #f6eed8; border-color: #5a2702;" : "")); };
                    area.Click += _ => Go(_groups.SelectMany(g => g.Spreads).FirstOrDefault(s => s.Id == b.Target));
                    return;
                }
                case JournalBlockKind.Memo:
                    _sheet = new MemoSheet(this, words, x, y, w, LeavesY - y, _memoText, b.Text);
                    return;
                default:
                {
                    float h = HeightOf(b), left = b.Icon.Length > 0 ? ItemSize + 14f : 0f, tw = EntryTextW(b), ty = EntryPadY;
                    RectTransform el = BoxGraphic.Make(words, FrameCss, x, y, w, h, "entry").rectTransform;
                    if (left > 0f) LayIcon(el, b.Icon, EntryPadX, (h - ItemSize) / 2f, ItemSize);
                    float asideW = b.Aside.Length == 0 ? 0f : Ocb.TextWidth(b.Aside, EntryAside) + 2f;
                    Fitted(el, b.Name, EntryName, EntryPadX + left, ty, tw - (asideW > 0f ? asideW + 12f : 0f));
                    if (asideW > 0f) Label.Make(el, b.Aside, EntryAside, w - EntryPadX - asideW, ty + 4f, asideW, EntryAside.LineHeightPx);
                    ty += EntryName.LineHeightPx;
                    foreach ((string text, TextStyle style) in new[] { (b.Text, EntryText), (b.Strong, EntryStrong) })
                    {
                        float th = Lines(text, style, tw);
                        if (th > 0f) Label.Make(el, text, style, EntryPadX + left, ty, tw, th);
                        ty += th;
                    }
                    return;
                }
            }
        }

        private static void Head(RectTransform words, string name, float x, float y, float w)
        {
            Label.Make(words, name, HeadingStyle, x, y, w, HeadingStyle.LineHeightPx);
            BoxGraphic.Make(words, "background: #76664a;", x, y + HeadingStyle.LineHeightPx + 4f, w, 2f, "rule");
        }

        /// <summary>A name on one line, smaller where the room is short.</summary>
        private static void Fitted(RectTransform parent, string text, TextStyle style, float x, float y, float room)
        {
            float wide = Ocb.TextWidth(text, style);
            if (wide > room) style = style.WithSize(style.Size * room / wide, style.LineHeight);
            Label.Make(parent, text, style, x, y, Math.Max(room, 1f) + 2f, style.LineHeightPx);
        }

        /// <summary>A 流派's 派生技: the four ranks side by side, two to a page, a dashed frame for each one not found yet.</summary>
        private void DrawRanks(RectTransform words)
        {
            const float w = (JournalBookOf.PageW - RankGap) / 2f, inner = w - EntryPadX * 2f, foot = RanksY + 50f + 4f * RankRowH + 3f * RowGap;
            // The frames begin under the words above them and share what is left, as low as the longest words push them.
            float top = Math.Max(RanksY, Flow()[0].Max(b => b.Y + HeightOf(b.Block)) + 14f);
            int most = Math.Max(4, _spread.Ranks.Max(r => r.Chains.Count));
            float rowH = (foot - top - 50f - (most - 1) * RowGap) / most;
            for (int i = 0; i < _spread.Ranks.Count; i++)
            {
                (string rank, IReadOnlyList<JournalBlock> chains) = _spread.Ranks[i];
                float x = (i < 2 ? JournalBookOf.LeftX : JournalBookOf.RightX) + i % 2 * (w + RankGap), y = top;
                Head(words, rank, x, y, w);
                y += HeadingStyle.LineHeightPx + 20f;
                foreach (JournalBlock c in chains)
                {
                    RectTransform el = BoxGraphic.Make(words, c == null ? EmptyCss : c.Lacking ? LackingCss : FrameCss, x, y, w, rowH, c == null ? "unfound" : "chain").rectTransform;
                    y += rowH + RowGap;
                    if (c == null) continue;
                    TextStyle aside = Body(16f, Sub, 700), strong = Body(17f, Rust, 700, 1.38f), text = Body(18f, Ink, 400, 1.38f);
                    float asideW = c.Aside.Length == 0 ? 0f : Ocb.TextWidth(c.Aside, aside) + 2f, room = rowH - EntryPadY * 2f - 34f;
                    Fitted(el, c.Name, EntryName, EntryPadX, EntryPadY, inner - (asideW > 0f ? asideW + 8f : 0f));
                    if (asideW > 0f) Label.Make(el, c.Aside, aside, w - EntryPadX - asideW, EntryPadY + 7f, asideW, aside.LineHeightPx);
                    float strongH = Lines(c.Strong, strong, inner);
                    while (strongH + Lines(c.Text, text, inner) > room && text.Size > 14f) text = Body(text.Size - 1f, Ink, 400, 1.3f);
                    Label.Make(el, c.Strong, strong, EntryPadX, EntryPadY + 34f, inner, strongH);
                    Label.Make(el, c.Text, text, EntryPadX, EntryPadY + 34f + strongH, inner, Lines(c.Text, text, inner));
                }
            }
        }

        // ---- the memo -------------------------------------------------------------------------------------------------

        // js: scenes/meta/journal.js:235
        private void FlushMemo()
        {
            if (_memoTimer)
            {
                _memoTimer = false;
                _memoToken++;
            }
            if (_ctx.OnMemo == null) return;
            try { _ctx.OnMemo(_memoText); }
            catch (Exception e) { Debug.LogException(e); }
        }

        // js: scenes/meta/journal.js:254 (the textarea's input listener)
        private void OnMemoInput(string value)
        {
            _memoText = value ?? "";
            _memoTimer = true;
            int token = ++_memoToken;
            _clock.WaitReal(400f).Then(() =>
            {
                if (token == _memoToken && _memoTimer) FlushMemo();
            });
        }

        // ---- closing and the keys -------------------------------------------------------------------------------------

        // js: scenes/meta/journal.js:316
        /// <summary>The memo handed over, the book out (180 ms); then ctx.OnClose.</summary>
        public void Close() => CloseAsync().Forget();

        private async Promise CloseAsync()
        {
            if (_closing) return;
            _closing = true;
            FlushMemo();
            _sound.Play("journalClose");
            _clock.Tween(_shadeIn, "o", 0f, 180f, Ease.In).Forget();
            await _clock.Tween(_bookIn, new[] { ("o", 0f), ("y", 14f) }, 180f, Ease.In);
            if (_alive) _ctx.OnClose?.Invoke();
        }

        // js: scenes/meta/journal.js:333
        private bool OnKey(KeyEvent e)
        {
            if (_closing) return true;
            // the sheet's own keydown (journal.js:260): Esc leaves it and closes the book; while the IME composes, Esc is
            // the IME's (the browser's keydown says 'Process'). The input field may have seen the same Esc first this frame
            // (it deactivates itself but stays selected): the sheet is still left, so its ground goes at once.
            if (e.Key == "Escape" && _sheet != null && (_sheet.Focused || _sheet.Selected))
            {
                if (_sheet.Composing) return true;
                if (!e.Repeat)
                {
                    _sheet.Blur();
                    Close();
                }
                return true;
            }
            switch (e.Key)
            {
                // Only a fresh press closes: a held J or Esc repeats, and the screen under the book would open it again on
                // the next repeat (its openers ignore repeats too).
                case "Escape": case "j": case "J": if (!e.Repeat) Close(); return true;
                case "ArrowLeft": case "ArrowUp": Step(-1); return true;
                case "ArrowRight": case "ArrowDown": Step(1); return true;
                case "Tab": NextGroup(e.ShiftKey ? -1 : 1); return true;
                default: return MetaUtil.ModalSwallow(e);
            }
        }

        private void NextGroup(int by)
        {
            JournalGroup to = _groups[(_groups.ToList().IndexOf(GroupOf(_spread)) + by + _groups.Count) % _groups.Count];
            Go(_last.TryGetValue(to, out JournalSpread last) ? last : to.Slips.First());
        }

        /// <summary>
        /// Tab in the sheet: the browser moves the focus out of the textarea (its keydown stops the event, so the book's
        /// Tab does not step). KeyStack shows the capture listeners every key, the sheet's included.
        /// </summary>
        // js: scenes/meta/journal.js:260
        private void OnKeyCapture(KeyEvent e)
        {
            if (e.Key == "Tab" && _sheet != null && _sheet.Focused && !_closing) _sheet.Blur();
        }

        // js: scenes/meta/journal.js:347
        public void Destroy()
        {
            HeaderOpen.Gone(Close);
            if (_destroyed) return;
            _destroyed = true;
            _alive = false;
            if (_memoTimer) FlushMemo();
            _popKeys?.Invoke();
            _popKeys = null;
            KeyStack.KeyDownCapture -= OnKeyCapture;
            _sheet?.Dispose();
            _sheet = null;
            _clock.Stop();
            Ui.Remove(_root);
        }

        public void Refresh() { }

        // ---- the memo sheet (the textarea) ---------------------------------------------------------------------------

        /// <summary>
        /// textarea.ocbg-meta-memo-sheet as a TMP_InputField: Shippori 400 20px/36px, .04em, washi-ink text and caret,
        /// padding 4 6, a ruled line every 36px that scrolls with the text (background-attachment: local), the page's empty
        /// line as the placeholder (.55), washi-ink 4% while focused, and the textarea's own 8px steel scrollbar when the
        /// text outgrows it. Typing reaches OnMemoInput (journal.js:254).
        /// </summary>
        private sealed class MemoSheet
        {
            private const float SheetScrollW = 8f;
            private readonly JournalDrawer _owner;
            private readonly float _w, _h;
            private readonly RectTransform _rt;
            private readonly BoxGraphic _bg, _rules, _thumb;
            private readonly TextMeshProUGUI _text, _placeholder;
            private readonly JournalMemoInput _input;
            private readonly JournalMemoIme _ime;
            private readonly TextStyle _style;
            private readonly float _marginTop, _marginRight;
            private BaseInputModule _module;
            private BaseInput _prevOverride;
            private bool _over;
            private bool _disposed;

            public MemoSheet(JournalDrawer owner, RectTransform parent, float x, float y, float w, float h, string text, string placeholder)
            {
                _owner = owner;
                _w = w;
                _h = h;
                _rt = Ui.Div(parent, "ocbg-meta-memo-sheet", x, y, w, h);
                GameObject go = _rt.gameObject;
                go.SetActive(false);

                // background-color (transparent; washi-ink 4% on :focus), the element's own box: it takes the pointer
                _bg = BoxGraphic.On(_rt, "background-color: transparent;");
                _bg.raycastTarget = true;

                // the scrolling area (the padding box clips the text)
                RectTransform area = Ui.Div(_rt, "text-area");
                Ui.Fill(area);
                area.gameObject.AddComponent<RectMask2D>();

                // background-image + background-size: the ruled lines, moved with the text (Sync)
                _rules = BoxGraphic.Make(area, MemoSheetCss, 0f, 0f, w, h, "rules");

                _style = TextOf(MemoSheetCss);
                _style.WhiteSpace = WhiteSpace.PreWrap;   // a textarea's white-space
                TextStyle ph = _style.Clone();
                ph.Color = DsTokens.WashiInk.MulAlpha(0.55f);   // MemoPlaceholderCss: color washi-ink, opacity .55
                _placeholder = NewText(area, "placeholder", ph);
                _placeholder.text = placeholder ?? "";
                _text = NewText(area, "text", _style);
                LabelState st = Label.StateOf(_text);
                _marginTop = st.HalfLeading + 4f;    // padding-top 4
                _marginRight = 6f + st.MarginRight; // padding-right 6 (+ the trailing letter-spacing)
                SetMargins(_placeholder, false);
                SetMargins(_text, false);

                // ::-webkit-scrollbar (8px) and its thumb (meta.css:24-25: steel, radius 4)
                _thumb = BoxGraphic.Make(_rt, MetaStyle.ScrollbarThumbCss, w - SheetScrollW, 0f, SheetScrollW, 18f, "thumb");
                _thumb.gameObject.SetActive(false);

                _ime = go.AddComponent<JournalMemoIme>();
                _input = go.AddComponent<JournalMemoInput>();
                _input.transition = Selectable.Transition.None;
                _input.navigation = new Navigation { mode = Navigation.Mode.None };
                _input.targetGraphic = _bg;
                _input.textViewport = area;
                _input.textComponent = _text;
                _input.placeholder = _placeholder;
                _input.lineType = TMP_InputField.LineType.MultiLineNewline;
                _input.richText = false;
                _input.restoreOriginalTextOnEscape = false;
                _input.onFocusSelectAll = false;
                // A blurred textarea shows no caret and no selection. With resetOnDeActivation false TMP keeps the selection
                // "still active" after a deselect (Tab, a click elsewhere) and goes on blinking the caret in the unfocused sheet.
                _input.resetOnDeActivation = true;
                _input.customCaretColor = true;
                _input.caretBlinkRate = 1000f / 1060f;   // Chrome on Windows: the system's 530 ms on, 530 ms off
                ApplyColors();
                _input.SetTextWithoutNotify(text ?? "");
                _input.onValueChanged.AddListener(OnValue);
                _input.onSelect.AddListener(_ => OnFocus(true));
                _input.onDeselect.AddListener(_ => OnFocus(false));
                Materials.GammaEncodingChanged += ApplyColors;
                Canvas.willRenderCanvases += Sync;
                go.SetActive(true);
                // TMP_InputField.OnEnable put its caret (and selection) object first under the viewport; the ruled lines are
                // the textarea's background and go under it, as Chrome paints background, selection, text, caret.
                _rules.rectTransform.SetAsFirstSibling();
                Measure(text ?? "");
            }

            /// <summary>The sheet has the keyboard (:focus).</summary>
            public bool Focused => !_disposed && _input && _input.isFocused;

            /// <summary>The EventSystem still has the sheet selected (the field deactivates itself on its own Esc and stays selected).</summary>
            public bool Selected
            {
                get
                {
                    if (_disposed || !_input) return false;
                    EventSystem es = EventSystem.current;
                    return es && es.currentSelectedGameObject == _input.gameObject;
                }
            }

            /// <summary>The IME is composing (or just stopped: its Esc cancels the composition, not the drawer).</summary>
            public bool Composing => _ime && _ime.Composing;

            private static TextMeshProUGUI NewText(RectTransform parent, string name, TextStyle style)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.layer = parent.gameObject.layer;
                var rt = (RectTransform)go.transform;
                rt.SetParent(parent, false);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0f, 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                var t = go.AddComponent<TextMeshProUGUI>();
                Label.Apply(t, style);
                t.raycastTarget = false;
                return t;
            }

            private void SetMargins(TMP_Text t, bool scrollbar) =>
                t.margin = new Vector4(6f, _marginTop, _marginRight + (scrollbar ? SheetScrollW : 0f), 4f);

            private void ApplyColors()
            {
                if (!_input) return;
                _input.caretColor = Materials.VertexColor(DsTokens.WashiInk);              // caret-color: var(--washi-ink)
                _input.selectionColor = Materials.VertexColor(Rgba.Bytes(168, 206, 255, 0.75f));
            }

            // js: scenes/meta/journal.js:254
            private void OnValue(string value)
            {
                Measure(value);
                _owner.OnMemoInput(value);
            }

            /// <summary>
            /// Whether the text outgrows the sheet laid out at its full width (padding 6 + 6): the textarea then shows its
            /// scrollbar and wraps 8px narrower. Text that fits at the full width shows none.
            /// </summary>
            private void Measure(string value)
            {
                float inner = Math.Max(1f, _w - 12f);
                bool over = !string.IsNullOrEmpty(value) && TextMeasure.Height(value, _style, inner) + 8f > _h + 0.5f;
                if (over == _over) return;
                _over = over;
                SetMargins(_text, over);
            }

            private void OnFocus(bool on)
            {
                if (_disposed) return;
                if (_bg) _bg.SetCss("background-color: transparent;" + (on ? MemoFocusCss : ""));
                if (on) InstallIme();
                else RemoveIme();
            }

            /// <summary>The Input System's IME in place of the legacy Input class's while the sheet is focused.</summary>
            private void InstallIme()
            {
                EventSystem es = EventSystem.current;
                BaseInputModule m = es ? es.currentInputModule : null;
                if (!m || !_ime) return;
                if (m.inputOverride != _ime)
                {
                    _prevOverride = m.inputOverride;
                    m.inputOverride = _ime;
                }
                _module = m;
                _ime.Hook();
            }

            private void RemoveIme()
            {
                if (_module && _module.inputOverride == _ime) _module.inputOverride = _prevOverride;
                _module = null;
                _prevOverride = null;
                if (_ime) _ime.Unhook();
            }

            /// <summary>textarea.blur().</summary>
            public void Blur()
            {
                if (!_input) return;
                EventSystem es = EventSystem.current;
                if (es && es.currentSelectedGameObject == _input.gameObject) es.SetSelectedGameObject(null);
                else _input.DeactivateInputField();
            }

            /// <summary>
            /// Every frame after the canvases' rebuild (the input field has placed its text by then): the ruled lines follow
            /// the text's scroll (background-attachment: local) over the whole scrolled area, and the thumb follows it.
            /// </summary>
            private void Sync()
            {
                if (!_rt || !_text)
                {
                    // destroyed without Dispose (the play session ended): a static event outlives it with domain reload off
                    Canvas.willRenderCanvases -= Sync;
                    return;
                }
                if (_disposed) return;
                float top = Math.Max(0f, _text.rectTransform.anchoredPosition.y);
                int lines = _text.textInfo != null ? _text.textInfo.lineCount : 0;
                float scrollH = Math.Max(_h, lines * _style.LineHeightPx + 8f);
                bool show = _over && scrollH > _h + 0.5f;
                // the background fills the padding box: with the scrollbar shown, its 8px gutter (track transparent) has no lines
                Ui.Place(_rules.rectTransform, 0f, -top, show ? _w - SheetScrollW : _w, scrollH + _style.LineHeightPx);
                if (_thumb.gameObject.activeSelf != show) _thumb.gameObject.SetActive(show);
                if (!show) return;
                float len = Math.Max(18f, _h * _h / scrollH);
                float max = scrollH - _h;
                float ty = max > 0f ? Math.Min(1f, top / max) * (_h - len) : 0f;
                Ui.Place(_thumb.rectTransform, _w - SheetScrollW, ty, SheetScrollW, len);
            }

            public void Dispose()
            {
                if (_disposed) return;
                if (_input && _input.isFocused) Blur();
                RemoveIme();
                _disposed = true;
                Canvas.willRenderCanvases -= Sync;
                Materials.GammaEncodingChanged -= ApplyColors;
                EventSystem es = EventSystem.current;
                if (es && _rt && es.currentSelectedGameObject && es.currentSelectedGameObject.transform.IsChildOf(_rt)) es.SetSelectedGameObject(null);
            }
        }
    }

    /// <summary>
    /// The memo sheet's input field, typed into as a textarea is: the Tab key types no tab character (Tab moves the focus
    /// out); Shift+Enter breaks the line as Enter does (TMP turns it into a vertical tab, which it drops); a pasted CR LF
    /// is one line break (the textarea's value normalizes line breaks to LF). The wheel moves the sheet
    /// 100px a notch, as Chrome's wheel does.
    /// </summary>
    [AddComponentMenu("")]
    internal sealed class JournalMemoInput : TMP_InputField
    {
        // KeyPressed hands the typed character here first: '\t' is the Tab key, '\v' is Shift+Enter.
        protected override bool IsValidChar(char c) => c != '\t' && (c == '\v' || base.IsValidChar(c));

        // Every character inserted comes through here (typed, committed by the IME, pasted).
        protected override void Append(char input)
        {
            if (input == '\r') return;          // pasted CR LF: the LF that follows is the line break
            if (input == '\v') input = '\n';    // Shift+Enter
            base.Append(input);
        }

        public override void OnScroll(PointerEventData eventData)
        {
            if (!textComponent || !textViewport) return;
            float content = textComponent.preferredHeight, view = textViewport.rect.height;
            float max = content - view;
            float down = -eventData.scrollDelta.y;   // > 0: the wheel turned toward the player, the text moves up
            float top = textComponent.rectTransform.anchoredPosition.y;
            if (max <= 0.5f || (down > 0f && top >= max - 0.5f) || (down < 0f && top <= 0.5f))
                return;
            float perTick = 1f;
            if (EventSystem.current && EventSystem.current.currentInputModule is InputSystemUIInputModule m && Math.Abs(m.scrollDeltaPerTick) > 1e-5f)
                perTick = m.scrollDeltaPerTick;
            int lines = Math.Max(1, textComponent.textInfo != null ? textComponent.textInfo.lineCount : 1);
            // TMP moves (1 / lines) × delta × sensitivity of the overflow per event: 100 px a notch
            scrollSensitivity = 100f / perTick * lines / Math.Max(1f, content - view);
            base.OnScroll(eventData);
        }
    }

    /// <summary>
    /// The input module's BaseInput while the memo sheet has the focus: TMP_InputField reads the IME composition and sets
    /// the IME mode and candidate-window position through it. The stock BaseInput forwards to the legacy Input class; this
    /// one uses the Input System (Keyboard.onIMECompositionChange, SetIMEEnabled, SetIMECursorPosition) and never touches
    /// the legacy class.
    /// </summary>
    [AddComponentMenu("")]
    internal sealed class JournalMemoIme : BaseInput
    {
        private Keyboard _kb;
        private string _composition = "";
        private IMECompositionMode _mode = IMECompositionMode.Auto;
        private Vector2 _cursor;
        private int _lastComposingFrame = -10;

        /// <summary>A composition is open, or closed this frame or the last (the key that closed it is the IME's).</summary>
        public bool Composing => _composition.Length > 0 || Time.frameCount - _lastComposingFrame <= 1;

        public void Hook()
        {
            Keyboard kb = Keyboard.current;
            if (kb == _kb) return;
            Unhook();
            _kb = kb;
            if (_kb != null) _kb.onIMECompositionChange += OnComposition;
        }

        public void Unhook()
        {
            if (_kb != null) _kb.onIMECompositionChange -= OnComposition;
            _kb = null;
            if (_composition.Length > 0) _lastComposingFrame = Time.frameCount;
            _composition = "";
        }

        private void OnComposition(IMECompositionString s)
        {
            string next = s.ToString() ?? "";
            // The frame a composition ends counts too: an Esc that cancels it arrives with the empty composition, and that
            // Esc is the IME's (the browser's keydown says 'Process'), not the drawer's.
            if (_composition.Length > 0 || next.Length > 0) _lastComposingFrame = Time.frameCount;
            _composition = next;
        }

        public override string compositionString => _composition;

        public override IMECompositionMode imeCompositionMode
        {
            get => _mode;
            set
            {
                _mode = value;
                if (value != IMECompositionMode.On) return;
                try { Keyboard.current?.SetIMEEnabled(true); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        public override Vector2 compositionCursorPos
        {
            get => _cursor;
            set
            {
                _cursor = value;
                try { Keyboard.current?.SetIMECursorPosition(value); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        public override bool mousePresent => Mouse.current != null;

        public override bool GetMouseButtonDown(int button) => Button(button, b => b.wasPressedThisFrame);

        public override bool GetMouseButtonUp(int button) => Button(button, b => b.wasReleasedThisFrame);

        public override bool GetMouseButton(int button) => Button(button, b => b.isPressed);

        private static bool Button(int button, Func<UnityEngine.InputSystem.Controls.ButtonControl, bool> read)
        {
            Mouse m = Mouse.current;
            if (m == null) return false;
            UnityEngine.InputSystem.Controls.ButtonControl b = button == 0 ? m.leftButton : button == 1 ? m.rightButton : button == 2 ? m.middleButton : null;
            return b != null && read(b);
        }

        public override Vector2 mousePosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

        public override Vector2 mouseScrollDelta => Mouse.current != null ? Mouse.current.scroll.ReadValue() : Vector2.zero;

        public override bool touchSupported => false;

        public override int touchCount => 0;

        public override Touch GetTouch(int index) => default;

        public override float GetAxisRaw(string axisName) => 0f;

        public override bool GetButtonDown(string buttonName) => false;

        protected override void OnDestroy()
        {
            Unhook();
            base.OnDestroy();
        }
    }
}
