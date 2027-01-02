// The lantern on the map (dungeon_exploration_v4.md §3.6): 「灯をともす」 where 「この生を終える」 stands in a life without a time
// limit, the dark of a night, and the way from the map into 灰の夢. Nothing here shows in a life without a lantern.
using Exploration;
using DungeonCore;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Explore
{
    public sealed partial class ExploreScene
    {
        private const string DarkCss = "background: rgba(4,6,12,.5);", LitCss = "background: radial-gradient(closest-side, rgba(232,168,76,.10), rgba(4,6,12,.24) 70%);";

        private OcbgButton LanternBtn;
        private RectTransform Night;
        private string NightCss = "";

        /// <summary>The app has taken over: 灰の夢 is being shown.</summary>
        private bool Dreaming;

        private void BuildLantern()
        {
            if (Reading || !Session.Raw.HasDreams) return;
            Night = Layer("ocbg-explore-night", ExploreStyle.ZMap);
            UiNode.Of(Night).PointerEvents = PointerEvents.None;
            LanternBtn = OcbgButton.Make(Root, "", false, false, "ocbg-explore-lantern");
            LanternBtn.States.State(".ocbg-explore-lantern", ExploreStyle.EndLifeCss, true);
            LanternBtn.States.Apply(instant: true);
            LanternBtn.SetBox(ExploreStyle.EndLifeX, ExploreStyle.EndLifeY, ExploreStyle.EndLifeW, ExploreStyle.EndLifeH);
            LanternBtn.Node.Z = ExploreStyle.ZEndLife;
            LanternBtn.Click += LightLantern;
            AddFocus(LanternBtn);
        }

        private void DrawLantern()
        {
            if (LanternBtn == null) return;
            ExplorationState state = Session.State;
            bool dark = ExplorationReducer.IsUnlit(state), night = ExplorationReducer.IsDark(state);
            int held = Expedition.Raw.TechniqueRecord.Dream.Light;
            LanternBtn.Text = dark ? ExploreText.LightButton(held) : night ? ExploreText.LightBurns(state.Lantern.Lit) : ExploreText.LightHeld(held);
            LanternBtn.Node.Visible = state.Phase == RunPhase.Exploring && !state.IsOver;
            SetDisabled(LanternBtn, !Expedition.CanLightLantern || Busy || ConfirmOpen || (Plate != null && Plate.Kind != ExploreStyle.PlateScreen));
            string css = dark ? DarkCss : night ? LitCss : "";
            if (css == NightCss) return;
            NightCss = css;
            Ui.Clear(Night);
            if (css.Length > 0) BoxGraphic.Make(Night, css, 0f, 0f, ExploreStyle.StageW, ExploreStyle.StageH, "dark");
        }

        private void LightLantern()
        {
            if (Busy || Plate != null || ConfirmOpen || !Expedition.CanLightLantern || !Expedition.LightLantern()) return;
            Sfx("consumableUse");
            Persist();
            Render();
        }

        /// <summary>The explorer fell asleep: the app shows 灰の夢 in this scene's place. False without an app to show it.</summary>
        private bool HandToDream()
        {
            if (!Session.Raw.InDream || Ctx.OnDream == null) return false;
            if (Dreaming) return true;
            Dreaming = true;
            Busy = true;
            Ctx.OnDream();
            return true;
        }
    }
}
