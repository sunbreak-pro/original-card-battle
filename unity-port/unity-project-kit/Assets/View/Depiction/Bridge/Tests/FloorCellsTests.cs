// #242: the floor of battle-visual-v1 §4.2 as the script carries it — the cells a card reaches, the
// cells the shown omen aims at, the hit mark of §4.4, and where both figures stand after a move.
// Runs under `dotnet test` (Depiction.Bridge.Tests.csproj) and in Unity's EditMode runner from the
// same file.
using System.Linq;
using BattleCore;
using BattleCore.Tests;
using NUnit.Framework;

namespace Depiction.Bridge.Tests
{
    public class FloorCellsTests
    {
        private static readonly IRng NoShuffle = new FixedRng(0.9999999);

        private static readonly CardDef[] Hand =
        {
            CardCatalog.KesaCut, CardCatalog.Feint, CardCatalog.Brace, CardCatalog.ShadowLunge, CardCatalog.BackLeap,
        };

        /// <summary>The polearm on the slice's line at the given gap, the writer past the opening.</summary>
        private static (BattleState State, CoreScriptWriter Writer) Begin(int gap)
        {
            var setup = new BattleSetup(RulePolearm.Def, Cards.BuildDeck(Hand, 1), BattleSetup.SliceFieldCells, StartGap: gap);
            BattleState state = TurnLoop.Start(setup, NoShuffle).State;
            var writer = new CoreScriptWriter(setup.Enemy);
            writer.Opening(state);
            return (state, writer);
        }

        // ---- §4.2 届くマスの光 -------------------------------------------------------------------------

        [Test]
        public void ACardAimedAtTheEnemy_ReachesTheCellsItsReachCountsFromThePlayersFront()
        {
            // The player on cell 2: gap 0 is cell 3, gap 1 is cell 4, gap 2 is cell 5.
            Assert.That(FloorCells.ReachOf(CardCatalog.KesaCut, 2, 1, 6), Is.EqualTo(new[] { 3, 4 }), "0〜1");
            Assert.That(FloorCells.ReachOf(CardCatalog.ShadowLunge, 2, 1, 6), Is.EqualTo(new[] { 4, 5 }), "1〜2");
        }

        [Test]
        public void TheReach_StopsAtTheEndOfTheLine()
        {
            Assert.That(FloorCells.ReachOf(CardCatalog.ShadowLunge, 4, 1, 6), Is.EqualTo(new[] { 6 }));
            Assert.That(FloorCells.ReachOf(CardCatalog.ShadowLunge, 5, 1, 6), Is.Empty);
        }

        [Test]
        public void ACardAimedAtNobody_LightsNoCell()
        {
            Assert.That(FloorCells.ReachOf(CardCatalog.Brace, 2, 1, 6), Is.Empty);
            Assert.That(FloorCells.ReachOf(CardCatalog.BackLeap, 2, 1, 6), Is.Empty);
        }

        // ---- §4.2 狙うマス / §4.4 当たり外れの印 ---------------------------------------------------------

        [Test]
        public void TheAimedCells_AreTheCoresTargetCells_FromWhereTheEnemyStands()
        {
            BattleState state = Begin(3).State;
            var omen = new Omen("side_sweep", new OmenLabel(OmenKind.Attack, new Reach(0, 1)));

            // The enemy on cell 6: gap 0 is cell 5, gap 1 is cell 4, lowest first.
            Assert.That(FloorCells.AimOf(omen, state.Enemy, 6), Is.EqualTo(new[] { 4, 5 }));
            Assert.That(FloorCells.AimOf(omen, state.Enemy, 6),
                Is.EqualTo(EnemyAi.TargetCells(omen.Label, state.Enemy with { Cell = 6 })));
            Assert.That(FloorCells.AimOf(new Omen("crouch", new OmenLabel(OmenKind.Guard)), state.Enemy, 6), Is.Empty);
        }

