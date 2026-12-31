using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] HospitalitySites() =>
    [
        new(454,"Contributors Kitchen",B.MeetingHouse,"Share a meal","servings",E.Happiness),
        new(455,"Guest Dining Hall",B.Marketplace,"Complete a two-night stay","stays",E.Trade),
        new(456,"Seasonal Fish Counter",B.Dock,"Serve the catch","plates",E.Sailing),
        new(457,"Plant Supper Club",B.Farm,"Serve three plant courses","menus",E.Growth),
        new(458,"Praline Workshop",B.Marketplace,"Box an order","batches",E.Influence),
        new(459,"Frozen Dessert Parlour",B.Marketplace,"Serve frozen desserts","scoops",E.Trade),
        new(460,"Preservation Vault",B.Farm,"Supply a contract","deliveries",E.Storage),
        new(461,"Farm Supper Hall",B.Farm,"Serve the harvest","harvests",E.Harvest),
        new(462,"Cookery Arena",B.MeetingHouse,"Judge two entries","contests",E.Influence),
        new(463,"Exchange Kitchen",B.Marketplace,"Serve a guest recipe","cuisines",E.Trade),
        new(464,"Relief Kitchen",B.MeetingHouse,"Feed a priority resident","recipients",E.Recovery),
        new(465,"National Catering Office",B.CivicOffice,"Complete a scheduled order","contracts",E.Hauling)
    ];
}
