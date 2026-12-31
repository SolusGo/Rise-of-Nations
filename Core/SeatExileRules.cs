using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;
public static partial class SeatFacilities
{
    internal static SeatFacility[] ExileSites()=>
    [
        new(476,"Frontier Exchange Office",B.Marketplace,"Charter trading expeditions","permits",E.Trade),
        new(477,"Chapter Reconciliation Hall",B.MeetingHouse,"Appoint a pardon sponsor","speaker",E.Influence),
        new(478,"Family Compact Hall",B.MeetingHouse,"Ratify a family compact","charter",E.Happiness),
        new(479,"Neighbourhood Welcome Office",B.MeetingHouse,"Open a welcome office","charter",E.Recovery),
        new(480,"Independent Service Registry",B.Barracks,"Fund a contract registry","charter",E.Training),
        new(481,"Property Claims Court",B.CivicOffice,"Open a disputed goods register","charter",E.Happiness),
        new(482,"Neighbourhood Bazaar",B.Marketplace,"Charter a neighbourhood bazaar","charter",E.Trade),
        new(483,"Isolated District Relief Desk",B.Marketplace,"Establish a district relief register","charter",E.Hauling),
        new(484,"Household Honours Archive",B.CivicOffice,"Register a family history","patron",E.Influence),
        new(485,"Enterprise Rehabilitation Office",B.CivicOffice,"Adopt a reform programme","charter",E.Industry)
    ];
}
internal static class SeatExileRules
{
    public static void Validate(SeatState seat)
    {
        if(seat.Number is <476 or >485)return;
        int V(string k)=>seat.Read(k);
        void Check(bool ok){if(!ok)throw new InvalidDataException($"Invalid civic return register #{seat.Number}.");}
        Check(seat.Accounts!=null && seat.Accounts.Values.All(x=>x is >=0 and <=1000000) && V("days")<=10 && V("charter")<=1 && V("risk")<=1);
        Check(ExileRestoration.Valid(seat));
        bool idle=V("days")==0;
        switch(seat.Number)
        {
            case 476:Check(V("permits")<=2 && V("chance")<=95 && V("trade")<=9 && V("brief")<=1 && V("voyages")<=V("attempts") &&
                (idle || V("trader")>0 && V("site")>0 && V("distance")>=25));break;
            case 477:Check(V("terms")<=1 && V("wait")<=4 && (idle || V("speaker")>0 && V("partner") is >0 and <=WorldSettings.MaximumNations));break;
            case 478:Check(V("elders")<=100 && V("heirs")<=100);break;
            case 479:Check(V("visits")<=3 && V("exchanges")<=V("integrated") && (idle || V("host")>0 && V("guest")>0 && V("host")!=V("guest")));break;
            case 480:Check(V("recognition")<=100 && V("client")<=WorldSettings.MaximumNations && V("standing")<=5 && V("duty")<=3 &&
                (idle || V("guard")>0 && V("town")>0));break;
            case 481:Check(V("proof")<=2 && (idle?V("lots")==0:V("lots")==2 && V("claimant")>0));break;
            case 482:Check(V("pressure")<=10 && V("admissions")<=12 && V("public")<=1 && (idle || V("host")>0 && V("site")>0));break;
            case 483:Check(V("pledge") is 0 or 2 or 6 && (idle || V("pledge")>0 && V("goods")<Nation.ResourceCount && V("town")>0 &&
                V("carrier")>0 && V("origin")>0 && V("site")>0 && V("site")!=V("origin")));break;
            case 484:Check(V("status")<=100 && (idle || V("patron")>0 && V("evidence")>V("last")));break;
            case 485:Check(V("shifts")<=2 && V("pressure")<=6 && V("collect")<=1 && seat.Read("legacy",4)+V("enterprises")==4 &&
                (idle || V("worker")>0 && V("site")>0 && V("collect")==0));break;
        }
    }
}
public sealed partial class NationPolicy
{
    internal static void ExileEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        if(V("risk")>0){change(E.Influence,-.08f);return;}
        bool active=V("days")>0;
        if(V("returnDays")>0 && s.Number is 476 or 477 or 478 or 479 or 483 or 484 or 485)
            change(s.Number switch{476=>E.Scouting,477=>E.Recovery,478=>E.Influence,479=>E.Housebuilding,483=>E.Trade,484=>E.CivicBuilding,_=>E.Industry},.08f);
        switch(s.Number)
        {
            case 476:if(active)change(E.Hauling,-.06f);if(V("trade")>0)change(E.Trade,.14f);break;
            case 477:change(E.Influence,.03f*Math.Min(4,V("pardons")));break;
            case 478:if(V("candidate")>0)change(E.Happiness,Math.Abs(V("elders")-V("heirs"))<25?2:-2);break;
            case 479:change(E.Happiness,Math.Min(4,V("integrated")));if(active)change(E.Industry,-.04f);break;
            case 480:if(V("standing")>0)change(E.Training,.12f);if(s.Read("recognition",45)<30)change(E.Trade,-.08f);break;
            case 481:change(E.Happiness,Math.Min(4,V("settled")));break;
            case 482:if(active)change(E.Trade,V("public")==1?.04f:.14f);break;
            case 483:if(active)change(E.Hauling,.12f);change(E.Influence,.02f*Math.Min(5,V("supplies")));break;
            case 484:change(E.Influence,.0015f*V("status"));break;
            case 485:change(E.Industry,.03f*V("enterprises"));if(V("collect")==1)change(E.Trade,-.08f);break;
        }
    }
}
