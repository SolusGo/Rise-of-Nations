using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] EnterpriseSites()=>
    [
        new(191,"Guild Design Studio",B.School,"Deliver a commissioned district plan","commissions",E.CivicBuilding),
        new(192,"Vehicle Proving Ground",B.Barracks,"Complete a vehicle contract","deliveries",E.Hauling),
        new(193,"Seasonal Fashion House",B.Marketplace,"Sell a locally made garment","sold",E.Trade),
        new(194,"Merchant Families’ Exchange",B.Marketplace,"Back a successful expedition","journeys",E.Sailing),
        new(195,"Cooperative Programme Office",B.CivicOffice,"Operate a compatible administrative suite","uptime",E.Research),
        new(196,"Overseas Clearing Bank",B.Marketplace,"Repatriate subsidiary profits","dividends",E.Trade),
        new(197,"Applied Technology Studio",B.University,"Launch an independently tested product","generation",E.Industry),
        new(198,"District Shop Exchange",B.Marketplace,"Complete a sale at a neighbourhood shop","sales",E.Hauling),
        new(199,"Produce Distribution Centre",B.Marketplace,"Distribute food before spoilage","portions",E.Food),
        new(200,"Furniture Design Hall",B.School,"Furnish a resident household","homes",E.Housebuilding),
        new(201,"Travellers’ Reception",B.MeetingHouse,"Host a successful overnight stay","stays",E.Influence),
        new(202,"Device Assembly Workshop",B.University,"Deliver a tested device","devices",E.Industry)
    ];
}

