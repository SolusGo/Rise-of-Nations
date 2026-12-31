using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] PersonaSites()=>
    [
        new(682,"Three Discipline Arena",B.MeetingHouse,"Launch a competition calendar","charter",E.Influence),
        new(683,"Small Nation Fund",B.CivicOffice,"Open an underdog fund","charter",E.Growth),
        new(684,"Rivals’ Register",B.MeetingHouse,"Keep a rivalry register","charter",E.Influence),
        new(685,"Teacher’s Civic Hall",B.School,"Open personal tuition","charter",E.Research),
        new(686,"Prototype Test Shop",B.Toolworks,"Establish an inventor workshop","charter",E.Industry),
        new(687,"Eight Volume Archive",B.School,"Found a history office","charter",E.Research),
        new(688,"Horizon Design Office",B.CivicOffice,"Establish a vision office","charter",E.Construction),
        new(689,"Adversity Field School",B.MeetingHouse,"Establish a resilience course","charter",E.Recovery),
        new(690,"Six Precedents Court",B.CivicOffice,"Establish a rulings register","charter",E.Influence),
        new(691,"Expanding Congress Hall",B.CivicOffice,"Found a joint congress","charter",E.Trade),
        new(692,"Personal Matching Trust",B.Marketplace,"Create a public trust","charter",E.Happiness),
        new(693,"Cultivated Path Office",B.Farm,"Found public gardens","charter",E.Harvest),
        new(694,"Reform Campaign Hall",B.MeetingHouse,"Adopt a reform charter","charter",E.Influence),
        new(695,"Origin Memoir Archive",B.School,"Record a personal origin","charter",E.Influence)
    ];
}

internal static class SeatPersonaRules
{
    internal static int Completed(SeatState s)=>s.Read(s.Number switch
    {
        682=>"disciplines",683=>"upsets",684=>"duels",685=>"alumni",686=>"patents",687=>"records",
        688=>"visions",689=>"crises",690=>"precedents",691=>"summits",692=>"gifts",693=>"gardens",
        694=>"phases",695=>"achievements",_=>""
    });
    public static void Validate(SeatState s)
    {
        if(s.Number is <682 or >695)return;
        int V(string k)=>s.Read(k);
        void Check(bool ok){if(!ok)throw new InvalidDataException($"Invalid Persona register #{s.Number}.");}
        Check(s.Accounts!=null && s.Accounts.Values.All(x=>x is >=0 and <=1000000) && V("charter")<=1 && V("risk")<=1 && V("days")<=18);
        bool idle=V("days")==0;
        Check(idle || V("charter")==1);
        Check(V("shared")<=Completed(s));
        Check(V("country")<=WorldSettings.MaximumNations && V("extra")<=1 && V("benefit")<=8 && (idle || V("leader")>0));
        Check(V("practice")<=1 && V("support")<=8 && V("room")<=1 && V("sessions")<=2);
        if(!idle && V("practice")==1)
        {
            Check(s.Number is 683 or 684 or 691 && V("facilitator")>0 && V("site")>0 && V("days")<=6);
            idle=true;
        }
        switch(s.Number)
        {
            case 682:Check(V("event")<=3 && V("mask")<=7 && (idle || V("event")>0 && V("goal")>0));break;
            case 683:Check(V("housing")<=6 && V("momentum")<=12 && (idle || V("country")>0 && V("target")>V("base")));break;
            case 684:Check(V("sponsor")<=1 && V("streak")<=V("duels") && (idle || V("country")>0 && V("rival")>0 && V("patron")>0));break;
            case 685:Check(V("lessons")<=7 && V("prominent")<=V("alumni") && (idle || V("student")>0 && V("site")>0));break;
            case 686:Check(V("fieldTrial")<=1 && V("portfolio")<=7 && V("model")<=3 && (idle || V("model")==V("product")+1 && V("site")>0));break;
            case 687:Check(idle || V("event")>0 && V("reader")>0 && V("site")>0);break;
            case 688:Check(idle || V("first")>0 && (B)V("kind") is B.School or B.University or B.Windmill or B.Marketplace or B.Foundry);break;
            case 689:Check(V("skills")<=7 && V("stable")<=2 && V("type")<=3 && (idle || V("type")>0));break;
            case 690:Check(V("upheld")<=5 && V("verdict")<=3 && Enumerable.Range(0,6).All(i=>V("ruling"+i)<=3) && (idle || V("verdict")>0));break;
            case 691:Check(V("last")<=4 && V("wait")<=2 && (idle || Enumerable.Range(0,Math.Min(4,2+V("summits"))).All(i=>V("member"+i) is >0 and <=WorldSettings.MaximumNations)));break;
            case 692:Check(V("gifts")<=V("personal") && (idle || V("partner")>0 && V("site")>0));break;
            case 693:Check(V("fieldTrial")<=1 && V("harvests")<=6 && (idle || V("grower")>0 && V("site")>0 && V("start")>0 && V("site")!=V("start")));break;
            case 694:Check(V("backing")<=3);break;
            case 695:Check(V("readings")<=V("achievements") && V("origin")<=3 && V("chapter")<=3 && V("story")<=15 && V("achievements")==Enumerable.Range(0,4).Count(i=>(V("story")&(1<<i))!=0));break;
        }
    }
}
public sealed partial class NationPolicy
{
    internal static void PersonaEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        if(V("risk")>0){change(E.Influence,-.08f);return;}
        bool active=V("days")>0,benefit=V("benefit")>0;
        if(V("support")>0)change(s.Number==683?E.Housebuilding:s.Number==684?E.Harvest:E.Influence,.08f);
        if(V("practice")==1 && active)return;
        switch(s.Number)
        {
            case 682:if(benefit)change(E.Influence,.12f);if(active)change(E.Trade,-.04f);break;
            case 683:if(active)change(E.Growth,.08f);if(V("housing")>0)change(E.Housebuilding,.15f);break;
            case 684:
                if(active)
                {
                    change(E.Housebuilding,.09f);
                    if(V("sponsor")==1){change(E.Growth,.25f);change(E.Trade,-.08f);}
                }
                if(benefit)change(E.Influence,.13f);
                break;
            case 685:if(active)change(E.Research,.08f);change(E.Happiness,Math.Min(4,V("prominent")));break;
            case 686:if((V("portfolio")&1)>0)change(E.Harvest,.08f);if((V("portfolio")&2)>0)change(E.Timber,.08f);if((V("portfolio")&4)>0)change(E.Quarrying,.08f);break;
            case 687:if(benefit)change(E.Research,.14f);break;
            case 688:if(active){change(E.Construction,.14f);change(E.Trade,-.06f);};break;
            case 689:if((V("skills")&1)>0)change(E.Food,.08f);if((V("skills")&2)>0)change(E.Influence,.08f);if((V("skills")&4)>0)change(E.Recovery,.08f);break;
            case 690:for(int i=0;i<6;i++){int v=V("ruling"+i);if(v==0)continue;change(v==1?E.Food:v==2?E.Housebuilding:E.Trade,.025f);change(v==1?E.Trade:v==2?E.Industry:E.Influence,-.015f);};break;
            case 691:if(benefit)change(E.Trade,.12f);break;
            case 692:if(benefit)change(E.Happiness,3);break;
            case 693:if(benefit)change(E.Harvest,.14f);break;
            case 694:if(active)change(E.Trade,-.06f);if(benefit)change(E.Influence,.14f);break;
            case 695:change(E.Influence,.03f*V("achievements"));break;
        }
    }
}
