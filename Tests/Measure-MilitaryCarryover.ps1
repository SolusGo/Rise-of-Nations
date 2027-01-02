# Compare both builds after loading exactly the same legacy soldiers.
# SeatPreviewHost reads the shipped DLL and rules in a disposable directory.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/SeatPreviewHost.ps1"
$source=@'
using System.Text;
using Sovereign.Core;

var rules = Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),
    File.ReadAllText(Path.Combine(args[0],"nations.json")));
static string Encode(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
static string Read() => Encoding.UTF8.GetString(Convert.FromBase64String(Console.ReadLine()!));
var roles = Enum.GetValues<UnitKind>();
foreach (int age in new[]{0,3,9,16})
{
    string save;
    if (args[1]=="write")
    {
        var profiles = rules.Nations.CampaignProfiles(3,42);
        profiles[0] = profiles[0] with { Government=Government.Monarchy, Traits=[] };
        profiles[1] = profiles[1] with { Government=Government.Directorate, Traits=[] };
        var old = Simulation.New(rules,42,profiles,new WorldSettings(Ages:age==0 ? null : new AgesSettings(Start:age)));
        foreach(var n in old.State.Nations) n.Computer=false;
        var recruits = old.State.Citizens.Values.Where(c=>c.Adult).Take(roles.Length).ToArray();
        for (int i=0; i<roles.Length; i++)
        {
            var c = recruits[i];
            c.Unit = roles[i];
            c.Health = rules.Units[roles[i]].Health;
            c.Activity = Activity.Guarding;
            c.Order = Order.Hold;
            if (roles[i]==UnitKind.Infantry)
            {
                if (age>=9) c.Kit = new() { Equipped="plated-armour" };
                c.Experience = 90;
            }
            if (roles[i]==UnitKind.Scout) c.Field = new() { Horse=100 };
        }
        save=old.Save();
        Console.WriteLine(Encode(save));
    }
    else save=Read();
    var s = Simulation.Load(rules,save);
    var troops = s.State.Citizens.Values.Where(c=>c.Unit!=null).ToArray();
    if (s.State.Version!=31 || s.CurrentAge(0)!=age ||
        s.State.Nations[0].Profile!.Government!=Government.Monarchy ||
        s.State.Nations[1].Profile!.Government!=Government.Directorate ||
        roles.Any(role=>!troops.Any(c=>c.Unit==role)) ||
        !troops.Any(c=>c.Unit==UnitKind.Infantry && c.Experience==90 && c.Kit?.Equipped==(age>=9 ? "plated-armour" : null)) ||
        !troops.Any(c=>c.Unit==UnitKind.Scout && c.Field?.Horse==100))
        throw new InvalidDataException($"Military state did not survive load for age {age}.");
    for(int i=0; i<2; i++)
    {
        string snapshot = s.Save();
        if (args[1]=="write") Console.WriteLine(Encode(snapshot));
        else if (snapshot!=Read()) throw new InvalidDataException($"Save mismatch for age {age}, step {i}.");
        if (i==0)
        {
            s=Simulation.Load(rules,snapshot);
            for (int t=0; t<rules.TickRate*5; t++) s.Advance();
        }
    }
    if (args[1]!="write") Console.WriteLine($"Age {age} passed, all roles, equipment, experience, mount and five seconds of replay.");
}
'@
Invoke-SeatPreviewCheck -Source $source -Versions @('0.18.17','0.18.18') -Run {
    param($sdk,$hosts,$directory,$rulesByVersion)
    $data=@(& $sdk $hosts['0.18.17'] $rulesByVersion['0.18.17'] write)
    if ($LASTEXITCODE -or $data.Count -ne 12){throw "Could not generate four 0.18.17 armies"}
    $data | & $sdk $hosts['0.18.18'] $rulesByVersion['0.18.18'] read
    if ($LASTEXITCODE){throw "Military carryover failed"}
}
