using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonContent
{
    /// <summary>One carried item. Name and reading are Japanese because they are UI text.</summary>
    public sealed class ItemDef
    {
        public ItemDef(string id, string name, string reading, ItemEffect effect, int amount, string note)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("an item needs an id", nameof(id));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("an item needs a name", nameof(name));

            Id = id;
            Name = name;
            Reading = reading;
            Effect = effect;
            Amount = amount;
            Note = note;
        }

        public string Id { get; }

        public string Name { get; }

        public string Reading { get; }

        public ItemEffect Effect { get; }

        /// <summary>Size of the effect. Percentage points, stamina, days — whatever the effect counts.</summary>
        public int Amount { get; }

        /// <summary>One line of why it exists, for the loadout screen's tooltip.</summary>
        public string Note { get; }

        /// <summary>The effect in a few words with its number, read from <see cref="Amount"/> (tools_and_consumables_v4.md §2, §3).</summary>
        public string EffectLine => Effect.ToLine(Amount);

        /// <summary>What it does when used inside a battle, or null for an item of the map (<see cref="ItemEffects.ToBattleLine"/>).</summary>
        public string? BattleLine => Effect.ToBattleLine(Amount);

        public EffectSide Side => Effect.Side();

        public override string ToString() => $"{Id}({Effect.ToToken()}:{Amount})";
    }

    /// <summary>
    /// The first pass at what an explorer can carry (Issue #100). Nine tools and nine
    /// consumables, chosen so that every effect is one the 80% build can already honour.
    ///
    /// The slots are shared between exploration and battle on purpose (concept-v3.md §14):
    /// with three tool slots and four tools of each kind, reaching deeper and fighting
    /// harder pull against each other.
    ///
    /// Not in here: the 秘跡の彫り clue of layer two. It is a node, not a carried item, and
    /// picking it up has no combat effect at all (world-v1.md §5.2).
    /// </summary>
    public static class ItemCatalogue
    {
        /// <summary>
        /// ツール. Kept for the whole life. Five lean on exploration, four on battle.
        /// </summary>
        public static IReadOnlyList<ItemDef> Tools { get; } = new[]
        {
            new ItemDef("kaerimichi_no_ito", "帰り道の糸", "かえりみちのいと",
                ItemEffect.ShortHandover, 1,
                "生還したとき、次の代の出立までが 3 日から 1 日になる。死亡と奥へ降りたときは効かない"),

            new ItemDef("hiyomi_no_suna", "日読みの砂", "ひよみのすな",
                ItemEffect.EntryDayFree, 1,
                "層の入口のノードで日が進まない。地上から王の前までの日数が 7 日減る"),

            new ItemDef("utsushi_no_tobari", "写しの帳", "うつしのとばり",
                ItemEffect.ChooseSurveyTarget, 1,
                "情報収集で開示度を上げる相手を自分で選べる。持たないときは層が決める"),

            new ItemDef("toshin_no_kakera", "灯芯の欠片", "とうしんのかけら",
                ItemEffect.InterludeHeal, 15,
                "階層間の休憩の HP 回復が 30% から 45% になる"),

            new ItemDef("maai_no_kutsu", "間合いの履", "まあいのくつ",
                ItemEffect.WiderStart, 1,
                "1 マス後ろから始まる。後ろへ下がる余地は無くなる"),

            new ItemDef("ikitsugi_no_fue", "息継ぎの笛", "いきつぎのふえ",
                ItemEffect.OpeningStamina, 3,
                "戦闘開始時のスタミナが 3 増える。最大を超えた分も使える"),

            new ItemDef("ryurin_no_kakera", "竜鱗の欠片", "りゅうりんのかけら",
                ItemEffect.OpeningGuard, 5,
                "1 戦につき最初の 1 回だけ Guard 5"),

            new ItemDef("ryugo_no_fu", "竜語の符", "りゅうごのふ",
                ItemEffect.BluntBossState, 1,
                "ボス専用の状態が 1 スタック低く乗る"),

            new ItemDef("ryukotsu_no_rashin", "竜骨の羅針", "りゅうこつのらしん",
                ItemEffect.SteadyPace, 50,
                "針が竜の骨の眠る方を指し続ける。手探りの森で、選んだ方角から道をそれにくくなる"),
        };

        /// <summary>
        /// 消耗品. Picked up during a run, swapped in place, never carried back to camp
        /// (concept-v3.md §14). Fewer kinds than tools because they arrive by luck.
        /// </summary>
        public static IReadOnlyList<ItemDef> Consumables { get; } = new[]
        {
            new ItemDef("hayagake_no_gan", "早駆けの丸薬", "はやがけのがん",
                ItemEffect.NextStepFree, 1,
                "次に踏む新しいノード 1 つで日が進まない。通り直しのノードは元から 0 日"),

            new ItemDef("yakuso", "薬草", "やくそう",
                ItemEffect.HealHp, 20,
                "HP が最大の 20% 戻る。戦闘中にも使える"),

            new ItemDef("koi_hoshiniku", "濃い干し肉", "こいほしにく",
                ItemEffect.MaxStamina, 1,
                "最大スタミナが 1 増える。ほかの一時的な変化と合わせて +10 まで"),

            new ItemDef("wasuremizu", "忘れ水", "わすれみず",
                ItemEffect.RefillStamina, 1,
                "いまのスタミナが全回復する。戦闘中に使うと 3 戻る"),

            new ItemDef("shirube_no_ishi", "標の石", "しるべのいし",
                ItemEffect.Teleport, 1,
                "同じ層の未踏のノードへ 1 度だけ跳ぶ。跳んだ先では普通に 1 日進む"),

            new ItemDef("ryushi", "竜脂", "りゅうし",
                ItemEffect.Empower, 2,
                "刃に塗る竜の脂。戦闘中に使うと、次の攻撃 2 回の威力が 1.5 倍になる。地図では、道をふさぐ倒木を燃やせる"),

            new ItemDef("haidama", "灰玉", "はいだま",
                ItemEffect.DauntAll, 2,
                "投げると灰が広がる。戦闘中だけ使え、敵全員の攻撃の威力を 3 下げる"),

            new ItemDef("kazakiribane", "風切り羽", "かざきりばね",
                ItemEffect.Stride, 2,
                "戦闘中だけ使え、前か後ろへ 2 マス動く。スタミナは減らない"),

            new ItemDef("mejirushi_no_himo", "目印の紐", "めじるしのひも",
                ItemEffect.MarkTrail, 3,
                "枝に結びながら進む紐。手探りの森で、次の 3 回は道をそれない"),
        };

        public static IEnumerable<ItemDef> All => Tools.Concat(Consumables);

        public static ItemDef Tool(string id) => Find(Tools, id, "tool");

        public static ItemDef Consumable(string id) => Find(Consumables, id, "consumable");

        private static ItemDef Find(IReadOnlyList<ItemDef> from, string id, string what)
        {
            var found = from.FirstOrDefault(i => i.Id == id);
            if (found == null) throw new ArgumentOutOfRangeException(nameof(id), id, $"no such {what}");
            return found;
        }
    }
}
