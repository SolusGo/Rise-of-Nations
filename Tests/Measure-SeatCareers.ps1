# Two ordinary player openings. Only public decisions, day ticks and save/load.
[CmdletBinding()]
param(
    [ValidateSet('0.17.8','0.17.9','0.17.10','0.17.11','0.17.12','0.17.13','0.17.14','0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0')][string]$Build='0.18.0',
    [ValidateRange(1,1000000)][int[]]$Seed=@(42,17232)
)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/SeatPreviewHost.ps1"
$source=@'
using System.Text.Json;
using Sovereign.Core;

var rules=Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),File.ReadAllText(Path.Combine(args[0],"nations.json")));
static Nation Player(Simulation s)=>s.State.Nations[0];
static int Read(Simulation s,string field)=>Player(s).Seat.Read(field);
static void Day(Simulation sim)
{
    int start=sim.Day;
    for(int i=0;i<sim.Rules.SecondsPerDay*sim.Rules.TickRate;i++)sim.Advance();
    if(sim.Day!=start+1)throw new InvalidDataException("Unexpected day length.");
}
static void Require(bool valid,string problem)
{
    if(!valid)throw new InvalidDataException(problem);
}
static void Act(Simulation sim,string order)
{
    var n=Player(sim);
    var offer=sim.SeatOptions(0).Choices.Single(c=>c.Id==order);
    var before=n.Treasury;
    if(sim.DecideSeat(0,order) is {} problem)
        throw new InvalidOperationException($"{n.Seat.Number} day {sim.Day} {order} · {problem}");
    Require(Math.Abs(before-n.Treasury-offer.Gold)<.001,$"Incorrect charge for {order}");
}
static string Snapshot(Simulation sim)
{
    var n=Player(sim);
    return JsonSerializer.Serialize(new{sim.Day,n.Treasury,n.Seat.Accounts,n.Seat.Honours,n.Seat.Acted,n.Leader,n.Ministry.History});
}
Simulation Reload(Simulation sim)
{
    var copy=Simulation.Load(rules,sim.Save());
    Require(Snapshot(copy)==Snapshot(sim),"Campaign changed on reload.");
    return copy;
}
foreach(int seed in args[1].Split(',').Select(int.Parse))
{
    Simulation Start(int number)
    {
        var profiles=rules.Nations.CampaignProfiles(3,seed);
        var government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==number).Key;
        profiles[0]=profiles[0] with {Government=government,Traits=[]};
        return Simulation.New(rules,seed,profiles,new WorldSettings(Ages:new AgesSettings(Start:1),
            Food:new FoodSettings(),Seasons:true,LocalStores:true,LivingPopulation:true,CharterVictories:true));
    }

    var gym=Start(363);
    Act(gym,"wall");Day(gym);
    while(Read(gym,"grade")<4){Act(gym,"harder");Day(gym);}
    int climber=Read(gym,"player0");
    int tries=0;
    while(tries<12 && Read(gym,"injury0")<=gym.Day)
    {
        Act(gym,"attempt-0");tries++;Day(gym);
    }
    int until=Read(gym,"injury0");
    Require(until>gym.Day && Read(gym,"player0")==climber,$"{seed} no injury, {tries} attempts, grade {Read(gym,"grade")}.");
    var rest=Reload(gym);
    var clinic=Reload(gym);
    int load=Read(clinic,"load0");
    Act(clinic,"clinic");
    Require(Read(clinic,"injury0")==0 && Read(clinic,"load0")==Math.Max(0,load-40),"Clinic failed.");
    Day(clinic);
    clinic=Reload(clinic);
    Act(clinic,"attempt-0");
    while(rest.Day<until)
    {
        var initial=Snapshot(rest);
        Require(rest.DecideSeat(0,"attempt-0")!=null && initial==Snapshot(rest),"Premature return.");
        Day(rest);
    }
    rest=Reload(rest);
    Act(rest,"attempt-0");
    Require(Read(rest,"player0")==climber && Read(clinic,"player0")==climber,"Climber changed.");
    Console.WriteLine(JsonSerializer.Serialize(new{Seed=seed,Number=363,Attempts=tries,Injury=until-3,
        Load=load,ClinicReturn=clinic.Day,RestReturn=rest.Day,Grade=Read(rest,"grade")}));

    var court=Start(659);
    int founder=Player(court).Leader!.Citizen;
    Require(court.BeginPersonalGoal(0)==null,"Founder denied.");
    Act(court,"identity");Day(court);
    var early=Reload(court);
    Act(early,"remove");Day(early);
    early=Reload(early);
    Require(Read(early,"personalState")==3 && Read(early,"vigil")==0 &&
        early.BeginPersonalGoal(0)!=null && Player(early).Leader!.Citizen!=founder,"Successor inherited the challenge.");
    int renewals=0;
    while(court.Day<=120 && Read(court,"personalState")==1)
    {
        if(Read(court,"vigil")<=3 && court.SeatOptions(0).Choices.Any(c=>c.Id=="renew" && c.Problem==null))
        {
            Act(court,"renew");renewals++;
        }
        Day(court);
        if(court.Day%6==0)court=Reload(court);
    }
    int generations=Read(court,"generations"),won=Read(court,"personalEnd");
    Require(generations>=2 && Read(court,"personalState")==2,$"{seed} incomplete after {court.Day} days, {generations} records, {renewals} renewals.");
    court=Reload(court);
    Act(court,"remove");Day(court);
    court=Reload(court);
    int next=Player(court).Leader!.Citizen;
    Require(founder!=next && Read(court,"vigil")==0 && Read(court,"personalOwner")==founder &&
        Read(court,"personalState")==2 && Read(court,"personalEnd")==won &&
        court.DecideSeat(0,"identity")!=null && court.DecideSeat(0,"renew")!=null,"Succession changed the founder's victory.");
    Act(court,"memorial");
    Day(court);
    court=Reload(court);
    Require(Read(court,"memorials")==1 && Player(court).Ministry.History.Count>0 &&
        Read(court,"personalState")==2 && Player(court).Leader!.Citizen==next,"Memorial lost.");
    Console.WriteLine(JsonSerializer.Serialize(new{Seed=seed,Number=659,Founder=founder,Successor=next,
        Generations=generations,Renewals=renewals,VictoryDay=won,MemorialDay=court.Day-1,History=Player(court).Ministry.History.Count}));
}
'@
Invoke-SeatPreviewCheck -Source $source -Versions $Build -Run {
    param($sdk,$hosts,$directory)
    $rows=@(& $sdk $hosts[$Build] $directory ($Seed -join ','))
    foreach ($row in $rows) { $row | ConvertFrom-Json }
    if($LASTEXITCODE -or $rows.Count -ne 2*$Seed.Count){throw 'Incomplete career trial'}
}
