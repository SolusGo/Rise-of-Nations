namespace Sovereign.Core;

public sealed record RoyalReign(int Citizen,int Term,int Day,string Name);
public sealed record RoyalTransfer(int Citizen,int Term,int Day,int Qualified,int Missed,string Outcome);
public sealed record RoyalVictoryEntry(int Government,int Day,int Sovereign,string Name,string[] Reigns)
{
    // Legacy awards made before this expansion retain the original names and date.
    public int Qualified {get;init;}
    public int FinalReign {get;init;}
    public int Streak {get;init;}
}

/// <summary>
/// A government victory is an additional national distinction. The ordinary
/// campaign finish, simulation speed and control of the nation stay unchanged.
/// </summary>
public sealed class SeatLegacy
{
    public const int MinimumReign=8,MinimumDays=36,FinalStreak=10;
    public int Track {get;set;}
    public int Opened {get;set;}
    public int Reviewed {get;set;}
    public int Holder {get;set;}
    public int Term {get;set;}
    public int ReignDays {get;set;}
    public int Days {get;set;}
    public int Streak {get;set;}
    public bool United {get;set;}
    // An old save simply starts collecting review details at the next dawn.
    public int Missed {get;set;}
    public int Interrupted {get;set;}
    public string? LastObstacle {get;set;}
    public List<RoyalTransfer> Transfers {get;set;}=[];
    public List<RoyalReign> Roll {get;set;}=[];
    public List<RoyalVictoryEntry> Victories {get;set;}=[];

    public static bool Supports(int number)=>number is 1 or 2 or 9;
    public static string Title(int number)=>number switch
    {
        1=>"An enduring royal house",
        2=>"A crown by consent",
        9=>"The living imperial archive",
        _=>"Royal legacies"
    };

    internal void Validate(int day,int number)
    {
        bool inactive=Track==0;
        bool entriesInvalid=Roll==null||Roll.Count>3||Roll.Any(x=>x==null||x.Citizen<=0||x.Term<=0||
            x.Name==null||x.Day<Opened+MinimumReign||x.Day>Reviewed)||Roll.Select(x=>x.Citizen).Distinct().Count()!=Roll.Count;
        bool winsInvalid=Victories==null||Victories.Count>3||Victories.Any(x=>x==null||!Supports(x.Government)||
            x.Sovereign<=0||x.Name==null||x.Day<=MinimumDays||x.Day>day||
            (x.Qualified!=0||x.FinalReign!=0||x.Streak!=0)&&
            (x.Qualified<MinimumDays||x.Qualified>=x.Day||x.FinalReign>x.Qualified||x.Streak<FinalStreak||x.Streak>x.FinalReign)||
            x.Reigns is not {Length:3}||x.Reigns.Any(string.IsNullOrEmpty))||
            Victories.Select(x=>x.Government).Distinct().Count()!=Victories.Count;
        bool reviewInvalid=Missed<0||Missed>Reviewed-Opened||Interrupted<0||Interrupted>Reviewed||
            (Interrupted==0)!=(LastObstacle==null)||LastObstacle is {Length:>256 or 0}||
            Transfers==null||Transfers.Count>8||Transfers.Any(t=>t==null||t.Citizen<=0||t.Term<=0||
                t.Day<=Opened||t.Day>Reviewed||t.Qualified<0||t.Missed<0||(long)t.Missed+t.Qualified>t.Day-Opened||
                t.Outcome is not {Length:>0 and <=512});
        if(entriesInvalid||winsInvalid||reviewInvalid||United&&Track!=1||Opened<1||Reviewed<Opened||Reviewed>day||Days<0||Days>Reviewed-Opened||
           ReignDays<0||ReignDays>Days||Streak<0||Streak>ReignDays||Term<0||Holder<0||(Holder==0)!=(Term==0)||
           Days<MinimumReign*Roll!.Count||Days>0&&Holder==0||
           !inactive&&(Track!=number||!Supports(Track))||inactive&&(Holder!=0||Days!=0||Roll.Count!=0))
            throw new InvalidDataException("Invalid royal victory register.");
    }
}

