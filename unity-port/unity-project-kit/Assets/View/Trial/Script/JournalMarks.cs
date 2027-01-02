// What the journal's book shows (ui-design-base-v1 §6.4): the cloth bookmarks, the slips that hang under each, and the words
// of every spread. The pages come from JournalBookOf.BookOf (the enemies, the dungeon, the memo, the terms, 遊び方); the
// 流派, the techniques and the items are read here from the life's record. Trial.Meta lays the spreads out: a spread says
// what stands on it, and the drawer carries on over to the next leaf where the paper ends.
using System;
using System.Collections.Generic;
using System.Linq;
using CommandCore;
using Depiction;
using Depiction.Bridge;
using DungeonContent;
using Exploration.Bridge;
using InheritanceCore;
using Journal;
using Trial.Bridge;
using JournalPage = Journal.JournalPage;

namespace Trial.Script
{
    public enum JournalBlockKind
    {
        /// <summary>The spread's name, large; Aside at its right.</summary>
        Title,
        Text,

        /// <summary>A section's name over a rule.</summary>
        Heading,

        /// <summary>A framed note: its name, Aside at its right, Text, then Strong in rust.</summary>
        Entry,

        /// <summary>An enemy's standing picture, by its id in Icon.</summary>
        Picture,

        /// <summary>A line that opens the page whose id is Target.</summary>
        Link,

        /// <summary>The player's own sheet.</summary>
        Memo,
    }

    public sealed class JournalBlock
    {
        public JournalBlockKind Kind;
        public string Name = "", Aside = "", Text = "", Strong = "";

        /// <summary>A part of Resources/Trial/Command, an item ("item:yakuso"), or a Picture's enemy; empty for none.</summary>
        public string Icon = "";

        public string Target = "";

        /// <summary>A 伝書 whose last step is missing: its frame is dashed.</summary>
        public bool Lacking;
    }

    /// <summary>One slip: a page, or several behind one slip.</summary>
    public sealed class JournalSpread
    {
        public string Id = "", Name = "", Icon = "";

        /// <summary>The words, flowing from the left page to the right one and on to the next leaf.</summary>
        public IReadOnlyList<JournalBlock> Blocks = Array.Empty<JournalBlock>();

        /// <summary>What begins on the right page whatever is left of the left one; null where the words just flow.</summary>
        public IReadOnlyList<JournalBlock> Right;

        /// <summary>A 流派's four ranks of 派生技, two to a page; null for any other spread. A null entry is one not found yet.</summary>
        public IReadOnlyList<(string Rank, IReadOnlyList<JournalBlock> Chains)> Ranks;

        /// <summary>The slip it belongs to when it has none of its own (an enemy listed under its layer).</summary>
        public string Under = "";
    }

    public sealed class JournalGroup
    {
        public string Name = "", Icon = "";

        /// <summary>The cloth: "blue", "violet", "red", "green", "ochre" or "grey".</summary>
        public string Cloth = "";

        public IReadOnlyList<JournalSpread> Spreads = Array.Empty<JournalSpread>();

        public IEnumerable<JournalSpread> Slips => Spreads.Where(s => s.Under.Length == 0);
    }

    public static class JournalMarks
    {
        /// <summary>A group never hangs more slips than this (ui-design-base-v1 §6.4).</summary>
        public const int MostSlips = 7;

        public const string SchoolsName = "流派", TechniquesName = "基本技", EnemiesName = "敵", EventsName = "出来事", ItemsName = "アイテム", NotesName = "覚え書き";
        public const string CommonName = "共通", CommonTitle = "どの流派でも使える技", MemoTitle = "自分のメモ", MovesHeading = "技", ToolsName = "ツール", SuppliesName = "消耗品", WhenUsed = "戦闘中に使うと：";
        public const string Incomplete = "未完成の伝書";
        public const string ChosenSchool = "選んでいる流派", Learned = "基本技にした", MayLearn = "基本技にできる";
        public const string NoEnemies = "まだ、どの敵にも出会っていません。戦うと、ここに書き足されます。";
        public const string NoEvents = "まだ、何にも出会っていません。森で出来事に出会うと、ここに書き足されます。";
        public const string MemoHint = "思いついたことを、右の頁に書き残せます。";
        public const string ElsewhereName = "ほかの敵";

