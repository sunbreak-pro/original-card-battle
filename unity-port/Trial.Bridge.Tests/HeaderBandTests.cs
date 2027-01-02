// The shared header band (#1074): the four screens stand their buttons in one order, the band is as tall as the
// exploration map's top, the buttons stand in one place on every screen, the count and the bubbles sit where the canvas
// puts them, every text is 16 px or more, and amber stays on the stamina and the deck's count.
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Depiction;
using NUnit.Framework;
using Trial.Geometry;

namespace Trial.Bridge.Tests
{
    public sealed class HeaderBandTests
    {
        private static readonly HeaderScreen[] Screens = { HeaderScreen.Base, HeaderScreen.Table, HeaderScreen.Explore, HeaderScreen.Battle };

        private static readonly TableBox Stage = new TableBox(0f, 0f, 1920f, 1080f);

        private const float Step = 48f + 14f;

        private static HeaderContent ContentOf(HeaderScreen screen)
        {
            HeaderCalendar cal = HeaderCalendar.Of(86, false);
            switch (screen)
            {
                case HeaderScreen.Base: return HeaderContent.ForBase(cal, 50, 10, 20);
                case HeaderScreen.Table: return HeaderContent.ForTable(cal, 50, 10, 20);
                case HeaderScreen.Explore: return HeaderContent.ForExplore("第 1 層　燦光の樹海", cal, 38, 50, 8, 10, 20, true);
                default: return HeaderContent.ForBattle("第 1 層　燦光の樹海", 3, 1, 1, cal, 31, 50, 5, 10, hasMap: true, deckCount: 20);
            }
        }

        private static HeaderButtonRow RowOf(HeaderContent c) =>
            HeaderBand.ButtonRow(k => c.StateOf(k).Shown);

        [Test]
        public void EveryScreen_StandsItsButtonsInOneOrder_WithItsOwnStates()
        {
            HeaderButtonState hidden = HeaderButtonState.Hidden, ready = HeaderButtonState.Ready, on = HeaderButtonState.On;
            var expected = new Dictionary<HeaderScreen, HeaderButtonState[]>
            {
                // owned cards, map, techniques, journal, settings
                [HeaderScreen.Base] = new[] { ready, hidden, hidden, ready, ready },
                [HeaderScreen.Table] = new[] { on, hidden, hidden, ready, ready },
                [HeaderScreen.Explore] = new[] { ready, on, hidden, ready, ready },
                [HeaderScreen.Battle] = new[] { ready, ready, hidden, ready, ready },
            };
            HeaderButtonKind[] kinds = HeaderBand.Buttons.ToArray();
            Assert.That(HeaderBand.Every, Is.EqualTo(System.Enum.GetValues(typeof(HeaderButtonKind))), "every kind has its place, the pack on the left");
            foreach (HeaderScreen s in Screens)
            {
                HeaderContent c = ContentOf(s);
                Assert.That(c.Screen, Is.EqualTo(s));
                Assert.That(kinds.Select(c.StateOf).ToArray(), Is.EqualTo(expected[s]), s + ": each button's state");
                HeaderButtonRow row = RowOf(c);
                HeaderButtonKind[] leftToRight = kinds.Where(k => c.StateOf(k).Shown && row.Has(k)).OrderBy(k => row.Box(k).X).ToArray();
                // the battle and the exploration have the map (Koudai-san, 2026-12-30 and 2027-01-02), and the speed is in the settings (2026-12-31)
                HeaderButtonKind[] want = s == HeaderScreen.Battle || s == HeaderScreen.Explore
                    ? new[] { HeaderButtonKind.OwnedCards, HeaderButtonKind.Map, HeaderButtonKind.Journal, HeaderButtonKind.Settings }
                    : new[] { HeaderButtonKind.OwnedCards, HeaderButtonKind.Journal, HeaderButtonKind.Settings };
                Assert.That(leftToRight, Is.EqualTo(want), s + ": the buttons stand in one order");
            }
            Assert.That(HeaderBand.PlaceWidth, Is.EqualTo(HeaderPlaceWidth.Packed), "packed to the left by default");
        }

