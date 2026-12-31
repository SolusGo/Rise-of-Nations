using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] CulinarySites()=>
    [
        new(442,"District bread ovens",B.Marketplace,"Complete a scheduled bake","batches",E.Food),
        new(443,"Bean roasting rooms",B.Marketplace,"Host a café gathering","cafes",E.Trade),
        new(444,"Teaching kitchen",B.School,"Invent an original recipe","recipes",E.Research),
        new(445,"Cooperative churn house",B.Marketplace,"Process collected milk","dairies",E.Storage),
        new(446,"Fishery licensing office",B.CivicOffice,"Complete a sustainable fishing season","hauls",E.Foraging),
        new(447,"Seasoning exchange",B.Marketplace,"Complete a seasoning route","routes",E.Trade),
        new(448,"Tea pavilion",B.MeetingHouse,"Host a district gathering","sessions",E.Happiness),
        new(449,"Vintage cellar",B.Marketplace,"Release a cellar lot","vintages",E.Influence),
        new(450,"Service counter",B.Marketplace,"Fill a counter order","orders",E.Hauling),
        new(451,"Critics’ dining hall",B.MeetingHouse,"Earn a favourable review","stars",E.Influence),
        new(452,"Street vendor office",B.CivicOffice,"Serve a busy pitch","stalls",E.Trade),
        new(453,"Kitchen cart yard",B.Marketplace,"Complete a mobile meal stop","stops",E.Recovery)
    ];
}

internal static class SeatCulinaryRules
{
    internal static void Validate(SeatState s)
    {
        int R(string key)=>s.Read(key);
        void Check(bool valid){if(!valid)throw new InvalidDataException($"Invalid culinary accounts for {s.Number}.");}
        void Limit(string key,int max)=>Check((uint)R(key)<=(uint)max);
        foreach(var entry in s.Accounts)Check(entry.Value>=0);
        Limit("stress",12);
        switch(s.Number)
        {
            case 442:Limit("bread",3);Limit("styles",7);Limit("delay",1);break;
            case 443:Limit("roast",3);Check(R("imports")<=R("cafes"));break;
            case 444:Limit("book",7);Check(R("recipes")==System.Numerics.BitOperations.PopCount((uint)R("book")));Check(R("due")==0||R("master")!=R("pupil"));break;
            case 445:
                Limit("wrap",1);Limit("fresh",20);Limit("survey",24);
                Check(R("survey")==0 || R("surveyPen")>0 && R("surveys")>0);
                Check((long)R("carts")+R("cartRetries")<=R("rounds") && (R("cartRetries")==0 || R("carts")>0));
                Check(R("fieldButter")<=R("butter"));
                Check(R("cartPen")==0 || R("cartPen")>0 && R("carts")>0 && R("routed")==0);
                Check(R("milk") is 0 or 3 && (R("milk")==0 || R("due")>0) && R("routed")<=R("rounds"));
                if(R("routePen")!=0)
                    Check(R("routePen")==R("milkPen") && R("due")>0 && R("agent")>0 && R("rounds")>0 &&
                        (R("milk")==0?R("routed")<R("rounds"):R("source")==R("store") && R("routed")>0));
                break;
            case 446:Limit("quota",3);Check(R("due")==0||R("quota")>0);break;
            case 447:Limit("guild",1);Limit("crated",1);Check(R("exports")<=R("routes"));break;
            case 448:Limit("style",3);Limit("served",7);for(int i=0;i<4;i++){Limit("taste"+i,3);Limit("last"+i,3);}break;
            case 449:Limit("racked",1);Limit("quality",40);Limit("press",1);Limit("sealed",1);Check(R("reserves")<=R("vintages"));break;
            case 450:Limit("standard",2);Check(R("packed")==(R("due")>0?2:0));break;
            case 451:Check(R("panel")==0||R("panel")!=R("chef")&&R("panel")!=R("critic"));Limit("practice",5);Limit("experience",3);Limit("rating",10);Check(R("due")==0||R("chef")!=R("critic"));break;
            case 452:Limit("permits",6);Check(R("moves")<=R("stalls"));break;
            case 453:Limit("box",1);Limit("kitchen",1);Check(R("due")>0?R("packed") is 2 or 3:R("packed")==0);Check(R("appointed")==(R("due")>0?1:0));break;
        }
    }
}
