using System.Collections.Generic;
using System.Linq;
using CommandCore;
using NUnit.Framework;

namespace Depiction.Bridge.Tests
{
    public class TechniquePrepTests
    {
        private static readonly CommandRole[] Roles = { CommandRole.Guard, CommandRole.Skill, CommandRole.Attack };

        [Test]
        public void EveryTechniqueAndChain_HasItsMotion()
        {
            IEnumerable<string> ids = CommandCatalog.Basic.Concat(CommandCatalog.Learned).Select(c => c.Id).Concat(ChainCatalog.All.Select(c => c.Id));
            Assert.That(ids.Where(id => TechniqueMotions.NameOf(id) == null), Is.Empty);
        }

        [Test]
        public void AButton_TellsHowHighATechniqueIs_AndItsGrowth()
        {
            Assert.That(new[] { "kesa", "c_split" }.Select(TechniquePrep.CornersOf), Is.EqualTo(new[] { 4, 8 }));
            var prep = new TechniquePrep("iron", uses: new Dictionary<string, int> { ["kesa"] = 30, ["pommel"] = 9 });
            Assert.That(new[] { "kesa", "pommel", "breath" }.Select(prep.RankOf), Is.EqualTo(new[] { 2, 0, 0 }));
            Assert.That(new[] { "kesa", "pommel", "breath" }.Select(id => prep.Mine(id).ToGrow), Is.EqualTo(new[] { 40, 1, 10 }));
        }

        [Test]
        public void EveryButton_HasANumber_TheOneItStartsAFightWith()
        {
            string[] all = CommandCatalog.Basic.Concat(CommandCatalog.Learned).Select(c => c.Id).ToArray();
            foreach (string lineage in CommandKit.All.Select(l => l.Id))
            {
                var prep = new TechniquePrep(lineage);
                Assert.That(all.Where(id => !int.TryParse(prep.Mine(id).Number, out int n) || n <= 0), Is.Empty, lineage);
            }
            var grown = new TechniquePrep("iron", uses: new Dictionary<string, int> { ["kesa"] = 30 });
            Assert.That(int.Parse(grown.Mine("kesa").Number) - int.Parse(new TechniquePrep("iron").Mine("kesa").Number), Is.EqualTo(2 * CommandRules.RankAdd));
            Assert.That((grown.Mine("sew").Icon, grown.Mine("sew").Number), Is.EqualTo((CommandIcon.Sew, "1")));
        }

        [Test]
        public void EachArrangement_IsKeptByItself_AndStartsAsACopy()
        {
            var prep = new TechniquePrep("iron");
            string[] first = prep.Seats.ToArray();
            Assert.That(prep.Open(0), Is.False);
            Assert.That(prep.Open(1), Is.True);
            Assert.That(prep.Seats, Is.EqualTo(first), "a copy of the one in use");
            prep.Toggle(first.First(id => id != null));
            string[] second = prep.Seats.ToArray();
            prep.Choose("water");
            Assert.That(prep.Set, Is.EqualTo(0));
            var again = new TechniquePrep("iron", prep.Kept, sets: prep.SetsInUse);
            Assert.That(again.Set, Is.EqualTo(1));
            Assert.That(again.Seats, Is.EqualTo(second));
            again.Open(0);
            Assert.That(again.Seats, Is.EqualTo(first));
            Assert.That(prep.Kept.Keys.All(TechniquePrep.IsKey) && !TechniquePrep.IsKey("iron#4"), Is.True);
        }

        [Test]
        public void AKeptArrangement_LosesOnlyWhatAFallPutOutOfUse()
        {
            var prep = new TechniquePrep("iron", found: new[] { "drop", "knot" });
            string first = prep.Seats.First(id => id != null);
            prep.Stand(first, 11);
            string[] kept = prep.Seats.ToArray();
            var after = new TechniquePrep("iron", prep.Kept, found: new string[0], lapsed: new[] { "drop", "knot" });
            Assert.That(after.Techniques, Is.EquivalentTo(LineageCatalog.DeckOf(LineageCatalog.Get("iron"), new string[0])));
            Assert.That(after.Seats[11], Is.EqualTo(first));
            for (int i = 0; i < kept.Length; i++)
                if (kept[i] != null && kept[i] != "drop" && kept[i] != "knot") Assert.That(after.Seats[i], Is.EqualTo(kept[i]), "place " + i);
            Assert.That(Roles.SelectMany(after.OutOfUse).Select(t => t.Id), Is.EquivalentTo(new[] { "drop", "knot" }));
        }

