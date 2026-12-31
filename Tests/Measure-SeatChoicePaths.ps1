# Try less-used legal options in ordinary, unmodified campaign worlds.
# This is a player decision exercise. Autonomous choices are counted separately.
[CmdletBinding()]
param(
    [ValidateSet('0.17.21','0.17.22','0.17.23','0.18.0')][string]$Build='0.18.0',
    [ValidateRange(1,96)][int]$Days=12,
    [ValidateRange(0,16)][int]$Age=0,
    [ValidateRange(1,765)][int[]]$Number,
    [switch]$Hostile,
    [switch]$IslandRealms,
    [switch]$ReportAccess,
    [ValidateSet('Small','Standard','Large','Huge')][string]$Size='Huge'
)
$ErrorActionPreference='Stop'
$targets=if($Number){@($Number|Sort-Object -Unique)}else{1..765}
if($Hostile -and @($targets).Count -lt 2){throw 'Hostile openings need at least two participants.'}
. "$PSScriptRoot/SeatPreviewHost.ps1"
$source=@'
using System.Text.Json;
using Sovereign.Core;
var rules=Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),File.ReadAllText(Path.Combine(args[0],"nations.json")));
int days=int.Parse(args[1]),age=int.Parse(args[2]);
var targets=args[3].Split(',').Select(int.Parse).ToHashSet();
bool hostile=args[4]=="1";
var size=Enum.Parse<MapSize>(args[7],true);
int width=new WorldSettings(size).MaxNations;
// Avoid placing one government alone in a hostile follow-up.
while(hostile && targets.Count%width==1 && width>2)width--;
foreach(var group in rules.Nations.Governments.Where(g=>targets.Contains(g.Value.CatalogueNumber))
    .OrderBy(p=>p.Value.CatalogueNumber).Chunk(width))
{
    int seed=19220+group[0].Value.CatalogueNumber;
    var setup=rules.Nations.CampaignProfiles(group.Length,seed,false);
    for(int i=0;i<group.Length;i++)
        setup[i]=setup[i] with {Government=group[i].Key,Traits=group[i].Value.SignatureTraits.Take(4).ToArray()};
    var world=new WorldSettings(size,group.Length,Diplomacy:true,HostileStart:hostile,
        Geography:args[5]=="1"?Geography.IslandRealms:Geography.ClassicIsland,
        Ages:age==0?null:new AgesSettings(Start:age),Food:new FoodSettings(),Seasons:true,
        LocalStores:true,LivingPopulation:true,CharterVictories:true,RoyalLegacy:true);
    var sim=Simulation.New(rules,seed,setup,world,true);
    var paths=setup.Select(_=>new List<string>()).ToArray();
    var changes=setup.Select(_=>new SortedSet<string>(StringComparer.Ordinal)).ToArray();
    var blocks=setup.Select(_=>new Dictionary<string,int>()).ToArray();
    var offers=setup.Select(_=>new HashSet<string>()).ToArray();
    var portDay=new int[group.Length];
    var vesselDay=new int[group.Length];
    int[] fees=new int[group.Length],skipped=new int[group.Length],automatic=new int[group.Length];
    int[] crises=new int[group.Length],cleared=new int[group.Length];
    var unresolved=new bool[group.Length];
    for(int d=0;d<days;d++)
    {
        foreach(var n in sim.State.Nations.Take(group.Length))
        {
            int i=n.Id;
            var board=sim.SeatOptions(i);
            if(board.Crisis!=null){crises[i]++;unresolved[i]=true;}
            else if(unresolved[i]){cleared[i]++;unresolved[i]=false;}
            if(n.Seat.Acted==sim.Day){automatic[i]++;continue;}
            if(args[6]=="1")
            {
                if(portDay[i]==0 && sim.State.Buildings.Values.Any(b=>b.Nation==i && b.Complete &&
                    b.Health>0 && b.Kind is BuildingKind.Dock or BuildingKind.Shipyard))portDay[i]=sim.Day;
                if(vesselDay[i]==0 && sim.State.Vessels.Values.Any(v=>v.Nation==i && v.Health>0))vesselDay[i]=sim.Day;
                foreach(var option in board.Choices.Where(o=>o.Problem==null))offers[i].Add(option.Id);
                foreach(var reason in board.Choices.Select(o=>o.Problem).OfType<string>().Distinct())
                    blocks[i][reason]=blocks[i].GetValueOrDefault(reason)+1;
            }
            var choice=board.Choices.Where(a=>a.Problem==null)
                .OrderBy(a=>paths[i].Count(id=>id==a.Id)).ThenByDescending(a=>a.Priority).FirstOrDefault();
            if(choice==null){skipped[i]++;continue;}
            // Constitutional changes are signed by the outgoing charter.
            int author=n.Seat.Number;
            double cash=n.Treasury;
            var before=n.Seat.Accounts.ToArray();
            if(sim.DecideSeat(i,choice.Id) is {} issue)
                throw new InvalidDataException($"{n.Seat.Number} day {sim.Day} rejected {choice.Id} · {issue}");
            if(n.Seat.Log.LastOrDefault(l=>l.Decision!=null)?.Decision is not {} receipt || receipt.Fee!=choice.Gold || receipt.Government!=author ||
                n.Seat.Acted!=sim.Day || Math.Abs(n.Treasury-cash-receipt.NetGold)>.0001 || n.Treasury<0)
                throw new InvalidDataException($"Bad receipt for {author} action {choice.Id} at {n.Seat.Number} day {sim.Day} · fee {choice.Gold}, delta {n.Treasury-cash}, acted {n.Seat.Acted}, receipt {n.Seat.Log.LastOrDefault(l=>l.Decision!=null)?.Decision}.");
            paths[i].Add(choice.Id);
            fees[i]+=choice.Gold;
            foreach(var entry in before.Except(n.Seat.Accounts).Concat(n.Seat.Accounts.Except(before)))changes[i].Add(entry.Key);
        }
        for(int j=0;j<rules.TickRate*rules.SecondsPerDay;j++)sim.Advance();
        if(sim.Day!=d+2)throw new InvalidDataException("Missed a day.");
        if((d+1)%3==0 || d+1==days)
        {
            var copy=Simulation.Load(rules,sim.Save());
            foreach(var n in sim.State.Nations.Take(group.Length))
            {
                var after=copy.State.Nations[n.Id];
                if(n.Treasury!=after.Treasury || !n.Seat.Log.SequenceEqual(after.Seat.Log) ||
                    n.Seat.Number!=after.Seat.Number || n.Seat.Acted!=after.Seat.Acted ||
                    !n.Seat.Accounts.SequenceEqual(after.Seat.Accounts))
                    throw new InvalidDataException($"Changed account for {n.Seat.Number} day {sim.Day}.");
            }
            sim=copy;
        }
    }
    for(int i=0;i<group.Length;i++)
    {
        if(paths[i].Count+skipped[i]+automatic[i]!=days)throw new InvalidDataException("Lost decision day.");
        Console.WriteLine(JsonSerializer.Serialize(new {Number=group[i].Value.CatalogueNumber,Seed=seed,Age=age,
            Played=paths[i].Count,DistinctIds=paths[i].Distinct().Count(),Fees=fees[i],Automated=automatic[i],
            Waiting=skipped[i],CrisisDays=crises[i],LaterClear=cleared[i],
            Choices=string.Join(" ",paths[i]),ChangedAccounts=string.Join(" ",changes[i]),
            Map=world.Geography.ToString(),Size=size.ToString(),PortDay=portDay[i],VesselDay=vesselDay[i],LegalIds=offers[i].Count,
            FrequentBlocks=string.Join(" / ",blocks[i].OrderByDescending(p=>p.Value).ThenBy(p=>p.Key,StringComparer.Ordinal)
                .Take(3).Select(p=>$"{p.Value} days · {p.Key}"))}));
    }
}
'@
Invoke-SeatPreviewCheck -Source $source -Versions $Build -Run {
    param($sdk,$hosts,$directory)
    $rows=@(& $sdk $hosts[$Build] $directory $Days $Age ($targets -join ',') ([int]$Hostile.IsPresent) ([int]$IslandRealms.IsPresent) ([int]$ReportAccess.IsPresent) $Size)
    if($LASTEXITCODE -or $rows.Count -ne @($targets).Count){throw 'Incomplete decision exercise.'}
    $choices=@($rows | ForEach-Object {$_|ConvertFrom-Json})
    if(Compare-Object -ReferenceObject @($targets) -DifferenceObject @($choices.Number)){
        throw 'Mismatched government roster.'
    }
    if($ReportAccess){$choices}
    else {$choices|Select-Object * -ExcludeProperty Map,Size,PortDay,VesselDay,LegalIds,FrequentBlocks}
}
