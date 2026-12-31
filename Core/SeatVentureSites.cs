using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] VentureSites() =>
    [
        new(215,"Edition Gallery",B.Marketplace,"Release a collection","sales",E.Trade),
        new(216,"Experimental Plot",B.Farm,"Run a field trial","hours",E.FarmBuilding),
        new(217,"Tasting Kitchen",B.Windmill,"Serve diners","served",E.Food),
        new(218,"Auction Hall",B.Marketplace,"Sell a workshop lot","auctions",E.Training),
        new(219,"Process Laboratory",B.CivicOffice,"Close a mandate","resolved",E.Construction),
        new(220,"Appointments Office",B.CivicOffice,"Retain a new hire","placements",E.Industry),
        new(221,"Contract Watchroom",B.Barracks,"Provide guard coverage","covered",E.Fortification),
        new(222,"Airframe Test Bench",B.Toolworks,"Finish a flight test","airframes",E.Scouting),
        new(223,"Sailing Exchange",B.Dock,"Deliver a booked shipment","landings",E.Sailing),
        new(224,"Rostrum Workshop",B.School,"Screen an original film","films",E.Influence),
        new(225,"Group Secretariat",B.CivicOffice,"Complete a joint working day","joint",E.Industry)
    ];
}
