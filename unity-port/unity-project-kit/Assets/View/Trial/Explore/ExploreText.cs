// Scene text (port of src/scenes/explore/text.js): the few Japanese lines the exploration screen prints that the ported
// bridge does not write (ExplorationText / ExplorationScreenBuilder / Expedition / Inheritance cover everything else).
// Fixed labels stay within 10 characters. Numbers are passed in, never worked out here. Owned by EX-LEAF.
// Every string is byte-identical to text.js (checked by evaluating both on the same arguments). A JS argument that is
// falsy (`was`, `need`, `extra`) is null / "" / 0 here.
using System.Collections.Generic;
using System.Globalization;
using Exploration;

namespace Trial.Explore
{
    // js: scenes/explore/text.js:5
    public static class ExploreText
    {
        /// <summary>dungeon_exploration_v4 §6.3: the five standings by the names the spec gives them.</summary>
        // js: scenes/explore/text.js:7
        public static readonly IReadOnlyDictionary<NodeStanding, string> Standing = new Dictionary<NodeStanding, string>
        {
            [NodeStanding.Current] = "今いる",
            [NodeStanding.Reachable] = "進める",
            [NodeStanding.Revisit] = "戻れる",
            [NodeStanding.Resolved] = "踏んだ",
            [NodeStanding.Far] = "遠い",
        };

        // after a battle (Expedition.Return)
        public const string BattleWon = "戦いに勝った";
        public const string BattleLost = "戦いに敗れた";
        public const string Learned = "覚えた札";
        public const string RankUps = "習熟が上がった札";

        /// <summary>A 段 gained; a card the 段 renamed names both (「突き → 鋭い突き（0 → 1 段目）」, X-15).</summary>
        // js: scenes/explore/text.js:15
        public static string RankUp(string name, int from, int to, string was = null) =>
            !string.IsNullOrEmpty(was) && was != name ? RankUpNames(name, was) + "（" + RankUpSteps(from, to) + "）" : name + "　" + RankUpSteps(from, to);

        /// <summary>The rank-up line's two parts, for a narrow column that breaks between them (the result card).</summary>
        // js: scenes/explore/text.js:17
        public static string RankUpNames(string name, string was = null) => !string.IsNullOrEmpty(was) && was != name ? was + " → " + name : name;

        // js: scenes/explore/text.js:18
        public static string RankUpSteps(int from, int to) => N(from) + " → " + N(to) + " 段目";

        public const string Journal = "手記に書き足した敵";

        // js: scenes/explore/text.js:20
        public static string JournalLine(string name, int level, int max) => name + "　開示度 " + N(level) + " / " + N(max);

        /// <summary>The actions a battle wrote into the journal for the first time.</summary>
        public static string JournalMoves(string name, string moves) => name + "の技　" + moves;

        public const string Found = "拾った物";

        /// <summary>The section of a boss's 証 on the result card, and its line.</summary>
        public const string Proof = "証", Ember = "火種";

        public static string EmberWon(string name) => name + "を手に入れた。灰の夢で石板に納めるか、旅の拠点でアイテムと交換できる";
        public const string Lantern = "ランタンの灯";
        public static string LightWon(int won, int held) => "灯が " + won + " つたまった（いま " + held + " つ）";
        public static string LightFull(int held) => "ランタンがいっぱいで、灯はたまらなかった（いま " + held + " つ）";
        public static string LightButton(int held) => "灯をともす（残り " + held + "）";
        public static string LightBurns(int moves) => moves > 1 ? "灯は、あと " + moves + " 回もつ" : "灯がともっている";
        public static string LightHeld(int held) => Lantern + " " + held;
        public static string ProofWon(string name) => name + "を手に入れた。このあとの休憩で、最大HPか最大スタミナと替えられる";

        // js: scenes/explore/text.js:22
        public static string Pages(int n) => "希少な頁 " + N(n) + " 枚";

        /// <summary>Under a reward's or an event's 希少な頁 and on the map's page chips: the pages have no content yet (#107).</summary>
        public const string PagesNote = "頁の中身はまだ書かれていない。手記に数が残るだけ";

        /// <summary>The pages handed down (a survivor's journal, a trace): the life's, but not found here (INHERITANCE.md R-27).</summary>
        public const string Inherited = "受け継いだ物";
        public const string InheritedNote = "前の生から受け継いだ頁。手記に入っている";
        public const string PickOne = "1 枚を選んで覚える";
        public const string LearnButton = "この札を覚える", LearnTechnique = "この技を覚える";

        // the pick after a won fight (battle_core_v4 §3.2 「勝ったあとの二択」)
        public const string PickRaise = "使った札を 1 段上げる";
        public const string PickNew = "新しい札をもらう";
        public const string PickNewAtNight = "新しい札をもらう（夜: 1 段上）";
        public const string PickEither = "どちらか 1 枚だけを選ぶ";
        public const string RaiseButton = "この札を上げる";
        public const string SkipButton = "受け取らない";
        public const string BackToMap = "地図へ戻る";
        public const string NothingFound = "拾った物はない";

        /// <summary>encounters_and_rewards_v4 §4.3: a card the reward wanted came as a consumable.</summary>
        public const string PileSpentBattle = "札の山が尽きていたので、札の代わりに消耗品を拾った";

        /// <summary>§4.3 「デッキの上限の中で」: a learned card that did not fit the deck is owned only.</summary>
        // js: scenes/explore/text.js:36
        public static string Benched(string names, int max) => "デッキが上限（" + N(max) + " 枚）のため、" + names + " はデッキに入らず所持カードに入った";

