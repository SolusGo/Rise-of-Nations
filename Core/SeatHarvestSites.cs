using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] HarvestSites()=>
    [
        new(301,"Regional Export Bureau",B.Marketplace,"Deliver an export quota above meal reserves","quotas",E.Trade),
        new(302,"Companion Crop School",B.School,"Sustain a productive pair of crops","guilds",E.Harvest),
        new(303,"Living Seed Repository",B.School,"Replant a field with stored seed","recoveries",E.FarmBuilding),
        new(304,"Livestock Fairground",B.Marketplace,"Clear a funded livestock lot","sales",E.Hauling),
        new(305,"Canal Water Court",B.CivicOffice,"Deliver irrigation water to connected farmland","turns",E.Harvest),
        new(306,"Protected Growing House",B.School,"Harvest a sheltered crop","batches",E.Food),
        new(307,"Terrace Survey Hall",B.CivicOffice,"Complete a sloping terrace","terraces",E.FarmBuilding),
        new(308,"Cellar Growers’ Hall",B.Marketplace,"Harvest fresh mushrooms","flushes",E.Storage),
        new(309,"Orchard Teaching Cloister",B.School,"Graduate a cultivation apprentice","graduates",E.Research),
        new(310,"Harvest Assembly Grounds",B.MeetingHouse,"Hold a feast above protected reserves","feasts",E.Happiness)
    ];
}

internal static class SeatHarvestRules
{
    internal static void Validate(SeatState s)
    {
        int R(string key)=>s.Read(key);
        void Check(bool valid){if(!valid)throw new InvalidDataException($"Invalid rural accounts for {s.Number}.");}
        void Limit(string key,int max)=>Check((uint)R(key)<=(uint)max);
        HarvestReserves.Validate(s);
        Limit("stress",12);
        switch(s.Number)
        {
            case 301:Check(R("quota") is 0 or 4 or 8 or 12);Limit("gathered",12);Limit("extension",6);break;
            case 302:Limit("soil",12);Check(R("anchor")==0||R("anchor")!=R("neighbour"));break;
            case 303:Limit("seeds",7);Limit("archive",1);Limit("loss",3);break;
            case 304:Limit("feed",24);break;
            case 305:Limit("turn",1);Limit("silt",12);Limit("depth",1);Check(R("first")==0||R("first")!=R("second"));break;
            case 306:Limit("heat",16);Limit("crop",2);Limit("growth",5);break;
            case 307:Limit("grade",100);Limit("wall",10);Limit("work",8);break;
            case 308:Limit("moisture",8);Limit("fruiting",4);break;
            case 309:Limit("practice",9);Check(R("due")==0||R("master")>0&&R("master")!=R("student"));break;
            case 310:Limit("joy",6);Limit("surplus",24);Limit("seasons",15);break;
        }
    }
}