        [Test]
        public void TheHitMark_SaysWhetherThePlayerStandsInTheAimedCells()
        {
            var omen = new Omen("side_sweep", new OmenLabel(OmenKind.Attack, new Reach(0, 1)));
            int[] aim = { 4, 5 };

            Assert.That(FloorCells.HitOf(omen, aim, 4, 1), Is.EqualTo(OmenHit.Lands));
            Assert.That(FloorCells.HitOf(omen, aim, 2, 1), Is.EqualTo(OmenHit.Misses));
            Assert.That(FloorCells.HitOf(omen, aim, 3, 2), Is.EqualTo(OmenHit.Lands), "a body on 3-4: its near edge, 4, is aimed at");
            Assert.That(FloorCells.HitOf(omen, new[] { 2 }, 2, 2), Is.EqualTo(OmenHit.Misses),
                "a body on 2-3: its far cell, 2, does not count; the core measures N from the near edge (FarCell)");
            Assert.That(FloorCells.HitOf(new Omen("crouch", new OmenLabel(OmenKind.Guard)), aim, 4, 1), Is.EqualTo(OmenHit.None),
                "an action that aims at nobody has no mark");
        }

        // ---- the writer ---------------------------------------------------------------------------

        [Test]
        public void TheWritersFrame_CarriesTheFloorAsTheCoreStands()
        {
            var (state, writer) = Begin(1);
            StepResult begin = TurnLoop.BeginPlayerTurn(state, NoShuffle);
            DepictionFrame frame = writer.Write(begin.Events, begin.State).Last().After;
            BattleState now = begin.State;

            Assert.That(frame.Floor.Cells, Is.EqualTo(now.FieldCells));
            Assert.That(frame.Floor.PlayerCell, Is.EqualTo(now.Player.Cell));
            Assert.That(frame.Floor.EnemyCell, Is.EqualTo(now.Enemy.Cell));
            Assert.That(frame.Floor.EnemySize, Is.EqualTo(now.Enemy.Size));
            Assert.That(frame.Floor.Gap, Is.EqualTo(now.GapTo(0)));
            Assert.That(frame.Omen.Visible, Is.True, "step 5 shows the first omen");
            Assert.That(frame.Floor.AimCells, Is.EqualTo(EnemyAi.TargetCells(now.Omen.Label, now.Enemy)));
            OmenPreview preview = TurnLoop.PreviewOmen(now, 0);
            OmenHit expected = now.Omen.Label.Reach == null ? OmenHit.None
                : preview.Lands ? OmenHit.Lands : OmenHit.Misses;
            Assert.That(frame.Omen.Hit, Is.EqualTo(expected));
        }

        [Test]
        public void TheHitMark_IsTheCoresLands_EvenWhenTheEnemysTurnStartMovesIt()
        {
            // 歪みの根 at stage 3 sways a cell forward or back at its own turn start (TurnLoop.Sway),
            // before it acts. The core's OmenPreview plays that sway; the cells drawn now do not. On a
            // player cell where the two disagree, the mark must follow the core.
            EnemyDef root = Enemies.DistortionRoot;
            var setup = new BattleSetup(root, Cards.BuildDeck(Hand, 1), 8, StartGap: 3);
            BattleState s = TurnLoop.BeginPlayerTurn(TurnLoop.Start(setup, NoShuffle).State, NoShuffle).State;
            s = s.WithEnemy(s.Enemy with { Hp = 60 });
            s = TurnLoop.EndTurn(s, NoShuffle).State; // stages 2 and 3 are held from this step 12
            // One cell short of the far end: the omen's reach (0〜4 at stage 3) ends inside the line, and
            // the sway has room either way. On turn 2 it steps back, so the player on cell 1 is drawn
            // inside the aimed cells while the core says the blow will not reach them.
            s = s.WithEnemy(s.Enemy with { Cell = s.FieldCells - s.Enemy.Size });

            int differing = 0;
            for (int cell = 1; cell < s.Enemy.Cell; cell++)
            {
                BattleState at = s with { Player = s.Player with { Cell = cell } };
                var writer = new CoreScriptWriter(root);
                writer.Opening(at);
                StepResult begin = TurnLoop.BeginPlayerTurn(at, NoShuffle);
                DepictionFrame frame = writer.Write(begin.Events, begin.State).Last().After;
                BattleState now = begin.State;
                if (now.Result != GameResult.Ongoing || now.Omen == null || now.Omen.Label.Reach == null) continue;
                OmenPreview preview = TurnLoop.PreviewOmen(now, 0);
                if (preview == null || preview.Rests) continue;

                Assert.That(frame.Omen.Hit, Is.EqualTo(preview.Lands ? OmenHit.Lands : OmenHit.Misses), "player on cell " + cell);
                OmenHit fromCellsNow = FloorCells.HitOf(now.Omen, frame.Floor.AimCells, now.Player.Cell, now.Player.Size);
                if (fromCellsNow != frame.Omen.Hit) differing++;
            }
            Assert.That(differing, Is.GreaterThan(0), "the sway makes the core's Lands differ from the cells drawn on some cell");
        }

