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
            if (session.IsScene(node.Id)) return standing == NodeStanding.Reachable ? WildText.SceneWayNote : WildText.SceneFarNote;
            return session.IsRemembered(node.Id) ? WildText.RememberedNote(session.State.Map.Record.KindAt(node.Id).Value) : null;
        }

        private static string PlaceName(ExplorationState state, int nodeId) => WildText.MarkName(WildLook.MarkOf(state.Map.Wood.Place(nodeId)));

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