        private static readonly (CommandRole Role, string Name)[] Roles = { (CommandRole.Attack, "アタック"), (CommandRole.Skill, "スキル"), (CommandRole.Guard, "ガード") };

        public const string NextLeaf = "次の頁", PreviousLeaf = "前の頁";
        public static string LeafOf(int leaf, int leaves) => $"{leaf} / {leaves}";

        public static string TechniquesOf(string school) => school + "の技";
        public static string FoundChains(int found, int all) => $"見つけた技 {found}/{all}";
        public static string UsesLeft(int uses) => $"あと {uses} 回で基本技";
        public static string Unfound(int count) => $"まだ見つけていない技が {count} つあります。";
        public const string NotFound = "まだ見つけていない技";
        public static string HowToFind(string condition) => "見つかる条件: " + condition;
        public static string OutOfUse(string condition) => "いまは使えない。また使える条件: " + condition;
        public static string LayerName(int layer) => $"第 {layer} 層の敵";
        public static string HpOf(string hp) => "HP " + hp;
        public static string BasicId(string school) => "basic-" + school;
        public static string SchoolId(string school) => "school-" + school;

        /// <summary>The groups of a book, top to bottom; one with nothing to open here is left out.</summary>
        public static IReadOnlyList<JournalGroup> Of(JournalCtx ctx, JournalBook book)
        {
            var groups = new List<JournalGroup>();
            if (ctx.Commands)
            {
                CommandRecord record = ctx.Expedition?.TechniqueRecord ?? ctx.Lineage?.Carryover?.Commands ?? CommandRecord.Empty;
                groups.Add(new JournalGroup { Name = SchoolsName, Cloth = "blue", Icon = "i-stance", Spreads = LineageCatalog.All.Select(l => School(l, record, l.Id == ctx.School)).ToList() });
                groups.Add(new JournalGroup
                {
                    Name = TechniquesName, Cloth = "violet", Icon = "i-skill",
                    Spreads = new[] { Techniques(null, record) }.Concat(LineageCatalog.All.Select(l => Techniques(l, record))).ToList(),
                });
            }
            groups.Add(new JournalGroup { Name = EnemiesName, Cloth = "red", Icon = "i-attack", Spreads = Enemies(book) });
            if (book.Context != JournalContext.Battle) groups.Add(new JournalGroup { Name = EventsName, Cloth = "green", Icon = "h-map", Spreads = Events(ctx, book) });
            groups.Add(new JournalGroup { Name = ItemsName, Cloth = "ochre", Icon = "item:wasuremizu", Spreads = new[] { Items("tools", ToolsName, ItemCatalogue.Tools), Items("supplies", SuppliesName, ItemCatalogue.Consumables) } });
            groups.Add(new JournalGroup { Name = NotesName, Cloth = "grey", Icon = "h-journal", Spreads = Notes(ctx, book) });
            return groups;
        }

        private static JournalBlock Title(string name, string icon = "", string aside = "") => new JournalBlock { Kind = JournalBlockKind.Title, Name = name, Icon = icon, Aside = aside };
        private static JournalBlock Text(string text) => new JournalBlock { Kind = JournalBlockKind.Text, Text = text };
        private static JournalBlock Heading(string name) => new JournalBlock { Kind = JournalBlockKind.Heading, Name = name };

        // ---- 流派 and 基本技 -------------------------------------------------------------------------------------------

        private static JournalSpread School(LineageDef l, CommandRecord record, bool chosen)
        {
            var found = new HashSet<string>(record.Found.Select(f => f.ChainId), StringComparer.Ordinal);
            string aside = (chosen ? ChosenSchool + "　" : "") + FoundChains(l.Chains.Count(found.Contains), l.Chains.Count);
            var ranks = Enumerable.Range(1, 4).Select(tier =>
            {
                List<string> of = l.Chains.Where(id => CommandText.TierOf(ChainCatalog.Get(id)) == tier).ToList();
                // The whole 伝書, the incomplete ones, then the empty frames, so that a place tells nothing of the one still to be found.
                int Stage(string id) => found.Contains(id) ? 0 : Scrolls.IsHinted(ChainCatalog.Get(id), record.UsesOf, record.Hints) ? 1 : 2;
                return (CommandText.TierWord(tier), (IReadOnlyList<JournalBlock>)of.OrderBy(Stage).Select(id => Stage(id) == 0 ? Chain(id, record) : Stage(id) == 1 ? Hint(id) : null).ToList());
            }).ToList();
            return new JournalSpread
            {
                Id = SchoolId(l.Id), Name = l.Name, Icon = PrepTable.MarkOf(l.Id), Ranks = ranks,
                Blocks = new[] { Title(l.Name, PrepTable.MarkOf(l.Id), aside), Text(CommandText.StanceName(l.Stance) + ": " + CommandText.StanceText(l.Stance)) },
            };
        }

