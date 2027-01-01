// The texts the warm jobs read (#795), taken from where the screens take them: the scene-text tables, the card catalog
// through the bridge's faces, the enemies' journal pages, the items, the layers, the lineage's views, the map's
// view-model and the journal's book. Nothing here copies a screen's words: a word added to a table or a page is warmed
// with it. What is printed from numbers and joins is GlyphWarm.Signs.
//
// The tables are read by reflection: every public static string, list or object they hold, and every public static
// method that returns a string from numbers, flags, words or enum values, called with stand-in arguments and with each
// value of an enum, so the words of its templates and switch arms come along. The objects are walked as
// JSON.stringify walks them (BattleScene.FontsFor): public fields and properties, lists, to a depth.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Exploration;
using Exploration.Bridge;
using Journal;
using Trial.Bridge;

namespace Trial.Script
{
    public static class GlyphSources
    {
        public const int WalkDepth = 6;

        // Bounds on one walk: a view-model that links back into the session must not run the frame long.
        private const int WalkNodes = 20000;
        private const int ListItems = 4096;
        private const int CallsPerMethod = 64;

        /// <summary>
        /// The scene-text tables of the title, the base, 支度の卓, the map, the journal, the owned cards, the settings and
        /// the ending, less the ones in the screen assemblies (the boot adds Trial.Explore's ExploreText).
        /// </summary>
        public static IReadOnlyList<Type> WordTables { get; } = new[]
        {
            typeof(MetaText), typeof(MetaLines), typeof(AppText), typeof(HeaderBand), typeof(DepartGate), typeof(DepartTable),
            typeof(EnemyPages), typeof(ExplorationText), typeof(CalendarText), typeof(TraceGainText),
            typeof(InheritanceCore.InheritanceText), typeof(JournalBook), typeof(JournalRow), typeof(JournalTerms),
            typeof(JournalBookOf), typeof(JournalMarks), typeof(SettingsText), typeof(Depiction.DepictionText),
        };

        // ------------------------------------------------------------------ the jobs' sources

        /// <summary>The title: its name, every state of its menu (with and without a save, a save that did not load) and its keys.</summary>
        public static List<string> Title()
        {
            var texts = new List<string> { MetaText.GameName, MetaText.TitleKeys };
            foreach (bool hasSave in new[] { true, false })
                foreach (bool unreadable in new[] { false, true })
                    Walk(new TitleMenu(hasSave, unreadable, hasSettings: true).Items, texts, 2);
            return texts;
        }

        /// <summary>The words of the scene-text tables (<see cref="WordTables"/> and any more).</summary>
        public static List<string> Words(IEnumerable<Type> more = null) => Tables(more == null ? WordTables : WordTables.Concat(more));

        /// <summary>
        /// Every card of the catalog as the bridge writes its face (the name, the description, the rows, the values) and
        /// the names it takes as it grows (MasteryProfile.RankNames).
        /// </summary>
        public static List<string> Cards()
        {
            var texts = new List<string>();
            foreach (BattleCore.CardDef def in BattleCore.CardCatalog.All)
            {
                if (def == null) continue;
                texts.Add(def.Name);
                try { Walk(Depiction.Bridge.CoreText.FaceOf(def), texts, 3); }
                catch (Exception) { /* a face the bridge cannot write is not on any screen either */ }
                BattleCore.MasteryProfile profile = BattleCore.MasteryProfiles.Find(def.Id);
                if (profile?.RankNames != null) texts.AddRange(profile.RankNames);
            }
            return texts;
        }

        /// <summary>Every enemy's name, and the journal page of each enemy that has one, fully disclosed (every row's words).</summary>
        public static List<string> Enemies()
        {
            var texts = new List<string>();
            foreach (BattleCore.EnemyDef def in BattleCore.Enemies.All)
                if (def != null) texts.Add(def.Name);
            foreach (string id in EnemyPages.Ids)
            {
                try
                {
                    Walk(EnemyPages.Page(id, JournalPage.MaxDisclosure, null), texts, 3); // every action's row
                    Walk(EnemyPages.Page(id, JournalPage.MaxDisclosure, null, commands: true), texts, 3);
                    Walk(EnemyPages.Page(id, 1, null), texts, 3); // the row of the actions not seen yet
                }
                catch (Exception) { /* no page: nothing to show */ }
            }
            return texts;
        }

