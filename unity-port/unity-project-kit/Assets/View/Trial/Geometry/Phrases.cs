// word-break: auto-phrase (kit.md §4.9): a heuristic bunsetsu split. Chrome uses a phrase model, so the breaks can
// differ from its segmenter; look at the screens.
using System.Globalization;
using System.Text;

namespace Trial.Geometry
{
    public static class Phrases
    {
        /// <summary>Phrases longer than this stay breakable (an unbreakable run would overflow).</summary>
        private const int MaxPhraseLength = 12;

        private const string Joint = "\u200B";

        private const string Particles = "はがをにでとのへもや";
        private const string BreakAfter = "、。，．！？!?」』）)】〕》〉";
        private const string BreakBefore = "「『（(【〔《〈";

        public static bool IsHiragana(char c) => c >= 'ぁ' && c <= 'ゟ';
        public static bool IsKatakana(char c) => (c >= '゠' && c <= 'ヿ') || (c >= 'ㇰ' && c <= 'ㇿ');
        public static bool IsKanji(char c) => (c >= '一' && c <= '鿿') || (c >= '㐀' && c <= '䶿') || c == '々' || c == '〆' || c == 'ヶ';

        /// <summary>Whether a phrase ends between a and b (the auto-phrase heuristic).</summary>
        public static bool Break(char a, char b)
        {
            if (char.IsWhiteSpace(a) || char.IsWhiteSpace(b)) return true;
            if (BreakBefore.IndexOf(a) >= 0) return false;                     // an opening bracket never ends a line
            if (BreakAfter.IndexOf(a) >= 0) return BreakAfter.IndexOf(b) < 0; // keep 。」 together
            if (BreakBefore.IndexOf(b) >= 0) return true;
            if (BreakAfter.IndexOf(b) >= 0 || b == 'ー' || b == '〜' || b == '…') return false;
            bool aHira = IsHiragana(a), bHira = IsHiragana(b);
            if (aHira && Particles.IndexOf(a) >= 0 && !bHira) return true;      // 技と|記憶は|次の|生へ
            if (aHira && !bHira && (IsKanji(b) || IsKatakana(b) || char.IsLetterOrDigit(b))) return true; // 変わる|記憶
            if (!aHira && !IsKanji(a) && !IsKatakana(a) && !char.IsDigit(a) && IsKanji(b)) return true; // 7個 stays whole
            return false;
        }

        /// <summary>
        /// Every phrase of 2..MaxPhraseLength characters in &lt;nobr&gt; (TMP rich text must be on), with a zero-width space
        /// between two phrases: TMP remembers no place to break while &lt;nobr&gt; is open, the phrase's last character
        /// included, so without it a line ends only where a space or a lone character stands. Text that already has tags is
        /// returned unchanged.
        /// </summary>
        /// <param name="letterSpacingEm">The label's letter-spacing, which TMP would add after the zero-width space too.</param>
        public static string Mark(string text, float letterSpacingEm = 0f)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('<') >= 0) return text ?? "";
            string joint = letterSpacingEm == 0f ? Joint : "<cspace=" + (-letterSpacingEm).ToString("0.####", CultureInfo.InvariantCulture) + "em>" + Joint + "</cspace>";
            var sb = new StringBuilder(text.Length * 2);
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                bool end = i == text.Length - 1 || text[i] == '\n' || text[i + 1] == '\n' || Break(text[i], text[i + 1]) && !InCount(text, i) && !InWord(text, i);
                if (!end) continue;
                Append(sb, text, start, i + 1);
                start = i + 1;
                if (start < text.Length && !char.IsWhiteSpace(text[i]) && !char.IsWhiteSpace(text[start])) sb.Append(joint);
            }
            if (start < text.Length) Append(sb, text, start, text.Length);
            return sb.ToString();
        }

        /// <summary>After text[i] stands the space between a number and its counter or the word it is the number of, or what follows that space: 「1 つ」 and 「合計 12」 stay on one line.</summary>
        private static bool InCount(string text, int i) =>
            Counted(text, text[i] == ' ' ? i : i + 1) || (text[i] == ' ' ? i > 0 && char.IsDigit(text[i - 1]) && !char.IsWhiteSpace(text[i + 1])
            : char.IsDigit(text[i]) && text[i + 1] == ' ' && i + 2 < text.Length && !char.IsWhiteSpace(text[i + 2]));

        /// <summary>A space between a word and its number. After kana a phrase ends there, as in 「戦いは 4 から」.</summary>
        private static bool Counted(string text, int space) =>
            space > 0 && space + 1 < text.Length && text[space] == ' ' && char.IsDigit(text[space + 1]) && char.IsLetter(text[space - 1]) && !IsHiragana(text[space - 1]);

        /// <summary>Words the kana before a kanji would cut in two.</summary>
        private static readonly string[] Whole = { "もう一度", "読み解" };

        private static bool InWord(string text, int i)
        {
            foreach (string word in Whole)
            {
                int at = text.LastIndexOf(word, System.Math.Min(text.Length - 1, i + word.Length - 1), System.StringComparison.Ordinal);
                if (at >= 0 && at <= i && i < at + word.Length - 1) return true;
            }
            return false;
        }

        private static void Append(StringBuilder sb, string text, int from, int to)
        {
            int len = to - from;
            bool wrap = len >= 2 && len <= MaxPhraseLength && text.IndexOf('\n', from, len) < 0;
            if (wrap) sb.Append("<nobr>");
            sb.Append(text, from, len);
            if (wrap) sb.Append("</nobr>");
        }
    }
}