        [Test]
        public void TheBand_IsAsTallAsTheExplorationMapsTop()
        {
            Assert.That(HeaderBand.H, Is.EqualTo(64f), "lowered from 80 (Koudai-san, 2027-01-02)");
            Assert.That(HeaderBand.H, Is.EqualTo(global::Exploration.StrataLayout.StageTop));
            Assert.That(HeaderBand.Band.Bottom, Is.EqualTo(global::Exploration.StrataLayout.StageTop));
        }

        [Test]
        public void TheButtons_StandInOnePlace_OnEveryScreen()
        {
            foreach (HeaderScreen s in Screens)
            {
                HeaderButtonRow row = RowOf(ContentOf(s));
                Assert.That(row.Box(HeaderButtonKind.Settings).Right, Is.EqualTo(1920f - 28f + 6f), s + ": the settings' picture ends at the padding");
                Assert.That(row.Box(HeaderButtonKind.Journal).X, Is.EqualTo(1898f - 48f - Step), s.ToString());
                float map = s == HeaderScreen.Battle || s == HeaderScreen.Explore ? Step : 0f;
                Assert.That(row.Box(HeaderButtonKind.OwnedCards).X, Is.EqualTo(1898f - 48f - 2f * Step - map), s.ToString());
                foreach (HeaderButtonKind k in new[] { HeaderButtonKind.OwnedCards, HeaderButtonKind.Journal, HeaderButtonKind.Settings })
                {
                    if (!row.Has(k)) continue;
                    TableBox b = row.Box(k);
                    Assert.That(b.Y, Is.EqualTo(5.5f), s + " " + k + ": centred in the 63 px content box");
                    Assert.That(b.H, Is.EqualTo(52f));
                    Assert.That(b.Inside(HeaderBand.Band), Is.True, s + " " + k + " " + b);
                }
            }
        }

        [Test]
        public void ThePack_StandsAfterTheFigures_WithItsThreeFramesBesideIt()
        {
            HeaderLeftRow row = HeaderBand.LeftRow(300f, 150f, 110f, 0f, lightW: 90f, packW: HeaderBand.PackW(3));
            Assert.That(row.PackX, Is.EqualTo(row.LightX + 90f + 28f - 6f), "the picture itself starts a gap after the light");
            Assert.That(row.Right, Is.EqualTo(row.PackX + HeaderBand.PackW(3)));
            TableBox pack = HeaderBand.PackBox(row.PackX), last = HeaderBand.SlotBox(row.PackX, 2);
            float strip = row.PackX + HeaderBand.StripX;
            Assert.That(strip, Is.GreaterThanOrEqualTo(pack.Right));
            for (int i = 0; i < 3; i++)
            {
                TableBox slot = HeaderBand.SlotBox(row.PackX, i);
                Assert.That(slot.X, Is.GreaterThan(i == 0 ? strip : HeaderBand.SlotBox(row.PackX, i - 1).Right));
                Assert.That(slot.Inside(HeaderBand.Band), Is.True);
            }
            Assert.That(strip + HeaderBand.StripW(3) - last.Right, Is.EqualTo(HeaderBand.StripPad).Within(1e-3f));
            Assert.That(HeaderBand.PackW(0), Is.EqualTo(48f), "the pack alone beside a fight's own frames");
            Assert.That(HeaderBand.Fits(HeaderBand.LeftRow(520f, 190f, 110f, 110f, lightW: 80f, packW: HeaderBand.PackW(3)), HeaderBand.ButtonRow(k => k != HeaderButtonKind.OwnedCards).Left), Is.True);
        }

