// The command battle's preparation (command_battle_v1 §7; ui-design-base-v1 §6.8): its words and where its parts stand. Both are the
// prototype's first page (command-battle/game: game.js prep, index.html's .top, .tabs, .det and .low), at 1.5 stage px to its px.
// The whole page stands on the screen at once: nothing scrolls (command_battle_v1 §5.2.1).
// What is chosen is Depiction.Bridge's TechniquePrep; Trial.Meta's PrepScene draws it.
using System.Collections.Generic;
using System.Linq;
using CommandCore;
using Depiction;
using Depiction.Bridge;

namespace Trial.Bridge
{
    /// <summary>What the explorer sets out to.</summary>
    public enum PrepGoal
    {
        /// <summary>The first layer, from its entrance.</summary>
        Explore,

        /// <summary>One fight with 大黒蛇, which leaves nothing behind, won or lost.</summary>
        Serpent,
    }

    public static class PrepTable
    {
        // ---- the words ---------------------------------------------------------------------------------------------

        public const string Title = "コマンドで戦う", BoardHead = "持っていく技と配置", SetsWord = "配置", ResetWord = "はじめの配置に戻す", EmptySeat = "空き", Go = "戦いに出る", ToMap = "地図へ戻る", ToDream = "夢へ戻る", ToCamp = "拠点へ戻る", NewMark = "新";

        /// <summary>The buttons at the page's upper right.</summary>
        public const string HowWord = "戦い方", FindWord = "技の見つけ方", JournalWord = "手記で技を見る";

        /// <summary>Beside a kind's heading: how many of its techniques are still to be found on the road.</summary>
        public static string Unfound(int count) => "まだ見つけていない技 " + count;

        /// <summary>The header's tag, and the page's title on the road.</summary>
        public const string Tag = HeaderBand.TechniquesWord;

        public static string GoalName(PrepGoal goal) => goal == PrepGoal.Serpent ? "第3層のボス 大黒蛇" : "第1層を探索する";

        /// <summary>How a fight goes. The second one follows the setting 「技の出し方」.</summary>
        public static IReadOnlyList<string> Rules(bool traceWaits) => new[]
        {
            "技はどれもスタミナ1です。1ターンの中では、同じ技を続けて出すことと、同じ派生技を2回出すことはできません。",
            (traceWaits ? "技のボタンを押したままなぞり、「発動」を押すとまとめて出ます。" : "技のボタンを押したままなぞり、離すとまとめて出ます。") + "選んだ技に戻って少し止まると取り消せます。1つだけ押しても出せます。",
            "決まった順に技を出すと、派生技がひとりでに出ます。派生技にさらにつなぐと「奥義」、奥義につなぐと「秘技」、その先は「神技」になります。派生技が出るのは、その伝書を持っているときだけです。最後の1手が欠けた伝書は、正しい技をつなぐか、探索で伝書を見つけると完成します。",
            "持っていく技は、つかんで動かすと場所が入れ替わります。下の技をつかんで置くこともできます。配置は流派ごとに" + TechniquePrep.Sets + "通りまで残せます。",
            "技は使うほど育ち、ボタンの飾りが増えます。",
        }.Concat(CommandText.NotesOf("剣気 威圧")).ToList();

        /// <summary>How techniques are found: the lapsed ones by name with their conditions (§7.4), and for the common ones not found yet the conditions alone.</summary>
        public static IReadOnlyList<string> Finding(int common, int allCommon, IReadOnlyList<TechniqueEntry> lapsed, IReadOnlyList<string> feats)
        {
            var lines = new List<string>
            {
                "はじめに持っている技は、流派の専用の技と、どの流派でも使える技" + LineageCatalog.Start.Count + "つです。この技は倒れても使えます。探索の宝箱や祭壇で、新しい技が1つずつ見つかります。",
                "倒れると、見つけた技は使えなくなります。名前と条件は残り、戦いの中で条件を満たすと、次の戦いからまた使えます。",
                "どの流派でも使える技は、いま " + common + "/" + allCommon + " です。",
            };
            if (lapsed.Count > 0) lines.Add("また使える条件\n" + string.Join("\n", lapsed.Select(t => "・" + t.Name + ": " + t.Condition)));
            if (feats.Count > 0) lines.Add("共通の技が見つかる条件（探索で見つかることもあります）\n" + string.Join("\n", feats.Select(f => "・" + f)));
            return lines;
        }

        /// <summary>Said of a lapsed technique before what it does.</summary>
        public static string LapsedWords(string condition) => "いまは使えない。また使える条件: " + condition + "　";

        public static string SetTaken(int set) => "配置" + (set + 1) + "にしました。";

        public static string ReachWord(string reach) => "間合い " + reach;

        public static string HeldHint(string name) => "「" + name + "」を置く場所か、入れ替える技を押してください。";

        public static string LitWords(string lit) => lit.Length == 0 ? "" : "　光る条件: " + lit;
        public static string Notes(IEnumerable<string> notes) => string.Concat(notes.Select(n => "　" + n));
        public static string GrowWords(int uses) => uses == 0 ? "" : "　つぎの段まで " + uses + "回";

        public static string RoleWord(CommandRole role) => role == CommandRole.Attack ? "アタック" : role == CommandRole.Guard ? "ガード" : "スキル";

        /// <summary>The places open out of those a fight will hold, above the board.</summary>
        public static string PlacesWord(int held, int slots) => "使える枠 " + held + "/" + slots;

