// The words of 設定 that the JS panel did not have (MetaText keeps the JS's). The key list is the command battle's
// (command_battle_v1 §5.2, ui-design-base-v1 §6.7).
using System.Collections.Generic;

namespace Trial.Script
{
    public static class SettingsText
    {
        public const string Title = "設定";
        public const string Play = "操作";
        public const string Battle = "戦闘";
        public const string Sound = "音";
        public const string Music = "曲";

        public const string LineWaitsNote = "「発動」で出す形では、離しても線が残ります。つないだ技を押し直すと続きから、別の技を押すと最初から選び直せます。";
        public const string SpeedNote = "技と敵の動きの速さです。";
        public const string MasterNote = "すべての音に効きます。";
        public const string MusicNote = "探索の曲と戦闘の曲、どちらにも効きます。";
        public const string EffectsNote = "技の音、敵の音、ボタンの音です。";
        public const string AmbienceNote = "風や水など、その場所の音です。";
        public const string MuteNote = "大きさを変えずに、すべての音を止めます。";
        public const string KeptNote = "変えた設定はすぐに効き、次に開いたときも残ります。";

        public static string ResetOf(string kind) => $"「{kind}」をはじめの設定に戻す";

        public const string Keys = "操作の一覧";

        /// <summary>The width of the list's first column, in stage px.</summary>
        public const float KeyW = 560f;

        public static readonly IReadOnlyList<(string Press, string Does)> KeyList = new[]
        {
            ("押したままなぞり、技の上で少し止まるか曲がる", "技をつなぐ"),
            ("つないだ技で少し止まる", "その技から後ろを取り消す"),
            ("右クリック / Esc", "選んだ技をすべて取り消す"),
            ("Enter", "発動する（「発動」で出す形のとき）"),
            ("Space / X", "ターンを終える"),
            ("Tab", "狙う敵を替える"),
            ("1〜8", "見つけた派生技を出す"),
            ("J", "手記を開く、閉じる"),
            ("T", "技一覧を開く、閉じる（戦闘のほか）"),
            ("I", "リュックを開く、閉じる"),
        };
    }
}
