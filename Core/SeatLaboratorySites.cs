using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] LaboratorySites() =>
    [
        new(254,"Controller Test Cell",B.Toolworks,"Certify an automatic control","certified",E.Industry),
        new(255,"Air Sampling Station",B.CivicOffice,"Collect pollution readings","days",E.Recovery),
        new(256,"Load Testing Hall",B.Quarry,"Publish material findings","reports",E.Repairs),
        new(257,"Paired Trial Beds",B.Farm,"Compare crop stocks","comparisons",E.Harvest),
        new(258,"Observation Hide",B.School,"Publish field observations","records",E.Scouting),
        new(259,"Colony Study Hut",B.School,"Record seasonal activity","notes",E.Research),
        new(260,"Travelling Collection",B.MeetingHouse,"Curate an exhibit","exhibits",E.Influence),
        new(261,"Interpreter School",B.School,"Document a language","entries",E.Trade),
        new(262,"Disputation Hall",B.MeetingHouse,"Conclude a hearing","debates",E.CivicBuilding),
        new(263,"Expedition Outfitter",B.Toolworks,"Return a survey","returns",E.March),
        new(264,"Inventors Pavilion",B.CivicOffice,"Reward an inventor","awards",E.Housebuilding),
        new(265,"Verification Laboratory",B.School,"Replicate a study","replications",E.Research)
    ];
}
