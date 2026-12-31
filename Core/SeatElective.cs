namespace Sovereign.Core;

public sealed record NobleHouse(string Name,string Interest,string Status,string? Nominee,int Seats);
public sealed record ElectiveRecord(string Law,string Timing,string Standing,string? LastReturn,NobleHouse[] Houses);

internal static class SeatElectiveRules
{
    // No register on a pre-college save. Its existing pooled votes may still be
    // redeemed by a diet but they cannot issue endorsements to invented people.
    internal static bool Invalid(SeatState s)
    {
        int V(string k)=>s.Read(k);
        int votes=V("votes"),due=V("due"),pending=V("pendingSeats");
        if(votes is <0 or >5 || V("pledge") is <0 or >3 || due<0 || V("pledge")!=0&&due==0 ||
           pending is <0 or >2 || pending>votes || pending>0&&(V("elector")<=0||due<=0||V("pledge") is not (1 or 2)) ||
           V("broken")<0 || V("defaultDay")<0 || V("aggrieved")<0 || V("petitionBy")<0 ||
           V("invitation")<0 || V("pledgeBy")<0 || V("collegeTerm")<0 || V("lastReturn")<0 ||
           V("backers") is <0 or >5 || V("returned")<0 || V("returned")>V("backers"))return true;
        var seen=new HashSet<int>();
        for(int i=1;i<=5;i++)
        {
            int elector=V("seatHolder"+i),member=V("noble"+i),candidate=V("nominee"+i);
            if(elector<0 || i>votes&&elector!=0 || i<=votes&&i>votes-pending&&elector!=V("elector") ||
               member<0 || member>0&&(!seen.Add(member)||V("collegeTerm")==0) ||
               candidate<0 || candidate>0&&(member==0||candidate==member))return true;
        }
        return false;
    }
}

public sealed partial class Simulation
{
    // Five seats at the diet are political capital. An office is worth two seats
    // there, but even a two-seat family casts only ONE ballot at succession.
    private static int NobleStrength(int stage)=>10-stage;
    private static int SettledSeats(SeatState s)=>s.Read("votes")-s.Read("pendingSeats");
    private static bool NobleConsent(Citizen citizen)=>citizen.Health>=30 && citizen.Happiness>=35 &&
        citizen.Hunger<20&&citizen.Court==null&&citizen.Migration==null;
    private Citizen? Noble(Nation n,int id)=>Competitor(n,id) is {} c&&c.Id!=n.Leader?.Citizen?c:null;
    private static bool CommonHouse(Citizen a,Citizen b)=>HouseholdAccount(a)==HouseholdAccount(b);

    private static int NobleSlot(SeatState s,int id)
    {
        for(int i=1;i<=5;i++)if(s.Read("noble"+i)==id)return i;
        return 0;
    }
    private void SeatNoble(Nation n,int id)
    {
        var s=n.Seat;
        if(Noble(n,id) is not {} c)return;
        int free=0;
        for(int i=1;i<=5;i++)
        {
            if(Noble(n,s.Read("noble"+i)) is not {} other){if(free==0)free=i;}
            else if(CommonHouse(c,other))return;
        }
        if(free==0)return;
        s.Set("noble"+free,id);s.Set("nominee"+free,0);s.Set("collegeTerm",n.Leader!.Sequence);
    }
    private static void ResetCollege(SeatState s)
    {
        for(int i=1;i<=5;i++)
        {
            if(s.Read("noble"+i)>0)s.Set("noble"+i,0);
            if(s.Read("nominee"+i)>0)s.Set("nominee"+i,0);
        }
        s.Set("collegeTerm",0);
    }
    private static void TrimDiet(SeatState s,int remove)
    {
        int held=s.Read("votes");
        for(int i=1;i<=held;i++)
            s.Set("seatHolder"+i,i+remove<=held?s.Read("seatHolder"+(i+remove)):0);
        s.Set("votes",held-remove);
    }
    private static void EndPetition(SeatState s)
    {
        s.Set("due",0);s.Set("pledge",0);s.Set("elector",0);s.Set("electorTown",0);
        s.Set("pendingSeats",0);s.Set("pledgeBy",0);
    }
    private void ReleaseElectiveSponsors(Nation n)
    {
        var s=n.Seat;
        if(s.Read("collegeTerm")==0)return;
        ResetCollege(s);
        Minute(n,"College dissolved","The new succession law released the households from their endorsements. Open petitions remain due.");
    }
    private void CloseElectiveCourt(Nation n)
    {
        var s=n.Seat;
        if(s.Read("due")!=0||s.Read("broken")>0)
        {
            if(s.Read("due")!=0)RoyalMood(Competitor(n,s.Read("elector")),-6);
            Minute(n,"Unsettled electoral petition","The charter dissolved with a royal promise outstanding. The injured house received no settlement.",-4);
        }
        else if(s.Read("collegeTerm")>0)Minute(n,"College dissolved","The new charter ends the electors’ nominations.");
    }

