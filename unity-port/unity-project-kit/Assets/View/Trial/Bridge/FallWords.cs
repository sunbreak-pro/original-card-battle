// The words under the dark of a fall (battle-visual-v1 §5.19). They tell what struck the explorer down and, before the button
// leads on, that the light and the shards are not lost: only the run is.
using System.Collections.Generic;
using InheritanceCore;

namespace Trial.Bridge
{
    public static class FallWords
    {
        /// <summary>Koudai-san's words (2027-01-02), in place of a new life's.</summary>
        public const string ToDream = global::Exploration.ExplorationText.BackToDream;

        public const string Beaten = "敗れた", BackToDream = "夢へ戻る", ToTable = "支度へ戻る";

        public static IReadOnlyList<string> Lines(int layer, string enemy, CommandRecord record, IReadOnlyList<string> taught)
        {
            var lines = new List<string> { "第 " + layer + " 層で、" + enemy + "に倒された。" };
            int light = record.Dream.Light, shards = record.Shards;
            if (light > 0 || shards > 0)
                lines.Add((light > 0 ? "灯 " + light + "つ" : "") + (light > 0 && shards > 0 ? "と、" : "") + (shards > 0 ? "石板のかけら " + shards + "つ" : "") + "は、失われない。");
            if (taught.Count > 0) lines.Add("戦いの中で、新しい技「" + string.Join("」「", taught) + "」を見つけた。");
            return lines;
        }
    }
}