public sealed record RoyalObjective(string Title,string Description,string Milestones,string? Obstacle,
    int Days,int Streak,int ReignDays,int Count,string[] Roll,bool Certified,bool Complete);

public sealed partial class Simulation
{
    // Called after the charter switch. No unfinished term, qualified day or
    // streak can cross a constitutional change. Awards remain national history.
    private void LegacyCharter(Nation n)
    {
        if(!State.World.RoyalLegacy)return;
        var s=n.Seat;
        var previous=s.Legacy;
        if(previous is {Days:>0}&&!previous.Victories.Any(v=>v.Government==previous.Track))
            Minute(n,"Royal legacy","The change of charter closed the unfinished royal register.");
        var wins=previous?.Victories??[];
        bool active=SeatLegacy.Supports(s.Number)&&!wins.Any(v=>v.Government==s.Number);
        s.Legacy=active||wins.Count>0?new(){Track=active?s.Number:0,Opened=Day,Reviewed=Day,Victories=wins}:null;
    }

    private string? LegacyObstacle(Nation n)
    {
        var s=n.Seat;
        if(n.AbsorbedBy!=null||n.SeatLostDay!=0)return "Restore the national seat.";
        if(n.Leader is not {} ruler||CrownCitizen(n,ruler.Citizen) is not {Adult:true})return "Seat a serving adult sovereign.";
        if(n.Ministry.RegentFor>0)return "A regency holds the crown in trust. Wait for the heir.";
        if(s.Trust<50||s.Legitimacy<55)return "Restore at least 50 trust and 55 authority.";
        if(n.Ministry.Approval<40)return "Recover 40% national approval.";
        return s.Number switch
        {
            1 when s.Read("houseBearer")!=ruler.Citizen=>"Await confirmation by the royal household.",
            1 when s.Read("mourning")>0=>"Commemorate the previous reign.",
            1 when s.Read("sequestered")>0=>"Resolve the disputed estate deeds.",
            1 when s.Read("nobles",50)<50=>"Restore noble loyalty to 50.",
            1 when DynastyContested(s)||n.Ministry.DisputeUntil>Day=>"Settle the succession dispute.",
            2 when s.Read("broken")>0||s.Read("defaultDay")==Day=>"Resolve the electoral default. Standing can resume tomorrow.",
            9 when s.Read("forged")>0=>"Resolve the disputed annals.",
            _=>null
        };
    }

    private static bool LegacyProof(Nation n)
    {
        if(n.Leader is not {} office)return false;
        var s=n.Seat;
        return s.Number switch
        {
            1=>s.Read("houseBearer")==office.Citizen&&s.Read("estates")-s.Read("sequestered")>=1,
            2=>s.Read("mandateBy")==office.Citizen&&s.Read("mandateTerm")==office.Sequence,
            9=>s.Read("documentedBy")==office.Citizen&&s.Read("documentedTerm")==office.Sequence,
            _=>false
        };
    }

    private static bool LegacyMilestones(SeatState s)=>s.Number switch
    {
        1=>s.Read("houseGeneration")>=3&&s.Read("estates")-s.Read("sequestered")>=2&&s.Legacy?.United==true,
        2=>s.Read("mandates")>=5&&s.Read("kept")>=8&&s.Read("due")==0,
        9=>s.Read("generations")>=2&&s.Read("annals")>=3&&s.Read("evidence")>=3,
        _=>false
    };

    private static string MissingRoyalProof(int number)=>number switch
    {
        1=>"No working estate was certified.",
        2=>"No settled election was ratified.",
        _=>"No completed work was verified."
    };

