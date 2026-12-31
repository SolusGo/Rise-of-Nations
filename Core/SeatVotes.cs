namespace Sovereign.Core;

public sealed record SeatDivision(int Support,int Threshold,int Gold,int Replaces,string? Block,string Forecast);

public sealed partial class Simulation
{
    private static SuccessionMode? SettlementOfCrown(SeatState seat)
    {
        foreach (int law in seat.Statutes.Keys)
        {
            if (law is <121 or >130) continue;
            return law switch
            {
                121=>SuccessionMode.PopularVote,122=>SuccessionMode.Appointment,123=>SuccessionMode.Hereditary,
                124=>SuccessionMode.Officers,125=>SuccessionMode.Parliament,126=>SuccessionMode.Examination,
                127=>SuccessionMode.Sortition,128=>SuccessionMode.Synod,129=>SuccessionMode.GuildBallot,
                _=>SuccessionMode.ClanRotation
            };
        }
        return null;
    }

    // Keep the original profile intact so repeal restores the founding rule.
    private void ApplySuccessionSettlement(Nation n,bool reschedule)
    {
        var profile=n.Profile!;
        if(SettlementOfCrown(n.Seat) is {} mode)profile=profile with {Succession=mode};
        var policy=new NationPolicy(Rules.Nations,profile);
        _policies[n.Id]=policy;
        policy.ReviewTraditions(n,Day);
        policy.UpdateLegislation(n.Seat);
        var modeNow=policy.Government.Succession;
        if(n.Ministry.RegentFor>0)ActiveWard(n,modeNow);
        if(modeNow==SuccessionMode.Appointment && n.Ministry.CrownHeir>0 &&
            (!State.Citizens.TryGetValue(n.Ministry.CrownHeir,out var nominee)||!CanServe(nominee,n.Id)))
            n.Ministry.CrownHeir=0;
        if(!reschedule)return;
        if(n.Seat.Number==2 && modeNow!=SuccessionMode.Parliament) ReleaseElectiveSponsors(n);
        int term=policy.Government.TermDays;
        if(n.Leader is {} office)n.Leader=office with {NextDay=term==0?0:Day+term};
        if(policy.Government.Succession is not (SuccessionMode.Appointment or SuccessionMode.Hereditary))
            n.Ministry.RegentFor=n.Ministry.CrownHeir=0;
        RenewLocalMandates(n.Id);
    }