internal static class SeatEnterpriseRules
{
    internal static void Validate(SeatState s)
    {
        void Check(bool ok){if(!ok)throw new InvalidDataException($"Invalid enterprise account {s.Number}.");}
        void Range(string key,int limit)=>Check((uint)s.Read(key)<=(uint)limit);
        int V(string key)=>s.Read(key);
        Check(s.Accounts.Count<=128 && s.Accounts.Values.All(v=>v is >=0 and <=1_000_000));
        Range("businessDays",8);
        Check(V("businessDays")==0 || s.Number is 192 or 194 or 195 or 197 or 201 or 202);
        Check(s.Number switch
        {
            191=>V("modelShown")<=1,
            192=>V("fleet")<=2 && V("serviced")<=V("deliveries") && (V("businessDays")==0 || V("fleet")>0),
            194=>V("debate")<=2 && (V("debate")==0 || V("delegateA")>0 && V("delegateB")>0 && V("delegateA")!=V("delegateB")),
            195=>V("auditDays")<=3 && V("auditMask")<=7 && (V("auditDays")==0 || V("auditMask")>0),
            197=>V("tested")<=1 && V("replicate")<=2 && (V("replicate")==0 || V("tested")==1 && V("prototype")==1),
            198=>V("hold")<=3 && V("quote")<=3 && (V("hold")==0 || V("quote")>0 && V("counter")>0 && V("patron")>0),
            199=>V("aid")<=V("portions"),
            200=>V("visit")<=2 && (V("visit")==0 || V("tenant")>0 && V("address")>0),
            201=>V("guide")==0 || V("lodging")>0 && V("stay")>0 && V("guide")!=V("guest"),
            202=>V("rushed")<=1 && V("training")<=2 && (V("training")==0 || V("classroom")>0),
            _=>true
        });
        Range("risk",12);
        switch(s.Number)
        {
            case 191:
                Range("plan",3);Range("jury",12);Range("days",14);
                Check((V("days")>0)==(V("plan")>0));
                if(V("days")>0)Check(V("town")>0 && V("required")== (V("plan")==2?2:1));
                if(s.Guild is {} receipts)
                    Check(V("days")>0 && receipts.First>=0 && receipts.Second>=0 &&
                        (receipts.Second==0 || V("plan")==2 && receipts.First>0 && receipts.Second!=receipts.First));
                break;
            case 192:
                Range("model",3);Range("order",2);Range("parts",5);Range("deadline",12);
                Range("proven",V("generation"));Range("stages",1);Range("customer",2);
                Check((V("order")>0)==(V("deadline")>0) &&
                    (V("circuit")==0?V("stages")==0:V("order")==1 && V("parts")>0) &&
                    (V("servedMarket")==0 || V("customer")==1 && V("circuits")>0) &&
                    V("circuits")<=V("civilian"));
                break;
            case 193:
                Check(V("mended")>=V("fittings") && V("mended")<=4*V("fittings") && V("repairFees")==2*V("mended") &&
                    (V("fittings")==0)==(V("tailor")==0));
                Range("pattern",4);Range("rack",12);Range("ask",5);Range("preview",4);Range("seasons",15);
                Check(s.Read("ask",2)>0 && (V("rack")==0 || V("pattern")!=0) &&
                    System.Numerics.BitOperations.PopCount((uint)V("seasons"))<=V("sold") &&
                    (V("unveil")==0)==(V("preview")==0) && V("packed")==V("launches")+(V("preview")>0?1:0) &&
                    V("cut")%2==0 && V("woven")%2==0 && V("packed")*2<=V("cut"));
                if(V("preview")>0)
                {
                    var date=new CampaignDate(V("unveil"));
                    Check(V("rack")<=10 && date.DayOfYear==1+6*(V("preview")-1));
                }
                break;
            case 194:
                Range("house",2);Range("caravan",10);Range("investment",5);
                Range("stand",2);Range("standDone1",1);Range("standDone2",1);
                Check(V("standDone1")+V("standDone2")<=V("completedFairs") && V("permits")<=V("fairs") &&
                    V("standDone1")+V("standDone2")+(V("stand")>0?1:0)<=V("permits") &&
                    (V("stand")==0 || V("stand")==V("house") && V("fair")>0 && V("caravan")<=4 && V("standDone"+V("house"))==0));
                Check((V("caravan")==0)==(V("house")==0) &&
                    (V("fair")==0?V("firstClient")==0:V("caravan")>0 && V("investment")==1 &&
                        V("family"+V("house"))>0 && V("firstClient")!=V("family"+V("house"))) &&
                    V("completedFairs")<=V("journeys") && V("completedFairs")<=V("fairs") &&
                    V("fairSales")>=V("completedFairs")*2 &&
                    V("fairSales")+V("lostBundles")+(V("fair")==0?0:V("firstClient")==0?2:1)==V("fairs")*2);
                break;
            case 195:
                Range("rest",3);
                Check(V("repairs")==0?V("rest")==0 && V("repairA")==0 && V("repairB")==0:
                    V("repairA")>0 && V("repairB")>0 && V("repairA")!=V("repairB"));
                Range("modules",7);Range("bridge",12);Range("credit",20);Check((s.Read("active")&~s.Read("modules"))==0);break;
            case 196:
                for(int i=0;i<2;i++){Range("host"+i,WorldSettings.MaximumNations);Range("cash"+i,10000);Range("goods"+i,20);Check(V("paid"+i)%3==0 && V("paid"+i)<=3L*V("profit"+i));}
                Check(s.Read("host0")==0 || s.Read("host0")!=s.Read("host1"));break;
            case 197:Range("track",3);Range("lab",15);Range("prototype",1);Range("trials",5);break;
            case 198:Range("margin",3);Range("satisfaction",100);break;
            case 199:Range("cold",14);Range("reserve",5);Range("surplus",12);break;
            case 200:Range("frame",3);Range("cushion",1);Range("stock",5);break;
            case 201:
                Range("tariff",4);Range("stay",6);Range("room",1);Range("origin",WorldSettings.MaximumNations);
                Check(s.Read("hotel0")==0 || s.Read("hotel0")!=s.Read("hotel1"));break;
            case 202:Range("grade",4);Range("batch",8);Range("testing",5);Range("warranty",10);break;
        }
    }
}
