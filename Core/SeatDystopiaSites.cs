using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] DystopiaSites() =>
    [
        new(581,"Ministerial Budget Hall",B.CivicOffice,"Enact a budget","budgets",E.CivicBuilding),
        new(582,"Public Records Queue",B.CivicOffice,"Clear cases","cleared",E.CivicBuilding),
        new(583,"Corporate District Office",B.Marketplace,"Finance development","projects",E.Trade),
        new(584,"Policy Forecast Lab",B.ResearchInstitute,"Complete a forecast","forecasts",E.Research),
        new(585,"Ration Desk",B.MeetingHouse,"Redeem a ration","redemptions",E.Recovery),
        new(586,"Courtyard Works",B.CivicOffice,"Complete a residential block","blocks",E.Housebuilding),
        new(587,"Emergency Secretariat",B.Watchtower,"Complete an emergency mandate","terms",E.Fortification),
        new(588,"Public Polling Office",B.CivicOffice,"Audit a report","audits",E.Influence),
        new(589,"Shift Exchange",B.Toolworks,"Finish a shift pattern","shifts",E.Materials),
        new(590,"Merit Registry",B.School,"Grant a premium","promotions",E.Industry),
        new(591,"Residential Tower Office",B.CivicOffice,"Build a district tier","tiers",E.Growth),
        new(592,"Consumer Exchange",B.Marketplace,"Deliver a household order","sales",E.Trade),
        new(593,"Household Credit Desk",B.Marketplace,"Settle a loan","settlements",E.Trade),
        new(594,"Automatic Service Hall",B.CivicOffice,"Process routine cases","cases",E.CivicBuilding),
        new(595,"National Planning Office",B.CivicOffice,"Complete the sequence","plans",E.Construction)
    ];
}
