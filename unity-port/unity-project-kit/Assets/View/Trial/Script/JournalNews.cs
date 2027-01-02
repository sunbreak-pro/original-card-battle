// What has been written in the journal since it was last opened (Koudai-san, 2027-01-02: the header counts it on the journal's
// button). One more page counts one; on a page known already each framed note that is new, or says something else than
// before, counts one. The prose around the notes, the counts beside them and the player's own memo do not count: they change with every use
// of a technique. What was read is kept while the game runs; a save just opened counts as read.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Trial.Script
{
    public sealed class JournalNews
    {
        private Dictionary<string, List<string>> _read;

        /// <summary>The next look takes the journal as it stands for read.</summary>
        public void Forget() => _read = null;

        /// <summary>How much is new on each page that has anything new, by the page's id.</summary>
        public IReadOnlyDictionary<string, int> Of(IReadOnlyList<JournalGroup> groups)
        {
            if (groups == null) throw new ArgumentNullException(nameof(groups));
            if (_read == null) Read(groups);
            var news = new Dictionary<string, int>();
            foreach (JournalSpread spread in groups.SelectMany(g => g.Spreads))
            {
                int count = Fresh(spread);
                if (count > 0) news[spread.Id] = count;
            }
            return news;
        }

        /// <summary>The journal was opened on these groups. What another screen's journal leaves out stays as it was.</summary>
        public void Read(IReadOnlyList<JournalGroup> groups)
        {
            if (groups == null) throw new ArgumentNullException(nameof(groups));
            _read ??= new Dictionary<string, List<string>>();
            foreach (JournalSpread spread in groups.SelectMany(g => g.Spreads)) _read[spread.Id] = Notes(spread);
        }

        private int Fresh(JournalSpread spread)
        {
            if (!_read.TryGetValue(spread.Id, out List<string> known)) return JournalMarks.IsBlank(spread) ? 0 : 1;
            var left = new List<string>(known);
            return Notes(spread).Count(note => !left.Remove(note));
        }

        private static List<string> Notes(JournalSpread spread) => spread.Blocks
            .Concat(spread.Right ?? Array.Empty<JournalBlock>())
            .Concat(spread.Ranks?.SelectMany(r => r.Chains).Where(c => c != null) ?? Array.Empty<JournalBlock>())
            .Where(b => b.Kind == JournalBlockKind.Entry || b.Kind == JournalBlockKind.Link)
            .Select(b => b.Name + "\u0001" + b.Text + "\u0001" + b.Strong).ToList();
    }
}
