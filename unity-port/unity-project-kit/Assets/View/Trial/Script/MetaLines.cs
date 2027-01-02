// The meta screens' own trace lines over Inheritance's views: the two small rules the hall and the ending
// card add in the JS (scenes/meta/hall.js pastTraceLine, scenes/meta/ending.js withWaitingTrace). Pure: they
// read the lineage and a view and return a line or a view; nothing is written (R-12).
using System.Collections.Generic;
using System.Linq;
using DungeonCore;
using InheritanceCore;

namespace Trial.Script
{
    public static class MetaLines
    {
        // the ダンジョン tab's events met, kept by themselves (2026-12-29 Koudai-san)
        public const string EventsTitle = "出会った出来事";
        public const string LettersTitle = "旅人の書き置き";
        public const string LettersMore = "続きは、次の探索で天幕を見つけると読める";
        public const string EventDeclined = "見送ったこともある";
        public static string EventLabel(int layer, string name) => "第 " + layer + " 層　" + name;
        public static string EventTimes(int n) => n + " 回出会った";
        public static string EventTaken(string text) => "前に受けたとき　" + text;

        /// <summary>An event in a past life's row.</summary>
        public static string EventMet(InheritanceCore.EventNote e) =>
            EventLabel(e.Layer, e.Name) + "　" + (e.Accepted ? e.Text : "見送った");

        /// <summary>
        /// A past life's trace line on its card. HallView says 「痕跡：第 n 代 …が受け取った」 once a trace is
        /// collected, but visiting collects a trace even with 「何も受け取らない」 (INHERITANCE.md R-10, 試作で決めたこと
        /// 5) and the lineage keeps who collected it, not what was picked: the hall says 「…が回収した」. Any other
        /// line (untaken, none, or one the inheritance module words differently) stands as HallView gives it.
        /// </summary>
        // js: scenes/meta/hall.js:62
        public static string PastTraceLine(Lineage lineage, PastLifeView life)
        {
            LifeRecord rec = lineage.Lives.FirstOrDefault(l => l.Generation == life.Generation);
            int? gen = rec != null ? rec.CollectedBy : null;
            if (gen == null) return life.TraceLine;
            LifeRecord by = lineage.Lives.FirstOrDefault(l => l.Generation == gen.Value) ?? lineage.Current;
            string name = by != null ? by.Name : "";
            return life.TraceLine == InheritanceText.TraceStatus.Taken(gen.Value, name)
                ? MetaText.TraceCollected(gen.Value, name)
                : life.TraceLine;
        }

        public static string TechFound(string name) => "戦いの中で、新しい技「" + name + "」を見つけた";

        public static EndingView WithTaught(EndingView view, IReadOnlyList<string> techniques) => techniques.Count == 0 ? view
            : new EndingView(view.Ending, view.Title, view.Sentence, view.HeirLine, view.Lines.Concat(techniques.Select(TechFound)), view.NextLine, view.Button);

        /// <summary>
        /// A layer shows one trace, the oldest untaken one (INHERITANCE.md 試作で決めたこと 4, NodeKind.Trace),
        /// so a life that ends on a layer where an older trace still lies leaves a trace that waits: the next
        /// heir to visit gets the older one. EndingView says 「次の踏破者が第 n 層を訪れると…受け取れる」 for every
        /// death; here that line becomes the wait, as the hall says it (TraceView: Visible / Waits), naming the
        /// trace that stands first (Inheritance.TraceForLayer). A cleared life's card trace gets the same line.
        /// Nothing changes when the trace is the one that shows, or once EndingView prints the wait itself:
        /// then the very view handed in comes back (the JS returns the same object).
        /// </summary>
        // js: scenes/meta/ending.js:23
        public static EndingView WithWaitingTrace(EndingView view, Lineage lineage)
        {
            LifeRecord life = lineage != null && lineage.Lives.Count > 0 ? lineage.Lives[lineage.Lives.Count - 1] : null;
            if (life == null || string.IsNullOrEmpty(life.TraceId) || lineage.Current != null
                || !lineage.Traces.Any(t => t.Id == life.TraceId)) return view;
            int layer = life.Layer.GetValueOrDefault();
            Trace first = Inheritance.TraceForLayer(lineage, layer);
            if (first == null || first.Id == life.TraceId) return view;
            List<Trace> ahead = lineage.Traces.Where(t => t.Layer == layer && t.Id != life.TraceId).ToList();
            string wait = ahead.Count > 1
                ? MetaText.TraceWaitsMany(layer, ahead.Count)
                : MetaText.TraceWaits(layer, first.Generation, first.Name);
            string visit = InheritanceText.TraceVisit(layer, InheritanceRules.LegacyPicks);
            List<string> lines;
            if (view.Lines.Contains(visit))
            {
                lines = view.Lines.Select(l => l == visit ? wait : l).ToList();
            }
            else if (view.Ending == LifeEnding.Completed)
            {
                // The line that says the cleared life's trace was left on this layer, whatever name the inheritance
                // module gives the layer (a deep layer's region is not in the record, #888): 「第 n 層　…に札の痕跡が残った…」.
                int at = IndexOfLeft(view.Lines, layer);
                if (at < 0) return view;
                lines = view.Lines.Take(at + 1).Concat(new[] { wait }).Concat(view.Lines.Skip(at + 1)).ToList();
            }
            else
            {
                return view;
            }
            return new EndingView(view.Ending, view.Title, view.Sentence, view.HeirLine, lines, view.NextLine, view.Button);
        }

        /// <summary>
        /// Where a life ended, as the meta screens title it: a shared layer with its name (「第 2 層　■■の秘跡」); a deeper
        /// one by its depth alone (「第 4 層」), since a life's record keeps no region (Lair.LayerLabel).
        /// </summary>
        public static string PlaceTitle(int layer, bool carvingTaken)
        {
            string label = Lair.LayerLabel(layer, carvingTaken);
            return layer <= Lair.SacramentLayer ? InheritanceText.LayerTitle(layer, label) : label;
        }

        /// <summary>The first of the lines that is InheritanceText.ClearedTraceLeft of a title of <paramref name="layer"/>, or −1.</summary>
        private static int IndexOfLeft(IReadOnlyList<string> lines, int layer)
        {
            string head = InheritanceText.LayerTitle(layer, "");
            string tail = InheritanceText.ClearedTraceLeft("");
            for (int i = 0; i < lines.Count; i++)
            {
                string l = lines[i] ?? "";
                if (l.Length >= head.Length + tail.Length && l.StartsWith(head, System.StringComparison.Ordinal) &&
                    l.EndsWith(tail, System.StringComparison.Ordinal)) return i;
            }
            return -1;
        }
    }
}
