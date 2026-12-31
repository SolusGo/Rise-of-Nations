using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] WorkshopSites() =>
    [
        new(321,"Specialist Tool Bench",B.Toolworks,"Match a kit to demand","supplied",E.Harvest),
        new(322,"Glaze House",B.Quarry,"Fire a batch of storage jars","fired",E.Storage),
        new(323,"Cloth Exchange",B.TextileMill,"Distribute coats","clothed",E.Industry),
        new(324,"National Paper Registry",B.CivicOffice,"Supply a cabinet dispatch","issued",E.CivicBuilding),
        new(325,"Drive Assembly Hall",B.Toolworks,"Fit a commissioned drive","upgrades",E.Materials),
        new(326,"Gauge Laboratory",B.Toolworks,"Pass a tolerance test","certified",E.Repairs),
        new(327,"Reclamation Yard",B.Quarry,"Reclaim timber","recovered",E.Construction),
        new(328,"Controller Shop",B.Toolworks,"Run an automatic batch","cycles",E.Industry),
        new(329,"Inlay Gallery",B.Marketplace,"Sign a masterpiece","pieces",E.Influence),
        new(330,"Aqueduct Works",B.CivicOffice,"Finish an aqueduct section","stages",E.Growth)
    ];
}
