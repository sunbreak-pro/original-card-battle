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

        private static IEnumerable<string> Lineages() => CommandCore.LineageCatalog.All.Select(l => l.Id);
    }
}
