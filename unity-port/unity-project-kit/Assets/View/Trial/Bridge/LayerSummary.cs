// What layer 1 held, on one card in 灰の夢 after its boss (CAMP_FACILITIES_DESIGN.md §7.10): the days it took, the techniques
// found and the events met. Only layer 1 has it so far.
using System;
using System.Collections.Generic;
using System.Linq;
using CommandCore;
using DungeonCore;
using Exploration;
using Exploration.Bridge;

namespace Trial.Bridge
{
    public static class LayerSummary
    {
        private const int Layer = 1;

        /// <summary>The card, or null where the explorer did not come from layer 1's boss.</summary>
        public static DreamCard Of(Expedition run)
        {
            ExplorationState state = run.Session.State;
            if (!run.Dreams || state.Dream?.Cause != DreamCause.Boss || state.Profile.Layer != Layer) return null;
            var lines = new List<string>();
            if (state.Clock is LayerClock clock) lines.Add("かかった日数：" + clock.Day + "日（" + ClockText.Label(clock) + "にボスを倒した）");
            lines.Add(Row("見つけた技", run.FoundThisRun.Select(id => CommandCatalog.Get(id).Name).ToList(), "なし"));
            lines.Add(Row("出会った出来事", run.Events.Where(e => e.Layer == Layer).GroupBy(e => e.Name, StringComparer.Ordinal)
                .Select(g => g.Count() > 1 ? g.Key + "×" + g.Count() : g.Key).ToList(), "なし"));
            return new DreamCard
            {
                Title = Layer + "層を突破した", Lines = lines,
                Buttons = new[] { new DreamButton { Label = "閉じる", Go = DreamGo.Stay, Main = true } },
            };
        }

        private static string Row(string head, IReadOnlyList<string> names, string none) =>
            head + "：" + (names.Count == 0 ? none : names.Count + "つ（" + string.Join("、", names) + "）");
    }
}
