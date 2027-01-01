// Every word the exploration says about the time spent on a layer (dungeon_exploration_v4.md §3.5). The numbers are the
// core's (DungeonCore.LayerClock); nothing here counts a move.
using System.Collections.Generic;
using DungeonCore;

namespace Exploration
{
    public static class ClockText
    {
        /// <summary>「2 日目の夜」, as the band splits it: the number, and the words after it.</summary>
        public static string Tail(LayerClock clock) => clock.IsNight ? "日目の夜" : "日目の昼";

        public static string Label(LayerClock clock) => $"{clock.Day} {Tail(clock)}";

        /// <summary>What the time left runs to: the night, the morning, or the boss.</summary>
        private static string Until(LayerClock clock) => clock.IsLastNight ? "ボスが来る" : clock.IsNight ? "朝" : "夜";

        /// <summary>「夜まであと 2 回」. A move is one 回.</summary>
        public static string Left(LayerClock clock) => clock.IsOver ? Over : $"{Until(clock)}まであと {clock.Left} 回";

        /// <summary>The same where the band has less room.</summary>
        public static string ShortLeft(LayerClock clock) => clock.IsOver ? "時間切れ" : $"あと {clock.Left} 回";

        public const string Over = "次に動くと、ボスが来る";

        /// <summary>A step's line: how far it takes the time.</summary>
        public static string ForecastLine(LayerClock before, LayerClock after)
        {
            if (after.Moves == before.Moves) return "時間は進まない";
            if (after.IsOver) return "時間 3 日目が終わる";
            if (Label(after) != Label(before)) return $"時間 {Label(before)} → {Label(after)}";
            return $"時間 {Until(before)}まで {before.Left} → {after.Left} 回";
        }

        public const string BossWarning = "3 日目が終わります。どこへ進んでも、強くなった階層ボスとの戦闘になります";

        public const string LastSleepWarning = "眠ると 3 日目が終わります。次に動くと、強くなった階層ボスとの戦闘になります";

        public const string BossKicker = "時間切れ";

        public const string BossLine = "3 日目が終わり、強くなった階層ボスが現れた";

        public const string ReachNote = "進むと時間がたつ";

        public const string RevisitNote = "踏んだノード。戻る移動でも時間がたつ";

        public const string RevisitFreeNote = "踏んだノード。帰り道の糸で、時間がたたずに戻れる";

        public const string Hint = "矢印の方角か、印の付いた場所へ進めます。通った所へ戻る移動でも、時間がたちます。";

        public const string GeneratedHint = "明るい枠のノードへ進めます。踏んだノードへ戻る移動でも、時間がたちます。";

        public const string DoorHint = "休める場所が見つかりました。どうするかを選んでください。";

        public const string EventChoiceNote = "受ける / 受けない を選べる";

        public const string DeclineNote = "何も変わらない";

        public const string AimHint = "標の石: 跳ぶ先の、まだ踏んでいないノードを選ぶ（1 回動いたことになる。Esc でやめる）";

        public const string JumpNote = "標の石で跳べる。1 回動いたことになる";

        public const string EntryDayEffect = "各層の 1 日目の昼が 2 回分長い";

        public const string ReturnEffect = "踏んだ場所へ戻っても時間がたたない";

        public const string HasteEffect = "次の新しい場所 1 つで時間がたたない";

        public const string DayRestLabel = "体を休める", SleepLabel = "眠る";

        public const string DayTrainLine = "訓練する: 選んだ 1 枚の習熟が 1 段上がる";

        public static string SleepLine(int gain, int percent, string mark, int maxStamina) =>
            $"眠る: HP +{gain}（最大の {percent}%{mark}）・スタミナ全回復・最大スタミナ +{maxStamina}。朝になる";

        public static string DayRestLine(int maxStamina) => $"体を休める: スタミナ全回復・最大スタミナ +{maxStamina}";

        public const string DayRestNote = "夜に来ると、眠って HP を戻せる";

        public static readonly IReadOnlyList<string> DreamLines = new[] { "眠ると、灰の夢へ行く", "火のそばで休むか、光る剣を抜いて技を覚えるかを選べる" };

        public const string DayDreamNote = "夜に来ると、眠って灰の夢へ行ける";

        public const string LastDreamWarning = "灰の夢の火で休むと、3 日目が終わります。次に動くと、強くなった階層ボスとの戦闘になります";

        /// <summary>A new layer starts its time over.</summary>
        public const string DescendNote = "次の層は、1 日目の昼から始まる";

        /// <summary>What the time spent has done to the layer; empty on the first day.</summary>
        public static IReadOnlyList<SignRow> Signs(LayerClock clock, string land, bool commands = false, bool dreams = false, bool unlit = false)
        {
            var rows = new List<SignRow>();
            if (clock.IsOver || clock.IsLastNight)
                rows.Add(new SignRow("階層ボスが、こちらへ近づいている", "3 日目が終わると、強くなって襲ってくる"));
            if (unlit) rows.Add(new SignRow($"夜の{land}は暗くて、先の様子が見えない", "灯をともすと、しばらく見えるようになる"));
            else if (clock.IsNight) rows.Add(new SignRow($"夜の{land}は、敵に出会いやすい", dreams ? "休める場所で眠ると、灰の夢へ行く" : commands ? "休める場所で眠ると、HP が戻る" : "勝って選んだ新しい札は、1 段上がっている"));
            if (clock.Day > 1) rows.Add(new SignRow("敵が強くなり、良い出来事も増えた", $"この層で {clock.Day - 1} 日を過ごした"));
            return rows;
        }
    }
}
