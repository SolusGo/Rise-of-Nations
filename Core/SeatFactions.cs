namespace Sovereign.Core;

// A constituency may organise around an issue for several days, then retire.
// Membership comes from the existing census. A citizen has only one vote.
public sealed record SeatFaction(string Name,int Since,PoliticalInterest Group,PoliticalInterest Rival,
    int Speaker,int Priority,string Grievance,int Members,int Seats,int Support,int Quiet)
{
    public List<int> Elections { get; set; }=[];
    public List<CaucusBallot> Ballots {get;set;}=[];
    public int LastBallot { get; set; }
    public string Emblem()=>Group switch
    {
        PoliticalInterest.Labour=>"◆",PoliticalInterest.Commerce=>"◇",PoliticalInterest.Scholarship=>"★",
        PoliticalInterest.Officers=>"▲",PoliticalInterest.Clergy=>"✦",PoliticalInterest.Property=>"■",
        PoliticalInterest.Regional=>"●",_=>"⚙"
    };
    public string Platform()=>Priority switch
    {
        47=>"Household food security",11=>"Affordable housing",33=>"Military restraint",
        73=>"Environmental health",2=>"Lower merchant taxes",119=>"Competitive management",
        51=>"Universal education",32=>"Veteran welfare",37=>"Territorial recovery",
        82=>"Cultural preservation",12=>"Independent ownership",142=>"Regional autonomy",
        48=>"Efficient distribution",22=>"Skilled employment",_=>SeatLaw.Book[Priority].Domain
    };
    public string Colour => Group switch
    {
        PoliticalInterest.Labour=>"#EA9476",PoliticalInterest.Commerce=>"#ECCA82",
        PoliticalInterest.Scholarship=>"#A7AFE7",PoliticalInterest.Officers=>"#A4D6F5",
        PoliticalInterest.Clergy=>"#ECA4CE",PoliticalInterest.Property=>"#CCB090",
        PoliticalInterest.Regional=>"#8ED6B4",_=>"#BCCACB"
    };
}

public sealed partial class Simulation
{
    // One pass over the war register per campaign day. Multiple countries
    // can share a front, and closed fronts no longer have live account rows.
    private int _partyWarsDay=-1;
    private readonly Dictionary<int,int> _partyFronts=[];
    private bool WarPressure(int nation)
    {
        if(!HasDiplomacy||State.Wars.Count==0)return false;
        if(_partyWarsDay!=Day)
        {
            _partyWarsDay=Day;
            _partyFronts.Clear();
            foreach(var war in State.Wars.Values)
            {
                if(war.Ended<=Day-24)continue;
                int weight=war.Ended==null&&Day-war.Since>=12?2:1;
                foreach(int id in war.Attackers)_partyFronts[id]=_partyFronts.GetValueOrDefault(id)+weight;
                foreach(int id in war.Defenders)_partyFronts[id]=_partyFronts.GetValueOrDefault(id)+weight;
            }
        }
        return _partyFronts.GetValueOrDefault(nation)>=2;
    }

