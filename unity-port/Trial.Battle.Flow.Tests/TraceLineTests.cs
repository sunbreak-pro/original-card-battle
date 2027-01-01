using System;
using System.Collections.Generic;
using System.Linq;
using Depiction;
using NUnit.Framework;

namespace Trial.Battle.Flow.Tests
{
    public class TraceLineTests
    {
        private static readonly IReadOnlyList<(string Id, StageBox Box)> Tiles =
            new[] { CommandRole.Guard, CommandRole.Skill, CommandRole.Attack }
                .SelectMany(r => Enumerable.Range(0, 4).Select(i => (r.ToString()[0].ToString() + i, CommandLayout.Seat(CommandSeats.Home(r, i))))).ToList();

        private float _now;

        private static TraceLine New(Func<IReadOnlyList<string>, string, string> refusal = null) => new TraceLine(Tiles, refusal ?? ((l, id) => ""));

        private static (float X, float Y) Mid(string id)
        {
            StageBox b = Tiles.First(t => t.Id == id).Box;
            return (b.X + b.W / 2f, b.Y + b.H / 2f);
        }

        /// <summary>A hand's stroke: slow at both ends, fast between, a few ms a sample.</summary>
        private void Stroke(TraceLine line, (float X, float Y) from, (float X, float Y) to, float ms = 260f)
        {
            for (float t = 8f; t <= ms; t += 8f)
            {
                float u = t / ms, e = u * u * (3f - 2f * u);
                line.Move(from.X + (to.X - from.X) * e, from.Y + (to.Y - from.Y) * e, _now += 8f);
            }
        }

        private void Rest(TraceLine line, float ms)
        {
            for (float t = 0f; t < ms; t += 16f) line.Due(_now += 16f);
        }

        private TraceLine Trace(TraceLine line, params string[] ids)
        {
            line.Move(Mid(ids[0]).X, Mid(ids[0]).Y, _now += 8f);
            for (int i = 1; i < ids.Length; i++) Stroke(line, Mid(ids[i - 1]), Mid(ids[i]));
            line.Release(_now += 8f);
            return line;
        }

        [Test]
        public void EveryPairOfButtons_TracedStraight_JoinsThoseTwoAlone()
        {
            foreach (var a in Tiles)
                foreach (var b in Tiles)
                {
                    if (a.Id == b.Id) continue;
                    _now = 0f;
                    Assert.That(Trace(New(), a.Id, b.Id).Line, Is.EqualTo(new[] { a.Id, b.Id }));
                }
        }

        [Test]
        public void ThreeInOneLine_TheMiddleOneTurnedOn_AllJoin()
        {
            Assert.That(Trace(New(), "G0", "S0", "A3").Line, Is.EqualTo(new[] { "G0", "S0", "A3" }));
        }

        [Test]
        public void AMomentOnAJoinedButton_TakesItAndTheLaterOnesBack_APassDoesNot()
        {
            TraceLine line = New();
            string cut = null;
            line.Cut += id => cut = id;
            line.Move(Mid("G0").X, Mid("G0").Y, _now += 8f);
            Stroke(line, Mid("G0"), Mid("S0"));
            Stroke(line, Mid("S0"), Mid("A0"));
            Rest(line, TraceLine.RestMs + 20f);
            Assert.That(line.Line.Count, Is.EqualTo(3));
            Stroke(line, Mid("A0"), Mid("S0"));
            Assert.That(line.Undoing, Is.EqualTo("S0"));
            Assert.That(line.Line.Count, Is.EqualTo(3), "not at once");
            Rest(line, TraceLine.UndoMs + 20f);
            Assert.That(cut, Is.EqualTo("S0"));
            Assert.That(line.Line, Is.EqualTo(new[] { "G0" }));
        }

        [Test]
        public void AButtonThatCannotFollow_SaysWhyAndStaysOut()
        {
            TraceLine line = New((l, id) => id == "A0" ? "届かない" : "");
            string why = null;
            line.Refused += (id, text) => why = id + text;
            Trace(line, "G0", "A0");
            Assert.That(line.Line, Is.EqualTo(new[] { "G0" }));
            Assert.That(why, Is.EqualTo("A0届かない"));
        }

        [Test]
        public void ALineThatWaits_GoesOnFromAJoinedButton()
        {
            TraceLine line = Trace(New(), "G0", "S0", "A0");
            line.Resume("S0", Mid("S0").X, Mid("S0").Y);
            Assert.That(line.Line, Is.EqualTo(new[] { "G0", "S0" }));
            Stroke(line, Mid("S0"), Mid("A3"));
            line.Release(_now += 8f);
            Assert.That(line.Line, Is.EqualTo(new[] { "G0", "S0", "A3" }));
        }

        [Test]
        public void TheButtonsAndTheFoundChains_KeepClearOfEachOther()
        {
            var boxes = Tiles.Select(t => t.Box).Concat(CommandLayout.Found(CommandLayout.FoundMax)).Append(CommandLayout.EndTurn).ToList();
            for (int i = 0; i < boxes.Count; i++)
                for (int j = 0; j < i; j++)
                {
                    StageBox a = boxes[i], b = boxes[j];
                    Assert.That(a.X + a.W <= b.X || b.X + b.W <= a.X || a.Y + a.H <= b.Y || b.Y + b.H <= a.Y, Is.True, i + " over " + j);
                }
            Assert.That(boxes.All(b => b.X >= 0f && b.X + b.W <= L.W && b.Y >= CommandLayout.BoardTop - 1f && b.Y + b.H <= L.H), Is.True);
            StageBox first = CommandLayout.Seat(0), last = CommandLayout.Seat(11);
            Assert.That((first.X, first.W), Is.EqualTo((5f, 236f)).Within(.01f));
            Assert.That((last.X, last.Y + last.H / 2f), Is.EqualTo((1423f, 1013f)).Within(.01f));
        }
    }
}
