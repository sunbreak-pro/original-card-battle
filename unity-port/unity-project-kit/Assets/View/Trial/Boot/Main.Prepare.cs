// The preparation before each fight of an expedition (command_battle_v1 §7: the 流派 and the twelve techniques may be changed
// for every fight). The page is the base's own (PrepScene), opened between the encounter's banner and the battle.
using Depiction.Bridge;
using Exploration.Bridge;
using Trial.Bridge;
using Trial.Explore;
using Trial.Meta;
using UnityEngine;
using Saves = Trial.Bridge.Save;

namespace Trial.Boot
{
    public sealed partial class Main
    {
        /// <summary>The expedition has just set out from the page itself, so its first fight does not show it again.</summary>
        private bool _preparedAtBase;

        /// <summary>Resolves once the techniques of the waiting encounter are settled; at once where nothing is to be chosen.</summary>
        private Promise PrepareOnTheRoad()
        {
            var done = new PromiseSource();
            bool prepared = _preparedAtBase;
            _preparedAtBase = false;
            Expedition raw = Live?.Raw;
            TechniquePrep prep = raw == null || prepared || _autobattle || raw.Battle != null || raw.Session.PendingEncounter == null
                ? null : raw.PrepareNext(_settings.Seats, _settings.SeatSets);
            if (prep == null)
            {
                done.Resolve();
                return done.Promise;
            }
            void Keep()
            {
                _settings.Lineage = prep.Lineage;
                _settings.Seats = prep.Kept;
                _settings.SeatSets = prep.SetsInUse;
                Saves.WriteSettings(_store, _settings);
            }
            Keep();   // a technique found since the last fight may have joined the board by itself
            _screen = "prep";
            global::Exploration.ExplorationScreen screen = raw.Session.Screen();
            Show(host => PrepScene.Mount(host, Base(new PrepCtx
            {
                Prep = prep,
                Against = EnemyPages.EncounterName(raw.Session.PendingEncounter, raw.DisclosureOf),
                Band = HeaderContent.ForPrepOnTheRoad(screen.LayerTitle, HeaderCalendar.Of(screen), screen.Hp, screen.MaxHp, screen.Stamina, screen.MaxStamina).WithLight(HeaderBand.LightOf(raw.TechniqueRecord.Dream)),
                OnChange = Keep,
                OnSettings = () => OpenOverlay(ExploreOverlayKind.Settings),
                OnJournal = () => OpenOverlay(ExploreOverlayKind.Journal),
                OnGo = _ =>
                {
                    if (Stale || Live == null) return;
                    if (!Live.Expedition.ChooseCommands(new[] { prep.Lineage }, prep.Techniques, prep.Seats))
                        Debug.LogWarning("the techniques chosen before the fight were refused; it is fought with the last ones");
                    done.Resolve();
                },
            })), "ocbg-departure");
            return done.Promise;
        }
    }
}
