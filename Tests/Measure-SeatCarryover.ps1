# Run in PowerShell 7. Generate synthetic worlds in the old assembly and
# give the new assembly only their in-memory snapshots, never a player's files.
[CmdletBinding()]
param(
    [ValidateSet('0.17.0','0.17.1','0.17.2','0.17.3','0.17.4','0.17.5','0.17.6','0.17.7','0.17.8','0.17.9','0.17.10','0.17.11','0.17.12','0.17.13','0.17.14','0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0','0.18.1','0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19')][string]$From='0.17.2',
    [ValidateSet('0.17.3','0.17.4','0.17.5','0.17.6','0.17.7','0.17.8','0.17.9','0.17.10','0.17.11','0.17.12','0.17.13','0.17.14','0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0','0.18.1','0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20')][string]$To='0.17.3'
)
$ErrorActionPreference='Stop'
if([version]$From -ge [version]$To){throw 'Choose a newer target build.'}
. "$PSScriptRoot/SeatPreviewHost.ps1"
$source=@'
using System.Text;
using System.Text.Json;
using Sovereign.Core;

var rules=Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),File.ReadAllText(Path.Combine(args[0],"nations.json")));
static void Day(Simulation sim)
{
    int before=sim.Day;
    for(int step=0;step<sim.Rules.SecondsPerDay*sim.Rules.TickRate;step++)sim.Advance();
    if(sim.Day!=before+1)throw new InvalidOperationException("Failed to advance exactly one day.");
}
static string Snapshot(Simulation sim)
{
    var n=sim.State.Nations[0];var s=n.Seat;
    return JsonSerializer.Serialize(new {sim.Day,s.Number,s.Acted,s.Accounts,s.Honours,s.Trust,n.Stock,n.Treasury});
}
static string Encode(string value)=>Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
static string Decode(string? value)=>Encoding.UTF8.GetString(Convert.FromBase64String(value??throw new InvalidDataException("Missing carryover data.")));

foreach(int number in new[]{191,192,193,194})
{
    if(args[1]=="write")
    {
        var profiles=rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with{Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key,Traits=[]};
        var g=Simulation.New(rules,42,profiles,new WorldSettings());
        var n=g.State.Nations[0];var s=n.Seat;
        n.Stock[(int)Resource.Gold]=500;
        foreach(var p in g.State.Citizens.Values.Where(x=>x.Nation==0))p.Wealth=20;
        void Act(string action)
        {
            if(g.DecideSeat(0,action) is {} issue)throw new InvalidOperationException($"{number} {action} · {issue}");
        }
        switch(number)
        {
            case 191:
                Act(g.SeatOptions(0).Choices.First(x=>x.Id.StartsWith("site-") && x.Problem==null).Id);
                for(int i=0;i<4 && s.Read("jury")<s.Read("threshold");i++){Day(g);Act("blueprint");}
                Day(g);Act("bid1");break;
            case 192:
                Act("chassis");Day(g);Act("assemble");Day(g);Act("order1");break;
            case 193:
                Act("pattern");Day(g);n.Stock[(int)Resource.Textiles]=4;Act("sew");break;
            case 194:
                Act("houses");Day(g);Act("voyage");break;
        }
        Console.WriteLine(Encode(Snapshot(g)));
        Console.WriteLine(Encode(g.Save()));
    }
    else
    {
        var expected=Decode(Console.ReadLine());
        var g=Simulation.Load(rules,Decode(Console.ReadLine()));
        var s=g.State.Nations[0].Seat;
        if(s.Number!=number || Snapshot(g)!=expected)throw new InvalidDataException("Changed legacy balance or decision for "+number);
        if(!(number switch
        {
            191=>s.Read("days")>0 && s.Read("plan")==1,
            192=>s.Read("parts")>0 && s.Read("order")==1 && s.Read("circuit")==0,
            193=>s.Read("rack")==2 && s.Read("unveil")==0 && s.Read("preview")==0,
            _=>s.Read("caravan")>0 && s.Read("investment")==1 && s.Read("fair")==0
        }))throw new InvalidDataException("Unrecognised inherited obligation for "+number);
        string saved=g.Save();
        if(g.DecideSeat(0,number switch {191=>"bid1",192=>"order1",193=>"sew",_=>"voyage"})==null || saved!=g.Save())throw new InvalidDataException("Replayed a spent decision.");
        Day(g);
        if(number==193 && (g.DecideSeat(0,"sell")!=null || s.Read("sold")!=1 || s.Read("rack")!=1))
            throw new InvalidDataException("Lost existing garment stock.");
        var copy=Simulation.Load(rules,g.Save());
        if(Snapshot(g)!=Snapshot(copy))throw new InvalidDataException("Re-save diverged for "+number);
        Console.WriteLine($"Verified {number} · day {g.Day}, paid order, stock, next dawn and new save.");
    }
}
'@
Invoke-SeatPreviewCheck -Source $source -Versions @($From,$To) -Run {
    param($sdk,$hosts,$directory,$rulesByVersion)
    $old=$hosts[$From]
    $new=$hosts[$To]
    $data=@(& $sdk $old $rulesByVersion[$From] write)
    if ($LASTEXITCODE -or $data.Count -ne 8){throw "Cannot generate four legacy snapshots on $From"}
    $data | & $sdk $new $rulesByVersion[$To] read
    if ($LASTEXITCODE){throw "Could not verify $From on $To"}
    "Verified $From to $To"
}
