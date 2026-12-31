# Verify all six economy settings against the installed Windows preview.
[CmdletBinding()]
param([ValidateSet('0.17.3','0.17.4','0.17.5','0.17.6','0.17.7','0.17.8','0.17.9','0.17.10','0.17.11','0.17.12','0.17.13','0.17.14','0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0')][string]$Build='0.17.3')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/SeatPreviewHost.ps1"
$source=@'
using System.Text.Json;
using Sovereign.Core;

var rules=Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),File.ReadAllText(Path.Combine(args[0],"nations.json")));
static void Day(Simulation sim)
{
    int before=sim.Day;
    // The calendar rolls over before the government review runs.
    while(sim.Day<=before+1 && sim.State.Nations[0].Seat.Reviewed<=before)sim.Advance();
    if(sim.Day!=before+1 || sim.State.Nations[0].Seat.Reviewed!=sim.Day)
        throw new InvalidOperationException("Missed the daily review.");
}


static void Check(bool ok,string msg)
{
    if(!ok)throw new InvalidDataException(msg);
}
static void Order(Simulation g,string key)
{
    var n=g.State.Nations[0];
    var offer=g.SeatOptions(0).Choices.Single(x=>x.Id==key);
    double before=n.Treasury;
    string? error=g.DecideSeat(0,key);
    Check(error==null,$"{key} on day {g.Day}, cash {before:0.00}: {error}");
    Check(Math.Abs(before-offer.Gold-n.Treasury)<.001,"Fee mismatch.");
}
static int Value(Simulation g,string key)=>g.State.Nations[0].Seat.Read(key);
static string Snapshot(Simulation g)
{
    var n=g.State.Nations[0];
    return JsonSerializer.Serialize(new{g.Day,n.Stock,n.Treasury,n.Seat.Accounts,n.Seat.Honours,n.Seat.Trust});
}

foreach(var (age,era) in new[]{(1,0),(5,1),(9,2),(11,3),(14,4),(0,2)})
{
    var profiles=rules.Nations.CampaignProfiles(3,42,false);
    profiles[0]=profiles[0] with{
        Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==195).Key,Traits=[]};
    var g=Simulation.New(rules,42,profiles,new WorldSettings(
        LocalStores:age is 1 or 9 or 14,Food:new FoodSettings(),Seasons:true,LivingPopulation:true,
        Ages:age==0?null:new AgesSettings(Start:age)));
    var capital=g.State.Nations[0];
    var opening=capital.Treasury;
    Order(g,"module");
    Check(Value(g,"active")==0 && Value(g,"credit")==2,"Installation must wait until dawn.");
    Day(g);
    Check(Value(g,"active")==1 && Value(g,"credit")==1,"First day of freight did not settle.");
    Order(g,"support");
    Check(Value(g,"credit")==9+2*era,"Unexpected support delivery.");
    Day(g);
    Order(g,"uptime");
    Check(Value(g,"auditDays")==3 && Value(g,"auditMask")==1,"Wrong suite bound to guarantee.");
    Day(g);
    string branch=g.Save();
    var copy=Simulation.Load(rules,branch);
    var cancel=Simulation.Load(rules,branch);
    Check(Snapshot(g)==Snapshot(copy) && Value(copy,"auditDays")==2,"Pending guarantee changed on load.");
    Order(cancel,"module");
    Day(cancel);
    Check(Value(cancel,"audits")==0 && Value(cancel,"auditDays")==0 && Value(cancel,"risk")>=4 &&
        Value(cancel,"active")==0,"Removing a service should fail the guarantee.");
    for(int i=0;i<2;i++)
    {
        Day(g);Day(copy);
        Check(Snapshot(g)==Snapshot(copy),"Reload changed fees, stock or the service outcome.");
    }
    int expected=Math.Min(20,11+2*era);
    Check(Value(g,"credit")==expected && Value(g,"auditDays")==0 && Value(g,"audits")==1 &&
        Value(g,"businessDays")==4+era && Value(g,"active")==1,"Wrong service settlement.");
    var paid=g.Save();
    Check(g.DecideSeat(0,"uptime")!=null && paid==g.Save(),"Double settlement changed the saved world.");
    int reward=Value(g,"businessDays");
    Order(g,"bridge");Day(g);
    Order(g,"module2");Day(g);
    Order(g,"module4");
    Check(Value(g,"active")==3 && Value(g,"modules")==7,"Construction activated before its review.");
    var ready=Simulation.Load(rules,g.Save());
    Day(g);Day(ready);
    Check(Snapshot(g)==Snapshot(ready) && Value(g,"uptime")==8 && Value(g,"active")==7 &&
        Value(g,"bridge")==3+era && g.SeatOptions(0).Earned && g.State.Nations[0].Seat.Honours.Count>0,
        "A working, compatible suite failed to earn the award.");
    var earned=Simulation.Load(rules,g.Save());
    Check(Snapshot(g)==Snapshot(earned) && earned.SeatOptions(0).Earned,"Lost the award on reload.");
    Console.WriteLine(JsonSerializer.Serialize(new{Age=age,Opening=opening,Day=g.Day,Credits=expected,
        ResearchDays=reward,Uptime=Value(g,"uptime"),CancelledRisk=Value(cancel,"risk"),
        Balance=Value(g,"credit"),Active=Value(g,"active"),Honours=earned.State.Nations[0].Seat.Honours.Count}));
}
'@
Invoke-SeatPreviewCheck -Source $source -Versions $Build -Run {
    param($sdk,$hosts,$directory)
    $runner=$hosts[$Build]
    $rows=@(& $sdk $runner $directory)
    if ($LASTEXITCODE -or $rows.Count -ne 6){throw 'Incomplete service trials'}
    foreach($row in $rows){$row | ConvertFrom-Json}
}
