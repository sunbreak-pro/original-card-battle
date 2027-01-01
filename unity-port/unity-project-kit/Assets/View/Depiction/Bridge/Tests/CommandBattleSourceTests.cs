using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BattleCore;
using CommandCore;
using NUnit.Framework;

namespace Depiction.Bridge.Tests
{
    public class CommandBattleSourceTests
    {
        private static CommandBattleSource Fight(string enemy, string lineage = "shadow", int seed = 7, IEnumerable<string> known = null, int gap = 1) =>
            CommandBattleSource.Start(new BattleLaunch { EnemyId = enemy, StartGap = gap }.BuildSetup(), CommandKit.Of(lineage, known), seed);

        /// <summary>月影流 with 袈裟斬り found, which 影斬り takes, in place of 散らし斬り.</summary>
        private static CommandBattleSource WithKesa(IEnumerable<string> known = null) =>
            CommandBattleSource.Start(new BattleLaunch { EnemyId = "shadow_hound", StartGap = 3 }.BuildSetup(),
                new CommandKit(new[] { "shadow" }, LineageCatalog.DeckOf(LineageCatalog.Get("shadow")).Select(id => id == "flurry" ? "kesa" : id).ToList(), known), 7);

        private static List<DepictionEvent> Play(CommandBattleSource source, string id)
        {
            CardFace face = source.Frame.Hand.Single(f => f.Id == id);
            Assert.That(source.TryPlay(id, DepictionText.RequiredZone(face.Aim), source.TargetFor(id), out DepictionEvent played), Is.EqualTo(PlayVerdict.Accepted), id);
            var events = new List<DepictionEvent> { played };
            while (!source.WaitingForPlayer && !source.Finished) events.Add(source.AdvanceAuto());
            return events;
        }

        private static CommandBattleSource Opened(CommandBattleSource source)
        {
            while (!source.WaitingForPlayer) source.AdvanceAuto();
            return source;
        }

        [Test]
        public void TheHandHoldsTheTechniquesAndNoPile()
        {
            CommandBattleSource source = Opened(Fight("shadow_hound"));
            Assert.That(source.Frame.Hand.Select(f => f.Id), Is.EquivalentTo(LineageCatalog.DeckOf(LineageCatalog.Get("shadow"))));
            Assert.That(source.Commands.Tiles(-1).Select(t => t.Role), Is.Ordered);
            Assert.That(source.Frame.Piles.Shown, Is.False);
            Assert.That(source.Frame.Player.Stamina, Is.EqualTo(CommandRules.FirstTurnStamina));
            Assert.That(source.Frame.Player.Statuses.Select(c => c.Label), Does.Contain("変幻の構え"));
        }

        [Test]
        public void TheLaunchsStaminaSetsHowTheFightOpens()
        {
            var launch = new BattleLaunch { EnemyId = "shadow_hound", StartGap = 3, StartStamina = 9, MaxStamina = 14, GrownStamina = 4 };
            CommandBattleSource source = Opened(CommandBattleSource.Start(launch.BuildSetup(), CommandKit.Of("shadow"), 7));
            Assert.That((source.Frame.Player.Stamina, source.Frame.Player.StaminaMax), Is.EqualTo((5, 10)));
        }

        [Test]
        public void AChainIsAnEventOfItsOwnAndIsFoundOnce()
        {
            CommandBattleSource source = Opened(WithKesa());
            Play(source, "shadow");
            List<DepictionEvent> events = Play(source, "kesa");
            Assert.That(events.Select(e => e.Kind), Is.EqualTo(new[] { DepictionEventKind.PlayCard, DepictionEventKind.Chain }));
            Assert.That(events[0].CardId, Is.EqualTo("kesa"));
            Assert.That((events[1].Title, events[1].ChainTier, events[1].ChainFound), Is.EqualTo(("影斬り", 1, true)));
            Assert.That(events[1].Cues.Count(c => c.Kind == CueKind.Slash), Is.EqualTo(1), "two cuts are one motion and one number");
            Assert.That(events[1].After.Enemy.Hp, Is.EqualTo(source.State.Enemies[0].Body.Hp));
            Assert.That(source.Commands.Found(-1).Select(c => c.Name), Is.EqualTo(new[] { "影斬り" }));
            Assert.That(source.Commands.Found(-1)[0].Refusal, Is.EqualTo("このターンは使った"));

            CommandBattleSource again = Opened(WithKesa(new[] { "c_shadow" }));
            Play(again, "shadow");
            Assert.That(Play(again, "kesa")[1].ChainFound, Is.False);
        }

