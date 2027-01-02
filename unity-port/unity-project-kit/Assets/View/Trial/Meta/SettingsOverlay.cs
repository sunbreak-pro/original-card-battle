// 設定 (CAMP_FACILITIES_DESIGN.md §3.5, dungeon_exploration_v4.md §6.2; the look is ui-design-base-v1 §6.5 and the
// prototype's settings.js): a stone slab under the header band, the kinds of settings on the left and the chosen kind's rows
// on the right. A change works at once and is kept. An overlay over whatever screen opened it; Esc closes it.
//
// It departs from scenes/meta/settings.js, whose one washi column it replaces. The words are SettingsText's and MetaText's
// (Trial.Script), the speeds BattleSpeed's, the stored values TrialSettings'.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Depiction;
using TMPro;
using Trial.Audio;
using Trial.Bridge;
using Trial.Geometry;
using Trial.Header;
using Trial.Kit;
using Trial.Script;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Trial.Meta
{
    public sealed class SettingsOverlay : IOverlay
    {
        // Stage px. The prototype draws the slab in a 1000 px wide page; these are its sizes in the 1920 px stage.
        private const float SlabX = 182f, SlabY = 94f, SlabW = 1556f, SlabH = 970f;
        private const float HeadH = 142f, FootH = 142f, PadX = 70f, ButtonH = 66f, ButtonPadX = 30f, ButtonGap = 12f;
        private const float NavW = 348f, TabX = 58f, TabH = 84f, TabsY = HeadH + 18f;
        private const float BodyX = NavW + 46f, BodyW = SlabW - BodyX - PadX, WordsW = 560f, RowPad = 26f;
        private const float TrackW = 400f, TrackH = 12f, KnobW = 26f, KnobH = 50f, NumberW = 90f;

        private sealed class Row
        {
            public Action Left, Right, Enter, Paint;
            public Action<bool> Focus;
        }

        private sealed class Kind
        {
            public string Name;
            public Action Build;

            /// <summary>Puts the kind's own settings back; null for a kind without any.</summary>
            public Action Reset;
        }

        private readonly SettingsCtx _ctx;
        private readonly MetaSound _sound;
        private readonly ITrialAudio _audio;
        private readonly RectTransform _root, _slab, _nav, _foot;
        private readonly ScrollArea _body;
        private readonly SceneClock _clock;
        private readonly TrialSettings _now;
        private readonly List<Kind> _kinds;
        private readonly List<Row> _rows = new List<Row>();
        private readonly Styler _slabIn, _shadeIn;
        private readonly Action _popKeys;
        private readonly IDisposable _watch;
        private int _kind, _focus;
        private float _y;
        private bool _alive = true, _closing;

        private SettingsOverlay(RectTransform host, SettingsCtx ctx)
        {
            _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
            _sound = MetaUtil.SoundOf(ctx);
            _audio = _sound.Audio;
            _root = MetaUtil.SceneRoot(host, "settings");
            _clock = MetaUtil.SceneClock(null, ctx.Stage);
            _now = ctx.Settings != null ? ctx.Settings.Clone() : new TrialSettings();
            ReadAudio();
            _kinds = new List<Kind>
            {
                new Kind { Name = SettingsText.Play, Build = BuildPlay, Reset = () => _now.TraceWaits = new TrialSettings().TraceWaits },
                new Kind { Name = SettingsText.Battle, Build = BuildBattle, Reset = ResetBattle },
                new Kind { Name = SettingsText.Sound, Build = BuildSound, Reset = ResetSound },
            };

            BoxGraphic shade = BoxGraphic.Make(_root, "background: #060806b0;", 0f, HeaderBand.H, MetaUtil.W, MetaUtil.H - HeaderBand.H, "shade");
            shade.raycastTarget = true;
            ClickArea.On(shade).Click += _ => Close();

            _slab = Ui.Div(_root, "ocbg-meta-panel ocbg-meta-settings-panel", SlabX, SlabY, SlabW, SlabH);
            RawImage stone = ArtImage.Lay(_slab, StoneArt.Part("stone-slab"), 0f, 0f, SlabW, SlabH, 0f, 0f, 1f, 1f, "stone");
            if (!stone) BoxGraphic.Make(_slab, "background: #23292c; border: 2px solid #7f898d;", 0f, 0f, SlabW, SlabH, "ground");
            Hit.Area(_slab);   // a press on the slab stays on it
            Label.Make(_slab, SettingsText.Title, StoneArt.Display(48f, StoneArt.Ink), PadX, 46f, null, null, "h1");
            Button(_slab, MetaText.Close, SlabW - PadX, 48f, Close);
            Groove(0f, HeadH, SlabW, 2f);
            Groove(0f, SlabH - FootH, SlabW, 2f);
            Groove(NavW, HeadH, 2f, SlabH - HeadH - FootH);
            _nav = Ui.Div(_slab, "kinds", 0f, 0f, NavW, SlabH);
            _foot = Ui.Div(_slab, "foot", 0f, SlabH - FootH, SlabW, FootH);
            _body = ScrollArea.Make(_slab, "rows", BodyX, HeadH + 8f, BodyW, SlabH - HeadH - FootH - 16f);
            Open(0);

            _slabIn = Styler.Of(UiNode.Of(_slab), o: 0f, y: 10f);
            _shadeIn = Styler.Of(UiNode.Of(shade.rectTransform), o: 0f);
            _clock.Tween(_shadeIn, "o", 1f, 200f, Ease.Out).Forget();
            _clock.Tween(_slabIn, new[] { ("o", 1f), ("y", 0f) }, 220f, Ease.Out).Forget();
            _sound.Play("uiClick");
            _popKeys = KeyStack.Push(OnKey);
            HeaderOpen.Opened(HeaderButtonKind.Settings, Close);

            // Trial.Meta does not reference Trial.Audio.Synth, where ITrialAudio.OnChange's argument lives, so a change made
            // elsewhere (the mute key) is read off the audio.
            _watch = _audio == null ? null : _clock.OnFrame((dt, now) =>
            {
                if (!AudioMoved()) return;
                ReadAudio();
                foreach (Row r in _rows) r.Paint?.Invoke();
            });
        }

        public static IOverlay Mount(RectTransform host, SettingsCtx ctx) => new SettingsOverlay(host, ctx);

        private bool AudioMoved() => _audio.Master != _now.Master || _audio.Effects != _now.Effects || _audio.AmbienceVolume != _now.Ambience
            || _audio.MusicVolume != _now.Music || _audio.Muted != _now.Muted;

        private void ReadAudio()
        {
            if (_audio == null) return;
            _now.Master = _audio.Master;
            _now.Effects = _audio.Effects;
            _now.Ambience = _audio.AmbienceVolume;
            _now.Music = _audio.MusicVolume;
            _now.Muted = _audio.Muted;
            _now.Reverb = _audio.Reverb;
        }

        /// <summary>
        /// Hands the settings on as they stand now. What the slab does not show (the 流派, the seats) is taken from the live
        /// settings, which another screen may have changed since it opened.
        /// </summary>
        private void Emit()
        {
            TrialSettings next = (_ctx.Settings ?? _now).Clone();
            next.Speed = _now.Speed;
            next.ShortFx = _now.ShortFx;
            next.TraceWaits = _now.TraceWaits;
            next.Master = _now.Master;
            next.Effects = _now.Effects;
            next.Ambience = _now.Ambience;
            next.Music = _now.Music;
            next.Muted = _now.Muted;
            next.Reverb = _now.Reverb;
            _ctx.OnChange?.Invoke(next);
        }

        // ---- the kinds ------------------------------------------------------------------------------------------------

        private void Open(int kind)
        {
            _kind = kind;
            _focus = 0;
            Ui.Clear(_nav);
            for (int i = 0; i < _kinds.Count; i++) Tab(i);
            _rows.Clear();
            Ui.Clear(_body.Content);
            _y = 0f;
            _kinds[kind].Build();
            _body.ScrollHeight = _y;
            _body.ScrollTop = 0f;
            BuildFoot();
            PaintFocus();
        }

        private void Tab(int i)
        {
            bool on = i == _kind;
            RectTransform el = Ui.Div(_nav, "kind", 0f, TabsY + i * TabH, NavW, TabH);
            if (on) BoxGraphic.Make(el, "background: #e8a84c; box-shadow: 0 0 16px 3px #e8a84c99;", TabX - 28f, 18f, 8f, TabH - 36f, "lamp");
            TextStyle st = StoneArt.Display(36f, on ? StoneArt.Gold : StoneArt.Dim);
            TextMeshProUGUI word = Label.Make(el, _kinds[i].Name, st, TabX, (TabH - st.LineHeight) / 2f, NavW - TabX, st.LineHeight);
            ClickArea area = ClickArea.On(el);
            area.HoverChanged += over => { if (word && !on) word.color = Materials.VertexColor(over ? StoneArt.Ink : StoneArt.Dim); };
            area.Click += _ => Turn(i);
        }

        private void Turn(int kind)
        {
            if (kind == _kind) return;
            _sound.Play("uiClick");
            Later(() => Open(kind));
        }

        private void BuildPlay()
        {
            Choices(MetaText.LineWaits, SettingsText.LineWaitsNote, new[] { (false, MetaText.LineWaitsOff), (true, MetaText.LineWaitsOn) },
                () => _now.TraceWaits, v => _now.TraceWaits = v);
            float top = _y + RowPad;
            TextStyle head = StoneArt.Display(32f, StoneArt.Ink), key = StoneArt.Body(23f, StoneArt.Gold), does = StoneArt.Body(23f, StoneArt.Ink);
            Label.Make(_body.Content, SettingsText.Keys, head, 0f, top, null, null);
            float y = top + head.LineHeight + 6f;
            foreach ((string press, string what) in SettingsText.KeyList)
            {
                float h = Math.Max(Ocb.TextHeight(press, key, SettingsText.KeyW), Ocb.TextHeight(what, does, BodyW - SettingsText.KeyW - 30f));
                Label.Make(_body.Content, press, key, 0f, y, SettingsText.KeyW, h);
                Label.Make(_body.Content, what, does, SettingsText.KeyW + 30f, y, BodyW - SettingsText.KeyW - 30f, h);
                y += h + 4f;   // the whole list stands on the slab without scrolling
            }
            _y = y;
        }

        private void BuildBattle()
        {
            Choices(MetaText.Speed, SettingsText.SpeedNote, BattleSpeed.Steps.Select(s => (s, BattleSpeed.Label(s))).ToArray(), () => _now.SpeedStep, v => _now.SpeedStep = v);
            Choices(MetaText.ShortFx, MetaText.ShortFxNote, new[] { (false, MetaText.ShortFxOff), (true, MetaText.ShortFxOn) }, () => _now.ShortFx, v => _now.ShortFx = v);
        }

        private void ResetBattle()
        {
            _now.Speed = TrialSettings.DefaultSpeed;
            _now.ShortFx = TrialSettings.DefaultShortFx;
        }

        private void BuildSound()
        {
            Volume(MetaText.Master, SettingsText.MasterNote, () => _now.Master, v => { _now.Master = v; _audio?.SetMaster(v); });
            Volume(SettingsText.Music, SettingsText.MusicNote, () => _now.Music, v => { _now.Music = v; _audio?.SetMusicVolume(v); });
            Volume(MetaText.Effects, SettingsText.EffectsNote, () => _now.Effects, v => { _now.Effects = v; _audio?.SetEffects(v); });
            Volume(MetaText.Ambience, SettingsText.AmbienceNote, () => _now.Ambience, v => { _now.Ambience = v; _audio?.SetAmbienceVolume(v); });
            Choices(MetaText.Mute, SettingsText.MuteNote, new[] { (false, MetaText.MuteOff), (true, MetaText.MuteOn) }, () => _now.Muted, v => { _now.Muted = v; _audio?.SetMuted(v); });
        }

        private void ResetSound()
        {
            _now.Master = TrialSettings.DefaultMaster;
            _now.Music = TrialSettings.DefaultMusic;
            _now.Effects = TrialSettings.DefaultEffects;
            _now.Ambience = TrialSettings.DefaultAmbience;
            _now.Muted = TrialSettings.DefaultMuted;
        }

        // ---- the rows -------------------------------------------------------------------------------------------------

        /// <summary>A row's place, its name and its note, on the left of what changes it.</summary>
        private RectTransform NewRow(string name, string note, out Action<bool> focus)
        {
            TextStyle head = StoneArt.Display(32f, StoneArt.Ink), text = StoneArt.Prose(23f, Rgba.Hex(0xc0c4c6));
            float noteH = Ocb.TextHeight(note, text, WordsW), h = RowPad * 2f + Math.Max(ButtonH, head.LineHeight + 8f + noteH);
            RectTransform row = Ui.Div(_body.Content, "ocbg-meta-set-row", 0f, _y, BodyW, h);
            float top = (h - head.LineHeight - 8f - noteH) / 2f;
            Label.Make(row, name, head, 0f, top, null, null);
            Label.Make(row, note, text, 0f, top + head.LineHeight + 8f, WordsW, noteH);
            if (_y > 0f) BoxGraphic.Make(row, "background: #0009; box-shadow: 0 1px 0 #ffffff1c;", 0f, 0f, BodyW, 1f, "groove");
            BoxGraphic lamp = BoxGraphic.Make(row, "background: #e8a84c;", -22f, RowPad, 5f, h - 2f * RowPad, "focus");
            lamp.gameObject.SetActive(false);
            focus = on => { if (lamp) lamp.gameObject.SetActive(on); };
            _y += h;
            return row;
        }

        private void Choices<T>(string name, string note, IReadOnlyList<(T Value, string Word)> options, Func<T> get, Action<T> set)
        {
            RectTransform row = NewRow(name, note, out Action<bool> focus);
            float mid = UiNode.Of(row).H / 2f, x = BodyW;
            EqualityComparer<T> same = EqualityComparer<T>.Default;
            var paints = new List<Action>();
            void Paint() => paints.ForEach(p => p());
            void Take(T value)
            {
                if (same.Equals(value, get())) return;
                set(value);
                Emit();
                _sound.Play("uiClick");
                Paint();
                BuildFoot();
            }
            TextStyle words = StoneArt.Body(26f, StoneArt.Ink, 700);
            words.WhiteSpace = WhiteSpace.NoWrap;
            foreach ((T value, string word) in options.Reverse())
            {
                float tw = Ocb.TextWidth(word, words), w = tw + 2f * ButtonPadX;
                x -= w;
                RectTransform el = Ui.Div(row, "option", x, mid - ButtonH / 2f, w, ButtonH);
                ArtPlate plate = StoneArt.LayPlate(el, StonePlate.Plain, w, ButtonH);
                TextMeshProUGUI text = Label.Make(el, word, words, ButtonPadX, (ButtonH - words.LineHeight) / 2f, tw + 2f, words.LineHeight);
                bool over = false;
                void Show()
                {
                    bool on = same.Equals(value, get());
                    if (plate) plate.Art = StoneArt.Plate(on ? StonePlate.Pale : over ? StonePlate.Hot : StonePlate.Plain);
                    if (text) text.color = Materials.VertexColor(on ? StoneArt.Paper : StoneArt.Ink);
                }
                paints.Add(Show);
                ClickArea area = ClickArea.On(el);
                area.HoverChanged += on => { over = on; Show(); };
                area.Click += _ => Take(value);
                x -= ButtonGap;
            }
            Paint();
            void Step(int by)
            {
                int at = options.ToList().FindIndex(o => same.Equals(o.Value, get())) + by;
                if (at >= 0 && at < options.Count) Take(options[at].Value);
            }
            _rows.Add(new Row { Left = () => Step(-1), Right = () => Step(1), Paint = Paint, Focus = focus });
        }

        private void Volume(string name, string note, Func<double> get, Action<double> set)
        {
            RectTransform row = NewRow(name, note, out Action<bool> focus);
            float mid = UiNode.Of(row).H / 2f, x = BodyW - NumberW - TrackW - 20f;
            RectTransform track = Ui.Div(row, "track", x, mid - KnobH / 2f, TrackW, KnobH);
            BoxGraphic.Make(track, "background: #3f474b;", 0f, (KnobH - TrackH) / 2f, TrackW, TrackH, "groove");
            UiNode fill = UiNode.Of(BoxGraphic.Make(track, "background: #e8a84c;", 0f, (KnobH - TrackH) / 2f, 0f, TrackH, "fill").rectTransform);
            UiNode knob = UiNode.Of(BoxGraphic.Make(track, "box-sizing: border-box; background: #e9e2cf; border: 3px solid #14120d;", 0f, 0f, KnobW, KnobH, "knob").rectTransform);
            TextStyle st = StoneArt.Number(30f, StoneArt.Ink);
            st.Align = TextAlign.Right;
            TextMeshProUGUI number = Label.Make(row, "", st, BodyW - NumberW, mid - st.LineHeight / 2f, NumberW, st.LineHeight);
            void Paint()
            {
                float v = (float)get();
                fill.W = v * TrackW;
                knob.Place(v * TrackW - KnobW / 2f, 0f);
                Label.SetText(number, Math.Round(v * 100f).ToString(CultureInfo.InvariantCulture));
            }
            void Take(double v)
            {
                v = Math.Max(0, Math.Min(1, Math.Round(v * 20) / 20));
                if (Math.Abs(v - get()) < 1e-9) return;
                set(v);
                Emit();
                Paint();
                _sound.Play("uiClick");
                BuildFoot();
            }
            void FromPointer(PointerEventData e)
            {
                TrialStage stage = _ctx.Stage ? _ctx.Stage : TrialStage.Current;
                if (e != null && stage) Take(Hit.ToBox(track, stage.ToStage(e.position), stage).x / TrackW);
            }
            Hit.Area(track);
            var drag = track.gameObject.AddComponent<SettingsSliderDrag>();
            drag.Down += FromPointer;
            drag.Move += FromPointer;
            Paint();
            _rows.Add(new Row { Left = () => Take(get() - .05), Right = () => Take(get() + .05), Paint = Paint, Focus = focus });
        }

        // ---- the slab's parts -----------------------------------------------------------------------------------------

        private void Groove(float x, float y, float w, float h) =>
            BoxGraphic.Make(_slab, "background: #0009; box-shadow: 1px 1px 0 #ffffff1c;", x + (w > h ? 46f : 0f), y, w - (w > h ? 92f : 0f), h, "groove");

        /// <summary>A stone button whose right edge is at `right`; returns its left edge.</summary>
        private float Button(RectTransform parent, string word, float right, float y, Action press, bool ready = true)
        {
            TextStyle words = StoneArt.Display(27f, ready ? StoneArt.Ink : StoneArt.Dim);
            float tw = Ocb.TextWidth(word, words), w = tw + 2f * ButtonPadX;
            RectTransform el = Ui.Div(parent, "button", right - w, y, w, ButtonH);
            StonePlate rest = ready ? StonePlate.Plain : StonePlate.Off;
            ArtPlate plate = StoneArt.LayPlate(el, rest, w, ButtonH);
            Label.Make(el, word, words, ButtonPadX, (ButtonH - words.LineHeight) / 2f, tw + 2f, words.LineHeight);
            if (!ready) return right - w;
            ClickArea area = ClickArea.On(el);
            area.HoverChanged += on => { if (plate) plate.Art = StoneArt.Plate(on ? StonePlate.Hot : rest); };
            area.Click += _ => press();
            return right - w;
        }

        private void BuildFoot()
        {
            Later(() =>
            {
                Ui.Clear(_foot);
                const float y = 36f;
                float x = SlabW - PadX;
                string where = _ctx.SaveQuitKind ?? (_ctx.InBattle ? SaveQuitKinds.Battle : SaveQuitKinds.Life);
                bool saves = _ctx.OnSaveQuit != null && _ctx.CanSaveQuit;
                if (saves)
                {
                    x = Button(_foot, MetaText.SaveQuitOf(where), x, y, () =>
                    {
                        _sound.Play("uiConfirm");
                        _ctx.OnSaveQuit();
                    }) - ButtonGap;
                }
                Kind kind = _kinds[_kind];
                x = Button(_foot, SettingsText.ResetOf(kind.Name), x, y, () =>
                {
                    kind.Reset();
                    if (_audio != null) _audio.SetMusicVolume(_now.Music);
                    Emit();
                    _sound.Play("uiClick");
                    Later(() => Open(_kind));
                }, Changed(kind));
                TextStyle note = StoneArt.Body(22f, Rgba.Hex(0xc0c4c6));
                string text = saves ? MetaText.SaveNoteOf(where) : SettingsText.KeptNote;
                float w = x - PadX - 30f, h = Ocb.TextHeight(text, note, w);
                Label.Make(_foot, text, note, PadX, y + (ButtonH - h) / 2f, w, h);
            });
        }

        /// <summary>Whether putting this kind back would change anything.</summary>
        private bool Changed(Kind kind)
        {
            var d = new TrialSettings();
            return kind.Name == SettingsText.Play ? _now.TraceWaits != d.TraceWaits
                : kind.Name == SettingsText.Battle ? _now.Speed != d.Speed || _now.ShortFx != d.ShortFx
                : _now.Master != d.Master || _now.Music != d.Music || _now.Effects != d.Effects || _now.Ambience != d.Ambience || _now.Muted != d.Muted;
        }

        // A redraw takes the pressed button away, so it waits until the press is over.
        private void Later(Action draw) => Microtasks.Post(() => { if (_alive) draw(); });

        private void PaintFocus()
        {
            for (int i = 0; i < _rows.Count; i++) _rows[i].Focus?.Invoke(i == _focus);
        }

        // ---- closing --------------------------------------------------------------------------------------------------

        public void Close() => CloseAsync().Forget();

        private async Promise CloseAsync()
        {
            if (_closing) return;
            _closing = true;
            _sound.Play("uiCancel");
            _clock.Tween(_shadeIn, "o", 0f, 160f, Ease.In).Forget();
            await _clock.Tween(_slabIn, new[] { ("o", 0f), ("y", 6f) }, 160f, Ease.In);
            if (_alive) _ctx.OnClose?.Invoke();
        }

        private bool OnKey(KeyEvent e)
        {
            if (_closing) return true;
            switch (e.Key)
            {
                // A held key repeats: only a fresh press closes, or the screen under it would open the slab again on the next repeat.
                case "Escape": if (!e.Repeat) Close(); return true;
                case "Tab": Turn((_kind + (e.ShiftKey ? _kinds.Count - 1 : 1)) % _kinds.Count); return true;
                case "ArrowDown": Move(1); return true;
                case "ArrowUp": Move(-1); return true;
                case "ArrowLeft": _rows[_focus].Left?.Invoke(); return true;
                case "ArrowRight": _rows[_focus].Right?.Invoke(); return true;
                default: return MetaUtil.ModalSwallow(e);   // modal: the screen under it gets no keys
            }
        }

        private void Move(int by)
        {
            _focus = (_focus + by + _rows.Count) % _rows.Count;
            PaintFocus();
            _sound.Play("nodeHover");
        }

        public void Destroy()
        {
            HeaderOpen.Gone(Close);
            _alive = false;
            _popKeys?.Invoke();
            _watch?.Dispose();
            _clock.Stop();
            Ui.Remove(_root);
        }

        public void Refresh() { }
    }

    /// <summary>
    /// The volume track's pointer (settings.js:113-120): pointerdown, then pointermove until pointerup while the pointer is
    /// captured (a uGUI drag stays with the pressed object; no drag threshold, so every move counts).
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    internal sealed class SettingsSliderDrag : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
    {
        public event Action<PointerEventData> Down;
        public event Action<PointerEventData> Move;
        private bool _held;

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

        public void OnPointerDown(PointerEventData e)
        {
            _held = true;
            Run(Down, e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (_held) Run(Move, e);
        }

        public void OnPointerUp(PointerEventData e) => _held = false;

        private void OnDisable() => _held = false;

        private static void Run(Action<PointerEventData> handlers, PointerEventData e)
        {
            if (handlers == null) return;
            try { handlers(e); }
            catch (Exception ex) { Debug.LogException(ex); }
            Microtasks.Drain();
        }
    }
}
