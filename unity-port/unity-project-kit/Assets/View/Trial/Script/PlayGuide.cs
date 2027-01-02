// The journal's 遊び方 tab (#1105, Koudai-san 2026-11-29): three pages on how to fight, what changes from one fight to the
// next, and how a card grows. A Unity addition with no JS counterpart, so the words live here and not in MetaText (whose
// strings must all be text.js's, MetaTextTests). The text is written out rather than built from the rule constants so that
// it reads as one piece; Trial.Script.Tests/PlayGuideTests checks every number in it against the cores (BattleCore,
// DungeonCore, DungeonContent, Depiction.OmenDisclosure), so a rule that changes fails there until the text follows.
// The pages carry no trait words (#1022 / #1039 take them off the screens) and no word for a life or a generation.
using System.Collections.Generic;
using System.Linq;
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
                "1 つの層には、3 日目の昼までいられる。昼は 4 回、夜は 3 回動くと終わり、通った場所へ戻る移動も 1 回と数える。残りは画面の上に出る。\n"
                + "3 日目の夜になると、休めずに、強くなった階層ボスとの戦闘になる。先に階層ボスを倒して次の層へ降りると、また 1 日目から始まる。\n"
                + "深い層には、昼が短い層、昼が来ない層、昼も夜も無い層がある。昼も夜も無い層では、時間はたたないが、休める場所も無い。\n"
                + "地図で 1 回移動するたびに、スタミナが 1 減る。通った場所へ戻るときも減る。0 になっても移動はできる。\n"
                + "消耗品は、使うとなくなる。"),
            new JournalRow("昼と夜、過ごした時間",
                "夜は敵に出会いやすい。夜と 3 日目の昼には、昼より強い敵が出る。そのかわり、夜に勝って選んだ新しい札は、1 段上がった状態で手に入る。\n"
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

        public const string CommandGrowthTitle = "技の成長";

        /// <summary>「戦い方」 of the command battle (command_battle_v1 §3-§5).</summary>
        public static readonly IReadOnlyList<JournalRow> CommandBattleRows = new[]
        {
            new JournalRow("1 ターンの流れ",
                "1. 自分の Guard が 0 に戻る。\n"
                + "2. スタミナが 3 戻る。最大は 6 で、戦いは 4 から始まる（地図のスタミナで変わる）。\n"
                + "3. スタミナが足りるだけ、技を出す。技はどれもスタミナを 1 使う。\n"
                + "4. 「ターン終了」を押す（X キーでもよい）。スタミナが 3 以上残っていれば、Guard が 3 増える。\n"
                + "5. 敵が、予兆に出していたとおりに動く。スタミナが足りなくなった敵は休む。精鋭とボスは、続けて 2 回動くことがある。2 回目の予兆は、1 回目が終わってから出る。"),
            new JournalRow("技の出し方",
                "技のボタンを押したまま、ほかのボタンまでなぞると、続けて出せる。1 つだけ押しても出せる。なぞったあとに「発動」を押す形と、離すとすぐに出る形を、設定の「技の出し方」で選べる。"
                + "同じ技は続けて出せない。間に別の技をはさめば、また出せる。"),
            new JournalRow("光るボタン",
                "技には、光る条件がある。条件を満たしている間はボタンの縁が光り、ふだんより強く出せる。条件は、ボタンにカーソルを置くと出る。"),
            new JournalRow("派生技",
                "決まった順に技を出すと、派生技がひとりでに出る。その先につながる技もある。出るのは、伝書がそろっているか、最後の 1 手だけが欠けている派生技。欠けた 1 手は、戦いながら見つける。同じ派生技が出るのは、1 ターンに 1 回だけ。"),
            BattleRows[2],
            BattleRows[3],
            new JournalRow("予兆がどこまで見えるか",
                "初めて戦う敵は、予兆の種類しか見えない。1 度戦うと、床の赤いマスも見えるようになる。"
                + "敵が 1 度見せた技は手記に書き残され、次に同じ技の予兆が出たときから、威力や効果まで見える。"
                + "すべての技を書き残すと、手記の敵の頁に弱点も出る。どこまで読めたか（開示度 0〜2）は、同じ頁に出る。"),
            new JournalRow("間合い",
                "自分と敵のあいだの空きマスの数が間合い。攻撃の技にはそれぞれ届く間合いがあり、届かない敵には当たらない。"
                + "前へ動く技で詰め、後ろへ動く技で離れる。"),
            BattleRows[6],
        };

        public static readonly IReadOnlyList<JournalRow> CommandCarryRows = new[]
        {
            new JournalRow("持ち越すもの",
                "HP は、戦闘が終わったときの値のまま次へ持ち越す。技の育ち具合と、手記（敵の開示度とメモ）も残る。"),
            new JournalRow("戦闘の初めに戻るもの",
                "Guard は 0、状態はなしで始まる。戦闘のスタミナはふだん 4 から始まる。地図のスタミナが 8 以上なら 5、3 以下なら 3 から始まる。地図の最大スタミナが増減すると、戦闘の最大も変わる。その探索だけの増減は 2 まで、次の探索にも残る分はそのまま足され、いちばん多くて 10。戦闘で使っても、地図のスタミナは減らない。"),
            CarryRows[2],
            new JournalRow("昼と夜、過ごした時間",
                "夜は敵に出会いやすい。夜と 3 日目の昼には、昼より強い敵が出る。\n"
                + "時間がたつほど、敵の HP と攻撃が少しずつ上がり、良い出来事に出会いやすくなる。層の入口の敵だけは、いつもより弱い。"),
            new JournalRow("回復する手段",
                "・戦闘に勝つたびに、スタミナが 5 戻る。\n"
                + "・休める場所では、昼に休むとスタミナが最大まで戻り、最大スタミナも 2 増える。夜は灰の夢へ行き、火で休むと、HP が最大の 30% とスタミナの全部が戻って朝になる。光る剣を抜くと、戻らずに夜のまま目を覚ます。\n"
                + "・階層ボスを倒したあとも、灰の夢で休める。\n"
                + string.Join("\n", CarryRows[4].Text.Split('\n').Skip(3))),
        };

        public static readonly IReadOnlyList<JournalRow> CommandGrowthRows = new[]
        {
            new JournalRow("使うほど育つ",
                "技は、合わせて 10 回・30 回・70 回使うと 1 段ずつ育ち、ボタンの縁が銅・銀・金に替わる。負けた戦いで使った分も数える。"),
            new JournalRow("新しい技を見つける",
                "はじめは、流派の専用の技と、どの流派でも使える技を 4 つ持っている。探索の宝箱や祭壇で、新しい技が 1 つずつ見つかる。"
                + "どの流派でも使える技は、戦いの中で条件を満たしても見つかる。条件は「技一覧」で読める。"),
            new JournalRow("派生技を覚える",
                "派生技を 3 回出すと、覚えられるようになる。覚えるのは、休める場所か拠点。覚えた派生技は、スタミナ 1 で最後の一撃だけを出す技になり、アタックの枠を 1 つ使う。"),
            new JournalRow("勝ったあと",
                "戦闘に勝つたびに、石板のかけらか、アイテム 1 つのどちらかを選ぶ。石板のかけらは、灰の夢にある石板を育てる素材で、倒れても残る。"),
            new JournalRow("倒れたとき",
                "見つけた技は使えなくなり、はじめの 7 つと、覚えた派生技だけが残る。技の育ち具合も残る。"
                + "使えなくなった技は、「技一覧」に出る条件を戦いの中で満たすと、次の戦いからまた使える。探索で見つけ直してもよい。"),
        };

        /// <summary>The three pages, in the order the tab's row lists them.</summary>
        public static IReadOnlyList<JournalPage> Pages(bool commands = false) => commands ? new[]
        {
            new JournalPage(BattlePageId, JournalTab.Guide, BattleTitle, CommandBattleRows),
            new JournalPage(CarryPageId, JournalTab.Guide, CarryTitle, CommandCarryRows),
            new JournalPage(GrowthPageId, JournalTab.Guide, CommandGrowthTitle, CommandGrowthRows),
        } : new[]
        {
            new JournalPage(BattlePageId, JournalTab.Guide, BattleTitle, BattleRows),
            new JournalPage(CarryPageId, JournalTab.Guide, CarryTitle, CarryRows),
            new JournalPage(GrowthPageId, JournalTab.Guide, GrowthTitle, GrowthRows),
        };
    }
}