        [Test]
        public void OnlyWhatIsInHand_CanBeTaken()
        {
            LineageDef iron = LineageCatalog.Get("iron");
            var prep = new TechniquePrep("iron", found: new[] { "drop" });
            Assert.That(prep.Techniques, Is.EquivalentTo(iron.First.Concat(new[] { "drop", "sweep", "focus" })));
            Assert.That(prep.Toggle("draw") || prep.Stand("draw", 11), Is.False);
            SchoolEntry school = prep.Schools.Single(s => s.Id == "iron");
            Assert.That((school.Techniques, school.AllTechniques), Is.EqualTo((8, 10)));
            Assert.That(Roles.SelectMany(prep.InHand).Select(t => t.Id), Is.EquivalentTo(new[] { "pommel", "brush", "brace", "iron", "parry", "deflect", "walk", "drop" }.Concat(LineageCatalog.Start)));
            Assert.That(Roles.Sum(prep.Unfound), Is.EqualTo(2 + 3));
            Assert.That(Roles.SelectMany(prep.InHand).Where(t => t.New).Select(t => t.Id), Is.EqualTo(new[] { "drop" }), "found and not used yet");
            Assert.That(prep.Common.Where(t => t.Held).Select(t => t.Id), Is.EquivalentTo(LineageCatalog.Start));
            Assert.That(new TechniquePrep("iron", found: new[] { "knot" }).Common.Where(t => t.Held).Select(t => t.Id), Does.Contain("knot"));
            Assert.That(CommandText.FeatsLeft(new[] { "knot", "drop" }), Has.Count.EqualTo(2).And.None.Contains("倒す"));

            var kept = new Dictionary<string, IReadOnlyList<string>> { ["iron"] = new TechniquePrep("iron").Seats };
            Assert.That(new TechniquePrep("iron", kept, found: new[] { "drop" }).Seats, Is.EquivalentTo(prep.Seats), "places holding what is not in hand are filled anew");
        }

        [Test]
        public void EverySchoolStartsWithItsOwnTwelve_EachInItsRolesPlaces()
        {
            foreach (LineageDef l in LineageCatalog.All)
            {
                var prep = new TechniquePrep(l.Id);
                Assert.That(prep.Seats, Is.EquivalentTo(LineageCatalog.DeckOf(l)), l.Id);
                foreach (CommandRole role in Roles) Assert.That(prep.CountOf(role), Is.EqualTo(4), l.Id + " " + role);
                CommandKind[] kinds = { CommandKind.Guard, CommandKind.Skill, CommandKind.Attack };
                for (int i = 0; i < CommandSeats.Count; i++) Assert.That(CommandCatalog.Get(prep.Seats[i]).Kind, Is.EqualTo(kinds[i / 4]), l.Id + " " + i);
                Assert.That(prep.Lacks, Is.Empty, l.Id);
                Assert.That(prep.Kit().Lineages, Is.EqualTo(new[] { l.Id }));
            }
        }

        [Test]
        public void AFullRoleTakesNoMore_AndATechniquePutBackLeavesItsPlace()
        {
            var prep = new TechniquePrep("iron");
            string spare = LineageCatalog.Common.First(id => !prep.Has(id));
            string taken = prep.Techniques.First(id => CommandCatalog.Get(id).Kind == CommandCatalog.Get(spare).Kind);
            int place = prep.Seats.ToList().IndexOf(taken);
            Assert.That(prep.Toggle(spare), Is.False);
            Assert.That(prep.Toggle(taken), Is.True);
            Assert.That(prep.Seats[place], Is.Null);
            Assert.That(prep.Toggle(spare), Is.True);
            Assert.That(prep.Seats[place], Is.EqualTo(spare));
        }

        [Test]
        public void ATechniqueOfAnotherSchoolIsNotTaken()
        {
            var prep = new TechniquePrep("water");
            prep.Toggle(prep.Techniques.First(id => CommandCatalog.Get(id).Kind == CommandKind.Attack));
            Assert.That(prep.Toggle("over"), Is.False);
        }

