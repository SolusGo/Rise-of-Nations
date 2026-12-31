namespace Sovereign.Core;

public sealed record CharterVictory(int Number,int Day,int Citizen,string Name);
public sealed record CharterTarget(string Label,int Current,int Needed)
{
    public bool Met=>Current>=Needed;
}

public sealed class CharterRecord
{
    public int Number {get;set;}
    public int Opened {get;set;}
    public int Reviewed {get;set;}
    public int Standing {get;set;}
    public int Streak {get;set;}
    public List<CharterVictory> Awards {get;set;}=[];

    public const int RequiredDays=36,FinalDays=8;
    public static string? Title(int number)=>number switch
    {
        121=>"An empire of sworn houses",122=>"The unbroken watch",123=>"An inherited oath",
        124=>"A self-governing frontier",125=>"A school of chivalry",126=>"Bread for every hearth",
        127=>"The great market road",128=>"Two councils in accord",129=>"From tower to tower",
        130=>"The enduring charter",131=>"A willing tributary",132=>"Freeholders of the realm",
        133=>"The settlers’ commonwealth",134=>"A united frontier",135=>"The reluctant high lord",
        168=>"The living bastion",194=>"The two houses of trade",241=>"A republic of letters",
        357=>"From academy to world cup",363=>"The summit circuit",381=>"A championship dynasty",
        441=>"Three kitchens, one reputation",736=>"A city for generations",_=>null
    };

    internal void Validate(int day,int charter)
    {
        if(Opened<1 || Reviewed<Opened || Reviewed>day || Standing<0 || Standing>Reviewed-Opened ||
            Streak<0 || Streak>Standing || Number!=0 && (Number!=charter || Title(Number)==null) ||
            Number==0 && (Standing>0 || Streak>0) ||
            Awards==null || Awards.Count>23 || Awards.Any(a=>a==null || Title(a.Number)==null ||
                a.Day<=RequiredDays || a.Day>day || a.Citizen<1 || string.IsNullOrWhiteSpace(a.Name)) ||
            Awards.Select(a=>a.Number).Distinct().Count()!=Awards.Count)
            throw new InvalidDataException("Invalid government victory history.");
    }
}

public sealed partial class Simulation
{
    private void BeginCharterRecord(Nation n)
    {
        if(!State.World.CharterVictories)return;
        var s=n.Seat;
        var awards=s.Distinctions?.Awards??[];
        int active=CharterRecord.Title(s.Number)!=null && !awards.Any(a=>a.Number==s.Number)?s.Number:0;
        if(s.Distinctions is {Number:>0,Standing:>0} last && !awards.Any(a=>a.Number==last.Number))
            Minute(n,"Government victory","The former charter’s unfinished record closed.");
        s.Distinctions=active>0 || awards.Count>0?new(){Opened=Day,Reviewed=Day,Number=active,Awards=awards}:null;
    }

    public string? CharterObstacle(int nation)
    {
        var n=State.Nations[nation];var s=n.Seat;
        if(!State.World.CharterVictories)return "Enable charter victories when founding a campaign.";
        if(CharterRecord.Title(s.Number)==null)return "No track under this charter.";
        if(n.AbsorbedBy!=null || n.SeatLostDay!=0 || n.Exile!=null)return "Recover the seat of government.";
        if(n.Leader is not {} leader || !State.Citizens.TryGetValue(leader.Citizen,out var ruler) || !CanServe(ruler,n.Id))
            return "A serving adult leader is required.";
        if(s.Trust<45 || s.Legitimacy<50 || n.Ministry.Approval<40)return "Restore 45 trust, 50 authority and 40% approval.";
        if(n.MissedPay is {Count:>0} || n.MealCoverage<.95f)return "Cover wages and provide at least 95% of meals.";
        if(s.Number==441 && !HasFood)return "Restaurant service needs food inventories enabled at founding.";
        if(s.Number is 194 or 357 && !HasDiplomacy)return "International partners require diplomacy at founding.";
        return null;
    }

