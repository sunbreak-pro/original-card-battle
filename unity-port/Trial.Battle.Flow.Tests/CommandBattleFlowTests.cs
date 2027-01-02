// dotnet-only: whole command battles (command_battle_v1) played through BattlePlayer against the fake hand, field and hud.
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using Depiction;
using Depiction.Bridge;
using NUnit.Framework;
using Trial.Battle.Flow.Tests.Fakes;

namespace Trial.Battle.Flow.Tests
{
    public class CommandBattleFlowTests
    {
        private static CoreBattleSource Launch(string lineage, string enemy, params string[] more) => new BattleLaunch
        {
            EnemyId = enemy, MoreEnemyIds = more.ToList(), FieldCells = more.Length > 0 ? 8 : 6, Seed = 3, PlayerMaxHp = BattlePlayerFlowTests.SturdyHp,
            Commands = CommandKit.Of(lineage),
        }.CreateSource();

        /// <summary>The usable technique that leaves the enemies the least HP, or the one that leaves the hero nearer and with more Guard. Without the nearness a school of stepping guards waits out of reach for ever.</summary>
        private static BattleAuto Auto() => new BattleAuto
        {
            FreeStep = _ => 0,
            Choose = (source, played) =>
            {
                if (played >= 6) return null;
                ICommandDesk desk = ((ITrialSource)source).Commands;
                CommandTile best = null;
                int score = int.MinValue;
                foreach (CommandTile tile in desk.Tiles(-1).Where(t => t.Usable))
                {
                    TracePlan plan = desk.Plan(new List<string> { tile.Id }, -1);
                    int worth = plan.Damage * 10 + plan.PlayerGuardAfter + plan.PlayerCellAfter * 10;
                    if (worth > score) (best, score) = (tile, worth);
                }
                return best == null ? null : new BattleAutoPick(best.Id, desk.AimAt(best.Id, -1));
            },
        };

        [TestCaseSource(nameof(Lineages))]
        public void AFight_PlaysToTheEnd_WithNoPlanMismatch(string lineage)
        {
            foreach (CoreBattleSource source in new[] { Launch(lineage, Enemies.PolearmWarpedId), Launch(lineage, BattlePlayerFlowTests.Pair[0], BattlePlayerFlowTests.Pair[1]) })
            {
                var rig = new Rig(source, Auto());
                rig.Start();
                Assert.That(rig.RunUntil(() => rig.Finished > 0, 3_600_000f, 4f), "the battle ends");
                Assert.That(rig.Player.PlanErrors, Is.EqualTo(0), string.Join("\n", rig.Log.Errors));
                Assert.That(rig.Log.Errors, Is.Empty);
                Assert.That(rig.SourceErrors, Is.Empty);
                Assert.That(rig.Source.Events.Count(e => e.Ev.Technique), Is.GreaterThan(0));
                Assert.That(rig.Audio.Plays.Select(p => p.Name), Has.Some.StartsWith("tech_").And.Some.EqualTo("foe").And.None.EqualTo("hitSlash"));
                Assert.That(rig.EventEnds.Count, Is.EqualTo(rig.Source.Events.Count));
            }
        }

        /// <summary>Every event of a fight whose blows are a run: its techniques and chains are on the screen cut by cut, in one motion.</summary>
        [TestCaseSource(nameof(Lineages))]
        public void ATechniqueOfSeveralCuts_LandsEachOfThemOnEveryEnemyItReaches(string lineage)
        {
            var rig = new Rig(Launch(lineage, BattlePlayerFlowTests.Pair[0], BattlePlayerFlowTests.Pair[1]), Auto());
            rig.Start();
            Assert.That(rig.RunUntil(() => rig.Finished > 0, 3_600_000f, 4f), "the battle ends");
            List<DepictionEvent> blows = rig.Source.Events.Select(e => e.Ev).ToList();
            List<CutRun> runs = blows.Select(CutRun.Of).Where(r => r != null).ToList();
            int landed = blows.Sum(ev => ev.Cues.Where(c => c.Kind == CueKind.Slash && c.Source == UnitSide.Player).Sum(c => c.Cuts?.Count ?? 1));
            Assert.That(rig.Field.Strikes.Count + rig.Field.Splashed.Count, Is.EqualTo(landed));
            Assert.That(rig.Field.Strikes.Max(s => s.Cut) + 1, Is.EqualTo(runs.Select(r => r.Count).DefaultIfEmpty(1).Max()));
            foreach (CutRun run in runs.Where(r => r.Several))
                Assert.That(TechniqueMotions.CutsOf(run.Motion).Count, Is.GreaterThanOrEqualTo(run.Count), run.Motion + ": a moment for every cut");
            foreach (DepictionEvent ev in blows)
                foreach (Cue swing in ev.Cues.Where(c => c.Cuts != null))
                {
                    int hp = ev.Cues.Where(c => c.Unit == swing.Unit && (c == swing || c.Kind == CueKind.Hit) && c.HpAfter != Cue.Unchanged && !c.Burst).Select(c => c.HpAfter).DefaultIfEmpty(swing.Cuts.Last().HpAfter).First();
                    Assert.That(swing.Cuts.Last().HpAfter, Is.EqualTo(hp), "the last cut leaves what the sum does");
                }
        }

        private static IEnumerable<string> Lineages() => CommandCore.LineageCatalog.All.Select(l => l.Id);
    }
}