    private void ElectiveDay(Nation n)
    {
        var s=n.Seat;
        if(s.Read("due")>0&&Day>s.Read("due"))
        {
            var person=Competitor(n,s.Read("elector"));
            RoyalMood(person,-6);
            s.Set("aggrieved",s.Read("elector"));s.Set("petitionBy",s.Read("pledgeBy"));
            EndPetition(s);TrimDiet(s,s.Read("votes"));ResetCollege(s);
            s.Add("broken",1);s.Set("defaultDay",Day);
            Minute(n,"Electoral default",$"{person?.PersonalName??"The petitioner"} lost the promised audience or office. All seats and nominations were withdrawn.",-4);
        }
        // A deceased, captured or departed petitioner cannot deliver votes.
        // An unfinished petition stays open until settled or formally released.
        for(int i=1;i<=SettledSeats(s);)
        {
            int id=s.Read("seatHolder"+i);
            if(id==0||Noble(n,id)!=null){i++;continue;}
            int held=s.Read("votes");
            for(int j=i;j<held;j++)s.Set("seatHolder"+j,s.Read("seatHolder"+(j+1)));
            s.Set("seatHolder"+held,0);s.Add("votes",-1);
            Minute(n,"Vacant seat","A household without its speaker withdrew a seat before ratification.");
        }
        if(s.Read("collegeTerm")==0)return;
        for(int i=1;i<=5;i++)
        {
            if(s.Read("noble"+i)==0)continue;
            if(Noble(n,s.Read("noble"+i)) is not {} sponsor)
            {
                s.Set("noble"+i,0);s.Set("nominee"+i,0);
                Minute(n,"Elector unavailable","A vacant household seat returned to the diet.");
            }
            else if(s.Read("nominee"+i)>0&&Noble(n,s.Read("nominee"+i))==null)
            {
                s.Set("nominee"+i,0);
                Minute(n,"Nomination withdrawn",$"{sponsor.PersonalName} may propose a new candidate.");
            }
        }
    }