    // Recalculate proofs from live institutions. Progress is never awarded by opening a panel.
    public CharterTarget[] CharterTargets(int nation)
    {
        var n=State.Nations[nation];var s=n.Seat;
        int V(string key)=>s.Read(key);
        CharterTarget T(string label,string key,int amount)=>new(label,V(key),amount);
        CharterTarget Yes(string label,bool ok)=>new(label,ok?1:0,1);
        bool Alive(string key)=>State.Citizens.TryGetValue(V(key),out var c) && CanServe(c,n.Id);
        int Partners()
        {
            var seen=new HashSet<int>();
            foreach(var treaty in State.Treaties.Values)
                if(treaty.Proposer==n.Id && treaty.Receiver!=n.Id && treaty.Ended==null && treaty.Expires>Day &&
                    IsSupplyTreaty(treaty.Kind) && treaty.LastDeliveryDay>0 && Day-treaty.LastDeliveryDay<=6)
                    seen.Add(treaty.Receiver);
            return seen.Count;
        }
        return s.Number switch
        {
            121=>[T("Territorial levies","levies",12),T("Musters in the weaker fief",V("met0")<V("met1")?"met0":"met1",4),
                Yes("Two sworn vassals without default",V("default")==0 && V("homage0")+V("homage1")==0 &&
                    ServingDirector(n,V("lord0"))!=null && ServingDirector(n,V("lord1"))!=null &&
                    MandateTown(n,V("land0"))!=null && MandateTown(n,V("land1"))!=null)],
            122=>[T("All three duties met","complete",12),T("Stone reserves deposited","vaults",3),Yes("Low household strain",V("strain")<3 && V("duty")==7)],
            123=>[T("Honoured contracts","fulfilled",5),T("Hereditary transfers","inheritances",1),Yes("Unbroken service",V("breach")==0 && Alive("lord"))],
            124=>[T("New frontier residents","grown",10),T("Civilian hearings","hearings",2),Yes("Peaceful frontier",MandateTown(n,V("land")) is {Capital:false,Loyalty:>=65} && V("powers")==0)],
            125=>[T("Equipped inspections","reviews",18),T("Successors in arms","handovers",1),Yes("Uninterrupted service",V("retainer")>=6 && V("lapse")==0)],
            126=>[T("Completed rotations","harvests",8),T("Gleaning meals","gleaned",3),Yes("Work without refusal",V("load")>0 && V("refusal")==0)],
            127=>[T("Contracted works","works",8),Yes("Guild in good standing",V("default")==0 && V("escrow")==0)],
            128=>[T("Joint benefices","benefices",6),T("Negotiated compromises","compromises",2),Yes("Both councils content",V("chapter")+V("commons")==0)],
            129=>[T("Successful relays","lit",18),T("Chain drills","exchanges",2),Yes("Three posts connected",V("links")==2 && V("dark")==0)],
            130=>[T("Days honouring the compact","honoured",24),T("Ratifications","ratified",2),Yes("Limited privileges",V("charter")>0 && V("privilege")<=1 && V("defiance")==0)],
            131=>[T("Tribute deliveries","deliveries",10),T("Dues remitted","waived",2),Yes("Peaceful district",V("rate")>0 && V("revolt")<5)],
            132=>[T("Mortgages discharged","redeemed",3),T("Consolidated parcels","acres",3),Yes("Debt free",V("loan")==0 && V("missed")==0 && Alive("lord"))],
            133=>[T("Residents attracted","settlers",8),T("Recorded freeholds","freeholds",2),Yes("Settler still resident",V("residence")>=5 && V("absent")==0 && Alive("lord"))],
            134=>[T("Joint exercises","joint",15),T("Forward depots","depots",2),Yes("All frontier posts supplied",V("districts")>=2 && V("districts")==V("posts") && V("discord")==0 && V("posture")>0)],
            135=>[T("Emergency service days","service",10),T("Powers relinquished","releases",3),Yes("Civilian government restored",V("term")==0 && V("rivalry")<=2)],
            168=>[T("Integrated defence days","ready",24),T("Zone readiness","readiness",5)],
            194=>[T("Merchant expeditions","journeys",6),Yes("Both houses represented",V("backed1")>0 && V("backed2")>0),
                new("Active export partners with recent deliveries",Partners(),2)],
            241=>[T("Joint publications","projects",8),T("Scholars in residence","fellows",4),Yes("Both circles funded",V("split")==2 && V("risk")==0)],
            357=>[T("League titles","league",2),T("International cups","cups",1),T("Academy graduates","graduates",2),
                Yes("A homegrown starter with strong support",V("fans")>=60 && Enumerable.Range(0,4).Any(i=>V("homegrown"+i)>0 && Alive("member"+i)))],
            363=>[T("International climbing cups","cups",3),T("First-try ascents","flashes",3),T("Best V grade","bestGrade",6),
                Yes("Three healthy climbers and twelve members",V("members")>=12 && Enumerable.Range(0,3).All(i=>Alive("player"+i) && V("injury"+i)<=Day))],
            381=>[T("National titles","titles",3),T("International wins","international",4),T("Sponsors satisfied","sponsorsKept",2),
                Yes("Competitive starting squad",V("fans")>=60 && Enumerable.Range(0,3).All(i=>Alive("player"+i) && V("ends"+i)>=Day))],
            441=>[new("Operating kitchens",RestaurantActiveKitchens(n),3),T("Reviewed services","reviews",5),Yes("Five stars and trained chef",V("stars")==5 && V("skill")==3 && ScienceFellow(n,V("chef"))!=null),
                Yes("Four days of food in reserve",n.Amount(Resource.Food)>=Math.Max(LockedReserve(n.Id),Rules.Meal*Population(n.Id)*4))],
            736=>[T("Residential tiers","towers",5),T("Transit lines","works",5),T("Colleges","college",4),T("Public lectures","lectures",4),
                Yes("Thriving single capital",V("pressure")<3 && Population(n.Id)>=24 && VotingTowns(n).Count()==1)],
            _=>[]
        };
    }

    private void ReviewCharterVictory(Nation n)
    {
        var s=n.Seat;
        if(!State.World.CharterVictories || CharterRecord.Title(s.Number) is not {} title || n.AbsorbedBy!=null)return;
        var track=s.Distinctions??=new(){Number=s.Number,Opened=s.Founded,Reviewed=s.Founded};
        if(track.Number!=s.Number || track.Reviewed>=Day || track.Awards.Any(a=>a.Number==s.Number))return;
        if(track.Reviewed!=Day-1)track.Streak=0;
        track.Reviewed=Day;
        if(CharterObstacle(n.Id)!=null){track.Streak=0;return;}
        track.Standing++;
        if(track.Standing<=CharterRecord.RequiredDays-CharterRecord.FinalDays)return;
        if(CharterTargets(n.Id).Any(goal=>!goal.Met)){track.Streak=0;return;}
        track.Streak++;
        if(track.Streak<CharterRecord.FinalDays || track.Standing<CharterRecord.RequiredDays)return;
        var leader=n.Leader!;
        track.Awards.Add(new(s.Number,Day,leader.Citizen,leader.Name));
        Minute(n,"Charter victory",$"{title} under {leader.Name}. The campaign continues.");
        Record(HistoricalEventKind.Honour,n.Id,leader.Citizen,leader.Name,n.Capital,title);
        Tell(n.Id,"Charter victory · "+title);
    }
}