        /// <summary>Of the places with a lock; "" once every one is open.</summary>
        public static string LockWord(int slots) => slots < CommandSeats.Count ? "鍵のかかった枠は、灯の石板で1つずつ開きます。" : "";

        /// <summary>Why a technique pressed in the list is not taken while every open place is.</summary>
        public static string FullPlaces(int slots) => "使える枠は" + slots + "つです。先に上の並びで外す技を押すか、この技をつかんで上に置いてください。";

        /// <summary>Why a technique pressed in the list is not taken.</summary>
        public static string FullToTake(CommandRole role) => Full(role) + "先に上の並びで外す技を押すか、この技をつかんで上に置いてください。";

        /// <summary>Why a technique is not set down on a place.</summary>
        public static string FullToStand(CommandRole role) => Full(role) + RoleWord(role) + "の技の上に置くと入れ替わります。";

        private static string Full(CommandRole role) => RoleWord(role) + "は" + CommandSeats.PerRole + "つまでです。";

        // ---- the places, from the corner of the page under the header ------------------------------------------------

        public const float Top = HeaderBand.H, Left = 75f, Width = 1770f;
        public static readonly TableBox Page = new TableBox(0f, Top, 1920f, 1080f - Top);

        public const float HeadY = 12f, HeadH = 66f, GoalX = 420f, ButtonH = 48f, ButtonPadX = 21f, ButtonGap = 12f;

        /// <summary>The four 流派 side by side.</summary>
        public const float SchoolY = HeadY + HeadH + 9f, SchoolH = 93f, SchoolGap = 12f, MarkX = 21f, MarkSize = 63f, NameX = 102f;
        public static float SchoolW => (Width - 3f * SchoolGap) / 4f;
        public static float SchoolX(int i) => Left + i * (SchoolW + SchoolGap);

        /// <summary>The chosen one's details: three lines are kept, so that the board stays where it is whichever is chosen.</summary>
        public const float DetailY = SchoolY + SchoolH + 9f, DetailLine = 31f, DetailH = 3f * DetailLine;

        /// <summary>The board of the twelve places reaches past the page's parts on both sides.</summary>
        public const float BoardX = Left - 21f, BoardY = DetailY + DetailH + 9f, BoardW = Width + 42f, BoardPadX = 21f, BoardHeadY = 15f, BoardHeadH = 50f, SeatsY = 78f;

        /// <summary>A place's px to one of CommandSeats'.</summary>
        public const float SeatScale = Width / CommandSeats.W;

        public const float HintY = SeatsY + CommandSeats.H * SeatScale + 6f, HintH = 36f, BoardH = HintY + HintH + 12f;
        public const float ResetW = 284f, SetW = 48f, SetGap = 9f;

        /// <summary>A place, from the board's corner.</summary>
        public static TableBox Seat(int seat)
        {
            (float x, float y) = CommandSeats.Center(seat);
            float w = CommandSeats.TileW * SeatScale, h = CommandSeats.TileH * SeatScale;
            return new TableBox(BoardPadX + x * SeatScale - w / 2f, SeatsY + y * SeatScale - h / 2f, w, h);
        }

        /// <summary>The pointer has to come this far before a pressed technique is pulled.</summary>
        public const float PullFrom = 9f;

        /// <summary>The list under the board: a column to a kind, in the order the ring has them.</summary>
        public static readonly IReadOnlyList<CommandRole> Columns = new[] { CommandRole.Guard, CommandRole.Skill, CommandRole.Attack };
        public const float ListY = BoardY + BoardH + 12f, ListHeadH = 33f, ChipW = 147f, ChipH = 50f, ChipGapX = 12f, ChipGapY = 9f, ColumnGap = 30f;
        public const int PerRow = 3;
        private const int Rows = 3;
        public const float ColumnW = PerRow * ChipW + (PerRow - 1) * ChipGapX;

        public static float ColumnX(int column) => Left + column * (ColumnW + ColumnGap);

        /// <summary>The place of one technique of a column. The last column has the page's edge beside it and takes a fourth one to a row once three rows are full.</summary>
        public static TableBox Chip(int column, int index, int count)
        {
            int per = column == Columns.Count - 1 && count > PerRow * Rows ? PerRow + 1 : PerRow;
            return new TableBox(ColumnX(column) + index % per * (ChipW + ChipGapX), ListY + ListHeadH + index / per * (ChipH + ChipGapY), ChipW, ChipH);
        }

        /// <summary>A panel opened by one of the upper right's buttons.</summary>
        public const float PopW = 930f, PopY = HeadY + HeadH + 3f, PopPadX = 30f, PopPadY = 24f;

        /// <summary>The gap a technique reaches: under its name on the board, beside it in the list (the prototype's .rc).</summary>
        public const float SeatReachPx = 14.5f * SeatScale, SeatReachGap = 3f * SeatScale, ChipReachPx = 17f, ChipReachGap = 6f;

        /// <summary>The button that moves on, in the same place on every screen that has one (px of the whole stage).</summary>
        public static readonly TableBox Next = new TableBox(1672f, 980f, 232f, 82f);

        /// <summary>Where the page's words say why <see cref="Next"/> is shut: right-aligned, ending before it.</summary>
        public const float NextNoteRight = 1648f;

        /// <summary>The mark of a 流派 in Resources/Trial/Command.</summary>
        public static string MarkOf(string lineage) => lineage == "shadow" ? "mark-moon" : lineage == "moon" ? "mark-fire" : "mark-" + lineage;
    }
}
