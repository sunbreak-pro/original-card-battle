// The order of a long list and the search in it (command_battle_v1 §5.2.1): the techniques of 「技一覧」 and the journal's
// index of techniques and enemies. The prototype's are pick.js (ORDERS, split, found) and game.js (indexPage).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Depiction.Bridge
{
    public enum ListOrderKind
    {
        /// <summary>As the list is filed: a technique by its kind, an enemy by its layer.</summary>
        Filed,

        /// <summary>By reading, under あ行, か行, ….</summary>
        Kana,

        /// <summary>The larger number first: a technique's own, an enemy's HP.</summary>
        Number,
    }

    /// <summary>One line of a list.</summary>
    public sealed class ListEntry
    {
        public string Id = "", Name = "", Reading = "";

        /// <summary>What is searched when no name matches: a technique's effect, the names of an enemy's moves seen so far.</summary>
        public string Words = "";

        /// <summary>The heading it stands under as filed, and the one among the numbers.</summary>
        public string Group = "", NumberGroup = "";

        public int Number;
    }

    /// <summary>Lines under one heading.</summary>
    public sealed class ListSection
    {
        public string Name = "";
        public IReadOnlyList<ListEntry> Entries = Array.Empty<ListEntry>();
    }

    public static class ListOrder
    {
        public const string Head = "並べ方", KanaName = "五十音", Damage = "ダメージ", Guard = "Guard", Others = "そのほか", HpGroup = "HP の大きい順";
        public const string TechniqueHint = "名前・読み・効果で探す", EnemyHint = "名前・読み・技名で探す", NothingFound = "当てはまるものは、手記に書かれていません。";

        private static readonly string[] Rows = { "あいうえお", "かきくけこ", "さしすせそ", "たちつてと", "なにぬねの", "はひふへほ", "まみむめも", "やゆよ", "らりるれろ", "わをん" };
        private const string Small = "ぁぃぅぇぉっゃゅょゎ", Large = "あいうえおつやゆよわ";

        /// <summary>The words of the three buttons.</summary>
        public static string NameOf(ListOrderKind kind, bool enemies) =>
            kind == ListOrderKind.Kana ? KanaName : kind == ListOrderKind.Filed ? (enemies ? "層" : "分類") : enemies ? "HP" : "数値";

        public static ListEntry Of(TechniqueEntry technique, string group) => new ListEntry
        {
            Id = technique.Id, Name = technique.Name, Reading = Readings.OfTechnique(technique.Id), Words = technique.Text + technique.Lit, Group = group,
            Number = int.TryParse(technique.Number, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) ? number : 0,
            NumberGroup = technique.Icon == CommandIcon.Attack ? Damage : technique.Icon == CommandIcon.Guard ? Guard : Others,
        };

        /// <param name="moves">The names of the moves the journal has written down, and no others: a search must not tell of one still unseen.</param>
        public static ListEntry OfEnemy(string id, string name, int hp, string layer, IEnumerable<string> moves) => new ListEntry
        {
            Id = id, Name = name, Reading = Readings.OfEnemy(id), Number = hp, Group = layer, NumberGroup = HpGroup, Words = string.Join(" ", moves),
        };

        /// <summary>The entries in order; as they came when filed.</summary>
        public static IReadOnlyList<ListEntry> Sorted(IEnumerable<ListEntry> entries, ListOrderKind kind)
        {
            if (kind == ListOrderKind.Filed) return entries.ToList();
            return entries.OrderByDescending(e => kind == ListOrderKind.Number ? e.Number : 0).ThenBy(e => KeyOf(e.Reading), StringComparer.Ordinal)
                .ThenBy(e => e.Reading, StringComparer.Ordinal).ToList();
        }

        /// <summary>The list under its headings, holding what the search finds; everything for an empty one. A heading with nothing under it is left out.</summary>
        public static IReadOnlyList<ListSection> Arrange(IEnumerable<ListEntry> entries, ListOrderKind kind, string search = "")
        {
            IReadOnlyList<ListEntry> sorted = Sorted(Found(entries.ToList(), search), kind);
            Func<ListEntry, string> heading = kind == ListOrderKind.Kana ? (Func<ListEntry, string>)(e => RowOf(e.Reading)) : kind == ListOrderKind.Number ? e => e.NumberGroup : e => e.Group;
            IEnumerable<IGrouping<string, ListEntry>> sections = sorted.GroupBy(heading, StringComparer.Ordinal);
            if (kind == ListOrderKind.Number) sections = sections.OrderBy(s => s.Key == Damage ? 0 : s.Key == Guard ? 1 : 2);
            return sections.Select(s => new ListSection { Name = s.Key, Entries = s.ToList() }).ToList();
        }

        /// <summary>「か行」; "" for a name without a reading.</summary>
        public static string RowOf(string reading)
        {
            string key = KeyOf(reading);
            string row = key.Length == 0 ? null : Rows.FirstOrDefault(r => r.IndexOf(key[0]) >= 0);
            return row == null ? "" : row[0] + "行";
        }

        // A name comes before the words: 「影」 must not bring every technique that speaks of a shadow.
        private static IReadOnlyList<ListEntry> Found(IReadOnlyList<ListEntry> entries, string search)
        {
            string wanted = Plain(search ?? "");
            if (wanted.Length == 0) return entries;
            bool Has(string text) => Plain(text).IndexOf(wanted, StringComparison.Ordinal) >= 0;
            List<ListEntry> named = entries.Where(e => Has(e.Name) || e.Reading.Split(' ').Any(Has)).ToList();
            return named.Count > 0 ? named : entries.Where(e => Has(e.Words)).ToList();
        }

        // Half width, lower case, ひらがな for カタカナ, no spaces.
        private static string Plain(string text)
        {
            var plain = new StringBuilder();
            foreach (char c in text.Normalize(NormalizationForm.FormKC).ToLowerInvariant())
                if (!char.IsWhiteSpace(c)) plain.Append(c >= 'ァ' && c <= 'ヶ' ? (char)(c - 96) : c);
            return plain.ToString();
        }

        // The first reading without its voicing marks and small letters, as a dictionary orders it.
        private static string KeyOf(string reading)
        {
            var key = new StringBuilder();
            foreach (char c in reading.Split(' ')[0].Normalize(NormalizationForm.FormD))
            {
                if (c == '\u3099' || c == '\u309a') continue;
                int small = Small.IndexOf(c);
                key.Append(small >= 0 ? Large[small] : c);
            }
            return key.ToString();
        }
    }
}
