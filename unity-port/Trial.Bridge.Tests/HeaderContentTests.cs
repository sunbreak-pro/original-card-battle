// What the shared header band (#1074) shows on each screen: the place and its tags, the figures, and which button is
// pressable or lit (the table's owned cards stay lit, the exploration's follow whether the cards may open now).
using Depiction;
using NUnit.Framework;

namespace Trial.Bridge.Tests
{
    public sealed class HeaderContentTests
    {
        private static readonly HeaderCalendar Running = HeaderCalendar.Of(87, false);

        [Test]
        public void TheBase_ShowsTheBaseAtFullStrength_AndOpensTheTable()
        {
            HeaderContent c = HeaderContent.ForBase(Running, 50, 10, 20);
            Assert.That(c.Screen, Is.EqualTo(HeaderScreen.Base));
            Assert.That(c.PlaceName, Is.EqualTo("拠点"));
            Assert.That(c.PlaceArt, Is.EqualTo(HeaderPlaceArt.Base));
            Assert.That(c.Tags, Is.Empty);
            Assert.That(c.BackChip, Is.False);
            Assert.That(c.HpFigure.Text, Is.EqualTo("50/50"));
            Assert.That(c.StaminaFigure.Text, Is.EqualTo("10/10"));
            Assert.That(c.Days.Text, Is.EqualTo("残り87日"));
            Assert.That(c.DeckBadge, Is.EqualTo("20"));
            Assert.That(c.OwnedCards, Is.EqualTo(HeaderButtonState.Ready));
            Assert.That(c.OwnedCards.Pressable, Is.True);
        }

        [Test]
        public void TheTable_KeepsTheOwnedCardsLit_AndOffersTheWayBack()
        {
            HeaderContent c = HeaderContent.ForTable(Running, 50, 10, 24);
            Assert.That(c.Screen, Is.EqualTo(HeaderScreen.Table));
            Assert.That(c.PlaceName, Is.EqualTo("拠点"));
            Assert.That(c.Tags, Is.EqualTo(new[] { "支度の卓" }));
            Assert.That(c.BackChip, Is.True);
            Assert.That(c.OwnedCards.Lit, Is.True);
            Assert.That(c.OwnedCards.Enabled, Is.True, "lit, not dimmed");
            Assert.That(c.OwnedCards.Pressable, Is.False, "the table is the screen it opens");
            Assert.That(c.DeckBadge, Is.EqualTo("24"));
            Assert.That(c.HpFigure.Text, Is.EqualTo("50/50"));
        }

        [Test]
        public void TheExploration_OpensTheOwnedCards_OnlyWhileTheyMayOpen()
        {
            HeaderContent open = HeaderContent.ForExplore("第 1 層　燦光の樹海", Running, 38, 50, 8, 10, 20, canOpenCards: true);
            Assert.That(open.PlaceName, Is.EqualTo("第 1 層　燦光の樹海"));
            Assert.That(open.PlaceArt, Is.EqualTo(HeaderPlaceArt.Layer));
            Assert.That(open.Tags, Is.Empty);
            Assert.That(open.OwnedCards.Pressable, Is.True);
            Assert.That(open.HpFigure.Text, Is.EqualTo("38/50"));
            Assert.That(open.StaminaFigure.Text, Is.EqualTo("8/10"));

            HeaderContent shut = HeaderContent.ForExplore("第 1 層　燦光の樹海", Running, 38, 50, 8, 10, 20, canOpenCards: false, canOpenSettings: false);
            Assert.That(shut.OwnedCards, Is.EqualTo(HeaderButtonState.Off));
            Assert.That(shut.OwnedCards.Shown, Is.True, "it stays where it is, dimmed");
            Assert.That(shut.OwnedCards.Pressable, Is.False);
            Assert.That(shut.Settings.Pressable, Is.False);
            Assert.That(shut.Journal.Pressable, Is.True);
        }

