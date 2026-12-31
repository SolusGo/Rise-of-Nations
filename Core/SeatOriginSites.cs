using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] OriginSites() =>
    [
        new(656,"Chapters House",B.School,"a published chapter","chapters",E.Research),
        new(657,"Forecast Exchange",B.CivicOffice,"a triggered contingency","prevented",E.Food),
        new(658,"Frontier Register",B.Barracks,"a recorded territorial gain","gains",E.March),
        new(659,"House of Generations",B.MeetingHouse,"a coming of age witnessed during the vigil","generations",E.Influence)
    ];
}