        [Test]
        public void TheOpening_AimsAtNoCell_WhileTheOmenIsHidden()
        {
            var (state, writer) = Begin(1);
            DepictionFrame frame = writer.Opening(state);

            Assert.That(frame.Floor.Cells, Is.EqualTo(BattleSetup.SliceFieldCells));
            Assert.That(frame.Floor.AimCells, Is.Empty);
            Assert.That(frame.Omen.Hit, Is.EqualTo(OmenHit.None));
        }

        [Test]
        public void EachCardOfTheHand_CarriesTheCellsItReaches()
        {
            var (state, writer) = Begin(1);
            StepResult begin = TurnLoop.BeginPlayerTurn(state, NoShuffle);
            DepictionFrame frame = writer.Write(begin.Events, begin.State).Last().After;
            int player = begin.State.Player.Cell;

            Assert.That(frame.Hand.First(c => c.Name == "袈裟斬り").ReachCells, Is.EqualTo(new[] { player + 1, player + 2 }));
            Assert.That(frame.Hand.First(c => c.Name == "影踏み").ReachCells, Is.EqualTo(new[] { player + 2, player + 3 }));
            Assert.That(frame.Hand.First(c => c.Name == "呼吸を整える").ReachCells, Is.Empty);
        }

        [Test]
        public void AMove_CarriesWhereBothStandAfterIt()
        {
            var (state, writer) = Begin(0);
            StepResult begin = TurnLoop.BeginPlayerTurn(state, NoShuffle);
            writer.Write(begin.Events, begin.State);

            string feint = begin.State.Hand.First(c => c.Def.Id == "feint").InstanceId;
            StepResult play = TurnLoop.PlayCard(begin.State, feint, NoShuffle);
            DepictionEvent ev = writer.Write(play.Events, play.State)[0];
            Cue move = ev.Cues.Last(c => c.Kind == CueKind.RangeSwitch);

            Assert.That(move.PlayerCellAfter, Is.EqualTo(play.State.Player.Cell));
            Assert.That(move.EnemyCellAfter, Is.EqualTo(play.State.Enemy.Cell));
            Assert.That(move.GapAfter, Is.EqualTo(play.State.GapTo(0)));
            Assert.That(ev.After.Floor.Gap, Is.EqualTo(move.GapAfter));
        }

        [TestCase("feint", 0, 1)]
        [TestCase("boar_rush", 2, 2)]
        public void AMove_CarriesHowManyCellsItWalked(string cardId, int gap, int cells)
        {
            // battle_ui_ux_v2 §5.7 順 1 (#586): the walk takes 160 ms a cell, so each move's cue carries
            // the cells the core moved, in the order the core moved them.
            CardDef def = CardCatalog.All.Single(c => c.Id == cardId);
            var setup = new BattleSetup(RulePolearm.Def, Cards.BuildDeck(new[] { def, CardCatalog.Brace }, 3),
                BattleSetup.SliceFieldCells, StartGap: gap);
            BattleState state = TurnLoop.Start(setup, NoShuffle).State;
            var writer = new CoreScriptWriter(setup.Enemy);
            writer.Opening(state);
            StepResult begin = TurnLoop.BeginPlayerTurn(state, NoShuffle);
            writer.Write(begin.Events, begin.State);

            string card = begin.State.Hand.First(c => c.Def.Id == cardId).InstanceId;
            StepResult play = TurnLoop.PlayCard(begin.State, card, NoShuffle);
            DepictionEvent ev = writer.Write(play.Events, play.State)[0];

            int[] walked = play.Events.OfType<CellsMoved>().Select(m => System.Math.Abs(m.To - m.From)).ToArray();
            Assert.That(walked, Is.EqualTo(new[] { cells }), cardId + " from gap " + gap);
            Assert.That(ev.Cues.Where(c => c.Kind == CueKind.RangeSwitch).Select(c => c.CellsMoved), Is.EqualTo(walked));
        }
    }
}
