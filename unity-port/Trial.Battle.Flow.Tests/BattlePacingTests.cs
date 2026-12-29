// dotnet-only: the Trial battle's slower stance / guard / move lengths and quicker blows (BattlePacing) and the opt-in
// EffectSwitches.SetLength they ride on. The catalog itself and switches that never call SetLength stay as they were.
using Depiction;
using NUnit.Framework;

namespace Trial.Battle.Flow.Tests
{
    public class BattlePacingTests
    {
        [Test]
        public void SwitchesThatSetNoLengthKeepTheCatalog()
        {
            var on = EffectSwitches.AllOn();
            Assert.That(on.Ms(EffectId.FloorMove), Is.EqualTo(EffectCatalog.Of(EffectId.FloorMove).Ms));
            Assert.That(on.WaitMs(EffectId.FloorMove, 3), Is.EqualTo(EffectCatalog.Of(EffectId.FloorMove).TotalMs(3)));
            Assert.That(on.WaitMs(EffectId.FloorMove, 0), Is.EqualTo(0f));
        }

        [Test]
        public void ASetLengthIsStillZeroWhenSwitchedOff()
        {
            var s = EffectSwitches.AllOn().SetLength(EffectId.GuardGain, 500f);
            s.Set(EffectId.GuardGain, false);
            Assert.That(s.Ms(EffectId.GuardGain), Is.EqualTo(0f));
            Assert.That(s.WaitMs(EffectId.GuardGain), Is.EqualTo(0f));
        }

        [Test]
        public void ANegativeLengthIsRefused()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => EffectSwitches.AllOn().SetLength(EffectId.GuardGain, -1f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => EffectSwitches.AllOn().SetLength(EffectId.GuardGain, 1f, float.NaN));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void TheWalkIsTwoToFourTenthsSlowerForOneToThreeCells(int cells)
        {
            float slower = BattlePacing.Switches().WaitMs(EffectId.FloorMove, cells) - EffectSwitches.AllOn().WaitMs(EffectId.FloorMove, cells);
            Assert.That(slower, Is.InRange(200f, 400f));
        }

        [TestCase(EffectId.GuardGain)]
        [TestCase(EffectId.GuardBlock)]
        [TestCase(EffectId.GuardBreak)]
        [TestCase(EffectId.StanceCue)]
        [TestCase(EffectId.StanceGlow)]
        public void StanceAndGuardAreTwoToFourTenthsSlower(EffectId id)
        {
            float slower = BattlePacing.Switches().Ms(id) - EffectSwitches.AllOn().Ms(id);
            Assert.That(slower, Is.InRange(200f, 400f));
        }

        [Test]
        public void ABlowLandsSoonerThanTheCatalogs_WithTheBladeOnTheLight()
        {
            EffectSwitches paced = BattlePacing.Switches(), catalog = EffectSwitches.AllOn();
            Assert.That(BattlePacing.BladeMeetsMs(paced), Is.EqualTo(paced.Ms(EffectId.AttackLunge) + paced.Ms(EffectId.StrikeShape)));
            Assert.That(BattlePacing.BladeMeetsMs(paced), Is.InRange(200f, 250f), "short, with the wind-up still to be seen");
            foreach (EffectId id in new[] { EffectId.EnemyMotion, EffectId.EnemyLunge, EffectId.StrikeShape, EffectId.TargetRecoil, EffectId.HpDrain })
                Assert.That(paced.Ms(id), Is.LessThan(catalog.Ms(id)), id.ToString());
        }

        [Test]
        public void TheFreezeHoldsNoFlow_AndTheRecoilIsOverBeforeTheHpHasDropped()
        {
            EffectSwitches paced = BattlePacing.Switches();
            Assert.That(paced.WaitMs(EffectId.HitStop) + paced.WaitMs(EffectId.HitStopStrong), Is.EqualTo(0f));
            Assert.That(BattlePacing.FreezeMs(false, paced) + paced.Ms(EffectId.TargetRecoil), Is.LessThan(paced.Ms(EffectId.HpDrain)));
            Assert.That(BattlePacing.FreezeMs(true, paced), Is.GreaterThan(BattlePacing.FreezeMs(false, paced)));
            paced.Set(EffectId.HitStop, false);
            Assert.That(BattlePacing.FreezeMs(false, paced), Is.EqualTo(0f));
        }

