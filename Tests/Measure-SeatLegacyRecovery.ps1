# The original four opening controls use a preview without payday collections.
# Keep the original gold, population and missed-day assertions on that version.
[CmdletBinding()]
param([ValidateSet('0.17.21')][string]$Build='0.17.21')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/SeatPreviewHost.ps1"
$source=@'
using Sovereign.Core;
var rules=Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),File.ReadAllText(Path.Combine(args[0],"nations.json")));
var maps=rules.Nations.Governments.OrderBy(g=>g.Value.CatalogueNumber*137%765).Chunk(20).ToArray();
int checkedCount=0;
foreach(int seed in new[]{16604,16620})
{
    int index=seed-16601;
    var profiles=rules.Nations.CampaignProfiles(20,seed,false);
    for(int i=0;i<20;i++)
    {
        var row=maps[index][i];
        var traits=new List<NationTrait>();
        foreach(var id in row.Value.SignatureTraits)
            if(traits.Count<4 && traits.All(t=>rules.Nations.Compatible(t,id)))traits.Add(id);
        profiles[i]=profiles[i] with{Government=row.Key,Traits=traits.ToArray()};
    }
    var world=new WorldSettings(MapSize.Huge,20,Diplomacy:true,Seasons:true,LivingPopulation:true,
        Food:new FoodSettings(),Ages:new AgesSettings(Start:1+index%16),RoyalLegacy:true,CharterVictories:true);
    var sim=Simulation.New(rules,seed,profiles,world,true);
    int[] missed=new int[20],hungry=new int[20];
    for(int day=1;day<=24;day++)
    {
        for(int i=0;i<rules.TickRate*rules.SecondsPerDay;i++)sim.Advance();
        if(sim.Day!=day+1)throw new InvalidDataException("Calendar drift.");
        foreach(var n in sim.State.Nations.Take(20))
        {
            if(n.MissedPay is {Count:>0})missed[n.Id]++;
            if(n.MealCoverage<.98f)hungry[n.Id]++;
        }
        if(day==12)sim=Simulation.Load(rules,sim.Save());
    }
    foreach(var n in sim.State.Nations.Where(n=>n.Seat.Number is 570 or 101 or 416 or 196))
    {
        int id=n.Seat.Number;
        var (count,gold,people)=id switch
        {
            101=>(7,0d,19), 196=>(0,6.05,15), 416=>(5,0d,17), _=>(6,0d,17)
        };
        if(missed[n.Id]!=count || Math.Abs(n.Treasury-gold)>=.01 || sim.Population(n.Id)!=people || hungry[n.Id]!=0 ||
            id==196 && (n.Seat.Read("paid0")==0 || n.Seat.Read("paid1")==0))
            throw new InvalidDataException($"Historical control {id} failed.");
        checkedCount++;
    }
}
if(checkedCount!=4)throw new InvalidDataException("Missing control.");
Console.WriteLine("All four original controls passed.");
'@
Invoke-SeatPreviewCheck -Source $source -Versions $Build -Run {
    param($sdk,$hosts,$directory)
    & $sdk $hosts[$Build] $directory
    if($LASTEXITCODE){throw "Historical payroll controls failed."}
}
