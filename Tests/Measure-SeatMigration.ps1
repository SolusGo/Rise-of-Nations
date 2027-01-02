# Pipe generated saves between two isolated copies of the actual game assemblies.
# Each writer uses its own roster. Avoid collecting the whole archive in memory.
[CmdletBinding()]
param(
    [ValidateSet('0.15.6','0.16.0','0.16.9','0.17.0','0.17.1','0.17.2','0.17.3','0.17.4','0.17.5','0.17.6','0.17.7','0.17.8','0.17.9','0.17.10','0.17.11','0.17.12','0.17.13','0.17.14','0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0','0.18.1','0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19')][string]$From='0.15.6',
    [ValidateSet('0.17.4','0.17.5','0.17.6','0.17.7','0.17.8','0.17.9','0.17.10','0.17.11','0.17.12','0.17.13','0.17.14','0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0','0.18.1','0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20')][string]$To='0.18.0',
    # One evenly spaced set of 20 offices for longer pre- and post-upgrade runs.
    [switch]$Sample,
    [ValidateRange(0,96)][int]$SourceDays=0,
    [ValidateRange(1,96)][int]$TargetDays=1
)
$ErrorActionPreference='Stop'
if([version]$From -ge [version]$To){throw 'Choose a newer target build.'}
. "$PSScriptRoot/SeatPreviewHost.ps1"
$source=@'
using System.Text;
using System.Text.Json;
using Sovereign.Core;
var rules=Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),File.ReadAllText(Path.Combine(args[0],"nations.json")));
bool legacy=args[2]=="0.15.6";
bool sample=args[3]=="1";
int total=sample?20:legacy?144:765,passes=legacy && !sample?4:1;
int days=int.Parse(args[4]);
void AdvanceDays(Simulation game,int length)
{
    int start=game.Day;
    int ticks=checked((int)(game.Rules.SecondsPerDay*game.Rules.TickRate)*length);
    for(int step=0;step<ticks;step++)game.Advance();
    if(game.Day!=start+length)throw new InvalidDataException("Campaign clock stalled.");
}
// Compare named effects because different builds can extend the enum. Balance
// changes across releases are reported separately from drift on a same-build reload.
Dictionary<string,float>[] Effects(Simulation game,int count)=>game.State.Nations.Take(count)
    .Select(n=>Enum.GetValues<NationEffect>().ToDictionary(e=>e.ToString(),e=>{
        float value=game.Policy(n.Id).Adjustment(e);
        if(!float.IsFinite(value))throw new InvalidDataException($"Invalid {e} for nation {n.Id}");
        return value;
    })).ToArray();
