namespace Sovereign.Core;

// The result of a failed promise stays in the national history. The hearing
// can repair lost trust but can never pay out the original programme bonus.
public enum HearingRoute { Petition, Local, Joint, Repaired, Rejected, Withdrawn }

public sealed record HearingOrder(int Charter,int Filed,int Bill,HearingRoute Route,int Witness,int Partner,int Fee,int Leader,int Signed,bool Appeal);
public sealed record HearingOffer(HearingOrder Order,string Caption,string Terms,string? Block);
public sealed class CharterHearing
{
    public required int Charter {get;init;}
    public required int Filed {get;init;}
    public required int Bill {get;init;}
    public required ProgrammeGoal Goal {get;init;}
    public required string Subject {get;init;}
    public bool Appeal {get;init;}
    public HearingRoute Route {get;set;}
    public int Begun {get;set;}
    public int Closed {get;set;}
    public int OpeningTrust {get;set;}
    public int Leader {get;set;}
    public int Witness {get;set;}
    public int Partner {get;set;}=-1;
    public int Signed {get;set;}
    public int Checked {get;set;}
    public int Met {get;set;}
    public int Paid {get;set;}
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Sitting=>Route is HearingRoute.Local or HearingRoute.Joint;

    internal void Validate(SeatState s,int day)
    {
        if(Charter!=s.Number || Filed<s.Founded || Filed>day || Bill is <0 or >100 || !Enum.IsDefined(Route) ||
            !Enum.IsDefined(Goal) || string.IsNullOrWhiteSpace(Subject) || Subject.Length>180 ||
            OpeningTrust is <0 or >100 || Checked is <0 or >3 || Met<0 || Met>Checked ||
            !Appeal && (Bill==0 || SeatPlatform.LawTarget(Bill)!=Goal) ||
            Route==HearingRoute.Repaired && (Met<2 || Checked!=3) ||
            Route==HearingRoute.Rejected && (Checked!=3 || Met>=2) ||
            (Sitting || Route==HearingRoute.Petition) != (Closed==0) ||
            Closed!=0 && (Closed<Math.Max(Filed,Begun) || Closed>day) ||
            Partner< -1 || (Partner>=0)!=(Signed>0) || Signed<0 || Signed>Begun ||
            Route==HearingRoute.Local && Partner>=0 || Route==HearingRoute.Joint && Partner<0 ||
            (Begun==0 ? !Appeal || Route is not (HearingRoute.Petition or HearingRoute.Withdrawn) ||
                Leader!=0 || Witness!=0 || Checked!=0 || Paid!=0 || OpeningTrust!=0 || Partner>=0
                : Route==HearingRoute.Petition || Begun<Filed || Begun>Filed+4 || Begun>day ||
                  Leader<=0 || Witness<=0 || Leader==Witness || Paid is <2 or >8 || (Partner>=0?Paid<5:Paid>5) || Checked>day-Begun) ||
            Sitting && (Checked>=3 || Checked!=Math.Max(0,s.Reviewed-Begun)) ||
            Route==HearingRoute.Petition && s.Reviewed>Filed+4)
            throw new InvalidDataException("Invalid public hearing record.");
    }
}

public sealed partial class SeatState
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CharterHearing? Hearing {get;set;}
}

public sealed partial class Simulation
{
    private static PoliticalInterest HearingParty(SeatState seat,int bill)
    {
        int id=bill==0 ? SeatPlatform.For(seat.Number).Primary : bill;
        return SeatLaw.Book[id].Supporter;
    }

    private void InviteAppeal(Nation n,PublicProgramme p)
    {
        var s=n.Seat;
        if(s.Hearing is {Sitting:true})FinishHearing(n,HearingRoute.Withdrawn,"The new breach took priority.");
        s.Hearing=new(){Charter=s.Number,Filed=Day,Bill=p.Order.Bill,Goal=p.Goal,Subject=ProgrammeName(p),Appeal=true};
    }

