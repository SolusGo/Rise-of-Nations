# Extend scenario H through ordinary diplomacy. No scenario orders or injected units.
[CmdletBinding()]
param(
    [ValidateSet('0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0')][string]$Build='0.18.0',
    [ValidateRange(1,1000000)][int]$Seed=2412,
    [ValidateRange(1,24)][int]$Years=6,
    [ValidateRange(0,16)][int]$StartAge=0,
    [switch]$LocalStores,
    [switch]$BattleReport
)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/SeatPreviewHost.ps1"
$source=@'
using System.Text.Json;
using Sovereign.Core;

var rules=Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),File.ReadAllText(Path.Combine(args[0],"nations.json")));
int seed=int.Parse(args[1]),years=int.Parse(args[2]),age=int.Parse(args[3]);
bool local=args[4]=="1";
int[] ids=[11,31,70,445,1,27,34,79,82,121,151,167,191,226,291,363,381,441,518,736];
var profiles=rules.Nations.CampaignProfiles(ids.Length,seed,false);
for(int i=0;i<ids.Length;i++)
    profiles[i]=profiles[i] with {Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==ids[i]).Key,Traits=[]};
var world=new WorldSettings(MapSize.Huge,ids.Length,Diplomacy:true,LivingPopulation:true,
    LocalStores:local,Ages:age==0?null:new AgesSettings(Start:age));
var sim=Simulation.New(rules,seed,profiles,world,true);
if(sim.State.Wars.Count!=0)throw new InvalidOperationException("Not a peaceful start.");
var reviews=new ConflictAssessment?[ids.Length];
var offices=new HashSet<int>();
var goals=new HashSet<StrategicGoal>();
var demands=new HashSet<(int,int,int)>();
var wars=new HashSet<int>();
var conflicts=new SortedDictionary<int,string>();
var ended=new HashSet<int>();
int peakParticipants=0;
var battles=new HashSet<int>();
var recorded=new SortedDictionary<int,Engagement>();
bool report=args[5]=="1";
static string Engagements(Simulation s)=>JsonSerializer.Serialize(s.State.Battles.Values
    .Concat(s.State.ActiveBattles.Values).OrderBy(b=>b.Id).Select(b=>new {
        b.Id,b.StartedDay,b.EndedDay,b.Attacks,b.LastAction,b.ObjectiveSite,
        First=b.First.Nation,Second=b.Second.Nation,Left=b.First.MilitaryLosses,Right=b.Second.MilitaryLosses
    }));
var troubled=new bool[ids.Length];
var leaders=sim.State.Nations.Take(ids.Length).Select(n=>n.Leader?.Sequence??0).ToArray();
int changes=0,episodes=0,recoveries=0,shortPay=0,food=0,checkedReviews=0,undisputed=0,
    reserves=0,protectedByPact=0,trade=0,route=0,other=0,treaties=0;