    private (Citizen,string) ElectiveBallot(Nation n,Citizen[] candidates,Citizen[] citizens)
    {
        var s=n.Seat;
        var pledges=new Dictionary<int,int>();
        var nominees=new List<Citizen>(6);
        var speakers=new Dictionary<(bool,int),Citizen>();
        if(n.Leader is {} office&&s.Read("collegeTerm")==office.Sequence&&s.Read("broken")==0&&
            (s.Read("due")==0||Day<=s.Read("due")))
        for(int i=1;i<=5;i++)
        {
            if(Noble(n,s.Read("noble"+i)) is not {} member||!NobleConsent(member)||
               Noble(n,s.Read("nominee"+i)) is not {} nominee||!NobleConsent(nominee)||
               CommonHouse(member,nominee)||!speakers.TryAdd(HouseholdAccount(member),member))continue;
            pledges.Add(member.Id,nominee.Id);
            if(!nominees.Contains(nominee))nominees.Add(nominee);
        }
        var delegates=citizens.GroupBy(HouseholdAccount).Select(house=>
            speakers.TryGetValue(house.Key,out var member)?member:house.MaxBy(c=>c.Happiness)!);
        foreach(var c in candidates.OrderByDescending(c=>c.Happiness+c.Age*.3f))
        {
            if(nominees.Count==6)break;
            if(!nominees.Contains(c))nominees.Add(c);
        }
        // Reservation admits a candidate, but gives no advantage in a tie.
        var slate=nominees.OrderByDescending(c=>c.Happiness+c.Age*.3f).ThenBy(c=>c.Id);
        var result=NationalBallot(n,slate,delegates,$"Royal diet · {pledges.Count} endorsements · one vote per household.",
            pledges.Count==0?null:pledges,NobleStrength(RoyalStage(n)));
        s.Set("backers",pledges.Count);s.Set("returned",pledges.Values.Count(v=>v==result.Item1.Id));
        s.Set("lastReturn",Day);s.Set("elected",result.Item1.Id);
        return result;
    }

    // Invoked on actual accession, including a resignation between daily reviews.
    // The new monarch may discharge the inherited petition but must secure a
    // fresh diet. No mandate, spare vote or nomination follows the old ruler.
    private void ElectiveAccession(Nation n,bool regular)
    {
        var s=n.Seat;
        if(regular&&s.Read("lastReturn")==Day&&CurrentElection(n) is {} result)
        {
            int won=s.Read("returned");
            Minute(n,"Return of the electors",$"{n.Leader!.Name} won {result.WinningCandidate().Votes} of {result.Turnout} household votes. {won} of {s.Read("backers")} endorsements named the winner.",won>0?2:0);
            if(won>0)RoyalHonour(n,Competitor(n,result.Winner),"Won an endorsed election by the households.");
        }
        if(s.Read("votes")>0)TrimDiet(s,SettledSeats(s));
        if(s.Read("collegeTerm")>0)ResetCollege(s);
        if(s.Read("invitation")>0)s.Set("invitation",0);
        if(s.Read("due")>0)
            Minute(n,"Inherited promise",$"{n.Leader!.Name} must honour the previous ruler’s petition by day {s.Read("due")} or release it publicly.");
    }

    private static string DietEra(int stage,bool ages)=>stage switch
    {
        0=>"Personal oaths",1=>"Sealed writs",2=>ages?"Printed rolls":"Charter rolls",
        3=>"Public debates",_=>"Audited returns"
    };

    private List<Citizen> ElectorPool(Nation n)
    {
        var s=n.Seat;
        var pool=Trials(n);
        pool.RemoveAll(c=>c.Id==n.Leader?.Citizen);
        void Include(int id)
        {
            if(Noble(n,id) is {} c&&!pool.Contains(c))pool.Add(c);
        }
        Include(s.Read("invitation"));Include(s.Read("elector"));
        for(int i=1;i<=5;i++)
        {
            Include(s.Read("noble"+i));Include(s.Read("nominee"+i));
            Include(s.Read("seatHolder"+i));
        }
        return pool;
    }
    private static string? NobleObjection(Citizen c)=>!NobleConsent(c)?
        "Requires 30 health, 35 happiness, hunger below 20 and no court or migration order.":null;
    private string? CandidateObjection(Citizen patron,Citizen candidate,int strength)
    {
        if(CommonHouse(patron,candidate))return "A household cannot sponsor one of its own members.";
        if(NobleObjection(patron) is {} absent)return "Elector unavailable. "+absent;
        if(NobleObjection(candidate) is {} unable)return "Nominee unavailable. "+unable;
        return BallotAffinity(patron,candidate)+strength+(Interest(patron)==Interest(candidate)?3:0)<0?
            "The elector objects to the candidate’s standing, wealth or age gap. Try a closer ally.":null;
    }

