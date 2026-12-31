namespace Sovereign.Core;

public sealed partial class Simulation
{
    private TermRegister EnterOffice(Nation n,Citizen leader,SeatTerm? previous,ElectionResult? election)
    {
        var m=n.Ministry;
        var office=n.Leader!;
        var prior=m.History.LastOrDefault();
        if(prior?.Register is {} record&&record.Successor==null)
            prior.Register=record with {Successor=office.Citizen,SuccessorName=office.Name};
        string background=leader.CareerStudy is {} education?
            $"{ScholarCareer.Title(education.Work)} · {education.Field} · {education.Discoveries} discoveries":
            "No scholarly appointment recorded";
        string former=previous?.Title??(m.Deputy==leader.Id?"Deputy":"");
        if(former.Length==0)
        {
            foreach(var minister in m.Cabinet)
                if(minister.Value.Citizen==leader.Id){former=MinistryTitle(n.Profile!.Government,minister.Key);break;}
        }
        AccessionBallot? ballot=null;
        string support="";
        if(election!=null)
        {
            var winner=election.WinningCandidate();
            var tally=m.Counts.LastOrDefault(t=>t.Day==election.Day&&t.Term==election.Term);
            var second=election.Candidates.Where(c=>c.Citizen!=office.Citizen).MaxBy(c=>c.Votes);
            var endorsements=election.Groups.Where(c=>c.Endorsed).Select(c=>c.Interest.ToString()).ToArray();
            support=string.Join(", ",endorsements);
            int held=0,districts=0;
            if(tally is {Method:SeatVote.RegionalCollege}&&tally.Seats.Length==election.Candidates.Length)
            {
                held=tally.Seats[Array.IndexOf(election.Candidates,winner)];
                districts=tally.Seats.Sum();
            }
            ballot=new(tally?.Method??m.Voting,winner.Votes,election.Turnout,winner.Votes-(second?.Votes??0),
                held,districts,endorsements.Length,second?.Citizen??0,second?.Name??"");
            if(former.Length==0&&winner.Governor)former="Governor";
        }
        int? portrait=prior==null&&office.Sequence==1&&Tick==0?n.Profile!.FounderPortrait:previous?.Register?.Portrait;
        return new(n.Profile!.Government,m.Approval,n.Seat.Legitimacy,n.Seat.Trust,n.Treasury,
            background,former,support,prior?.Citizen??0,office.NextDay,ballot)
        {
            Handover=OfficeHandover.Capture(n.Seat,Rules.Nations.Governments[n.Profile!.Government].CatalogueNumber),
            PredecessorTerm=prior?.Term,HonoursAtEntry=n.Seat.Honours.Count,AgeAtEntry=CurrentAge(n.Id),
            Portrait=portrait,Accent=portrait.HasValue?n.Profile.Accent:null
        };
    }
    private void DepartOffice(Nation n,SeatTerm term)
    {
        if(term.Register is not {} entry)return;
        var contest=n.Elections?.LastOrDefault(e=>e.Term==term.Term&&e.Day==term.Day&&e.Winner==term.Citizen);
        int delivered=contest?.EnactedDay??entry.PledgeKept;
        int honours=Math.Max(0,n.Seat.Honours.Count-entry.HonoursAtEntry);
        int service=State.Citizens.GetValueOrDefault(term.Citizen)?.ServiceDays??
            KnownArchive(n.Id,term.Citizen)?.ServiceDays??term.Service;
        int age=CurrentAge(n.Id);
        string legacy=delivered>0?$"Delivered {term.Pledge} on day {delivered}.":
            entry.Ballot!=null?$"Left the pledge of {term.Pledge} open.":$"Cabinet priority · {term.Pledge}.";
        if(age>entry.AgeAtEntry)legacy+=$" Advanced from Age {entry.AgeAtEntry} to {age}.";
        if(honours>0)legacy+=$" {honours} national honours gained.";
        if(term.Failures>0)legacy+=$" {term.Failures} difficult reviews.";
        term.Register=entry with {ExitApproval=n.Ministry.Approval,ClosingGold=n.Treasury,HonoursAdded=honours,
            PledgeKept=delivered,AgeAtExit=age,ServiceAtExit=service,Legacy=legacy};
    }
}