        [Test]
        public void TheSeal_SitsOnTheJournalsCorner_AndCountsUpToNine()
        {
            HeaderButtonRow row = RowOf(ContentOf(HeaderScreen.Explore));
            TableBox seal = HeaderBand.SealBox(row.Box(HeaderButtonKind.Journal));
            Assert.That(seal.Inside(Stage), Is.True, seal.ToString());
            Assert.That(seal.Right, Is.LessThan(row.Box(HeaderButtonKind.Settings).X + 6f), "clear of the next picture");
            Assert.That((HeaderBand.NewsOf(3), HeaderBand.NewsOf(9), HeaderBand.NewsOf(10)), Is.EqualTo(("3", "9", "9+")));
            Assert.That(HeaderBand.NewsLine(12), Is.EqualTo("新しい書き込みが 12 つあります"));
        }

        [Test]
        public void TheLeftSide_IsPackedFromThePadding()
        {
            HeaderLeftRow row = HeaderBand.LeftRow(300f, 150f, 110f, 100f);
            Assert.That(row.PlaceX, Is.EqualTo(28f));
            Assert.That(row.CalendarX, Is.EqualTo(28f + 300f + 28f));
            Assert.That(row.HpX, Is.EqualTo(row.CalendarX + 150f + 28f));
            Assert.That(row.StaminaX, Is.EqualTo(row.HpX + 110f + 28f));
            Assert.That(row.Right, Is.EqualTo(row.StaminaX + 100f));
            Assert.That(HeaderBand.LeftRow(300f, 150f, 110f, 0f).Right, Is.EqualTo(row.HpX + 110f), "the command battle's band ends with HP");
            HeaderLeftRow lit = HeaderBand.LeftRow(300f, 150f, 110f, 100f, lightW: 90f), fight = HeaderBand.LeftRow(300f, 150f, 110f, 0f, lightW: 90f);
            Assert.That((lit.LightX, lit.Right), Is.EqualTo((row.Right + 28f, row.Right + 28f + 90f)));
            Assert.That(fight.LightX, Is.EqualTo(row.HpX + 110f + 28f), "the light follows HP where the stamina stands under the band");
        }

        [Test]
        public void WithoutACalendar_HpFollowsThePlace()
        {
            HeaderLeftRow with = HeaderBand.LeftRow(300f, 150f, 110f, 100f);
            HeaderLeftRow without = HeaderBand.LeftRow(300f, 150f, 110f, 100f, withCalendar: false);
            Assert.That(with.HasCalendar, Is.True);
            Assert.That(without.HasCalendar, Is.False);
            Assert.That(without.HpX, Is.EqualTo(with.CalendarX), "no slot and no gap is left where the calendar stood");
            Assert.That(without.StaminaX, Is.EqualTo(without.HpX + 110f + 28f));
            Assert.That(without.Right, Is.EqualTo(with.Right - 150f - 28f));
        }

        [Test]
        public void AButtonThatIsNotShown_DoesNotStand_AndTheRestCloseUp()
        {
            HeaderButtonRow row = HeaderBand.ButtonRow(k => k >= HeaderButtonKind.Journal);
            Assert.That(row.Has(HeaderButtonKind.OwnedCards), Is.False);
            Assert.That(row.Left, Is.EqualTo(row.Box(HeaderButtonKind.Journal).X));
            Assert.That(row.Box(HeaderButtonKind.Journal).X, Is.EqualTo(1898f - 48f - Step));
        }

        [Test]
        public void OnTheLintel_TheButtonsStandClearOfItsCornerFitting()
        {
            HeaderButtonRow row = HeaderBand.ButtonRow(k => true, HeaderBand.FrameButtonsInset);
            Assert.That(row.Box(HeaderButtonKind.Settings).Right, Is.EqualTo(1842f));
        }

        [Test]
        public void TheShadeOnTheLintel_IsRowsThatTouch_AndNeverOverlap()
        {
            List<BackgroundLayer> rows = Css.Backgrounds(HeaderBand.Css.BandOnFrame.Substring("background: ".Length).TrimEnd(';'), out _);
            Assert.That(rows.Count, Is.EqualTo(6));
            float y = 0f;
            foreach (BackgroundLayer row in rows)
            {
                Assert.That(row.PosY.Px, Is.EqualTo(y));
                y += row.SizeH.Px;
            }
            Assert.That(y, Is.EqualTo(HeaderBand.FrameShadeH));
        }

