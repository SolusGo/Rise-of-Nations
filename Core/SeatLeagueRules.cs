using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] LeagueSites()=>
    [
        new(351,"Batting Practice Ground",B.School,"Set up a pitching rotation","founded",E.Happiness),
        new(352,"Five-a-side Practice Court",B.MeetingHouse,"Install the team playbook","founded",E.Recovery),
        new(353,"Boxing Training Hall",B.MeetingHouse,"Open a boxing camp","founded",E.Training),
        new(354,"Rated Chess Hall",B.School,"Host a ranked open","founded",E.Research),
        new(355,"Touring Cricket Pavilion",B.MeetingHouse,"Arrange a touring side","founded",E.Trade),
        new(356,"Rider Support Centre",B.Marketplace,"Organise rider support","founded",E.Hauling),
        new(357,"Football Academy",B.School,"Open a youth academy","founded",E.Happiness),
        new(358,"Seasonal Skating Rink",B.MeetingHouse,"Charter a seasonal rink","founded",E.Recovery),
        new(359,"Race Engineering Garage",B.Toolworks,"Fund a prototype chassis","founded",E.Repairs),
        new(360,"Racehorse Training Paddock",B.Pasture,"Charter a racing stable","founded",E.Harvest)
    ];
}
internal static class SeatLeagueRules
{
    public static void Validate(SeatState seat)
    {
        if(seat.Number is <351 or >360)return;
        int V(string k)=>seat.Read(k);
        void Check(bool ok){if(!ok)throw new InvalidDataException($"Invalid sports roster #{seat.Number}.");}
        Check(seat.Accounts!=null && seat.Accounts.Values.All(x=>x is >=0 and <=1000000) && V("founded")<=1 && V("risk")<=1);
        var roster=new HashSet<int>();
        for(int i=0;i<6;i++)
        {
            Check((V("member"+i)==0 || roster.Add(V("member"+i))) && V("load"+i)<=100 && V("practice"+i)<=24);
            if(seat.Number==357)Check(V("homegrown"+i)<=1);
            if(seat.Number==353)Check(V("division"+i)<=3 && (V("member"+i)==0 || V("division"+i)>0) &&
                V("footwork"+i)<=20 && V("guard"+i)<=20 && V("rest"+i)<=4);
            if(seat.Number==354)Check((V("member"+i)==0 || V("rating"+i) is >=600 and <=2400) && V("score"+i)<=6);
        }
        Check(V("rain")<=1 && V("timeout")<=1 && V("telemetry")<=1);
        Check(V("lastClinic")<=V("played") && V("lastSeminar")<=V("events") && V("lastParade")<=V("graduates") && V("lastStableVisit")<=V("starts"));
        if(seat.Number==357)Check(Enumerable.Range(0,8).Select(i=>V("alumnus"+i)).Where(i=>i!=0).All(new HashSet<int>().Add));
        switch(seat.Number)
        {
            case 351:Check(V("lead")<3 && V("pitcher")<3 && V("arm")<=7 && V("fixtures")<5 && V("points")<=V("fixtures"));break;
            case 352:Check(V("play")<=2 && V("chemistry")<=12 && V("benchWin")<=1);break;
            case 353:Check(V("corner")<=2 && V("rival")<=5 && V("level")<=4 && V("window")<=9 &&
                (V("level")==0?V("window")==0:V("window")>0 && V("rounds") is 3 or 5));break;
            case 354:Check(V("round")<3 && V("dispute")<=1 && V("mode")<=1);break;
            case 355:Check(V("window")<=13 && V("leg")<=3 && V("results")<=3 && V("runs")<=360 && V("late")<=1);break;
            case 356:Check(V("stage")<3 && V("support")<=6 && V("elapsed")<2000 && V("rival")<2000);break;
            case 357:Check(V("fans")<=100 && V("fixtures")<4 && V("points")<=3*V("fixtures") && V("tactic")<=2 &&
                V("budget")<=8 && V("credit")<=6 && V("loan")<=8 && (V("loan")==0 || V("guest")>0 && V("guestClub") is >0 and <=WorldSettings.MaximumNations));break;
            case 358:Check(V("line")<=1 && V("ice")<=9 && V("calendar")<=3 && V("period")<3 && V("lock")<=3 && V("away")<=6 && V("home")<=6);break;
            case 359:Check(V("build")<=3 && V("wear")<=100 && V("models")<=14 && V("lap")<4 && V("rival")<500 && V("time")<600);break;
            case 360:Check(V("strain")<=100 && V("welfare")<=1 && V("form")<=20);break;
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void LeagueEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        if(V("founded")==0)return;
        switch(s.Number)
        {
            case 351:change(E.Happiness,Math.Min(4,V("titles")));if(V("arm")>=5)change(E.Training,-.08f);break;
            case 352:change(E.Training,.01f*V("chemistry"));break;
            case 353:change(E.Influence,.01f*Math.Min(15,V("prestige")));if(V("level")>0)change(E.Recovery,-.04f);break;
            case 354:change(E.Research,.03f*Math.Min(4,V("events")));if(V("round")>0)change(E.Industry,-.04f);break;
            case 355:if(V("window")>0)change(E.Hauling,-.08f);change(E.Trade,.03f*Math.Min(4,V("series")));break;
            case 356:change(E.Hauling,.03f*Math.Min(4,V("tours")));if(V("risk")>0)change(E.Happiness,-2);break;
            case 357:change(E.Happiness,(s.Read("fans",55)-50)/10);if(V("graduates")>0)change(E.Training,.06f);break;
            case 358:if(V("period")>0)change(E.Recovery,-.04f);change(E.Influence,.02f*Math.Min(5,V("wins")));break;
            case 359:if(V("risk")>0)change(E.Repairs,-.05f);else change(E.Repairs,.02f*Math.Min(6,V("races")));break;
            case 360:if(V("welfare")>0)change(E.Happiness,-2);else change(E.Harvest,.02f*Math.Min(5,V("wins")));break;
        }
    }
}
