using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Trial.Script.Tests
{
    /// <summary>
    /// The first-use glyph queue (#795): how many pairs a frame draws, in what order, and that every pair of every job is
    /// drawn exactly once.
    /// </summary>
    public class GlyphWarmTests
    {
        private static readonly string[] TwoFaces = { "Body-400", "Display-700" };

        // Runs the queue dry the way TrialBoot does (one Next a frame), with a face that remembers what it was given.
        private static List<IReadOnlyList<WarmPart>> Drain(GlyphWarmQueue q, HashSet<(string, int)> drawn = null, int frames = 10000)
        {
            var batches = new List<IReadOnlyList<WarmPart>>();
            while (!q.Idle && frames-- > 0)
            {
                IReadOnlyList<WarmPart> parts = q.Next();
                batches.Add(parts);
                if (drawn == null) continue;
                foreach (WarmPart p in parts)
                    foreach (char c in p.Chars)
                        Assert.That(drawn.Add((p.Face, c)), Is.True, $"{p.Face} '{c}' was handed out twice");
            }
            Assert.That(q.Idle, Is.True, "the queue ran dry");
            return batches;
        }

        private static int Pairs(IReadOnlyList<WarmPart> parts) => parts.Sum(p => p.Chars.Length);

        // ------------------------------------------------------------------ characters and faces

        [Test]
        public void CodePoints_AreDistinct_InTheOrderTheyFirstAppear()
        {
            int[] cps = GlyphWarm.CodePoints(new[] { "所持カード", "カード 12 種", null, "" });
            Assert.That(new string(cps.Select(c => (char)c).ToArray()), Is.EqualTo("所持カード 12種"));
        }

        [Test]
        public void CodePoints_LeaveOutControlsAndSurrogates_AndKeepSpaces()
        {
            string bom = ((char)0xFEFF).ToString();
            int[] cps = GlyphWarm.CodePoints(new[] { "a\nb\tc\r\u0085" + bom, "\U0001F600", "　 " });
            Assert.That(new string(cps.Select(c => (char)c).ToArray()), Is.EqualTo("abc　 "));
        }

        [Test]
        public void TheMonoFaces_CarryNoCjkKanaOrFullWidth_TheOthersCarryAll()
        {
            foreach (char c in "漢あア、　Ａ")
            {
                Assert.That(GlyphWarm.Carries("Mono-600", c), Is.False, c.ToString());
                Assert.That(GlyphWarm.Carries("Body-400", c), Is.True, c.ToString());
                Assert.That(GlyphWarm.Carries("Display-800", c), Is.True, c.ToString());
            }
            foreach (char c in "A9/→×")
                Assert.That(GlyphWarm.Carries("Mono-700", c), Is.True, c.ToString());
        }

        [Test]
        public void TheFaces_AreTheEightTrialFaces_TheMostUsedFirst()
        {
            Assert.That(GlyphWarm.Faces, Is.Unique);
            Assert.That(GlyphWarm.Faces.Count, Is.EqualTo(8));
            Assert.That(GlyphWarm.Faces[0], Is.EqualTo("Body-400"));
            Assert.That(GlyphWarm.CardFaces, Is.SubsetOf(GlyphWarm.Faces));
        }

        [Test]
        public void TheSigns_HoldTheDigitsAndPrintableAscii()
        {
            for (char c = ' '; c <= '~'; c++) Assert.That(GlyphWarm.Signs, Does.Contain(c.ToString()));
            foreach (char c in "／％−×→")
                Assert.That(GlyphWarm.Signs, Does.Contain(c.ToString()));
        }

        // ------------------------------------------------------------------ the frame's share

        [Test]
        public void NoBatch_HoldsMoreThanTheFramesShare()
        {
            var q = new GlyphWarmQueue(GlyphWarm.PairsPerFrame);
            q.Put("a", GlyphWarm.Faces, () => new[] { "所持カードを開くと、札の名前と説明文が並ぶ。", "0123456789" });
            q.Put("b", GlyphWarm.CardFaces, () => new[] { "手記の用語の頁" });
            List<IReadOnlyList<WarmPart>> batches = Drain(q);
            Assert.That(batches.All(b => Pairs(b) <= GlyphWarm.PairsPerFrame), Is.True);
            Assert.That(batches.Take(batches.Count - 1).All(b => Pairs(b) == GlyphWarm.PairsPerFrame), Is.True,
                "every batch but the last is full");
        }

        [Test]
        public void EveryPair_IsDrawnOnce_AcrossJobs()
        {
            var q = new GlyphWarmQueue(3);
            q.Put("a", TwoFaces, () => new[] { "abc" });
            q.Put("b", TwoFaces, () => new[] { "bcd" });
            q.Put("mono", new[] { "Mono-600" }, () => new[] { "1漢2" });
            var drawn = new HashSet<(string, int)>();
            Drain(q, drawn);
            var expected = new HashSet<(string, int)>();
            foreach (string f in TwoFaces) foreach (char c in "abcd") expected.Add((f, c));
            expected.Add(("Mono-600", '1'));
            expected.Add(("Mono-600", '2'));
            Assert.That(drawn, Is.EquivalentTo(expected), "漢 is left to the body face behind the mono face");
        }

        [Test]
        public void TheOrder_IsJobThenFaceThenFirstAppearance_OnePartPerFace()
        {
            var q = new GlyphWarmQueue(3);
            q.Put("a", TwoFaces, () => new[] { "ab" });
            q.Put("b", TwoFaces, () => new[] { "c" });
            List<IReadOnlyList<WarmPart>> batches = Drain(q);
            Assert.That(batches.Select(b => string.Join(" ", b)), Is.EqualTo(new[]
            {
                "Body-400:ab Display-700:a",
                "Display-700:bc Body-400:c",
            }));
        }

        [Test]
        public void TheMainFacesOfEveryJob_AreDrawnBeforeTheOtherFaces()
        {
            var q = new GlyphWarmQueue(2);
            q.Put("a", new[] { "Display-400", "Mono-600", "Body-400" }, () => new[] { "ab" });
            q.Put("b", new[] { "Display-800", "Display-700" }, () => new[] { "c" });
            List<IReadOnlyList<WarmPart>> batches = Drain(q);
            Assert.That(batches.Select(b => string.Join(" ", b)), Is.EqualTo(new[]
            {
                "Body-400:ab",
                "Display-700:c Mono-600:a",
                "Mono-600:b Display-800:c",
                "Display-400:ab",
            }));
            Assert.That(GlyphWarm.TierOf("Body-700"), Is.EqualTo(0));
            Assert.That(GlyphWarm.TierOf("Mono-700"), Is.EqualTo(1));
            Assert.That(GlyphWarm.TierOf("Display-400"), Is.EqualTo(2));
            Assert.That(GlyphWarm.TierOf("Other-100"), Is.EqualTo(GlyphWarm.Tiers.Count));
            Assert.That(GlyphWarm.Tiers.SelectMany(t => t), Is.EquivalentTo(GlyphWarm.Faces), "every face is in one tier");
        }

        [Test]
        public void WhatAFaceHolds_IsSkipped_AndDoesNotSpendTheShare()
        {
            var held = new HashSet<(string, int)> { ("Body-400", 'a'), ("Body-400", 'b') };
            var q = new GlyphWarmQueue(2, (face, cp) => held.Contains((face, cp)));
            q.Put("a", new[] { "Body-400" }, () => new[] { "abcd" });
            Assert.That(q.Next().Select(p => p.ToString()), Is.EqualTo(new[] { "Body-400:cd" }));
            Assert.That(q.Idle, Is.True);
        }

        [Test]
        public void ABatch_StopsLooking_AtTheScanLimit()
        {
            var q = new GlyphWarmQueue(2, (face, cp) => cp != 'z', scanPerFrame: 4);
            q.Put("a", new[] { "Body-400" }, () => new[] { "abcdefz" });
            Assert.That(q.Next(), Is.Empty, "four held characters looked at, none drawn");
            Assert.That(q.Idle, Is.False);
            Assert.That(q.Next().Select(p => p.ToString()), Is.EqualTo(new[] { "Body-400:z" }));
            Assert.That(q.Idle, Is.True);
        }

        [Test]
        public void Remaining_CountsThePairsLeft_AndFramesForDividesByTheShare()
        {
            var q = new GlyphWarmQueue(4);
            q.Put("a", new[] { "Body-400", "Mono-400" }, () => new[] { "ab漢" });
            Assert.That(q.Remaining("a"), Is.EqualTo(5), "three in the body face, two in the mono face");
            q.Next();
            Assert.That(q.Remaining("a"), Is.EqualTo(1));
            Assert.That(q.Remaining("none"), Is.EqualTo(0));
            Assert.That(GlyphWarm.FramesFor(5, 4), Is.EqualTo(2));
            Assert.That(GlyphWarm.FramesFor(8, 4), Is.EqualTo(2));
            Assert.That(GlyphWarm.FramesFor(0, 4), Is.EqualTo(0));
            Assert.That(GlyphWarm.FramesFor(17), Is.EqualTo((17 + GlyphWarm.PairsPerFrame - 1) / GlyphWarm.PairsPerFrame));
        }

        // ------------------------------------------------------------------ jobs

        [Test]
        public void ASource_IsReadWhenTheQueueReachesIt()
        {
            int reads = 0;
            var q = new GlyphWarmQueue(1);
            q.Put("first", new[] { "Body-400" }, () => new[] { "a" });
            q.Put("second", new[] { "Body-400" }, () => { reads++; return new[] { "b" }; });
            q.Next();
            Assert.That(reads, Is.EqualTo(0));
            q.Next();
            Assert.That(reads, Is.EqualTo(1));
        }

        [Test]
        public void ASourceThatThrows_IsDropped_AndTheOthersGoOn()
        {
            var failed = new List<string>();
            var q = new GlyphWarmQueue(8) { Failed = (key, e) => failed.Add(key + ": " + e.Message) };
            q.Put("bad", null, () => throw new InvalidOperationException("no life"));
            q.Put("good", new[] { "Body-400" }, () => new[] { "ok" });
            Assert.That(q.Next().Select(p => p.ToString()), Is.EqualTo(new[] { "Body-400:ok" }));
            Assert.That(failed, Is.EqualTo(new[] { "bad: no life" }));
            Assert.That(q.Idle, Is.True);
        }

        [Test]
        public void Order_PutsTheNamedJobsFirst_TheRestKeepTheirOrder()
        {
            var q = new GlyphWarmQueue(1);
            foreach (string k in new[] { "a", "b", "c", "d" }) q.Put(k, null, () => new[] { k });
            q.Order(new[] { "c", "x", "a", "c" });
            Assert.That(q.Keys, Is.EqualTo(new[] { "c", "a", "b", "d" }));
        }

        [Test]
        public void PuttingAKeyAgain_StartsItOverInItsPlace_WithoutDrawingAPairTwice()
        {
            var q = new GlyphWarmQueue(2);
            q.Put("life", new[] { "Body-400" }, () => new[] { "abc" });
            q.Put("other", new[] { "Body-400" }, () => new[] { "x" });
            Assert.That(q.Next().Select(p => p.ToString()), Is.EqualTo(new[] { "Body-400:ab" }));
            q.Put("life", new[] { "Body-400" }, () => new[] { "abcd" });
            Assert.That(q.Keys, Is.EqualTo(new[] { "life", "other" }));
            var drawn = new HashSet<(string, int)>();
            Drain(q, drawn);
            Assert.That(drawn.Select(d => (char)d.Item2), Is.EquivalentTo("cdx"));
        }

        // ------------------------------------------------------------------ the order by screen

        private static readonly string[] Screens = { "", "title", "hall", "departure", "explore", "battle", "ending" };

        private static readonly string[] AllJobs =
        {
            GlyphJobs.Title, GlyphJobs.Signs, GlyphJobs.Words, GlyphJobs.Cards, GlyphJobs.Enemies, GlyphJobs.Items,
            GlyphJobs.Dungeon, GlyphJobs.Lineage, GlyphJobs.Explore, GlyphJobs.Journal,
        };

        [Test]
        public void EveryScreensOrder_NamesKnownJobsOnce_WithTheSignsAndTheWords()
        {
            foreach (string screen in Screens)
            {
                IReadOnlyList<string> order = GlyphWarm.OrderFor(screen);
                Assert.That(order, Is.Unique, screen);
                Assert.That(order, Is.SubsetOf(AllJobs), screen);
                Assert.That(order, Does.Contain(GlyphJobs.Signs).And.Contain(GlyphJobs.Words), screen);
            }
        }

        [Test]
        public void WhatTheNextScreenShows_ComesFirst()
        {
            Assert.That(GlyphWarm.OrderFor("")[0], Is.EqualTo(GlyphJobs.Title), "the boot mounts the title");
            Assert.That(GlyphWarm.OrderFor("title")[0], Is.EqualTo(GlyphJobs.Title));
            Assert.That(GlyphWarm.OrderFor("explore").Take(2), Is.EqualTo(new[] { GlyphJobs.Explore, GlyphJobs.Journal }),
                "the map's own later states, then the journal over it");
            Assert.That(GlyphWarm.OrderFor("explore").IndexOf(GlyphJobs.Cards),
                Is.LessThan(GlyphWarm.OrderFor("explore").IndexOf(GlyphJobs.Items)), "the owned cards open over the map");
            Assert.That(GlyphWarm.OrderFor("hall")[0], Is.EqualTo(GlyphJobs.Lineage));
            Assert.That(GlyphWarm.OrderFor("departure")[0], Is.EqualTo(GlyphJobs.Cards));
            Assert.That(GlyphWarm.OrderFor("battle")[0], Is.EqualTo(GlyphJobs.Journal));
        }

        [Test]
        public void OrderingAQueueByScreen_PutsThatOrderFirst()
        {
            var q = new GlyphWarmQueue(1);
            foreach (string k in AllJobs) q.Put(k, null, () => new[] { k });
            q.Order(GlyphWarm.OrderFor("departure"));
            Assert.That(q.Keys.Take(GlyphWarm.OrderFor("departure").Count), Is.EqualTo(GlyphWarm.OrderFor("departure")));
        }
    }

    internal static class ReadOnlyListExtensions
    {
        public static int IndexOf(this IReadOnlyList<string> list, string value)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] == value) return i;
            return -1;
        }
    }
}
