using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] UtopiaSites()=>
    [
        new(566,"Living Standards Commission",B.CivicOffice,"Set wellbeing standards","charter",E.Influence),
        new(567,"Equal Access Bureau",B.Marketplace,"Open an equity audit","charter",E.Happiness),
        new(568,"Peace Observation Office",B.MeetingHouse,"Establish a peace office","charter",E.Trade),
        new(569,"Open Scholarship Hall",B.University,"Fund public scholarships","charter",E.Research),
        new(570,"Garden Planning Studio",B.Farm,"Commission garden plans","charter",E.Housebuilding),
        new(571,"Public Satisfaction Office",B.CivicOffice,"Charter happiness reviews","charter",E.Happiness),
        new(572,"Working Hours Observatory",B.Toolworks,"Fund a productivity study","charter",E.Industry),
        new(573,"Lifetime Learning Centre",B.School,"Guarantee education access","charter",E.Research),
        new(574,"Neighbourhood Pantry Registry",B.Marketplace,"Open mutual assistance","charter",E.Hauling),
        new(575,"Open Proceedings Press",B.University,"Fund a knowledge office","charter",E.Research),
        new(576,"Creative Leave Studio",B.MeetingHouse,"Found public studios","charter",E.Influence),
        new(577,"Sanctuary Welcome Centre",B.MeetingHouse,"Fund a welcome programme","charter",E.Housebuilding),
        new(578,"Habitat Renewal Station",B.Farm,"Fund ecosystem reviews","charter",E.Harvest),
        new(579,"Household Care Council",B.MeetingHouse,"Establish priority care","charter",E.Recovery),
        new(580,"Friendship Network Hall",B.MeetingHouse,"Open a friendship office","charter",E.Influence)
    ];
}

internal static class SeatUtopiaRules
{
    public static void Validate(SeatState s)
    {
        SeatCivicObligation.Validate(s);
        if(s.Number is <566 or >580)return;
        int V(string k)=>s.Read(k);
        void Check(bool ok){if(!ok)throw new InvalidDataException($"Invalid Utopia register #{s.Number}.");}
        Check(s.Accounts!=null && s.Accounts.Values.All(x=>x is >=0 and <=1000000) && V("charter")<=1 && V("risk")<=1 && V("days")<=18);
        bool idle=V("days")==0;
        Check(idle || V("charter")==1);
        Check(V("benefit")<=10 && V("wait")<=4 && V("partner")<=WorldSettings.MaximumNations && V("extra")<=1);
        switch(s.Number)
        {
            case 566:Check(V("days")<=5 && V("met")<=5 && (idle || V("target") is 60 or 70 or 75));break;
            case 567:Check(V("days")<=4 && (idle || V("recipient")>0 && V("site")>0));break;
            case 568:Check(V("observed")<=4 && (idle || V("agreement")>0 && V("mediator")>0 && V("partner")>0));break;
            case 569:Check(idle || V("first")>0 && V("second")>0 && V("first")!=V("second"));break;
            case 570:Check(V("days")<=4 && V("covered")<=4 && (idle || V("site")>0 && V("farm")>0 && V("farm")!=V("site")));break;
            case 571:Check(V("days")<=4 && V("low")<=100 && V("total")<=400 && (idle || V("target") is 60 or 72 or 84));break;
            case 572:Check(V("days")<=4 && V("reductions")<=4 && V("met")<=4 && (idle || V("baseline")>0 && V("reductions")<4));break;
            case 573:Check(V("class")<=2 && V("mask")<=7 && V("sessions")<=3 && Enumerable.Range(0,3).All(i=>V("fresh"+i)<=14) && (idle || V("site")>0 && V("tutor")>0));break;
            case 574:Check(V("days")<=5 && (idle || V("helper")>0 && V("recipient")>0 && V("helper")!=V("recipient")));break;
            case 575:Check(V("days")<=3 && V("translate")<=1 && (idle || V("partner")>0 && V("writer")>0));break;
            case 576:Check(V("days")<=11 && V("sessions")<=3 && (idle || V("artist")>0 && V("site")>0));break;
            case 577:Check(V("days")<=5 && V("settled")<=5 && (idle || V("site")>0 && V("guest")>0));break;
            case 578:Check(V("days")<=5 && V("balanced")<=5);break;
            case 579:Check(V("days")<=5 && V("visits")<=5 && (idle || V("client")>0 && V("carer")>0 && V("client")!=V("carer")));break;
            case 580:Check(V("days")<=2 && V("active")==Enumerable.Range(0,4).Count(i=>V("term"+i)>0) && Enumerable.Range(0,4).All(i=>V("term"+i)==0 || V("term"+i)<=14 && V("nation"+i) is >0 and <=WorldSettings.MaximumNations && V("host"+i)>0 && V("friend"+i)>0) && (idle || V("partner")>0 && V("delegate")>0 && V("guest")>0 && V("active")<4));break;
        }
    }
}
public sealed partial class NationPolicy
{
    internal static void UtopiaEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        if(V("risk")>0){change(E.Influence,-.08f);return;}
        bool active=V("days")>0,benefit=V("benefit")>0;
        switch(s.Number)
        {
            case 566:if(active)change(E.Construction,-.05f);if(benefit)change(E.Influence,.16f);break;
            case 567:if(active)change(E.Hauling,.08f);change(E.Happiness,Math.Min(4,V("gaps")));break;
            case 568:if(active)change(E.Training,-.12f);if(benefit)change(E.Trade,.12f);break;
            case 569:if(active){change(E.Research,.15f);change(E.Industry,-.07f);};break;
            case 570:if(benefit){change(E.FarmBuilding,.14f);change(E.Housebuilding,.14f);};break;
            case 571:if(active)change(E.TaxDiscontent,.1f);change(E.Influence,.025f*Math.Min(4,V("mandates")));break;
            case 572:change(E.Happiness,V("reductions"));break;
            case 573:for(int i=0;i<3;i++)if(V("fresh"+i)>0)change(E.Research,.05f);break;
            case 574:if(active)change(E.Hauling,.12f);change(E.Happiness,Math.Min(4,V("exchanges")));break;
            case 575:if(benefit)change(E.Research,.16f);break;
            case 576:if(benefit)change(E.Influence,.16f);break;
            case 577:if(active)change(E.Housebuilding,.14f);if(benefit)change(E.Growth,.08f);break;
            case 578:if(active){change(E.Timber,-.12f);change(E.Quarrying,-.08f);}if(benefit)change(E.Harvest,.16f);break;
            case 579:if(active)change(E.Recovery,.12f);change(E.Happiness,Math.Min(3,V("recoveries")));break;
            case 580:change(E.Influence,.04f*V("active"));break;
        }
    }
}
