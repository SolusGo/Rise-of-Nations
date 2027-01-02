# Replay the shuffled audit worlds where a country missed pay. Include its
# neighbours. The original audit always selects the maps. When comparing a
# new build, verify the placements and cash against its own annual audit.
[CmdletBinding()]
param(
    [ValidateSet('0.17.21','0.17.22','0.17.23','0.18.0','0.18.1','0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20')][string]$Build='0.18.0',
    [string]$Audit=(Join-Path $PSScriptRoot '../Docs/SeatOfPower/CampaignAudit.csv')
)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/SeatPreviewHost.ps1"
$opening=@(Import-Csv -LiteralPath $Audit)
if($opening.Count -ne 765 -or ($opening|Group-Object Government).Count -ne 765){throw 'Expected the full founding audit.'}
$seeds=@($opening|Where-Object {[int]$_.PayShortfallDays -gt 0}|ForEach-Object {[int]$_.Seed}|Sort-Object -Unique)
if(!$seeds){return}
$expected=@{}
if($Build -in '0.18.1','0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20'){
    $current=@(Import-Csv -LiteralPath (Join-Path $PSScriptRoot '../Docs/SeatOfPower/CampaignAudit0181.csv'))
    if($current.Count -ne 765 -or ($current|Group-Object Government).Count -ne 765){throw 'Expected the full 0.18.1 audit.'}
    $opening=$current
}
foreach($row in $opening){
    if([int]$row.Seed -in $seeds){$expected[[int]$row.Government]=$row}
}
$source=@'
using System.Text.Json;
using Sovereign.Core;

var rules=Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),File.ReadAllText(Path.Combine(args[0],"nations.json")));
var groups=rules.Nations.Governments.OrderBy(g=>g.Value.CatalogueNumber*137%765).Chunk(20).ToArray();
// The earlier assembly predates household collections.
var collection=typeof(MonetaryAccount).GetProperty("Collection");
var allowed=typeof(MonetaryAccount).GetProperty("AllowCollection");
var total=collection?.PropertyType.GetProperty("Total");
if(args[2]!="0.17.21" && (total==null || allowed==null))throw new InvalidDataException("Missing collection data.");
foreach(int seed in args[1].Split(',').Select(int.Parse))
{
    int index=seed-16601;
    var group=groups[index];
    int count=group.Length;
    var profiles=rules.Nations.CampaignProfiles(count,seed,false);
    for(int i=0;i<count;i++)
    {
        var traits=new List<NationTrait>();
        foreach(var id in group[i].Value.SignatureTraits)
            if(traits.Count<4 && traits.All(t=>rules.Nations.Compatible(t,id)))traits.Add(id);
        profiles[i]=profiles[i] with {Government=group[i].Key,Traits=traits.ToArray()};
    }
    var settings=new WorldSettings(MapSize.Huge,count,Diplomacy:true,Seasons:true,LivingPopulation:true,
        Food:new FoodSettings(),Ages:new AgesSettings(Start:1+index%16),RoyalLegacy:true,CharterVictories:true);
    var sim=Simulation.New(rules,seed,profiles,settings,true);
    int[] firstYear=new int[count],missed=new int[count],last=new int[count],meals=new int[count],openingMeals=new int[count];
    double[] unpaid=new double[count],cash=new double[count];
    for(int day=1;day<=96;day++)
    {
        for(int i=0;i<rules.SecondsPerDay*rules.TickRate;i++)sim.Advance();
        if(sim.Day!=day+1)throw new InvalidDataException("Calendar drift.");
        foreach(var n in sim.State.Nations.Take(count))
        {
            int i=n.Id;
            if(!double.IsFinite(n.Treasury) || n.Treasury<0)throw new InvalidDataException("Invalid balance.");
            if(n.MissedPay is {Count:>0} bills)
            {
                last[i]=day;
                missed[i]++;
                unpaid[i]+=bills.Sum(p=>p.Amount);
            }
            if(n.MealCoverage<.98f)meals[i]++;
            if(day==24){firstYear[i]=missed[i];openingMeals[i]=meals[i];cash[i]=n.Treasury;}
        }
        if(day%12!=0)continue;
        var restored=Simulation.Load(rules,sim.Save());
        foreach(var before in sim.State.Nations.Take(count))
        {
            var after=restored.State.Nations[before.Id];
            if(before.Treasury!=after.Treasury || !Equals(collection?.GetValue(before.Money),collection?.GetValue(after.Money)) ||
                !Equals(allowed?.GetValue(before.Money),allowed?.GetValue(after.Money)) || before.Seat.Number!=after.Seat.Number)
                throw new InvalidDataException($"Payday records changed after reload at {seed} on day {day}.");
        }
        sim=restored;
    }
    foreach(var n in sim.State.Nations.Take(count))
    {
        int i=n.Id;
        double gifts=collection?.GetValue(n.Money) is {} receipt ? (double)total!.GetValue(receipt)! : 0;
        Console.WriteLine(JsonSerializer.Serialize(new {Build=args[2],Government=group[i].Value.CatalogueNumber,Seed=seed,Nation=i,
            FirstYear=firstYear[i],OpeningMeals=openingMeals[i],OpeningGold=Math.Round(cash[i],2),
            LaterMisses=missed[i]-firstYear[i],LastMiss=last[i],ShortPay=missed[i],Unpaid=Math.Round(unpaid[i],3),
            Gifts=Math.Round(gifts,3),MealGaps=meals[i],ClosingGold=Math.Round(n.Treasury,2),
            Residents=sim.Population(i),Absorbed=n.AbsorbedBy!=null}));
    }
}
'@
Invoke-SeatPreviewCheck -Source $source -Versions $Build -Run {
    param($sdk,$hosts,$directory)
    $results=@(& $sdk $hosts[$Build] $directory ($seeds -join ',') $Build)
    if($LASTEXITCODE -or $results.Count -ne $expected.Count){throw 'Incomplete recovery run.'}
    $rows=@(foreach($line in $results){
        $entry=$line|ConvertFrom-Json
        $id=[int]$entry.Government
        $refRow=$expected[$id]
        if(!$refRow -or $entry.Seed -ne [int]$refRow.Seed -or $entry.Nation -ne [int]$refRow.Nation -or $entry.Build -ne $Build){
            throw "Different world for $id."
        }
        if($Build -in '0.17.22','0.17.23','0.18.0','0.18.1','0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20' -and ($entry.FirstYear -ne [int]$refRow.PayShortfallDays -or $entry.OpeningMeals -ne [int]$refRow.MealShortfallDays -or
           [math]::Abs($entry.OpeningGold-[double]$refRow.ClosingGold) -gt .011)){throw "Year one differs for $id."}
        $expected.Remove($id)
        $entry
    })
    if($expected.Count){throw 'Missing countries in the recovery report.'}
    $rows | Sort-Object Government
}
