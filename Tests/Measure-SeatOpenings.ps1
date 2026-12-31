# Observe the same founding profiles as the annual campaign checks.
[CmdletBinding()]
param(
    [ValidateSet('0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0')][string]$Build='0.18.0',
    [ValidateRange(1,746)][int[]]$First=@(191,311,531,731),
    [switch]$SharedStores,
    # Reproduce the six complete neighbouring rosters that missed a payday
    # in the 0.17.20 survey, including the shorter highland roster.
    [switch]$PayrollCases,
    [ValidateRange(0,16)][int[]]$Age=@(8,14),
    [ValidateRange(1,480)][int]$Days=24,
    [ValidateRange(0,999999)][int]$Seed=0
)
$ErrorActionPreference='Stop'
if($PayrollCases -and @('First','Seed','SharedStores','Age'|Where-Object {$PSBoundParameters.ContainsKey($_)}).Count){
    throw 'Payroll cases specify their own rosters, seeds, inventories and Ages.'
}
. (Join-Path $PSScriptRoot 'SeatPreviewHost.ps1')
$source=@'
using System.Text.Json;
using Sovereign.Core;

var rules=Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),File.ReadAllText(Path.Combine(args[0],"nations.json")));
IEnumerable<(int First,int Count,int Seed,int Age,bool Local)> Starts()
{
    if(args[6]=="1")
    {
        yield return (101,20,17028,8,true);
        yield return (121,15,17100,0,false);
        yield return (231,20,17240,0,false);
        yield return (271,20,17288,8,true);
        yield return (391,20,17408,8,true);
        yield return (491,20,17500,0,false);
        yield break;
    }
    foreach(var first in args[1].Split(',').Select(int.Parse))
    foreach(var age in args[2].Split(',').Select(int.Parse))
    {
        int seed=int.Parse(args[4]);
        yield return (first,20,seed==0?17200+first-191+age:seed,age,args[5]=="0");
    }
}
foreach(var (first,count,seed,age,local) in Starts())
{
    var courts=rules.Nations.Governments.Where(p=>p.Value.CatalogueNumber>=first&&p.Value.CatalogueNumber<first+count)
        .OrderBy(p=>p.Value.CatalogueNumber).ToArray();
    var profiles=rules.Nations.CampaignProfiles(count,seed,false);
    for(int i=0;i<count;i++)
    {
        var traits=new List<NationTrait>();
        foreach(var t in courts[i].Value.SignatureTraits)
            if(traits.Count<4&&traits.All(x=>rules.Nations.Compatible(t,x)))traits.Add(t);
        profiles[i]=profiles[i] with{Government=courts[i].Key,Traits=traits.ToArray()};
    }
    var sim=Simulation.New(rules,seed,profiles,new WorldSettings(MapSize.Huge,count,Diplomacy:true,
        Ages:age==0?null:new AgesSettings(Start:age),Food:new FoodSettings(),Seasons:true,
        LocalStores:local,LivingPopulation:true,CharterVictories:true,RoyalLegacy:true),true);
    for(int day=1;day<=int.Parse(args[3]);day++)
    {
        for(int step=0;step<rules.TickRate*rules.SecondsPerDay;step++)sim.Advance();
        if(sim.Day!=day+1)throw new InvalidDataException("Lost dawn");
        foreach(var n in sim.State.Nations)
        {
            var report=Simulation.InspectPayday(n);
            var sites=sim.State.Buildings.Values.Where(b=>b.Nation==n.Id && b.Health>0).ToArray();
            var market=sites.FirstOrDefault(b=>b.Kind==BuildingKind.Marketplace);
            var p=sim.InspectMarkets(n.Id);
            Console.WriteLine(JsonSerializer.Serialize(new{
                Seed=seed,Start=age,Day=day,Number=n.Seat.Number,Age=sim.CurrentAge(n.Id),
                Cash=Math.Round(n.Treasury,2),Net=Math.Round(report.NetCost,2),
                Miss=Math.Round(report.Shortfall,3),Income=Math.Round(report.RegularIncome,2),
                Sales=Math.Round(report.EmergencySales,2),Trust=n.Seat.Trust,
                Paid=Math.Round(n.Money.LastPayroll,2),Refund=Math.Round(n.Money.LastTax,2),
                Upkeep=Math.Round(n.Money.LastUpkeep,2),Food=(int)n.Amount(Resource.Food),
                Cap=rules.Nations.Governments[n.Profile!.Government].MaxTax,
                Wood=(int)n.Amount(Resource.Wood),Stone=(int)n.Amount(Resource.Stone),
                Coverage=Math.Round(n.MealCoverage,3),People=sim.Population(n.Id),
                Available=sim.BuildLock(n.Id,BuildingKind.Marketplace)==null,
                Markets=sites.Count(b=>b.Kind==BuildingKind.Marketplace),Ready=sites.Any(b=>b.Kind==BuildingKind.Marketplace && b.Complete),
                Distance=market==null?0:(int)market.Position.DistanceTo(n.Capital),
                Building=p.Building,Staff=p.Workers,Present=sim.TradersAtWork(n.Id),
                Work=string.Join(" ",sites.Where(b=>!b.Complete).Select(b=>b.Kind)),Tax=Math.Round((double)n.Tax,3)
            }));
        }
        if(day%6==0)sim=Simulation.Load(rules,sim.Save());
    }
}
'@
Invoke-SeatPreviewCheck -Source $source -Versions $Build -Run {
    param($sdk,$hosts,$directory)
    $rows=@(& $sdk $hosts[$Build] $directory ($First -join ',') ($Age -join ',') $Days $Seed ([int]$SharedStores.IsPresent) ([int]$PayrollCases.IsPresent))
    $expected=if($PayrollCases){115}else{$First.Count*$Age.Count*20}
    if($LASTEXITCODE -or $rows.Count -ne $expected*$Days){throw 'Incomplete daily earnings'}
    $rows|ForEach-Object {$_|ConvertFrom-Json}
}
