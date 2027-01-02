using NUnit.Framework;

namespace Trial.Geometry.Tests
{
    public class PhrasesTests
    {
        private static string Shown(string marked) => marked.Replace("<nobr>", "[").Replace("</nobr>", "]").Replace("\u200B", "|");

        // The lines the player saw broken early: nothing but the space before a number could end a line.
        [TestCase("戦いは 4 から始まる", "[戦いは] [4 から]|[始まる]")]
        [TestCase("1 撃ごとに当たる", "[1 撃ごとに]|[当たる]")]
        [TestCase("5. 敵が動く", "[5.] [敵が]|[動く]")]
        [TestCase("入れると、縮みます。", "[入れると、]|[縮みます。]")]
        [TestCase("調べた場所を、もう一度確かめられます。", "[調べた]|[場所を、]|[もう一度確かめられます。]")]
        [TestCase("持っていける技が7個になる", "[持っていける]|[技が]|[7個になる]")]
        [TestCase("3 回（合計 12）", "[3 回]|[（合計 12）]")]
        [TestCase("一つ\n二つ", "[一つ]\n[二つ]")]
        public void EveryJointBetweenTwoPhrases_CanEndALine(string text, string marked) =>
            Assert.That(Shown(Phrases.Mark(text)), Is.EqualTo(marked));

        [Test]
        public void TheJointAddsNoLetterSpacing() =>
            Assert.That(Phrases.Mark("技と記憶", .04f), Is.EqualTo("<nobr>技と</nobr><cspace=-0.04em>\u200B</cspace><nobr>記憶</nobr>"));

        [Test]
        public void TextWithTags_StaysAsItIs() => Assert.That(Phrases.Mark("<b>技</b>と記憶"), Is.EqualTo("<b>技</b>と記憶"));
    }
}
