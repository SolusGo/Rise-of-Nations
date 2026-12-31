namespace Sovereign.Core;

internal static class SeatRepublicRules
{
    public static void Validate(SeatState s)
    {
        if(s.Number is <26 or >55)return;
        int V(string k)=>s.Read(k);
        void Check(bool ok)
        {
            if(!ok)throw new InvalidDataException($"Invalid representative register #{s.Number}.");
        }
        // No ledger migration is needed for optional terms. The original
        // balance, election and project keys retain their original meanings.
        Check(s.Accounts!=null && s.Accounts.All(x=>x.Value>=0 || x.Key is "balance" or "compact"));
        Check(V("rcDays")<=16 && V("rcRisk")<=1 && V("rcAid")<=12 && V("rcStage")<=4);
        switch(s.Number)
        {
            case 26:Check(V("allocation")<=V("hearings") && V("homes")+V("yards")+V("market")<=6 && V("ward")<=3 && (V("rcDays")==0 || V("speaker")>0 && V("ward")>0));break;
            case 27:Check((V("sponsorA")==0&&V("sponsorB")==0||V("sponsorA")>0&&V("sponsorB")>0&&V("sponsorA")!=V("sponsorB")&&V("clauses")>0) && V("compact") is >=-4 and <=4 && V("neutral")<=WorldSettings.MaximumNations && V("rcDays")<=6);break;
            case 28:Check(V("attendedYes")<=V("turnout") && (V("square")==0||V("convene")>0) && V("act")<=2 && V("motion")<=2 && V("guest")>=0);break;
            case 29:Check(V("kitchens")<=V("spent")/2 && V("service")<=50 && V("spent")>=0);break;
            case 30:Check((V("repeal")==0||V("repeal")==V("binding")&&V("issue")==V("repeal")) && V("lastMotion")<=2 && V("binding")<=2 && V("issue")<=2 && V("turnoutFloor")<=80);break;
            case 31:Check(V("variable")<=1 && V("lastTransfer")<=4 && (V("variable")==0||V("share")>0) && V("share") is 0 or 2 or 4 && V("arrears")<=1000 && V("autonomy")<=2 && (V("share")==0 || V("member")>0));break;
            case 32:Check(V("remedy")<=V("cases") && V("taxRuling")<=2 && V("writ")<=1 && (V("rcDays")==0 || V("justice")>0));break;
            case 33:Check((V("crew")==0||V("due")>0&&V("partnerTown")>0&&V("crew")>=V("startId")) && V("advance")<=1 && (V("due")==0 || V("delegate")>0));break;
            case 34:Check(V("lastConfidence")<=100 && (V("surety")==0&&V("underwriter")==0||V("confidence")>0&&V("surety")>0&&V("underwriter") is >=1 and <=8) && V("minority")<=1 && V("pledge")<=8);break;
            case 35:Check(V("rotated")<=V("draws")&&V("handoffs")<=V("draws") && V("mandate")<=8 && (V("mandate")==0 || V("senator")>0));break;
            case 36:Check((V("commuted")==0||V("compensated")>0) && V("mandate")<=3 && V("vetoed")<=1 && (V("rally")==0 || V("rallyTown")>0 && V("chair")>0));break;
            case 37:Check((V("departures")==0||V("retired")>0) && V("division")<=2 && V("rift")<=6 && V("accord")<=8 && (V("delegation")==0 || V("foreign") is >0 and <=WorldSettings.MaximumNations && V("pact")>0));break;
            case 38:Check((V("observer")==0||V("election")>0&&V("canvassed")>0&&V("observer")!=V("organiser")) && V("equal")<=1 && V("majority")<=1 && V("wonSeats")<=V("contested") && (V("organised")==0 || V("organiser")>0));break;
            case 39:Check(V("matched")%3==0&&V("matched")/3<=V("grants") && V("programme")<=3 && V("winner")<=3 && (V("winner")==0 || V("close")==0));break;
            case 40:Check((V("partial")==0||V("recalled")>0) && V("control")<=6);break;
            case 41:Check((V("exchanges")==0||V("broker")>0&&V("counterpart")>0&&V("broker")!=V("counterpart")) && V("compromises")<=4 && V("objections")<=255 && V("negotiating")<=1);break;
            case 42:Check((V("substitutions")==0||V("alternate")>0) && V("report")<=3 && V("advice")<=3 && (V("hearings")==0 || V("juror0")>0 && V("juror1")>0 && V("juror2")>0 && V("report")==0));break;
            case 43:Check((V("returns")==0||V("remitted")>0) && V("tier")<=2 && V("motions")<=5 && (V("tier")==0 || V("town")>0 && V("delegate")>0));break;
            case 44:Check((V("revisions")==0||V("reopened")>0) && V("acts")<=4 && V("freight")<=20 && V("people")<=1 && V("land")<=1 && V("conference")<=1);break;
            case 45:Check((V("claims")==0||V("beneficiary")>0&&V("claimDay")>0) && V("article")<=2 && V("draft")<=1 && V("endorsements")<=5 && V("breach")<=1);break;
            case 46:Check((V("compensation")==0||V("rangers")>0) && V("campaign")<=4 && V("reserveDays")<=8 && V("budget")<=12 &&
                (V("rcDays")==0 || V("forest")>0 && V("cutLimit") is >=4 and <=12));break;
            case 47:Check((V("placements")==0||V("tenant")>0&&V("residence")>0) && V("compact") is >=0 and <=2 && V("fund")<=5 && V("breaches")<=10);break;
            case 48:Check(V("reliefTerm")<=V("terms") && V("seats")<=5 && V("dues")<=6 && V("lastDividend")<=V("terms") &&
                (V("delegate")==0 || V("works")>0 && V("renewal")>0));break;
            // Older purses allowed a final twelve-coin deposit while at 47.
            case 49:Check(V("surgery")%2==0 && (V("surgery")==0||V("patient")>0) && V("purse")<=59 && V("shares")<=2 && V("wasTaking")<=1 && V("atSea")<=V("captures") &&
                (V("flag")==0 || V("shares")>0 && V("commission")>0));break;
            case 50:Check((V("awards")==0||V("settler")>0) && V("grants")<=3 && V("promised")<=3 && V("jobs")<=5 && V("seats")<=6);break;
            case 51:Check(V("prepaid")<=5 && V("relay")<=5 && V("online")<=V("relay") && V("links")<=5 && V("channel")<8 && V("remoteYes")<=V("remoteTotal"));break;
            case 52:Check((V("extension")==0||V("extensions")>0) && V("bill") is 0 or 11 or 23 or 41 or 51 or 71 && V("petitionThreshold")<=1);break;
            case 53:Check(V("exchangeAt")<=V("rotations") && V("accord")<=6 && V("grace")<=3);break;
            case 54:Check((V("reliefMeals")==0||V("critic")>0) && V("signers")<=V("voters"));break;
            case 55:Check((V("brokered")==0||V("mediator")>0) && V("balance") is >=-3 and <=3 && V("deal")<=1 && V("blocA")<8 && V("blocB")<8 &&
                (V("programme")==0 || SeatLaw.Book.ContainsKey(V("programme"))) && (V("deal")==0 || V("blocA")!=V("blocB")));break;
        }
    }
}

