# Repeat the 431–450 survey maps using real herds, carriers and store inventories.
# Never create stock or force a decision. Reload every six days like the annual survey.
[CmdletBinding()]
param(
    [ValidateSet('0.17.5','0.17.6','0.17.7','0.17.8','0.17.9','0.17.10','0.17.11','0.17.12','0.17.13','0.17.14','0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0')][string]$Build='0.17.7',
    [ValidateSet(0,1,5,8,11,14)][int[]]$StartAge=@(14,5,1,8,11,0),
    [ValidateRange(1,12)][int]$Years=4,
    [switch]$Daily
)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/SeatPreviewHost.ps1"
$source=@'
using System.Text.Json;
using Sovereign.Core;

var rules=Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),File.ReadAllText(Path.Combine(args[0],"nations.json")));
const int count=20,id=445-431;
int years=int.Parse(args[1]);
bool daily=args[3]=="1";
var courts=rules.Nations.Governments.Where(p=>p.Value.CatalogueNumber is >=431 and <=450)
    .OrderBy(p=>p.Value.CatalogueNumber).ToArray();
static string Ledger(Nation n)=>JsonSerializer.Serialize(new {n.Seat,n.Leader,n.Stock,n.Treasury,n.TreasuryRemainder});
foreach(int age in args[2].Split(',').Select(int.Parse))
{
    int seed=17440+age;
    bool local=age is 1 or 8 or 14;
    var profiles=rules.Nations.CampaignProfiles(count,seed,false);
    for(int i=0;i<count;i++)
    {
        var traits=new List<NationTrait>();
        foreach(var t in courts[i].Value.SignatureTraits)
            if(traits.Count<4 && traits.All(x=>rules.Nations.Compatible(t,x)))traits.Add(t);
        profiles[i]=profiles[i] with {Government=courts[i].Key,Traits=traits.ToArray()};
    }
    var sim=Simulation.New(rules,seed,profiles,new WorldSettings(MapSize.Huge,count,Diplomacy:true,
        Ages:age==0?null:new AgesSettings(Start:age),Food:new FoodSettings(),Seasons:true,
        LocalStores:local,LivingPopulation:true,CharterVictories:true,RoyalLegacy:true),true);
    int firstStalls=0,firstRound=0,firstCollection=0,firstProduct=0,missed=0,gaps=0,openDays=0,firstSurvey=0;
    for(int day=1;day<=24*years;day++)
    {
        for(int step=0;step<(int)(rules.SecondsPerDay*rules.TickRate);step++)sim.Advance();
        var n=sim.State.Nations[id];
        int V(string key)=>n.Seat.Read(key);
        if(sim.Day!=day+1 || n.Seat.Number!=445 || !double.IsFinite(n.Treasury) || n.Treasury<0 ||
            V("surveys") is <0 or >3 || V("survey") is <0 or >24 ||
            (V("survey")>0 && (V("surveyPen")<=0 || V("surveys")==0)) ||
            V("routed")>V("rounds") || V("fieldButter")>V("butter") || V("dairies")!=V("butter")+V("cheese") ||
            V("routePen")>0 && (V("routePen")!=V("milkPen") || V("due")==0))
            throw new InvalidDataException($"Invalid dairy register at {seed}, day {day}.");
        if(firstSurvey==0 && V("surveys")>0)firstSurvey=day;
        if(firstStalls==0 && V("installations")>0)firstStalls=day;
        if(firstRound==0 && V("rounds")>0)firstRound=day;
        if(firstCollection==0 && V("routed")>0)firstCollection=day;
        if(firstProduct==0 && V("dairies")>0)firstProduct=day;
        if(V("routePen")>0)openDays++;
        if(n.MissedPay is {Count:>0})missed++;
        if(n.MealCoverage<.98f)gaps++;
        if(daily)
        {
            int pen=V("milkPen"),store=V("store");
            var herd=sim.Food.Herds.GetValueOrDefault(pen);
            bool validStore=!local || sim.State.Buildings.TryGetValue(store,out var depot) && depot.Nation==id;
            float? received=V("rounds")>0 && validStore ? sim.FoodStock(id,store,FoodKind.Milk) : null;
            float? room=received.HasValue ? sim.FoodSpace(id,store) : null;
            var best=local && pen>0 ? sim.State.Buildings.Values.Where(b=>b.Nation==id && b.Id!=store &&
                b.Complete && b.Health>0).Select(b=>new {b.Id,Milk=sim.FoodStock(id,b.Id,FoodKind.Milk)})
                .Where(b=>b.Milk>0).OrderByDescending(b=>b.Milk).ThenBy(b=>b.Id).FirstOrDefault() : null;
            var loads=sim.State.Citizens.Values.Where(c=>c.Nation==id && c.FoodLoad==FoodKind.Milk && c.Cargo>0).ToArray();
            Console.WriteLine(JsonSerializer.Serialize(new {
                Seed=seed,StartAge=age,Day=day,Pen=pen,Store=store,Goal=herd?.Goal.ToString(),
                StoreSpace=room,OtherStore=best?.Id,OtherMilk=best?.Milk,
                InTransit=loads.Sum(c=>c.Cargo),ForStore=loads.Where(c=>c.Storehouse==store).Sum(c=>c.Cargo),
                Fresh=V("fresh"),Wrapped=V("wrap"),
                Adults=herd?.Adults,Young=herd?.Young,Staff=herd?.Workers,Health=herd?.Health,
                MilkAtPen=herd?.Products.GetValueOrDefault(FoodKind.Milk),MilkAtStore=received,
                RouteOpen=V("routePen")>0,Deadline=V("due"),Collector=V("agent"),
                Carts=V("carts"),Retries=V("cartRetries"),Bookings=V("rounds"),Routed=V("routed"),
                Collected=V("milk"),Products=V("dairies"),FieldButter=V("fieldButter"),Wood=n.Amount(Resource.Wood),
                Cash=n.Treasury,Missing=n.MissedPay?.Sum(p=>p.Amount)??0,ShortPay=missed,MealGaps=gaps
            }));
        }
        if(day%6!=0)continue;
        string before=Ledger(n);
        sim=Simulation.Load(rules,sim.Save());
        if(before!=Ledger(sim.State.Nations[id]))throw new InvalidDataException($"Dairy changed on reload at {seed}, day {day}.");
        if(daily || day%24!=0)continue;
        Console.WriteLine(JsonSerializer.Serialize(new {
            Seed=seed,StartAge=age,Local=local,Year=day/24,FirstStalls=firstStalls,FirstRound=firstRound,
            FirstRoutedCollection=firstCollection,FirstProduct=firstProduct,PriorityDays=openDays,
            FirstSurvey=firstSurvey,Surveys=V("surveys"),SurveyDaysLeft=V("survey"),
            Carts=V("carts"),CartRetries=V("cartRetries"),
            Bookings=V("rounds"),Routed=V("routed"),Butter=V("butter"),Cheese=V("cheese"),FieldButter=V("fieldButter"),
            Served=V("served"),Honours=n.Seat.Honours.Count,ShortPay=missed,MealGaps=gaps
        }));
    }
}
'@
Invoke-SeatPreviewCheck -Source $source -Versions $Build -Run {
    param($sdk,$hosts,$directory)
    $runner=$hosts[$Build]
    $rows=@(& $sdk $runner $directory $Years ($StartAge -join ',') ([int]$Daily.IsPresent))
    $samples=if($Daily){24}else{1}
    if ($LASTEXITCODE -or $rows.Count -ne $StartAge.Count*$Years*$samples){throw 'Incomplete dairy trial'}
    foreach ($row in $rows) { $row | ConvertFrom-Json }
}
