// The command battle's preparation (command_battle_v1 §7; ui-design-base-v1 §6.8): its words and where its parts stand. Both are the
// prototype's first page (command-battle/game: game.js prep, index.html's #modal, .sch and .ks), at 1.5 stage px to its px.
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

        public const string Title = "コマンドで戦う", SchoolsHead = "流派を選ぶ", BoardHead = "持っていく技と配置", ResetWord = "はじめの配置に戻す", EmptySeat = "空き", CommonHead = "どの流派でも使える技", Go = "戦いに出る";
        public const string LitLead = "光る条件: ", ChainsLead = "派生技 ", TechniquesLead = "流派の技 ";

        /// <summary>Under the techniques of one role: how many of the 流派's are still to be found on the road.</summary>
        public static string Unfound(int count) => "まだ見つけていない技 " + count;

        public const string FeatsHead = "共通の技が見つかる条件", FeatsNote = "探索で見つかることもあります。";

        public static string Taught(IEnumerable<string> names) => string.Join("、", names) + "を基本技として覚えました。持っていくには、アタックの枠を1つ使います。";

        /// <summary>The header's tag.</summary>
        public const string Tag = "戦いの支度";

        public static string GoalName(PrepGoal goal) => goal == PrepGoal.Serpent ? "第3層のボス 大黒蛇" : "第1層を探索する";

        public static string GoalNote(PrepGoal goal) => goal == PrepGoal.Serpent ? "大黒蛇とだけ戦います。強さは仮の値です。" : "森を進みながら戦い、大鹿を目指します。";

        /// <summary>How a fight goes. The last one follows the setting 「技の出し方」.</summary>
        public static IReadOnlyList<string> Rules(bool traceWaits) => new[]
        {
            "技はどれもスタミナ1です。1ターンの中では、同じ技を続けて出すことと、同じ派生技を2回出すことはできません。",
            "はじめに持っている技は、流派の専用の技7つです。探索の宝箱や祭壇で、新しい技が1つずつ見つかります。どの流派でも使える技は、戦いの中であることをしても見つかります。見つけた技は倒れても残ります。",
            "技は使うほど育ち、ボタンの飾りが増えます。決まった順に技を出すと、派生技がひとりでに出ます。派生技にさらにつなぐと「奥義」、奥義につなぐと「秘技」、その先は「神技」になります。どの順かは、戦いながら見つけてください。",
            (traceWaits ? "技のボタンを押したままなぞり、「発動」を押すとまとめて出ます。" : "技のボタンを押したままなぞり、離すとまとめて出ます。") + "選んだ技に戻って少し止まると取り消せます。1つだけ押しても出せます。",
        };

        public static string SchoolsNote(PrepGoal goal) => "選んだ流派の技だけを使えます。その流派のスタンスで戦い、派生技と奥義が +3 になります。\n"
            + (goal == PrepGoal.Serpent ? "次の相手は大黒蛇です。向いている流派は「鋼鉄流」です。" : "第1層では、1体の敵、2体以上の敵、ボスの大鹿と戦います。");

        public const string BoardHint = "技をつかんで動かすと、場所が入れ替わります。下の技をつかんで、ここに置くこともできます。";

        public static string HeldHint(string name) => "「" + name + "」を置く場所か、入れ替える技を押してください。";

        public static string RoleWord(CommandRole role) => role == CommandRole.Attack ? "アタック" : role == CommandRole.Guard ? "ガード" : "スキル";

        /// <summary>Why a technique pressed in the list is not taken.</summary>
        public static string FullToTake(CommandRole role) => Full(role) + "先に上の並びで外す技を押すか、この技をつかんで上に置いてください。";

        /// <summary>Why a technique is not set down on a place.</summary>
        public static string FullToStand(CommandRole role) => Full(role) + RoleWord(role) + "の技の上に置くと入れ替わります。";

        private static string Full(CommandRole role) => RoleWord(role) + "は" + CommandSeats.PerRole + "つまでです。";

        // ---- the places --------------------------------------------------------------------------------------------

        /// <summary>The page under the header, and the width its parts stand in.</summary>
        public const float Top = HeaderBand.H, Left = 75f, Width = 1770f;
        public static readonly TableBox Page = new TableBox(0f, Top, 1920f, 1080f - Top);

        public const float PadTop = 56f, PadBottom = 165f, SectionGap = 42f;

        /// <summary>The corner of a plate on this page: the prototype's 18 px.</summary>
        public const float Corner = 27f;

        public const float GoalW = 344f, GoalGap = 12f, CardPadX = 27f, CardPadY = 24f;

        /// <summary>The text lines stop here, before they grow too long to read.</summary>
        public const float TextW = 1395f;

        public const float RowGap = 18f, RowPadY = 21f, MarkX = 41f, MarkSize = 70f, NameX = 150f, NameW = 300f, TellX = 480f, TellW = 1085f, ChainsRight = 36f;

        /// <summary>The board of the twelve places reaches past the page's parts on both sides, and stays in sight at the page's top while the list scrolls.</summary>
        public const float BoardX = Left - 21f, BoardW = Width + 42f, BoardPadX = 21f, BoardHeadY = 15f, BoardHeadH = 50f, SeatsY = 78f;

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

        public const int Columns = 3;
        public const float ColumnGap = 24f, CardGap = 14f;
        public static float ColumnW => (Width - (Columns - 1) * ColumnGap) / Columns;
        public static float ColumnX(int i) => i * (ColumnW + ColumnGap);

        /// <summary>The button that moves on, in the same place on every screen that has one.</summary>
        public static readonly TableBox Next = new TableBox(1672f, 980f, 232f, 82f);

        /// <summary>Where the page's words say why <see cref="Next"/> is shut: right-aligned, ending before it.</summary>
        public const float NextNoteRight = 1648f;

        /// <summary>The mark of a 流派 in Resources/Trial/Command.</summary>
        public static string MarkOf(string lineage) => lineage == "shadow" ? "mark-moon" : lineage == "moon" ? "mark-fire" : "mark-" + lineage;
    }
}