        /// <summary>The tools and consumables: names, readings, notes.</summary>
        public static List<string> Items()
        {
            var texts = new List<string>();
            Walk(DungeonContent.ItemCatalogue.All.ToList(), texts, 2);
            return texts;
        }

        /// <summary>The seven layers' profiles (their names) and the region words.</summary>
        public static List<string> Dungeon()
        {
            var texts = new List<string>();
            Walk(DungeonCore.Lair.Profiles, texts, 2);
            return texts;
        }

        /// <summary>
        /// The lineage as the base, 継承の間 and the ending show it: the hall's view (heirs, past lives, traces), the base's
        /// record and its column of layers, and the ending's view of the last life. Empty without a lineage.
        /// </summary>
        public static List<string> Lineage(InheritanceCore.Lineage lineage)
        {
            var texts = new List<string>();
            if (lineage == null) return texts;
            Walk(InheritanceCore.Inheritance.HallView(lineage), texts, 4);
            Walk(DepartGate.RecordOf(lineage), texts, 2);
            Walk(DepartGate.LayersOf(lineage), texts, 2);
            try { Walk(InheritanceCore.Inheritance.EndingView(lineage), texts, 3); }
            catch (Exception) { /* no life has ended yet: no ending to show */ }
            return texts;
        }

        /// <summary>The map's view-model as the explore scene renders it (Session.Screen()). Empty without one.</summary>
        public static List<string> Explore(ExplorationScreen screen)
        {
            var texts = new List<string>();
            Walk(screen, texts, 5);
            return texts;
        }

        /// <summary>
        /// The journal the map opens (main.js journalCtx('explore')): every page of its book, the past lives among them,
        /// and what stands under its bookmarks. Empty without a running life.
        /// </summary>
        public static List<string> Journal(Expedition expedition, InheritanceCore.Lineage lineage)
        {
            var texts = new List<string>();
            if (expedition == null) return texts;
            var ctx = new JournalCtx
            {
                Mode = JournalCtx.Explore,
                Commands = expedition.FightsWithCommands,
                Expedition = expedition,
                Lineage = lineage,
                HasEnemyPage = EnemyPages.Has,
                EnemyPage = EnemyPages.Page,
            };
            JournalBook book = JournalBookOf.BookOf(ctx);
            Walk(book.Pages, texts, 4);
            Walk(JournalMarks.Of(ctx, book), texts, WalkDepth);
            return texts;
        }

        // ------------------------------------------------------------------ tables

        /// <summary>Every string a table holds or makes (see the file's head).</summary>
        public static List<string> Tables(IEnumerable<Type> tables)
        {
            var texts = new List<string>();
            if (tables == null) return texts;
            foreach (Type t in tables)
            {
                if (t == null) continue;
                foreach (FieldInfo f in t.GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    object v;
                    try { v = f.IsLiteral ? f.GetRawConstantValue() : f.GetValue(null); }
                    catch (Exception) { continue; }
                    Walk(v, texts, 3);
                }
                foreach (PropertyInfo p in t.GetProperties(BindingFlags.Public | BindingFlags.Static))
                {
                    if (p.GetIndexParameters().Length > 0 || !p.CanRead) continue;
                    object v;
                    try { v = p.GetValue(null); }
                    catch (Exception) { continue; }
                    Walk(v, texts, 3);
                }
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    if (m.ReturnType != typeof(string) || m.IsSpecialName || m.ContainsGenericParameters) continue;
                    ParameterInfo[] ps = m.GetParameters();
                    if (!ps.All(pi => Standable(pi.ParameterType))) continue;
                    foreach (object[] args in ArgumentSets(ps))
                    {
                        try { texts.Add((string)m.Invoke(null, args)); }
                        catch (Exception) { /* a stand-in the method refuses: its other calls still count */ }
                    }
                }
            }
            return texts;
        }

        private static bool Standable(Type t)
        {
            if (t.IsByRef || t.IsPointer) return false;
            Type u = Nullable.GetUnderlyingType(t) ?? t;
            return u == typeof(string) || u == typeof(bool) || u == typeof(int) || u == typeof(long) || u == typeof(float)
                || u == typeof(double) || u.IsEnum;
        }

