using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] NetworkSites()=>
    [
        new(341,"Highway Classification Office",B.CivicOffice,"Publish road classifications","book",E.Roadworks),
        new(342,"Intermodal Contract Office",B.FreightStation,"Fund through contracts","office",E.Hauling),
        new(343,"Runway Coordination Office",B.CivicOffice,"Establish a landing schedule","office",E.Trade),
        new(344,"Caravan Assembly Yard",B.Marketplace,"Fund a merchant caravan","permits",E.Trade),
        new(345,"Civilian Ferry Terminal",B.Dock,"Fund a civilian ferry charter","charter",E.Sailing),
        new(346,"Rail Survey Office",B.FreightStation,"Charter railway surveyors","office",E.Construction),
        new(347,"Bicycle Post",B.Marketplace,"Open a neighbourhood courier office","office",E.Happiness),
        new(348,"Freight Matching Desk",B.Dock,"License a freight brokerage","office",E.Hauling),
        new(349,"International Corridor Office",B.CivicOffice,"Fund a corridor secretariat","office",E.Trade),
        new(350,"Orbital Traffic Office",B.ResearchInstitute,"Publish orbital timetables","office",E.Research)
    ];
}
internal static class SeatNetworkRules
{
    public static void Validate(SeatState seat)
    {
        if(seat.Number is <341 or >350)return;
        int V(string k)=>seat.Read(k);
        void Check(bool valid)
        {
            if(!valid)throw new InvalidDataException($"Invalid traffic register #{seat.Number}.");
        }
        Check(seat.Accounts!=null && seat.Accounts.Values.All(x=>x is >=0 and <=1000000) &&
            V("days")<=16 && V("risk")<=1 && V("office")<=1 && V("stage")<=2);
        Check(NetworkContinuity.Valid(seat));
        bool idle=V("days")==0,route=V("from")>0 && V("to")>0 && V("from")!=V("to");
        switch(seat.Number)
        {
            case 341:Check(V("book")<=1 && V("classes")<=3 && V("wear")<=12 && V("class")<=2 && (V("class")==0 || V("road")>0));break;
            case 342:Check(idle || V("train")>0 && V("origin")>0 && V("line")>0 && V("carrier")>0 && V("goods")<Nation.ResourceCount && V("stage")>0);break;
            case 343:Check(V("depart")<1000000 && (idle || route && V("passenger")>0));break;
            case 344:Check(V("permits")<=2 && V("delay")<=1 && (idle || V("stage")>0 && V("town")>0 && V("merchant")>0 && V("guide")>0 && V("merchant")!=V("guide")));break;
            case 345:Check(V("charter")<=1 && V("returns")<=V("crossings") && (idle || route && V("passenger")>0 && V("ship")>0));break;
            case 346:Check((idle || V("track")>0) && V("length")<=240 && (V("length")==0 || route && V("steel")>0 && V("tools")>0 && V("stone")>0 && V("wood")>0));break;
            case 347:Check(V("wear")<=7 && V("express")<=1 && (idle || V("stop")>0 && V("rider")>0));break;
            case 348:Check(idle || V("carrier")>0 && V("sale")>0 && V("port")>0);break;
            case 349:Check(V("wait")<=4 && (idle || V("partner") is >=1 and <=WorldSettings.MaximumNations && V("since")>0));break;
            case 350:Check(V("days")<=3 && (idle || route && V("expiry")>0));break;
        }
    }
}
public sealed partial class NationPolicy
{
    internal static void NetworkEffects(SeatState s,Action<E,float> change)
    {
        int V(string key)=>s.Read(key);
        if(V("risk")>0){change(E.Hauling,-.06f);return;}
        if(V("extraDays")>0 && s.Number is 342 or 343 or 345 or 349 or 350)
            change(s.Number switch{342=>E.Storage,343=>E.Trade,345=>E.Shipbuilding,349=>E.Influence,_=>E.Industry},.08f);
        bool busy=V("days")>0;
        switch(s.Number)
        {
            case 341:if(V("class")==1)change(E.Repairs,.09f);if(V("class")==2)change(E.Hauling,.12f);break;
            case 342 when busy:change(E.Hauling,.09f);change(E.Industry,-.04f);break;
            case 343:change(E.Trade,.03f*Math.Min(4,V("arrivals")));break;
            case 344:if(busy)change(E.Hauling,-.05f);change(E.Trade,.03f*Math.Min(4,V("convoys")));break;
            case 345 when busy:change(E.Sailing,.12f);change(E.Shipbuilding,-.06f);break;
            case 346 when busy:change(E.Roadworks,.1f);change(E.Construction,-.03f);break;
            case 347:if(V("drops")>=3 && V("wear")<6)change(E.Happiness,2);break;
            case 348 when busy:change(E.Hauling,.11f);change(E.Trade,-.04f);break;
            case 349 when busy:change(E.Trade,.08f);change(E.Influence,-.04f);break;
            case 350:change(E.Research,.04f*Math.Min(4,V("flights")));break;
        }
    }
}