    private void LegacyTransfer(Nation n,SeatLegacy ledger,Office office)
    {
        if(ledger.Holder==0)return;
        int number=n.Seat.Number;
        bool recognised=ledger.Roll.Any(x=>x.Citizen==ledger.Holder&&x.Term==ledger.Term);
        bool changed=ledger.Holder!=office.Citizen;
        bool unrelated=changed&&number==1&&!Lineage(office.Citizen).Skip(1).Contains(ledger.Holder);
        bool reset=number==1&&changed&&(unrelated||!recognised);
        string reason=recognised?"Certified.":ledger.ReignDays<SeatLegacy.MinimumReign?
            $"Only {ledger.ReignDays} of eight qualifying days.":MissingRoyalProof(number);
        if(unrelated)reason+=" The successor was not a recorded descendant.";
        if(!changed)reason+=" A renewed term cannot count as another ruler.";
        if(reset)
        {
            reason+=" The new line starts again.";
            ledger.Days=0;ledger.Roll.Clear();ledger.United=false;
            Minute(n,"Royal legacy",reason);
        }
        if(ledger.Missed>0&&ledger.LastObstacle!=null)reason+=" Last interruption · "+ledger.LastObstacle;
        if(ledger.Transfers.Count==8)ledger.Transfers.RemoveAt(0);
        ledger.Transfers.Add(new(ledger.Holder,ledger.Term,Day,ledger.ReignDays,ledger.Missed,reason));
    }

    private void LegacyDay(Nation n)
    {
        var s=n.Seat;
        if(!State.World.RoyalLegacy||!SeatLegacy.Supports(s.Number)||n.AbsorbedBy!=null)return;
        var ledger=s.Legacy??=new(){Track=s.Number,Opened=s.Founded,Reviewed=s.Founded};
        if(ledger.Track!=s.Number||ledger.Reviewed>=Day||ledger.Victories.Any(v=>v.Government==s.Number))return;
        if(ledger.Reviewed!=Day-1)ledger.Streak=0;
        ledger.Reviewed=Day;
        if(n.Leader is not {} office||n.Ministry.RegentFor!=0)
        {
            ledger.Interrupted=Day;
            ledger.LastObstacle=n.Leader==null?"The office was vacant.":"A temporary regency held the crown.";
            ledger.Streak=0;
            return;
        }
        if(ledger.Holder!=office.Citizen||ledger.Term!=office.Sequence)
        {
            LegacyTransfer(n,ledger,office);
            ledger.Holder=office.Citizen;ledger.Term=office.Sequence;
            ledger.ReignDays=0;ledger.Streak=0;ledger.Missed=0;
        }
        if(s.Number==1 && (ForeignConsort(n,office.Citizen)!=null ||
            s.Read("unions")>0&&s.Read("consort")>0&&CrownPartner(s,office.Citizen)==s.Read("consort")))
            ledger.United=true;
        if(LegacyObstacle(n) is {} problem)
        {
            ledger.Interrupted=Day;ledger.LastObstacle=problem;ledger.Missed++;ledger.Streak=0;
            return;
        }
        ledger.ReignDays++;ledger.Streak++;ledger.Days++;
        if(ledger.ReignDays<SeatLegacy.MinimumReign||!LegacyProof(n))return;
        if(ledger.Roll.All(x=>x.Citizen!=office.Citizen))
        {
            if(ledger.Roll.Count==3)ledger.Roll.RemoveAt(0);
            ledger.Roll.Add(new(office.Citizen,office.Sequence,Day,office.Name));
            Minute(n,"Royal legacy",$"{office.Name} earned a place in the register · {ledger.Roll.Count}/3 rulers.");
        }
        else
        {
            // A re-elected sovereign may qualify again but cannot occupy
            // two places in the same roll.
            int renewed=ledger.Roll.FindIndex(x=>x.Citizen==office.Citizen&&x.Term!=office.Sequence);
            if(renewed>=0)ledger.Roll[renewed]=new(office.Citizen,office.Sequence,Day,office.Name);
        }
        if(ledger.Roll.Count<3||ledger.Days<SeatLegacy.MinimumDays||ledger.Streak<SeatLegacy.FinalStreak||!LegacyMilestones(s))return;

        string title=SeatLegacy.Title(s.Number);
        ledger.Victories.Add(new(s.Number,Day,office.Citizen,office.Name,ledger.Roll.Select(x=>x.Name).ToArray())
            {Qualified=ledger.Days,FinalReign=ledger.ReignDays,Streak=ledger.Streak});
        string notice=$"Government victory · {title} · {office.Name}";
        Minute(n,"Government victory",title+". The campaign continues.");
        RoyalHonour(n,CrownCitizen(n,office.Citizen),notice);
        Tell(n.Id,notice);
    }

