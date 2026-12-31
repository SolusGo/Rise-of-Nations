using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] ExperimentSites() =>
    [
        new(737,"Yesterday Museum",B.School,"Restore an old practice","revivals",E.Construction),
        new(738,"Unfinished Hall",B.Quarry,"Supply a new wing","stages",E.CivicBuilding),
        new(739,"Tomorrow Office",B.CivicOffice,"Settle a petition","settled",E.CivicBuilding),
        new(740,"Cloud Bridge Lab",B.ResearchInstitute,"Demonstrate an idea","findings",E.Research),
        new(741,"Standing Committee Room",B.MeetingHouse,"Adopt committee minutes","minutes",E.Roadworks),
        new(742,"Hall of Whiskers",B.MeetingHouse,"Hold a court ceremony","ceremonies",E.Influence),
        new(743,"Numbered Ticket Office",B.CivicOffice,"Complete the first priority","delivered",E.Construction),
        new(744,"Champion’s Desk",B.CivicOffice,"Finish a tour","tours",E.Trade),
        new(745,"Festival Draw Stand",B.Marketplace,"Win a festival","wins",E.Happiness),
        new(746,"Contrary Council",B.CivicOffice,"Meet an inverted target","reversals",E.Happiness),
        new(747,"Night Shift Exchange",B.Toolworks,"Complete a rotation","rotations",E.Industry),
        new(748,"National Dining Room",B.Farm,"Serve guests","covers",E.Trade),
        new(749,"Survey Station",B.School,"Publish a survey","reports",E.Influence),
        new(750,"Continuity Office",B.CivicOffice,"Hold an early ballot","votes",E.CivicBuilding)
    ];
}
