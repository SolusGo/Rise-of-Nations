using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] FutureSites()=>
    [
        new(641,"Frontier Log Office",B.Watchtower,"Record a frontier survey","records",E.Scouting),
        new(642,"Identity Forum",B.MeetingHouse,"Confirm a voluntary identity","choices",E.Training),
        new(643,"Virtual Service Desk",B.CivicOffice,"Complete a service day","days",E.Hauling),
        new(644,"Policy Engine Hall",B.CivicOffice,"Adopt a recommendation","decisions",E.Influence),
        new(645,"Great Span Yard",B.Quarry,"Complete a great span","works",E.Construction),
        new(646,"Stellar Mirror Works",B.Toolworks,"Dispatch collected light","dispatches",E.Industry),
        new(647,"Founding Mission Hall",B.ResearchInstitute,"Complete a founding trial","launches",E.Research),
        new(648,"Mirror Archive",B.School,"Back up a historical event","copies",E.Storage),
        new(649,"Deep Sky Station",B.ResearchInstitute,"Record a signal","observations",E.Research),
        new(650,"Anniversary Trust",B.MeetingHouse,"Honour a promise","opened",E.Training),
        new(651,"Production Template Yard",B.Toolworks,"Install a component","used",E.Repairs),
        new(652,"Fleet Maintenance Bay",B.Toolworks,"Complete a service shift","shifts",E.Hauling),
        new(653,"Outpost Administration",B.CivicOffice,"Constitute a local council","councils",E.CivicBuilding),
        new(654,"Joint Custody Bureau",B.MeetingHouse,"Preserve a domestic record","records",E.Influence),
        new(655,"Automation Assembly",B.CivicOffice,"Ratify a transition","transitions",E.Industry)
    ];
}
