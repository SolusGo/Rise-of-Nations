using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] EcologySites() =>
    [
        new(536,"Forestry Permit Office",B.CivicOffice,"Complete a permitted harvest","cycles",E.Timber),
        new(537,"Recovery Range",B.Farm,"Complete a wildlife rescue","rescues",E.Foraging),
        new(538,"Community Shelter",B.Farm,"Care for an animal","cared",E.Happiness),
        new(539,"Land Treaty Hall",B.MeetingHouse,"Keep a protection agreement","agreements",E.Influence),
        new(540,"Park Lodge",B.Marketplace,"Guide a party","tours",E.Trade),
        new(541,"Tree Nursery",B.Farm,"Grow a new stand","stands",E.Timber),
        new(542,"Adaptation Office",B.CivicOffice,"Prepare a region for a season","seasons",E.Recovery),
        new(543,"Rationing Office",B.CivicOffice,"Complete a low-use day","savings",E.Harvest),
        new(544,"Catchment Station",B.Dock,"Observe a clean shift","clean",E.Growth),
        new(545,"Planning Studio",B.CivicOffice,"Certify a compact town","districts",E.Housebuilding),
        new(546,"Drive Exchange",B.Toolworks,"Commission a renewable drive","transitions",E.Research),
        new(547,"Wildlife Corridor Office",B.Watchtower,"Connect woodland","habitats",E.Influence),
        new(548,"District Remediation Lab",B.ResearchInstitute,"Rehabilitate an industrial site","sites",E.Growth),
        new(549,"Environmental Field Station",B.School,"Finish a regional study","studies",E.Research),
        new(550,"Welfare Inspectorate",B.Farm,"Inspect animal protection","inspections",E.Happiness)
    ];
}
