// The words a command battle puts beside the statuses: what the turn of techniques holds (CommandBattle) and what it put on an
// enemy. The core keeps them outside its own status table, so their chips are written here.
using System.Collections.Generic;
using BattleCore;
using CommandCore;

namespace Depiction.Bridge
{
    public static class CommandChips
    {
        public const string Focus = "剣気";
        public const string Riposte = "見切り";
        public const string Dulled = "威圧";
        public const string Stalled = "崩し";
        public const string Rest = "息継ぎ";
        public const string Cracks = "ひび";
        public const string Drops = "しずく";
        public const string Blunted = "刃こぼれ";
        public const string Sewn = "影縫い";

        public static List<StatusChip> OfPlayer(CommandBattle battle)
        {
            var chips = new List<StatusChip>();
            if (battle.Stance != CommandStance.None)
            {
                string name = CommandText.StanceName(battle.Stance);
                int held = battle.Stance == CommandStance.Shifting ? battle.Echo : battle.Stance == CommandStance.IronWall ? battle.Bank
                    : battle.Stance == CommandStance.Water ? battle.Tide : 0;
                chips.Add(Chip(name, held, ChipKind.Lasting, CommandText.StanceText(battle.Stance), "戦闘が終わるまで続く"));
            }
            if (battle.Focus > 0) chips.Add(Chip(Focus, battle.Focus, ChipKind.OnSelf, "攻撃のダメージが、1 撃ごとに " + battle.Focus + " 増える", "攻撃すると消える"));
            if (battle.Core.Player.Riposte > 0)
                chips.Add(Chip(Riposte, battle.Core.Player.Riposte, ChipKind.OnSelf, "攻撃されたら " + battle.Core.Player.Riposte + " ダメージを返す", "1 回返すと消える"));
            if (battle.Core.Player.NextTurnRecoveryBonus > 0)
                chips.Add(Chip(Rest, battle.Core.Player.NextTurnRecoveryBonus, ChipKind.OnSelf, "次のターンのスタミナ回復が " + battle.Core.Player.NextTurnRecoveryBonus + " 増える", "次のターンの始めに消える"));
            return chips;
        }

        public static List<StatusChip> OfEnemy(CombatantState body)
        {
            var chips = new List<StatusChip>();
            if (body.Dulled > 0) chips.Add(Chip(Dulled, body.Dulled, ChipKind.OnFoe, "攻撃のダメージが " + body.Dulled + " 減る", "攻撃すると消える"));
            if (body.Cracks > 0) chips.Add(Chip(Cracks, body.Cracks, ChipKind.OnFoe, "受ける攻撃が、1 撃ごとに " + (body.Cracks * CommandRules.CrackPower) + " 増える", "戦闘が終わるまで続く"));
            if (body.Drops > 0) chips.Add(Chip(Drops, body.Drops, ChipKind.OnFoe, CommandRules.BurstAt + " 個で弾けて " + CommandRules.BurstPower + " ダメージ", "戦闘が終わるまで続く"));
            if (body.Blunted > 0) chips.Add(Chip(Blunted, body.Blunted, ChipKind.OnFoe, "攻撃のダメージが " + body.Blunted + " 減る", "戦闘が終わるまで続く"));
            if (body.ReachCut > 0) chips.Add(Chip(Sewn, 0, ChipKind.OnFoe, "攻撃の届く間合いが " + body.ReachCut + " 短い", "相手の番が終わると消える"));
            if (body.Stalled) chips.Add(Chip(Stalled, 0, ChipKind.OnFoe, "次の行動を 1 つ、できない", "止まると消える"));
            return chips;
        }

        private static StatusChip Chip(string word, int held, ChipKind kind, string effect, string decay) => new StatusChip
        {
            Label = word, Stacks = held, Kind = kind, Title = held > 0 ? word + " " + held : word, Group = StatusChipText.GroupWord(kind), Effect = effect, Decay = decay,
        };
    }
}
