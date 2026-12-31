namespace Sovereign.Core;

public enum VisitKind { Recognition, Courtesy, Culture, Games, Students, Academy, Trade, Cabinet, Conference, Development, RoyalMarriage, Asylum, RequestAsylum, CharterExchange }
public sealed record StateVisit(VisitKind Kind,int Host,int Charter,int HostCharter,int Sovereign,int HostLeader,
    int Envoy,int Third,int Sent,int Accepted=0)
{
    public int Deadline=>Accepted==0?Sent+4:Accepted+StateVisitRules.Duration(Kind);
}
public sealed record VisitRecord(int Day,VisitKind Kind,int Partner,int Leader,int Peer,bool Success,string Detail);

public sealed class ForeignOffice
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<RoyalBond>? Bonds {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public AsylumGrant? Asylum {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CharterAccord? Accord {get;set;}
    public StateVisit? Outgoing {get;set;}
    public int Next {get;set;}
    public List<VisitRecord> Record {get;set;}=[];

    internal void Validate(int day,int owner,int count)
    {
        Accord?.Validate(day,owner,count);
        bool Other(int id)=>id>=0 && id<count && id!=owner;
        if(Bonds is {} pairs && (pairs.Count>12 || pairs.Any(p=>p==null || !Other(p.Nation) ||
            p.Person<=0 || p.Spouse<=0 || p.Person==p.Spouse || p.Signed<1 || p.Signed>day) ||
            pairs.Select(p=>p.Person).Distinct().Count()!=pairs.Count))
            throw new InvalidDataException("Invalid foreign marriage.");
        if(Asylum is {} grant && (!Other(grant.Host) || grant.Holder<=0 || grant.Since<1 || grant.Since>day || grant.Until<day))
            throw new InvalidDataException("Invalid asylum grant.");
        if(Next<0 || Next>day+12 || Record==null || Record.Count>24 ||
           Record.Any(x=>x==null || x.Day<1 || x.Day>day || !Enum.IsDefined(x.Kind) || !Other(x.Partner) ||
               x.Leader<=0 || x.Peer<=0 || string.IsNullOrWhiteSpace(x.Detail) || x.Detail.Length>1024))
            throw new InvalidDataException("Invalid foreign office register.");
        if(Outgoing is {} v && (!Other(v.Host) || v.Charter is <1 or >765 || v.HostCharter is <1 or >765 ||
            !Enum.IsDefined(v.Kind) || v.Sovereign<=0 || v.HostLeader<=0 || v.Envoy<=0 || v.Sent<1 || v.Sent>day || day>v.Deadline || Next>v.Sent ||
            v.Kind is not (VisitKind.Students or VisitKind.Cabinet) && v.Envoy!=v.Sovereign ||
            v.Kind==VisitKind.Students && v.Envoy==v.Sovereign ||
            v.Accepted!=0 && (v.Accepted<v.Sent || v.Accepted>=v.Sent+4 || v.Accepted>day) ||
            (v.Kind==VisitKind.Development ? !Other(v.Third)||v.Third==v.Host : v.Third!=-1)))
            throw new InvalidDataException("Invalid diplomatic mission.");
    }

    internal void Note(VisitRecord entry)
    {
        if(Record.Count==24)Record.RemoveAt(0);
        Record.Add(entry);
    }
}

public static class StateVisitRules
{
    public static int Duration(VisitKind kind)=>kind switch
    {
        VisitKind.Courtesy or VisitKind.Recognition or VisitKind.Asylum or VisitKind.RequestAsylum=>1,VisitKind.RoyalMarriage=>3,VisitKind.Students or VisitKind.Academy or VisitKind.Development=>4,_=>2
    };
    public static int Fee(VisitKind kind)=>kind switch
    {
        VisitKind.Courtesy or VisitKind.Recognition=>2,VisitKind.Trade or VisitKind.CharterExchange=>8,VisitKind.Development=>12,
        VisitKind.Students or VisitKind.Conference or VisitKind.Asylum or VisitKind.RequestAsylum=>6,VisitKind.RoyalMarriage=>12,_=>4
    };
    public static string Name(VisitKind kind)=>kind switch
    {
        VisitKind.Recognition=>"Recognise the government",VisitKind.Courtesy=>"Honour the new leader",
        VisitKind.Culture=>"Cultural agreement",VisitKind.Games=>"International sporting invitation",
        VisitKind.Students=>"Student exchange",VisitKind.Academy=>"Research exchange",
        VisitKind.Trade=>"Commercial concession",VisitKind.Cabinet=>"Ministerial mission",
        VisitKind.Conference=>"Scientific conference",VisitKind.Development=>"Joint development grant",
        VisitKind.RoyalMarriage=>"Propose a royal marriage",VisitKind.Asylum=>"Offer political asylum",
        VisitKind.RequestAsylum=>"Request political asylum",
        VisitKind.CharterExchange=>"Charter exchange",
        _=>throw new ArgumentOutOfRangeException(nameof(kind))
    };
    public static string Terms(VisitKind kind)=>kind switch
    {
        VisitKind.CharterExchange=>"Each country can earn the other a benefit on eight daily reviews. Four deliveries each earn both governments two trust and improve relations. Withdrawal harms relations. Keep the research pact or alliance active.",
        VisitKind.Recognition=>"Both governments gain two authority. Once for this foreign leader within the recorded history.",
        VisitKind.Courtesy=>"Respond to a succession within six days. The host gains three trust and the new leader gains foreign standing.",
        VisitKind.Culture=>"Both governments gain two trust. Delegates exchange accounts of their charter traditions.",
        VisitKind.Games=>"A sports or gaming government hosts an exhibition. The stronger delegate earns six experience, the other two. No league credit.",
        VisitKind.Students=>"A young adult from a working school gains eight experience. The host needs an operating school too.",
        VisitKind.Academy=>"A research pact lets both leaders study together. Both gain four experience without unlocking a technology.",
        VisitKind.Trade=>"A supplier with a recent delivery receives six of the eight gold as a concession. Goods remain on the normal delivery schedule.",
        VisitKind.Cabinet=>"Your serving minister earns five experience and eases six grievance in each capital.",
        VisitKind.Conference=>"A scientific or educational government with a research pact hosts a conference. Both leaders gain two intelligence.",
        VisitKind.Development=>"Both partners must be allied to a third government. Ten of the twelve gold go to its treasury.",
        VisitKind.RoyalMarriage=>"Two consenting monarchs keep separate thrones. Both gain four authority. Reception rises by twelve while both reign and six after succession while both live. Existing marriages prevent another union.",
        VisitKind.Asylum or VisitKind.RequestAsylum=>"The country giving refuge pays six gold. Recognise a displaced government for up to one year. Evacuate its leader separately. No army passage or territorial transfer.",
        _=>""
    };
}

public sealed partial class Simulation
{
    public (int Score,string Reasons) VisitReception(int source,int host)
    {
        if(!HasDiplomacy || !ValidParties(source,host) || !KnowsNation(source,host))return (0,"No contact.");
        var a=State.Nations[source];var b=State.Nations[host];
        var r=Attitude(host,source);
        int history=Math.Clamp((int)(r.Trust*.35f-r.Grievance*.4f),-35,25);
        int affinity=Policy(source).Government.Group==Policy(host).Government.Group?6:0;
        int agreement=0;
        for(int i=0;i<PoliticalIdentity.Count;i++)
        {
            int left=PoliticalIdentity.Weight(a,(PoliticalAxis)i),right=PoliticalIdentity.Weight(b,(PoliticalAxis)i);
            if(left!=0 && right!=0)agreement+=Math.Sign(left*right);
        }
        int policy=Math.Clamp(agreement*2,-10,10);
        int legitimacy=Math.Clamp((a.Seat.Legitimacy-50)/5,-10,10);
        int personal=0;
        if(a.Leader!=null && b.Leader!=null && b.Seat.Office is {} office)
            foreach(var e in office.Record)
                if(e.Partner==source && e.Leader==b.Leader.Citizen && e.Peer==a.Leader.Citizen && Day-e.Day<=24)
                    personal+=e.Success?2:-3;
        personal=Math.Clamp(personal,-9,8);
        int family=MarriageAffinity(a,b);
        int score=Math.Clamp(50+history+affinity+policy+legitimacy+personal+family,0,100);
        return (score,$"Base 50 · diplomatic history {history:+0;-0;0} · related governments {affinity:+0;-0;0} · political agreement {policy:+0;-0;0} · authority {legitimacy:+0;-0;0} · current leaders {personal:+0;-0;0} · royal ties {family:+0;-0;0}");
    }

    private bool VisitSchool(Nation n)=>ReviewSites(n.Id).Any(b=>b.Nation==n.Id &&
        b.Kind is BuildingKind.School or BuildingKind.University && b.Complete && b.Health>0 && SiteOperational(b));
    private bool JointPartner(int a,int b,int c)=>ValidParties(a,c) && ValidParties(b,c) &&
        State.Nations[c].AbsorbedBy==null && KnowsNation(a,c) && KnowsNation(b,c) &&
        LiveTreaties(a,c,TreatyKind.DefensiveAlliance).Any() && LiveTreaties(b,c,TreatyKind.DefensiveAlliance).Any();

    public (StateVisit? Plan,string? Issue) PlanVisit(int source,int host,VisitKind kind)
    {
        if(!HasDiplomacy || !ValidParties(source,host) || !Enum.IsDefined(kind) || !KnowsNation(source,host))
            return (null,"Establish diplomatic contact first.");
        var a=State.Nations[source];var b=State.Nations[host];
        if(a.Seat.Office?.Outgoing!=null)return (null,"Finish or recall the current delegation.");
        if(a.Seat.Office?.Next>Day)return (null,"Allow the foreign office to prepare another mission.");
        if(b.Seat.Office?.Outgoing?.Host==source)return (null,"Review the incoming invitation first.");
        if(a.Leader==null || b.Leader==null)return (null,"Both governments need serving leaders.");
        int envoy=kind switch
        {
            VisitKind.Cabinet=>a.Ministry.Cabinet.Values.FirstOrDefault(m=>ServingDirector(a,m.Citizen)!=null)?.Citizen??0,
            VisitKind.Students=>Trials(a).FirstOrDefault(c=>c.Age<=25 && c.Id!=a.Leader.Citizen && ScienceWilling(c))?.Id??0,
            _=>a.Leader.Citizen
        };
        int third=kind==VisitKind.Development?State.Nations.FirstOrDefault(n=>JointPartner(source,host,n.Id))?.Id??-1:-1;
        var visit=new StateVisit(kind,host,a.Seat.Number,b.Seat.Number,a.Leader.Citizen,b.Leader.Citizen,envoy,third,Day);
        var problem=VisitProblem(a,visit);
        return (problem==null?visit:null,problem);
    }

    private string? VisitProblem(Nation a,StateVisit v)
    {
        if(!ValidParties(a.Id,v.Host))return "The host government is unavailable.";
        var b=State.Nations[v.Host];
        int source=a.Id,host=b.Id;
        bool asylum=v.Kind is VisitKind.Asylum or VisitKind.RequestAsylum;
        if(!HasDiplomacy || !KnowsNation(source,host) || !KnowsNation(host,source) || MayFight(source,host) ||
           a.AbsorbedBy!=null || b.AbsorbedBy!=null || a.Exile!=null || b.Exile!=null ||
           (!asylum && (a.SeatLostDay!=0 || b.SeatLostDay!=0)))
            return "Requires mutual contact and two free governments at peace.";
        if(a.Seat.Number!=v.Charter || b.Seat.Number!=v.HostCharter ||
           a.Leader?.Citizen!=v.Sovereign || b.Leader?.Citizen!=v.HostLeader ||
           !State.Citizens.TryGetValue(v.Sovereign,out var left) || !CanServe(left,source) ||
           !State.Citizens.TryGetValue(v.HostLeader,out var right) || !CanServe(right,host))
            return "The charter or leadership changed.";
        var payer=v.Kind==VisitKind.RequestAsylum?b:a;
        if(v.Accepted==0 && payer.Treasury-StateVisitRules.Fee(v.Kind)<payer.Seat.Reserve)
            return $"{payer.Name} must keep {payer.Seat.Reserve} gold after paying for the visit.";
        if(v.Kind is VisitKind.Recognition or VisitKind.Courtesy && a.Seat.Office?.Record.Any(r=>
            r.Kind==v.Kind && r.Partner==host && r.Peer==v.HostLeader && r.Success)==true)
            return "This leader already received this honour.";
        return v.Kind switch
        {
            VisitKind.CharterExchange=>ExchangeProblem(a,b),
            VisitKind.RoyalMarriage=>RoyalVisitIssue(a,b,left,right),
            VisitKind.Asylum=>AsylumIssue(b,a),
            VisitKind.RequestAsylum=>AsylumIssue(a,b),
            VisitKind.Courtesy when b.Leader.Sequence<2 || v.Sent-b.Leader.SinceDay>6=>"Choose a new foreign leader within six days of accession.",
            VisitKind.Games when (v.Charter is <351 or >400) && (v.HostCharter is <351 or >400)=>"Either partner must run a sports or gaming organisation.",
            VisitKind.Students when ServingDirector(a,v.Envoy) is not {} student || !ScienceWilling(student) ||
                student.Age<16 || v.Sent==Day && student.Age>25 ||
                !VisitSchool(a) || !VisitSchool(b)=>"Requires a willing student aged 16–25 at departure and two operating schools.",
            VisitKind.Academy or VisitKind.Conference when !LiveTreaties(source,host,TreatyKind.ResearchPact).Any()=>"Maintain an active research partnership.",
            VisitKind.Conference when (v.Charter is <241 or >280) && (v.HostCharter is <241 or >280)=>"Invite a scientific or educational government.",
            VisitKind.Trade when !ActiveAgreements(source,host).Any(t=>t.Kind is TreatyKind.GrainSupply or TreatyKind.IronSupply && t.Receiver==host &&
                t.LastDeliveryDay>0 && Day-t.LastDeliveryDay<=6)=>"A supplier must have delivered within six days.",
            VisitKind.Cabinet when ServingDirector(a,v.Envoy)==null || !a.Ministry.Cabinet.Values.Any(m=>m.Citizen==v.Envoy)=>"Appoint an available minister.",
            VisitKind.Development when !JointPartner(source,host,v.Third)=>"Both governments must share a defensive ally.",
            _=>null
        };
    }

    public string? SendVisit(int source,int host,VisitKind kind)
    {
        var (plan,issue)=PlanVisit(source,host,kind);
        if(issue!=null)return issue;
        var a=State.Nations[source];
        (a.Seat.Office??=new()).Outgoing=plan;
        Minute(a,"Invitation sent",$"{StateVisitRules.Name(kind)} · {State.Nations[host].Name}. No fee until accepted.");
        return null;
    }

    public string? RespondVisit(int host,int source,int sent,bool accept)
    {
        if(!ValidParties(source,host) || State.Nations[source].Seat.Office?.Outgoing is not {} v ||
            v.Sent!=sent || v.Host!=host || v.Accepted!=0 || Day>=v.Deadline)return "This invitation is no longer open.";
        var a=State.Nations[source];
        if(!accept){CloseVisit(a,v,false,"Invitation declined");return null;}
        if(VisitProblem(a,v) is {} reason)return reason;
        int cost=StateVisitRules.Fee(v.Kind);
        var payer=v.Kind==VisitKind.RequestAsylum?State.Nations[host]:a;
        payer.Spend(Resource.Gold,cost);
        a.Seat.Office!.Outgoing=v with {Accepted=Day};
        Minute(a,"Mission accepted",$"{StateVisitRules.Name(v.Kind)} · {payer.Name} paid {cost} gold.");
        Minute(State.Nations[host],"Visiting delegation",$"Accepted a visit from {a.Name}. {payer.Name} paid {cost} gold.");
        return null;
    }

    public bool RecallVisit(int source,int host,int sent)
    {
        if(!ValidParties(source,host) || State.Nations[source].Seat.Office?.Outgoing is not {} v ||
            v.Host!=host || v.Sent!=sent)return false;
        CloseVisit(State.Nations[source],v,false,"Mission withdrawn");
        return true;
    }

    private void CloseVisit(Nation a,StateVisit v,bool success,string detail)
    {
        var b=State.Nations[v.Host];var office=a.Seat.Office!;
        office.Outgoing=null;
        office.Next=Day+(success?8:4);
        string label=StateVisitRules.Name(v.Kind);
        string note=label+" · "+detail;
        office.Note(new(Day,v.Kind,b.Id,v.Sovereign,v.HostLeader,success,note));
        (b.Seat.Office??=new()).Note(new(Day,v.Kind,a.Id,v.HostLeader,v.Sovereign,success,note));
        Minute(a,b.Name,note);Minute(b,a.Name,note);
        if(success || v.Accepted>0)
        {
            int trust=success?4:-2,grievance=success?v.Kind==VisitKind.Cabinet?-6:-1:1;
            ChangeRelation(a.Id,b.Id,trust,grievance,note);
            ChangeRelation(b.Id,a.Id,trust,grievance,note);
            RecordDiplomacy(a.Id,b.Id,v.Envoy,note);
        }
    }

    private void FinishVisit(Nation a,StateVisit v)
    {
        var b=State.Nations[v.Host];
        var left=State.Citizens[v.Envoy];var right=State.Citizens[v.HostLeader];
        string report=left.PersonalName+" met "+right.PersonalName+". ";
        switch(v.Kind)
        {
            case VisitKind.RoyalMarriage:
                ConcludeMarriage(a,b,left,right);
                ConcludeMarriage(b,a,right,left);
                report+="Both monarchs signed. The two crowns remain independent.";break;
            case VisitKind.Asylum:
            case VisitKind.RequestAsylum:
                var guest=v.Kind==VisitKind.Asylum?b:a;
                var refuge=guest==a?b:a;
                GrantAsylum(guest,refuge);
                report+=$"{refuge.Name} granted {guest.Name} one year of refuge.";break;
            case VisitKind.Recognition:
                a.Seat.Legitimacy=Math.Min(100,a.Seat.Legitimacy+2);
                b.Seat.Legitimacy=Math.Min(100,b.Seat.Legitimacy+2);
                report+="Mutual recognition.";break;
            case VisitKind.Courtesy:
                b.Seat.Trust=Math.Min(100,b.Seat.Trust+3);
                if(b.Ministry.Current is {} leader)leader.ForeignStanding=Math.Min(100,leader.ForeignStanding+4);
                report+="Congratulations on "+(b.Ministry.Current?.Ceremony??"the new term")+".";break;
            case VisitKind.Culture:
                a.Seat.Trust=Math.Min(100,a.Seat.Trust+2);b.Seat.Trust=Math.Min(100,b.Seat.Trust+2);
                report+=Policy(a.Id).Government.Name+" and "+Policy(b.Id).Government.Name+" celebrated their traditions.";break;
            case VisitKind.Games:
                bool first=left.Experience-left.Fatigue+RandomInt(Day*31+left.Id,21)>=
                    right.Experience-right.Fatigue+RandomInt(Day*31+right.Id,21);
                AddExperience(left,first?6:2);AddExperience(right,first?2:6);
                report+=(first?a.Name:b.Name)+" won the exhibition.";break;
            case VisitKind.Students:
                AddExperience(left,8);report+="The student completed a placement.";break;
            case VisitKind.Academy:
                AddExperience(left,4);AddExperience(right,4);report+="Joint research seminar completed.";break;
            case VisitKind.Trade:
                b.SetTreasury(b.Treasury+6);report+="Six gold paid to the supplier.";break;
            case VisitKind.Cabinet:
                AddExperience(left,5);report+="The minister addressed outstanding grievances.";break;
            case VisitKind.Conference:
                foreach(var party in new[]{a,b})
                    if(party.Ministry.Current is {} term)
                    {
                        int i=(int)LeadershipSkill.Intelligence;
                        term.Skills[i]=Math.Min(100,term.Skills[i]+2);
                    }
                report+="The two leaders concluded a scientific conference.";break;
            case VisitKind.CharterExchange:
                SignExchange(a,b);
                report+=$"Eight-day exchange · {SeatPlatform.For(v.Charter).Name} and {SeatPlatform.For(v.HostCharter).Name}.";break;
            case VisitKind.Development:
                var ally=State.Nations[v.Third];
                ally.SetTreasury(ally.Treasury+10);
                ChangeRelation(ally.Id,a.Id,4,-2,"Regional development partnership");
                ChangeRelation(ally.Id,b.Id,2,-1,"Regional development partnership");
                report+=ally.Name+" received ten gold.";break;
        }
        CloseVisit(a,v,true,report);
    }

    private void EndStateVisits(int nation,string reason)
    {
        if(!HasDiplomacy)return;
        EndExchange(State.Nations[nation],reason);
        foreach(var party in State.Nations)
            if(party.Seat.Office?.Outgoing is {} mission && (party.Id==nation || mission.Host==nation || mission.Third==nation))
                CloseVisit(party,mission,false,reason);
    }

    private void VisitDay(Nation a)
    {
        if(!HasDiplomacy)return;
        var office=a.Seat.Office;
        if(office!=null)ReviewForeignHouseholds(a,office);
        if(office?.Outgoing is {} v)
        {
            if(v.Accepted==0 && Day>=v.Deadline){CloseVisit(a,v,false,"Invitation expired");return;}
            if(VisitProblem(a,v) is {} cause){CloseVisit(a,v,false,cause);return;}
            if(v.Accepted==0 && Day>v.Sent && State.Nations[v.Host].Computer)
            {
                var receiver=State.Nations[v.Host];
                bool safe=v.Kind!=VisitKind.RequestAsylum || receiver.MealCoverage>=.98f &&
                    receiver.MissedPay is not {Count:>0} && receiver.Treasury>=RoutineReserve(receiver)+StateVisitRules.Fee(v.Kind);
                RespondVisit(v.Host,a.Id,v.Sent,safe && VisitReception(a.Id,v.Host).Score>=45);
            }
            else if(v.Accepted>0 && Day>=v.Deadline)FinishVisit(a,v);
            return;
        }
        if(a.Computer && a.SeatLostDay>0 && a.Leader!=null && a.Exile==null && office?.Asylum==null &&
            (office?.Next??0)<=Day && Day-a.SeatLostDay>=2 && (Day-a.SeatLostDay)%4==2)
        {
            foreach(var peer in State.Nations.Where(peer=>peer.Id!=a.Id && KnowsNation(a.Id,peer.Id))
                .OrderByDescending(peer=>VisitReception(a.Id,peer.Id).Score).ThenBy(peer=>peer.Id))
            {
                if(!peer.Computer && State.Nations.Any(p=>p.Seat.Office?.Outgoing?.Host==peer.Id))continue;
                if(VisitReception(a.Id,peer.Id).Score>=45 && SendVisit(a.Id,peer.Id,VisitKind.RequestAsylum)==null)break;
            }
            return;
        }
        // Check one existing treaty partner at most once per year. Do not
        // create recurring invitations while a player is considering an offer.
        if(!a.Computer || a.Leader==null || Day-a.Seat.Founded<24 || (Day+a.Id)%24!=0 ||
            a.Treasury<a.Seat.Reserve+50 || office?.Next>Day || a.MealCoverage<.98f || a.MissedPay is {Count:>0})return;
        foreach(var pact in TreatyCandidates)
        {
            if(pact.Ended!=null || pact.Expires<=Day+5 || pact.Proposer!=a.Id || pact.Receiver==a.Id)continue;
            int peer=pact.Receiver;
            if(!State.Nations[peer].Computer && State.Nations.Any(p=>p.Seat.Office?.Outgoing?.Host==peer))continue;
            var kind=pact.Kind switch
            {
                TreatyKind.ResearchPact=>VisitKind.Academy,
                TreatyKind.DefensiveAlliance=>VisitKind.Cabinet,
                TreatyKind.IronSupply or TreatyKind.GrainSupply=>VisitKind.Trade,
                _=>VisitKind.Culture
            };
            int score=VisitReception(a.Id,peer).Score;
            if(score>=60 && RoyalCourt(a) && RoyalCourt(State.Nations[peer]) &&
                SendVisit(a.Id,peer,VisitKind.RoyalMarriage)==null)return;
            if(score>=55 && pact.Expires>Day+12 && pact.Kind is TreatyKind.ResearchPact or TreatyKind.DefensiveAlliance &&
                GoalMet(a,SeatPlatform.For(a.Seat.Number).Goal,a.Seat.Trust) &&
                SendVisit(a.Id,peer,VisitKind.CharterExchange)==null)return;
            if(score>=45)SendVisit(a.Id,peer,kind);
            return;
        }
    }
}
