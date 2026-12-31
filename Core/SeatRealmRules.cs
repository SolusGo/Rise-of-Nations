using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] RealmSites()=>
    [
        new(611,"Lantern Vow Hall",B.MeetingHouse,"Establish protective vows","charter",E.Recovery),
        new(612,"Three Stroke School",B.School,"Establish the inscription school","charter",E.CivicBuilding),
        new(613,"Crystal Channel Treasury",B.CivicOffice,"Found the crystal treasury","charter",E.Influence),
        new(614,"Ember Renewal Council",B.CivicOffice,"Adopt the renewal pact","charter",E.Influence),
        new(615,"Sleeping Assembly Hall",B.MeetingHouse,"Convene the dream council","charter",E.Happiness),
        new(616,"Reflected Parliament",B.CivicOffice,"Open the reflection chamber","charter",E.Influence),
        new(617,"Long Shade Office",B.CivicOffice,"Found the shadow office","charter",E.Influence),
        new(618,"Unmelting Hearth",B.LumberCamp,"Charter the winter stores","charter",E.Timber),
        new(619,"Solar Mirror Company",B.Toolworks,"Found the solar company","charter",E.Industry),
        new(620,"Lunar Workshop",B.Farm,"Adopt a lunar calendar","charter",E.Food),
        new(621,"Twelve Memory Books",B.MeetingHouse,"Found the ancestral school","charter",E.Happiness),
        new(622,"Four Landscape Schools",B.School,"Charter four schools","charter",E.Research),
        new(623,"Wild Guardian Lodge",B.Pasture,"Train guardian keepers","charter",E.Scouting),
        new(624,"Levitation Anchor Yard",B.Quarry,"Found the levitation office","charter",E.Fortification),
        new(625,"Borrowed Minute School",B.School,"Found the time school","charter",E.Construction)
    ];
}

internal static class SeatRealmRules
{
    public static void Validate(SeatState s)
    {
        if(s.Number is <611 or >625)return;
        int V(string k)=>s.Read(k);
        void Check(bool ok){if(!ok)throw new InvalidDataException($"Invalid Realm register #{s.Number}.");}
        Check(s.Accounts!=null && s.Accounts.Values.All(x=>x is >=0 and <=1000000) && V("charter")<=1 && V("risk")<=1 && V("days")<=18);
        bool idle=V("days")==0;
        Check(idle || V("charter")==1);
        Check(V("benefit")<=10);
        switch(s.Number)
        {
            case 611:Check(V("visits")<=4 && V("debt")<=1 && (idle || V("keeper")>0 && V("ward")>0 && V("keeper")!=V("ward")));break;
            case 612:Check(V("inlay")<=1);Check(V("root")<=3 && (idle || V("root")>0 && V("site")>0));break;
            case 613:Check(V("charge")<=15 && (idle || V("town")>0 && V("town")!=V("rival")));break;
            case 614:Check(V("extension")<=1);Check(V("spent")<=2 && V("rebirths")<=V("spent") && V("council")<=1 && (idle || V("keeper")>0 && V("spent")>0 && V("site")>0));break;
            case 615:Check(V("breakfast")<=1);Check(V("theme")<=4 && V("target")<=100 && (idle || V("theme")>0 && V("dreamer")>0));break;
            case 616:Check(V("reverse")<=1);Check(V("reflection")<=100 && V("mode")<=2 && (idle || V("mode")>0));break;
            case 617:Check(V("window")<=1);Check(V("shade")<=16 && (idle || V("loss") is 3 or 4));break;
            case 618:Check(V("insulation")<=3&&V("lined")<=1);Check(V("fuel")<=30 && V("frost")<=6 && (idle || V("site")>0));break;
            case 619:Check(V("share")<=1);Check(V("light")<=18 && V("flares")==V("rites")+V("shifts") && (idle || V("use") is 1 or 2));break;
            case 620:Check(V("extra")<=1);Check(V("lanterns")<=8 && (idle || V("product") is 0 or 1 && V("artisan")>0 && V("site")>0));break;
            case 621:Check(V("service")<=1 && (idle || V("person")>0 && V("site")>0 && V("narrator")>0));break;
            case 622:Check(V("adjourned")<=1);Check(V("mask")<=15 && (idle || V("mask")>0 && Enumerable.Range(0,4).All(i=>(V("mask")&(1<<i))==0 || V("seat"+i)>0)));break;
            case 623:Check(V("observed")<=5 && (idle || V("wild")>0 && V("base")>0 && V("keeper")>0));break;
            case 624:Check(V("brace")<=1);Check(V("lift")<=16 && (idle || V("site")>0 && V("yard")>0 && V("site")!=V("yard")));break;
            case 625:Check(idle && V("moments")<=6 && V("cool")<=3);break;
        }
    }
}
public sealed partial class NationPolicy
{
    internal static void RealmEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        if(V("risk")>0){change(E.Influence,-.08f);return;}
        bool active=V("days")>0,benefit=V("benefit")>0;
        switch(s.Number)
        {
            case 611:if(active)change(E.Recovery,.1f);change(E.Happiness,Math.Min(3,V("rescues")));break;
            case 612:if(active)change(V("root") switch{1=>E.Harvest,2=>E.Housebuilding,_=>E.Repairs},.12f);break;
            case 613:if(active){change(E.Influence,.12f);change(E.Trade,-.05f);};break;
            case 614:if(active)change(E.Trade,-.07f);if(benefit)change(E.CivicBuilding,.15f);break;
            case 615:if(active){if(V("theme")==4)change(E.Happiness,3);else change(V("theme") switch{1=>E.Housebuilding,2=>E.Food,_=>E.Research},.13f);change(E.Trade,-.05f);}if(benefit)change(E.Happiness,2);break;
            case 616:if(benefit)change(E.Influence,.14f);if(active)change(E.CivicBuilding,-.05f);break;
            case 617:if(active&&V("window")==0)change(E.Trade,-.08f);if(active || benefit)change(E.Influence,.14f);break;
            case 618:if(V("charter")>0)change(E.Housebuilding,.05f);if(active)change(E.Recovery,.14f);if(benefit)change(E.Happiness,3);break;
            case 619:if(active){if(V("use")==1){change(E.Happiness,3);change(E.Industry,-.08f);}else{change(E.Industry,.16f);change(E.Happiness,-2);}};break;
            case 620:if(active)change(V("product")==0?E.Harvest:E.Timber,.13f);if(benefit)change(E.Happiness,4);break;
            case 621:if(benefit){if(V("service")>0)change(E.Training,.12f);else change(E.Happiness,3);};break;
            case 622:if(active){if((V("mask")&1)>0)change(E.Quarrying,.09f);if((V("mask")&2)>0)change(E.Food,.09f);if((V("mask")&4)>0)change(E.Sailing,.09f);if((V("mask")&8)>0)change(E.IronMining,.09f);}if(benefit)change(E.Research,.13f);break;
            case 623:if(benefit)change(E.Scouting,.14f);if(active)change(E.Foraging,-.07f);break;
            case 624:if(active){change(E.TowerDamage,.16f);change(E.Quarrying,-.08f);}if(benefit)change(E.Fortification,.14f);break;
            case 625:if(V("cool")>0)change(E.Research,-.05f);break;
        }
    }
}
