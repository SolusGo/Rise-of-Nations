using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] NomadSites()=>
    [
        new(501,"Cold-weather research tents",B.School,"Return a field study","reports",E.Research),
        new(502,"Caravan cisterns",B.Marketplace,"Complete a trading crossing","crossings",E.Trade),
        new(503,"Frontier survey wagons",B.CivicOffice,"Extend a frontier survey","districts",E.Construction),
        new(504,"Portable service wagons",B.MeetingHouse,"Relocate a travelling service","moves",E.Recovery),
        new(505,"Oasis access tents",B.CivicOffice,"Agree temporary resource access","leases",E.Storage),
        new(506,"Seasonal riding grounds",B.MeetingHouse,"Assemble two households","assemblies",E.March),
        new(507,"Royal travelling pavilion",B.CivicOffice,"Convene a travelling court","sessions",E.Influence),
        new(508,"Caravan ballot hall",B.MeetingHouse,"Honour a seasonal ballot","mandates",E.Happiness),
        new(509,"Pasture circuit lodge",B.CivicOffice,"Complete a grazing circuit leg","drives",E.Harvest),
        new(510,"Travelling shop yard",B.Marketplace,"Complete a mobile sale","sales",E.Trade),
        new(511,"Travelling book depot",B.School,"Complete an exchange of lessons","lessons",E.Research),
        new(512,"Portable guild forge",B.Marketplace,"Complete a workshop contract","contracts",E.Industry),
        new(513,"Shelter caravan station",B.MeetingHouse,"Escort an unhoused resident","arrivals",E.Recovery),
        new(514,"Seasonal net depot",B.Marketplace,"Establish a mobile fishery","camps",E.Foraging),
        new(515,"Pilgrim waystation",B.MeetingHouse,"Complete a three-stop journey","journeys",E.Influence)
    ];
}

internal static class SeatNomadRules
{
    internal static void Validate(SeatState s)
    {
        int R(string key)=>s.Read(key);
        void Check(bool valid){if(!valid)throw new InvalidDataException($"Invalid itinerary accounts for {s.Number}.");}
        void Limit(string key,int max)=>Check((uint)R(key)<=(uint)max);
        foreach(var entry in s.Accounts)Check(entry.Value>=0);
        Check(SeatNomadAfter.Valid(s));
        Limit("delay",12);Limit("charter",1);Limit("reserve",2);
        bool active=R("until")!=0;
        Check(R("appointed")==(active?1:0));
        if(active)Check(R("carrier")>0&&R("to")>0&&R("charter")>0&&R("carrier")!=R("rider"));
        switch(s.Number)
        {
            case 501:Limit("fuel",24);break;
            case 502:Limit("water",14);Limit("wells",2);break;
            case 503:Limit("focus",2);break;
            case 504:Limit("office",2);Limit("plan",2);Limit("service",10);break;
            case 505:Limit("resource",2);Limit("access",8);break;
            case 506:Check(!active||R("rider")>0);break;
            case 507:Limit("motion",2);Limit("agenda",2);Limit("session",9);break;
            case 508:Limit("votes",10);Check(R("yes")<=R("votes")&&(!active||R("rider")>0));break;
            case 509:Limit("drive",1);Check(R("lease")==0||R("lease")!=R("origin"));break;
            case 510:Limit("price",4);Limit("cargo",1);break;
            case 511:Check(R("lessons")<=R("visits"));break;
            case 512:Limit("lastrepair",28);break;
            case 513:Limit("cohesion",100);Check(!active||R("rider")>0);break;
            case 514:Limit("fishing",9);Limit("mended",1);break;
            case 515:Limit("leg",3);Limit("stops",3);Check(!active||R("leg")>0&&R("stops")==3);break;
        }
    }
}
