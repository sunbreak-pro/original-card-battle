// The words a command battle puts beside the statuses: what the turn of techniques holds (CommandBattle) and what it put on an
// enemy. The core keeps them outside its own status table, so their chips are written here.
using System.Collections.Generic;
using BattleCore;
using CommandCore;

namespace Depiction.Bridge
{
    public static class CommandChips
    {
        public const string Focus = "集中";
        public const string Riposte = "見切り";
        public const string Dulled = "威圧";
        public const string Stalled = "崩し";
        public const string Rest = "息継ぎ";

        public static List<StatusChip> OfPlayer(CommandBattle battle)
        {
            var chips = new List<StatusChip>();
            if (battle.Stance != CommandStance.None)
            {
                string name = CommandText.StanceName(battle.Stance);
                int held = battle.Stance == CommandStance.Shifting ? battle.Flow : battle.Stance == CommandStance.IronWall ? battle.Bank
                    : battle.Stance == CommandStance.Water ? battle.Tide : 0;
                chips.Add(Chip(name, held, ChipKind.Lasting, CommandText.StanceText(battle.Stance), "戦闘が終わるまで続く"));
            }
            if (battle.Focus > 0) chips.Add(Chip(Focus, battle.Focus, ChipKind.OnSelf, "次の攻撃 +" + battle.Focus, "攻撃すると消える"));
            if (battle.Core.Player.Riposte > 0)
                chips.Add(Chip(Riposte, battle.Core.Player.Riposte, ChipKind.OnSelf, "攻撃されたら " + battle.Core.Player.Riposte + " ダメージを返す", "1 回返すと消える"));
            if (battle.Core.Player.NextTurnRecoveryBonus > 0)
                chips.Add(Chip(Rest, battle.Core.Player.NextTurnRecoveryBonus, ChipKind.OnSelf, "次のターンのスタミナ回復 +" + battle.Core.Player.NextTurnRecoveryBonus, "次のターンの始めに消える"));
            return chips;
        }

        public static List<StatusChip> OfEnemy(CombatantState body)
        {
            var chips = new List<StatusChip>();
            if (body.Dulled > 0) chips.Add(Chip(Dulled, body.Dulled, ChipKind.OnFoe, "次の攻撃 −" + body.Dulled, "攻撃すると消える"));
            if (body.Stalled) chips.Add(Chip(Stalled, 0, ChipKind.OnFoe, "次の行動を 1 つ、できない", "止まると消える"));
            return chips;
        }

        private static StatusChip Chip(string word, int held, ChipKind kind, string effect, string decay) => new StatusChip
        {
            Label = word, Stacks = held, Kind = kind, Title = held > 0 ? word + " " + held : word, Group = StatusChipText.GroupWord(kind), Effect = effect, Decay = decay,
        };
    }
}
