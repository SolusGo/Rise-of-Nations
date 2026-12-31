using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] AgrarianSites()=>
    [
        new(291,"Planting Assembly",B.MeetingHouse,"Keep a shared planting agreement","harvests",E.Harvest),
        new(292,"Succession Nursery",B.School,"Gather fruit after a full growing year","vintages",E.Food),
        new(293,"Communal Granary Hall",B.MeetingHouse,"Grow stock under rotating custody","rounds",E.Storage),
        new(294,"Seasonal Drovers’ Hall",B.Marketplace,"Transfer grazing rights to a seasonal pasture","moves",E.Hauling),
        new(295,"Grain Treaty Exchange",B.Marketplace,"Maintain reserves during a foreign grain delivery","shipments",E.Trade),
        new(296,"Paddy Sluice Office",B.CivicOffice,"Complete an irrigated rice cycle","cycles",E.Harvest),
        new(297,"Regional Tasting Hall",B.Marketplace,"Certify a regional vintage","labels",E.Influence),
        new(298,"Estate Access Chamber",B.CivicOffice,"Complete an estate labour compact","leases",E.FarmBuilding),
        new(299,"Pollinator Nursery",B.School,"Extract honey from a flowering season","honey",E.Food),
        new(300,"Machinery Lending Office",B.Marketplace,"Complete a productive shared equipment shift","shifts",E.Hauling)
    ];
}

internal static class SeatAgrarianRules
{
    internal static void Validate(SeatState s)
    {
        int R(string key)=>s.Read(key);
        void Check(bool valid){if(!valid)throw new InvalidDataException($"Invalid rural accounts for {s.Number}.");}
        void Limit(string key,int max)=>Check((uint)R(key)<=(uint)max);
        foreach(var entry in s.Accounts)Check(entry.Value>=0);
        Limit("stress",12);
        switch(s.Number)
        {
            case 291:Limit("relieved",1);Limit("days",9);Check(R("due")==0||R("planter")>0&&R("helper")>0&&R("helper")!=R("planter"));break;
            case 292:Limit("supports",2);Check(R("supports")==0||R("pruner")>0&&R("pruner")==R("heir"));Check(R("heir")==0||R("heir")!=R("keeper"));break;
            case 293:Limit("round",6);break;
            case 294:Limit("guard",6);Check(R("guard")==0||R("drover")>0&&R("watchPen")>0);Check(R("travel")==0||R("travel")!=R("pen"));break;
            case 295:Limit("extension",1);Check(R("floor") is 0 or 5 or 10 or 15);Limit("partner",WorldSettings.MaximumNations);break;
            case 296:Limit("lined",1);Limit("lining",2);Check(R("lining")==0||R("lined")==1);Limit("sluice",1);Limit("water",10);Limit("flooded",4);break;
            case 297:Check(R("blender")==0||R("blender")!=R("grower"));Limit("quality",20);break;
            case 298:Limit("access",8);Limit("size",3);Limit("fair",6);break;
            case 299:Limit("cover",4);Limit("feed",6);Limit("nectar",12);break;
            case 300:Limit("shared",1);Check(R("assistant")==0||R("assistant")!=R("operator")&&R("shared")==1);Limit("use",2);Limit("wear",6);Limit("running",7);break;
        }
    }
}
