// Trial extension of ExplorationText (port of the browser trial's src/bridge/explorationScript/ExplorationText.js:92
// and :106-312; docs/EXTENSIONS.md 「探索の持ち物とイベント」 and 「探索の結果と再開」). Same style as the C# half: the
// numbers are passed in. Sources: encounters_and_rewards_v4.md §4〜§5, tools_and_consumables_v4.md §2〜§3,
// dungeon_exploration_v4.md §6. Every string is byte-identical to the JS.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DungeonContent;
using DungeonCore;

namespace Exploration
{
    public static partial class ExplorationText
    {
        /// <summary>A fall leads back to 灰の夢 (Koudai-san's words, 2027-01-02).</summary>
        public const string BackToDream = "再び夢の中へ";

        // A sentence carrying a design-status remark (「。防御は Guard だけ（アーマーは凍結）」).
        private static readonly Regex DesignStatus = new Regex(@"。?[^。（）]*（[^（）]*凍結[^（）]*）");

        /// <summary>
        /// The note a player reads (the slots, the tool chips, the swap card) — ItemNote without the design-status
        /// remarks it carries for the team too (「防御は Guard だけ（アーマーは凍結）」: what the design has frozen),
        /// the same cut 出立 makes: the sentence goes with its remark.
        /// </summary>
        // js: bridge/explorationScript/ExplorationText.js:97
        public static string PlayerNote(string id) => DesignStatus.Replace(ItemNote(id), "").Trim();