    public string LegacyDiagnostic(int nation)
    {
        if(LegacyProgress(nation) is not {} goal)return "No active royal objective.";
        var n=State.Nations[nation];var l=n.Seat.Legacy;
        var previous=l?.Transfers.LastOrDefault();
        string change=previous==null?"":$" · term {previous.Term} ended day {previous.Day} · {previous.Qualified} qualified, {previous.Missed} missed · {previous.Outcome}";
        string status=goal.Complete?"victory":goal.Obstacle??(!goal.Certified?MissingRoyalProof(n.Seat.Number):"standing clear");
        return $"Day {Day} · holder {n.Leader?.Citizen} term {n.Leader?.Sequence} · {goal.Count}/3 recognised · {goal.Days} qualifying, {goal.ReignDays} this term, {goal.Streak} consecutive, {l?.Missed??0} missed · {goal.Milestones} · {status}"+change;
    }

    public RoyalObjective? LegacyProgress(int nation)
    {
        var n=State.Nations[nation];var s=n.Seat;
        if(!State.World.RoyalLegacy||!SeatLegacy.Supports(s.Number))return null;
        var ledger=s.Legacy;
        var award=ledger?.Victories.FirstOrDefault(v=>v.Government==s.Number);
        string title=SeatLegacy.Title(s.Number);
        if(award!=null)
        {
            bool live=ledger!.Track==s.Number;
            return new(title,"Government victory",$"{award.Name} · day {award.Day}",null,
                live?ledger.Days:award.Qualified,live?ledger.Streak:award.Streak,
                live?ledger.ReignDays:award.FinalReign,3,award.Reigns,true,true);
        }
        string description=s.Number switch
        {
            1=>"Sustain three successive generations. Each sovereign must hold a working estate. A new house or an uncertified predecessor restarts the line.",
            2=>"Win a settled electoral mandate for each of three different sovereigns. The last diet must leave no outstanding promise.",
            _=>"Document a completed work in each of three different reigns. Append a verified work later if the first entry only recorded accession."
        };
        string milestones=s.Number switch
        {
            1=>$"House generation {s.Read("houseGeneration")}/3 · working estates {s.Read("estates")-s.Read("sequestered")}/2 · family union {(ledger?.United==true?1:0)}/1",
            2=>$"Mandates {s.Read("mandates")}/5 · promises kept {s.Read("kept")}/8 · {(s.Read("due")>0?"pledge outstanding":"pledges settled")}",
            _=>$"Successions {s.Read("generations")}/2 · recorded reigns {s.Read("annals")}/3 · verified works {s.Read("evidence")}/3"
        };
        bool serving=ledger!=null&&ledger.Holder==n.Leader?.Citizen&&n.Ministry.RegentFor==0&&ledger.Term==n.Leader.Sequence;
        return new(title,description,milestones,LegacyObstacle(n),ledger?.Days??0,serving?ledger!.Streak:0,
            serving?ledger!.ReignDays:0,ledger?.Roll.Count??0,
            ledger?.Roll.Select(x=>$"{x.Name} · day {x.Day}").ToArray()??[],LegacyProof(n),false);
    }
}
