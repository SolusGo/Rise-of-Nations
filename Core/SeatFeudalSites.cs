using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] FeudalSites()=>
    [
        new(121,"Vassal Muster Court",B.Barracks,"Deliver a territorial levy","levies",E.Training),
        new(122,"Household Provision Lodge",B.MeetingHouse,"Meet a hold’s production obligation","supplied",E.Quarrying),
        new(123,"Office of Indentures",B.CivicOffice,"Complete a hereditary service contract","fulfilled",E.Influence),
        new(124,"March Survey Office",B.School,"Grow a border settlement under commission","grown",E.Housebuilding),
        new(125,"Squires’ Armoury",B.Barracks,"Inspect an equipped knight on duty","reviews",E.Infantry),
        new(126,"Estate Labour Exchange",B.Marketplace,"Complete a manor work rotation","harvests",E.Harvest),
        new(127,"Road Concession House",B.Marketplace,"Complete the lessee’s public works","works",E.Trade),
        new(128,"Chapter and Commons Hall",B.MeetingHouse,"Complete a joint benefice","benefices",E.Recovery),
        new(129,"Castellans’ Beacon Tower",B.Barracks,"Establish a staffed beacon link","links",E.TowerDamage),
        new(130,"Barons’ Charter Hall",B.CivicOffice,"Ratify a baronial charter","ratified",E.Influence),
        new(131,"Tributary Embassy",B.CivicOffice,"Receive a tribute delivery","deliveries",E.Hauling),
        new(132,"Agricultural Land Bank",B.Marketplace,"Discharge a mortgage from actual rents","redeemed",E.Harvest),
        new(133,"Pioneers’ Registry",B.School,"Confirm a settler’s title","titles",E.Housebuilding),
        new(134,"Provincial War College",B.Barracks,"Complete a joint provincial exercise","joint",E.March),
        new(135,"Diet of the High Lord",B.MeetingHouse,"Return emergency powers in good order","releases",E.Influence)
    ];
}

internal static class SeatFeudalRules
{
    internal static void Validate(SeatState s)
    {
        void Check(bool valid)
        {
            if(!valid)throw new InvalidDataException($"Invalid feudal account for government {s.Number}.");
        }
        void Range(string key,int max)=>Check((uint)s.Read(key)<=(uint)max);
        void Distinct(string key,int slots)
        {
            var seen=new HashSet<int>();
            for(int i=0;i<slots;i++)
            {
                int id=s.Read(key+i);
                Check(id==0 || id>0 && seen.Add(id));
            }
        }
        // Vacant titles are valid across a death, migration or occupation.
        // The next dawn resolves eligibility using live campaign records.
        foreach(var pair in s.Accounts)Check(pair.Value>=0);
        switch(s.Number)
        {
            case 121:
                Distinct("lord",2);Distinct("land",2);Range("default",12);Range("excused",10);
                Distinct("retainer",2);
                for(int i=0;i<2;i++)
                {
                    bool vacant=s.Read("lord"+i)==0;
                    Check(vacant==(s.Read("land"+i)==0));
                    Range("arrearsF"+i,12);
                    if(vacant)Check(s.Read("homage"+i)==0 && s.Read("retainer"+i)==0 && s.Read("met"+i)==0 && s.Read("arrearsF"+i)==0);
                    else Check(s.Read("start"+i)>0 && s.Read("lord"+i)!=s.Read("retainer"+i));
                }
                break;
            case 122:
            {
                Distinct("house",3);Range("strain",12);Range("stores",10);Range("duty",7);
                Range("holdCovered",7);Range("holdMissed",7);Range("holdFirst",2);
                int served=s.Read("duty"),paid=s.Read("holdCovered"),missed=s.Read("holdMissed"),relief=s.Read("holdStandby");
                Check((served&paid)==0 && ((served|paid)&missed)==0);
                for(int i=0;i<3;i++)
                {
                    int speaker=s.Read("house"+i);
                    Check(speaker==0?((served|paid|missed)&(1<<i))==0:speaker!=relief);
                }
                break;
            }
            case 123:Range("contract",2);Range("days",8);Range("breach",12);Range("earned",8);break;
            case 124:Range("powers",3);Range("overreach",15);Range("survey",12);break;
            case 125:Check(s.Read("page")==0 || s.Read("lord")>0 && s.Read("lord")!=s.Read("page"));Range("lapse",12);Range("kit",12);Range("retainer",8);break;
            case 126:Range("load",3);Range("refusal",12);Range("labour",8);Range("fair",10);break;
            case 127:Range("lease",14);Range("default",12);Range("escrow",8);Range("scope",2);break;
            case 128:Range("chapter",12);Range("commons",12);Range("deed",3);Range("term",8);break;
            case 129:Range("drill",2);Check(s.Read("drill")==0 || s.Read("signalA")>0 && s.Read("signalB")>0 && s.Read("signalA")!=s.Read("signalB"));Distinct("keep",3);Distinct("warden",3);Range("links",2);Range("dark",12);Range("range",16);break;
            case 130:Distinct("baron",3);Range("charter",2);Range("seals",7);Range("privilege",10);Range("defiance",12);break;
            case 131:Range("remission",1);Range("rate",3);Range("revolt",15);Range("embassy",10);break;
            case 132:Range("loan",24);Range("missed",12);Range("acres",3);Range("holiday",8);break;
            case 133:Range("absent",10);Range("residence",20);Range("tenure",12);break;
            case 134:Range("supply",12);Range("discord",12);Range("posture",3);Range("districts",3);break;
            case 135:Range("extended",1);Range("term",10);Range("rivalry",12);Range("canvass",6);Range("full",1);break;
        }
    }
}
