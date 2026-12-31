using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] HobbySites()=>
    [
        new(716,"Quiet Colony Classroom",B.School,"Open a colony classroom","charter",E.Research),
        new(717,"Natural Climbing Office",B.MeetingHouse,"Charter the climbing community","charter",E.Scouting),
        new(718,"Aquatic Habitat Gallery",B.MeetingHouse,"Found the habitat federation","charter",E.Happiness),
        new(719,"Seasonal Bird Station",B.School,"Establish an observation society","charter",E.Scouting),
        new(720,"Garden Prize Grounds",B.Farm,"Open community garden prizes","charter",E.Harvest),
        new(721,"Miniature Rail Gallery",B.Toolworks,"Charter a model railway society","charter",E.Industry),
        new(722,"Public Sky Club",B.School,"Found a public sky club","charter",E.Research),
        new(723,"Scenic Trail Office",B.MeetingHouse,"Charter scenic trails","charter",E.Scouting),
        new(724,"Living History Troupe",B.MeetingHouse,"Found a living history troupe","charter",E.Influence),
        new(725,"Loan Cabinet Gallery",B.Marketplace,"Fund a specialist collection","charter",E.Trade),
        new(726,"Woodland Camp Office",B.LumberCamp,"Register seasonal camps","charter",E.Recovery),
        new(727,"Sustainable Casting Club",B.MeetingHouse,"Charter a sustainable fishing club","charter",E.Happiness),
        new(728,"Household Recipe Hall",B.Marketplace,"Charter a recipe exchange","charter",E.Food),
        new(729,"Landscape Album Studio",B.School,"Found the landscape album","charter",E.Scouting),
        new(730,"Pebble Crown League Hall",B.MeetingHouse,"Found a board game league","charter",E.Happiness),
        new(731,"National Reading Circle",B.School,"Charter a reading circle","charter",E.Research),
        new(732,"Municipal Cat Shelter",B.MeetingHouse,"Found a municipal cat shelter","charter",E.Happiness),
        new(733,"Companion Training Hall",B.MeetingHouse,"Establish companion training","charter",E.Recovery),
        new(734,"Public Exercise Club",B.MeetingHouse,"Open public exercise groups","charter",E.Recovery),
        new(735,"Shared Makers’ Bench",B.Toolworks,"Open a shared workshop","charter",E.Industry)
    ];
}

internal static class SeatHobbyRules
{
    internal static int PublicEvents(SeatState s)=>s.Read(s.Number switch
    {
        716=>"displays",717=>"ascents",718=>"habitats",719=>"sightings",720=>"prizes",721=>"layouts",722=>"observations",
        723=>"hikes",724=>"shows",725=>"exhibits",726=>"camps",727=>"derbies",728=>"feasts",729=>"pictures",
        730=>"games",731=>"debates",732=>"adoptions",733=>"companions",734=>"classes",735=>"projects",_=>""
    });