static string Ledger(Simulation s)=>JsonSerializer.Serialize(new {
    s.Day,Offices=s.State.Nations.Take(20).Select(n=>new {n.Id,n.Seat.Number,n.Seat.Acted,
        n.Seat.Honours,n.Demand,n.Treasury,Term=n.Leader?.Sequence}),
    Wars=s.State.Wars.Values.Select(w=>new {w.Id,w.Since,w.Declarer,w.Defender,w.Goal,
        w.Attackers,w.Defenders,w.Ended,w.ObjectiveSite}),Treaties=s.State.Treaties.Count
});
for(int day=1;day<=years*24;day++)
{
    int before=sim.Day;
    for(int tick=0;tick<rules.SecondsPerDay*rules.TickRate;tick++)sim.Advance();
    if(sim.Day!=before+1)throw new InvalidDataException("Unexpected day boundary.");
    foreach(var n in sim.State.Nations.Take(ids.Length))
    {
        int i=n.Id;
        if(!n.Computer || n.Seat.Number!=ids[i] || !double.IsFinite(n.Treasury) || n.Treasury<0)
            throw new InvalidDataException($"Country {i} changed control, charter or treasury on day {day}.");
        if(n.Seat.Acted>0)offices.Add(i);
        if(n.Strategy is {} plan)goals.Add(plan.Goal);
        if(n.Leader is {} leader && leader.Sequence>leaders[i]){leaders[i]=leader.Sequence;changes++;}
        if(n.MealCoverage<.98f)food++;
        if(n.MissedPay is {Count:>0})shortPay++;
        bool warning=sim.SeatOptions(i).Crisis!=null;
        if(warning!=troubled[i]){if(warning)episodes++;else recoveries++;troubled[i]=warning;}
        if(n.Demand is {} demand)demands.Add((i,demand.Target,demand.Started));
        // The assessment is cached between strategic reviews. Count each new
        // object once, including identical recommendations on different days.
        var a=sim.WarAssessment(i);
        if(a==null || ReferenceEquals(a,reviews[i]))continue;
        reviews[i]=a;
        checkedReviews++;
        switch(a.Decision)
        {
            case "No current dispute supported by known local evidence":undisputed++;break;
            case "Reserves, force quality, or defensive allies rule out escalation":reserves++;break;
            case "Protected by an existing pact or ceasefire":protectedByPact++;break;
            case "Purchased iron provides an alternative to war":trade++;break;
            case "No verified land route or affordable naval expedition to a known port":route++;break;
            default:other++;break;
        }
    }
    foreach(var w in sim.State.Wars.Values)
    {
        if(w.Declarer==w.Defender || w.Since>sim.Day || w.Ended<w.Since || w.Ended>sim.Day ||
            w.Attackers.Overlaps(w.Defenders))
            throw new InvalidDataException($"Contradictory war record on day {day}.");
        wars.Add(w.Id);
        if(w.Ended!=null)ended.Add(w.Id);
        peakParticipants=Math.Max(peakParticipants,w.Attackers.Count+w.Defenders.Count);
        int from=sim.State.Nations[w.Declarer].Seat.Number, to=sim.State.Nations[w.Defender].Seat.Number;
        string until=w.Ended?.ToString()??"open";
        conflicts[w.Id]=$"Day {w.Since} to {until} · #{from:D3} against #{to:D3} · {w.Goal}";
    }
    battles.UnionWith(sim.State.ActiveBattles.Keys);
    battles.UnionWith(sim.State.Battles.Keys);
    if(report)
    foreach(var battle in sim.State.Battles.Values.Concat(sim.State.ActiveBattles.Values))
    {
        if(battle.First.Nation==battle.Second.Nation || battle.StartedDay>sim.Day ||
            battle.EndedDay<battle.StartedDay || battle.EndedDay>sim.Day ||
            recorded.TryGetValue(battle.Id,out var previous) && battle.Attacks<previous.Attacks)
            throw new InvalidDataException($"Invalid engagement on day {day}.");
        recorded[battle.Id]=battle;
    }
    treaties=Math.Max(treaties,sim.State.Treaties.Count);
    if(day==12 || day%24==0)
    {
        var old=Ledger(sim);
        string? history=report?Engagements(sim):null;
        sim=Simulation.Load(rules,sim.Save());
        if(report && history!=Engagements(sim))throw new InvalidDataException($"Battle history changed on day {day}.");
        if(old!=Ledger(sim))throw new InvalidDataException($"Diplomacy changed on reload on day {day}.");
        Array.Clear(reviews);
    }
    if(report || day%24!=0)continue;
    int open=troubled.Count(x=>x);
    if(episodes-recoveries!=open || checkedReviews!=undisputed+reserves+protectedByPact+trade+route+other)
        throw new InvalidDataException("Unreconciled review or crisis count.");
    Console.WriteLine(JsonSerializer.Serialize(new {
        Seed=seed,StartAge=age,Local=local,Year=day/24,ActiveOffices=offices.Count,Goals=goals.Count,
        TermChanges=changes,Crises=episodes,Cleared=recoveries,Open=open,ShortPay=shortPay,MealGaps=food,
        Reviews=checkedReviews,NoDispute=undisputed,UnfavourableBalance=reserves,Pact=protectedByPact,
        IronPurchased=trade,NoRoute=route,Other=other,Demands=demands.Count,
        PeakTreaties=treaties,Wars=wars.Count,Ended=ended.Count,PeakParticipants=peakParticipants,
        Battles=battles.Count,Conflicts=string.Join(" / ",conflicts.Values)
    }));
}
if(report)
{
    if(!battles.SetEquals(recorded.Keys))throw new InvalidDataException("Incomplete battle report.");
    foreach(var b in recorded.Values)
        Console.WriteLine(JsonSerializer.Serialize(new {
            Seed=seed,StartAge=age,Years=years,b.Id,b.Name,b.StartedDay,b.EndedDay,b.Attacks,
            First=sim.State.Nations[b.First.Nation].Seat.Number,Second=sim.State.Nations[b.Second.Nation].Seat.Number,
            FirstLosses=b.First.MilitaryLosses,SecondLosses=b.Second.MilitaryLosses,
            CivilianLosses=b.First.CivilianLosses+b.Second.CivilianLosses,
            Shots=b.First.Shots+b.Second.Shots,b.Objective,b.ObjectiveResult
        }));
}
'@
Invoke-SeatPreviewCheck -Source $source -Versions $Build -Run {
    param($sdk,$hosts,$directory)
    $runner=$hosts[$Build]
    $rows=@(& $sdk $runner $directory $Seed $Years $StartAge ([int]$LocalStores.IsPresent) ([int]$BattleReport.IsPresent))
    if($LASTEXITCODE -or (!$BattleReport -and $rows.Count -ne $Years)){throw 'Incomplete diplomacy survey'}
    foreach($row in $rows){$row | ConvertFrom-Json}
}
