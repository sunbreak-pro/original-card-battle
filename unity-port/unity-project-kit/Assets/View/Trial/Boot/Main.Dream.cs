// 灰の夢's place in the app (CAMP_FACILITIES_DESIGN.md §7.1): after a fall it is the base of who fights with techniques, and in a run
// it stands between the map's night or boss and the waking. A practice fight leaves nothing behind in either.
using System;
using System.Collections.Generic;
using System.Linq;
using BattleCore;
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
        /// <summary>The explorer fell and lies in the dream: the base is not 「降り口の前」.</summary>
        private bool DreamsAtBase => _settings.Lineage != TrialSettings.CardBattles && FallStay.Holds(Save?.Lineage);

        private void ToDreamAtBase()
        {
            LifeStart Start() => Inheritance.StartLife(Save.Lineage);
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
                Supplies = () => DepartureScene.Carried(DepartureCtxOf(Start())),
                OnWake = () => DepartureScene.SetOutAsPacked(DepartureCtxOf(Start())),
                OnTable = () => ToDeparture(Start()),
                OnPractice = id =>
                {
                    CommandRecord record = stay.Record;
                    string school = _settings.Lineage == TrialSettings.CardBattles ? TrialSettings.DefaultLineage : _settings.Lineage;
                    CommandKit kit = CommandGrowth.PrepFor(record, school, _settings.Seats, _settings.SeatSets).Kit().With(CommandGrowth.BoonsOf(record));
                    Practise(id, kit, stay).Then(ToHall).Forget();
                },
                OnSettings = () => OpenOverlay(ExploreOverlayKind.Settings, OverlayExtra.LineageSave),
                OnJournal = () => OpenOverlay(ExploreOverlayKind.Journal),
                EnemyPicture = FigureArtShelf.IdleOf,
            })), "ocbg-hall");
        }

        private void ToDream()
        {
            if (Stale || Live == null) return;
            _screen = "dream";
            LiveLife live = Live;
            var stay = new RestStay(live.Expedition);
            _audio?.SetAmbience("hall", 1500);
            Show(host => DreamScene.Mount(host, Base(new DreamCtx
            {
                Stay = stay,
                OnWake = () =>
                {
                    live.Expedition.Wake();
                    Persist();
                    ToExplore();
                },
                OnPractice = id => Practise(id, live.Raw.Commands, stay).Then(() => { if (Live == live) ToDream(); }).Forget(),
                OnSettings = () => OpenOverlay(ExploreOverlayKind.Settings),
                OnJournal = () => OpenOverlay(ExploreOverlayKind.Journal),
                EnemyPicture = FigureArtShelf.IdleOf,
            })), "ocbg-hall");
        }

        /// <summary>One fight with an enemy's shade, at full strength: nothing of it is saved, counted or given.</summary>
        private async Promise Practise(string enemyId, CommandKit kit, DreamStay stay)
        {
            EnemyDef enemy = Enemies.ById(enemyId);
            bool boss = enemy.Rank == EnemyRank.Boss;
            NodeKind node = boss ? NodeKind.Boss : NodeKind.Battle;
            _screen = "battle";
            _audio?.SetAmbience(stay.Layer, 1200);
            _audio?.DuckAmbience(BattleDuck);
            var finished = new PromiseSource();
            int grown = stay.Dream.Powers.MaxStamina;
            var launch = new BattleLaunch
            {
                EnemyId = enemyId,
                Seed = 1 + (int)(_random.NextDouble() * (int.MaxValue - 1)),
                FieldCells = BattleField.CellsFor(stay.Layer, node, enemy.Size),
                PlayerMaxHp = stay.MaxHp,
                MaxStamina = StaminaRules.BaseMaxStamina + grown,
                GrownStamina = grown,
                Commands = kit,
            };
            Show(host => BattleScene.MountBattleScene(host, new BattleSceneCtx
            {
                Stage = _stage,
                Audio = _audio,
                Settings = _settings,
                Source = launch.CreateSource(),
                Layer = stay.Layer,
                BackdropLayer = stay.Layer,
                LayerTitle = DreamTable.PracticeTitle(enemyId),
                NodeKind = boss ? BattleNodeKind.Boss : BattleNodeKind.Battle,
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
