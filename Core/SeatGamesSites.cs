using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] GamesSites() =>
    [
        new(391,"Creators Workshop",B.School,"Launch an indie game","launches",E.Trade),
        new(392,"Immersion Lab",B.ResearchInstitute,"Win a virtual final","finals",E.Training),
        new(393,"Campaign Parlour",B.MeetingHouse,"Complete a campaign","campaigns",E.Happiness),
        new(394,"Qualifying Hall",B.Marketplace,"Finish a bracket","brackets",E.Influence),
        new(395,"Coaching Centre",B.School,"Graduate a competitor","graduates",E.Research),
        new(396,"Seasonal Exhibition Hall",B.Marketplace,"Hold a convention","conventions",E.Trade),
        new(397,"Playable Archive",B.University,"Restore a game","restored",E.Research),
        new(398,"Community Design Desk",B.CivicOffice,"Complete a build challenge","challenges",E.Construction),
        new(399,"Rules Workshop",B.MeetingHouse,"Adopt a variation","adoptions",E.Influence),
        new(400,"Ranked Match Hall",B.Marketplace,"Finish a ranked season","seasons",E.Influence)
    ];
}
