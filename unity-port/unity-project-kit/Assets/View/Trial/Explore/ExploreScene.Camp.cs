// 旅の拠点's mark on the map (CAMP_FACILITIES_DESIGN.md §7.9): the explorer stands on it until the entry's battle begins, and
// pressing it opens the camp.
using DungeonCore;
using Exploration;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Explore
{
    public sealed partial class ExploreScene
    {
        private const string CampNameCss = "font: 800 18px/22px var(--font-display); white-space: nowrap; ";

        private RectTransform CampEl;

        private bool CampOpens => !Reading && Screen?.Camp != null && Ctx.OnCamp != null;

        /// <summary>The mark, made again with the map (BuildMap clears the world it stands in) and gone with the entry's battle.</summary>
        private void DrawCamp(bool fresh)
        {
            CampMark camp = Screen.Camp;
            if (CampEl && !fresh && camp != null) return;
            if (CampEl) Ui.Remove(CampEl);
            CampEl = null;
            if (camp == null || Reading) return;
            const float side = WildLook.CampSide;
            Vector2 at = PosOf(camp);
            CampEl = Ui.Div(World, "ocbg-explore-camp", at.x - side / 2f, at.y - side / 2f, side, side);
            CampEl.SetSiblingIndex(SelFrame.GetSiblingIndex());
            Sprite art = ArtImage.Load(camp.Art);
            if (art) MapPicture.Lay(CampEl, art, 0f, 0f, side, side, "ocbg-explore-camp-art");
            else BoxGraphic.Make(CampEl, "border-radius: 50%; background: var(--panel-solid); border: 2px solid var(--amber);", side / 4f, side / 4f, side / 2f, side / 2f, "ocbg-explore-camp-disc");
            TMPro.TMP_Text name = Label.Make(CampEl, CampText.MapName, TextStyle.FromCss(CampNameCss + (Pictures != null ? Pictures.Inks.Word : "color: var(--ink);")), 0f, side - 4f, null, null, "ocbg-explore-camp-name");
            Ui.Place(name.rectTransform, (side - name.rectTransform.sizeDelta.x) / 2f, side - 4f);
            TextGlow.For(name);
            UiNode node = UiNode.Of(CampEl);
            node.PointerEvents = PointerEvents.Auto;
            ClickArea hit = ClickArea.On(CampEl);
            hit.HoverChanged += on => node.Filter = on ? new ColorFilter(1.25f) : ColorFilter.None;
            hit.Click += _ => OpenCamp();
        }

        private static Vector2 PosOf(CampMark camp) =>
            new Vector2(ExploreStyle.NodeX(MapLayout.FractionX(camp.At.X)), ExploreStyle.NodeY(MapLayout.FractionY(camp.At.Y)));

        private void OpenCamp()
        {
            if (!CampOpens || Busy || Plate != null || ConfirmOpen) return;
            Sfx("uiClick");
            Ctx.OnCamp();
        }
    }
}