        /// <summary>encounters_and_rewards_v4.md §5: the three events by name.</summary>
        // js: bridge/explorationScript/ExplorationText.js:111
        public static string EventName(EventKind kind) => kind switch
        {
            EventKind.Spring => "泉",
            EventKind.HeavyChest => "重い宝箱",
            EventKind.StrangeMeal => "特殊な食事",
            EventKind.Shrine => "石の祭壇",
            EventKind.WolfStatue => "狼の石像",
            EventKind.CarvedStone => "渦の彫られた立石",
            EventKind.StuckSword => "突き立った剣",
            EventKind.LeftTent => "誰かの天幕",
            EventKind.OwlStatue => "梟の石像",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        /// <summary>
        /// 「泉: HP +10（最大の 20%）」. <paramref name="room"/> (the HP the maximum still lets in, or null): a heal the
        /// maximum would stop prints what it gives, marked 「上限まで」 — the rest's and the interlude's reading.
        /// </summary>
        // js: bridge/explorationScript/ExplorationText.js:124
        public static string SpringLine(int heal, int percent, int? room = null, int stamina = 0)
        {
            int gain = room == null ? heal : Math.Min(heal, room.Value);
            return $"泉: HP +{gain}（最大の {percent}%{(gain < heal ? CappedMark : "")}）{(stamina > 0 ? $"・スタミナ +{stamina}" : "")}";
        }

        /// <summary>A share of the HP maximum that the maximum stopped short: 「（最大の 30%・上限まで）」.</summary>
        public const string CappedMark = "・上限まで";

        /// <summary>§5 重い宝箱: the cost line.</summary>
        // js: bridge/explorationScript/ExplorationText.js:133
        public static string ChestLine(int cost) => $"重い宝箱: 最大スタミナ −{cost}（一時的な変化）";

        /// <summary>§5 重い宝箱's contents in the table's order: 「カード 1 枚 + 頁 1 枚 + 消耗品 1 個」.</summary>
        // js: bridge/explorationScript/ExplorationText.js:138
        public static string ChestContents(ChestContents contents, bool techniques = false, bool scroll = false)
        {
            var parts = new List<string>();
            if (contents.Cards > 0) parts.Add(techniques ? $"新しい技 {contents.Cards} つ" : $"カード {contents.Cards} 枚");
            if (scroll) parts.Add("伝書 1 つ");
            if (contents.Pages > 0) parts.Add($"頁 {contents.Pages} 枚");
            if (contents.Consumables > 0) parts.Add($"消耗品 {contents.Consumables} 個");
            return $"中身: {string.Join(" + ", parts)}";
        }

        /// <summary>§5 特殊な食事: the gain and the cost.</summary>
        // js: bridge/explorationScript/ExplorationText.js:147
        public static string MealLine(int gain, int cost, int percent, int stamina = 0) =>
            $"特殊な食事: {(gain > 0 ? $"最大スタミナ +{gain}（一時的な変化）" : $"スタミナ +{stamina}")}・HP −{cost}（最大の {percent}%）";

        /// <summary>What shows of an event's other form (EventForm) before its numbers.</summary>
        public static string FormLine(EventKind kind, int turn) => (kind, turn) switch
        {
            (EventKind.Spring, 1) => "前より水かさが増えている",
            (EventKind.Spring, 2) => "前より冷たい水が、細く湧いている",
            (EventKind.HeavyChest, 1) => "前より小さな箱が置かれている",
            (EventKind.HeavyChest, 2) => "前より大きな箱が置かれている",
            (EventKind.StrangeMeal, 1) => "前より少ない量が残っている",
            (EventKind.StrangeMeal, 2) => "前より多い量が並んでいる",
            (EventKind.Shrine, 1) => "前とは違う品を求めている",
            (EventKind.Shrine, 2) => "祭壇に、誰かの品が積まれている",
            _ => throw new ArgumentOutOfRangeException(nameof(turn), turn, null),
        };

        /// <summary>§5: either answer, the node has taken its day.</summary>
        public const string EventChoiceNote = "受ける / 受けない を選べる。どちらでも暦は 1 日進む";

        /// <summary>miasma_and_battle_v4.md §2: the temporary changes share −4..+10 (the JS still says ±4, #901).</summary>
        public const string TempClampNote = "一時的な変化は、休息の +2 と合わせて −4〜+10 まで";

        /// <summary>§5: 「中身は隣接したときに見えます」 — a far event node keeps its kind only.</summary>
        public const string EventHidden = "隣に来ると、何が起きるかが分かる";

        public const string AcceptLabel = "受ける";

        public const string DeclineLabel = "受けない";

        /// <summary>The event card's lead, after the step paid its day.</summary>
        // js: bridge/explorationScript/ExplorationText.js:165
        public static string EventLead(string name) => $"{name}がある。受けるか、受けずに通り過ぎるかを選ぶ。";

        // The events of a life that fights with techniques (encounters_and_rewards_v4.md §5): what is there, then what one can do.

        /// <summary>What lies at the place, under the name of the landmark it lies by.</summary>
        public static string EventScene(EventKind kind, string place, int layer) => (kind, layer) switch
        {
            // ■■の秘跡 (world-v1.md §5.2.1): a sanctuary the miasma has ruined. 龍神 is not named here.
            (EventKind.Spring, 2) => $"{place}に、水がたまっている。縁は瘴気で紫に濁っているが、中央の水はまだ澄んでいる。",
            (EventKind.HeavyChest, 2) => $"{place}のそばに、供え物の箱がある。瘴気で黒く変色していて、封の紐に小さな鈴がいくつも結ばれている。",
            (EventKind.StrangeMeal, 2) => $"{place}のそばに、祭りの料理が並んでいる。どの皿からも、紫の湯気が立っている。",
            (EventKind.Shrine, 2) => $"{place}に、祈りの文が彫られている。石は瘴気で黒く変色しているが、文字はまだ読める。",
            _ => EventScene(kind, place),
        };

        private static string EventScene(EventKind kind, string place) => kind switch
        {
            EventKind.Spring => $"{place}に、澄んだ水がある。のぞき込むと、水面に大きな獣の影が映った。",
            EventKind.HeavyChest => $"{place}のそばに、鉄の箱が半分埋まっている。ふたは重く、力まかせに開ければ、あたりに音が響きそうだ。",
            EventKind.StrangeMeal => $"{place}のそばに、湯気の立つ椀が置かれている。あたりには誰もいない。",
            EventKind.Shrine => $"{place}に、空の椀がのっている。灯を近づけると、椀の底が薄く光った。",
            EventKind.WolfStatue => "狼の石像が、森の一方をにらんでいる。",
            EventKind.CarvedStone => "立石に、剣を使う人の足の運び方が彫られている。",
            EventKind.StuckSword => "長く使われた剣が、岩に刺さったまま残っている。",
            EventKind.LeftTent => "誰もいない天幕がある。中に、旅人の荷物と書き置きが残っている。",
            EventKind.OwlStatue => "梟の石像の目が光っている。灯を近づけると、光が強くなった。",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        public static string Deed(EventKind kind) => kind switch
        {
            EventKind.Spring => "水を飲む",
            EventKind.HeavyChest => "力ずくで開ける",
            EventKind.StrangeMeal => "食べる",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        public static string DeedWith(EventKind kind, string item) => kind switch
        {
            EventKind.HeavyChest => $"{item}を使って、静かに開ける",
            EventKind.StrangeMeal => $"食べて、椀に{item}を返す",
            EventKind.Shrine => $"{item}を供える",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        public const string LookLabel = "水面をのぞく", LookNote = "この層の主の動きを 1 つ、手記に書く",
            LeaveEvent = "立ち去る", NothingChanges = "何も変わらない",
            ChestLoud = "音を聞いて、手ごわい敵が寄ってくる", ChestQuiet = "手ごわい敵は寄ってこない";

        public const string NothingToDo = "いまの灯とスタミナでは、できることがない";
        public const string PrayerLabel = "祈りを最後まで唱える", PrayerNote = "階層ボスの HP が減る", PrayerSaid = "祈りを最後まで唱えた。まわりの瘴気が薄くなり、階層ボスの HP が減った";

        public static string LightLabel(int light) => $"灯を {light} つ供える";

        public static string LightOffered(int light) => $"灯を {light} つ供えた";

        public static string Glimpsed(string enemy, string move) => $"手記に、{enemy}の「{move}」を書いた";

        /// <summary>One carried consumable handed over in place of the event's cost (tools_and_consumables_v4.md §3.2).</summary>
        public static string OfferLabel(EventKind kind, string name) => name + (kind == EventKind.Shrine ? "を供える" : "を差し出す");

        /// <summary>What an offer leaves out, under its button.</summary>
        public static string OfferNote(EventKind kind) =>
            kind == EventKind.HeavyChest ? "最大スタミナは減らない" : "HP は減らない";

        public static string Offered(EventKind kind, string name) => name + (kind == EventKind.Shrine ? "を供えた" : "を差し出した");

        public const string ShrineLead = "石の祭壇がある。消耗品を 1 つ供えるか、何もせずに通り過ぎるかを選ぶ。";

        public static IReadOnlyList<string> ShrineLines(ShrineTaste taste, bool techniques = false) => taste switch
        {
            ShrineTaste.Turned => new[] { "戦闘で使える品を供えると、希少な頁を 1 枚もらえる", "それ以外の品を供えると、" + ShrineGift(techniques) },
            ShrineTaste.Trades => new[] { "どの品を供えても、別の消耗品を 2 個もらえる" },
            _ => new[] { "戦闘で使える品を供えると、" + ShrineGift(techniques), "それ以外の品を供えると、希少な頁を 1 枚もらえる" },
        };

        private static string ShrineGift(bool techniques) => techniques ? "新しい技を 1 つ見つける" : "カードを 1 枚選べる";

        public const string ShrineNothing = "供える消耗品を持っていない";

        /// <summary>What a 石の祭壇 gives for one offer, under its button.</summary>
        public static string ShrineNote(ChestContents gift, bool techniques = false) => gift.Cards > 0 ? ShrineGift(techniques) : gift.Consumables > 0 ? $"別の消耗品 {gift.Consumables} 個" : FoundPages(gift.Pages);

        /// <summary>竜脂 beside a path a 倒木 shut. An item slot on the map holds 11 characters a line.</summary>
        public const string LogBurns = "倒木を燃やして通る";

        /// <summary>On a 休息 node while a 薬草 is carried.</summary>
        public static string RestHerbLine(string name, int percent) => $"{name}をここで使うと、HP が最大の {percent}% 戻る";

        /// <summary>The result line of a declined event.</summary>
        public const string EventDeclined = "受けずに通り過ぎた";

        /// <summary>Under the 受けない button: the day was paid on the way in.</summary>
        public const string DeclineNote = "何も変わらない（1 日はもう払った）";

        /// <summary>A chest's card on the journal's dungeon page.</summary>
        // js: bridge/explorationScript/ExplorationText.js:176
        public static string RecordCards(int n) => $"カード {n} 枚";

        /// <summary>「HP 30 → 40」 and the like, for an event's result and a consumable's forecast.</summary>
        // js: bridge/explorationScript/ExplorationText.js:179
        public static string HpChange(int before, int after) => $"HP {before} → {after}";

        // js: bridge/explorationScript/ExplorationText.js:181
        public static string MaxStaminaChange(int before, int after) => $"最大スタミナ {before} → {after}";

        // js: bridge/explorationScript/ExplorationText.js:183
        public static string StaminaChange(int before, int after) => $"スタミナ {before} → {after}";

        /// <summary>A chest's finds on the result card.</summary>
        // js: bridge/explorationScript/ExplorationText.js:188
        public static string FoundCards(int n) => $"カード {n} 枚から 1 枚を選べる";

        /// <summary>A technique found, on the result card and on the journal's page.</summary>
        public static string FoundLight(int light) => $"ランタンに灯が {light} つともった";

        public static string FoundTechnique(string name) => $"新しい技「{name}」";

        /// <param name="words">「影踏み ＋ 袈裟斬り → 影斬り」; the missing step is 「○○」.</param>
        public static string FoundScroll(string words, bool whole) => (whole ? "伝書" : "未完成の伝書") + $"「{words}」";

        // js: bridge/explorationScript/ExplorationText.js:190
        public static string FoundPages(int n) => $"希少な頁 {n} 枚";

        // js: bridge/explorationScript/ExplorationText.js:192
        public static string FoundConsumable(string name) => $"消耗品: {name}";

        /// <summary>The catalogue id a <see cref="FoundConsumable"/> line names, or null for any other line: its row draws that item's picture.</summary>
        public static string FoundConsumableId(string line) =>
            ItemCatalogue.Consumables.FirstOrDefault(d => FoundConsumable(d.Name) == line)?.Id;

        /// <summary>
        /// The two rows of a slot's forecast too long for the slot, split before its first number, so a number keeps its
        /// unit and a change its arrow (「最大スタミナ」/「10 → 11」, 「次の新しいノード」/「1 つで日が進まない」). A line with no
        /// number stays one row.
        /// </summary>
        public static IReadOnlyList<string> SplitForecast(string line)
        {
            for (int i = 1; i < line.Length - 1; i++)
                if (line[i] == ' ' && line[i + 1] >= '0' && line[i + 1] <= '9')
                    return new[] { line.Substring(0, i), line.Substring(i + 1) };
            return new[] { line };
        }

        /// <summary>§4.3: 「すべての山が尽きたときは、札の代わりに消耗品を出します」.</summary>
        public const string PileSpent = "札の山が尽きていたので、札の代わりに消耗品が入っていた";

        /// <summary>The journal's dungeon page row of this layer's events.</summary>
        public const string EventsRow = "出来事";

        /// <summary>One event on the journal's dungeon page.</summary>
        // js: bridge/explorationScript/ExplorationText.js:201
        public static string EventRecord(string name, bool accepted, string summary) =>
            accepted ? $"{name}: {summary}" : $"{name}: 受けなかった";

        /// <summary>What an event did, on its node once walked.</summary>
        // js: bridge/explorationScript/ExplorationText.js:206
        public static string EventDone(bool accepted, string summary) =>
            accepted ? $"結果: {summary}" : "結果: 受けなかった";

        public const string NoEvents = "まだ何も起きていない";

        // ---- the slots (tools_and_consumables_v4.md §3, encounters_and_rewards_v4.md §4.3)

        /// <summary>A slot whose item would change nothing now.</summary>
        public const string InBattleOnly = "戦闘中に使う品";

        public const string NoEffectNow = "いま使っても何も変わらない";

        /// <summary>標の石 with nowhere to land.</summary>
        public const string NoJumpNow = "跳べるのは、まだ行っていない場所が残る探索中だけ";

        /// <summary>The hint while a 標の石 is aimed.</summary>
        public const string AimHint = "標の石: 跳ぶ先の、まだ行っていない場所を選ぶ（暦が 1 日進む。Esc でやめる）";

        /// <summary>A node 標の石 can land on.</summary>
        public const string JumpNote = "標の石で跳べる。入ると暦が 1 日進む";

        public const string JumpLabel = "跳ぶ";

        public const string JumpRestLabel = "跳んで休む";

        /// <summary>A rest of a life that fights with techniques (command_battle_v1.md §6).</summary>
        public const string LearnLabel = "派生技を覚える", JumpLearnLabel = "跳んで派生技を覚える", LearnLine = "派生技を覚える: よく出した派生技を 1 つ、基本技にする";
        public const string LearnLater = "派生技を 3 回出すと、休憩で基本技として覚えられる";

        public const string JumpTrainLabel = "跳んで訓練する";

        public const string SwapTitle = "消耗品の枠が埋まっている";

        /// <summary>The swap card's lead.</summary>
        // js: bridge/explorationScript/ExplorationText.js:235
        public static string SwapLead(string name) =>
            $"{name}を拾った。入れ替える枠を選ぶか、諦める。消耗品は拠点へ持ち帰らない。";

        // js: bridge/explorationScript/ExplorationText.js:239
        public static string SwapButton(string name) => $"{name}と入れ替える";

        public const string LeaveFoundLabel = "諦める";

        // ---- the tools (tools_and_consumables_v4.md §2)

        public const string SideExploration = "探索";

        public const string SideBattle = "戦闘";

        // The three items that act on the collapse calendar (tools_and_consumables_v4.md §2.4), each in one line.

        /// <summary>日読みの砂 (tool): a layer's entry node takes no day.</summary>
        public const string EntryDayEffect = "層の入口で日が進まない";

        /// <summary>帰り道の糸 (tool): surviving hands over to the next life in 1 day instead of 3.</summary>
        public const string ReturnEffect = "生還後、次の代の出立まで 1 日";

        /// <summary>早駆けの丸薬 (consumable): the next new node takes no day.</summary>
        /// <summary>目印の紐, used.</summary>
        public static string MarkerEffect(int steps) => $"次の {steps} 回、道をそれない";

        public const string MarkerElsewhere = "この層では道をそれない";

        public const string HasteEffect = "次の新しい場所 1 つで日が進まない";

        /// <summary>
        /// The journal's page of the layer-two carving (seven_layers_v4.md §5 「拾うと起きる … 手記に頁が 1 つ増える」;
        /// what it shows: world-v1.md §5, the pillars of layer two carved in the shape of 龍神; no battle effect, §5.2;
        /// the name reads 龍神, not 竜神: seven_layers_v4.md §8).
        /// </summary>
        public const string CarvingPageTitle = "秘跡の彫り";

        /// <summary>
        /// The carving page's rows, label and text (js: ExplorationText.js:270). Read-only like the JS's frozen table:
        /// the array cannot be cast back and written, which would outlive the play session with domain reload off.
        /// </summary>
        public static readonly IReadOnlyList<(string Label, string Text)> CarvingPageRows = Array.AsReadOnly(new[]
        {
            ("", "第 2 層の柱に、龍神の形をした彫りがあった。"),
            ("層の名", "■■の秘跡 は、龍神の秘跡 と読めた"),
            ("戦闘", "効かない"),
        });

        /// <summary>A 死亡地点の痕跡 node once this life collected it (docs/INHERITANCE.md R-09 / R-10).</summary>
        public const string TraceCollected = "この痕跡は回収した";

        /// <summary>灯芯の欠片 on the interlude line: 「（最大の 45%・灯芯の欠片 +15%）」.</summary>
        // js: bridge/explorationScript/ExplorationText.js:280
        public static string InterludeShare(int percent, string name, int bonus, bool capped = false)
        {
            string mark = capped ? CappedMark : "";
            return bonus > 0 ? $"（最大の {percent}%・{name} +{bonus}%{mark}）" : $"（最大の {percent}%{mark}）";
        }

        /// <summary>
        /// A tool's effect in numbers on the inventory (js: ExplorationText.js:286, a table keyed by the kind):
        /// "" for a kind the table does not hold (the battle tools).
        /// </summary>
        public static string ToolEffect(ReliefKind kind, int amount, bool timed = false) => kind switch
        {
            ReliefKind.EntryDay when timed => ClockText.EntryDayEffect,
            ReliefKind.Return when timed => ClockText.ReturnEffect,
            ReliefKind.EntryDay => EntryDayEffect,
            ReliefKind.Return => ReturnEffect,
            ReliefKind.Survey => "相手を選ぶ",
            ReliefKind.Interlude => $"休憩 +{amount}%",
            ReliefKind.Compass => "森で道をそれにくい",
            _ => "",
        };

        // ---- 写しの帳 (tools_and_consumables_v4.md §2.2)

        /// <summary>On a 情報収集 node when 写しの帳 is carried.</summary>
        public const string SurveyChooseLine = "写しの帳: 開示度を上げる相手を自分で選べる";

        public const string SurveyTitle = "情報収集の相手を選ぶ";

        public const string SurveyLead = "写しの帳: この層の敵から 1 種を選び、手記の開示度を 2 段目へ上げる。";

        /// <summary>One enemy on the survey card.</summary>
        // js: bridge/explorationScript/ExplorationText.js:303
        public static string SurveyButton(string name, int disclosure) => $"{name}（開示度 {disclosure} → 2）";

        /// <summary>The journal's survey row once the player chose.</summary>
        // js: bridge/explorationScript/ExplorationText.js:306
        public static string SurveyChosen(string name) => $"済ませた。{name}が開示度 2 になった（写しの帳）";

        /// <summary>The journal's survey row once the layer chose.</summary>
        // js: bridge/explorationScript/ExplorationText.js:309
        public static string SurveyDone(string name) => $"済ませた。{name}が開示度 2 になった";

        /// <summary>The survey found every enemy behind this map at 開示度 2 already (the intel's SurveyTarget gave none).</summary>
        public const string SurveyNothing = "済ませた。この層の敵は、みな開示度 2 だった";
    }
}
