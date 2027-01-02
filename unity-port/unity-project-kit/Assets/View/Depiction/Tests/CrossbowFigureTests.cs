using System;
using System.Linq;
using NUnit.Framework;

namespace Depiction.Tests
{
    public class CrossbowFigureTests
    {
        private static readonly FoeActs Foe = EnemyActs.Of("crossbow_hunter");
        private static readonly PuppetPart[] Parts = Foe.Puppet.Parts.ToArray();

        private static ActPlayer At(ActKind kind, float ms)
        {
            var p = new ActPlayer(Foe);
            p.Start(kind);
            for (float t = 0f; t < ms; t += 5f) p.Step(5f, 5f);
            return p;
        }

        private static (SwayPoint[][] Corners, bool[] Shown) Pose(ActPlayer p, float seconds = 0f)
        {
            var moves = Parts.Select(_ => new float[8]).ToArray();
            var shown = new bool[Parts.Length];
            Foe.Puppet.Pose(p, seconds, moves, shown);
            return (Parts.Select((part, i) => Enumerable.Range(0, 4)
                .Select(c => new SwayPoint(part.X + (c % 2 + moves[i][2 * c]) * part.W, part.Y + (c / 2 + moves[i][2 * c + 1]) * part.H)).ToArray()).ToArray(), shown);
        }

        private static int Part(string picture) => Array.FindIndex(Parts, p => p.Picture == picture);

        private static float Far(SwayPoint a, SwayPoint b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

        [Test]
        public void NoPartIsEverBent_WhateverItDoes()
        {
            int cord = Part("cord");
            foreach (ActKind kind in new[] { ActKind.Attack, ActKind.Kick, ActKind.Load, ActKind.Hit, ActKind.Fall })
                for (float ms = 0f; ms < 2600f; ms += 130f)
                {
                    (SwayPoint[][] corners, bool[] shown) = Pose(At(kind, ms));
                    for (int i = 0; i < Parts.Length; i++)
                    {
                        if (!shown[i] || Parts[i].Picture == Parts[cord].Picture) continue;
                        float wide = Far(corners[i][0], corners[i][1]), high = Far(corners[i][0], corners[i][2]);
                        Assert.That(wide * Parts[i].H, Is.EqualTo(high * Parts[i].W).Within(0.01f * wide * Parts[i].H), kind + " " + ms + " " + Parts[i].Picture);
                    }
                }
        }

        [Test]
        public void TheBoltLeavesWithTheShot_AndTheNextTurnLaysAnother()
        {
            int bolt = Part("bolt"), held = Array.FindLastIndex(Parts, p => p.Picture == "bolt");
            ActPlayer p = At(ActKind.Attack, 300f);
            Assert.That(Pose(p).Shown[bolt], Is.True);
            Assert.That(p.Empty, Is.False);
            for (float t = 0f; t < 60f; t += 5f) p.Step(5f, 5f);
            Assert.That(Pose(p).Shown[bolt], Is.False);
            p.SendHome(200f);
            for (float t = 0f; t < 400f; t += 5f) p.Step(5f, 5f);
            Assert.That(p.Kind, Is.EqualTo(ActKind.Rest));
            Assert.That((p.Empty, Pose(p).Shown[bolt]), Is.EqualTo((true, false)), "it waits with an empty crossbow");

            p.Start(ActKind.Load);
            for (float t = 0f; t < 1400f; t += 5f) p.Step(5f, 5f);
            Assert.That((p.Empty, Pose(p).Shown[bolt], Pose(p).Shown[held]), Is.EqualTo((true, false, true)), "the bolt is in its hand");
            for (float t = 0f; t < 900f; t += 5f) p.Step(5f, 5f);
            Assert.That(p.Kind, Is.EqualTo(ActKind.Rest), "nothing waits for it, so it ends by itself");
            Assert.That((p.Empty, Pose(p).Shown[bolt], Pose(p).Shown[held]), Is.EqualTo((false, true, false)));
        }

        [Test]
        public void ItKneelsOnAShinDrawnFromTheSide_AndTheCrossbowStaysOnTheGround()
        {
            int shin = Part("nshin"), kneeling = Part("kshin"), stock = Part("stock");
            Assert.That(Pose(At(ActKind.Fall, 200f)).Shown[shin], Is.True);
            (SwayPoint[][] corners, bool[] shown) = Pose(At(ActKind.Fall, 2500f));
            Assert.That((shown[shin], shown[kneeling]), Is.EqualTo((false, true)));
            Assert.That(corners[stock].Max(c => c.Y), Is.InRange(1400f, 1530f));
        }
    }
}