        [Test]
        public void ALongNote_FitsOnlyWithTheClearanceBeforeTheButtons()
        {
            Assert.That(HeaderBand.ButtonsClearance, Is.EqualTo(28f), "the band's own gap between groups");
            HeaderButtonRow buttons = HeaderBand.ButtonRow(k => true);
            // a row whose right edge lands exactly on the buttons' left edge less the clearance fits; a px more does not
            float edge = buttons.Left - HeaderBand.ButtonsClearance;
            HeaderLeftRow probe = HeaderBand.LeftRow(300f, 150f, 110f, 100f);
            float calendarW = 150f + (edge - probe.Right);
            HeaderLeftRow atEdge = HeaderBand.LeftRow(300f, calendarW, 110f, 100f);
            Assert.That(atEdge.Right, Is.EqualTo(edge).Within(1e-3f));
            Assert.That(HeaderBand.Fits(atEdge, buttons.Left), Is.True);
            Assert.That(HeaderBand.Fits(HeaderBand.LeftRow(300f, calendarW + 1f, 110f, 100f), buttons.Left), Is.False);
            Assert.That(HeaderBand.Fits(probe, buttons.Left), Is.True, "a short row fits");
            Assert.That(HeaderBand.Fits(null, buttons.Left), Is.False);
        }

        [Test]
        public void TheShortNote_KeepsTheDays_AndDropsOnlyTheLongWords()
        {
            HeaderCalendar longNote = HeaderCalendar.Of(41, true, "竜王が戻るまで 12 日。暦は止まっている");
            HeaderCalendar shortNote = longNote.Shortened();
            Assert.That((shortNote.DaysLeft, shortNote.Frozen, shortNote.ShownNote), Is.EqualTo((41, true, HeaderBand.FrozenNote)));
            Assert.That(longNote.ShownNote, Is.EqualTo("竜王が戻るまで 12 日。暦は止まっている"), "the calendar handed in keeps its long note");
            Assert.That(HeaderCalendar.Of(41, false).Shortened().ShownNote, Is.EqualTo(""), "a running calendar has no note either way");
            HeaderCalendar bare = longNote.WithoutNote();
            Assert.That((bare.DaysLeft, bare.Frozen, bare.ShownNote), Is.EqualTo((41, true, "")), "still frozen, so its days stay steel");
        }

        [Test]
        public void EveryTabStop_IsNamedByItsKind()
        {
            Assert.That(HeaderBand.StopOf(HeaderButtonKind.OwnedCards), Is.EqualTo(HeaderStop.OwnedCards));
            Assert.That(HeaderBand.StopOf(HeaderButtonKind.Journal), Is.EqualTo(HeaderStop.Journal));
            Assert.That(HeaderBand.StopOf(HeaderButtonKind.Settings), Is.EqualTo(HeaderStop.Settings));
            Assert.That(HeaderBand.StopWord(HeaderStop.Back), Is.EqualTo("拠点へ戻る"));
            Assert.That(HeaderBand.StopWord(HeaderStop.OwnedCards), Is.EqualTo("所持カード"));
            Assert.That(HeaderBand.StopWord(HeaderStop.Map), Is.EqualTo("地図"));
            Assert.That(HeaderBand.TipOf(HeaderScreen.Explore, HeaderButtonKind.Map), Is.EqualTo("探索"));
            Assert.That((HeaderBand.StopWord(HeaderStop.Pack), HeaderBand.TipOf(HeaderScreen.Explore, HeaderButtonKind.Pack)), Is.EqualTo(("リュック", "リュック（I）")));
            Assert.That((HeaderBand.StopWord(HeaderStop.Techniques), HeaderBand.TipOf(HeaderScreen.Explore, HeaderButtonKind.Techniques)), Is.EqualTo(("技一覧", "技一覧（T）")));
            Assert.That(HeaderBand.StopWord(HeaderStop.Journal), Is.EqualTo("手記"));
            Assert.That(HeaderBand.StopWord(HeaderStop.Settings), Is.EqualTo("設定"));
            foreach (HeaderButtonKind kind in System.Enum.GetValues(typeof(HeaderButtonKind)))
                Assert.That(HeaderBand.StopWord(HeaderBand.StopOf(kind)), Is.Not.Empty, kind.ToString());
        }

