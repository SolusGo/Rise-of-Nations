using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] SportsSites() =>
    [
        new(371,"Floor Practice Hall",B.School,"Medal in a final","medals",E.Influence),
        new(372,"Grading Dojo",B.Barracks,"Promote a student","promotions",E.Training),
        new(373,"Lifting Platform",B.Barracks,"Break a record","records",E.Recovery),
        new(374,"Endurance Stations",B.Marketplace,"Complete a route","finishes",E.March),
        new(375,"Beach Judges Stand",B.Dock,"Hold a surfing heat","contests",E.Sailing),
        new(376,"Mountain Guesthouse",B.Marketplace,"Receive winter visitors","visitors",E.Trade),
        new(377,"Public Skate Pavilion",B.MeetingHouse,"Hold a park jam","festivals",E.Happiness),
        new(378,"Course Clubhouse",B.Marketplace,"Host a tournament","tournaments",E.Influence),
        new(379,"National Bow Range",B.Barracks,"Finish a three-range circuit","circuits",E.Archery),
        new(380,"Delegation House",B.CivicOffice,"Send a qualified team","delegations",E.Influence)
    ];
}