    private void OrganiseInterests(Nation n)
    {
        var s=n.Seat;
        var c=s.Census;
        var election=CurrentElection(n);
        bool Smoke()=>State.Citizens.TryGetValue(c.Speaker[(int)PoliticalInterest.Industry],out var worker)&&
            worker.Nation==n.Id&&State.Buildings.TryGetValue(worker.Workplace,out var site)&&
            site.Nation==n.Id&&site.Factory is {Pollution:>3};
        for(int i=0;i<8;i++)
        {
            var group=(PoliticalInterest)i;
            int count=c.Members[i];
            var current=s.Factions.GetValueOrDefault(i);
            int bill=0;
            if(count>0&&c.Adults>0)
            {
                bill=group switch
                {
                    PoliticalInterest.Labour when n.MealCoverage<.9f || c.Hungry*4>c.Adults=>47,
                    PoliticalInterest.Labour when n.CrowdedDays>=3 || c.Unhoused*3>c.Adults && Day>s.Founded+3=>11,
                    PoliticalInterest.Labour when Smoke()=>73,
                    PoliticalInterest.Labour when WarPressure(n.Id)=>33,
                    PoliticalInterest.Commerce when n.MealCoverage<.8f=>48,
                    PoliticalInterest.Commerce when n.Tax>=.25f=>2,
                    PoliticalInterest.Commerce when s.Number==381 && s.Read("losses")>s.Read("wins")+1=>119,
                    PoliticalInterest.Scholarship when count>=3 && !s.Statutes.ContainsKey(51)=>51,
                    PoliticalInterest.Officers when c.Veterans>1 || n.MissedPay is {Count:>0}=>32,
                    PoliticalInterest.Officers when n.SeatLostDay>0=>37,
                    PoliticalInterest.Clergy when s.Trust<45=>82,
                    PoliticalInterest.Property when n.Tax>=.28f=>12,
                    PoliticalInterest.Regional when s.Polls.LastOrDefault()?.Regions<60=>142,
                    PoliticalInterest.Industry when c.Mood[i]/count<55=>22,
                    _=>0
                };
            }
            if(s.Statutes.ContainsKey(bill))bill=0;
            if(bill==0)
            {
                if(current==null)continue;
                if(current.Quiet>=5 || count==0 || c.Adults==0)
                {
                    CaucusHistory(n,group,$"Dissolved after {Day-current.Since} days. Last backing {current.Support}%.");
                    Minute(n,current.Name,$"The organisation disbanded after {Day-current.Since} days. Last support {current.Support}%.");
                    s.Factions.Remove(i);
                    continue;
                }
                bill=current.Priority;
                current=current with {Quiet=current.Quiet+1};
            }
            else if(current!=null)current=current with {Quiet=0};
            if(current==null || current.Priority!=bill)
            {
                (string cause,string problem)=bill switch
                {
                    47=>("Bread","Families lack reliable meals"),11=>("Open Doors","Housing shortage"),
                    2=>("Free Exchange","High taxes on commerce"),119=>("New Roster","Defeats outnumber victories"),
                    51=>("Learning","Schools lack public funding"),32=>("Service","Military pay and veteran support"),
                    37=>("Return","The capital has fallen"),82=>("Heritage","Declining public trust"),
                    12=>("Freehold","Household tax pressure"),142=>("Home Rule","Regional loyalty is falling"),
                    73=>("Clean Air","A represented factory exceeds three pollution"),
                    33=>("Home Front","Long or repeated wars burden households"),
                    48=>("Grain Carriers","Severe meal shortages call for priority deliveries"),
                    _=>("Apprentices","Industrial dissatisfaction")
                };
                var form=s.Number switch
                {
                    <=25 or >=121 and <=135=>"House",>=191 and <=240=>"Board",
                    >=351 and <=380=>"Supporters",>=381 and <=400=>"League",
                    >=516 and <=535=>"Crew",>=136 and <=165=>"Synod",
                    >=166 and <=190=>"Corps",>=291 and <=310=>"Growers",
                    _=>UsesLocalBallots(Policy(n.Id).Government.Succession)?"Party":"Council"
                };
                var name=$"{n.Name} {cause} {form}";
                string change=current==null?$"{group} organised over {problem.ToLowerInvariant()}.":
                    $"Changed programme from {SeatLaw.Book[current.Priority].Name} to {SeatLaw.Book[bill].Name}.";
                current=current==null?new(name,Day,group,SeatLaw.Book[bill].Opponent,c.Speaker[i],bill,problem,count,0,0,0):
                    current with {Priority=bill,Rival=SeatLaw.Book[bill].Opponent,Grievance=problem,Name=name};
                Minute(n,name,change);
                CaucusHistory(n,group,change,name);
            }
            int seats=(int)Math.Round(100d*count/c.Adults);
            int support=Math.Clamp(50+PoliticalPriority(n,group)*2+s.Relations[i]+(int)(50-c.Mood[i]/count)+
                (s.Coalition==i?10:0)-current.Quiet*6,0,100);
            current=current with {Speaker=c.Speaker[i],Members=count,Seats=seats,Support=support};
            if(election!=null && election.Day>=current.Since && current.LastBallot!=election.Term)
            {
                int votes=election.Candidates.Where(a=>a.Interest==group).Sum(a=>a.Votes);
                current.Elections.Add(votes);
                if(current.Elections.Count>6)current.Elections.RemoveAt(0);
                int held=0,districts=0;
                var countSheet=n.Ministry.Counts.LastOrDefault(x=>x.Day==election.Day&&x.Term==election.Term);
                if(countSheet is {Method:SeatVote.RegionalCollege}&&countSheet.Seats.Length==election.Candidates.Length)
                    for(int j=0;j<countSheet.Seats.Length;j++)
                    {
                        districts+=countSheet.Seats[j];
                        if(election.Candidates[j].Interest==group)held+=countSheet.Seats[j];
                    }
                bool won=election.WinningCandidate().Interest==group;
                current.Ballots.Add(new(election.Day,election.Term,votes,election.Turnout,held,districts,won));
                if(current.Ballots.Count>6)current.Ballots.RemoveAt(0);
                CaucusHistory(n,group,$"Term {election.Term} · {votes}/{election.Turnout} final votes"+
                    (districts>0?$" · {held}/{districts} districts":"")+(won?" · elected":""),current.Name);
                current.LastBallot=election.Term;
            }
            s.Factions[i]=current;
        }
    }
    public IEnumerable<SeatLaw> Proposals(int nation)
    {
        var n=State.Nations[nation];
        return n.Seat.Factions.Values.OrderByDescending(v=>v.Support*v.Members).Select(f=>SeatLaw.Book[f.Priority])
            .Where(law=>!n.Seat.Statutes.ContainsKey(law.Id));
    }
}
