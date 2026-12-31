using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] EntertainmentSites()=>
    [
        new(413,"Façade Standards Bureau",B.CivicOffice,"Adopt design standards","office",E.Housebuilding),
        new(414,"Civic Sculpture Garden",B.Quarry,"Appoint a civic sculptor","artist",E.Influence),
        new(415,"Orchestral Rehearsal Hall",B.MeetingHouse,"Appoint an orchestra","strings",E.Happiness),
        new(416,"Topical Comedy Stage",B.MeetingHouse,"Book an open mic","comic",E.Happiness),
        new(417,"Festival Organising Office",B.Marketplace,"Charter a festival federation","office",E.Trade),
        new(418,"Casting Studio",B.MeetingHouse,"Fund a casting call","auditions",E.Training),
        new(419,"Architectural Conservation Trust",B.CivicOffice,"Fund the conservation trust","grants",E.Repairs),
        new(420,"Neighbourhood Mural Workshop",B.MeetingHouse,"Fund mural permits","office",E.Happiness),
        new(421,"Industry Publicity Office",B.Marketplace,"Commission a campaign","artist",E.Trade),
        new(422,"Travelling Puppet School",B.School,"Form a travelling troupe","office",E.Research),
        new(423,"Collective Writing Room",B.School,"Convene a story circle","days",E.Influence),
        new(424,"Amusement Grounds Office",B.Marketplace,"License amusement grounds","office",E.Happiness),
        new(425,"Cultural Licensing Office",B.CivicOffice,"Commission an original work","work",E.Trade)
    ];
}
internal static class SeatEntertainmentRules
{
    public static void Validate(SeatState seat)
    {
        SeatCulturalWork.Validate(seat);
        if(seat.Number is <413 or >425)return;
        int V(string key)=>seat.Read(key);
        void Check(bool ok){if(!ok)throw new InvalidDataException($"Invalid cultural programme #{seat.Number}.");}
        Check(seat.Accounts!=null && seat.Accounts.Values.All(x=>x is >=0 and <=1000000) && V("days")<=12 && V("risk")<=1 && V("office")<=1);
        bool idle=V("days")==0;
        bool Distinct(string key,int count)
        {
            var ids=new HashSet<int>();
            for(int i=0;i<count;i++)if(V(key+i)==0 || !ids.Add(V(key+i)))return false;
            return true;
        }
        switch(seat.Number)
        {
            case 413:Check(Enum.IsDefined((ArchitectureTheme)V("theme")) && V("start")<=V("facades") && (idle || V("district")>0));break;
            case 414:Check(V("forms")<=3 && V("progress")<=6 && (idle || V("artist")>0 && (V("source")>0)!=(V("model")>0)));break;
            case 415:Check(V("programmes")<=15 && V("piece")<=3 && V("pulse")<=6 && V("melody")<=6 &&
                (idle || V("strings")>0 && V("winds")>0 && V("rhythm")>0 && V("strings")!=V("winds") &&
                    V("strings")!=V("rhythm") && V("winds")!=V("rhythm")));break;
            case 416:Check(V("pressure")<=8 && V("satire")<=V("shows") && (idle || V("headline")>V("used") && V("comic")>0));break;
            case 417:Check(V("theme")<=2 && V("attendance")<=40 && V("target")<=4 && (idle || V("host")>0 && V("district")>0));break;
            case 418:Check(V("role")<=2 && V("coach")<=4 && V("auditions")<=3 && (idle || V("artist")>0));break;
            case 419:Check(V("grants")<=2 && (idle || V("site")>0));break;
            case 420:Check(V("permits")<=2 && V("themes")<=3 && V("signers")<=8 && V("votes")<=V("signers") &&
                Distinct("signature",V("signers")) && (idle || V("district")>0));break;
            case 421:Check(V("product")<Nation.ResourceCount && V("verified")<=3 && V("lift")<=8 &&
                (idle || V("target") is 1 or 4 && V("plant")>0 && V("artist")>0));break;
            case 422:Check(idle || V("district")>0 && V("artist")>0);break;
            case 423:Check(V("chapters")<=3 && Distinct("writer",V("chapters")));
                for(int i=0;i<V("chapters");i++)Check(V("story"+i)>0 && V("ending"+i) is 1 or 2);break;
            case 424:Check(V("rides")<=3 && V("wear")<=10 && V("queue")<=8 && V("fare")<=1 && Distinct("visitor",V("queue")) &&
                (V("rides")==0 || V("host")>0));break;
            case 425:Check(V("published")<=V("work") && V("adapted")<=1 && V("wait")<=5 && (idle || V("partner") is >=1 and <=WorldSettings.MaximumNations && V("writer")>0));break;
        }
    }
}
public sealed partial class NationPolicy
{
    internal static void EntertainmentEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        if(V("risk")>0){change(E.Influence,-.08f);return;}
        bool active=V("days")>0;
        switch(s.Number)
        {
            case 413:if(active)change(E.Construction,-.07f);change(E.Housebuilding,.03f*Math.Min(4,V("districts")));break;
            case 414:change(E.Influence,.025f*Math.Min(5,V("statues")));break;
            case 415:if(active)change(E.Training,-.04f);change(E.Happiness,Math.Min(4,V("concerts")));break;
            case 416:change(E.Influence,.025f*Math.Min(4,V("satire")));break;
            case 417:if(active)change(E.Trade,.1f);change(E.Happiness,Math.Min(4,V("rotations")));break;
            case 418:change(E.Training,.03f*Math.Min(4,V("roles")));break;
            case 419:change(E.Repairs,.03f*Math.Min(5,V("conserved")));break;
            case 420:change(E.Happiness,Math.Min(4,V("murals")));break;
            case 421:if(active)change(E.Industry,-.04f);if(V("lift")>0)change(E.Trade,.16f);break;
            case 422:change(E.Research,.03f*Math.Min(4,V("visits")));if(active)change(E.Hauling,-.05f);break;
            case 423:change(E.Influence,.03f*Math.Min(4,V("volumes")));break;
            case 424:if(V("rides")>0)change(E.Happiness,V("rides"));break;
            case 425:change(E.Trade,.03f*Math.Min(4,V("exports")));break;
        }
    }
}