        private static JournalBlock Hint(string id) => new JournalBlock { Kind = JournalBlockKind.Entry, Name = ChainCatalog.Get(id).Name, Aside = Incomplete, Strong = CommandText.ScrollOf(id, false), Lacking = true };

        private static JournalBlock Chain(string id, CommandRecord record)
        {
            ChainDef chain = ChainCatalog.Get(id);
            int left = CommandRules.UsesToLearn - record.UsesOf(id);
            return new JournalBlock
            {
                Kind = JournalBlockKind.Entry, Name = chain.Name,
                Aside = !CommandCatalog.Learned.Any(c => c.Id == id) ? "" : record.Learned.Contains(id) ? Learned : left <= 0 ? MayLearn : UsesLeft(left),
                Strong = CommandText.ScrollOf(id, true), Text = CommandText.OfChain(id),
            };
        }

        private static JournalSpread Techniques(LineageDef l, CommandRecord record)
        {
            TechniquePrep prep = CommandGrowth.PrepFor(record, (l ?? LineageCatalog.All[0]).Id, new Dictionary<string, IReadOnlyList<string>>());
            string id = l?.Id ?? "", mark = l == null ? "i-skill" : PrepTable.MarkOf(id);
            var blocks = new List<JournalBlock> { Title(l == null ? CommonTitle : TechniquesOf(l.Name), l == null ? "" : mark) };
            int shown = 0;
            foreach ((CommandRole role, string name) in Roles)
            {
                List<TechniqueEntry> entries = prep.InHand(role).Concat(prep.OutOfUse(role)).Where(t => t.Lineage == id).ToList();
                shown += entries.Count(t => CommandCatalog.Get(t.Id).ChainId == null);
                if (entries.Count == 0) continue;
                blocks.Add(Heading(name));
                blocks.AddRange(entries.Select(t => new JournalBlock
                {
                    Kind = JournalBlockKind.Entry, Name = t.Name, Text = CommandText.Of(t.Id, prep.RankOf(t.Id)) + t.Text.Substring(CommandText.Of(t.Id).Length),
                    Strong = t.Condition.Length > 0 ? OutOfUse(t.Condition) : t.Lit,
                }));
            }
            if (l == null)
            {
                List<TechniqueEntry> lacking = prep.Common.Where(t => !t.Held && t.Condition.Length == 0).ToList();
                if (lacking.Count > 0) blocks.Add(Heading(NotFound));
                blocks.AddRange(lacking.Select(t => new JournalBlock { Kind = JournalBlockKind.Entry, Name = t.Name, Strong = HowToFind(CommandText.ConditionOf(t.Id)) }));
            }
            else if (l.Commands.Count > shown) blocks.Add(Text(Unfound(l.Commands.Count - shown)));
            return new JournalSpread { Id = BasicId(id), Name = l?.Name ?? CommonName, Icon = mark, Blocks = blocks };
        }

        // ---- 敵 -------------------------------------------------------------------------------------------------------

        private static IReadOnlyList<JournalSpread> Enemies(JournalBook book)
        {
            List<JournalSpread> each = book.Pages.Where(p => p.Tab == JournalTab.Enemy && book.CanOpen(p)).Select(Enemy).ToList();
            if (each.Count == 0) return new[] { new JournalSpread { Id = NoEnemiesId, Name = EnemiesName, Blocks = new[] { Title(EnemiesName), Text(NoEnemies) } } };
            if (each.Count <= MostSlips) return each;
            var spreads = new List<JournalSpread>();
            foreach (IGrouping<int, JournalSpread> layer in each.GroupBy(s => LayerOf(s.Id.Substring(JournalBookOf.EnemyPageId("").Length))).OrderBy(g => g.Key))
            {
                string id = "enemies-" + layer.Key, name = layer.Key > DungeonCore.LayerEncounters.All.Count ? ElsewhereName : LayerName(layer.Key);
                spreads.Add(new JournalSpread
                {
                    Id = id, Name = name,
                    Blocks = new[] { Title(name) }.Concat(layer.Select(s => new JournalBlock { Kind = JournalBlockKind.Link, Name = s.Name, Aside = s.Blocks[0].Aside, Target = s.Id })).ToList(),
                });
                foreach (JournalSpread s in layer)
                {
                    s.Under = id;
                    spreads.Add(s);
                }
            }
            return spreads;
        }

