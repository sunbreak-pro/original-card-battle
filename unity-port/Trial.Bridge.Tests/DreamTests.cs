// 灰の夢 as its scene sees it, after a fall and in a run, and through the save (CAMP_FACILITIES_DESIGN.md §7).
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using DungeonCore;
using Exploration;
using Exploration.Bridge;
using InheritanceCore;
using NUnit.Framework;
using static Trial.Bridge.Tests.LifeTestKit;

namespace Trial.Bridge.Tests
{
    public sealed class DreamTests
    {
        private const string Stag = "vine_crown_stag";

        private static Lineage Fallen(CommandRecord record, IEnumerable<BossProof> proofs = null, InheritanceCore.Journal journal = null)
        {
            Lineage lineage = Inheritance.NewLineage(7, carryOver: true);
            return lineage.WithCarryover(new Carryover(null, null, journal, proofs, record));
        }

        private static FallStay Stay(Lineage lineage) => new FallStay(() => lineage, l => lineage = l);

        private static DreamButton Opened(DreamCard card) => card.Buttons.Single(b => b.Main);

        private static string Text(CommandRecord record) => Json.Stringify(record.ToJson());

        // ---- after a fall ----

        [Test]
        public void TheBand_ShowsTheLight_AndDoesNotNameTheFall()
        {
            DreamRecord two = DreamRecord.Empty.Gain(2);
            HeaderContent band = HeaderContent.ForDream(Stay(Fallen(CommandRecord.Empty.WithDream(two))));
            Assert.That((band.Light?.Text, band.Tags.Count), Is.EqualTo(("2/3", 0)));
            Assert.That(HeaderContent.ForMapInBattle(HeaderContent.ForBattle("第 1 層", 1, 1, 1, null, 30, 30, 3, 3, hasMap: true, commands: true).WithLight(band.Light)).Light?.Text, Is.EqualTo("2/3"));
            Assert.That(DepartGate.BandOf(0, null, commands: true).Light?.Text, Is.EqualTo("0/3"));
            Assert.That(DepartGate.BandOf(20).Light, Is.Null, "the card battle's explorer carries no lantern");
        }

        [Test]
        public void TheWordsOfAFall_TellWhatIsKept()
        {
            CommandRecord bare = CommandRecord.Empty, kept = bare.WithShards(1).WithDream(DreamRecord.Empty.Gain(2));
            Assert.That(FallWords.ToDream, Is.EqualTo("再び夢の中へ"));
            Assert.That(FallWords.Lines(1, "走竜", bare, new string[0]), Is.EqualTo(new[] { "第 1 層で、走竜に倒された。" }));
            Assert.That(FallWords.Lines(1, "走竜", kept, new[] { "突き", "霞" }).Skip(1), Is.EqualTo(new[] { "灯 2つと、石板のかけら 1つは、失われない。", "戦いの中で、新しい技「突き」「霞」を見つけた。" }));
        }