    public IEnumerable<HearingOffer> PublicHearings(int nation,int bill=0)
    {
        var n=State.Nations[nation];var s=n.Seat;
        if(s.Hearing is {Sitting:true})yield break;
        var petition=s.Hearing is {Route:HearingRoute.Petition} h?h:null;
        if(petition!=null)
        {
            if(bill!=0 || Day>petition.Filed+4)yield break;
            bill=petition.Bill;
        }
        else if(bill is <1 or >100 || !s.Statutes.ContainsKey(bill) ||
            s.Programme is {Earned:false} || s.Hearing is {} last && Day<last.Closed+12)yield break;
        var goal=petition?.Goal??SeatPlatform.LawTarget(bill);
        var party=HearingParty(s,bill);
        var id=s.Census.Speaker[(int)party];
        bool Local(int person)=>person>0 && State.Citizens.TryGetValue(person,out var c) &&
            c.Nation==nation && c.Health>0 && c.Adult && c.Unit==null && c.Id!=n.Leader?.Citizen;
        if(!Local(id))id=s.Census.Speaker.FirstOrDefault(Local);
        if(id==0)id=ReviewRoster(nation).FirstOrDefault(c=>Local(c.Id))?.Id??0;
        var speaker=id>0?State.Citizens[id].Name:"No eligible civilian";
        string? stop=n.Leader==null || n.SeatLostDay>0 || n.Exile!=null || n.AbsorbedBy!=null
            ?"Requires a serving leader at home.":id==0?"An adult civilian spokesperson must attend.":null;
        int price=2+(HasAges?(CurrentAge(nation)-1)/4:1);
        foreach(bool joint in new[]{false,true})
        {
            var pact=joint?s.Office?.Accord:null;
            int fee=price+(joint?3:0);
            var order=new HearingOrder(s.Number,petition?.Filed??Day,bill,joint?HearingRoute.Joint:HearingRoute.Local,
                id,pact?.Partner??-1,fee,n.Leader?.Citizen??0,pact?.Signed??0,petition!=null);
            string? block=stop??(joint && (pact==null || pact.Reviews>4)?"Needs a charter exchange with at least four reviews left.":
                n.Treasury<fee?"Not enough gold for the witness fee.":null);
            var target=SeatPlatform.Requirement(goal);
            string condition="";
            if(joint && pact!=null)
            {
                var partner=State.Nations[pact.Partner];
                string service=SeatPlatform.Requirement(SeatPlatform.For(partner.Seat.Number).Goal);
                condition=$" {partner.Name} must also qualify on those days. {service}. Both sides gain 3 diplomatic trust on success or lose 2 on failure.";
            }
            yield return new(order,joint?"Joint inquiry":"Public hearing",
                $"Pay {speaker} {fee} gold. {target} on two of three days.{condition} Success earns {(joint?5:3)} trust and improves {party} standing. Failure costs 2 trust.",block);
        }
    }

    public string? OpenHearing(int nation,HearingOrder order)
    {
        var n=State.Nations[nation];var s=n.Seat;
        bool appeal=s.Hearing is {Route:HearingRoute.Petition};
        var offer=PublicHearings(nation,appeal?0:order.Bill).FirstOrDefault(o=>o.Order==order);
        if(offer==null)return "The witness, sponsor or terms changed. Review the hearing again.";
        if(offer.Block!=null)return offer.Block;
        var h=appeal?s.Hearing!:new CharterHearing{Charter=s.Number,Filed=Day,Bill=order.Bill,
            Goal=SeatPlatform.LawTarget(order.Bill),Subject=SeatLaw.Book[order.Bill].Name};
        h.Route=order.Route;h.Begun=Day;h.OpeningTrust=s.Trust;h.Leader=order.Leader;
        h.Witness=order.Witness;h.Partner=order.Partner;h.Paid=order.Fee;
        if(h.Partner>=0)h.Signed=s.Office!.Accord!.Signed;
        s.Hearing=h;
        n.Spend(Resource.Gold,h.Paid);
        var witness=State.Citizens[h.Witness];witness.Wealth+=h.Paid;
        Minute(n,h.Subject,$"{n.Leader!.Name} opened a hearing. {witness.Name} received {h.Paid} gold. Report due on day {Day+3}.");
        return null;
    }

