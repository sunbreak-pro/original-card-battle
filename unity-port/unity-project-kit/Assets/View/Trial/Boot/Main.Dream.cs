// 灰の夢's place in the app (CAMP_FACILITIES_DESIGN.md §7.1): it is the base of who fights with techniques, before the first run and after every fall, and in a run
// it stands between the map's night or boss and the waking. A practice fight leaves nothing behind in either.
using System;
using System.Collections.Generic;
using System.Linq;
using Depiction.Bridge;
using DungeonCore;
using Exploration;
using Exploration.Bridge;
using InheritanceCore;
using Trial.Audio;
using Trial.Battle;
using Trial.Bridge;
using Trial.Explore;
using Trial.Kit;
using Trial.Meta;
using UnityEngine;

namespace Trial.Boot
{
    public sealed partial class Main
    {
        /// <summary>Who fights with techniques has the dream for a base, not 「降り口の前」.</summary>
        private bool DreamsAtBase => _settings.Lineage != TrialSettings.CardBattles && FallStay.Holds(Save?.Lineage);

        private void ToDreamAtBase()
        {
            var stay = new FallStay(() => Save.Lineage, lineage =>
            {
                if (!InSync()) return;   // another instance moved the lineage on; the stored one is shown a turn later
                Save.Lineage = lineage;
                Persist();
            });
            _audio?.SetAmbience("hall", 1500);
            Show(host => DreamScene.Mount(host, Base(new DreamCtx
            {
                Stay = stay,
                OnWake = () => DepartureScene.SetOutAsPacked(DepartureCtxOf(Inheritance.StartLife(Save.Lineage))),
                OnTechniques = () => ToTechniquesAtBase(),
                OnPractice = id =>
                {
                    CommandRecord record = stay.Record;
                    string school = _settings.Lineage == TrialSettings.CardBattles ? TrialSettings.DefaultLineage : _settings.Lineage;
                    CommandKit kit = CommandGrowth.PrepFor(record, school, _settings.Seats, _settings.SeatSets).Kit().With(CommandGrowth.BoonsOf(record));
                    Practise(id, kit, stay).Then(ToHall).Forget();
                },
                OnSettings = () => OpenOverlay(ExploreOverlayKind.Settings, OverlayExtra.LineageSave),
                OnJournal = () => OpenOverlay(ExploreOverlayKind.Journal),
                Enemies = new EnemyLooks(FigureArtShelf.IdleOf, FieldArt.DrawEnemyIn),
            })), "ocbg-hall");
        }

        private (LiveLife, int) _summaryTold;

        private void ToDream()
        {
            if (Stale || Live == null) return;
            _screen = "dream";
            LiveLife live = Live;
            var stay = new RestStay(live.Expedition);
            _audio?.SetAmbience("hall", 1500);
            // Told once on arriving, not again on coming back from a practice fight or 技一覧.
            bool tells = _summaryTold != (live, stay.Layer);
            _summaryTold = (live, stay.Layer);
            Show(host => DreamScene.Mount(host, Base(new DreamCtx
            {
                Stay = stay,
                Summary = tells ? LayerSummary.Of(live.Raw) : null,
                OnWake = () =>
                {
                    live.Expedition.Wake();
                    Persist();
                    ToExplore();
                },
                OnTechniques = ToTechniques,
                OnPractice = id => Practise(id, live.Raw.Commands, stay).Then(() => { if (Live == live) ToDream(); }).Forget(),
                OnSettings = () => OpenOverlay(ExploreOverlayKind.Settings),
                OnJournal = () => OpenOverlay(ExploreOverlayKind.Journal),
                Enemies = new EnemyLooks(FigureArtShelf.IdleOf, FieldArt.DrawEnemyIn),
            })), "ocbg-hall");
        }

        /// <summary>A life of techniques ended in a fall: it wakes in the dream, with no card and no ending between.</summary>
        private bool FellWithTechniques => Live != null && Live.Raw.FightsWithCommands && Live.Raw.Session.State.Phase == RunPhase.Fallen;

        private FallTold FallOnTheRoad(RecordedBattle battle)
        {
            Expedition raw = Live.Raw;
            IReadOnlyList<string> Told() => FallWords.Lines(raw.Session.State.Profile.Layer, string.Join("と", battle.Raw.Fought.Last().Fight.EnemyIds.Distinct().Select(EnemyPages.NameOf)), raw.TechniqueRecord, raw.TaughtByFight);
            return new FallTold
            {
                Again = () => raw.CanFightAgain ? FallWords.Again : null,
                Lines = () =>
                {
                    // The run takes nothing in while the fight can still be fought again.
                    if (raw.CanFightAgain) return new[] { Told()[0], FallWords.AgainLine };
                    // What the fight taught is known only once the run has taken it in.
                    if (raw.Battle != null && raw.Battle.Over)
                    {
                        Live.Expedition.Return();
                        Persist();
                    }
                    return Told();
                },
                Button = FallWords.ToDream,
                Hush = () => _audio?.SetMusic(null),
                Mourn = () => _audio?.SetMusic(MusicOf.Fall),
            };
        }

        /// <summary>A lost practice fight takes nothing, so its end is silent.</summary>
        private FallTold FallInPractice(string button) => new FallTold { Word = FallWords.Beaten, Button = button, Light = true, Hush = () => _audio?.SetMusic(null) };

        /// <summary>One fight with an enemy's shade, at full strength: nothing of it is saved, counted or given.</summary>
        private async Promise Practise(string enemyId, CommandKit kit, DreamStay stay)
        {
            NodeKind node = PracticeFight.KindOf(enemyId);
            _screen = "battle";
            _audio?.SetAmbience(stay.Layer, 1200);
            _audio?.DuckAmbience(BattleDuck);
            _audio?.SetMusic(FightMusic(node, new[] { enemyId }), MusicOf.Fight);
            var finished = new PromiseSource();
            BattleLaunch launch = PracticeFight.Launch(enemyId, kit, stay, 1 + (int)(_random.NextDouble() * (int.MaxValue - 1)));
            Show(host => BattleScene.MountBattleScene(host, new BattleSceneCtx
            {
                Stage = _stage,
                Audio = _audio,
                Settings = _settings,
                Source = launch.CreateSource(),
                Layer = stay.Layer,
                BackdropLayer = stay.Layer,
                LayerTitle = DreamTable.PracticeTitle(enemyId),
                NodeKind = node == NodeKind.Boss ? BattleNodeKind.Boss : BattleNodeKind.Battle,
                Fall = FallInPractice(FallWords.BackToDream),
                Light = HeaderBand.LightOf(stay.Dream),
                SettingsInBattle = true,
                OnSettings = () => OpenOverlay(ExploreOverlayKind.Settings, Live == null ? OverlayExtra.LineageSave : null),
                OnError = err =>
                {
                    Debug.LogException(err);
                    finished.Resolve();
                },
                OnFinished = finished.Resolve,
            }), "ocbg-battle");
            await finished.Promise;
            _audio?.DuckAmbience(1);
        }
    }
}
