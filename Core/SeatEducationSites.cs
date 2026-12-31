using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] EducationSites() =>
    [
        new(267,"Faculty Council Room",B.University,"Ratify a resolution","resolutions",E.Influence),
        new(268,"District School Office",B.School,"Mark a district","districts",E.CivicBuilding),
        new(269,"Academy Admissions Office",B.School,"Graduate a student","graduates",E.Research),
        new(270,"Boarders Common Room",B.MeetingHouse,"Complete a residential term","alumni",E.Happiness),
        new(271,"Workplace Training Bay",B.Toolworks,"Certify a placement","placements",E.Training),
        new(272,"Command Classroom",B.Barracks,"Complete an exercise","exercises",E.Training),
        new(273,"Open Study Centre",B.School,"Award a certificate","completions",E.Research),
        new(274,"Apprentices Bench",B.Toolworks,"Issue guild letters","masters",E.Repairs),
        new(275,"Lending Library",B.School,"Recover a loaned book","loans",E.Research),
        new(276,"Teachers Dispatch Office",B.CivicOffice,"Teach a district class","visits",E.CivicBuilding),
        new(277,"Exchange Secretariat",B.University,"Complete a bilateral seminar","exchanges",E.Trade),
        new(278,"Bursary Registry",B.CivicOffice,"Fund a grant","awards",E.Growth),
        new(279,"Student Assembly Hall",B.MeetingHouse,"Count a student ballot","ballots",E.Housebuilding),
        new(280,"Career Transition Centre",B.School,"Complete a career change","careers",E.Training)
    ];
}
