// 旅の拠点 as its scene sees it, and through the save (CAMP_FACILITIES_DESIGN.md §7.9).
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
    public sealed class CampTests
    {
        private const string Herb = "yakuso", Hound = "shadow_hound";

        private static (LifeStartData Start, Expedition Raw, RecordedExpedition Ex) SetOut(DreamRecord dream, InheritanceCore.Journal journal = null, ulong seed = 7, params BossProof[] proofs)
        {
            LifeStart ls = Inheritance.StartLife(Inheritance.NewLineage(seed, carryOver: true).WithCarryover(new Carryover(null, null, journal, proofs, new CommandRecord(dream: dream))));
            LifeStartData start = Clone(Life.MakeStart(ls, DeparturePack.Open(ls, null, false, null, null, dream).Choice(), "moon"));
            Expedition raw = Life.LifeSetup(start).Expedition;
            return (start, raw, Recorder.RecordExpedition(raw));
        }

        /// <summary>A run that beat the stag and stands at layer 2's camp.</summary>
        private static (LifeStartData Start, Expedition Raw, RecordedExpedition Ex) Below(DreamRecord dream, params BossProof[] proofs)
        {
            for (ulong seed = 1; seed <= 60; seed++)
            {
                var run = SetOut(new DreamRecord(lit: new[] { 0, 0, 14, 12 }, embers: dream.Embers), seed: seed, proofs: proofs);
                try
                {
                    Walk(run.Ex, (open, st) => open.FirstOrDefault(n => n.Kind == NodeKind.Rest) ?? open[0], new WalkOptions { OnDream = e => { if (e.Session.State.Dream.Cause == DreamCause.Boss) throw new Beaten(); } });
                }
                catch (Beaten)
                {
                    var rest = new RestStay(run.Ex);
                    rest.Rest();
                    run.Ex.Wake();
                    if (run.Raw.Session.State.Profile.Layer == 2) return run;
                }
            }
            throw new AssertionException("nobody beat the stag");
        }

        private sealed class Beaten : Exception
        {
        }

        private static DreamButton Main(DreamCard card) => card.Buttons.Single(b => b.Main);

        private static void IsReplayed((LifeStartData Start, Expedition Raw, RecordedExpedition Ex) run)
        {
            Expedition again = Life.LifeSetup(Clone(run.Start)).Expedition;
            Recorder.ReplayLife(again, Saved(run.Ex.Log));
            string Of(Expedition e) => Snap(e) + Json.Stringify(e.TechniqueRecord.ToJson()) + string.Join(",", e.Session.State.Loadout.Tools.Concat(e.Session.State.Loadout.Consumables).Select(i => i.Id)) + e.Session.Overlooked + e.Session.SawBossWay;
            Assert.That(Of(again), Is.EqualTo(Of(run.Raw)));
        }

        [Test]
        public void PackingAgain_KeepsTheDayAnEmberGave()
        {
            var run = SetOut(new DreamRecord(embers: new[] { new PlacedEmber("x", EmberGift.LongerStay) }));
            Assert.That(run.Raw.Session.State.Clock.Days, Is.EqualTo(4));
            Assert.That(new CampPack(new CampStay(run.Ex)).Add(Herb), Is.True);
            Assert.That(run.Raw.Session.State.Clock.Days, Is.EqualTo(4));
        }

        [Test]
        public void AtTheLanding_AnEmberIsExchangedForAnItem_WhichWorksAtOnce()
        {
            var run = Below(DreamRecord.Empty);
            var stay = new CampStay(run.Ex);
            Assert.That((CampTable.LeftAt(CampSpot.Ember, stay), run.Raw.Session.State.Clock.Days), Is.EqualTo((1, 3)));
            DreamCard store = CampTable.CardOf(CampSpot.Ember, stay);
            Assert.That(store.Items.Select(i => i.Id), Is.EqualTo(Trial.Geometry.ItemArt.EmberItems));
            Main(store).Act(new[] { "ember_sundial" });
            Assert.That((run.Raw.Session.State.Clock.Days, stay.EmbersWaiting.Count, stay.Dream.OpenBands), Is.EqualTo((4, 0, 1)));
            DreamCard after = CampTable.CardOf(CampSpot.Ember, stay);
            Assert.That((after.Items.Count, after.Most, after.Buttons.Count), Is.EqualTo((5, 0, 1)), "the others can be read, and nothing is left to give for them");
            Assert.That(PackContents.Of(new PackSource { Record = run.Raw.TechniqueRecord })[1].Entries.Single().Name, Is.EqualTo("日時計"));
            IsReplayed(run);
        }

        [Test]
        public void TheSameBoss_LeavesAnEmberAgain_UntilThereAreEnoughForEverything()
        {
            const string stag = "vine_crown_stag";
            DreamRecord Used(int again) => new DreamRecord(embers: new[] { new PlacedEmber(stag) }, again: Enumerable.Repeat(stag, again));
            Assert.That(DreamRecord.EmberUses, Is.EqualTo(10));
            Assert.That(DreamRules.EmbersWaiting(new[] { stag }, Used(0)), Is.Empty);
            Assert.That(DreamRules.EmbersWaiting(new[] { stag }, Used(2)), Is.EqualTo(new[] { stag, stag }));
            Assert.That(DreamRules.EmbersWaiting(new[] { stag }, Used(20)).Count, Is.EqualTo(9), "no more than can be used");

            var again = Below(Used(0), new BossProof(stag));
            Assert.That((again.Raw.EmbersWaiting.Single(), again.Raw.ProofsWon.Count, again.Raw.TechniqueRecord.AfterFall(0).Dream.Again.Count), Is.EqualTo((stag, 0, 1)));
            IsReplayed(again);

            Expedition raw = Below(DreamRecord.Empty).Raw;
            Assert.That((raw.EmbersWaiting.Count, raw.LeavesEmber(stag), raw.LeavesEmber(Hound)), Is.EqualTo((1, true, false)));
            LifeStart ls = Inheritance.StartLife(Inheritance.NewLineage(3, carryOver: true).WithCarryover(new Carryover(null, null, null, new[] { new BossProof(stag) }, new CommandRecord(dream: Used(20)))));
            Assert.That(Life.LifeSetup(Clone(Life.MakeStart(ls, DeparturePack.Open(ls, null, false, null, null, DreamRecord.Empty).Choice(), "moon"))).Expedition.LeavesEmber(stag), Is.False);
        }

        [Test]
        public void TheOldMap_ShowsTheChestsAndAltars_OnTheMapAndNowhereElse()
        {
            bool Shown(EventKind? k) => k is EventKind.HeavyChest or EventKind.Shrine;
            int marked = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var run = SetOut(new DreamRecord(embers: new[] { new PlacedEmber("x", EmberGift.Treasures) }), seed: seed);
                Wood wood = run.Raw.Session.State.Map.Wood;
                foreach (NodePanel n in run.Raw.Session.Screen().Nodes)
                {
                    EventKind? hidden = wood.Place(n.Id).Scene;
                    Assert.That(n.Found, Is.EqualTo(Shown(hidden) ? hidden : null), "seed " + seed + " place " + n.Id);
                    if (n.Found.HasValue) Assert.That((n.Seen, n.Lines.Single()), Is.EqualTo((true, CampText.MarkedOnTheOldMap(n.Found.Value))));
                    marked += n.Found.HasValue ? 1 : 0;
                }
                Assert.That(new CampStay(run.Ex).ScenesInSight.Select(id => wood.Place(id).Scene), Has.None.Matches<EventKind?>(k => Shown(k)), "the tower has other places to look into");
                Assert.That(SetOut(DreamRecord.Empty, seed: seed).Raw.Session.Screen().Nodes.Select(n => n.Found), Is.All.Null);
            }
            Assert.That(marked, Is.GreaterThan(0));
        }

        [Test]
        public void TheFirstCamp_PacksTheRun_AndTheNextOneSetsOutWithThat()
        {
            var run = SetOut(DreamRecord.Empty);
            var stay = new CampStay(run.Ex);
            Assert.That((run.Raw.AtCamp, stay.IsFirst, stay.Tools.Count + stay.Consumables.Count), Is.EqualTo((true, true, 0)));
            Assert.That(CampTable.CardOf(CampSpot.Supplies, stay), Is.Null, "the crate's own screen");

            int free = run.Raw.Session.State.Clock.Moves;
            var pack = new CampPack(stay);
            foreach (string id in new[] { "hiyomi_no_suna", "ikitsugi_no_fue", "ryugo_no_fu", Herb, Herb }) Assert.That(pack.Add(id), Is.True, id);
            Assert.That(pack.Add("maai_no_kutsu"), Is.False, "no frame is empty");
            pack.TakeOut(true, 2);
            Assert.That((pack.ToolsCount, pack.ConsumableItems.Single(i => i.Id == Herb).Count, stay.Tools.Count), Is.EqualTo(("道具　2/3", 2, 0)), "nothing is carried until it is taken");
            pack.Take();
            Assert.That(run.Raw.Tools.StartStaminaBonus, Is.GreaterThan(0), "the battles read it");
            Assert.That(run.Raw.Session.State.Clock.Moves, Is.Not.EqualTo(free), "the layer's time has not begun, and starts with what the sand spares");
            Assert.That(run.Ex.PackSupplies(new string[0], new[] { Herb, Herb, Herb, Herb }), Is.False);
            IsReplayed(run);
            var bare = SetOut(DreamRecord.Empty);
            Assert.That(bare.Ex.PackSupplies(new[] { "ikitsugi_no_fue" }, new string[0]), Is.True);
            IsReplayed(bare);

            DreamRecord after = run.Raw.TechniqueRecord.AfterFall(0).Dream;
            DreamRecord read = DreamRecord.FromJson(Json.Parse(Json.Stringify(after.ToJson())));
            Assert.That(read.Pack, Is.EqualTo(new[] { "hiyomi_no_suna", "ikitsugi_no_fue", Herb, Herb }));
            var next = new CampStay(SetOut(read, seed: 8).Ex);
            Assert.That(next.Tools.Concat(next.Consumables), Is.EqualTo(read.Pack));
            Assert.That(new CampPack(next).Consumables, Is.EqualTo(new[] { Herb, Herb }));

            run.Raw.Session.StartEntryBattle();
            Assert.That((run.Raw.AtCamp, run.Ex.PackSupplies(new string[0], new string[0]), run.Raw.Session.Screen().Camp), Is.EqualTo((false, false, (CampMark)null)));
        }

        [Test]
        public void FromTheTower_OneSceneIsSeenInto_AndThereItIs()
        {
            var run = SetOut(DreamRecord.Empty);
            var stay = new CampStay(run.Ex);
            DreamCard rim = CampTable.CardOf(CampSpot.Rim, stay);
            Assert.That(rim.Items, Is.Not.Empty);
            Assert.That(CampTable.LeftAt(CampSpot.Rim, stay), Is.EqualTo(1));
            foreach (DreamItem scene in rim.Items) Assert.That((scene.Way.HasValue, scene.Art.Kind), Is.EqualTo((true, PlaceArtKind.Scene)), scene.Name);
            int id = int.Parse(rim.Items[0].Id);
            Main(rim).Act(new[] { rim.Items[0].Id });
            Assert.That(stay.ScenesInSight, Is.Empty, "one on a run");
            EventKind seen = stay.OverlookedEvent.Value;
            Assert.That(seen, Is.EqualTo(run.Raw.Session.State.Map.Wood.Place(id).Scene));
            string name = ExplorationText.EventName(seen);
            DreamFound found = CampTable.CardOf(CampSpot.Rim, stay).Found;
            Assert.That(found.Name, Is.EqualTo(name));
            Assert.That(found.Text.Contains(name), Is.False, "the name already stands above the text");
            NodePanel node = run.Raw.Session.Screen().Node(id);
            Assert.That((node.Found, node.Lines[0]), Is.EqualTo(((EventKind?)seen, CampText.SeenFromTheCamp(seen))));
            IsReplayed(run);
        }

        [Test]
        public void TheCampsFire_ReadsAMove_OnceALayer()
        {
            string first = Enemies.ById(Hound).Actions.Keys.First();
            var journal = new InheritanceCore.Journal(null, null, "", null, moves: new Dictionary<string, IReadOnlyList<string>> { [Hound] = new[] { first } });
            Assert.That(CampTable.CardOf(CampSpot.Fire, new CampStay(SetOut(DreamRecord.Empty).Ex)).Buttons.Select(b => b.Label), Is.EqualTo(new[] { "手記を開く", "閉じる" }));

            var run = SetOut(DreamRecord.Empty, journal);
            var stay = new CampStay(run.Ex);
            DreamCard fire = CampTable.CardOf(CampSpot.Fire, stay);
            int all = Enemies.ById(Hound).Actions.Count;
            Assert.That((fire.Items.Single().Seen, fire.Items.Single().Moves, CampTable.LeftAt(CampSpot.Fire, stay)), Is.EqualTo((1, all, 1)));
            Main(fire).Act(new[] { fire.Items.Single().Id });
            DreamFound found = Main(fire).Then().Found;
            Assert.That(found.Name, Is.EqualTo(Enemies.ById(Hound).Actions.Values.ElementAt(1).Name));
            Assert.That(found.Text, Is.Not.Empty);
            Assert.That((run.Raw.Moves[Hound].Count, stay.ReadsLeft), Is.EqualTo((2, 0)));
            Assert.That(CampTable.CardOf(CampSpot.Fire, stay).Items, Is.Empty);
            IsReplayed(run);
        }

        [Test]
        public void TheEntrysCard_LeavesTheMarkOpen([Values(1, 2)] int layer)
        {
            const float w = MapSheet.CardW, h = 230f, side = WildLook.CampSide;
            for (ulong seed = 1; seed <= (layer == 1 ? 12u : 1u); seed++)
            {
                ExplorationScreen screen = (layer == 1 ? SetOut(DreamRecord.Empty, seed: seed) : Below(DreamRecord.Empty)).Raw.Session.Screen();
                NodePanel entry = screen.Node(screen.CurrentNodeId);
                var at = new MapPoint(MapLayout.AreaCentreX + MapLayout.OffsetX(entry.SpotX), MapLayout.AreaCentreY + MapLayout.OffsetY(entry.SpotY));
                foreach (MapView view in new[] { MapView.Whole, MapCamera.Near(at, new[] { at }) })
                {
                    MapPoint mid = view.ToStage(at.X, at.Y), mark = view.ToStage(screen.Camp.At.X, screen.Camp.At.Y);
                    float box = WildLook.Target(entry.Kind) * view.Scale, half = side * view.Scale / 2f;
                    MapPoint card = MapSheet.CardAt(mid.X, mid.Y, box, box, w, h, MapSheet.Obstacles(screen, entry.Id, 700f, view));
                    Assert.That(card.X >= mark.X + half || card.X + w <= mark.X - half || card.Y >= mark.Y + half || card.Y + h <= mark.Y - half, Is.True, "seed " + seed);
                }
            }
        }

        [Test]
        public void TheLandingBelow_GivesASupply_AndShowsWhereTheBossIs()
        {
            var run = Below(DreamRecord.Empty);
            var stay = new CampStay(run.Ex);
            Assert.That((run.Raw.AtCamp, stay.IsFirst, run.Ex.PackSupplies(new string[0], new string[0])), Is.EqualTo((true, false, false)));
            int room = RunLoadout.ConsumableSlots - run.Raw.Session.State.Loadout.Consumables.Count;
            Assert.That(stay.SuppliesLeft, Is.EqualTo(Math.Min(1, room)));
            if (stay.SuppliesLeft > 0)
            {
                int left = stay.SuppliesLeft;
                Main(CampTable.CardOf(CampSpot.Supplies, stay)).Act(new[] { Herb });
                Assert.That((stay.SuppliesLeft, run.Raw.Session.State.Loadout.Consumables.Last().Id), Is.EqualTo((left - 1, Herb)));
            }
            int boss = run.Raw.Session.State.Map.Nodes.Single(n => n.Kind == NodeKind.Boss).Id;
            Assert.That(run.Raw.Session.Screen().Node(boss).Seen, Is.False);
            Main(CampTable.CardOf(CampSpot.Rim, stay)).Act(null);
            Assert.That(run.Raw.Session.Screen().Node(boss).Seen, Is.True);
            Assert.That(CampTable.CardOf(CampSpot.Rim, stay).Lines[0], Does.Contain(stay.BossWay));
            IsReplayed(run);
        }

        [Test]
        public void TheBand_LeadsToTheMapAndTheTechniques()
        {
            var stay = new CampStay(SetOut(DreamRecord.Empty).Ex);
            HeaderContent band = HeaderContent.ForCamp(stay);
            Assert.That((band.PlaceName, band.Map.Pressable, band.Techniques.Pressable, band.OwnedCards.Shown), Is.EqualTo(("森の入り口の野営地", true, true, false)));
            Assert.That(HeaderContent.ForPrepAtCamp(stay).Techniques.Lit, Is.True);
            foreach (CampPlace p in CampTable.Places(stay))
            {
                Assert.That(CampTable.LineOf(p.Spot, stay), Is.Not.Empty);
                Assert.That(p.Hit.X >= 0f && p.Hit.Y >= HeaderBand.Band.Bottom && p.Hit.Right <= 1920f && p.Hit.Bottom <= 1000f && p.PinY < 1000f, Is.True, p.Name);
            }
        }

        [Test]
        public void TheOpenedCrate_StandsOnItsBoard()
        {
            var pack = new CampPack(new CampStay(SetOut(DreamRecord.Empty).Ex));
            var boxes = new List<(string Name, TableBox Box, TableBox In)>();
            var board = new TableBox(0f, 0f, CampPack.Board.W, CampPack.Board.H);
            var beside = new TableBox(CampPack.Sheet.Right, 0f, board.W - CampPack.Sheet.Right, board.H);
            for (int i = 0; i < pack.ToolItems.Count; i++) boxes.Add(("tool " + i, CampPack.ToolItem(i), CampPack.Sheet));
            for (int i = 0; i < pack.ConsumableItems.Count; i++) boxes.Add(("consumable " + i, CampPack.ConsumableItem(i), CampPack.Sheet));
            for (int i = 0; i < 4; i++) boxes.Add(("tool slot " + i, CampPack.Slot(true, i, 4), beside));
            for (int i = 0; i < 3; i++) boxes.Add(("consumable slot " + i, CampPack.Slot(false, i, 3), beside));
            boxes.Add(("reader", CampPack.Reader, beside));
            boxes.Add(("take", new TableBox(CampPack.TakeX, CampPack.ButtonY, CampPack.TakeW, CampPack.ButtonH), beside));
            boxes.Add(("close", new TableBox(CampPack.CloseX, CampPack.ButtonY, CampPack.CloseW, CampPack.ButtonH), beside));
            foreach ((string name, TableBox b, TableBox of) in boxes)
                Assert.That(b.X >= of.X && b.Y >= of.Y && b.Right <= of.Right && b.Bottom <= of.Bottom, Is.True, name);
            for (int i = 0; i < boxes.Count; i++)
                for (int j = i + 1; j < boxes.Count; j++)
                    Assert.That(boxes[i].Box.Right <= boxes[j].Box.X || boxes[j].Box.Right <= boxes[i].Box.X || boxes[i].Box.Bottom <= boxes[j].Box.Y || boxes[j].Box.Bottom <= boxes[i].Box.Y, Is.True, boxes[i].Name + " / " + boxes[j].Name);
            Assert.That(pack.Add("haidama"), Is.True, "every item is given from the first");
        }

        [TestCase("東", 0f), TestCase("南", 90f), TestCase("北西", 225f)]
        public void AWay_IsAnArrowsTurn(string way, float degrees) => Assert.That(CampTable.DegreesOf(way), Is.EqualTo(degrees));
    }
}
