using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;
public static partial class SeatFacilities
{
    internal static SeatFacility[] MaritimeSites()=>
    [
        new(516,"Hull Design Office",B.Shipyard,"Open a hull design office","book",E.Shipbuilding),
        new(517,"Free Port Customs Office",B.Dock,"Issue a free-port charter","book",E.Trade),
        new(519,"Admiralty Theatre Office",B.Dock,"Establish naval theatres","book",E.Training),
        new(520,"Mobile Council Quay",B.Dock,"Charter a floating office","book",E.Influence),
        new(521,"Merchant City Exchange",B.Marketplace,"Form a merchant league","book",E.Trade),
        new(522,"Island Assembly Chamber",B.MeetingHouse,"Charter an island assembly","book",E.Happiness),
        new(523,"Harbour Light Station",B.Dock,"Charter harbour lights","book",E.Sailing),
        new(524,"Naval Reserve Workshop",B.Shipyard,"Specialise a naval arsenal","book",E.Shipbuilding),
        new(525,"Pearl Bed Registry",B.Dock,"License pearl beds","book",E.Trade),
        new(526,"Waterway Scheduling Office",B.Dock,"Establish waterway obligations","book",E.Hauling),
        new(527,"Fleet Conservation Office",B.Dock,"Fund the fleet transition","book",E.Research),
        new(528,"Regional Sailing Exchange",B.Dock,"Fund maritime timetables","book",E.Trade),
        new(529,"Discovery Chart Room",B.Dock,"Fund a discovery commission","book",E.Scouting),
        new(530,"Survivor Reception Quay",B.Dock,"Fund a relief watch","book",E.Recovery),
        new(531,"Harbourmaster’s Berth Office",B.Dock,"Charter a berth authority","book",E.Trade),
        new(532,"Coastal Fisheries Watch",B.Dock,"Issue fishing licences","book",E.Harvest),
        new(533,"Coastal Observation Laboratory",B.Dock,"Fund a coastal observation station","book",E.Research),
        new(534,"Marine Engineering School",B.Shipyard,"Charter the engineering academy","book",E.Repairs),
        new(535,"Island Public Service Office",B.CivicOffice,"Fund inter-island public services","book",E.Happiness)
    ];
}
internal static class SeatMaritimeRules
{
    public static void Validate(SeatState s)
    {
        if(s.Number is <516 or 518 or >535)return;
        int V(string k)=>s.Read(k);
        void Check(bool ok){if(!ok)throw new InvalidDataException($"Invalid maritime register #{s.Number}.");}
        Check(s.Accounts!=null && s.Accounts.Values.All(x=>x is >=0 and <=1000000) && V("book")<=1 && V("risk")<=1 &&
            V("stage")<=3 && V("days")<=16 && V("benefit")<=6);
        bool idle=V("days")==0,port=V("port")>0,ship=V("ship")>0,crew=ship && V("sailor")>0;
        Check(idle || V("book")==1);
        Check(SeatMaritimeReceipt.Valid(s));
        switch(s.Number)
        {
            case 516:Check(Enum.IsDefined((VesselKind)V("class")) && V("classes")<=31 && V("rush")<=1 && (idle || port && V("first")>0));break;
            case 517:Check(V("wait")<=5 && (idle || port && V("sale")>0 && V("partner") is >0 and <=WorldSettings.MaximumNations));break;
            case 519:Check(V("duty")<=3 && (idle || crew && port));break;
            case 520:Check(idle || crew && V("last")>0);break;
            case 521:Check(idle || port && V("partnerPort")>0 && V("port")!=V("partnerPort") && V("sale")>0);break;
            case 522:Check(V("policies")<=3 && (idle || V("policy") is 1 or 2 && V("member")>0 && V("island")>0));break;
            case 523:Check(V("oil")<=15 && V("outside")<=1 && V("storm")<=1 && (idle || port && ship));break;
            case 524:Check(V("reserve")<=10 && V("branch")<=1 && Enum.IsDefined((VesselKind)V("kind")) &&
                (idle || port && V("first")>0 && V("crew")>0));break;
            case 525:Check(V("bed")<=100 && V("closed")<=5 && V("days")<=2 && (idle || port));break;
            case 526:Check(V("direction")<=1 && V("extended")<=1 && (idle || ship && port && V("lower")>0 && V("port")!=V("lower")));break;
            case 527:Check(V("converted")<=1 && V("pressure")<=10 && (idle || crew && port && V("stage") is 1 or 2));break;
            case 528:Check(V("goods")<Nation.ResourceCount && V("goods")!=(int)Resource.Gold && V("units")<=8 &&
                (idle || port && ship && V("units")>0 && V("to")>0 && V("to")!=V("port")));break;
            case 529:Check(V("frontier")<=1 && (idle || crew && port && V("stage") is 1 or 2 && V("x")<=200000 && V("y")<=200000));break;
            case 530:Check(idle || ship);break;
            case 531:Check(V("served")<=3 && V("navy")<=1 && V("queue")<=6 && (idle || ship && port));break;
            case 532:Check(idle || ship && port && V("shoal")>0);break;
            case 533:Check(V("samples")<=3 && (idle || ship && port && V("scientist")>0));
                for(int i=0;i<V("samples");i++)Check(V("sx"+i) is >0 and <=200000 && V("sy"+i) is >0 and <=200000);break;
            case 534:Check(V("lessons")<=2 && (idle || crew && port && V("stage")>0 && V("minimum")>0));break;
            case 535:Check(V("coverage")<=3 && (idle || port && V("island")>0));break;
        }
    }
}
public sealed partial class NationPolicy
{
    internal static void MaritimeEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        bool active=V("days")>0;
        if(V("risk")>0){change(E.Trade,-.07f);return;}
        if(V("charterDays")>0)change(SeatMaritimeReceipt.Benefit(s.Number),.08f);
        switch(s.Number)
        {
            case 516 when active:change(E.Shipbuilding,V("rush")==1?.17f:.09f);change(E.Industry,V("rush")==1?-.09f:-.03f);break;
            case 517:if(active)change(E.Trade,.08f);change(E.Influence,.02f*Math.Min(5,V("visits")));break;
            case 519:change(E.Training,.03f*Math.Min(4,V("promotions")));break;
            case 520 when active:change(E.Influence,.12f);change(E.Hauling,-.06f);break;
            case 521 when V("benefit")>0:change(E.Trade,.09f);change(E.Hauling,.08f);break;
            case 522 when V("benefit")>0:if(V("policy")==1)change(E.Happiness,3);else change(E.Trade,.12f);break;
            case 523 when active && V("oil")>0:change(E.Sailing,.12f);break;
            case 524 when active:change(E.Industry,-.06f);break;
            case 525:change(E.Influence,.02f*Math.Min(6,V("pearls")));if(V("closed")>0)change(E.Trade,-.06f);break;
            case 526 when active:change(E.Hauling,V("direction")==1?.11f:.06f);break;
            case 527:
                if(V("converted")==0 && active)change(E.Trade,.08f);
                else change(E.Research,.04f*Math.Min(4,V("research")));break;
            case 528:change(E.Trade,.03f*Math.Min(4,V("voyages")));break;
            case 529:change(E.Scouting,.04f*Math.Min(4,V("returns")));if(active)change(E.Upkeep,.03f);break;
            case 530:if(active)change(E.Sailing,.07f);change(E.Recovery,.04f*Math.Min(3,V("rescues")));break;
            case 531:change(E.Trade,.02f*Math.Min(5,V("calls"))-.03f*V("queue"));break;
            case 532:change(E.Harvest,.02f*Math.Min(5,V("catches")));break;
            case 533:change(E.Research,.03f*Math.Min(5,V("missions")));break;
            case 534:change(E.Repairs,.04f*Math.Min(4,V("graduates")));break;
            case 535:change(E.Happiness,Math.Min(4,V("rounds")));if(active)change(E.Hauling,-.04f);break;
        }
    }
}