        [Test]
        public void TheFixedPlace_KeepsTheCalendarInOnePlace()
        {
            float narrow = HeaderBand.PlaceW(180f, HeaderPlaceWidth.Fixed), wide = HeaderBand.PlaceW(520f, HeaderPlaceWidth.Fixed);
            Assert.That(HeaderBand.LeftRow(narrow, 150f, 110f, 100f).CalendarX, Is.EqualTo(HeaderBand.LeftRow(wide, 150f, 110f, 100f).CalendarX));
            Assert.That(HeaderBand.PlaceW(700f, HeaderPlaceWidth.Fixed), Is.EqualTo(700f), "a wider place keeps its width");
            Assert.That(HeaderBand.PlaceW(180f, HeaderPlaceWidth.Packed), Is.EqualTo(180f));
        }

        [Test]
        public void ThePlace_RunsItsPictureNameTagsAndChip()
        {
            float[] xs = HeaderBand.PlaceXs(56f, new[] { 92f }, 110f);
            Assert.That(xs, Is.EqualTo(new[] { 0f, 36f + 7f, 43f + 56f + 20f, 43f + 56f + 20f + 92f + 20f }));
            Assert.That(HeaderBand.PlaceContentW(56f, new[] { 92f }, 110f), Is.EqualTo(xs[3] + 110f));
            Assert.That(HeaderBand.PlaceXs(56f, null, 0f), Is.EqualTo(new[] { 0f, 43f }));
            Assert.That(HeaderBand.PlaceContentW(56f, null, 0f), Is.EqualTo(99f));
            Assert.That(HeaderBand.ChipW(64f), Is.EqualTo(64f + 26f));
            Assert.That(HeaderBand.ChipH, Is.EqualTo(28f));
        }

        [Test]
        public void AFigure_RunsItsWordsOnOneLine()
        {
            HeaderFigure days = HeaderBand.DaysFigure(87);
            float[] xs = HeaderBand.FigureXs(26f, days, 40f, 39f, 20f);
            Assert.That(xs, Is.EqualTo(new[] { 0f, 33f, 33f + 40f + 2f, 33f + 40f + 2f + 39f + 2f, 33f + 40f + 2f + 39f + 2f + 20f }));
            Assert.That(HeaderBand.FigureW(26f, days, 40f, 39f, 20f), Is.EqualTo(xs[4]));

            float[] frozen = HeaderBand.FigureXs(26f, days, 40f, 39f, 20f, 128f);
            Assert.That(frozen[4], Is.EqualTo(xs[4] + 20f), "the note stands clear of 「日」");
            Assert.That(HeaderBand.FigureW(26f, days, 40f, 39f, 20f, 128f), Is.EqualTo(frozen[4] + 128f));

            HeaderFigure hp = HeaderBand.OutOf(38, 50);
            float[] h = HeaderBand.FigureXs(22f, hp, 0f, 29f, 40f);
            Assert.That(h[1], Is.EqualTo(h[2]), "no lead: the number starts after the picture");
            Assert.That(h[3], Is.EqualTo(h[2] + 29f), "「38/50」 is one word");
        }

        [Test]
        public void EveryIcon_HasAPictureOfItsOwn()
        {
            Assert.That(HeaderBand.Pictures.Ids, Is.EqualTo(new[]
            {
                "bag", "cards", "map", "technique", "journal", "settings", "base", "layer", "calendar", "calendar-grey", "hp", "stamina", "lantern", "sun", "night",
            }), "the files of briefs/header-icons under Resources/HeaderIcon");
        }