        [Test]
        public void EachSchoolKeepsWhatItWasLeftWith_AlsoThroughASave()
        {
            var prep = new TechniquePrep("iron");
            string gone = prep.Techniques[0];
            prep.Toggle(gone);
            prep.Choose("moon");
            Assert.That(prep.Techniques, Has.Count.EqualTo(12));
            prep.Choose("iron");
            Assert.That(prep.Has(gone), Is.False);
            Assert.That(new TechniquePrep("iron", prep.Kept).Seats, Is.EqualTo(prep.Seats));
        }

        [Test]
        public void PlacesThatBreakTheRulesAreFilledAnew()
        {
            string[] wrong = new string[12];
            wrong[0] = "over";
            var kept = new Dictionary<string, IReadOnlyList<string>> { ["water"] = wrong, ["iron"] = new[] { "iron" }, ["moon"] = new string[12] };
            foreach (string id in kept.Keys) Assert.That(new TechniquePrep(id, kept).Techniques, Has.Count.EqualTo(12), id);
        }

        [Test]
        public void TwoOnTheBoardChangePlaces_AndOneFromTheListTakesAPlaceOnlyWithinItsRolesFour()
        {
            var prep = new TechniquePrep("iron");
            string[] before = prep.Seats.ToArray();
            Assert.That(prep.Stand(before[0], 9), Is.True);
            Assert.That((prep.Seats[9], prep.Seats[0]), Is.EqualTo((before[0], before[9])));
            Assert.That(prep.Rearranged, Is.True);
            string guard = LineageCatalog.Common.First(id => !prep.Has(id) && CommandCatalog.Get(id).Kind == CommandKind.Guard);
            Assert.That(prep.Stand(guard, 0), Is.False, "a fifth guard on an attack");
            Assert.That(prep.Stand(guard, 9), Is.True, "onto a guard");
            Assert.That(prep.Has(before[0]), Is.False);
            string[] held = prep.Techniques.ToArray();
            prep.Reset();
            Assert.That(prep.Rearranged, Is.False);
            Assert.That(prep.Techniques, Is.EquivalentTo(held));
        }

        [Test]
        public void TheFightsButtonsStandWhereTheyWerePut()
        {
            var prep = new TechniquePrep("iron");
            prep.Stand(prep.Seats[0], 9);
            CommandBattleSource source = CommandBattleSource.Start(new BattleLaunch().BuildSetup(), prep.Kit(), 7);
            foreach (CommandTile tile in source.Commands.Tiles(-1))
            {
                Assert.That(prep.Seats[tile.Seat], Is.EqualTo(tile.Id));
                Assert.That(tile.Lineage, Is.EqualTo(LineageCatalog.Common.Contains(tile.Id) ? "" : "iron"));
            }
        }

        [Test]
        public void TheFightNeedsAnAttackAndAStepForward()
        {
            var prep = new TechniquePrep("shadow");
            foreach (string id in prep.Techniques.Where(id => CommandCatalog.Get(id).Kind == CommandKind.Attack)) prep.Toggle(id);
            Assert.That(prep.Lacks, Does.Contain("アタック"));
            prep.Toggle("thrust");
            foreach (string id in prep.Techniques.Where(id => id != "thrust")) prep.Toggle(id);
            Assert.That(prep.Lacks, Does.Contain("前へ出る技"));
            prep.Toggle("kesa");
            Assert.That(prep.Lacks, Is.Empty);
            foreach (LineageDef l in LineageCatalog.All) Assert.That(new TechniquePrep(l.Id, found: new string[0]).Lacks, Is.Empty, l.Id + " with what it starts with");
        }

        [Test]
        public void TheRowsAndTheListSayWhatTheCatalogueHolds()
        {
            var prep = new TechniquePrep("shadow", known: new[] { "c_shadow" });
            Assert.That(prep.Schools.Select(s => s.Id), Is.EqualTo(CommandKit.All.Select(l => l.Id)));
            Assert.That(prep.Schools.All(s => s.Name.Length > 0 && s.StanceName.Length > 0 && s.Stance.Length > 0), Is.True);
            Assert.That((prep.Schools[0].Found, prep.Schools[0].Chains), Is.EqualTo((1, 9)));
            TechniqueEntry kesa = new TechniquePrep("iron").Mine("kesa");
            Assert.That((kesa.Name, kesa.Role), Is.EqualTo(("袈裟斬り", CommandRole.Attack)));
            Assert.That(kesa.Text, Does.EndWith("間合い 0〜2"));
        }
    }
}
