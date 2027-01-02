// The end of a life of techniques: its timetable, and the one press that leaves it (battle-visual-v1 §5.19).
using System.Collections.Generic;
using System.Linq;
using BattleCore;
using Depiction;
using Depiction.Bridge;
using NUnit.Framework;
using Trial.Battle.Flow.Tests.Fakes;

namespace Trial.Battle.Flow.Tests
{
    public sealed class FallShowTests
    {
        private static Rig Lost(List<string> said, bool light = false, BattleSettings settings = null, string again = null)
        {
            var rig = new Rig(Rig.Launch(Enemies.PolearmWarpedId, BattleLaunch.DefaultSeed, 6, startHp: 1, startGap: 0), settings: settings);
            rig.Ctx.Fall = new FallTold
            {
                Lines = () => { said.Add("lines"); return new[] { "a", "b" }; },
                Button = "再び夢の中へ", Light = light, Again = () => again,
                Hush = () => said.Add("hush"), Mourn = () => said.Add("mourn"),
            };
            rig.Start();
            Assert.That(rig.RunUntil(() =>
            {
                if (rig.Player.State == BattlePlayerState.Idle) rig.Input(() => rig.Player.RequestEndTurn());
                return rig.Hud.Fell != null;
            }), Is.True);
            return rig;
        }

        [Test]
        public void ALossWithWords_ShowsNoPaper_AndWaitsForOnePress()
        {
            var said = new List<string>();
            Rig rig = Lost(said);
            Assert.That(rig.Field.Falls.Any(f => f.Side == UnitSide.Player), Is.True);
            Assert.That(said, Is.EqualTo(new[] { "hush", "lines" }));
            rig.Run(60_000);
            Assert.That(said, Is.EqualTo(new[] { "hush", "lines", "mourn" }));
            Assert.That(rig.Audio.Plays.Count(p => p.Name == FallShow.OverSound), Is.EqualTo(1));
            Assert.That(rig.Audio.Plays.Count(p => p.Name == FallShow.ComeSound), Is.EqualTo(1));
            Assert.That(rig.Audio.Plays.Any(p => p.Name == "sfx_fall"), Is.False, "the fire's own sound takes its place");
            Assert.That((rig.Finished, rig.Hud.Result, rig.Hud.LossWords.Count), Is.EqualTo((0, (ResultInfo)null, 0)));
            rig.Input(() => rig.Hud.FallButton());
            rig.Input(() => rig.Hud.FallButton());
            Assert.That(rig.Finished, Is.EqualTo(0), "the flame swells first");
            rig.Run(FallShow.LeaveMs + 5);
            Assert.That(rig.Finished, Is.EqualTo(1));
            Assert.That(rig.Audio.Plays.Count(p => p.Name == FallShow.LeaveSound), Is.EqualTo(1));
        }

        [Test]
        public void APressBeforeTheButton_Hurries_AndDoesNotLeave()
        {
            Rig rig = Lost(new List<string>());
            rig.Run(1000);
            rig.Input(() => rig.Player.SkipResult());
            Assert.That(rig.Hud.Hurried, Is.EqualTo(1));
            rig.Run(60_000);
            Assert.That(rig.Finished, Is.EqualTo(0));
        }

        [Test]
        public void AFightOfferedAgain_IsNotGivenUpByAPressBesideTheButtons()
        {
            Rig rig = Lost(new List<string>(), again: "もう一度戦う");
            rig.Run(60_000);
            rig.Input(() => rig.Player.SkipResult());
            rig.Run(FallShow.LeaveMs + 5);
            Assert.That(rig.Finished, Is.EqualTo(0));
            rig.Ctx.Fall.TookAgain = true;
            rig.Input(() => rig.Hud.FallButton());
            rig.Run(FallShow.LeaveMs + 5);
            Assert.That(rig.Finished, Is.EqualTo(1));
            Assert.That(rig.Audio.Plays.Any(p => p.Name == FallShow.LeaveSound), Is.False, "it does not lead to the dream");
        }

        [Test]
        public void APracticeLoss_HasNoSoundsOfADeath_AndShortFxLeavesAtOnce()
        {
            Rig rig = Lost(new List<string>(), light: true, settings: new BattleSettings { ShortFx = true });
            rig.Run(1000);
            rig.Input(() => rig.Player.SkipResult());
            rig.Run(5);
            Assert.That(rig.Finished, Is.EqualTo(1));
            Assert.That(rig.Audio.Plays.Any(p => p.Name == FallShow.ComeSound || p.Name == FallShow.OverSound || p.Name == FallShow.LeaveSound), Is.False);
        }

        [Test]
        public void TheFireComesWhileTheBodyFalls_ThenTheWordRises_ThenTheButton()
        {
            Assert.That((FallShow.ComeMs, BattlePacing.PlayerDownMs), Is.EqualTo((1500f, 1500f)), "both end together");
            var show = new FallShow(4, 3);
            FallLook body = show.At(700f), there = show.At(FallShow.ComeMs), word = show.At(show.WordAt), end = show.At(show.ReadyAt);
            Assert.That((body.Dark, body.Flame), Is.EqualTo((0f, 1f)), "the body falls in sight, the fire already on its way");
            Assert.That(body.FlameAt, Is.InRange(.1f, .6f));
            Assert.That(body.Edge, Is.GreaterThan(0f));
            Assert.That(there.FlameAt, Is.EqualTo(1f));
            for (float t = 200f; t <= FallShow.ComeMs; t += 50f)
                Assert.That(show.At(t).FlameScale, Is.GreaterThan(show.At(t - 50f).FlameScale - 1e-5f), "it only comes nearer");
            Assert.That((word.Edge, word.Dark, word.FlameAt), Is.EqualTo((0f, 1f, 1f)), "only the flame is left");
            Assert.That(show.Letter(0, show.WordAt), Is.EqualTo(0f));
            Assert.That((end.FlameScale, end.Button, show.Letter(3, show.ReadyAt), show.Line(2, show.ReadyAt)), Is.EqualTo((1f, 1f, 1f, 1f)));
            Assert.That(show.ReadyAt, Is.InRange(3000f, 4200f));
            Assert.That(FallShow.LeaveAt(0f), Is.EqualTo((1f, 0f, 1f, 0f)));
            Assert.That(FallShow.LeaveAt(FallShow.LeaveMs).Black, Is.EqualTo(1f), "the dream opens from the dark");
        }

        [Test]
        public void WhatStandsUnderTheWord_DoesNotOverlap()
        {
            Assert.That(FallShow.FlameFootY, Is.LessThan(FallShow.WordY));
            Assert.That(FallShow.WordY + FallShow.WordSize * 1.3f, Is.LessThan(FallShow.RuleY));
            Assert.That(FallShow.LinesY + FallShow.MostLines * FallShow.LineH, Is.LessThan(FallShow.ButtonY));
            Assert.That(FallShow.ButtonY + FallShow.ButtonH, Is.LessThan(1080f));
        }
    }
}