        [Test]
        public void TheCount_SitsOnTheOwnedCardsCorner()
        {
            TableBox button = RowOf(ContentOf(HeaderScreen.Explore)).Box(HeaderButtonKind.OwnedCards);
            TableBox badge = HeaderBand.BadgeBox(button, 20f);
            Assert.That(badge.W, Is.EqualTo(32f));
            Assert.That(badge.Right, Is.EqualTo(button.X + 26f + 32f));
            Assert.That(badge.Y, Is.EqualTo(button.Y));
            Assert.That(badge.H, Is.EqualTo(24f));
            Assert.That(badge.Inside(HeaderBand.Band), Is.True, "it stays on the band: " + badge);
            Assert.That(HeaderBand.BadgeBox(button, 9f).W, Is.EqualTo(30f), "30 wide at least");
        }

        [Test]
        public void AShortPlace_LeavesTheRegionOut()
        {
            Assert.That(HeaderBand.ShortPlace("第 7 層　爛れた世界樹の間（寄生の領域）"), Is.EqualTo("第 7 層　爛れた世界樹の間"));
            Assert.That(HeaderBand.ShortPlace("第 1 層　陽だまりの樹海"), Is.EqualTo("第 1 層　陽だまりの樹海"));
            Assert.That(HeaderBand.ShortPlace(null), Is.EqualTo(""));
        }

        [Test]
        public void ABubble_OpensUnderTheBand_OnTheStage()
        {
            foreach (HeaderScreen s in Screens)
            {
                HeaderContent c = ContentOf(s);
                HeaderButtonRow row = RowOf(c);
                foreach (HeaderButtonKind k in new[] { HeaderButtonKind.OwnedCards, HeaderButtonKind.Journal, HeaderButtonKind.Settings })
                {
                    if (!row.Has(k)) continue;
                    TableBox button = row.Box(k);
                    TableBox tip = HeaderBand.TipBox(button, 140f, 57f);
                    Assert.That(tip.Y, Is.GreaterThanOrEqualTo(HeaderBand.Band.Bottom), s + " " + k + ": under the band");
                    Assert.That(tip.Y, Is.EqualTo(64f + 8f));
                    Assert.That(tip.Inside(Stage), Is.True, s + " " + k + " " + tip);
                    Assert.That(tip.Right, Is.LessThanOrEqualTo(1892f), s + " " + k);
                    Assert.That(tip.H, Is.EqualTo(57f + 2f * HeaderBand.TipPadY));
                }
            }
            // a bubble wider than the room left of its button is held at the padding
            TableBox narrow = new TableBox(30f, 7.5f, 76f, 64f);
            Assert.That(HeaderBand.TipBox(narrow, 300f, 30f).X, Is.EqualTo(28f));
        }

        [Test]
        public void TheWords_AreComposedHere()
        {
            HeaderFigure days = HeaderBand.DaysFigure(87);
            Assert.That((days.Lead, days.Number, days.Tail), Is.EqualTo(("残り", "87", "日")));
            Assert.That(days.Text, Is.EqualTo("残り87日"));
            HeaderFigure hp = HeaderBand.OutOf(38, 50);
            Assert.That((hp.Lead, hp.Number, hp.Tail), Is.EqualTo(("", "38", "/50")));
            Assert.That(hp.Text, Is.EqualTo("38/50"));
            Assert.That(HeaderBand.OutOf(8, 12).Text, Is.EqualTo("8/12"), "the stamina's real maximum, a temporary rise included");
            Assert.That(HeaderBand.TurnTag(3), Is.EqualTo("ターン 3"));
            Assert.That(HeaderBand.FightTag(2, 3), Is.EqualTo("連戦 2 / 3"));
            Assert.That(HeaderBand.Count(20), Is.EqualTo("20"));
        }