        /// <summary>The first layer whose fights hold the enemy; one past the last for an enemy no fight starts with.</summary>
        private static int LayerOf(string enemyId)
        {
            DungeonCore.LayerEncounterTable table = DungeonCore.LayerEncounters.All
                .FirstOrDefault(t => t.Normal.Concat(t.Groups).Concat(t.Elite).Concat(t.Boss).Any(e => e.EnemyIds.Contains(enemyId)));
            return table?.Layer ?? DungeonCore.LayerEncounters.All.Count + 1;
        }

        private static JournalSpread Enemy(JournalPage page)
        {
            string id = JournalBookOf.EnemyIdOf(page);
            string TextOf(JournalRow r) => page.IsHidden(r) ? JournalRow.Hidden : page.TextOf(r);
            var blocks = new List<JournalBlock> { Title(page.Title, aside: page.DisclosureLabel ?? "") };
            JournalRow hp = page.Rows.FirstOrDefault(r => r.Label == EnemyPages.MaxHpLabel);
            if (hp != null) blocks.Add(Text(HpOf(TextOf(hp))));
            blocks.Add(new JournalBlock { Kind = JournalBlockKind.Picture, Icon = id ?? "" });
            string move = EnemyPages.MoveLabel("");
            List<JournalRow> moves = page.Rows.Where(r => r.Label.StartsWith(move, StringComparison.Ordinal)).ToList();
            JournalRow unseen = page.Rows.FirstOrDefault(r => r.Label == EnemyPages.UnseenMovesLabel);
            if (moves.Count > 0 || unseen != null) blocks.Add(Heading(MovesHeading));
            foreach (JournalRow r in moves)
            {
                string name = r.Label.Substring(move.Length), look = EnemyPages.LookOf(id, name), text = TextOf(r);
                bool split = look.Length > 0 && text.StartsWith(look, StringComparison.Ordinal);
                blocks.Add(new JournalBlock { Kind = JournalBlockKind.Entry, Name = name, Text = split ? look : "", Strong = (split ? text.Substring(look.Length) : text).Trim('\n') });
            }
            if (unseen != null) blocks.Add(Text(unseen.Label + "　" + TextOf(unseen)));
            List<JournalRow> rest = page.Rows.Where(r => r != hp && r != unseen && !moves.Contains(r) && r.Label != EnemyPages.NameLabel).ToList();
            blocks.AddRange(rest.Select(r => Row(page, r)));
            return new JournalSpread { Id = page.Id, Name = page.Title, Blocks = blocks };
        }

        private static JournalBlock Row(JournalPage page, JournalRow r)
        {
            bool hidden = page.IsHidden(r);
            if (r.Text.Length == 0) return Heading(r.Label);
            if (r.Label.Length == 0) return Text(hidden ? JournalRow.Hidden : page.TextOf(r));
            return new JournalBlock { Kind = JournalBlockKind.Entry, Name = r.Label, Aside = hidden ? JournalRow.Hidden : "", Text = hidden ? "" : page.TextOf(r) };
        }

        /// <summary>The page's whole title is too long for its bookmark.</summary>
        private const string CarrySlip = "持ち越し";

        /// <summary>The player's own words stand in a label that reads tags.</summary>
        private static string Plain(string text) => (text ?? "").Replace('<', '＜');

        // ---- 出来事, アイテム and 覚え書き -----------------------------------------------------------------------------

        private static JournalSpread Page(JournalPage page) => new JournalSpread
        {
            Id = page.Id, Name = page.Id == PlayGuide.CarryPageId ? CarrySlip : page.Title, Blocks = new[] { Title(page.Title) }.Concat(page.Rows.Select(r => Row(page, r))).ToList(),
        };