    private void FinishHearing(Nation n,HearingRoute result,string reason)
    {
        var s=n.Seat;var h=s.Hearing!;
        h.Closed=Day;h.Route=result;
        var party=HearingParty(s,h.Bill);
        string subject=h.Subject;
        if(result==HearingRoute.Withdrawn)
        {
            Minute(n,subject,reason);
            return;
        }
        bool passed=result==HearingRoute.Repaired;
        bool joint=h.Partner>=0;
        if(OutcomesToday(n) is {} ledger)
        {
            ledger.Hearings++;
            if(passed)ledger.Upheld++;
            if(joint)ledger.Joint++;
            if(n.Leader?.Citizen!=h.Leader)ledger.Inherited++;
        }
        int change=passed?(joint?5:3):-2;
        int support=(int)party;
        s.Relations[support]=Math.Clamp(s.Relations[support]+(passed?4:-3),-30,30);
        if(h.Bill!=0)
        {
            int other=(int)SeatLaw.Book[h.Bill].Opponent;
            s.Relations[other]=Math.Clamp(s.Relations[other]+(passed?-1:3),-30,30);
            CaucusHistory(n,(PoliticalInterest)other,$"{subject} · {(passed?"objections overruled":"objections sustained")}.");
        }
        string detail=$"{reason} {h.Met}/3 days qualified. {party} standing {(passed?"+4":"−3")}.";
        if(n.Leader?.Citizen!=h.Leader)detail+=" The successor received the report.";
        Minute(n,subject,detail,change);
        CaucusHistory(n,party,$"{subject} · {detail}");
        if(joint)
        {
            ChangeRelation(n.Id,h.Partner,passed?3:-2,passed?-1:1,detail);
            ChangeRelation(h.Partner,n.Id,passed?3:-2,passed?-1:1,detail);
        }
    }

    private void HearingDay(Nation n)
    {
        var s=n.Seat;
        if(s.Hearing is not {} h)return;
        if(h.Route==HearingRoute.Petition)
        {
            if(Day>h.Filed+4){FinishHearing(n,HearingRoute.Withdrawn,"The appeal window closed.");return;}
            if(Day<=h.Filed || !(n.Computer || s.DelegateProgrammes) || n.Administration.Paused ||
               n.MissedPay is {Count:>0} || n.MealCoverage<.99f || !GoalMet(n,h.Goal,s.Trust))return;
            foreach(var offer in PublicHearings(n.Id))
                if(offer.Block==null && n.Treasury>=SponsorshipReserve(n)+offer.Order.Fee)
                {OpenHearing(n.Id,offer.Order);break;}
            return;
        }
        if(!h.Sitting || Day<=h.Begun+h.Checked)return;
        if(!h.Appeal && !s.Statutes.ContainsKey(h.Bill))
        {FinishHearing(n,HearingRoute.Withdrawn,"The legislature repealed the measure. The witness keeps the fee.");return;}
        bool met=n.Leader!=null && n.SeatLostDay==0 && n.Exile==null && GoalMet(n,h.Goal,h.OpeningTrust);
        if(h.Partner>=0)
        {
            if(s.Office?.Accord is not {} pact || pact.Partner!=h.Partner || pact.Signed!=h.Signed ||
                State.Nations[h.Partner].Seat.Office?.Accord is not {} mirror ||
                !ExchangePartners(n.Id,h.Partner) || MayFight(n.Id,h.Partner))
            {FinishHearing(n,HearingRoute.Withdrawn,"The charter exchange ended before the joint report.");return;}
            var partner=State.Nations[h.Partner];
            met=met && partner.Exile==null && partner.SeatLostDay==0 && partner.AbsorbedBy==null &&
                GoalMet(partner,SeatPlatform.For(partner.Seat.Number).Goal,mirror.Baseline);
        }
        if(met)h.Met++;
        if(++h.Checked==3)
            FinishHearing(n,h.Met>=2?HearingRoute.Repaired:HearingRoute.Rejected,
                h.Met>=2?"The hearing upheld the government's case.":"The hearing found the evidence insufficient.");
    }
}
