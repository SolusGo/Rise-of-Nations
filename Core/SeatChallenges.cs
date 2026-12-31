namespace Sovereign.Core;

public sealed record LeadershipChallenge(int Filed,int Due,int Incumbent,int Term,int Opponent,
    Government Charter,SuccessionMode Franchise,SeatVote Method);

public sealed record LeadershipContest(string? Opponent,string Electorate,int? Margin,string? Block)
{
    public bool Eligible=>Block==null;
}

// Keep a small immutable result with the office. Detailed voter counts and
// candidate lists continue to use the two-election archive.
public sealed record AccessionBallot(SeatVote Method,int Votes,int Voters,int Margin,int Seats,int Districts,
    int Endorsements,int Rival,string RivalName);

public sealed record TermRegister(Government Charter,int EntryApproval,int Authority,int Trust,double OpeningGold,
    string Background,string FormerOffice,string Endorsement,int PriorLeader,int ExpectedEnd,AccessionBallot? Ballot)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public OfficeHandover? Handover {get;init;}
    public int? ExitApproval {get;init;}
    public double? ClosingGold {get;init;}
    public int HonoursAtEntry {get;init;}
    public int HonoursAdded {get;init;}
    public int PledgeKept {get;init;}
    public int AgeAtEntry {get;init;}
    public int? AgeAtExit {get;init;}
    public int? Portrait {get;init;}
    public string? Accent {get;init;}
    public int? PredecessorTerm {get;init;}
    public int ServiceAtExit {get;init;}
    public int? Successor {get;init;}
    public string? SuccessorName {get;init;}
    public string? Legacy {get;init;}
    public bool Challenged {get;init;}
    internal bool Invalid(int from,int to)
    {
        if(Handover?.Invalid()==true||!Enum.IsDefined(Charter)||EntryApproval is <0 or >100||ExitApproval is <0 or >100||
            Authority is <0 or >100||Trust is <0 or >100||!double.IsFinite(OpeningGold)||OpeningGold<0||
            ClosingGold is {} sum&&(!double.IsFinite(sum)||sum<0)||Background==null||FormerOffice==null||Endorsement==null||
            PriorLeader<0||ExpectedEnd<0||HonoursAtEntry<0||HonoursAdded<0||PledgeKept<0||
            PledgeKept>0&&(PledgeKept<from||to>0&&PledgeKept>to)||AgeAtEntry is <0 or >16||AgeAtExit is <0 or >16||
            ServiceAtExit<0||Successor<=0||PredecessorTerm<=0||Portrait is <1 or >256||
            Accent!=null&&(Accent.Length!=7||Accent[0]!='#'||!Accent.Skip(1).All(Uri.IsHexDigit)))return true;
        return Ballot is {} b&&(!Enum.IsDefined(b.Method)||b.Votes<0||b.Voters<b.Votes||
            b.Margin< -b.Voters||b.Margin>b.Voters||b.Seats<0||b.Seats>b.Districts||
            b.Endorsements is <0 or >8||b.Rival<0||b.RivalName==null);
    }
}

public sealed partial class Simulation
{
    public const int LeadershipChallengeCost=5;
    public LeadershipContest ReviewChallenge(int nation)
    {
        var n=State.Nations[nation];var m=n.Ministry;
        var mode=Policy(nation).Government.Succession;
        var latest=CurrentElection(n);
        var office=n.Leader;
        string roll=mode switch
        {
            SuccessionMode.PopularVote=>"all eligible adults",
            SuccessionMode.Parliament=>"one delegate per household",
            _=>"the ordinary succession system"
        };
        LeadershipContest Refuse(string why)=>new(null,roll,null,why);
        if(mode is not (SuccessionMode.Parliament or SuccessionMode.PopularVote))
            return Refuse("A leadership challenge requires a popular or parliamentary charter.");
        if(n.AbsorbedBy!=null||n.SeatLostDay!=0||office==null||m.RegentFor>0||latest==null||m.Current==null||
            !State.Citizens.TryGetValue(office.Citizen,out var serving)||!CanServe(serving,nation))
            return Refuse("Requires an elected incumbent in office at a free national seat.");
        if(m.Challenge!=null)return Refuse($"The challenge goes to a vote on day {m.Challenge.Due}.");
        var records=m.Counts.LastOrDefault(x=>x.Term==latest.Term&&x.Day==latest.Day);
        if(records==null||records.Method!=m.Voting)return Refuse("The current result and voting method must agree.");
        var challenger=latest.Candidates.Where(c=>c.Citizen!=office.Citizen&&
            State.Citizens.TryGetValue(c.Citizen,out var citizen)&&CanServe(citizen,nation))
            .OrderByDescending(c=>c.Votes).FirstOrDefault();
        if(challenger==null)return Refuse("No other candidate from the last election remains eligible.");
        int margin=latest.WinningCandidate().Votes-challenger.Votes;
        string? reason=Day-office.SinceDay<2?"Allow the current mandate two days to settle.":
            office.NextDay>0&&office.NextDay<=Day+2?"The regular transfer takes precedence.":
            m.LastChallengeDay>0&&Day<m.LastChallengeDay+12?$"Next challenge available on day {m.LastChallengeDay+12}.":
            m.Approval>=45&&margin>Math.Max(1,latest.Turnout/10)?"Requires approval below 45% or a margin of at most 10% of turnout, minimum one vote.":
            n.Treasury<LeadershipChallengeCost?$"Requires {LeadershipChallengeCost} gold for polling.":null;
        return new(challenger.Name,roll,margin,reason);
    }

