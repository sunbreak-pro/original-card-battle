// ExploreScene — the right side and the cards of a map drawn as the rock's cross-section (#1085, battle-visual-v1 §2.5).
// The panel on the right lists what each kind of room is (KindRow), in place of the node detail; what one room holds, and
// what going there changes, opens in a small card beside it while the pointer is on it or it is chosen. The card has
// buttons only where there is a choice to make (rest or train) or the fight waits on a press; elsewhere a press on the
// room, or Enter, goes. A layer of the depth column opens a card of the same look with its name. The sizes and places are
// MapSheet's. Owned by EX-PANELS.
using System;
using System.Collections.Generic;
using Exploration;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Explore
{
    public sealed partial class ExploreScene
    {
        private const string SheetHeadingCss = "font: 700 22px/30px var(--font-display); letter-spacing: .04em; color: var(--ink);";
        private const string SheetNameCss = "font: 700 20px/26px var(--font-body); color: var(--ink); white-space: nowrap;";
        private const string SheetNoteCss = "font: 400 16px/22px var(--font-body); color: var(--ink);";

        private const string CardCss = "background: var(--panel-solid); border: 1px solid var(--rule); border-radius: var(--radius-panel); box-shadow: var(--shadow-card);";
        private const string CardNoteCss = "font: 400 16px/22px var(--font-body); color: var(--ink);";
        private const string CardLineCss = "font: 400 17px/24px var(--font-body); color: var(--ink);";

        /// <summary>The card beside a room or a layer (null: none is open).</summary>
        private RectTransform RoomCard;

        /// <summary>The layer of the depth column under the pointer (0: none).</summary>
        private int DepthHovered;

        private void OnDepthHover(int layer, bool enter)
        {
            if (enter) DepthHovered = layer;
            else if (DepthHovered == layer) DepthHovered = 0;
            DrawDetail();
        }

        /// <summary>
        /// drawDetail() on a strata map: the sheet, and the card of the hovered layer, the hovered room or the chosen one.
        /// No card while a step runs, a plate is up, or the room under the player holds nothing to press.
        /// </summary>
        private void DrawSheetAndCard(NodePanel node, bool hovering)
        {
            bool open = Plate == null && !Busy && Readable;
            DepthCell cell = null;
            if (open && DepthHovered > 0)
                foreach (DepthCell c in Screen.Depths)
                    if (c.Layer == DepthHovered) cell = c;
            bool room = open && cell == null && node != null && (Hovered == node.Id || hovering || node.Id != Screen.CurrentNodeId || node.Options.Count > 0);
            string key = "sheet|" + (node != null ? node.Id : -1) + "|" + hovering + "|" + room + "|" + (cell != null ? cell.Layer : 0);
            if (Screen == DetailScreen && key == DetailKey) return;
            DrawLegend(hovering ? Screen.Node(Pinned) : node);
            DetailScreen = Screen;
            DetailKey = key;
            ClearDetail();
            ClearCard();
            DrawSheet();
            if (cell != null) DrawLayerCard(cell);
            else if (room)
            {
                DrawRoomCard(node, hovering);
                DrawBranches(node);
            }
        }

        /// <summary>The card goes (its buttons went with ClearDetail's focus list).</summary>
        private void ClearCard()
        {
            if (RoomCard) Ui.Remove(RoomCard);
            RoomCard = null;
            if (BranchLines) Ui.Remove(BranchLines);
            BranchLines = null;
        }

        /// <summary>The branches a step toward the place could stray along, while its card is up (the painted map only).</summary>
        private PathGraphic BranchLines;

        private void DrawBranches(NodePanel node)
        {
            if (Pictures == null || node.Branches.Count == 0) return;
            BranchLines = PathGraphic.Make(EdgesLayer, 0f, 0f, ExploreStyle.StageW, ExploreStyle.StageH, "ocbg-explore-branches");
            foreach (Tunnel t in node.Branches) BranchLines.Add(ExploreEdgeView.LineLayer(ExploreEdgeView.Curve(t, false), Pictures.Inks.BranchUnder));
            foreach (Tunnel t in node.Branches) BranchLines.Add(ExploreEdgeView.LineLayer(ExploreEdgeView.Curve(t, false), Pictures.Inks.Branch));
        }

        /// <summary>The sheet: a row for each kind on the map (its icon, its name and what waits there).</summary>
        private void DrawSheet()
        {
            RectTransform body = DetailBody;
            if (Screen.Signs != null)
            {
                DrawWildSheet();
                return;
            }
            float w = ExploreStyle.DetailW - 2f * MapSheet.Pad;
            float x = MapSheet.Pad, y = MapSheet.Pad;
            Label.Make(body, ExplorationText.KindSheetHeading, PanelText(SheetHeadingCss), x, y, w, MapSheet.HeadingLine, "sheet-heading");
            y += MapSheet.HeadingLine + MapSheet.HeadingGap;
            float rowH = MapSheet.RowHeight(UiNode.Of(Detail).H, Screen.Kinds.Count);
            TextStyle name = PanelText(SheetNameCss), note = PanelText(SheetNoteCss);
            foreach (KindRow row in Screen.Kinds)
            {
                RectTransform line = Ui.Div(body, "ocbg-explore-kind", x, y, w, rowH);
                float tx = 0f;
                PathGraphic icon = ExploreIcons.Ico(line, row.Kind, MapSheet.Icon, KindColor(row.Kind));
                Ui.Place(icon.rectTransform, tx, (rowH - MapSheet.Icon) / 2f);
                tx += MapSheet.Icon + MapSheet.IconGap;
                float ty = (rowH - MapSheet.NameLine - MapSheet.NoteLine) / 2f;
                Label.Make(line, row.Name, name, tx, ty, w - tx, MapSheet.NameLine, "name");
                Label.Make(line, row.Note, note, tx, ty + MapSheet.NameLine, w - tx, MapSheet.NoteLine, "note");
                y += rowH;
            }
            Label.Make(body, ExplorationText.KindSheetFoot, note, x, y + MapSheet.FootGap, w, MapSheet.FootLine, "sheet-foot");
        }

        /// <summary>The sheet of a wood (WildSheet): how the wood stands and why, then the places walked last.</summary>
        private void DrawWildSheet()
        {
            RectTransform body = DetailBody;
            float w = ExploreStyle.DetailW - 2f * MapSheet.Pad;
            float x = MapSheet.Pad, y = MapSheet.Pad;
            TextStyle heading = PanelText(SheetHeadingCss), name = PanelText(SheetNameCss), note = PanelText(SheetNoteCss);
            (int signs, int walk) = WildSheet.Fit(UiNode.Of(Detail).H, Screen.Signs.Count, Screen.Walk.Count);
            Label.Make(body, WildText.SignHeading, heading, x, y, w, MapSheet.HeadingLine, "sheet-heading");
            y += MapSheet.HeadingLine + MapSheet.HeadingGap;
            for (int i = 0; i < signs; i++)
            {
                SignRow sign = Screen.Signs[i];
                Label.Make(body, sign.Text, name, x, y, w, WildSheet.SignTextLine, "sign");
                Label.Make(body, sign.Cause, note, x, y + WildSheet.SignTextLine, w, WildSheet.SignCauseLine, "cause");
                y += WildSheet.SignH;
            }
            y += WildSheet.RuleGap;
            BoxGraphic.Make(body, "background: var(--rule);", x, y, w, 1f, "rule").raycastTarget = false;
            y += WildSheet.RuleGap;
            Label.Make(body, WildText.WalkHeading, heading, x, y, w, MapSheet.HeadingLine, "sheet-heading");
            y += MapSheet.HeadingLine + MapSheet.HeadingGap;
            for (int i = Screen.Walk.Count - walk; i < Screen.Walk.Count; i++)
            {
                WalkRow row = Screen.Walk[i];
                RectTransform line = Ui.Div(body, "ocbg-explore-walk", x, y, w, WildSheet.WalkRowH);
                const float side = WildSheet.WalkPicture, tx = side + MapSheet.PictureGap;
                Sprite picture = Pictures?.Room(row.NodeId, row.Kind);
                if (picture) MapPicture.Room(line, picture, 0f, 0f, side);
                else Ui.Place(ExploreIcons.Ico(line, row.Kind, MapSheet.Icon, KindColor(row.Kind)).rectTransform, (side - MapSheet.Icon) / 2f, (side - MapSheet.Icon) / 2f);
                Label.Make(line, row.Text, name, tx, 0f, w - tx, MapSheet.NameLine, "name");
                Label.Make(line, row.Place, note, tx, MapSheet.NameLine, w - tx, MapSheet.NoteLine, "note");
                y += WildSheet.WalkRowH;
            }
        }

        /// <summary>
        /// The card beside a room: its kind, how it stands, what is known to be in it, and what going there changes. The
        /// chosen room's card carries the buttons of a choice (DetailOption); a hovered one only reads.
        /// </summary>
        private void DrawRoomCard(NodePanel node, bool hovering)
        {
            const float w = MapSheet.CardW, pad = MapSheet.CardPad;
            const float cw = w - 2f * pad;
            bool buttons = !hovering && (node.Options.Count > 1 || (node.Options.Count == 1 && (node.Options[0].StartsBattle || node.Options[0].NeedsConfirm)));
            RoomCard = Ui.Div(Root, "ocbg-explore-room-card", 0f, 0f, w, 0f);
            float y = pad;
            y += CardText(node.KindLabel, SheetNameCss, pad, y, cw);
            y += CardText(node.Note, CardNoteCss, pad, y, cw);
            if (node.Lines.Count > 0) y += 8f;
            foreach (string line in node.Lines) y += CardText(line, CardLineCss, pad, y, cw);
            for (int i = 0; i < node.Options.Count; i++)
            {
                StepOption opt = node.Options[i];
                y += 10f;
                if (buttons)
                {
                    float h = DetailOption(null, node, opt, i, 0f, 0f, cw, null, 1);
                    DetailOption(RoomCard, node, opt, i, pad, y, cw, h, 1);
                    y += h;
                    continue;
                }
                if (opt.Forecast == null) continue;
                if (node.Options.Count > 1) y += CardText("【" + opt.Label + "】", CardLineCss, pad, y, cw);
                foreach (string line in opt.Forecast.Lines) y += CardText(line, CardLineCss, pad, y, cw);
                foreach (string warning in opt.Forecast.Warnings) y += CardText("！ " + warning, CardLineCss, pad, y, cw);
            }
            Vector2 p = SpotPos(node);
            MapPoint at = View.ToStage(p.x, p.y);
            FinishCard(y + pad, at.X, at.Y, FaceWOf(node) * View.Scale, 2f * HalfHOf(node) * View.Scale, node.Id, buttons);
        }

        /// <summary>The card of a layer of the depth column: its name and what is known of it, or that nobody reached it.</summary>
        private void DrawLayerCard(DepthCell cell)
        {
            const float w = MapSheet.CardW, pad = MapSheet.CardPad;
            RoomCard = Ui.Div(Root, "ocbg-explore-layer-card", 0f, 0f, w, 0f);
            float y = pad;
            if (cell.Title.Length > 0) y += CardText(cell.Title, SheetNameCss + " white-space: normal;", pad, y, w - 2f * pad);
            foreach (string line in cell.Lines) y += CardText(line, CardLineCss, pad, y, w - 2f * pad);
            FinishCard(y + pad, StrataLayout.DepthX + StrataLayout.DepthW / 2f, StrataLayout.DepthMiddle(Screen.Depths, cell.Layer), StrataLayout.DepthW, StrataLayout.DepthCellH, -1, false);
        }

        /// <summary>One text of the card, wrapped; returns the height it takes.</summary>
        private float CardText(string text, string css, float x, float y, float w)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            TextStyle s = PanelText(css, true);
            string rich = Rich(text, s);
            float h = PanelRichBlock(rich, s, w, HasDigits(text), out TextStyle draw, out float shift);
            Label.Make(RoomCard, rich, draw, x, y + shift, w, h, "line");
            return h;
        }

        /// <summary>
        /// The card's box under its content, and its place: near the room and off the rooms the player can go to next. That
        /// place can lie over the sheet, so the card is drawn above it and above the carried items. A card without buttons
        /// lets the pointer through, so it never takes the hover from the rooms it lies over.
        /// </summary>
        private void FinishCard(float h, float x, float y, float boxW, float boxH, int own, bool buttons)
        {
            BoxGraphic box = BoxGraphic.Make(RoomCard, CardCss, 0f, 0f, MapSheet.CardW, h, "box");
            box.transform.SetAsFirstSibling();
            box.raycastTarget = buttons;
            UiNode panel = UiNode.Of(Detail);
            MapPoint at = MapSheet.CardAt(x, y, boxW, boxH, MapSheet.CardW, h, MapSheet.Obstacles(Screen, own, panel.Y + panel.H, View));
            Ui.Place(RoomCard, at.X, at.Y, MapSheet.CardW, h);
            UiNode node = UiNode.Of(RoomCard);
            node.Z = ExploreStyle.ZCarried;
            node.PointerEvents = buttons ? PointerEvents.Auto : PointerEvents.None;
        }
    }
}
