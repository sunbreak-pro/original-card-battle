// The screen of a wood (DungeonCore.WildMap): its signs, what shuts its paths, the walk so far, and the door of a 休息 just found.
using System.Collections.Generic;
using System.Linq;
using DungeonCore;

namespace Exploration
{
    public static partial class ExplorationScreenBuilder
    {
        private static WildPlace WildPlaceOf(ExplorationState state, int nodeId) =>
            state.Map.Wood?.Place(nodeId);

        /// <summary>A place's note where a wood says other words than a generated one, or null.</summary>
        private static string WildNote(ExplorationSession session, MapNode node, NodeStanding standing)
        {
            if (!session.State.Map.IsWild) return null;
            if (node.Id == session.DoorNode) return WildText.DoorNote;
            if (standing != NodeStanding.Far && standing != NodeStanding.Reachable) return null;
            if (!session.IsSeen(node.Id)) return node.Kind == NodeKind.Boss ? WildText.BossWayNote : WildText.WayNote;
            if (session.State.Map.Wood.Plan.IsLine && !session.IsKnown(node.Id))
                return node.Kind == NodeKind.Boss && standing == NodeStanding.Reachable ? WildText.BossWayNote
                    : standing == NodeStanding.Reachable ? WildText.SceneWayNote : WildText.RoadAheadNote;
            if (session.IsScene(node.Id)) return standing != NodeStanding.Reachable ? WildText.SceneFarNote(session.State.Map.Wood)
                : session.State.Map.Neighbours(session.State.CurrentNodeId).Contains(node.Id) ? WildText.SceneWayNote : WildText.SceneCutNote(session.State.Map.Wood);
            return !session.IsRemembered(node.Id) ? null
                : WildRules.HiddenEvent(session.State.Map.Wood.Place(node.Id), session.State.Map.Record) is EventKind again ? WildText.SameEventNote(again)
                : WildText.RememberedNote(session.State.Map.Record.KindAt(node.Id).Value);
        }

        /// <summary>What is known to wait in a place not entered yet: seen from the 見張り台 it is known in full, off 古い地図 only that it is there.</summary>
        private static IReadOnlyList<string> FoundLines(ExplorationSession session, MapNode node, EventKind found) =>
            node.Id == session.Overlooked ? new[] { CampText.SeenFromTheCamp(found) }.Concat(TrialEventLines(session, node)).ToList()
                : new[] { CampText.MarkedOnTheOldMap(found) };

        private static string DriftLine(ExplorationState state, WildDrift drift) =>
            WildText.DriftLine(state.Map.Wood, drift, state.Map.Wood.Place(state.CurrentNodeId).Quarter == WildQuarter.Middle, state.Loadout.StrayCut > 0);

        /// <summary>What to say of straying before anything else: the stray the player just took, or that one is likely from here.</summary>
        private static IEnumerable<SignRow> StraySigns(ExplorationSession session)
        {
            ExplorationState state = session.State;
            if (session.Strayed is Stray stray)
            {
                yield return WildText.StraySign(state.Map.Wood, stray);
                yield break;
            }
            if (state.SureSteps > 0) yield return WildText.MarkedSign(state.SureSteps);
            else if (state.Phase == RunPhase.Exploring && state.ReachableUnresolved().Any(id => session.DriftTo(id).Percent >= WildText.LikelyDrift))
                yield return WildText.LikelySign;
        }

        private static string PlaceName(ExplorationState state, int nodeId) => WildText.MarkName(state.Map.Wood, nodeId);

        /// <summary>What lies on the shut paths that touch a place on the map.</summary>
        private static IReadOnlyList<BlockPanel> Blocks(ExplorationSession session)
        {
            LayerMap map = session.State.Map;
            if (!map.IsWild) return new BlockPanel[0];
            return map.Record.Shut.Where(s => session.IsKnown(s.Path.From) || session.IsKnown(s.Path.To))
                .Select(s => new BlockPanel(s, WildLook.BlockAt(map.Wood, s.Path))).ToList();
        }

        private static IReadOnlyList<WalkRow> WalkRows(ExplorationSession session)
        {
            ExplorationState state = session.State;
            if (!state.Map.IsWild) return null;
            var rows = new List<WalkRow>();
            foreach (WildStep step in session.Walk)
                rows.Add(new WalkRow(step.NodeId, step.Kind, WalkText(session, step), PlaceName(state, step.NodeId)));
            return rows;
        }

        private static bool Waits(ExplorationSession session, WildStep step) =>
            step.Kind.IsCombat() && session.HasPendingBattle && session.PendingBattleNode == step.NodeId;

        private static bool Lost(ExplorationSession session, WildStep step) =>
            step.Kind.IsCombat() && session.State.Phase == RunPhase.Fallen && session.State.CurrentNodeId == step.NodeId;

        private static string WalkText(ExplorationSession session, WildStep step)
        {
            if (step.Kind.IsCombat())
            {
                string name = session.Intel.ForNode(session.State.Map.Node(step.NodeId), session.State.Profile.Layer, session.Surveyed)?.EnemyName;
                if (string.IsNullOrEmpty(name)) name = "敵";
                return name + (Waits(session, step) ? "が待っている" : Lost(session, step) ? "に倒された" : "を倒した");
            }
            EventOutcome met = session.Events.FirstOrDefault(e => e.Layer == session.State.Profile.Layer && e.NodeId == step.NodeId);
            if (met != null) return met.Accepted ? met.Name : met.Name + "（見送った）";
            return ExplorationText.KindLabel(step.Kind);
        }
    }
}