    public string? CallLeadershipChallenge(int nation)
    {
        var n=State.Nations[nation];var m=n.Ministry;
        var review=ReviewChallenge(nation);
        if(review.Block!=null)return review.Block;
        int contender=CurrentElection(n)!.Candidates.Where(c=>c.Citizen!=n.Leader!.Citizen&&
            State.Citizens.TryGetValue(c.Citizen,out var citizen)&&CanServe(citizen,nation))
            .OrderByDescending(c=>c.Votes).First().Citizen;
        n.Spend(Resource.Gold,LeadershipChallengeCost);
        m.LastChallengeDay=Day;
        m.Challenge=new(Day,Day+2,n.Leader!.Citizen,n.Leader.Sequence,contender,
            n.Profile!.Government,Policy(nation).Government.Succession,m.Voting);
        string message=$"{review.Opponent} challenges {n.Leader.Name}. On day {Day+2}, {review.Electorate} will decide.";
        Minute(n,"Leadership challenge",message);
        m.Note(Day,message);
        Tell(nation,message);
        return null;
    }

    // Opening a contest does not rewrite the term end. If a death, a normal
    // transfer, loss of the capital or a reform intervenes the ordinary law wins.
    private LeadershipChallenge? DueChallenge(Nation n,bool serving)
    {
        var m=n.Ministry;
        if(m.Challenge is not {} q)return null;
        var office=n.Leader;
        if(!serving||office==null||q.Incumbent!=office.Citizen||q.Term!=office.Sequence||
            office.NextDay>0&&office.NextDay<=q.Due||n.SeatLostDay!=0||n.AbsorbedBy!=null||m.RegentFor!=0||
            n.Profile?.Government!=q.Charter||Policy(n.Id).Government.Succession!=q.Franchise||m.Voting!=q.Method||
            CurrentElection(n) is not {} election||!election.Candidates.Any(candidate=>candidate.Citizen==q.Opponent)||
            !State.Citizens.TryGetValue(q.Opponent,out var rival)||!CanServe(rival,n.Id))
        {
            m.Challenge=null;
            const string message="The mandate, candidates or franchise changed. The challenge ended without a vote. Polling costs were spent.";
            m.Note(Day,message);Minute(n,"Challenge closed",message);
            return null;
        }
        return Day>=q.Due?q:null;
    }

    private (Citizen, string) ContestResult(Nation n,LeadershipChallenge q,Citizen[] eligible)
    {
        var m=n.Ministry;
        var head=State.Citizens[q.Incumbent];var other=State.Citizens[q.Opponent];
        bool parliamentary=q.Franchise==SuccessionMode.Parliament;
        var electors=parliamentary?eligible.GroupBy(HouseholdAccount).Select(h=>h.MaxBy(c=>c.Happiness)!):eligible;
        var (winner,tally)=NationalBallot(n,[head,other],electors,parliamentary?
            "Confidence vote of household delegates.":"National confidence vote.");
        m.Challenge=null;
        if(m.Current?.Register is {} entry)m.Current.Register=entry with {Challenged=true};
        string result=winner.Id==head.Id?"The incumbent retained confidence.":"The challenger secured the mandate.";
        Minute(n,"Challenge decided",winner.PersonalName+" · "+result);
        return (winner,result+" "+tally);
    }

    private void ConsiderLeadershipChallenge(Nation n)
    {
        var m=n.Ministry;
        if(n.Computer&&m.Challenge==null&&m.Approval<40&&m.Current is {Failures:>=2}&&
            n.Treasury>=n.Seat.Reserve+LeadershipChallengeCost&&n.MealCoverage>=.95f)
            CallLeadershipChallenge(n.Id);
    }
}