    public static void Validate(SeatState s)
    {
        if(s.Number is <716 or >735)return;
        int V(string k)=>s.Read(k);
        void Check(bool ok){if(!ok)throw new InvalidDataException($"Invalid Hobby register #{s.Number}.");}
        Check(s.Accounts!=null && s.Accounts.Values.All(x=>x is >=0 and <=1000000) && V("charter")<=1 && V("risk")<=1 && V("days")<=18);
        bool idle=V("days")==0;
        Check(V("hosted")<=PublicEvents(s));
        Check(idle || V("charter")==1);
        Check(V("extra")<=1 && V("benefit")<=8);bool session=V("host")>0 && V("site")>0;
        switch(s.Number)
        {
            case 716:Check(V("calm")<=100 && V("notes")<=2 && (idle || session));break;
            case 717:Check(V("access")<=1 && (idle || session));break;
            case 718:Check(V("water")<=100 && (idle || session && V("load") is 8 or 13));break;
            case 719:Check(V("season")<=3 && V("mask")<=15 && V("map")<=15 && (idle || session && (V("wild")>0 || V("station")==0)));break;
            case 720:Check(idle || session && V("rival")>0 && V("rival")!=V("host"));break;
            case 721:Check(V("scale") is 0 or 50 or 100 && V("pieces")<=12 && V("proposal")<=1 &&
                (idle || session && (V("proposal")==1?V("target")>0 && V("target")!=V("site"):V("rail")>0 && V("pieces")>=2)));break;
            case 722:Check(V("stars")<=2 && V("score")<=34 && (idle || session));break;
            case 723:Check(idle || session && V("leg")>=20);break;
            case 724:Check(idle || session && V("partner")>0 && V("event")>0);break;
            case 725:Check(V("pieces")<=6 && V("kind")<Nation.ResourceCount && (idle || session && V("visitor")>0 && V("pieces")>=2));break;
            case 726:Check(V("fuel")<=12 && V("season")<=3 && V("seasons")<=15 && (idle || session));break;
            case 727:Check(V("practice")<=1 && (idle || (V("wild")>0 || V("practice")==1 && session) && V("host")>0 && V("rival")>0 && V("host")!=V("rival")));break;
            case 728:Check(V("recipe")<=3 && V("book")<=15 && V("served")<=1 && (idle || session && V("guest")>0));break;
            case 729:Check(V("theme")<=3 && V("album")<=15 && (idle || session));break;
            case 730:Check(V("stones")<=11 && V("games")==V("wins")+V("losses") && (idle || session && V("stones")>0 && V("rival")>0));break;
            case 731:Check(V("library")<=7 && V("voices")<=2 && V("title")<=2 && (idle || session));break;
            case 732:Check(V("cat")<8 && V("comfort")<=100 && V("waiting")<=1 && V("rescued")==V("adoptions")+V("waiting") && (idle || session && V("waiting")==1));break;
            case 733:Check(V("dog")<8 && V("sessions")<=3 && (idle || session));break;
            case 734:Check(V("mask")<=7 && V("style")<=2 && V("start")<=50 && (idle || session));break;
            case 735:Check(V("craft")<=2 && V("range")<=7 && (idle || session));break;
        }
    }
}
public sealed partial class NationPolicy
{
    internal static void HobbyEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        if(V("risk")>0){change(E.Influence,-.08f);return;}
        bool active=V("days")>0,benefit=V("benefit")>0;
        switch(s.Number)
        {
            case 716:if(benefit)change(E.Research,.1f);break;
            case 717:if(benefit)change(E.Scouting,.1f);break;
            case 718:if(benefit)change(E.Happiness,3);break;
            case 719:change(E.Scouting,.02f*Math.Min(5,V("sightings")+V("surveys")));break;
            case 720:if(benefit)change(E.Harvest,.12f);break;
            case 721:change(E.Industry,.02f*Math.Min(5,V("layouts"))+.01f*Math.Min(3,V("proposals")));break;
            case 722:if(benefit)change(E.Research,.11f);break;
            case 723:if(benefit)change(E.Scouting,.12f);break;
            case 724:if(benefit)change(E.Influence,.12f);break;
            case 725:if(benefit)change(E.Trade,.12f);break;
            case 726:if(benefit)change(E.Recovery,.11f);break;
            case 727:if(benefit)change(E.Happiness,3);break;
            case 728:if(benefit)change(E.Food,.1f);break;
            case 729:if(benefit)change(E.Scouting,.1f);break;
            case 730:if(benefit)change(E.Happiness,V("wins")>V("losses")?3:1);break;
            case 731:change(E.Research,.03f*Math.Min(3,V("debates")));break;
            case 732:if(benefit)change(E.Happiness,3);break;
            case 733:if(benefit)change(E.Recovery,.12f);break;
            case 734:if(benefit)change(E.Recovery,.1f);break;
            case 735:if(benefit)change(E.Industry,.12f);break;
        }
    }
}
