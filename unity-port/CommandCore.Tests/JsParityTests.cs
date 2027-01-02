using System.Text.Json;
using BattleCore;

namespace CommandCore.Tests
{
    /// <summary>
    /// The same techniques on the same line give what the prototype's engine.js gives (Fixtures/js-oracle.mjs).
    /// what command_battle_v1 §9 lists as meant to differ is worked around here, beside the line that does it.
    /// </summary>
    public class JsParityTests
    {
        private static readonly JsonElement Rows =
            JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "js-oracle.json"))).RootElement;

        private static IEnumerable<TestCaseData> Cases() => Rows.EnumerateArray().Select(r => new TestCaseData(r).SetArgDisplayNames(r.GetProperty("name").GetString()!));

        private static int[] Ints(JsonElement row, string name) => row.GetProperty(name).EnumerateArray().Select(e => e.GetInt32()).ToArray();

        private static bool[] Bools(JsonElement row, string name) => row.GetProperty(name).EnumerateArray().Select(e => e.GetBoolean()).ToArray();

        [TestCaseSource(nameof(Cases))]
        public void GivesWhatThePrototypeGives(JsonElement row)
        {
            var seq = row.GetProperty("seq").EnumerateArray().Select(e => e.GetString()!).ToList();
            var ranks = row.GetProperty("rank").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt32());
            var stance = row.GetProperty("stance").GetString() switch
            {
                "water" => CommandStance.Water, "wall" => CommandStance.IronWall, "change" => CommandStance.Shifting, "moon" => CommandStance.Moon, _ => CommandStance.None,
            };
            int guard = row.GetProperty("guard").GetInt32();
            var rng = new SeededRng(1);
            var battle = Boards.Open(row.GetProperty("omen").GetString()!, row.GetProperty("foes").GetInt32(), row.GetProperty("cell").GetInt32(), seq.Concat(row.GetProperty("then").EnumerateArray().Select(e => e.GetString()!)), stance, ranks, guard, foeCell: row.GetProperty("at").GetInt32());

            // A push into the edge hurts here (the core's 壁のダメージ) and does nothing in the prototype.
            int wall = 0;
            foreach (string id in seq)
            {
                var step = CommandLoop.Use(battle, id, rng);
                wall += step.Events.OfType<WallHit>().Sum(w => w.Damage);
                battle = step.State;
            }

            var foes = battle.Core.Enemies.Select(e => e.Body).ToList();
            Assert.Multiple(() =>
            {
                Assert.That(battle.SpentChains.OrderBy(c => c, StringComparer.Ordinal), Is.EqualTo(row.GetProperty("chains").EnumerateArray().Select(e => e.GetString())));
                Assert.That(foes.Select(f => f.Hp + wall), Is.EqualTo(Ints(row, "foeHp")), "enemy HP");
                Assert.That(foes.Select(f => f.Cell), Is.EqualTo(Ints(row, "foeCell")), "enemy cell");
                Assert.That(foes.Select(f => f.Guard), Is.EqualTo(Ints(row, "foeGuard")), "enemy Guard");
                Assert.That(foes.Select(f => f.Dulled), Is.EqualTo(Ints(row, "dulled")), "taken off the next attack");
                Assert.That(foes.Select(f => f.Statuses.Has(StatusKind.Slow)), Is.EqualTo(Bools(row, "slowed")), "slowed");
                Assert.That(foes.Select(f => f.Stalled), Is.EqualTo(Bools(row, "stalled")), "stalled");
                Assert.That(battle.Core.Player.Cell, Is.EqualTo(row.GetProperty("playerCell").GetInt32()), "cell");
                Assert.That(battle.Core.Player.Guard, Is.EqualTo(row.GetProperty("playerGuard").GetInt32()), "Guard");
                Assert.That(battle.Focus, Is.EqualTo(row.GetProperty("focus").GetInt32()), "集中");
                Assert.That(foes.Select(f => f.Cracks), Is.EqualTo(Ints(row, "cracks")), "ひび");
                Assert.That(foes.Select(f => f.Drops), Is.EqualTo(Ints(row, "drops")), "しずく");
                Assert.That(foes.Select(f => f.ReachCut > 0), Is.EqualTo(Bools(row, "sewn")), "影縫い");
                Assert.That(battle.Core.Player.Riposte, Is.EqualTo(row.GetProperty("riposte").GetInt32()), "返し");
                Assert.That(battle.Core.Player.Stamina, Is.EqualTo(row.GetProperty("stamina").GetInt32()), "stamina");
            });

            // 構え is the core's and the prototype has none, so its Guard is kept out by spending the stamina it reads.
            battle = battle with { Core = battle.Core with { Player = battle.Core.Player with { Stamina = 0 } } };
            battle = CommandLoop.EndTurn(battle, rng).State;
            foes = battle.Core.Enemies.Select(e => e.Body).ToList();
            Assert.Multiple(() =>
            {
                Assert.That(battle.Core.Player.Hp, Is.EqualTo(row.GetProperty("hpAfterTurn").GetInt32()), "HP after the enemy phase");
                Assert.That(foes.Select(f => f.Hp + wall), Is.EqualTo(Ints(row, "foeHpAfterTurn")), "enemy HP after its phase");
                Assert.That(foes.Select(f => f.Cell), Is.EqualTo(Ints(row, "foeCellAfterTurn")), "enemy cell after its phase");
                Assert.That(battle.Bank, Is.EqualTo(row.GetProperty("bank").GetInt32()), "鉄壁の構え");
                Assert.That(battle.Echo, Is.EqualTo(row.GetProperty("echo").GetInt32()), "残像");
                Assert.That(foes.Select(f => f.Blunted), Is.EqualTo(Ints(row, "blunted")), "刃こぼれ");
                Assert.That(battle.Core.Player.Cell, Is.EqualTo(row.GetProperty("playerCellAfterTurn").GetInt32()), "cell after the enemy phase");
            });

            battle = CommandLoop.BeginTurn(battle, rng).State;
            Assert.That(battle.Tide, Is.EqualTo(row.GetProperty("tide").GetInt32()), "水の構え");
            Assert.That(battle.Core.Player.Guard, Is.EqualTo(row.GetProperty("guardNextTurn").GetInt32()), "Guard of the next turn");
            battle = battle with { Core = battle.Core with { Player = battle.Core.Player with { Stamina = CommandRules.MaxStamina } } };
            for (int i = 0; i < foes.Count; i++) battle = battle with { Core = battle.Core.WithEnemy(i, battle.Core.Enemies[i].Body with { Guard = 0 }) }; // the enemy's own 構え
            foreach (var id in row.GetProperty("then").EnumerateArray().Select(e => e.GetString()!))
            {
                var step = CommandLoop.Use(battle, id, rng);
                wall += step.Events.OfType<WallHit>().Sum(w => w.Damage);
                battle = step.State;
            }
            Assert.That(battle.Core.Enemies.Select(e => e.Body.Hp + wall), Is.EqualTo(Ints(row, "foeHpAtLast")), "enemy HP after the next turn");
            Assert.That(battle.Bank, Is.EqualTo(row.GetProperty("bankAtLast").GetInt32()), "鉄壁の構え after the next turn");
        }
    }
}
