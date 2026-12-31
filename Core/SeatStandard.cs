namespace Sovereign.Core;

internal static class SeatStandardRules
{
    internal static void Validate(SeatState s,int day)
    {
        int V(string key)=>s.Read(key);
        if(V("dispatch")<0||V("dispatch")>0&&(V("standard")==0||V("champion")<=0||V("dispatch")<V("campaignFrom"))||
            V("inquest")<0||V("inquestDue")<0||V("inquestDue")>day+5||
            V("inquest")==0&&(V("inquestDue")!=0||V("defeated")!=0)||
            V("inquest")>0&&(V("defeated")<=0||V("routCount")<=0)||
            V("routCount")<0||V("campSurgeon")<0||V("dressing") is <0 or >1||
            V("dressing")>0&&V("campSurgeon")==0||V("dressingsUsed")<0||
            V("lastHearing")<0||V("lastHearing")>day)
            throw new InvalidDataException("Unrecognised royal dispatch, field dressing or defeat inquiry.");
    }
}

public sealed partial class Simulation
{
    private static string RoyalVerdict(Nation n,Engagement battle)=>
        battle.First.Nation==n.Id?BattleVerdict(battle,battle.First):
        battle.Second.Nation==n.Id?BattleVerdict(battle,battle.Second):"";

    // Called once per side, at closure, while the soldiers who actually fought
    // are still recorded. No world or historical scan in the combat tick.
    private void RecordRoyalCommand(Engagement battle,BattleSide side)
    {
        if((uint)side.Nation>=State.Nations.Count)return;
        var n=State.Nations[side.Nation];var s=n.Seat;
        if(s.Number!=11||s.Read("standard")==0||s.Read("champion") is not >0||
            n.Leader?.Citizen!=s.Read("champion")||battle.Id<s.Read("campaignFrom",State.NextBattleId)||
            battle.ServiceHits?.ContainsKey(s.Read("champion"))!=true)return;
        string verdict=BattleVerdict(battle,side);
        if(verdict.EndsWith("victory",StringComparison.OrdinalIgnoreCase))
        {
            if(battle.Id>s.Read("lastVictory")&&battle.Id>s.Read("dispatch"))
            {
                s.Set("dispatch",battle.Id);
                Minute(n,"Victory dispatch",$"{n.Leader.Name} fought at {battle.Name}. The guard may present a field triumph.");
            }
        }
        else if(verdict.EndsWith("defeat",StringComparison.OrdinalIgnoreCase))
        {
            if(s.Read("inquest")==0)
            {
                s.Set("inquest",battle.Id);s.Set("defeated",s.Read("champion"));
                s.Set("inquestDue",Day+5-RoyalStage(n)/2);
            }
            // Subsequent losses hurt authority but cannot extend a hearing.
            s.Add("routCount",1);
            s.Legitimacy=Math.Max(0,s.Legitimacy-(verdict=="Decisive defeat"?9:5));
            Minute(n,"Defeat in person",$"{n.Leader.Name} led the defeated army at {battle.Name}. The guard demands an account.",-3);
        }
    }

    private static void EndStandardCase(SeatState s)
    {
        s.Set("inquest",0);s.Set("inquestDue",0);s.Set("defeated",0);
    }
    private void CloseStandard(Nation n)
    {
        if(n.Seat.Read("inquest")>0)Minute(n,"Unanswered defeat","The outgoing court left the guard without an explanation.",-6);
        if(n.Seat.Read("dressing")>0)Minute(n,"Field stores","The outgoing household donated the prepared dressing to the local infirmary.");
    }
    private void StandardDay(Nation n)
    {
        var s=n.Seat;
        if(s.Read("standard")!=0&&s.Read("champion")>0&&s.Read("champion")!=n.Leader?.Citizen)
        {
            s.Set("standard",0);s.Set("dispatch",0);
            Minute(n,"Return of the standard","The outgoing sovereign's personal command ended. A pending inquiry remains with the crown.");
        }
        if(s.Read("inquestDue")>0&&Day>s.Read("inquestDue"))
        {
            s.Set("inquestDue",0);
            Minute(n,"The guard refuses drill","Training falls by 12% until the crown accepts responsibility.",-5);
        }
        if(s.Read("campSurgeon")!=0&&Noble(n,s.Read("campSurgeon")) is not {Unit:null})
        {
            s.Set("campSurgeon",0);s.Set("dressing",0);
            Minute(n,"Field infirmary closed","The attendant is unavailable. Any prepared dressing has been lost.");
        }
    }