        [Test]
        public void TheBattle_ShowsTheOwnedCards_OnlyWithADeckToCount()
        {
            HeaderContent c = HeaderContent.ForBattle("第 1 層　燦光の樹海", 3, 2, 3, Running, 31, 50, 5, 10);
            Assert.That(c.Screen, Is.EqualTo(HeaderScreen.Battle));
            Assert.That(c.Tags, Is.EqualTo(new[] { "ターン 3", "連戦 2 / 3" }));
            Assert.That(c.OwnedCards, Is.EqualTo(HeaderButtonState.Hidden), "a fight outside an exploration has none to read");
            Assert.That(c.OwnedCards.Pressable, Is.False);
            HeaderContent carried = HeaderContent.ForBattle("第 1 層", 3, 1, 1, Running, 31, 50, 5, 10, deckCount: 20);
            Assert.That(carried.OwnedCards, Is.EqualTo(HeaderButtonState.Ready), "Koudai-san, 2026-12-30");
            Assert.That(carried.DeckBadge, Is.EqualTo("20"));
            Assert.That(c.Settings.Pressable, Is.True);
            Assert.That(c.Journal.Pressable, Is.True);

            HeaderContent noSettings = HeaderContent.ForBattle("第 1 層　燦光の樹海", 1, 1, 1, Running, 50, 50, 10, 10, canOpenSettings: false);
            Assert.That(noSettings.Settings, Is.EqualTo(HeaderButtonState.Off), "it stays in its place, dimmed");
            Assert.That(noSettings.Tags, Is.EqualTo(new[] { "ターン 1" }));
        }

        [Test]
        public void TheMap_StandsInABattleEnteredFromOne()
        {
            Assert.That(HeaderContent.ForBattle("第 1 層", 1, 1, 1, Running, 50, 50, 10, 10, hasMap: true).Map, Is.EqualTo(HeaderButtonState.Ready));
            Assert.That(HeaderContent.ForBattle("第 1 層", 1, 1, 1, Running, 50, 50, 10, 10).Map, Is.EqualTo(HeaderButtonState.Hidden));
            Assert.That(HeaderContent.ForExplore("第 1 層", Running, 50, 50, 10, 10, 20, true).Map, Is.EqualTo(HeaderButtonState.On), "the map is that screen");
        }

        [Test]
        public void TheMapsBand_CarriesTheBattlesNumbers_AndOnlyClosesTheMap()
        {
            HeaderContent battle = HeaderContent.ForBattle("第 1 層　燦光の樹海", 4, 2, 3, Running, 17, 50, 3, 10, hasMap: true, deckCount: 20, commands: true);
            HeaderContent c = HeaderContent.ForMapInBattle(battle);
            Assert.That(c.PlaceName, Is.EqualTo(battle.PlaceName));
            Assert.That(c.Tags, Is.EqualTo(new[] { "ターン 4", "連戦 2 / 3" }));
            Assert.That((c.Hp, c.MaxHp, c.Stamina, c.MaxStamina), Is.EqualTo((17, 50, 3, 10)));
            Assert.That(c.Calendar, Is.SameAs(battle.Calendar));
            Assert.That(c.ShowsStamina, Is.EqualTo(battle.ShowsStamina));
            Assert.That(c.DeckBadge, Is.EqualTo("20"));
            Assert.That(c.Map.Lit && c.Map.Pressable, Is.True, "a press on it goes back to the battle");
            foreach (HeaderButtonKind kind in HeaderBand.Buttons)
            {
                Assert.That(c.StateOf(kind).Shown, Is.EqualTo(battle.StateOf(kind).Shown), kind + ": the row keeps its places");
                if (kind != HeaderButtonKind.Map) Assert.That(c.StateOf(kind).Pressable, Is.False, kind.ToString());
            }
            Assert.That(battle.Map, Is.EqualTo(HeaderButtonState.Ready), "the battle's own band is left as it was");
        }

