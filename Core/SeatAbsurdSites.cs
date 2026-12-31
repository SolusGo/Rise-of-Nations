using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] AbsurdSites()=>
    [
        new(751,"Royal Attachments Office",B.CivicOffice,"Grant a permit","permits",E.Repairs),
        new(752,"Complaints Tribunal",B.MeetingHouse,"Fund a remedy","settled",E.Influence),
        new(753,"Quiet Collection Desk",B.CivicOffice,"Complete a postal service day","served",E.Recovery),
        new(754,"Introduction Society",B.MeetingHouse,"Introduce two guests","links",E.Influence),
        new(755,"Infrastructure Trophy Hall",B.CivicOffice,"Complete a district challenge","wins",E.Construction),
        new(756,"Distributed Records Office",B.School,"Assign a district office","appointments",E.Research),
        new(757,"Calendar Secretariat",B.CivicOffice,"Rotate the government","rotations",E.Harvest),
        new(758,"Road Inspectorate",B.CivicOffice,"Certify a road chain","certified",E.Hauling),
        new(759,"Minute Achievement Hall",B.MeetingHouse,"Celebrate one hundred small things","celebrations",E.Industry),
        new(760,"Numbered Service Desk",B.CivicOffice,"Serve a waiting applicant","served",E.CivicBuilding),
        new(761,"Small Favours Office",B.MeetingHouse,"Complete a favour","favours",E.Recovery),
        new(762,"National Spotlight Stage",B.MeetingHouse,"Award a personal title","wins",E.Training),
        new(763,"Guided Workshop",B.School,"Complete a lesson","lessons",E.Training),
        new(764,"Opposition Observatory",B.Watchtower,"Survive a confrontation","waves",E.Fortification),
        new(765,"Bureau of Ordinary Affairs",B.CivicOffice,"Explain an unusual incident","normal",E.Influence)
    ];
}