        /// <summary>A page that only says there is nothing yet.</summary>
        internal static bool IsBlank(JournalSpread spread) => spread.Id == NoEnemiesId || spread.Id == NoEventsId;

        private const string NoEnemiesId = "enemy-none", NoEventsId = "events-none";

        private static IReadOnlyList<JournalSpread> Events(JournalCtx ctx, JournalBook book)
        {
            List<JournalSpread> pages = book.Pages.Where(p => p.Tab == JournalTab.Dungeon && book.CanOpen(p)).Select(Page).ToList();
            JournalSpread road = Road(ctx.Expedition?.Session.Screen());
            if (road != null) pages.Insert(0, road);
            return pages.Count > 0 ? pages : new List<JournalSpread> { new JournalSpread { Id = NoEventsId, Name = EventsName, Blocks = new[] { Title(EventsName), Text(NoEvents) } } };
        }

        /// <summary>
        /// The layer's walk, the last place first, and on the right how the land ahead stands: what the map's panel told until 2027-01-02. Null off a
        /// land that is walked place by place.
        /// </summary>
        public static JournalSpread Road(Exploration.ExplorationScreen screen)
        {
            if (screen?.Walk == null || screen.Signs == null) return null;
            var walked = new List<JournalBlock> { Title(Exploration.WildText.WalkHeading, aside: screen.LayerTitle) };
            for (int i = screen.Walk.Count - 1; i >= 0; i--)
                walked.Add(new JournalBlock { Kind = JournalBlockKind.Entry, Name = WalkName(i + 1, screen.Walk[i].Text), Text = screen.Walk[i].Place });
            if (screen.Walk.Count == 0) walked.Add(Text(NoWalk));
            return new JournalSpread
            {
                Id = RoadId, Name = RoadName, Icon = "h-map", Blocks = walked,
                Right = new[] { Heading(Exploration.WildText.SignHeading) }.Concat(screen.Signs.Select(s => new JournalBlock { Kind = JournalBlockKind.Entry, Name = s.Text, Text = s.Cause })).ToList(),
            };
        }

        public const string RoadId = "road", RoadName = "今回の道", NoWalk = "まだ、どこにも進んでいません。";

        public static string WalkName(int step, string what) => $"{step}　{what}";

        private static JournalSpread Items(string id, string name, IReadOnlyList<ItemDef> items) => new JournalSpread
        {
            Id = "items-" + id, Name = name,
            Blocks = new[] { Title(name) }.Concat(items.Select(i => new JournalBlock
            {
                Kind = JournalBlockKind.Entry, Name = i.Name, Icon = "item:" + i.Id, Text = i.EffectLine, Strong = i.BattleLine == null ? "" : WhenUsed + i.BattleLine,
            })).ToList(),
        };

        private static IReadOnlyList<JournalSpread> Notes(JournalCtx ctx, JournalBook book)
        {
            var notes = new List<JournalSpread>();
            foreach (JournalPage page in book.Pages.Where(book.CanOpen))
            {
                if (page.Tab == JournalTab.Memo) notes.Insert(0, Memo(ctx, page));
                else if (page.Tab == JournalTab.Guide || page.Tab == JournalTab.Terms) notes.Add(Page(page));
            }
            return notes;
        }

        private static JournalSpread Memo(JournalCtx ctx, JournalPage page)
        {
            IReadOnlyList<Scribble> handed = ctx.Scribbles ?? Array.Empty<Scribble>();
            bool writes = ctx.OnMemo != null;
            string empty = page.Rows.FirstOrDefault(r => r.Label.Length == 0)?.Text ?? "";
            var left = new List<JournalBlock> { Title(MemoTitle), Text(writes ? MemoHint : string.IsNullOrEmpty(ctx.Memo) ? empty : Plain(ctx.Memo)) };
            if (handed.Count > 0) left.Add(Heading(MetaText.MemoInherited));
            left.AddRange(handed.Select(s => new JournalBlock { Kind = JournalBlockKind.Entry, Name = InheritanceText.ScribbleName(s.Generation, s.Name), Text = Plain(s.Text) }));
            return new JournalSpread
            {
                Id = page.Id, Name = MemoTitle, Blocks = left,
                Right = writes ? new[] { new JournalBlock { Kind = JournalBlockKind.Memo, Text = empty } } : null,
            };
        }
    }
}