    public ElectiveRecord ElectiveRoll(int nation)
    {
        var n=State.Nations[nation];
        var s=n.Seat;
        var rule=Policy(nation).Government;
        int stage=RoyalStage(n);
        bool parliament=rule.Succession==SuccessionMode.Parliament;
        string timing=n.Leader is not {} ruler?"Office vacant":
            ruler.NextDay>0?$"Next succession on day {ruler.NextDay}":"Succession on vacancy";
        string law=parliament?$"{rule.LeaderTitle} · household election · {n.Ministry.Voting}":
            $"{rule.LeaderTitle} · {rule.Succession} · the diet cannot nominate under this law";
        string standing=s.Read("broken")>0?"The injured house awaits redress.":
            s.Read("due")>0?$"{(s.Read("pledgeBy")!=0&&s.Read("pledgeBy")!=n.Leader?.Citizen?"Inherited":"Open")} petition due day {s.Read("due")}":
            LegacyProof(n)?"This reign has a mandate.":"A new mandate costs three settled seats.";
        string? recent=s.Log.LastOrDefault(x=>x.Subject=="Return of the electors") is {} poll?
            $"Day {poll.Day} · {poll.Text}":null;
        var houses=new List<NobleHouse>();
        foreach(var c in ElectorPool(n).OrderByDescending(c=>s.Read("elector")==c.Id)
            .ThenByDescending(c=>NobleSlot(s,c.Id)>0).ThenByDescending(c=>c.Wealth))
        {
            int slot=NobleSlot(s,c.Id),seats=0;
            for(int i=1;i<=s.Read("votes");i++)if(s.Read("seatHolder"+i)==c.Id)seats++;
            if(slot==0&&seats==0&&houses.Count>=5)continue;
            int nominee=slot>0?s.Read("nominee"+slot):0;
            var choice=Noble(n,nominee);
            string status=c.Id==s.Read("elector")?"Petitioner":c.Id==s.Read("invitation")?"Invited":
                c.Id==s.Read("aggrieved")?"Injured house":slot>0?"Ratified elector":"Petitioner available";
            if(!NobleConsent(c))status+=" · unavailable";
            string? endorsement=nominee==0?null:choice==null?"Withdrawn":choice.PersonalName+
                (NobleConsent(choice)&&!CommonHouse(c,choice)?"":" · suspended");
            houses.Add(new(c.PersonalName,Interest(c).ToString(),status,endorsement,seats));
        }
        return new(law,$"{timing} · {DietEra(stage,HasAges)}",standing,recent,houses.ToArray());
    }

    private void ElectiveCourt(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int value)=>s.Set(k,value);
        void Leg(int amount)=>s.Legitimacy=Math.Clamp(s.Legitimacy+amount,0,100);
        void Decision(string id,string label,string detail,int gold,int priority,Action action,string? problem=null)=>
            b.Offer(id,label,detail,gold,problem,priority,()=>{action();return detail;});