        // js: scenes/explore/text.js:37
        public static string OfferBenched(int max) => "デッキが上限（" + N(max) + " 枚）なので、覚えた札は所持カードにだけ入る";

        // the trace (Inheritance through ctx.inheritance)
        public const string TraceLeaveTitle = "何も受け取らずに去りますか";

        // js: scenes/explore/text.js:41
        public static string TraceLeaveBody(int picked) =>
            "この痕跡は回収され、ここに残った遺産は失われます。" + (picked > 0 ? "選んだ " + N(picked) + " 件も受け取りません。" : "");

        public const string TraceLeaveCancel = "選び直す";
        public const string TakenTitle = "受け取った遺産";

        // js: scenes/explore/text.js:44
        public static string TraceLost(int n) => "選ばなかった " + N(n) + " 件は失われた";

        // the interlude's look ahead
        public const string NextLayer = "次の層";

        // the encounter banner before a fight
        // js: scenes/explore/text.js:50
        public static string FightCount(int n) => N(n) + " 連戦";

        // 習熟訓練 (Expedition.Train)
        public const string TrainTitle = "訓練する札を選ぶ";
        public const string TrainLead = "選んだ札の習熟が 1 段上がる。「あとで」にした訓練は、この層を出るまで使える。";
        public const string TrainButton = "訓練する";
        public const string TrainLater = "あとで";

        /// <summary>次の層へ降りる with marks left: the marks are this layer's (the next layer starts with none).</summary>
        public const string TrainBeforeDescend = "降りる前に訓練する";
        public const string TrainLeadDescend = "残した訓練は、次の層へ降りると失われる。降りる前に、段を上げる札を選べる。";
        public const string TrainAndDescend = "訓練して降りる";
        public const string TrainDiscard = "訓練せずに降りる";
        public const string TrainStay = "やめる";

        // js: scenes/explore/text.js:63
        public static string Rank(int n) => N(n) + " 段目";

        /// <summary>The training card's rows and preview (X-15): a training gives a whole 段 (battle_core_v4 §3.2), where the JS gave a 刻み.</summary>
        public static string TrainSteps(int rank) => RankUpSteps(rank, rank + 1);

        public const string TrainTicksTop = "最上の段";
        public const string TrainTicksCapped = "2 段で止まる";
        public const string TrainTicksFlat = "段は上がらない";

        // js: scenes/explore/text.js:69
        public static string TrainBaseName(string name) => "元の名：" + name;

        public static string TrainNext(int rank) => "訓練すると " + N(rank) + " 段目へ";

        // js: scenes/explore/text.js:71
        public static string TrainNextName(string name) => "次の名：" + name;

        // js: scenes/explore/text.js:72
        public static string TrainCappedNote(string holder) => "3 段目は「" + holder + "」が持っているので、この札は 2 段で止まる";

        // what the training did, said on the map once the card closes (X-15)
        public const string TrainedKicker = "訓練した";

        // what a fight with techniques gives, and what a rest teaches (command_battle_v1 §6, §6.1)
        public const string TechPickOne = "もらうものを1つ選ぶ", TechTakeBoth = "手ごわい敵の報酬（全部もらえる）", TakeButton = "もらう", ItemSwaps = "（枠がいっぱいなので、持っている品と入れ替え）";
        public static string KeepsakeName(string name) => "強敵の戦利品「" + name + "」";
        public const string KeepsakeNote = "この探索の間、持っているだけで効きます。";
        public static string Shards(int count) => "石板のかけら ×" + N(count);
        public static string ShardsNote(int held) => "灰の夢にある石板を育てる素材です。倒れても残ります。いま " + N(held) + " 個";
        public const string LearnTitle = "派生技を覚える", LearnLead = "覚えると、スタミナ1で最後の一撃だけを出せる技になります。アタックの枠を1つ使います。";
        public const string LearnDiscard = "覚えずに降りる", LearntKicker = "覚えた";
        public static string Learnt(string name) => "「" + name + "」を基本技にした";

        // the inventory
        public const string Use = "使う";
        public const string FoundNote = "拾った消耗品は、まだ枠に入れられない";
        public const string FoundNoteTrial = "拾った頁は手記に入る";

        // fallback overlay pages (only when the app mounts none)
        public const string Close = "閉じる";
        public const string SaveQuit = "保存して閉じる";

        // trial mode (docs/EXTENSIONS.md 「探索の持ち物とイベント」): presentation labels only; the rules' words are ExplorationText's
        public const string StopAim = "やめる";
        public const string Swap = "入れ替える";
        public const string FoundItem = "拾った物";
        public const string Carried = "持っている物";
        public const string EventKicker = "イベント";
        public const string SurveyKicker = "情報収集";

        public const string StrayKicker = "道をそれた";

        // js: scenes/explore/text.js:94
        public static string ToolNote(string name, string side, string note) => name + "（" + side + "）: " + note;

        /// <summary>extra "" (JS falsy) gives the note alone.</summary>
        // js: scenes/explore/text.js:95
        public static string SlotHint(string note, string extra) => !string.IsNullOrEmpty(extra) ? note + "　→ " + extra : note;

        // the key legend
        public const string KeyEnter = "Enter";
        public const string KeyShift = "Shift";
        public const string KeySelect = "選ぶ";
        public const string KeyTake = "決める";
        public const string KeyToggle = "付ける・外す";
        public const string KeyScroll = "一覧を見る";
        public const string KeyItems = "消耗品";
        public const string KeyBack = "戻る";

        // the map read during a battle
        public const string BackToBattle = "戦闘に戻る";
        public const string ReadingHint = "戦闘の途中です。地図は見るだけで、進めません。";

        private static string N(int n) => n.ToString(CultureInfo.InvariantCulture);
    }
}