        [Test]
        public void TheOwnedCardsRule_ByScreen()
        {
            Assert.That(HeaderContent.OwnedCardsState(HeaderScreen.Base, false), Is.EqualTo(HeaderButtonState.Ready));
            Assert.That(HeaderContent.OwnedCardsState(HeaderScreen.Table, false), Is.EqualTo(HeaderButtonState.On));
            Assert.That(HeaderContent.OwnedCardsState(HeaderScreen.Explore, true), Is.EqualTo(HeaderButtonState.Ready));
            Assert.That(HeaderContent.OwnedCardsState(HeaderScreen.Explore, false), Is.EqualTo(HeaderButtonState.Off));
            Assert.That(HeaderContent.OwnedCardsState(HeaderScreen.Battle, true), Is.EqualTo(HeaderButtonState.Ready));
            Assert.That(HeaderContent.OwnedCardsState(HeaderScreen.Battle, false), Is.EqualTo(HeaderButtonState.Off));
        }

        [Test]
        public void TheTechniques_OpenFromTheMapAndTheDream_AndTheMapLeadsBack()
        {
            HeaderContent map = HeaderContent.ForExplore("第 1 層", null, 30, 30, 3, 3, 0, false, commands: true);
            HeaderContent page = HeaderContent.ForPrepOnTheRoad("第 1 層", null, 30, 30, 3, 3);
            Assert.That((map.Map.Lit, map.Map.Pressable, map.Techniques.Lit, map.Techniques.Pressable), Is.EqualTo((true, false, false, true)));
            Assert.That((page.Map.Lit, page.Map.Pressable, page.Techniques.Lit, page.Techniques.Pressable), Is.EqualTo((false, true, true, true)));
            Assert.That(HeaderContent.ForPrep(30).Techniques, Is.EqualTo(HeaderButtonState.Open));
            Assert.That(HeaderContent.ForExplore("第 1 層", null, 30, 30, 3, 3, 20, true).Techniques.Shown, Is.False, "the card battle has none");
            Assert.That(HeaderContent.ForBattle("第 1 層", 1, 1, 1, null, 30, 30, 3, 3, commands: true).Techniques.Shown, Is.False, "nothing is changed in a fight");
        }

        [Test]
        public void TheJournal_IsPressableOnEveryScreen()
        {
            HeaderContent[] all =
            {
                HeaderContent.ForBase(Running, 50, 10, 20),
                HeaderContent.ForTable(Running, 50, 10, 20),
                HeaderContent.ForExplore("第 2 層　■■の秘跡", Running, 30, 50, 6, 10, 22, true),
                HeaderContent.ForBattle("第 2 層　■■の秘跡", 1, 1, 1, Running, 30, 50, 6, 10),
            };
            foreach (HeaderContent c in all)
            {
                Assert.That(c.Journal.Pressable, Is.True, c.Screen.ToString());
                Assert.That(c.StateOf(HeaderButtonKind.Journal), Is.EqualTo(c.Journal));
            }
        }

        [Test]
        public void AButtonState_CanBeSwappedByKind()
        {
            HeaderContent c = HeaderContent.ForExplore("第 1 層　燦光の樹海", Running, 38, 50, 8, 10, 20, true);
            c.SetState(HeaderButtonKind.OwnedCards, HeaderButtonState.Off);
            Assert.That(c.OwnedCards, Is.EqualTo(HeaderButtonState.Off));
            c.SetState(HeaderButtonKind.Map, HeaderButtonState.Ready);
            Assert.That(c.StateOf(HeaderButtonKind.Map).Shown, Is.True);
            Assert.That(HeaderButtonState.Hidden.Pressable, Is.False);
            Assert.That(HeaderButtonState.On.ToString(), Is.EqualTo("lit"));
        }

        [Test]
        public void AFrozenCalendar_CarriesAShortNote()
        {
            HeaderCalendar frozen = HeaderCalendar.Of(41, true);
            Assert.That(frozen.ShownNote, Is.EqualTo("暦は止まっている"));
            Assert.That(HeaderCalendar.Of(41, true, "竜王が戻るまで 41 日").ShownNote, Is.EqualTo("竜王が戻るまで 41 日"));
            Assert.That(HeaderCalendar.Of(41, false, "竜王が戻るまで 41 日").ShownNote, Is.EqualTo(""), "a running calendar shows no note");
            Assert.That(HeaderContent.ForBase(frozen, 50, 10, 20).Calendar.Frozen, Is.True);
        }