public sealed partial class Simulation
{
    private static string RepublicPeriod(int age)=>age switch
    {
        0=>"Local hearings",1=>"Written petitions",2=>"Printed circulars",
        3=>"National broadcasts",_=>"Connected assemblies"
    };
    private void RepublicTerms(Nation n,SeatBoard b,string detail)
    {
        int age=CollectiveEra(n);
        b.Describe(b.Title,$"{b.Briefing}\n{RepublicPeriod(age)} · {detail}");
    }
    private void RepublicReview(Nation n)
    {
        var s=n.Seat;
        if(s.Read("rcAid")>0)s.Add("rcAid",-1);
        if(s.Read("rcDays")>0)s.Add("rcDays",-1);
    }
    private void RepublicOutcome(Nation n,bool ok,string counter,string message)
    {
        var s=n.Seat;
        s.Set("rcDays",0);s.Set("rcRisk",ok?0:1);
        if(ok){s.Add(counter,1);s.Set("rcAid",4+CollectiveEra(n));}
        Minute(n,ok?"Public undertaking fulfilled":"Public undertaking interrupted",message,ok?3:-3);
    }
    private Citizen? RepublicCitizen(Nation n,int id)=>Competitor(n,id) is {AgentMission:0,Migration:null,Court:null,Reserved:false} c?c:null;
    private IEnumerable<Citizen> RepublicVolunteers(Nation n)=>Trials(n).Where(x=>x.Id!=n.Leader?.Citizen && CareVolunteer(n,x.Id)!=null);
    private Citizen? FederalRecipient(Nation n,Settlement town)
    {
        if(RepublicCitizen(n,town.Governor?.Citizen??0) is {} governor)return governor;
        return _people.Around(town.Center,30).Where(p=>CanServe(p,n.Id) && p.Embarked==0 && p.AgentMission==0 &&
            (State.Buildings.GetValueOrDefault(p.Home)?.Settlement==town.Id || p.Home==0 && town.Capital ||
            town.Capital && p.Home==town.AnchorBuilding)).MinBy(p=>p.Wealth);
    }
    private bool RepublicPartner(Nation n,int other)=>HasDiplomacy && ValidParties(n.Id,other) &&
        State.Nations[other].AbsorbedBy==null && KnowsNation(n.Id,other) && KnowsNation(other,n.Id) && !MayFight(n.Id,other);
}