    private static int PoliticalPriority(Nation n,PoliticalInterest faction) => faction switch
    {
        PoliticalInterest.Labour=>PoliticalIdentity.Weight(n,PoliticalAxis.Equality),
        PoliticalInterest.Commerce=>PoliticalIdentity.Weight(n,PoliticalAxis.Cooperation),
        PoliticalInterest.Scholarship=>PoliticalIdentity.Weight(n,PoliticalAxis.Science),
        PoliticalInterest.Officers=>PoliticalIdentity.Weight(n,PoliticalAxis.Militarisation),
        PoliticalInterest.Clergy=>PoliticalIdentity.Weight(n,PoliticalAxis.Religion),
        PoliticalInterest.Property=>-PoliticalIdentity.Weight(n,PoliticalAxis.Ownership),
        PoliticalInterest.Regional=>-PoliticalIdentity.Weight(n,PoliticalAxis.Centralisation),
        _=>PoliticalIdentity.Weight(n,PoliticalAxis.Administration)
    };
    public SeatDivision PredictAct(int nation,int id)=>PredictDivision(nation,id,0);
    private SeatDivision PredictDivision(int nation,int id,int endorsement,List<InterestPosition>? positions=null)
    {
        var n=State.Nations[nation];var s=n.Seat;
        var bill=SeatLaw.Book[id];
        bool repeal=s.Statutes.ContainsKey(id);
        int replaces=s.Statutes.Keys.FirstOrDefault(k=>SeatLaw.Book[k].Domain==bill.Domain);
        var mode=Policy(nation).Government.Succession;
        int needed=bill.Reform ? 60 : 51;
        if(s.Number==153 && !bill.Reform)needed+=s.Read("division")>0?5:s.Read("accord")>0?-5:0;
        if(mode is SuccessionMode.Appointment or SuccessionMode.Hereditary)needed-=10;
        if(mode is SuccessionMode.Parliament or SuccessionMode.PopularVote && bill.Reform)needed+=5;
        if(s.Statutes.ContainsKey(111) && mode is SuccessionMode.Appointment or SuccessionMode.Hereditary)needed+=10;
        if(s.Statutes.ContainsKey(192) && bill.Reform)needed=Math.Max(67,needed);
        if(s.Statutes.ContainsKey(191) && !bill.Reform && bill.Supporter==PoliticalInterest.Labour)needed-=5;
        if(s.Statutes.ContainsKey(193) && bill.Duration>0)needed+=6;
        if(s.Statutes.ContainsKey(195) && bill.Opponent==PoliticalInterest.Regional)needed+=6;
        if(s.Statutes.ContainsKey(196) && bill.Supporter==PoliticalInterest.Scholarship)needed-=6;
        if(s.Statutes.ContainsKey(197) && bill.Opponent==PoliticalInterest.Labour)needed+=6;
        if(s.Statutes.ContainsKey(199) && bill.Domain=="Transport and trade")needed+=6;
        int cost=repeal ? (bill.Gold+2)/3 : bill.Gold;
        var pro=repeal ? bill.Opponent : bill.Supporter;
        var con=repeal ? bill.Supporter : bill.Opponent;
        int franchise=s.Statutes.Keys.FirstOrDefault(k=>k is >=101 and <=110);
        var voters=s.Census;
        if(s.Number==66 && franchise==0)
        {
            voters=new SeatCensus();
            foreach(var voter in CorporateVoters(n))voters.Add(voter,Interest(voter));
        }
        int score=0, weight=0;
        for(int i=0;i<8;i++)
        {
            int seats=voters.Members[i];
            if(seats==0)continue;
            var faction=(PoliticalInterest)i;
            int opinion=48+(n.Ministry.Approval-50)/3+(s.Trust-50)/4+s.Relations[i]+
                ((int)(voters.Mood[i]/seats)-50)/6+(faction==pro?27:faction==con?-30:0);
            if(i==s.Coalition)opinion+=18;
            if(s.Factions.TryGetValue(i,out var party) && party.Priority==id)opinion+=(repeal?-1:1)*party.Support/5;
            opinion+=OppositionVote(s,i,id,repeal);
            if(franchise==0)
            {
                if(mode==SuccessionMode.Officers && faction==PoliticalInterest.Officers ||
                    mode==SuccessionMode.Synod && faction==PoliticalInterest.Clergy ||
                    mode==SuccessionMode.Patricians && faction==PoliticalInterest.Property)seats*=3;
            }
            else if(franchise==110)seats+=2;
            else if(franchise!=101 && SeatLaw.Book[franchise].Supporter==faction)seats*=2;
            int backing=Math.Clamp(opinion,0,100);
            positions?.Add(new(faction,voters.Members[i],seats,backing,party?.Priority??0,
                voters.Speaker[i],party?.Name));
            score+=backing*seats;
            weight+=seats;
        }
        int preference=PoliticalPriority(n,pro)-PoliticalPriority(n,con);
        int approval=Math.Clamp(score/Math.Max(1,weight)+preference+endorsement,0,100);
        if(s.Coalition==(int)pro)approval=Math.Min(100,approval+8);
        string? block=n.Leader==null ? "Requires a serving leader." :
            s.Legislated>=Day ? "A vote has already taken place today." :
            bill.Reform && s.Reformed>0 && Day<s.Reformed+5 ? $"Reform available on day {s.Reformed+5}." :
            !repeal && HasAges && CurrentAge(nation)<bill.Age ? $"Requires age {bill.Age}." :
            s.Statutes.ContainsKey(171) && !repeal && n.Treasury-cost<s.Reserve ? "The balanced budget clause protects the treasury reserve." :
            n.Treasury<cost ? "Insufficient treasury." :
            approval<needed ? $"Short by {needed-approval} points. Seek a {pro} coalition or raise public approval." : null;
        return new(approval,needed,cost,replaces,block,$"{pro} backs this. {con} opposes. {mode} · {approval}% in favour / {needed}% required."+(preference==0?"":$" National priorities {preference:+0;-0} points.")+(endorsement==0?"":$" Sponsor +{endorsement} points.")+CoalitionForecast(s,id,repeal));
    }

    public string? RatifyAct(int nation,int id, bool repeal)=>RatifyDivision(nation,id,repeal,0);
    private string? RatifyDivision(int nation,int id,bool repeal,int endorsement)
    {
        var n=State.Nations[nation];var s=n.Seat;
        if(!SeatLaw.Book.TryGetValue(id,out var bill) || s.Statutes.ContainsKey(id)!=repeal)return "The order paper has changed.";
        var positions=new List<InterestPosition>(8);
        var vote=PredictDivision(nation,id,endorsement,positions);
        if(vote.Block!=null)return vote.Block;
        var register=s.Divisions??=new();
        if(register.Count==DivisionRecord.Capacity)register.RemoveAt(0);
        register.Add(new(Day,s.Number,n.Leader!.Citizen,n.Leader.Sequence,id,repeal,repeal?0:vote.Replaces,
            vote.Gold,vote.Support,vote.Threshold,endorsement,s.Coalition,positions.ToArray()));
        n.Spend(Resource.Gold,vote.Gold);
        s.Legislated=Day;
        if(bill.Reform)s.Reformed=Day;
        if(vote.Replaces!=0)
        {
            s.Statutes.Remove(vote.Replaces);
            if(s.Programme is {} p && p.Order.Bill==vote.Replaces)
                CloseProgramme(n,"The sponsoring law was withdrawn.",!p.Earned);
        }
        if(!repeal)s.Statutes.Add(id,bill.Duration==0 ? 0 : Day+(s.Statutes.ContainsKey(194) ? Math.Min(5,bill.Duration) : bill.Duration));
        int a=(int)bill.Supporter,b=(int)bill.Opponent;
        s.Relations[a]=Math.Clamp(s.Relations[a]+(repeal?-12:5),-30,30);
        s.Relations[b]=Math.Clamp(s.Relations[b]+(repeal?5:-10),-30,30);
        string reason=repeal ? "Repealed" : vote.Replaces==0 ? "Passed" : $"Replaced {SeatLaw.Book[vote.Replaces].Name}";
        Minute(n,bill.Name,$"{reason} with {vote.Support}% support for {vote.Gold} gold.",repeal?-2:1);
        if(OutcomesToday(n) is {} ledger)
        {
            if(repeal)ledger.Repeals++;
            else if(bill.Reform)ledger.Reforms++;
            else ledger.Laws++;
        }
        CoalitionAct(n,bill,repeal);
        if(id is >=121 and <=130)ApplySuccessionSettlement(n,true);
        else Policy(nation).UpdateLegislation(s);
        return null;
    }