        [Test]
        public void ThePredictionKeepsAnUnknownChainToItself()
        {
            string[] line = { "shadow", "kesa" };
            TracePlan blind = Opened(WithKesa()).Commands.Plan(line, -1);
            TracePlan told = Opened(WithKesa(new[] { "c_shadow" })).Commands.Plan(line, -1);
            Assert.That(blind.Marks, Is.Empty);
            Assert.That(told.Marks.Select(m => (m.From, m.To, m.Name)), Is.EqualTo(new[] { (0, 1, "影斬り") }));
            Assert.That(told.Damage, Is.GreaterThan(blind.Damage));
            Assert.That(blind.StaminaAfter, Is.EqualTo(CommandRules.FirstTurnStamina - 2));
        }

        [Test]
        public void ThePredictionIsWhatHappens()
        {
            CommandBattleSource source = Opened(WithKesa(ChainCatalog.All.Select(c => c.Id)));
            string[] line = { "shadow", "kesa", "sweep" };
            TracePlan plan = source.Commands.Plan(line, -1);
            foreach (string id in line) Play(source, id);
            Assert.That(source.Frame.Enemy.Hp, Is.EqualTo(plan.EnemyHpAfter[0]));
            Assert.That(source.Frame.Player.Stamina, Is.EqualTo(plan.StaminaAfter));
            Assert.That(source.Frame.Floor.PlayerCell, Is.EqualTo(plan.PlayerCellAfter));
        }

        [Test]
        public void ATechniqueIsRefusedRightAfterItself()
        {
            CommandBattleSource source = Opened(Fight("shadow_hound"));
            string id = source.Commands.Tiles(-1).First(t => t.Usable && t.Role == CommandRole.Guard).Id;
            Play(source, id);
            Assert.That(source.Inspect(id), Is.EqualTo(PlayVerdict.JustUsed));
            Assert.That(source.Commands.Tiles(-1).Single(t => t.Id == id).Refusal, Is.EqualTo("続けては出せない"));
        }

        [Test]
        public void EveryFightOfTheFirstLayerEndsAndTheFramesFollowTheCore(
            [Values("shadow_hound", "mushroom_folk", "vine_crown_stag")] string enemy, [Values("shadow", "iron", "water", "moon")] string lineage)
        {
            CommandBattleSource source = Fight(enemy, lineage);
            int guard = 0;
            while (!source.Finished && guard++ < 3000)
            {
                DepictionEvent ev;
                if (!source.WaitingForPlayer) ev = source.AdvanceAuto();
                else if (source.AutoCardId.Length > 0)
                {
                    string id = source.AutoCardId;
                    source.TryPlay(id, DepictionText.RequiredZone(source.Frame.Hand.Single(f => f.Id == id).Aim), source.TargetFor(id), out ev);
                }
                else ev = source.EndTurn();
                Assert.That(ev.After, Is.Not.Null);
                Assert.That(EffectPlan.BlockingMs(ev, EffectSwitches.AllOn()), Is.LessThanOrEqualTo(4000), ev.Kind + " " + ev.Title);
                if (source.WaitingForPlayer)
                {
                    Assert.That(source.Frame.Player.Hp, Is.EqualTo(source.State.Player.Hp));
                    Assert.That(source.Frame.Player.Guard, Is.EqualTo(source.State.Player.Guard));
                    Assert.That(source.Frame.Enemies.Select(e => (Math.Max(0, e.Unit.Hp), e.Unit.Guard)), Is.EqualTo(source.State.Enemies.Select(e => (Math.Max(0, e.Body.Hp), e.Body.Guard))));
                }
            }
            Assert.That(source.Finished, Is.True);
        }

