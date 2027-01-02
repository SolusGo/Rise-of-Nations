# Exercise the installed library in a temporary home. Never open player data.
[CmdletBinding()]
param([ValidateSet('0.17.4','0.17.5','0.17.6','0.17.7','0.17.8','0.17.9','0.17.10','0.17.11','0.17.12','0.17.13','0.17.14','0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0','0.18.1','0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20')][string]$Build='0.17.4')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/SeatPreviewHost.ps1"
$source=@'
using System.Text.Json;
using Sovereign.Core;

var rules=Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),File.ReadAllText(Path.Combine(args[0],"nations.json")));
var catalog=rules.Nations;
string local=Path.Combine(args[1],"Local"),roaming=Path.Combine(args[1],"Roaming");
string home=Path.Combine(local,"SOVEREIGN");
string PathFor(string root)=>Path.Combine(root,"Godot","app_userdata","SOVEREIGN","nation-presets.json");
string Dev(string version)=>PathFor(Path.Combine(home,"SeatOfPower-"+version));
void Check(bool value,string reason){if(!value)throw new InvalidDataException(reason);}
void Reject(Action action)
{
    try{action();}catch(InvalidDataException){return;}
    throw new InvalidOperationException("Expected rejection.");
}
NationLibrary Open(string path)
{
    var shelf=new NationLibrary(path,catalog,local,roaming);
    shelf.Load();
    return shelf;
}
void Seed(string file,params NationPreset[] entries)
{
    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
    File.WriteAllText(file,JsonSerializer.Serialize(new{Version=1,Presets=entries},Balance.Json));
}
var template=catalog.Defaults.First() with {Traits=[],Name="Aster",FlagPng=Convert.FromBase64String(
    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=")};
var a=new NationPreset(Guid.NewGuid(),template);
var b=new NationPreset(Guid.NewGuid(),template with{Name="Beryl"});
var c=new NationPreset(Guid.NewGuid(),template with{Name="aster",Motto="Another nation"});
Seed(PathFor(roaming),a);
Seed(Dev("0161"),b,a);
Seed(Dev("0164"),c);
string old=File.ReadAllText(Dev("0161"));
string shared=Path.Combine(home,"Shared","nation-presets.json");
var test=Open(Path.Combine(Path.GetDirectoryName(Dev("0174"))!,"nation-presets-smoke-1.json"));
Check(!test.Shared && !File.Exists(shared),"Smoke test redirected.");
Check(!Open(PathFor(Path.Combine(args[1],"Unrelated"))).Shared,"Foreign directory redirected.");
var one=Open(Dev("0174"));
Check(one.Shared && one.Items.Count==3 && one.Items.Select(x=>x.Profile.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()==3,
    "Merge, duplicate handling or name conflict failed.");
Check(one.Items.All(x=>x.Profile.FlagPng!.SequenceEqual(template.FlagPng!)),"Lost an embedded flag.");
string initial=File.ReadAllText(shared);
var two=Open(Dev("0175"));
Check(initial==File.ReadAllText(shared),"A repeated import rewrote the library.");
var d=one.Save(null,template with{Name="Dawn"});
two.Save(null,template with{Name="Elm"});
Check(two.Items.Count==5 && two.Items.Any(p=>p.Id==d),"A concurrent addition was lost.");
one.Save(a.Id,template with{Motto="Changed"});
Reject(()=>two.Remove(a.Id));
Reject(()=>two.Save(a.Id,template));
Reject(()=>one.Save(null,template with{Name="elm"}));
two.Load();
two.Remove(b.Id);
var next=Open(Dev("0176"));
Check(next.Items.Count==4 && next.Items.All(p=>p.Id!=b.Id) && next.Items.Single(p=>p.Id==a.Id).Profile.Motto=="Changed",
    "A deleted or edited preset reverted on launch.");
Check(old==File.ReadAllText(Dev("0161")),"Legacy library was modified.");
Seed(Dev("0161"),b with{Profile=b.Profile with{Motto="Older build edit"}},a with{Profile=template with{Motto="Different edit"}});
next.Load();
Check(next.Items.Count==6 && next.Items.Select(p=>p.Id).Distinct().Count()==6 &&
    next.Items.Single(p=>p.Id==a.Id).Profile.Motto=="Changed","Older build edit displaced a shared preset.");
Seed(Dev("0168"),new NationPreset(Guid.Empty,template));
var good=Open(PathFor(roaming));
Check(good.Shared && good.SkippedLibraries==1 && good.Items.Count==6,"A damaged source hid the healthy nations.");
File.WriteAllText(shared,"{");
Reject(()=>good.Load());
Reject(()=>one.Save(null,template with{Name="Frost"}));
Check(File.ReadAllText(shared)=="{","Corrupt shared data was overwritten.");
Check(!Directory.EnumerateDirectories(args[1],"campaigns",SearchOption.AllDirectories).Any(),"Touched a campaign directory.");
Console.WriteLine("Shared nations passed. Flags, conflicts, edits, deletions, isolated tests and damaged files verified.");
'@
Invoke-SeatPreviewCheck -Source $source -Versions $Build -Run {
    param($sdk,$hosts,$directory)
    $runner=$hosts[$Build]
    & $sdk $runner $directory (Split-Path -Parent $runner)
    if ($LASTEXITCODE){throw 'Shared nation tests failed'}
}