        [Test]
        public void ABlowThroughGuard_TakesTheHpWhileTheShieldBreaks_OnlyInTheTrial()
        {
            var ev = new DepictionEvent
            {
                Kind = DepictionEventKind.EnemyAction,
                Cues = new System.Collections.Generic.List<Cue>
                {
                    new Cue { Kind = CueKind.GuardBlock, Target = UnitSide.Player, Amount = 3, GuardAfter = 0 },
                    new Cue { Kind = CueKind.Hit, Target = UnitSide.Player, Amount = 9, HpAfter = 41 },
                },
            };
            EffectSwitches paced = BattlePacing.Switches(), catalog = EffectSwitches.AllOn();
            float after = paced.WaitMs(EffectId.OmenSpend) + paced.WaitMs(EffectId.EnemyReturn);
            Assert.That(EffectPlan.BlockingMs(ev, paced), Is.EqualTo(paced.WaitMs(EffectId.HpDrain) + after));
            Assert.That(EffectPlan.BlockingMs(ev, catalog), Is.EqualTo(catalog.WaitMs(EffectId.GuardBlock) + catalog.WaitMs(EffectId.HpDrain) + after));
            ev.Cues.RemoveAt(1);
            Assert.That(EffectPlan.BlockingMs(ev, paced), Is.EqualTo(paced.WaitMs(EffectId.GuardBlock)), "a Guard that takes it all is waited for");
        }

        private static readonly EffectId[] OwnLengths =
        {
            EffectId.FloorMove, EffectId.AttackLunge, EffectId.EnemyMotion, EffectId.EnemyLunge, EffectId.StrikeShape, EffectId.HitStop, EffectId.HitStopStrong,
            EffectId.TargetRecoil, EffectId.HpDrain, EffectId.GuardGain, EffectId.GuardBlock, EffectId.GuardBreak, EffectId.StanceCue, EffectId.StanceGlow,
        };

        [Test]
        public void EverythingElseKeepsTheCatalog()
        {
            var paced = BattlePacing.Switches();
            foreach (EffectSpec spec in EffectCatalog.All)
            {
                if (System.Array.IndexOf(OwnLengths, spec.Id) >= 0) continue;
                Assert.That(paced.Ms(spec.Id), Is.EqualTo(spec.Ms), spec.Id.ToString());
                Assert.That(paced.StaggerMs(spec.Id), Is.EqualTo(spec.StaggerMs), spec.Id.ToString());
            }
        }

        [Test]
        public void TheTrialsTurnStart_PlaysItsRowsEndToEnd_WhileTheCatalogsSwitchesPlayThemTogether()
        {
            // #832: the turn start's rows (§5.1) play together only on the old Depiction view.
            Assert.That(BattlePacing.Switches().TurnStartEndToEnd, Is.True);
            Assert.That(EffectSwitches.AllOn().TurnStartEndToEnd, Is.False);
            var ev = new DepictionEvent
            {
                Kind = DepictionEventKind.TurnStart,
                Cues = new System.Collections.Generic.List<Cue>
                {
                    new Cue { Kind = CueKind.StaminaChange, Target = UnitSide.Player, Amount = 3, StaminaAfter = 3, StaminaMax = 10 },
                    new Cue { Kind = CueKind.GuardGain, Target = UnitSide.Player, Amount = 3, GuardAfter = 3 },
                },
            };
            var paced = BattlePacing.Switches();
            float endToEnd = paced.WaitMs(EffectId.TurnBanner) + paced.WaitMs(EffectId.StaminaRecover, 3) + paced.WaitMs(EffectId.GuardGain);
            Assert.That(EffectPlan.BlockingMs(ev, paced), Is.EqualTo(endToEnd));
            Assert.That(EffectPlan.StepsOf(ev).TrueForAll(s => !EffectPlan.Leads(s, paced) && !EffectPlan.Joins(s, paced)), Is.True);
        }

        [Test]
        public void TheStanceCardFliesSlowerAndStillRestsInItsSlot()
        {
            Assert.That(L.StanceFlyMs - 300f, Is.InRange(200f, 400f));
            Assert.That(BattlePacing.StanceExileDelayMs - L.StanceFlyMs, Is.EqualTo(EffectCatalog.CardToExileDelayMs - 300f));
        }

        [Test]
        public void OnlyTheGuardRingAndTheStanceCrestMarkSlower()
        {
            float catalog = EffectCatalog.Of(EffectId.GrammarMark).Ms;
            Assert.That(BattlePacing.MarkMs(null, catalog), Is.EqualTo(catalog));
            Assert.That(BattlePacing.MarkMs(FxSystem.Form, 0f), Is.EqualTo(0f), "a switched-off mark stays 0");
            foreach (FxSystem fx in System.Enum.GetValues(typeof(FxSystem)))
            {
                FxForm? form;
                try { form = EffectGrammar.FormOf(fx); }
                catch (System.Exception) { form = null; }
                float expected = form == FxForm.Ring || form == FxForm.Crest ? BattlePacing.GuardStanceMarkMs : catalog;
                Assert.That(BattlePacing.MarkMs(fx, catalog), Is.EqualTo(expected), fx.ToString());
            }
        }
    }
}
