using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] LegionSites()=>
    [
        new(166,"Brotherhood Practice Range",B.Barracks,"Record a qualifying trial score","qualified",E.Archery),
        new(167,"Border Relief Office",B.Barracks,"Relieve a company on station","reliefs",E.March),
        new(168,"Fortress Operations Room",B.CivicOffice,"Integrate a fortified defence zone","ready",E.TowerDamage),
        new(169,"House of Company Vows",B.MeetingHouse,"Complete a company vow","honours",E.Recovery),
        new(170,"Contract Muster Hall",B.Marketplace,"Earn a private guard payment","fees",E.Trade),
        new(171,"Militia Muster Yard",B.Barracks,"Return volunteers after a term","returned",E.Fortification),
        new(172,"Household Guard Quarters",B.Barracks,"Complete a day of close protection","coverage",E.Recovery),
        new(173,"Siege Design Workshop",B.School,"Certify a siege engineer","engineers",E.Siege),
        new(174,"Service Franchise Registry",B.CivicOffice,"Record a decision by service vote","resolutions",E.Influence),
        new(175,"Territorial Ranger Station",B.School,"Relay a dispersed patrol report","reports",E.Scouting),
        new(176,"Officer Examination Hall",B.University,"Graduate an officer candidate","graduates",E.Training),
        new(177,"Expedition Commissariat",B.Marketplace,"Complete the outward and return stages","expeditions",E.Hauling),
        new(178,"Veterans’ Land Commission",B.MeetingHouse,"Settle an eligible former soldier","settled",E.Housebuilding)
    ];
}

internal static class SeatLegionRules
{
    internal static void Validate(SeatState s)
    {
        void Check(bool ok){if(!ok)throw new InvalidDataException($"Invalid armed service ledger {s.Number}.");}
        void Range(string key,int limit)=>Check((uint)s.Read(key)<=(uint)limit);
        void People(string prefix,int count)
        {
            var seen=new HashSet<int>();
            for(int i=0;i<count;i++)if(s.Read(prefix+i)>0)Check(seen.Add(s.Read(prefix+i)));
        }
        foreach(var pair in s.Accounts)Check(pair.Value is >=0 and <=1000000);
        void Linked(string state,params string[] keys)
        {if(s.Read(state)>0)foreach(string key in keys)Check(s.Read(key)>0);}
        Range("strain",12);
        switch(s.Number)
        {
            case 166:Range("school",3);Range("distance",2);Range("score",100);Range("practice",5);Linked("matches","champion");break;
            case 167:Range("sector",4);Range("days",20);Range("watch",10);Range("survey",10);Linked("survey","surveyor");break;
            case 168:Range("readiness",5);Range("engineers",10);Range("focus",2);Range("gateDays",7);Linked("gateDays","gate","sentry","district");break;
            case 169:Range("vow",3);Range("progress",4);Range("chapter",10);Range("duties",7);Linked("duties","chapterForce");break;
            case 170:
                Range("target",6);Range("price",12);Range("served",6);Range("term",10);Range("bond",8);Range("licence",1);Range("premium",1);
                Linked("licence","witness");Linked("term","client","corps","target","price");
                if(s.Read("premium")>0)Check(s.Read("price")==6&&s.Read("target")==4&&s.Read("client")>0);
                break;
            case 171:Range("call",8);Range("registered",1);People("levy",3);break;
            case 172:Range("detail",12);Range("elite",5);Range("screen",2);break;
            case 173:Range("design",2);Range("work",6);Range("field",10);Range("fabricated",1);Range("model",2);Linked("field","certified","model");break;
            case 174:Range("franchise",2);Range("mandate",3);Range("term",12);break;
            case 175:Range("maps",12);Range("sectors",15);Range("network",4);People("ranger",3);
                Range("surveyDays",2);Range("chart",1);Linked("surveyDays","cartographer","district");break;
            case 176:Range("class",12);Range("practice",6);Range("course",2);Range("writing",2);Range("texts",1);Linked("writing","author");break;
            case 177:Range("stage",3);Range("depot",12);Range("remote",10);break;
            case 178:Range("rights",2);Range("pension",12);Range("days",20);break;
        }
    }
}
