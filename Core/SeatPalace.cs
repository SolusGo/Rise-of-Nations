using E=Sovereign.Core.NationEffect;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void PalacePriority(SeatBoard b,string id,int priority)
    {
        int i=b.Choices.FindIndex(a=>a.Id==id);
        if(i>=0)b.Choices[i]=b.Choices[i] with {Priority=priority};
    }

    private void PalaceBoard(Nation n,SeatBoard b)
    {
        if(n.Seat.Number==16)PalaceHearing(n,b);
        else AcademyPilot(n,b);
    }
    private void PalaceDay(Nation n)
    {
        if(n.Seat.Number==16)PalaceHearingDay(n);
        else AcademyPilotDay(n);
    }
    private void ClosePalace(Nation n)
    {
        var s=n.Seat;
        if(s.Read("palaceDue")>0)Minute(n,"Hearing dissolved","The change of charter ended the contest without installing a minister.");
        if(s.Read("reviewDue")>0)Minute(n,"Pilot dissolved","The change of charter closed the field trial. Services already rendered stand.");
    }
    public static string PalaceProcedure(int tier)=>tier switch
    {
        1=>"Oral challenges",2=>"District return",3=>"Written examinations",4=>"Confidence hearing",
        5=>"Independent audit",_=>"No open hearing"
    };

    private static void EndHearing(SeatState s)
    {
        foreach(string k in new[]{"palaceDue","palaceTier","palaceInc","palaceRival","palaceOffice","palaceTown","palaceTerm","palaceTest","palaceWitness","palaceAppointed"})
            s.Accounts.Remove(k);
    }
    private bool CanContest(Nation n,Portfolio role,Citizen incumbent,Citizen c)=>
        c.Id!=incumbent.Id&&HouseholdAccount(c)!=HouseholdAccount(incumbent)&&AvailableMinister(n,c)&&
        DynasticVolunteer(n,c)&&n.Ministry.Cabinet.Count(e=>e.Key!=role&&e.Value.Citizen==c.Id)<3;

    private string? PalaceBarrier(Nation n)
    {
        var s=n.Seat;int V(string k)=>s.Read(k);
        var p=(Portfolio)(V("palaceOffice")-1);
        if(n.Leader?.Sequence!=V("palaceTerm")||n.SeatLostDay>0)return "The sovereign cannot preside. Withdraw the challenge.";
        if(!n.Ministry.Cabinet.TryGetValue(p,out var job)||job.Citizen!=V("palaceInc")||job.Day!=V("palaceAppointed")||
            V("client")!=job.Citizen||Competitor(n,job.Citizen) is not {} minister||!AvailableMinister(n,minister))
            return "The favourite no longer holds this appointment. Withdraw the challenge.";
        if(Competitor(n,V("palaceRival")) is not {} challenger||!CanContest(n,p,minister,challenger))
            return "The other household has no eligible candidate. Restore eligibility or withdraw.";
        return V("palaceTier") switch
        {
            1 when challenger.Fatigue>70=>"Give the challenger time to rest to 70 fatigue or below.",
            2 when MandateTown(n,V("palaceTown")) is not {Residents:>0,Loyalty:>=40}=>"Restore the district to 40 loyalty.",
            4 when n.Ministry.Approval<45=>"Recover 45% approval before the hearing.",
            5 when Competitor(n,V("palaceWitness")) is not {} peer||!DynasticVolunteer(n,peer)||
                HouseholdAccount(peer)==HouseholdAccount(minister)||HouseholdAccount(peer)==HouseholdAccount(challenger)=>
                "The independent witness must remain available and outside both houses.",
            _=>null
        };
    }

    private void PalaceHearingDay(Nation n)
    {
        var s=n.Seat;int V(string k)=>s.Read(k);
        if(V("palaceService")>0)
        {
            if(!n.Ministry.Cabinet.TryGetValue((Portfolio)(V("lastOffice")-1),out var job)||job.Citizen!=V("lastWinner"))
            {
                s.Set("palaceService",0);
                Minute(n,"Cabinet mandate lost","The confirmed minister no longer holds the portfolio.",-2);
            }
            else s.Add("palaceService",-1);
        }
        if(V("palaceDue")==0)return;
        if(Day>=V("palaceDue")||n.Leader?.Sequence!=V("palaceTerm")||V("client")!=V("palaceInc"))
        {
            EndHearing(s);s.Set("rivalry",Math.Max(4,V("rivalry")));s.Add("palaceLapses",1);
            Minute(n,"Challenge unresolved","The appointment went unreviewed. Hear the opposition or mediate the resulting deadlock.",-3);
        }
    }

    private void PalaceHearing(Nation n,SeatBoard b)
    {
        var s=n.Seat;int V(string k)=>s.Read(k);
        var m=n.Ministry;int due=V("palaceDue"),tier=due>0?V("palaceTier"):MandateEra(n)+1;
        PalacePriority(b,"purge",0); // Do not destroy the last sponsored seat in an otherwise quiet court.
        if(V("rivalry")>=4)PalacePriority(b,"petition",7);
        if(due==0)
        {
            int id=V("client");
            var job=m.Cabinet.FirstOrDefault(a=>a.Value.Citizen==id);
            var minister=Competitor(n,id);
            var pool=Trials(n);
            var rival=minister==null?null:pool.Where(c=>CanContest(n,job.Key,minister,c))
                .OrderByDescending(c=>MinistryScore(n,job.Key,c)).ThenBy(c=>c.Id).FirstOrDefault();
            var peer=tier!=5||minister==null||rival==null?null:pool.FirstOrDefault(c=>c.Id!=n.Leader?.Citizen&&
                DynasticVolunteer(n,c)&&HouseholdAccount(c)!=HouseholdAccount(minister)&&HouseholdAccount(c)!=HouseholdAccount(rival));
            var town=tier==2?VotingTowns(n).Where(t=>t.OccupyingNation==null&&t.Loyalty>=40&&t.Residents>0)
                .OrderBy(t=>t.Loyalty).ThenBy(t=>t.Id).FirstOrDefault():null;
            string rule=tier switch{1=>"The challenger must rest before speaking.",2=>$"{town?.Name??"A district"} needs 40 loyalty.",
                3=>"The papers cost 3 wood.",4=>"Hold 45% approval.",_=>$"{peer?.PersonalName??"A third household"} must witness the audit."};
            b.Describe(b.Title,b.Briefing+$"\n{PalaceProcedure(tier)} · Decisions {V("palaceRulings")} · Mandate {V("palaceService")} days");
            b.Offer("palaceHearing","Open a contest for "+(job.Value==null?"a seat":SeatPersonalities.Label(job.Key)),
                $"{rival?.PersonalName??"Another house"} challenges {minister?.PersonalName??"the favourite"}. {rule} Rule within four days or face deadlock.",3,
                minister==null||job.Value==null||!AvailableMinister(n,minister)||V("patrons")==0?"Sponsor a serving minister first.":
                rival==null?"Requires a willing civilian from another household with room for this office.":
                V("rivalry")>=4||n.SeatLostDay>0?"Restore order and access to the capital first.":
                V("palaceService")>0?"The previous cabinet mandate still runs.":
                tier==1&&rival.Fatigue>70||tier==2&&town==null||tier==4&&m.Approval<45||tier==5&&peer==null||
                tier==3&&!CanPayNearby(n.Id,new(){[R.Wood]=3},n.Capital)?rule:null,
                !n.Computer||n.MissedPay is {Count:>0}||n.MealCoverage<.95f?0:10,()=>{
                    if(tier==3)SpendNear(n.Id,R.Wood,3,n.Capital);
                    s.Set("palaceDue",Day+5);s.Set("palaceInc",id);s.Set("palaceRival",rival!.Id);
                    s.Set("palaceOffice",1+(int)job.Key);s.Set("palaceTier",tier);s.Set("palaceTerm",n.Leader!.Sequence);
                    s.Set("palaceAppointed",job.Value!.Day);s.Set("palaceTown",town?.Id??0);s.Set("palaceWitness",peer?.Id??0);
                    return $"{rival.PersonalName} challenged {minister!.PersonalName} for {SeatPersonalities.Label(job.Key)}.";
                });
            return;
        }
        PalacePriority(b,"patron",0);
        var p=(Portfolio)(V("palaceOffice")-1);
        var holder=Competitor(n,V("palaceInc"));var challenger=Competitor(n,V("palaceRival"));
        string? block=PalaceBarrier(n);
        if(block!=null&&b.Crisis==null)b.Warn(block);
        int a=holder==null?0:MinistryScore(n,p,holder),c=challenger==null?0:MinistryScore(n,p,challenger);
        int loyalty=m.Cabinet.TryGetValue(p,out var role)?role.Loyalty:0;
        int margin=c-a+(V("palaceTest")>0?8:0)+(tier==4?(55-m.Approval)/3:0)+(55-loyalty)/4;
        bool change=margin>0;
        b.Describe(b.Title,b.Briefing+$"\n{PalaceProcedure(tier)} · {SeatPersonalities.Label(p)} · {holder?.PersonalName} {a} vs {challenger?.PersonalName} {c} · Challenger margin {margin:+#;-#;0} · Rule by day {due-1}");
        string Rule(bool replace)
        {
            var winner=(replace?challenger:holder)!;
            var loser=(replace?holder:challenger)!;
            bool accepted=replace==change;
            if(replace)
            {
                if(AssignMinister(n.Id,p,winner.Id) is {} why)throw new InvalidOperationException(why);
                s.Set("client",winner.Id);s.Add("palaceRotations",1);
            }
            var appointment=m.Cabinet[p];
            m.Cabinet[p]=appointment with {Loyalty=Math.Clamp(appointment.Loyalty+(accepted?8:-8),0,100)};
            RoyalMood(loser,accepted?-2:-6);RoyalMood(winner,4);
            MandateRelation(s,(int)Interest(loser),accepted?-1:-5);
            MandateRelation(s,(int)Interest(winner),3);
            if(tier==2&&MandateTown(n,V("palaceTown")) is {} t)MandateLoyalty(t,accepted?4:-6);
            if(tier==1)challenger!.Fatigue=Math.Min(100,challenger.Fatigue+6);
            if(tier==5)RoyalMood(Competitor(n,V("palaceWitness")),accepted?4:-6);
            s.Set("rivalry",accepted?Math.Max(0,V("rivalry")-2):V("rivalry")+4);
            s.Trust=Math.Clamp(s.Trust+(accepted?2:-5),0,100);
            s.Set("lastOffice",1+(int)p);s.Set("lastWinner",winner.Id);s.Set("lastLoser",loser.Id);
            s.Set("lastRuling",Day);s.Add("palaceRulings",1);s.Set("palaceService",accepted?5+tier:0);
            if(!accepted)s.Add("palaceOverrides",1);
            EndHearing(s);
            string record=$"{winner.PersonalName} won {SeatPersonalities.Label(p)} against {loser.PersonalName}, "+(accepted?"with the panel.":"by royal override.");
            RoyalHonour(n,winner,record);
            return record;
        }
        string Detail(bool replace)=>replace==change?
            $"Follow the panel. Gain 2 trust, 8 loyalty and 8% civic building for {5+tier} days. Rivalry falls by two.":
            "Override the panel. Lose 5 trust and 8 minister loyalty. Rivalry rises by four.";
        b.Offer("palaceTest","Grant the challenger a practical test","An extra hearing adds eight to the challenger’s margin. The deadline stays fixed.",4,
            block??(V("palaceTest")>0||due<=Day+1?"No second test or extension.":null),n.Computer&&margin is >-8 and <=0&&loyalty<50?18:0,()=>{
                s.Set("palaceTest",1);return "Practical evidence entered the record.";
            });
        b.Offer("palaceConfirm","Confirm "+(holder?.PersonalName??"the incumbent"),Detail(false),0,block,change?0:16,()=>Rule(false));
        b.Offer("palaceReplace","Appoint "+(challenger?.PersonalName??"the challenger"),"Transfer this portfolio and patronage. "+Detail(true),0,
            block,change&&n.Computer?16:0,()=>Rule(true));
        b.Offer("palaceWithdraw","Withdraw the challenge","Leave the cabinet intact. Lose two authority and add one rivalry.",0,null,
            block!=null||!n.Computer&&change?10:0,()=>{
                s.Legitimacy=Math.Max(0,s.Legitimacy-2);s.Add("rivalry",1);EndHearing(s);return "Neither house obtained a public mandate.";
            });
    }
}

public sealed partial class NationPolicy
{
    internal static void PalaceEffects(SeatState s,Action<E,float> change)
    {
        if(s.Number==16&&s.Read("palaceService")>0)change(E.CivicBuilding,.08f);
        if(s.Number==17&&s.Read("pilotDays")>0)
        {
            change(s.Read("pilotLaw")==1?E.Recovery:E.Housebuilding,.12f);
            change(E.Influence,-.05f);
        }
    }
}