    private void ExpireLaws(Nation n)
    {
        var s=n.Seat;
        if(s.Statutes.Count==0)return;
        int expired;
        do
        {
            expired=0;
            foreach(var p in s.Statutes)if(p.Value>0 && p.Value<=Day){expired=p.Key;break;}
            if(expired==0)break;
            s.Statutes.Remove(expired);
            Minute(n,SeatLaw.Book[expired].Name,"Emergency authority expired.");
            Policy(n.Id).UpdateLegislation(s);
        } while(true);
    }

    private void ConsiderLaws(Nation n)
    {
        var s=n.Seat;
        if(s.Legislated>=Day || n.Treasury<s.Reserve+5)return;
        double reserve=RoutineReserve(n);
        if(n.Treasury<reserve+5)return;
        if(ConsiderCoalition(n,reserve))return;
        int best=0,rank=0;
        foreach(var bill in Proposals(n.Id))
            if(!bill.Reform && n.Treasury-bill.Gold>=reserve && PredictAct(n.Id,bill.Id) is { Block:null,Replaces:0 })
            { RatifyAct(n.Id,bill.Id,false);return; }
        // Rotate the docket. Only eight items per sitting, never a catalogue-wide search.
        for(int j=0;j<8;j++)
        {
            int id=1+(Day/7*11+n.Id*31+j*13)%SeatLaw.Book.Count;
            var law=SeatLaw.Book[id];
            if(law.Reform || n.Treasury-law.Gold<reserve || s.Statutes.ContainsKey(id))continue;
            var vote=PredictAct(n.Id,id);
            if(vote.Block!=null || vote.Replaces>0)continue;
            int score=vote.Support-law.Gold+(s.Coalition==(int)law.Supporter?25:0);
            if(n.MealCoverage<.85f)score+=law.Gain==NationEffect.Food?35:law.Loss==NationEffect.Food?-70:0;
            if(score>rank){rank=score;best=id;}
        }
        if(best!=0)RatifyAct(n.Id,best,false);
    }

    public const int TransitionGold=30;
    public string? CheckCharter(int nation,Government target)
    {
        var n=State.Nations[nation];
        if(!Rules.Nations.Governments.TryGetValue(target,out var rule) || n.Profile!.Government==target)return "Select a different government.";
        if(n.Leader==null || n.Ministry.Approval<40)return "Requires a leader and 40% approval.";
        if(n.Seat.Reformed>0 && Day<n.Seat.Reformed+5)return "Allow five days between reforms.";
        if(rule.CatalogueNumber==736 && State.Settlements.Values.Count(t=>t.Nation==nation && t.AbandonedDay==null)>1)
            return "Release or merge additional settlements before adopting the One City charter.";
        if(n.Seat.Read("bond")>0 || n.Seat.Read("arrears")>0)return "Settle outstanding bonds or arrears in your current institution first.";
        return n.Treasury<TransitionGold ? "Insufficient treasury." : null;
    }

    public string? AdoptCharter(int nation,Government target,NationTrait[]? replacements=null)
    {
        if(CheckCharter(nation,target) is string problem)return problem;
        var n=State.Nations[nation];var current=n.Profile!;
        var prior=Policy(nation).Government;
        var choices=current.Traits.Where(t=>current.UnrestrictedTraits || Rules.Nations.Traits[t].ExclusiveTo==null)
            .Concat(replacements??[]).ToArray();
        NationProfile next;
        try {next=(current with { Government=target, Traits=choices, Succession=null, LeaderTitle=null }).Clean(Rules.Nations);}
        catch(InvalidDataException e){return e.Message;}
        var policy=new NationPolicy(Rules.Nations,next);
        n.Spend(Resource.Gold,TransitionGold);
        n.Profile=next;
        _policies[nation]=policy;
        n.Tax=Math.Min(n.Tax,policy.Government.MaxTax);
        RegisterCharterChange(n,prior,policy.Government);
        ChangeSeat(n,prior.Name);
        ApplySuccessionSettlement(n,true);
        return null;
    }
}