        [Test]
        public void TheWoundBleedsInTheTurnEndsEvent()
        {
            CommandBattleSource source = Fight("shadow_hound", "iron");
            var bled = new List<DepictionEventKind>();
            while (!source.Finished)
            {
                DepictionEvent ev = source.WaitingForPlayer ? source.EndTurn() : source.AdvanceAuto();
                if (ev.Cues.Any(c => c.Kind == CueKind.HpChange && c.Text == "出血")) bled.Add(ev.Kind);
            }
            Assert.That(bled, Is.Not.Empty.And.All.EqualTo(DepictionEventKind.TurnEnd));
        }

        [Test]
        public void BleedingOutIsDecidedInTheTurnEndsOwnFrame()
        {
            int ended = 0;
            for (int hp = 1; hp <= 50; hp++)
            {
                var launch = new BattleLaunch { EnemyId = "shadow_hound", StartGap = 1, StartHp = hp };
                CommandBattleSource source = CommandBattleSource.Start(launch.BuildSetup(), CommandKit.Of("iron"), 7);
                while (!source.Finished)
                {
                    DepictionEvent ev = source.WaitingForPlayer ? source.EndTurn() : source.AdvanceAuto();
                    if (!ev.Cues.Any(c => c.Kind == CueKind.HpChange && c.Text == "出血" && c.HpAfter == 0)) continue;
                    Assert.That(ev.After.Outcome, Is.EqualTo(BattleOutcome.Lost));
                    ended++;
                }
            }
            Assert.That(ended, Is.Positive);
        }

        [Test]
        public void TheRaisedAttackIsCalled剣気_AndThePanelSaysWhatItMeans()
        {
            foreach (CommandDef def in CommandCatalog.Basic.Where(def => def.Focus > 0)) Assert.That(CommandText.Of(def.Id), Does.Contain("剣気 " + def.Focus), def.Id);
            Assert.That(CommandText.NotesOf(CommandText.Of("focus")), Has.Count.EqualTo(1).And.Some.StartWith("剣気: "));
            Assert.That(CommandText.NotesOf(CommandText.Of("deflect")), Has.Count.EqualTo(1).And.Some.StartWith("威圧: "));
            Assert.That(CommandText.NotesOf(CommandText.Of("kesa")), Is.Empty);
        }

        [Test]
        public void TheWordsPrintTheCataloguesNumbers()
        {
            foreach (CommandDef def in CommandCatalog.Basic.Concat(CommandCatalog.Learned))
            {
                string does = CommandText.Of(def.Id), lit = CommandText.LitOf(def.Id);
                void Prints(string text, int number, string what)
                {
                    if (number != 0) Assert.That(Regex.Matches(text, @"\d+").Select(m => int.Parse(m.Value)), Does.Contain(number), def.Id + " " + what);
                }
                Prints(does, def.Power, "power");
                Prints(does, def.Guard ?? 0, "guard");
                Prints(does, def.Focus, "focus");
                Prints(does, def.Riposte, "riposte");
                Prints(does, Math.Abs(def.Move), "move");
                Prints(lit, def.Lit.Power, "lit power");
                Prints(lit, def.Lit.Guard, "lit guard");
                Prints(lit, def.Lit.Focus, "lit focus");
                Prints(lit, def.Lit.Riposte, "lit riposte");
            }
            foreach (ChainDef chain in ChainCatalog.All) Assert.That(CommandText.OfChain(chain.Id), Does.Contain(chain.Power + " ダメージ"), chain.Id);
        }

        [Test]
        public void TheWordsGrowWithTheTechnique()
        {
            foreach (CommandDef def in CommandCatalog.Basic)
            {
                string grown = CommandText.Of(def.Id, 2);
                int grows = new[] { def.Power, def.Guard ?? 0, def.Focus, def.Riposte, def.Dulls }.Count(n => n > 0);
                int changed = Regex.Matches(CommandText.Of(def.Id), @"\d+").Zip(Regex.Matches(grown, @"\d+"), (a, b) => a.Value != b.Value).Count(c => c);
                Assert.That(changed, Is.EqualTo(grows), def.Id + ": " + grown);
            }
            Assert.That(CommandText.Of("brush", 2), Is.EqualTo("11 ダメージ。Guard 6"));
            Assert.That(CommandText.Of("deflect", 1), Does.Contain("Guard 6").And.Contain("威圧 4"));
        }
    }
}