        [Test]
        public void TheOwnedCardsBubble_NamesTheCKey_WhereCOpensThem()
        {
            Assert.That(HeaderBand.TipOf(HeaderScreen.Explore, HeaderButtonKind.OwnedCards), Is.EqualTo("所持カード（C）"), "C opens them on the map");
            Assert.That(HeaderBand.TipOf(HeaderScreen.Battle, HeaderButtonKind.OwnedCards), Is.EqualTo("所持カード（C）"), "and in battle");
            foreach (HeaderScreen s in new[] { HeaderScreen.Base, HeaderScreen.Table })
            {
                string tip = HeaderBand.TipOf(s, HeaderButtonKind.OwnedCards);
                Assert.That(tip, Is.EqualTo("所持カード"), s + ": no C key here");
                Assert.That(tip, Does.Not.Contain("C"), s.ToString());
            }
            foreach (HeaderScreen s in Screens)
            {
                Assert.That(HeaderBand.TipOf(s, HeaderButtonKind.Journal), Is.EqualTo("手記（J）"), s + ": J opens the journal everywhere");
                Assert.That(HeaderBand.TipOf(s, HeaderButtonKind.Settings), Is.EqualTo("設定（Esc）"), s + ": Esc opens the settings everywhere");
            }
        }

        [Test]
        public void TheBattlesTags_AddTheRunOfFights_FromTwoFights()
        {
            Assert.That(HeaderBand.BattleTags(3, 1, 1), Is.EqualTo(new[] { "ターン 3" }));
            Assert.That(HeaderBand.BattleTags(3, 0, 0), Is.EqualTo(new[] { "ターン 3" }));
            Assert.That(HeaderBand.BattleTags(5, 2, 3), Is.EqualTo(new[] { "ターン 5", "連戦 2 / 3" }));
            Assert.That(HeaderBand.BattleTags(1, 1, 2), Is.EqualTo(new[] { "ターン 1", "連戦 1 / 2" }));
        }

        [Test]
        public void EveryIcon_StaysInsideItsBox()
        {
            var paths = typeof(HeaderBand.Icons).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral)
                .Select(f => (f.Name, D: (string)f.GetRawConstantValue())).ToList();
            Assert.That(paths.Count, Is.EqualTo(13));
            foreach ((string name, string d) in paths)
            {
                RectF b = PathData.Parse(d).ControlBounds();
                Assert.That(b.Left >= 0f && b.Top >= 0f && b.Right <= 24f && b.Bottom <= 24f, Is.True, name + " " + b);
            }
        }

        private static readonly Regex FontSize = new Regex(@"(?:font:\s*(?:\d+\s+)?(?:italic\s+)?([\d.]+)px|font-size:\s*([\d.]+)px)", RegexOptions.CultureInvariant);

        private static IEnumerable<(string Name, string Css)> Rules() =>
            typeof(HeaderBand.Css).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral)
                .Select(f => (f.Name, (string)f.GetRawConstantValue()));

        [Test]
        public void EveryText_IsSixteenPxOrMore_InTheBodyColourUnderTwentyFour()
        {
            int texts = 0;
            foreach ((string name, string css) in Rules())
            {
                foreach (Match m in FontSize.Matches(css))
                {
                    texts++;
                    float px = float.Parse(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value, CultureInfo.InvariantCulture);
                    Assert.That(px, Is.GreaterThanOrEqualTo(16f), name);
                    // the count is dark on the amber pill, as the canvas draws it, and a slip's words on light paper
                    if (px < 24f && name != nameof(HeaderBand.Css.BadgeText) && name != nameof(HeaderBand.Css.TipText))
                        Assert.That(Regex.IsMatch(css, @"(^|;)\s*color\s*:"), Is.False, name + ": under 24 px the text keeps the body colour");
                }
            }
            Assert.That(texts, Is.EqualTo(11), "the band's texts were read");
        }

        [Test]
        public void Amber_StaysOnTheStaminaAndTheDecksCount()
        {
            string[] amber = Rules().Where(r => r.Css.Contains("--amber")).Select(r => r.Name).OrderBy(n => n).ToArray();
            Assert.That(amber, Is.EqualTo(new[] { "Badge", "StaminaPip" }));
        }
    }
}
