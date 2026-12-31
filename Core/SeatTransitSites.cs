using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] TransitSites()=>
    [
        new(331,"Railway Concession House",B.Marketplace,"Complete a train service target","services",E.Industry),
        new(332,"Connecting Flights Bureau",B.CivicOffice,"Bring a traveller to an outbound transfer hub","connections",E.Influence),
        new(333,"Courier Dispatch Room",B.CivicOffice,"Complete an express or regular delivery","contracts",E.Trade),
        new(334,"Long Haul Depot",B.Marketplace,"Record a signed vehicle delivery","hauls",E.Hauling),
        new(335,"Cooperative Taxi Rank",B.Marketplace,"Complete a household ride","fares",E.Happiness),
        new(336,"Commuter Timetable Office",B.CivicOffice,"Support two attended workplace shifts","commutes",E.Housebuilding),
        new(337,"Container Clearing Hall",B.Marketplace,"Unload a registered maritime manifest","sailings",E.Trade),
        new(338,"National Post Office",B.MeetingHouse,"Deliver household correspondence","letters",E.Influence),
        new(339,"Waterway Pilot House",B.CivicOffice,"Pilot an authorised vessel into the opposite port","passages",E.Sailing),
        new(340,"Bridge Inspection Yard",B.School,"Commission a reinforced road crossing","crossings",E.Roadworks)
    ];
}

internal static class SeatTransitRules
{
    internal static void Validate(SeatState s)
    {
        int R(string key)=>s.Read(key);
        void Check(bool valid){if(!valid)throw new InvalidDataException($"Invalid transit register for {s.Number}.");}
        void Limit(string key,int max)=>Check((uint)R(key)<=(uint)max);
        Check(TransitReceipts.Valid(s));
        Limit("delay",12);
        switch(s.Number)
        {
            case 331:Limit("permits",7);Limit("coach",1);break;
            case 332:Limit("partner",WorldSettings.MaximumNations);Limit("flight",1);break;
            case 333:Limit("seals",7);Limit("rush",1);break;
            case 334:Limit("permits",7);break;
            case 335:Limit("price",3);Limit("fare",3);Limit("permits",7);Check(R("until")==0||R("carrier")!=R("rider"));break;
            case 336:Limit("interval",2);Limit("served",9);break;
            case 337:Limit("crates",4);Limit("permits",6);break;
            case 338:Limit("stamps",8);break;
            case 339:Limit("depth",5);Limit("permits",7);Check(R("from")==0||R("from")!=R("to"));break;
            case 340:Limit("span",24);Limit("safe",12);Limit("guest",WorldSettings.MaximumNations);break;
        }
    }
}
