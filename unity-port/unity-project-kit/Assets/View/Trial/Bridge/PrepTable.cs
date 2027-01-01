// The command battle's preparation (command_battle_v1 §7; ui-design-base-v1 §6.8): its words and where its parts stand. Both are the
// prototype's first page (command-battle/game: game.js prep, index.html's .top, .tabs, .det and .low), at 1.5 stage px to its px.
// The whole page stands on the screen at once: nothing scrolls (command_battle_v1 §5.2.1).
// What is chosen is Depiction.Bridge's TechniquePrep; Trial.Meta's PrepScene draws it.
using System.Collections.Generic;
using Depiction;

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

        public const string Title = "コマンドで戦う", BoardHead = "持っていく技と配置", ResetWord = "はじめの配置に戻す", EmptySeat = "空き", Go = "戦いに出る", NextFoe = "次の相手向き", NewMark = "新";

        /// <summary>The buttons at the page's upper right.</summary>
        public const string HowWord = "戦い方", FindWord = "技の見つけ方", JournalWord = "手記で技を見る";

        /// <summary>Beside a kind's heading: how many of its techniques are still to be found on the road.</summary>
        public static string Unfound(int count) => "まだ見つけていない技 " + count;

        public static string Taught(IEnumerable<string> names) => string.Join("、", names) + "を基本技として覚えました。持っていくには、アタックの枠を1つ使います。";

        /// <summary>The header's tag.</summary>
        public const string Tag = "戦いの支度";

        public static string GoalName(PrepGoal goal) => goal == PrepGoal.Serpent ? "第3層のボス 大黒蛇" : "第1層を探索する";

        /// <summary>The 流派 the next fight suits; "" when what is met is not settled.</summary>
        public static string SuitedTo(PrepGoal goal) => goal == PrepGoal.Serpent ? "iron" : "";

        /// <summary>What the chosen 流派 is good at, in the first line of its details.</summary>
        public static string Suits(string suitedTo) => suitedTo + "。";

        public static string Counts(int techniques, int allTechniques, int found, int chains) => "流派の技 " + techniques + "/" + allTechniques + "　派生技 " + found + "/" + chains;

        /// <summary>How a fight goes. The second one follows the setting 「技の出し方」.</summary>
        public static IReadOnlyList<string> Rules(bool traceWaits) => new[]
        {
            "技はどれもスタミナ1です。1ターンの中では、同じ技を続けて出すことと、同じ派生技を2回出すことはできません。",
            (traceWaits ? "技のボタンを押したままなぞり、「発動」を押すとまとめて出ます。" : "技のボタンを押したままなぞり、離すとまとめて出ます。") + "選んだ技に戻って少し止まると取り消せます。1つだけ押しても出せます。",
            "決まった順に技を出すと、派生技がひとりでに出ます。派生技にさらにつなぐと「奥義」、奥義につなぐと「秘技」、その先は「神技」になります。どの順かは、戦いながら見つけてください。",
            "技は使うほど育ち、ボタンの飾りが増えます。",
        };

        /// <summary>How techniques are found. <paramref name="feats"/> are the conditions left; which technique each gives is not said.</summary>
        public static IReadOnlyList<string> Finding(int common, int allCommon, IReadOnlyList<string> feats)
        {
            var lines = new List<string>
            {
                "はじめに持っている技は、流派の専用の技7つです。探索の宝箱や祭壇で、新しい技が1つずつ見つかります。見つけた技は倒れても残ります。",
                "どの流派でも使える技は、いま " + common + "/" + allCommon + " です。" + (feats.Count == 0 ? "" : "探索のほか、戦いの中で次のことをしても見つかります。"),
            };
            foreach (string feat in feats) lines.Add("・" + feat);
            return lines;
        }

        public const string BoardHint = "技をつかんで動かすと、場所が入れ替わります。下の技をつかんで、ここに置くこともできます。";

        public static string HeldHint(string name) => "「" + name + "」を置く場所か、入れ替える技を押してください。";

        public static string LitWords(string lit) => lit.Length == 0 ? "" : "　光る条件: " + lit;
        public static string GrowWords(int uses) => uses == 0 ? "" : "　つぎの段まで " + uses + "回";

        public static string RoleWord(CommandRole role) => role == CommandRole.Attack ? "アタック" : role == CommandRole.Guard ? "ガード" : "スキル";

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
        public const float ResetW = 284f;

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

        /// <summary>The button that moves on, in the same place on every screen that has one (px of the whole stage).</summary>
        public static readonly TableBox Next = new TableBox(1672f, 980f, 232f, 82f);

        /// <summary>Where the page's words say why <see cref="Next"/> is shut: right-aligned, ending before it.</summary>
        public const float NextNoteRight = 1648f;

        /// <summary>The mark of a 流派 in Resources/Trial/Command.</summary>
        public static string MarkOf(string lineage) => lineage == "shadow" ? "mark-moon" : lineage == "moon" ? "mark-fire" : "mark-" + lineage;
    }
}