string Encode(string s)=>Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
string Decode(string s)=>Encoding.UTF8.GetString(Convert.FromBase64String(s));
string Identity(Simulation sim,int count)=>JsonSerializer.Serialize(sim.State.Nations.Take(count).Select(n=>{
    var profile=n.Profile!;
    return new {profile.Name,Code=(int)profile.Government,Key=profile.Government.ToString(),
        Traits=profile.Traits.Select(t=>new{Code=(int)t,Key=t.ToString()})};
}));
if(args[1]=="write")
{
    var roster=rules.Nations.Governments.OrderBy(x=>(int)x.Key).ToArray();
    if(sample && roster.Length>=total)
        roster=Enumerable.Range(0,total).Select(i=>roster[i*(roster.Length-1)/(total-1)]).ToArray();
    if(roster.Length!=total)throw new InvalidDataException($"Expected {total} offices, found {roster.Length}");
    for(int pass=0;pass<passes;pass++)
    for(int first=0;first<total;first+=20)
    {
        int count=Math.Min(20,total-first),seed=14208+first+pass*total;
        var profiles=rules.Nations.CampaignProfiles(count,seed);
        for(int i=0;i<count;i++)
        {
            var (key,rule)=roster[first+i];
            // The old charter lists hold six to eight traits. Wrap the last
            // pair for shorter lists so every selection has two distinct slots.
            var traits=rule.Traits.Concat(rule.Traits).Skip(pass*2).Take(2).ToArray();
            if(traits.Length!=2)throw new InvalidDataException($"Missing pair {key}, pass {pass}");
            profiles[i]=profiles[i] with {Government=key,Traits=traits};
        }
        var sim=Simulation.New(rules,seed,profiles,new WorldSettings(MapSize.Huge,count));
        AdvanceDays(sim,days);
        Console.WriteLine(count+" "+Encode(Identity(sim,count))+" "+
            Encode(JsonSerializer.Serialize(Effects(sim,count)))+" "+Encode(sim.Save()));
    }
    return;
}
int worlds=0,countries=0,comparisons=0,adjusted=0,nonzero=0,reloads=0;
var differences=new SortedSet<string>();
var ids=new HashSet<Government>();
var traitsSeen=new HashSet<NationTrait>();
while(Console.ReadLine() is {} row)
{
    var columns=row.Split(' ');
    if(columns.Length!=4)throw new InvalidDataException("Truncated source archive.");
    int count=int.Parse(columns[0]);
    string expected=Decode(columns[1]);
    var original=JsonSerializer.Deserialize<Dictionary<string,float>[]>(Decode(columns[2]));
    if(original?.Length!=count)throw new InvalidDataException("Missing source effects.");
    var g=Simulation.Load(rules,Decode(columns[3]));
    void Check(Simulation world)
    {
        if(expected!=Identity(world,count))throw new InvalidDataException($"Identity changed in world {worlds}.");
        foreach(var n in world.State.Nations.Take(count))
        {
            var profile=n.Profile!;
            ids.Add(profile.Government);
            foreach(var t in profile.Traits)
            {
                if(!rules.Nations.Traits.ContainsKey(t))throw new InvalidDataException($"Missing {t}.");
                traitsSeen.Add(t);
            }
            if(world.Policy(n.Id).Government.Name!=rules.Nations.Governments[profile.Government].Name)
                throw new InvalidDataException($"Wrong policy in world {worlds}.");
        }
    }
    Check(g);
    var imported=Effects(g,count);
    for(int i=0;i<count;i++)
    foreach(var (effect,value) in original[i])
    {
        comparisons++;
        if(value!=0)nonzero++;
        if(!imported[i].TryGetValue(effect,out var now))throw new InvalidDataException($"Lost {effect}");
        if(Math.Abs(value-now)>0.00001f)
        {
            adjusted++;
            differences.Add(effect);
            if(adjusted<=12)
            {
                var profile=g.State.Nations[i].Profile!;
                Console.WriteLine($"World {worlds+1}, {profile.Government}, {string.Join(", ",profile.Traits.Select(t=>t.ToString()))} · {effect} {value:R} to {now:R}");
            }
        }
    }
    for(int left=days;left>0;left-=6)
    {
        AdvanceDays(g,Math.Min(left,6));
        var expectedEffects=JsonSerializer.Serialize(Effects(g,count));
        g=Simulation.Load(rules,g.Save());
        Check(g);
        if(JsonSerializer.Serialize(Effects(g,count))!=expectedEffects)
            throw new InvalidDataException($"Modifier drift in world {worlds} after day {g.Day}.");
        reloads++;
    }
    worlds++;countries+=count;
}
if(ids.Count!=total || countries!=total*passes || legacy && !sample && traitsSeen.Count!=584 || nonzero==0)
    throw new InvalidDataException($"Incomplete archive {worlds} worlds, {ids.Count} governments, {countries} countries, {traitsSeen.Count} traits.");
Console.WriteLine($"Upgrade passed in {worlds} world{(worlds==1?"":"s")} for {ids.Count} governments, {countries} countries, {traitsSeen.Count} distinct traits, {days} day{(days==1?"":"s")} and {reloads} reloads.");
Console.WriteLine($"{comparisons} named adjustments, {nonzero} nonzero at source, {adjusted} changed across versions. {string.Join(", ",differences)}");
'@
Invoke-SeatPreviewCheck -Source $source -Versions @($From,$To) -Run {
    param($sdk,$hosts,$directory,$rulesByVersion)
    $old=$hosts[$From]
    $new=$hosts[$To]
    $subset=[int]$Sample.IsPresent
    & $sdk $old $rulesByVersion[$From] write $From $subset $SourceDays | & $sdk $new $rulesByVersion[$To] read $From $subset $TargetDays
    if($LASTEXITCODE){throw "Failed to verify $From on $To"}
}