        var policy=Policy(n.Id);
        bool parliament=policy.Government.Succession==SuccessionMode.Parliament;
        var ruler=Competitor(n,n.Leader?.Citizen??0);
        int stage=RoyalStage(n),duration=3+stage,strength=NobleStrength(stage);
        int votes=V("votes"),pledge=V("pledge"),due=V("due"),pending=V("pendingSeats");
        bool broken=V("broken")>0,settled=due==0,expired=due>0&&Day>due;
        var petitioner=Competitor(n,V("elector"));
        var injured=Competitor(n,V("aggrieved"));
        var pool=ElectorPool(n);
        // Rotate willing speakers. Wealth and service give precedence, but
        // a household already heard cannot monopolise the first audience.
        var houses=pool.Where(NobleConsent)
            .OrderByDescending(c=>V("invitation")==c.Id)
            .ThenBy(c=>V("lastElector")==c.Id)
            .ThenBy(c=>NobleSlot(s,c.Id)>0)
            .ThenByDescending(c=>c.Wealth+c.ServiceDays*.25f).ThenBy(c=>c.Id)
            .DistinctBy(HouseholdAccount).ToArray();
        var rival=houses.FirstOrDefault();
        var district=VotingTowns(n).MinBy(t=>t.Loyalty);
        var hearing=MissionStop(n,V("electorTown"));
        int fee=policy.ActionGold("honour",9);
        string? block=broken||!settled||votes==5?"Resolve the current diet.":
            rival==null?"Wait for a second adult who is well enough to petition.":null;
        bool absent=pending>0&&(petitioner==null||petitioner.Id==ruler?.Id);
        bool displaced=absent||pledge==2&&hearing==null;
        string? crisis=broken?"The college has withdrawn. Pay reparations or publicly withdraw the claim.":
            displaced?"The petition has lost its speaker or district. Release it before default.":null;
        string audience=due>0?$"{petitioner?.PersonalName??"The estates"} · {(pledge==2?"hearing":"office")} due day {due}":
            $"Next audience · {rival?.PersonalName??"No willing petitioner"}";
        b.Describe("College of electors",$"Diet seats {votes}/5   ·   Mandates {V("mandates")}   ·   Kept {V("kept")}\n{audience}\n"+
            $"{DietEra(stage,HasAges)} · {duration} days to fulfil a promise · household endorsement +{strength} preference\n"+
            $"Authority {s.Legitimacy}   ·   Trust {s.Trust}   ·   {n.Leader?.Name??"Vacant"}   ·   {policy.Government.Succession}");
        b.Badge("Unanimous diet",votes==5&&settled&&!broken);
        if(crisis!=null)b.Warn(crisis);

        void Pledge(int type,int weight)
        {
            int amount=Math.Min(5-votes,weight);
            for(int i=1;i<=amount;i++)Set("seatHolder"+(votes+i),rival!.Id);
            Set("votes",votes+amount);Set("pendingSeats",amount);Set("due",Day+duration);Set("pledge",type);
            Set("elector",rival!.Id);Set("electorTown",type==2?district!.Id:0);Set("invitation",0);
            Set("pledgeBy",n.Leader!.Citizen);
        }
        bool budget=n.Treasury>=s.Reserve+fee&&(s.Orders==null||s.Orders.Ceiling>=fee);
        int prior=s.Legacy?.Roll.Count(x=>x.Citizen!=ruler?.Id)??0;
        int needed=State.World.RoyalLegacy&&s.Legacy?.Victories.Any(x=>x.Government==2)!=true?
            Math.Min(5,2+2*prior):0;
        bool seeking=!LegacyProof(n)||V("mandates")<needed||s.Trust<48||s.Legitimacy<53;
        bool time=n.Leader is not {NextDay:>0} office||office.NextDay-Day>=3;
        Decision("promise","Promise a lesser office",$"{Math.Min(2,5-votes)} seats from {rival?.PersonalName??"a petitioner"}. Pay {fee} gold within {duration} days. Default loses all seats and nominations.",0,
            seeking&&time&&budget&&votes<3?7:0,()=>Pledge(1,2),block);
        Decision("estate","Guarantee a district hearing",$"One seat from {rival?.PersonalName??"a petitioner"}. Hear {district?.Name??"the district"} within {duration} days for 3 authority.",0,
            seeking&&time&&votes<3?(!budget||votes==2?8:3):0,()=>Pledge(2,1),block??(district==null?"No free district.":null));

