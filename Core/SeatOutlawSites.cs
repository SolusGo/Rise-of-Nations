using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] OutlawSites()=>
    [
        new(466,"Camp speakers’ lodge",B.MeetingHouse,"Fulfil a territorial compact","pacts",E.Happiness),
        new(467,"Civil writ office",B.CivicOffice,"Complete a witnessed hearing","returns",E.Scouting),
        new(468,"Independent captains’ hall",B.Marketplace,"Divide expedition proceeds","shares",E.Sailing),
        new(469,"Recovery arbitration court",B.CivicOffice,"Certify recovered materials","claims",E.Repairs),
        new(470,"Charter arbitration house",B.Marketplace,"Resolve a contested trade round","settlements",E.Trade),
        new(471,"Hall of masks",B.MeetingHouse,"Fulfil a guild assignment","tasks",E.Influence),
        new(472,"Truce pavilion",B.MeetingHouse,"Ratify a truce","truces",E.Recovery),
        new(473,"Price review chamber",B.Marketplace,"Conclude a stable session","sessions",E.Trade),
        new(474,"Syndicate harbour office",B.CivicOffice,"Muster both crews","convoys",E.Shipbuilding),
        new(475,"Exhibition ring",B.MeetingHouse,"Judge a title exhibition","bouts",E.Happiness)
    ];
}

internal static class SeatOutlawRules
{
    internal static void Validate(SeatState s)
    {
        int R(string key)=>s.Read(key);
        void Check(bool valid){if(!valid)throw new InvalidDataException($"Invalid charter accounts for {s.Number}.");}
        void Limit(string key,int max)=>Check((uint)R(key)<=(uint)max);
        Check(OutlawCases.Valid(s));
        Limit("stress",12);
        switch(s.Number)
        {
            case 466:Limit("camp",1);Limit("loyalty",100);Limit("term",9);Limit("quiet",9);break;
            case 467:Check(R("due")==0||R("subject")>0&&R("subject")!=R("witness"));break;
            case 468:Limit("purse",12);Check(R("purse")%2==0);Check(R("first")==0||R("first")!=R("second"));break;
            case 469:Limit("licence",1);Limit("bid",5);Limit("award",1);break;
            case 470:Limit("broker",1);Limit("dispute",12);Limit("partner",WorldSettings.MaximumNations);break;
            case 471:Limit("job",3);Limit("standing",10);Limit("seals",7);Check(R("envoy")==0||R("envoy")!=R("patron"));break;
            case 472:Limit("pine",10);Limit("river",10);break;
            case 473:Limit("permit",1);Limit("volume",3);Limit("strain",12);Limit("trade",6);break;
            case 474:Limit("flags",1);Check(R("due")==0||R("port")!=R("destination")&&R("one")!=R("two"));break;
            case 475:Limit("rules",1);Limit("practice0",6);Limit("practice1",6);Limit("fatigue",10);Check(R("holder")==0||R("holder")!=R("challenger"));break;
        }
    }
}
