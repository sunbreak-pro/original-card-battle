// What the explorer's pack holds (Koudai-san, 2027-01-02): the items at hand beside the header's pack button, and the page the
// button opens, which lists the tools and the things that open something later as well. Nothing here decides a rule: the
// words and the verdicts come from the map's screen, the fight's item slots and the record.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Depiction.Bridge;
using Exploration;
using InheritanceCore;

namespace Trial.Bridge
{
    /// <summary>One of the three items at hand.</summary>
    public sealed class PackSlot
    {
        public int Index;

        /// <summary>Empty: nothing is in the frame.</summary>
        public string Id = "";

        public string Name = "";

        /// <summary>What a hover says under the name.</summary>
        public IReadOnlyList<string> Lines = Array.Empty<string>();

        /// <summary>A press uses it on the map now, or takes back the aim it was used for.</summary>
        public bool Usable;

        public bool Aiming;

        public bool Same(PackSlot o) => o != null && Index == o.Index && Id == o.Id && Name == o.Name && Usable == o.Usable && Aiming == o.Aiming && Lines.SequenceEqual(o.Lines);
    }

    public sealed class PackEntry
    {
        /// <summary>The picture's id (Trial.Geometry.ItemArt); empty for a thing without one.</summary>
        public string Id = "";

        public string Name = "";

        /// <summary>「× 3」, or empty for a single thing.</summary>
        public string Count = "";

        public string Text = "";
    }

    public sealed class PackSection
    {
        public string Name = "", Hint = "", Empty = "";
        public IReadOnlyList<PackEntry> Entries = Array.Empty<PackEntry>();
    }

    /// <summary>What the pack is read from; what is null is not carried here.</summary>
    public sealed class PackSource
    {
        public ExplorationScreen Screen;

        /// <summary>The items as they stand in the fight on screen: the map's own list learns of a used one when the fight is over.</summary>
        public IReadOnlyList<ItemSlot> Fight;

        public CommandRecord Record;

        /// <summary>The bosses whose 火種 waits to be used (DreamStay.EmbersWaiting).</summary>
        public IReadOnlyList<string> Embers;

        public int Pages;

        public IReadOnlyList<Exploration.Bridge.Keepsake> Keepsakes;
    }

    public static class PackContents
    {
        public const int Slots = DungeonCore.RunLoadout.ConsumableSlots;

        public const string SuppliesName = "すぐに使う品", ToolsName = "道具", KeysName = "集めた物";
        public const string SuppliesHint = "ヘッダーの 3 つの枠に入っている物", ToolsHint = "持っているだけで効く", KeysHint = "出来事や、拠点での解放に使う";
        public const string NoSupplies = "いまは持っていません。", NoTools = "いまは持っていません。", NoKeys = "まだありません。";
        public const string EmptySlot = "空いている枠", EmptySlotLine = "拾った品が入ります。";
        public const string ShardName = "石板のかけら", ShardLine = "灰の夢の石板を育てるのに使います。倒れても失われません。";
        public const string EmberLine = "灰の夢で石板に納めるか、旅の拠点でアイテム 1 つと交換できます。";
        public const string KeepsakeLine = "この探索の間だけ効きます。";
        public const string PageName = "希少な頁", PageLine = "中身はまだ読めません。";

        public static string PressHint(int index) => "クリックか " + (index + 1).ToString(CultureInfo.InvariantCulture) + " キーで使います。";
        public const string AimHint = "行き先を選んでいます。もう一度押すとやめます。";