        void Settle()
        {
            Set("lastElector",V("elector"));EndPetition(s);RoyalMood(petitioner,3);s.Add("kept",1);
        }
        Decision("honour","Fund the promised office",$"{petitioner?.PersonalName??"The petitioner"} gains 3 happiness. Keep the seats and gain 4 authority.",9,16,
            ()=>{Settle();Leg(4);},settled||pledge==2?"No office promised.":absent||expired?"The speaker or deadline has passed.":null);
        Decision("hear","Hear the district petition",$"{hearing?.Name??"The district"} gains 7 loyalty, the petitioner gains 3 happiness. Keep the seat for 3 authority.",0,16,
            ()=>{MandateLoyalty(hearing!,7);Settle();Leg(-3);},pledge!=2||displaced||expired?"No available district with a timely petition.":null);
        Decision("release","Release a petition",$"Give up the {pending} pending seat(s). Lose 2 authority for a missing petitioner or district, otherwise 6 authority and 3 personal happiness. Earlier seats stand.",0,
            displaced||!budget&&pledge==1&&due<=Day+1?13:0,()=>{
                for(int i=votes-pending+1;i<=votes;i++)Set("seatHolder"+i,0);
                Set("votes",votes-pending);EndPetition(s);Leg(displaced?-2:-6);
                if(!displaced)RoyalMood(petitioner,-3);
            },settled||expired||pending==0?"No current named petition to release.":null);
        bool available=true;
        for(int i=1;i<=votes;i++)if(V("seatHolder"+i)>0&&Noble(n,V("seatHolder"+i))==null)available=false;
        Decision("diet","Ratify a mandate","Spend three settled seats for 14 authority and 4 trust. The contributing houses may sponsor a successor under household elections.",0,votes==5?11:5,()=>{
            if(parliament)for(int i=1;i<=3;i++)SeatNoble(n,V("seatHolder"+i));
            TrimDiet(s,3);Leg(14);s.Trust=Math.Min(100,s.Trust+4);s.Add("mandates",1);
            Set("mandateBy",ruler!.Id);Set("mandateTerm",n.Leader!.Sequence);
            RoyalHonour(n,ruler,$"Ratified by a diet with {votes} pledged seats.");
        },votes<3||!settled||broken?"Needs three settled seats.":!available?"A speaker is missing. Review the roll tomorrow.":
            ruler==null?"The sovereign must be present.":null);
        Decision("repair","Pay reparations",$"Reopen negotiations. {injured?.PersonalName??"The injured petitioner"} recovers 6 happiness if present. Lost votes stay withdrawn.",12,20,()=>{
            RoyalMood(injured,6);Set("broken",0);Set("aggrieved",0);Set("petitionBy",0);
        },broken?null:"No defaults.");
        Decision("yield","Withdraw the claim","Accept a public reprimand for 9 authority. The injured elector receives no recompense.",0,16,()=>{
            Set("broken",0);Set("aggrieved",0);Set("petitionBy",0);Leg(-9);
        },broken?null:"No defaults.");
        if(block==null)
        foreach(var c in houses.Skip(1).Take(3))
            Decision("invite"+c.Id,"Summon "+c.PersonalName,$"{Interest(c)} · hear this house next instead of {rival!.PersonalName}. A summons uses the day and grants no votes.",0,0,()=>Set("invitation",c.Id));
        if(!parliament||broken||V("collegeTerm")==0)return;
        var offered=new HashSet<(bool,int)>();
        for(int i=1;i<=5;i++)
        {
            if(Noble(n,V("noble"+i)) is not {} speaker||!offered.Add(HouseholdAccount(speaker)))continue;
            if(V("nominee"+i)>0)continue;
            int slot=i;
            var shortlist=pool.Where(c=>!CommonHouse(speaker,c))
                .Select(c=>(Candidate:c,Block:CandidateObjection(speaker,c,strength),
                    Merit:BallotAffinity(speaker,c)+(Interest(speaker)==Interest(c)?3:0)))
                .OrderByDescending(p=>p.Block==null).ThenByDescending(p=>p.Merit).ThenBy(p=>p.Candidate.Id);
            foreach(var item in shortlist.Take(3))
            {
                var c=item.Candidate;
                Decision($"back{speaker.Id}-{c.Id}",$"{speaker.PersonalName} backs {c.PersonalName}",
                    $"Reserve a place on the next household ballot for {Interest(c)}. The sponsoring house sends its elector with +{strength} preference. No guaranteed vote. Both must remain willing.",0,
                    settled&&!seeking?3:0,()=>Set("nominee"+slot,c.Id),item.Block??(!settled?"First resolve the pending promise.":null));
            }
        }
    }
}