        [Test]
        public void NoCalendar_LeavesTheCalendarOut_OnEveryScreen()
        {
            Assert.That(HeaderContent.ForBase(null, 50, 10, 20).HasCalendar, Is.False);
            Assert.That(HeaderContent.ForTable(null, 50, 10, 20).HasCalendar, Is.False);
            Assert.That(HeaderContent.ForExplore("第 1 層", null, 38, 50, 8, 10, 20, true).HasCalendar, Is.False);
            Assert.That(HeaderContent.ForBattle("第 1 層", 1, 1, 1, null, 38, 50, 8, 10).HasCalendar, Is.False);
            Assert.That(HeaderContent.ForBase(Running, 50, 10, 20).HasCalendar, Is.True);
        }

        [Test]
        public void ALayersTime_StandsWhereTheDaysStood()
        {
            HeaderCalendar map = HeaderCalendar.Of(new global::Exploration.ExplorationScreen { Clock = new DungeonCore.LayerClock(2) });
            Assert.That((map.Picture, map.Figure.Text, map.NextPicture, map.ShownNote), Is.EqualTo(("sun", "1/3", "night", "2")), "pictures and figures alone (Koudai-san, 2027-01-02)");
            Assert.That(map.Words, Is.EqualTo(new[] { "1 日目の昼", "夜まであと 2 回" }), "a hover says them");
            HeaderCalendar night = HeaderCalendar.Of(new global::Exploration.ExplorationScreen { Clock = new DungeonCore.LayerClock(4) });
            Assert.That((night.Picture, night.Figure.Text, night.NextPicture, night.ShownNote), Is.EqualTo(("night", "1/3", "sun", "3")));
            HeaderCalendar dark = HeaderCalendar.Of(new global::Exploration.ExplorationScreen { Clock = new DungeonCore.LayerClock(4, 5) });
            Assert.That((dark.Picture, dark.NextPicture, dark.ShownNote), Is.EqualTo(("night", "night", "2")), "no sun on layer 5");
            Assert.That(HeaderCalendar.Of(new global::Exploration.ExplorationScreen { Clock = new DungeonCore.LayerClock(0, 7) }), Is.Null, "time does not pass on layer 7");
            HeaderCalendar battle = map.Shortened();
            Assert.That(battle.ShownNote, Is.EqualTo("2"));
            Assert.That(battle.Figure.Text, Is.EqualTo(map.Figure.Text));
            Assert.That(map.WithoutNote().Figure.Text, Is.EqualTo(map.Figure.Text));
            HeaderCalendar won = HeaderCalendar.Of(new global::Exploration.ExplorationScreen { Clock = new DungeonCore.LayerClock(18), TimeStands = true });
            Assert.That(won.ShownNote, Is.Empty, "no boss comes any more");
            Assert.That(won.Words, Has.Count.EqualTo(1));
            Assert.That(won.Shortened().ShownNote, Is.Empty);
        }

        [Test]
        public void TheBattle_TakesTheShortNote_WhileTheCalendarStandsStill()
        {
            HeaderCalendar frozen = HeaderCalendar.Of(41, true, "竜王が戻るまで 12 日。暦は止まっている");
            HeaderContent battle = HeaderContent.ForBattle("第 7 層　爛れた世界樹の間（寄生の領域）", 3, 2, 3, frozen, 120, 120, 12, 12);
            Assert.That(battle.Calendar.ShownNote, Is.EqualTo(HeaderBand.FrozenNote), "the turn tags and the buttons leave no room for the long note");
            Assert.That((battle.Calendar.DaysLeft, battle.Calendar.Frozen), Is.EqualTo((41, true)));
            Assert.That(frozen.ShownNote, Is.EqualTo("竜王が戻るまで 12 日。暦は止まっている"), "the calendar handed in stays as it was");
            Assert.That(HeaderContent.ForExplore("第 1 層", frozen, 38, 50, 8, 10, 20, true).Calendar.ShownNote, Is.EqualTo(frozen.ShownNote),
                "the exploration keeps the long note");
            Assert.That(HeaderContent.ForBattle("第 1 層", 1, 1, 1, Running, 38, 50, 8, 10).Calendar.ShownNote, Is.EqualTo(""));
        }
    }
}