        /// <param name="usable">The screen takes the press: the map does, the others only show what is carried.</param>
        public static IReadOnlyList<PackSlot> SlotsOf(ExplorationScreen screen, bool usable)
        {
            var slots = new List<PackSlot>();
            for (int i = 0; i < Slots; i++)
            {
                SlotPanel s = screen?.Consumables.FirstOrDefault(c => c.Index == i);
                if (s == null || string.IsNullOrEmpty(s.Id))
                {
                    slots.Add(new PackSlot { Index = i, Name = EmptySlot, Lines = new[] { EmptySlotLine } });
                    continue;
                }
                bool takes = usable && (s.CanUse || s.Aiming);
                var lines = new List<string> { s.Note };
                if (s.Forecast != null) lines.AddRange(s.Forecast);
                lines.Add(s.Reason);
                if (takes) lines.Add(s.Aiming ? AimHint : PressHint(i));
                slots.Add(new PackSlot { Index = i, Id = s.Id, Name = s.Name, Lines = lines.Where(l => !string.IsNullOrEmpty(l)).ToList(), Usable = takes, Aiming = s.Aiming });
            }
            return slots;
        }

        public static IReadOnlyList<PackSection> Of(PackSource source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            return new[]
            {
                new PackSection { Name = SuppliesName, Hint = SuppliesHint, Empty = NoSupplies, Entries = Supplies(source) },
                new PackSection { Name = ToolsName, Hint = ToolsHint, Empty = NoTools, Entries = Tools(source.Screen).Concat(EmberItemsOf(source.Record)).Concat(KeepsakesOf(source)).ToList() },
                new PackSection { Name = KeysName, Hint = KeysHint, Empty = NoKeys, Entries = Keys(source) },
            };
        }

        private static IReadOnlyList<PackEntry> Supplies(PackSource source) => source.Fight != null
            ? source.Fight.Select(i => new PackEntry { Id = i.Id, Name = i.Name, Text = Lines(i.Line, i.Why) }).ToList()
            : (source.Screen?.Consumables ?? Array.Empty<SlotPanel>()).Where(s => !string.IsNullOrEmpty(s.Id))
                .Select(s => new PackEntry { Id = s.Id, Name = s.Name, Text = Lines(s.Note, s.Reason) }).ToList();

        private static IReadOnlyList<PackEntry> Tools(ExplorationScreen screen) => (screen?.ToolCards ?? Array.Empty<ToolCard>())
            .Select(t => new PackEntry { Id = t.Id, Name = t.Name, Text = Lines(t.Effect, t.Note) }).ToList();

        private static IEnumerable<PackEntry> EmberItemsOf(CommandRecord record) => EmberItems.HeldIn(record?.Dream ?? DreamRecord.Empty)
            .Select(i => new PackEntry { Id = i.Id, Name = i.Name, Text = i.Text + "。" });

        private static IEnumerable<PackEntry> KeepsakesOf(PackSource source) => (source.Keepsakes ?? Array.Empty<Exploration.Bridge.Keepsake>()).GroupBy(k => k.Id)
            .Select(same => new PackEntry { Id = same.Key, Name = same.First().Name, Count = same.Count() > 1 ? CountOf(same.Count()) : "", Text = same.First().Text + KeepsakeLine });

        private static IReadOnlyList<PackEntry> Keys(PackSource source)
        {
            var keys = new List<PackEntry>();
            if (source.Record != null && source.Record.Shards > 0) keys.Add(new PackEntry { Id = ShardArt, Name = ShardName, Count = CountOf(source.Record.Shards), Text = ShardLine });
            foreach (IGrouping<string, string> same in (source.Embers ?? Array.Empty<string>()).GroupBy(boss => boss))
                keys.Add(new PackEntry { Name = BossProofs.EmberNameOf(same.Key), Count = same.Count() > 1 ? CountOf(same.Count()) : "", Text = EmberLine });
            if (source.Pages > 0) keys.Add(new PackEntry { Id = PageArt, Name = PageName, Count = CountOf(source.Pages), Text = PageLine });
            return keys;
        }

        /// <summary>The pictures of what is counted and not carried.</summary>
        public const string ShardArt = "shard", PageArt = "page";

        private static string CountOf(int count) => "× " + count.ToString(CultureInfo.InvariantCulture);

        private static string Lines(params string[] lines) => string.Join("\n", lines.Where(l => !string.IsNullOrEmpty(l)));
    }
}
