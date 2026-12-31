using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] KinSites() =>
    [
        new(101,"Family Negotiation Lodge",B.MeetingHouse,"Conclude a family agreement","accords",E.Harvest),
        new(102,"Boundary Survey House",B.CivicOffice,"Settle a contested boundary","boundaries",E.Roadworks),
        new(103,"Winter Fuel Lodge",B.MeetingHouse,"Provide a warm winter day","warmDays",E.Recovery),
        new(104,"Sluice House",B.Farm,"Water working fields","watered",E.Harvest),
        new(105,"Defence Muster Hall",B.Barracks,"Meet a pledged muster","honoured",E.Fortification),
        new(106,"Teaching Hearth",B.School,"Transfer the library","transfers",E.Research),
        new(107,"Household Circle",B.MeetingHouse,"Make household visits","circles",E.Housebuilding),
        new(108,"Trial Grounds",B.Barracks,"Complete an open trial","trials",E.Training),
        new(109,"Herd Survey Office",B.School,"Complete a wildlife survey","surveys",E.Scouting),
        new(110,"Harvest Council House",B.MeetingHouse,"Rotate gathering rights","rotations",E.Foraging),
        new(111,"Ferry Landing Office",B.Marketplace,"Maintain a connected landing","returns",E.Hauling),
        new(112,"Family Obligation Archive",B.School,"Honour a family promise","kept",E.Influence),
        new(113,"Forest Wardens’ Hall",B.MeetingHouse,"Protect a forest","protected",E.Recovery),
        new(114,"Visiting House",B.MeetingHouse,"Complete a household visit","ties",E.Trade),
        new(115,"Seasonal Delegation Hall",B.CivicOffice,"Seat a delegate at the season change","seasons",E.Influence),
        new(116,"Gathering Grounds",B.MeetingHouse,"Reach a physical quorum","gatherings",E.CivicBuilding),
        new(117,"High Pass Depot",B.Marketplace,"Supply a connected valley","crossings",E.Hauling),
        new(118,"Shore Rescue Station",B.Dock,"Train a rescue crew","drills",E.Sailing),
        new(119,"House of Stories",B.School,"Hand a story to a new narrator","relays",E.Research),
        new(120,"Reciprocal Gift House",B.Marketplace,"Receive a reciprocal gift","returns",E.Trade)
    ];
}
