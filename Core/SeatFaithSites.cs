using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] FaithSites() =>
    [
        new(151,"Patrons Lodge",B.Quarry,"Fund the fabric","fund",E.Construction),
        new(152,"Garden of Silence",B.School,"Complete a retreat","insights",E.Research),
        new(153,"Hall of Assent",B.CivicOffice,"Obtain joint assent","accord",E.Influence),
        new(154,"House of Reckoning",B.MeetingHouse,"Verify a public prediction","verified",E.Influence),
        new(155,"Chamber of Voices",B.MeetingHouse,"Ratify an agreement","accords",E.Happiness),
        new(156,"Covenant Registry",B.CivicOffice,"Honour a promise","terms",E.Happiness),
        new(157,"Custodians Gallery",B.Barracks,"Keep a watch","guard",E.Repairs),
        new(158,"Volunteer Scullery",B.Farm,"Serve a local meal","meals",E.Food),
        new(159,"Mission Rest House",B.MeetingHouse,"Complete a visit","visits",E.Roadworks),
        new(160,"Speakers Rostrum",B.CivicOffice,"Build a following","following",E.Influence),
        new(161,"Emergency Storehouse",B.Toolworks,"Prepare relief kits","kits",E.Recovery),
        new(162,"Meridian Observatory",B.School,"Chart the sky","charts",E.Research),
        new(163,"Habitat Wardens Post",B.Farm,"Tend the reserve","stewardship",E.Foraging),
        new(164,"Remembrance Garden",B.MeetingHouse,"Appoint a caretaker","caretaker",E.Happiness),
        new(165,"Shared Reading Room",B.School,"Fund a charter","institution",E.Research)
    ];
}
