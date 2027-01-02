// 「技一覧」, the page where the 流派 and the twelve techniques are chosen (command_battle_v1 §5.2.1): opened from the header at the base, on
// the map and in the dream, and never put before a fight by itself (Koudai-san, 2027-01-02). A choice made on the road
// holds from the next fight on.
using Depiction.Bridge;
using Exploration.Bridge;
using InheritanceCore;
using Trial.Bridge;
using Trial.Explore;
using Trial.Kit;
using Trial.Meta;
using Saves = Trial.Bridge.Save;

namespace Trial.Boot
{
    public sealed partial class Main
    {
        /// <summary>What the next life sets out with, as the settings keep it.</summary>
        private TechniquePrep PrepAtBase(LifeStart lifeStart) => CommandGrowth.PrepFor(Trial.Bridge.Life.RecordOf(lifeStart),
            _settings.Lineage == TrialSettings.CardBattles ? TrialSettings.DefaultLineage : _settings.Lineage, _settings.Seats, _settings.SeatSets);

        private void Keep(TechniquePrep prep)
        {
            _settings.Lineage = prep.Lineage;
            _settings.Seats = prep.Kept;
            _settings.SeatSets = prep.SetsInUse;
            Saves.WriteSettings(_store, _settings);
        }

        private void KeepOrder(ListOrderKind order)
        {
            _settings.Order = order;
            Saves.WriteSettings(_store, _settings);
        }

        private void ToTechniquesAtBase(PrepGoal goal = PrepGoal.Explore)
        {
            if (Stale) return;
            CloseOverlay(refresh: false);
            _screen = "departure";
            LifeStart lifeStart = Inheritance.StartLife(Save.Lineage);
            TechniquePrep prep = PrepAtBase(lifeStart);
            Show(host => PrepScene.Mount(host, Base(new PrepCtx
            {
                Prep = prep,
                Goal = goal,
                MaxHp = DepartGate.MaxHpOf(lifeStart.Lineage, true),
                Light = DepartGate.LightOf(lifeStart.Lineage),
                OnOrder = KeepOrder,
                OnChange = () => Keep(prep),
                OnBack = ToHall,
                OnSettings = () => OpenOverlay(ExploreOverlayKind.Settings, OverlayExtra.LineageSave),
                OnJournal = () => OpenOverlay(ExploreOverlayKind.Journal),
                OnGo = to =>
                {
                    if (to == PrepGoal.Serpent) FightSerpent(prep.Kit()).Then(() => ToTechniquesAtBase(to)).Forget();
                    else DepartureScene.SetOutAsPacked(DepartureCtxOf(lifeStart));
                },
            })), "ocbg-departure");
        }

        private void ToTechniques() => OpenTechniques(false);

        private void OpenTechniques(bool fromCamp)
        {
            Expedition raw = Live?.Raw;
            TechniquePrep prep = Stale || raw == null || raw.Battle != null ? null : raw.PrepareNext(_settings.Seats, _settings.SeatSets);
            if (prep == null) return;
            CloseOverlay(refresh: false);
            LiveLife live = Live;
            bool dreams = raw.Session.InDream;
            _screen = dreams ? "dream" : fromCamp ? "camp" : "prep";
            global::Exploration.ExplorationScreen screen = raw.Session.Screen();
            Show(host => PrepScene.Mount(host, Base(new PrepCtx
            {
                Prep = prep,
                Band = fromCamp ? HeaderContent.ForPrepAtCamp(new CampStay(live.Expedition)) : dreams ? HeaderContent.ForPrepInDream(new RestStay(live.Expedition))
                    : HeaderContent.ForPrepOnTheRoad(screen.LayerTitle, HeaderCalendar.Of(screen), screen.Hp, screen.MaxHp, screen.Stamina, screen.MaxStamina).WithLight(HeaderBand.LightOf(raw.TechniqueRecord.Dream)),
                GoWord = fromCamp ? PrepTable.ToCamp : dreams ? PrepTable.ToDream : PrepTable.ToMap,
                OnOrder = KeepOrder,
                OnChange = () =>
                {
                    Keep(prep);
                    // kept at once, so that closing the game on this page loses nothing
                    if (prep.Lacks.Length == 0 && live.Expedition.ChooseCommands(new[] { prep.Lineage }, prep.Techniques, prep.Seats)) Persist();
                },
                OnSettings = () => OpenOverlay(ExploreOverlayKind.Settings),
                OnJournal = () => OpenOverlay(ExploreOverlayKind.Journal),
                OnGo = _ =>
                {
                    if (Live != live) return;
                    if (fromCamp) ToCamp();
                    else ToExplore();
                },
            })), "ocbg-departure");
        }
    }
}
