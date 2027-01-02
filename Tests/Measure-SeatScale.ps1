# Compare identical opening checkpoints from the pre-expansion release.
# Each runner owns its managed heap. All checkpoints live inside the probe.
[CmdletBinding()]
param(
    [ValidateRange(3,24)][int]$Days=6,
    [ValidateRange(1,8)][int]$Pairs=1,
    [switch]$SmallTowns,
    [ValidateSet('0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0','0.18.1','0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20')][string]$Build='0.18.0'
)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/SeatPreviewHost.ps1"
$source=@'
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Sovereign.Core;

int days=int.Parse(args[2]);
int run=int.Parse(args[3]);
string build=args[1];
var content=File.ReadAllText(Path.Combine(args[0],"balance.json"));
var catalogue=File.ReadAllText(Path.Combine(args[0],"nations.json"));
bool small=args[5]=="small";
int[] sizes=small?[5,50,113]:[5,50,113,500,1000,2000,5000];
if(run%2==0)Array.Reverse(sizes);
foreach(int size in sizes)
{
    int nations=size<=113?1:20;
    var rules=Balance.Read(content,catalogue);
    rules.StartingCitizens=size/nations;
    rules.StartingStock[Resource.Food]=84*rules.StartingCitizens/5f;
    rules.Buildings[BuildingKind.TownHall].Housing=rules.StartingCitizens+4;
    var checkpoint=Path.Combine(args[4],$"opening-{size}.json");
    if(run==0)
    {
        var start=Simulation.New(rules,2412,world:new WorldSettings(nations==1?MapSize.Standard:MapSize.Huge,nations,
            LocalStores:true,Seasons:true,Diplomacy:true,Food:new FoodSettings(),Ages:new AgesSettings(),LivingPopulation:true),
            allComputer:true);
        if(start.State.Citizens.Count!=size)throw new InvalidDataException($"Bad founding population for {size}.");
        using var writer=new StreamWriter(File.Open(checkpoint,FileMode.CreateNew,FileAccess.Write));
        writer.Write(start.Save());
        continue;
    }
    string saved=File.ReadAllText(checkpoint);
    int ticks=checked((int)(rules.SecondsPerDay*rules.TickRate));
    // Small worlds can finish before the runtime has promoted the hot
    // methods. Exercise the same opening several times on fresh copies.
    for(int pass=0;pass<(small?10:1);pass++)
    {
        var warm=Simulation.Load(rules,saved);
        int steps=small?ticks*days:ticks;
        for(int i=0;i<steps;i++)warm.Advance();
    }
    var sim=Simulation.Load(rules,saved);
    if(sim.State.Citizens.Count!=size || sim.State.Nations.Count!=nations || sim.Tick!=0)
        throw new InvalidDataException($"Population or clock changed on load for {size}.");
    var ordinary=new List<double>(days*ticks);
    var dawn=new List<double>(days);
    GC.Collect();
    GC.WaitForPendingFinalizers();
    long allocated=GC.GetAllocatedBytesForCurrentThread();
    long startTime=Stopwatch.GetTimestamp();
    for(int i=0;i<days*ticks;i++)
    {
        int day=sim.Day;
        long at=Stopwatch.GetTimestamp();
        sim.Advance();
        double ms=Stopwatch.GetElapsedTime(at).TotalMilliseconds;
        (sim.Day==day?ordinary:dawn).Add(ms);
    }
    double duration=Stopwatch.GetElapsedTime(startTime).TotalMilliseconds;
    long bytes=GC.GetAllocatedBytesForCurrentThread()-allocated;
    if(dawn.Count!=days || sim.Tick!=ticks*days || sim.TickInProgress)
        throw new InvalidDataException("Incomplete daily sample.");
    dawn.Sort();
    ordinary.Sort();
    double median=(dawn[(days-1)/2]+dawn[days/2])/2;
    string end=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sim.Save())));
    Console.WriteLine(JsonSerializer.Serialize(new {
        Build=build,Run=run,Nations=nations,Residents=size,FinalResidents=sim.State.Citizens.Count,Days=days,Ticks=sim.Tick,
        MeanTickMs=Math.Round(duration/sim.Tick,4),OrdinaryP95Ms=Math.Round(ordinary[(int)Math.Ceiling(ordinary.Count*.95)-1],4),
        DawnMedianMs=Math.Round(median,4),DawnWorstMs=Math.Round(dawn[^1],4),
        AllocatedMiB=Math.Round(bytes/1048576d,3),State=end}));
}
'@
$previous = if($Build -eq '0.18.20'){'0.18.19'}elseif($Build -eq '0.18.19'){'0.18.18'}elseif($Build -eq '0.18.18'){'0.18.17'}elseif($Build -eq '0.18.17'){'0.18.16'}elseif($Build -eq '0.18.16'){'0.18.15'}elseif($Build -eq '0.18.15'){'0.18.14'}elseif($Build -eq '0.18.14'){'0.18.13'}elseif($Build -eq '0.18.13'){'0.18.12'}elseif($Build -eq '0.18.12'){'0.18.11'}elseif($Build -eq '0.18.11'){'0.18.10'}elseif($Build -eq '0.18.10'){'0.18.9'}elseif($Build -eq '0.18.9'){'0.18.8'}elseif($Build -eq '0.18.8'){'0.18.7'}elseif($Build -eq '0.18.7'){'0.18.6'}elseif($Build -eq '0.18.6'){'0.18.5'}elseif($Build -eq '0.18.5'){'0.18.4'}elseif($Build -eq '0.18.4'){'0.18.3'}elseif($Build -eq '0.18.3'){'0.18.2'}elseif($Build -eq '0.18.2'){'0.18.1'}elseif($Build -eq '0.18.1'){'0.18.0'}elseif($Build -eq '0.18.0'){'0.17.23'}else{'0.17.' + (([version]$Build).Build - 1)}
$versions=@('0.15.6',$previous,$Build)
Invoke-SeatPreviewCheck -Source $source -Versions $versions -Run {
    param($sdk,$hosts,$directory,$rulesByVersion)
    $folder=$env:TEMP
    $mode=if($SmallTowns){'small'}else{'all'}
    $expected=if($SmallTowns){3}else{7}
    & $sdk $hosts['0.15.6'] $rulesByVersion['0.15.6'] '0.15.6' $Days 0 $folder $mode
    if($LASTEXITCODE){throw 'Could not prepare the comparison worlds.'}
    $hashes=@{}
    for($run=1;$run -le 2*$Pairs;$run++){
        $order=if($run%2){$versions}else{$versions[2..0]}
        foreach($version in $order){
            $lines=@(& $sdk $hosts[$version] $rulesByVersion[$version] $version $Days $run $folder $mode)
            if($LASTEXITCODE -or $lines.Count -ne $expected){throw "Incomplete scale results for $version run $run"}
            foreach($line in $lines){
                $sample=$line|ConvertFrom-Json
                $key="$version/$($sample.Residents)"
                if($hashes.ContainsKey($key) -and $hashes[$key] -cne $sample.State){throw "World diverged in $key"}
                $hashes[$key]=$sample.State
                $sample
            }
        }
    }
}