    private void StandardBoard(Nation n,SeatBoard b,Citizen? ruler)
    {
        var s=n.Seat;int stage=RoyalStage(n);
        int V(string key)=>s.Read(key);
        var staff=Noble(n,V("campSurgeon"));var roster=Trials(n);
        var recruit=roster.Where(c=>c.Id!=ruler?.Id&&c.Unit==null&&NobleConsent(c))
            .OrderByDescending(c=>c.ServiceDays).ThenBy(c=>c.Id).FirstOrDefault();
        bool kit=V("dressing")==1,hearing=V("inquest")>0;
        bool fieldNeed=ruler?.Unit!=null||V("standard")!=0||n.SeatLostDay>0||
            roster.Any(c=>c.Unit is {} u&&c.Health<Rules.Units[u].Health)||
            State.Wars.Values.Any(w=>w.Ended==null&&(w.Attackers.Contains(n.Id)||w.Defenders.Contains(n.Id)));
        // A garrison needs a medic immediately. A peaceful household can
        // appoint one after a settled quarter, before mobilising its first
        // guards. Do not spend food on dressings without a patient.
        bool preparing=!fieldNeed && staff==null && n.MissedPay is not {Count:>0} &&
            n.MealCoverage>=.99f && n.Treasury>=s.Reserve+20 &&
            (ReviewSites(n.Id).Any(site=>site.Kind==BuildingKind.Barracks && SiteOperational(site)) ||
             n.Computer && Day-s.Founded>=CampaignDate.DaysPerYear/4 &&
             n.Treasury>=RoutineReserve(n)+20 && n.SeatLostDay==0 && n.Exile==null && n.AbsorbedBy==null);
        int recovery=10+stage*3;
        var wounded=roster.Where(c=>c.Unit is {} role&&c.Id!=staff?.Id&&staff!=null&&
            c.Health<Rules.Units[role].Health&&c.Position.DistanceTo(staff.Position)<=10)
            .OrderBy(c=>c!=ruler).ThenBy(c=>c.Health/Rules.Units[c.Unit!.Value].Health).ThenBy(c=>c.Id).FirstOrDefault();
        string? accessible=staff==null?"Appoint a fit attendant first.":staff.Unit!=null?"The attendant must return to civilian duties.":null;
        int food=6-stage;
        bool near=staff!=null&&CanPayNearby(n.Id,new(){[Resource.Food]=food},staff.Position);
        b.Offer("infirmary","Appoint the field attendant",
            $"{recruit?.PersonalName??"A civilian"} joins the guard household. Prepare dressings at their location. The post is lost on military enlistment or departure.",
            3,staff is {Unit:null}?"The guard has an attendant.":recruit==null?"Requires a willing civilian outside the throne.":null,
            (fieldNeed||preparing)&&V("campSurgeon")==0?5:0,()=>{
                s.Set("campSurgeon",recruit!.Id);s.Set("dressing",0);
                return recruit.PersonalName+" accepted responsibility for the field kit.";
            });
        b.Offer("dressings","Stock the field kit",
            $"Use {food} local food to prepare one dressing. Treat a soldier within ten tiles of the attendant for up to {recovery} health.",
            0,accessible??(kit?"One dressing is already in stock.":!near?"Food is unavailable near the attendant.":null),
            wounded!=null&&n.MealCoverage>=1?10:0,()=>{
                SpendNear(n.Id,Resource.Food,food,staff!.Position);s.Set("dressing",1);
                return $"{staff.PersonalName} converted {food} food into a dressing.";
            });
        b.Offer("aidGuard","Treat the wounded",
            $"Use one dressing on {wounded?.PersonalName??"a nearby soldier"} for up to {recovery} health. A wounded ruler takes precedence.",
            0,accessible??(!kit?"Prepare a dressing.":wounded==null?"No wounded member of the guard roster within ten tiles.":null),18,()=>{
                var c=wounded!;float before=c.Health;
                c.Health=Math.Min(Rules.Units[c.Unit!.Value].Health,c.Health+recovery);
                s.Set("dressing",0);s.Add("dressingsUsed",1);
                return $"{staff!.PersonalName} treated {c.PersonalName} for {c.Health-before:0.#} health.";
            });
        if(!hearing)return;
        var battle=State.Battles.GetValueOrDefault(V("inquest"));
        string name=battle?.Name??"the lost field";
        bool late=V("inquestDue")==0||Day>V("inquestDue");
        b.Warn(late?"The guard refuses drill. Accept responsibility to restore training.":
            $"Defeat at {name}. Address the inquiry by day {V("inquestDue")} or lose trust and 12% training.");
        b.Offer("inquiry","Hear the defeated commander",
            $"Keep the standard by holding a public hearing on {name}. Regain 3 authority and forgo one guard honour if held.",5,
            late?"The hearing has lapsed.":V("defeated")!=ruler?.Id?"The previous ruler cannot answer.":null,25,()=>{
                if(V("honours")>0)s.Add("honours",-1);
                s.Legitimacy=Math.Min(100,s.Legitimacy+3);s.Set("lastHearing",Day);EndStandardCase(s);
                return "The commander answered the guard in person. "+name+" entered the record.";
            });
        b.Offer("answer","Accept responsibility",
            "Clear the inquiry and restore training. Withdraw the standard, waive pending triumphs and lose 4 authority.",
            0,null,21,()=>{
                s.Legitimacy=Math.Max(0,s.Legitimacy-4);s.Set("standard",0);s.Set("dispatch",0);
                s.Set("lastHearing",Day);EndStandardCase(s);
                return "The crown accepted responsibility for "+name+".";
            });
    }
}
