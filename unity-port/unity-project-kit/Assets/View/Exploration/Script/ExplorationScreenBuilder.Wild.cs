// The screen of a fixed map (DungeonCore.WildMap): its signs, the walk so far, and the door of a 休息 just found.
using System.Collections.Generic;
using System.Linq;
using DungeonCore;

namespace Exploration
{
    public static partial class ExplorationScreenBuilder
    {
        private static WildPlace WildPlaceOf(ExplorationState state, int nodeId) =>
            state.Map.IsWild ? WildMap.Places(state.Profile.Layer).First(p => p.Id == nodeId) : null;

        /// <summary>A place's note where the fixed map says other words than a generated one, or null.</summary>
        private static string WildNote(ExplorationSession session, MapNode node, NodeStanding standing)
        {
            if (!session.State.Map.IsWild) return null;
            if (node.Id == session.DoorNode) return WildText.DoorNote;
            return standing == NodeStanding.Far ? WildText.FarNote : null;
        }

        private static string PlaceName(ExplorationState state, int nodeId) => WildText.MarkName(WildLook.MarkAt(state.Profile.Layer, nodeId));

        private static IReadOnlyList<WalkRow> WalkRows(ExplorationSession session)
        {
            ExplorationState state = session.State;
            if (!state.Map.IsWild) return null;
            var rows = new List<WalkRow>();
            foreach (WildStep step in session.Walk)
                rows.Add(new WalkRow(step.NodeId, step.Kind, WalkText(session, step), PlaceName(state, step.NodeId)));
            return rows;
        }

        private static string WalkText(ExplorationSession session, WildStep step)
        {
            if (step.Kind.IsCombat())
            {
                string name = session.Intel.ForNode(session.State.Map.Node(step.NodeId), session.State.Profile.Layer, session.Surveyed)?.EnemyName;
                if (string.IsNullOrEmpty(name)) name = "敵";
                return session.HasPendingBattle && session.PendingBattleNode == step.NodeId ? name + "が待っている" : name + "を倒した";
            }
            EventOutcome met = session.Events.FirstOrDefault(e => e.Layer == session.State.Profile.Layer && e.NodeId == step.NodeId);
            if (met != null) return met.Accepted ? met.Name : met.Name + "（見送った）";
            return ExplorationText.KindLabel(step.Kind);
        }
    }
}