        // Two calls with every argument a stand-in (1 / false / "" and 2 / true / ""), then one call per value of each enum.
        private static IEnumerable<object[]> ArgumentSets(ParameterInfo[] ps)
        {
            int calls = 0;
            yield return ps.Select(p => StandIn(p.ParameterType, 0)).ToArray();
            yield return ps.Select(p => StandIn(p.ParameterType, 1)).ToArray();
            calls += 2;
            for (int i = 0; i < ps.Length; i++)
            {
                Type u = Nullable.GetUnderlyingType(ps[i].ParameterType) ?? ps[i].ParameterType;
                if (!u.IsEnum) continue;
                foreach (object value in Enum.GetValues(u))
                {
                    if (calls++ >= CallsPerMethod) yield break;
                    object[] args = ps.Select(p => StandIn(p.ParameterType, 0)).ToArray();
                    args[i] = value;
                    yield return args;
                }
            }
        }

        private static object StandIn(Type t, int set)
        {
            Type u = Nullable.GetUnderlyingType(t);
            if (u != null) return set == 0 ? null : StandIn(u, set);
            if (t == typeof(string)) return "";
            if (t == typeof(bool)) return set == 1;
            if (t == typeof(int)) return set + 1;
            if (t == typeof(long)) return (long)(set + 1);
            if (t == typeof(float)) return (float)(set + 1);
            if (t == typeof(double)) return (double)(set + 1);
            if (t.IsEnum)
            {
                Array values = Enum.GetValues(t);
                return values.Length > 0 ? values.GetValue(0) : Activator.CreateInstance(t);
            }
            return null;
        }

        // ------------------------------------------------------------------ the walk

        /// <summary>Every string reached from a value through public fields, properties and lists, to a depth.</summary>
        public static List<string> Walk(object root, int depth = WalkDepth)
        {
            var texts = new List<string>();
            Walk(root, texts, depth);
            return texts;
        }

        /// <summary>Every string reached from a value through public fields, properties and lists, to a depth, added to a list.</summary>
        public static void Walk(object root, ICollection<string> into, int depth = WalkDepth)
        {
            if (into == null) throw new ArgumentNullException(nameof(into));
            var seen = new HashSet<object>(ByReference.Instance);
            int nodes = 0;
            WalkInto(root, into, depth, seen, ref nodes);
        }

        private static void WalkInto(object value, ICollection<string> into, int depth, HashSet<object> seen, ref int nodes)
        {
            if (value == null || depth < 0 || nodes >= WalkNodes) return;
            if (value is string s)
            {
                into.Add(s);
                return;
            }
            Type t = value.GetType();
            if (t.IsPrimitive || t.IsEnum || value is decimal || value is DateTime || value is Type || value is Delegate
                || value is MemberInfo || value is Exception) return;
            if (!t.IsValueType && !seen.Add(value)) return;
            nodes++;
            if (depth == 0) return;
            if (value is IDictionary dict)
            {
                int n = 0;
                foreach (object item in dict.Values)
                {
                    if (n++ >= ListItems) break;
                    WalkInto(item, into, depth - 1, seen, ref nodes);
                }
                return;
            }
            if (value is IEnumerable list)
            {
                int n = 0;
                foreach (object item in list)
                {
                    if (n++ >= ListItems) break;
                    WalkInto(item, into, depth - 1, seen, ref nodes);
                }
                return;
            }
            foreach (FieldInfo f in t.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object v;
                try { v = f.GetValue(value); }
                catch (Exception) { continue; }
                WalkInto(v, into, depth - 1, seen, ref nodes);
            }
            foreach (PropertyInfo p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (p.GetIndexParameters().Length > 0 || !p.CanRead || p.DeclaringType == typeof(object)) continue;
                // A record's compiler-made EqualityContract is the record's Type: nothing to read.
                if (p.Name == "EqualityContract") continue;
                object v;
                try { v = p.GetValue(value); }
                catch (Exception) { continue; }
                WalkInto(v, into, depth - 1, seen, ref nodes);
            }
        }

        // netstandard2.1 has no ReferenceEqualityComparer: a cycle is caught by identity, not by a type's own Equals.
        private sealed class ByReference : IEqualityComparer<object>
        {
            public static readonly ByReference Instance = new ByReference();
            public new bool Equals(object x, object y) => ReferenceEquals(x, y);
            public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
        }
    }
}