        [Test]
        public void AfterAFall_EverySwordMayBePulled_AndTheFireWakesAtOnce()
        {
            FallStay stay = Stay(Fallen(new CommandRecord(new[] { new ChainUse("c_split", 3), new ChainUse("c_shadow", 1) })));
            Assert.That(stay.Ready, Is.EqualTo(new[] { "c_split" }));
            Assert.That(DreamTable.Pictures(stay).Last().Name, Is.EqualTo(DreamTable.GlowingSword));
            DreamCard swords = DreamTable.CardOf(DreamSpot.Swords, stay);
            Assert.That((swords.Items.Single().Id, swords.Most), Is.EqualTo(("c_split", 1)));
            Opened(swords).Act(new[] { "c_split" });
            Assert.That(stay.Record.Learned, Is.EqualTo(new[] { "c_split" }));
            Assert.That(DreamTable.Pictures(stay).Select(p => p.Name), Has.None.EqualTo(DreamTable.GlowingSword));
            DreamCard fire = DreamTable.CardOf(DreamSpot.Fire, stay);
            Assert.That((Opened(fire).Go, Opened(fire).Act), Is.EqualTo((DreamGo.Wake, (Action<IReadOnlyList<string>>)null)));
            Assert.That(fire.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "目を覚ます", "まだここにいる" }), "the supplies are chosen at the camp");
        }

        [Test]
        public void AnEmber_MustBePlacedBeforeWaking_AndOpensABand_AndIsChosenFor()
        {
            FallStay stay = Stay(Fallen(new CommandRecord(), new[] { new BossProof(Stag, null) }));
            Assert.That(DreamTable.Called(stay), Is.EqualTo(DreamSpot.Stone));
            Assert.That(Opened(DreamTable.CardOf(DreamSpot.Fire, stay)).Go, Is.EqualTo(DreamGo.Stone));
            DreamCard card = DreamTable.CardOf(DreamSpot.Stone, stay);
            Assert.That(card.Title, Is.EqualTo("大鹿の火種"));
            Assert.That(card.Items.Select(i => i.Id), Is.EqualTo(new[] { "Fire", "FightAgain", "WinStamina", "LongerStay", "Return" }));
            Opened(card).Act(new[] { "FightAgain" });
            Assert.That((stay.Dream.OpenBands, stay.Dream.Has(EmberGift.FightAgain), stay.EmbersWaiting.Count), Is.EqualTo((2, true, 0)));
            Assert.That(DreamTable.CardOf(DreamSpot.Stone, stay), Is.Null, "the stone's own screen");
            Assert.That(DreamTable.Pictures(stay).Select(p => p.Name), Does.Contain("stone-band-2").And.Contain("shade-oojika"));
        }

        [Test]
        public void MoreTechniquesThanTheStoneKeeps_AreChosenAtTheRing_BeforeWaking()
        {
            var dream = new DreamRecord(lit: new[] { 5, 0, 0, 0 }, embers: new[] { new PlacedEmber(Stag, EmberGift.Fire) });
            CommandRecord record = new CommandRecord(techniques: new[] { "kindle", "focus" }, dream: dream).AfterFall(1);
            FallStay stay = Stay(Fallen(record));
            Assert.That(stay.MustChooseKept, Is.True);
            Assert.That(Opened(DreamTable.CardOf(DreamSpot.Fire, stay)).Go, Is.EqualTo(DreamGo.Swords));
            DreamCard keep = DreamTable.CardOf(DreamSpot.Swords, stay);
            Assert.That((keep.Most, keep.Items.Count), Is.EqualTo((1, 2)));
            Opened(keep).Act(new[] { "focus" });
            Assert.That((stay.Record.Techniques.Single(), stay.Record.Lapsed.Single(), stay.MustChooseKept), Is.EqualTo(("focus", "kindle", false)));
            Assert.That(DreamTable.CardOf(DreamSpot.Swords, stay).Buttons.Select(b => b.Label), Does.Contain("引き継ぐ技を選び直す"));
            stay.Keep(new[] { "kindle" });
            Assert.That(stay.Record.Techniques, Is.EqualTo(new[] { "kindle" }));
        }

        [Test]
        public void TheStone_RaisesTheBodyTheNextLifeSetsOutWith()
        {
            FallStay stay = Stay(Fallen(new CommandRecord(shards: 9, dream: new DreamRecord(light: 3, poured: 9))));
            stay.Pour();
            for (int i = 0; i < 3; i++) stay.Kindle(StoneColumn.Vitality);
            Assert.That((stay.MaxHp, stay.MaxStamina, stay.Dream.Poured), Is.EqualTo((60, 11, 3)));
            LifeStart ls = Inheritance.StartLife(Fallen(stay.Record));
            Expedition raw = Life.LifeSetup(Clone(Life.MakeStart(ls, Plain(ls), "moon"))).Expedition;
            Assert.That((raw.Dreams, raw.Session.State.MaxHp, raw.Session.State.Hp, raw.Session.State.MaxStamina), Is.EqualTo((true, 60, 60, 11)));
        }

        [Test]
        public void TheBase_IsTheDream_BeforeTheFirstRunToo()
        {
            Lineage lineage = Inheritance.NewLineage(7, carryOver: true);
            Assert.That(FallStay.Holds(lineage), Is.True);
            Assert.That(FallStay.Holds(Inheritance.StartLife(lineage).Lineage), Is.False, "a run is under way");

            var stay = new FallStay(() => lineage, l => lineage = l);
            foreach (DreamPlace place in DreamTable.Places) DreamTable.CardOf(place.Spot, stay);
            Assert.That((stay.MayWake, HeaderContent.ForDream(stay).Techniques.Pressable), Is.EqualTo((true, true)));
            Assert.That(DreamTable.CardOf(DreamSpot.Fire, stay).Buttons[0].Go, Is.EqualTo(DreamGo.Wake));
            Assert.That(lineage.Carryover.Commands, Is.Null, "looking round writes nothing");
            stay.Pour();
            Assert.That(lineage.Carryover.Commands, Is.Not.Null);
        }

        // ---- in a run ----

        /// <summary>A life, walked by the stand-in player, that lay down by night with this record.</summary>
        private static (LifeStartData Start, Expedition Raw, RecordedExpedition Ex) Asleep(CommandRecord record, DreamCause cause = DreamCause.Night)
        {
            for (ulong seed = 1; seed <= 60; seed++)
            {
                LifeStart ls = Inheritance.StartLife(Inheritance.NewLineage(seed, carryOver: true).WithCarryover(new Carryover(null, null, null, null, record)));
                DepartureChoice choice = Departure(ls);
                LifeStartData start = Clone(Life.MakeStart(ls, choice, "moon"));
                Expedition raw = Life.LifeSetup(start).Expedition;
                RecordedExpedition ex = Recorder.RecordExpedition(raw);
                try
                {
                    Walk(ex, (open, st) => open.FirstOrDefault(n => n.Kind == NodeKind.Rest) ?? open[0], new WalkOptions { OnDream = e => { if (e.Session.State.Dream.Cause == cause) throw new Dreamt(); } });
                }
                catch (Dreamt)
                {
                    return (start, raw, ex);
                }
            }
            throw new AssertionException("nobody lay down by night");
        }

        [Test]
        public void TheStagsEmber_IsPlacedInTheDreamAfterIt_AndTheNextLayerWaits()
        {
            var strong = new DreamRecord(lit: new[] { 0, 0, 14, 12 });
            (LifeStartData start, Expedition raw, RecordedExpedition ex) = Asleep(new CommandRecord(dream: strong), DreamCause.Boss);
            var stay = new RestStay(ex);
            Assert.That((stay.Arrival, stay.EmbersWaiting.Single()), Is.EqualTo((DreamArrival.Boss, Stag)));
            global::Exploration.ExplorationScreen won = raw.Session.Screen();
            Assert.That(won.Clock, Is.Not.Null);
            Assert.That((HeaderCalendar.Of(won).ShownNote, won.Signs.Any(s => s.Text.Contains("階層ボスが"))), Is.EqualTo(("", false)), "the boss is down: none is coming");
            DreamCard summary = LayerSummary.Of(raw);
            Assert.That((summary.Title, summary.Lines.Count), Is.EqualTo(("1層を突破した", 3)));
            Assert.That(summary.Lines[0], Is.EqualTo("かかった日数：" + won.Clock.Day + "日（" + ClockText.Label(won.Clock) + "にボスを倒した）"));
            string first = raw.TechniqueRecord.Techniques[0];
            Assert.That((raw.FoundThisRun[0], summary.Lines[1].Contains(CommandCore.CommandCatalog.Get(first).Name)), Is.EqualTo((first, true)));
            Assert.That(summary.Lines[2], Does.Contain(raw.Events[0].Name));
            Assert.That((raw.LeavesEmber(Stag), FallWords.EmberTaken(raw, new[] { Stag })), Is.EqualTo((true, "大鹿の火種を手に入れた")));
            Opened(DreamTable.CardOf(DreamSpot.Stone, stay)).Act(new[] { "LongerStay" });
            Assert.That(FallWords.EmberTaken(raw, new[] { Stag }), Is.Null, "a boss leaves one 火種");
            Assert.That((stay.Dream.OpenBands, stay.EmbersWaiting.Count), Is.EqualTo((2, 0)));
            stay.Rest();
            Assert.That(ex.Wake(), Is.True);
            Assert.That((raw.Session.InDream, raw.Session.State.Profile.Layer, raw.Session.State.Clock.Days), Is.EqualTo((false, 2, 4)));
            Assert.That(Snap(Replayed(start, ex.Log)), Is.EqualTo(Snap(raw)));
        }

        [Test]
        public void ALostFight_IsFoughtAgainOnceARun_AsItWasEntered()
        {
            (LifeStartData start, Expedition raw, RecordedExpedition ex) = Set(new DreamRecord(embers: new[] { new PlacedEmber(Stag, EmberGift.FightAgain) }));
            raw.Session.StartEntryBattle();
            ExplorationState before = raw.Session.State;
            EncounterBattle first = Lose(ex);
            Assert.That(ex.CanFightAgain, Is.True);
            Assert.That(ex.FightAgain(), Is.True);
            Assert.That((raw.Battle, raw.Session.State), Is.EqualTo(((EncounterBattle)null, before)));
            Assert.That(raw.Moves, Is.Not.Empty, "the moves seen stay in the journal");
            EncounterBattle second = Lose(ex);
            Assert.That((second.HandIn.Hp, second.HandIn.Seed, second.HandIn.Encounter), Is.EqualTo((first.HandIn.Hp, first.HandIn.Seed, first.HandIn.Encounter)));
            Assert.That((ex.CanFightAgain, ex.FightAgain()), Is.EqualTo((false, false)), "once a run");
            ex.Return();
            Assert.That(raw.Session.State.Phase, Is.EqualTo(RunPhase.Fallen));
            Assert.That(Snap(Replayed(start, ex.Log)), Is.EqualTo(Snap(raw)));

            RecordedExpedition without = Set(DreamRecord.Empty).Ex;
            without.Raw.Session.StartEntryBattle();
            Lose(without);
            Assert.That(without.CanFightAgain, Is.False);
        }

        private static (LifeStartData Start, Expedition Raw, RecordedExpedition Ex) Set(DreamRecord dream)
        {
            LifeStart ls = Inheritance.StartLife(Fallen(new CommandRecord(dream: dream)));
            LifeStartData start = Clone(Life.MakeStart(ls, Plain(ls), "moon"));
            Expedition raw = Life.LifeSetup(start).Expedition;
            return (start, raw, Recorder.RecordExpedition(raw));
        }

        private static EncounterBattle Lose(RecordedExpedition ex)
        {
            RecordedBattle battle = ex.StartEncounter();
            while (!battle.Over)
            {
                RecordedSource source = battle.StartNext();
                for (int i = 0; i < 20000 && !source.Finished; i++)
                    if (source.WaitingForPlayer) source.EndTurn();
                    else source.AdvanceAuto();
                battle.Finish(source);
            }
            return battle.Raw;
        }

        private sealed class Dreamt : Exception
        {
        }

        private static Expedition Replayed(LifeStartData start, LifeLog log)
        {
            Expedition again = Life.LifeSetup(Clone(start)).Expedition;
            Recorder.ReplayLife(again, Saved(log));
            return again;
        }

        private static readonly CommandRecord Trained = new CommandRecord(new[] { new ChainUse("c_split", 3) }, shards: 9, dream: new DreamRecord(light: 3, poured: 9));

        [Test]
        public void ANight_GivesTheFireOrASword_AndEveryCallComesBackFromTheSave()
        {
            (LifeStartData start, Expedition raw, RecordedExpedition ex) = Asleep(Trained);
            var stay = new RestStay(ex);
            Assert.That((stay.Arrival, stay.MayWake, stay.SwordsLeft), Is.EqualTo((DreamArrival.Night, false, 1)));
            Assert.That(LayerSummary.Of(raw), Is.Null, "only after the boss");
            Assert.That(Replayed(start, ex.Log).Session.InDream, Is.True, "closed in the dream, opened in the dream");
            Assert.That(DreamTable.ShadeOf(stay), Is.EqualTo(stay.Dream.Foe).And.Not.Null);

            int maxHp = raw.Session.State.MaxHp;
            stay.Pour();
            stay.Kindle(StoneColumn.Vitality);
            Assert.That(raw.Session.State.MaxHp, Is.EqualTo(maxHp + 5), "it works at once");
            DreamButton fire = Opened(DreamTable.CardOf(DreamSpot.Fire, stay));
            Assert.That(fire.Label, Is.EqualTo("休んで目を覚ます"));
            Opened(DreamTable.CardOf(DreamSpot.Swords, stay)).Act(new[] { "c_split" });
            Assert.That((stay.Pulled, stay.MayWake, stay.SwordsLeft), Is.EqualTo((true, true, 0)));
            Assert.That(Opened(DreamTable.CardOf(DreamSpot.Fire, stay)).Label, Is.EqualTo("目を覚ます"));
            Assert.Throws<InvalidOperationException>(stay.Rest);
            Expedition back = Replayed(start, ex.Log);
            Assert.That((Snap(back), Text(back.TechniqueRecord)), Is.EqualTo((Snap(raw), Text(raw.TechniqueRecord))));
            Assert.That(ex.Wake(), Is.True);
            Assert.That((raw.Session.InDream, raw.Session.State.Clock.IsNight), Is.EqualTo((false, true)));
            Assert.That(Snap(Replayed(start, ex.Log)), Is.EqualTo(Snap(raw)));
        }

        [Test]
        public void TheFire_EndsTheNight()
        {
            (_, Expedition raw, RecordedExpedition ex) = Asleep(Trained);
            var stay = new RestStay(ex);
            DreamCard fire = DreamTable.CardOf(DreamSpot.Fire, stay);
            Opened(fire).Act(null);
            Assert.That(fire.Gains.Take(2).Select(g => g.To + "/" + g.Of), Is.EqualTo(new[] { stay.Hp + "/" + stay.MaxHp, stay.Stamina + "/" + stay.MaxStamina }), "the card said what the rest gives");
            Assert.That(ex.Wake(), Is.True);
            Assert.That(raw.Session.State.Clock.IsNight, Is.False);
            Assert.That(raw.TechniqueRecord.Learned, Is.Empty);
        }

        // ---- the screens' places ----

        [Test]
        public void Portraits_StandOnTheScreen_HoweverManyEnemiesWereMet()
        {
            const float title = 52f, twoLines = 69f, top = 96f;
            for (int n = 1; n <= Enemies.All.Count; n++)
            {
                PortraitSize size = DreamTable.PortraitOf(n);
                int rows = (n + size.Columns - 1) / size.Columns;
                float w = size.Columns * (size.W + DreamTable.ItemGap) + 2f * DreamTable.CardPad;
                float h = top + 2f * DreamTable.CardPad + title + DreamTable.TitleGap + twoLines + rows * (size.H + DreamTable.ItemGap) + 2f * DreamTable.BlockGap + DreamTable.ButtonH;
                Assert.That((w <= 1920f, h <= 1080f + DreamTable.ItemGap), Is.EqualTo((true, true)), n + ": " + w + " x " + h);
            }
        }

        [Test]
        public void APlacesName_SaysWhatIsLeftThere()
        {
            (_, _, RecordedExpedition ex) = Asleep(Trained);
            var stay = new RestStay(ex);
            Assert.That(DreamTable.LeftAt(DreamSpot.Swords, stay), Is.EqualTo(1));
            stay.Rest();
            Assert.That(DreamTable.LeftAt(DreamSpot.Swords, stay), Is.EqualTo(0));
            foreach (DreamPlace place in DreamTable.Places) Assert.That(DreamTable.LineOf(place.Spot, stay), Is.Not.Empty);
        }

        [Test]
        public void TheStonesWords_StandForEveryMark_AndSayWhatItGives()
        {
            foreach (StoneColumn column in Enum.GetValues(typeof(StoneColumn))) Assert.That(StoneTable.Column(column).Marks, Has.Count.EqualTo(LanternStone.Depth));
            var lit = new int[LanternStone.Columns];
            for (int m = 0; m < LanternStone.Depth; m++)
            {
                StoneMark mark = StoneTable.Column(StoneColumn.Vitality).Marks[m];
                StonePowers before = new DreamRecord(lit: lit).Powers;
                lit[(int)StoneColumn.Vitality]++;
                StonePowers after = new DreamRecord(lit: lit).Powers;
                bool hp = after.MaxHp > before.MaxHp;
                Assert.That((mark.Before, mark.After), Is.EqualTo(hp ? ((50 + before.MaxHp).ToString(), (50 + after.MaxHp).ToString()) : ((10 + before.MaxStamina).ToString(), (10 + after.MaxStamina).ToString())), "mark " + m);
            }
            for (int m = 0; m < LanternStone.Depth; m++)
            {
                StoneMark mark = StoneTable.Column(StoneColumn.Vessel).Marks[m];
                int cap = new DreamRecord(lit: new[] { m + 1, 0, 0, 0 }).Powers.LightCap;
                if (mark.Title.StartsWith("灯を") && cap < int.MaxValue && !mark.Title.Contains("出発")) Assert.That(mark.Title, Does.Contain(cap.ToString()), "mark " + m);
                if (mark.Name.StartsWith("技の枠")) Assert.That(mark.After, Is.EqualTo(new DreamRecord(lit: new[] { m + 1, 0, 0, 0 }).Powers.TechniqueSlots + "個"), "mark " + m);
            }
        }

        [Test]
        public void WhatAMarkLacks_IsSaid()
        {
            CommandRecord r = new CommandRecord(shards: 0, dream: new DreamRecord(light: 2, lit: new[] { 1, 0, 0, 0 }));
            Assert.That(StoneTable.WhyNot(r, StoneColumn.Vessel, 1), Is.EqualTo("灯があと1つ、かけらがあと1つ足りません。"));
            Assert.That(StoneTable.WhyNot(r, StoneColumn.Vessel, 0), Is.EqualTo("この印は、もうともっています。"));
            Assert.That(StoneTable.WhyNot(r, StoneColumn.Vessel, 2), Is.EqualTo("先に、すぐ下の印をともします。"));
            Assert.That(StoneTable.WhyNot(r, StoneColumn.Vessel, 3), Is.EqualTo("第1層のボスの火種を納めるとともせます。"));
            Assert.That(StoneTable.MayLight(r, StoneColumn.Vitality, 0), Is.True);
            Assert.That(StoneTable.CountOf(r.Dream, 0), Is.EqualTo("1/12"));
        }

        [Test]
        public void EveryGroove_RunsUpFromTheLanternToItsMark_InTheWindow()
        {
            for (int c = 0; c < LanternStone.Columns; c++)
                for (int m = 0; m < LanternStone.Depth; m++)
                {
                    foreach (TableBox cut in StoneTable.Grooves(c, m).Append(StoneTable.MarkCut(c, m)))
                        Assert.That(cut.W > 0f && cut.H > 0f && cut.X >= 0f && cut.Y >= 0f && cut.Right <= StoneTable.Window.W && cut.Bottom <= StoneTable.Window.H, Is.True, c + "-" + m + " " + cut);
                    IReadOnlyList<(float X, float Y)> path = StoneTable.Flame(c, m);
                    Assert.That((path[0].X, path[path.Count - 1]), Is.EqualTo((StoneTable.LampX, (StoneTable.X(c), StoneTable.Y(m) + 47f))));
                }
            foreach (TableBox b in Enumerable.Range(0, 4).Select(StoneTable.BandButton).Concat(new[] { StoneTable.Panel, StoneTable.Why, StoneTable.Go, StoneTable.Leave, StoneTable.PourBox }))
                Assert.That(b.X >= StoneTable.Window.Right && b.Right <= 1920f && b.Y >= HeaderBand.Band.Bottom && b.Bottom <= 1080f, Is.True, b.ToString());
        }
    }
}
