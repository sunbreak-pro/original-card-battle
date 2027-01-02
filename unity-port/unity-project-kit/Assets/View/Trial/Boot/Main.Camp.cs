// 旅の拠点's place in the app (CAMP_FACILITIES_DESIGN.md §7.9): opened from its mark on the map until the layer's entry battle begins.
using System.Linq;
using Exploration.Bridge;
using Trial.Bridge;
using Trial.Explore;
using Trial.Header;
using Trial.Meta;

namespace Trial.Boot
{
    public sealed partial class Main
    {
        private void ToCamp()
        {
            if (Stale || Live == null || !Live.Raw.AtCamp) return;
            CloseOverlay(refresh: false);
            _screen = "camp";
            LiveLife live = Live;
            var stay = new CampStay(live.Expedition);
            _audio?.SetAmbience(stay.IsFirst ? "hall" : (object)stay.Backdrop, 1500);
            Show(host => CampScene.Mount(host, Base(new CampCtx
            {
                Stay = stay,
                OnChange = () =>
                {
                    Persist();
                    HeaderShelf.Refresh();
                },
                OnDown = () =>
                {
                    if (Live == live) ToExplore();
                },
                OnTable = () => ToCampSupplies(live, stay),
                OnTechniques = () => OpenTechniques(true),
                OnSettings = () => OpenOverlay(ExploreOverlayKind.Settings),
                OnJournal = () => OpenOverlay(ExploreOverlayKind.Journal),
            })), "ocbg-hall");
        }

        private void ToCampSupplies(LiveLife live, CampStay stay)
        {
            if (Stale || Live != live) return;
            Show(host => DepartureScene.Mount(host, Base(new DepartureCtx
            {
                Commands = true,
                Dream = stay.Dream,
                Band = HeaderContent.ForSuppliesAtCamp(stay),
                GoWord = CampTable.TakeWord,
                OnBack = ToCamp,
                OnSettings = () => OpenOverlay(ExploreOverlayKind.Settings),
                OnJournal = () => OpenOverlay(ExploreOverlayKind.Journal),
                OnSetOut = choice =>
                {
                    if (Live != live) return;
                    stay.Pack(choice.Loadout.Tools.Select(t => t.Id).ToList(), choice.ConsumableIds);
                    Persist();
                    ToCamp();
                },
            })), "ocbg-departure");
        }
    }
}
