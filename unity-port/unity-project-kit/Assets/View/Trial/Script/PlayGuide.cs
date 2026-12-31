// The journal's 遊び方 tab (#1105, Koudai-san 2026-11-29): three pages on how to fight, what changes from one fight to the
// next, and how a card grows. A Unity addition with no JS counterpart, so the words live here and not in MetaText (whose
// strings must all be text.js's, MetaTextTests). The text is written out rather than built from the rule constants so that
// it reads as one piece; Trial.Script.Tests/PlayGuideTests checks every number in it against the cores (BattleCore,
// DungeonCore, DungeonContent, Depiction.OmenDisclosure), so a rule that changes fails there until the text follows.
// The pages carry no trait words (#1022 / #1039 take them off the screens) and no word for a life or a generation.
using System.Collections.Generic;
using Journal;

namespace Trial.Script
{
    public static class PlayGuide
    {
        /// <summary>「戦い方」: the page the first fight opens on (PlayGuideGate).</summary>
        public const string BattlePageId = "guide-battle";

        public const string CarryPageId = "guide-carry";

        public const string GrowthPageId = "guide-growth";

        public const string BattleTitle = "戦い方";

        public const string CarryTitle = "戦闘をまたいで変わるもの";

        public const string GrowthTitle = "札の成長";

        /// <summary>The rows of 「戦い方」, label over text.</summary>
        public static readonly IReadOnlyList<JournalRow> BattleRows = new[]
        {
            new JournalRow("1 ターンの流れ",
                "1. 自分の Guard が 0 に戻る。\n"
                + "2. スタミナが 3 戻る。最大の値は超えない。\n"
                + "3. 山札から 6 枚引く。\n"
                + "4. スタミナが足りるだけ、札を何枚でも出す。札を出すと、そのコストの数だけスタミナが減る。\n"
                + "5. 「ターン終了」を押す（X キーでもよい）。スタミナが 3 以上残っていれば、Guard が 3 増える。残った手札は、すべて捨て札になる。\n"
                + "6. 敵が、予兆に出していたとおりに動く。スタミナが足りなくなった敵は休む。精鋭とボスは、続けて 2 回動くことがある。2 回目の予兆は、1 回目が終わってから出る。"),
            new JournalRow("札の出し方",
                "敵に向ける札は、つかんで敵に重ねて離す。自分に使う札は、つかんで手札より上で離す。"
                + "札をクリックしてから、敵か手札より上をクリックしても出せる。数字キーの 1〜8 で札を選び、Enter で出すこともできる。"),
            new JournalRow("Guard",
                "敵から受けるダメージは、先に Guard から引かれ、足りない分だけ HP が減る。"
                + "Guard は自分のターンの初めに 0 に戻るので、そのターンのうちに積んで、敵の番に備える。"),
            new JournalRow("予兆と床の赤いマス",
                "敵の頭の上に出る絵が予兆で、その敵が次にすること（攻撃・防御・移動など）を先に見せる。敵は予兆のとおりに動く。"
                + "床の赤いマスは、その行動が届くマス。敵が 2 体以上のときは、その敵の顔のアイコンが、届くマスに付く。アイコンにカーソルを置くと名前が出る。同じ名前の敵が並ぶときは、名前のあとに A・B が付く。当たるかどうかは敵が動くときの位置で決まるので、赤いマスの外へ出ておくと、攻撃は空振りになる。ただし、動く前に 1 マス歩く敵もいて、そのときは届くことがある。"),
            new JournalRow("予兆がどこまで見えるか",
                "初めて戦う敵は、予兆の種類しか見えない。1 度戦うと、床の赤いマスも見えるようになる。"
                + "敵が 1 度見せた技は手記に書き残され、次に同じ技の予兆が出たときから、威力や効果まで見える。観察の札を出すと、いま出ている予兆の技をその場で書き残せる。"
                + "すべての技を書き残すと、手記の敵の頁に弱点も出る。どこまで読めたか（開示度 0〜2）は、同じ頁に出る。"),
            new JournalRow("間合い",
                "自分と敵のあいだの空きマスの数が間合い。札にはそれぞれ届く間合いがあり、届かない敵には出せない。"
                + "敵に向ける札にカーソルを乗せると、届くマスが光る。前へ動く札で詰め、後ろへ動く札で離れる。"),
            new JournalRow("勝ちと負け",
                "敵をすべて倒すと勝ち。自分の HP が 0 になると負けで、その探索はそこで終わる。"),
        };

        /// <summary>The rows of 「戦闘をまたいで変わるもの」.</summary>
        public static readonly IReadOnlyList<JournalRow> CarryRows = new[]
        {
            new JournalRow("持ち越すもの",
                "HP とスタミナは、戦闘が終わったときの値のまま次へ持ち越す。スタミナの最大は、ふだん 10。"
                + "札の段（「札の成長」の頁）と、手記（敵の開示度とメモ）も残る。"),
            new JournalRow("戦闘の初めに戻るもの",
                "Guard は 0、状態とスタンスはなしで始まる。山札は、デッキの札をすべて混ぜ直して作る。"),
            new JournalRow("探索で減るもの",
                "1 つの層には、3 日目の夜までいられる。昼は 4 回、夜は 3 回動くと終わり、通った場所へ戻る移動も 1 回と数える。残りは画面の上に出る。\n"
                + "3 日目が終わると、次に動いたときに、強くなった階層ボスとの戦闘になる。先に階層ボスを倒して次の層へ降りると、また 1 日目の昼から始まる。\n"
                + "地図で 1 回移動するたびに、スタミナが 1 減る。通ったノードへ戻るときも減る。0 になっても移動はできる。\n"
                + "消耗品は、使うとなくなる。"),
            new JournalRow("昼と夜、過ごした時間",
                "夜は敵に出会いやすい。そのかわり、夜に勝って選んだ新しい札は、1 段上がった状態で手に入る。\n"
                + "時間がたつほど、敵の HP と攻撃が少しずつ上がり、良い出来事に出会いやすくなる。層の入口の敵だけは、いつもより弱い。"),
            new JournalRow("回復する手段",
                "・戦闘に勝つたびに、スタミナが 5 戻る。\n"
                + "・休める場所では、昼は体を休めるか訓練するかを選び、休むとスタミナが最大まで戻る。夜は眠って、HP も最大の 30% 戻り、朝になる。休むか眠ると、最大スタミナも 2 増える。\n"
                + "・階層間の休憩で、HP が最大の 30% 戻る（灯芯の欠片を持っていれば 45%）。\n"
                + "・泉では、HP が最大の 20〜30% 戻る（第 1 層は 20%、第 3 層からは 30%）。2 日目からは、1 日ごとに 10% 多く戻る。\n"
                + "・薬草で HP が最大の 20%、忘れ水でスタミナが最大まで戻る。戦闘中にも使え、忘れ水で戻るスタミナは 3 になる。"),
        };

        /// <summary>The rows of 「札の成長」.</summary>
        public static readonly IReadOnlyList<JournalRow> GrowthRows = new[]
        {
            new JournalRow("勝ったあとの二択",
                "戦闘に勝つたびに、「使った札を 1 段上げる」か「新しい札をもらう」のどちらか 1 つだけを選ぶ。\n"
                + "上げられるのは、その戦闘で使った札のうち、うまく使えた 3 種まで。次のうち満たした数が多い札から並ぶ。\n"
                + "・敵に向ける札を、その札が届くいちばん遠い間合いで出した（間合いの条件が書かれた札は、その条件を満たした）\n"
                + "・敵の予兆に合った札で答えた（予兆が攻撃なら防御の札、防御ならスキルの札、それ以外なら攻撃の札）\n"
                + "・札に書かれた条件を満たした\n"
                + "・出したあともスタミナが 3 以上残っている（出す前が 2 以下のときも数える）"),
            new JournalRow("訓練",
                "昼の休める場所で「訓練する」を選ぶと、休まずに、選んだ 1 枚を 1 段上げられる。"),
            new JournalRow("段が上がると",
                "段ごとに、値が伸びるか、コストが 1 下がるか、札に書かれた条件が変わる。どれになるかは札ごとに決まっていて、多くの札は名前も変わる。段の上がらない札もある。"
                + "3 段目まで上がれるのは 1 枚だけで、ほかの札は 2 段目で止まる。"),
            new JournalRow("倒れたとき",
                "倒れても、上げた段は残る。"),
            new JournalRow("段の見方",
                "所持カードの画面で、札ごとの段と、次の段の名前が見られる。"),
        };

        /// <summary>The three pages, in the order the tab's row lists them.</summary>
        public static IReadOnlyList<JournalPage> Pages() => new[]
        {
            new JournalPage(BattlePageId, JournalTab.Guide, BattleTitle, BattleRows),
            new JournalPage(CarryPageId, JournalTab.Guide, CarryTitle, CarryRows),
            new JournalPage(GrowthPageId, JournalTab.Guide, GrowthTitle, GrowthRows),
        };
    }
}
