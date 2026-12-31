# Use one representative per category or every charter in catalogue order.
# Keep normal resources, cabinet appointments and budget decisions in both modes.
[CmdletBinding()]
param(
    [ValidateSet('0.17.7','0.17.8','0.17.9','0.17.10','0.17.11','0.17.12','0.17.13','0.17.14','0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0')][string]$Build='0.18.0',
    [ValidateRange(1,8)][int]$Years=4,
    [switch]$Timeless,
    [switch]$Survey,
    [switch]$AllGovernments,
    [switch]$Terms,
    [ValidateRange(1,765)][int[]]$FollowUp=@()
)
$ErrorActionPreference='Stop'
if($Terms -and [version]$Build -lt [version]'0.17.14'){throw 'Term outcomes require 0.17.14 or later.'}
if($FollowUp.Count -and (!$Survey -or $Years -lt 2 -or @($FollowUp | Sort-Object -Unique).Count -ne $FollowUp.Count)){
    throw 'Follow-up needs a survey, at least two years and unique catalogue numbers.'
}
if($Survey -and (!$Timeless -or !$AllGovernments -or ($Years -ne 1 -and !$FollowUp.Count))){
    throw 'Use -Timeless -AllGovernments -Years 1 -Survey or supply -FollowUp for a longer sample.'
}
. "$PSScriptRoot/SeatPreviewHost.ps1"
$source=@'
using System.Text.Json;
using Sovereign.Core;
var rules=Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),File.ReadAllText(Path.Combine(args[0],"nations.json")));
int years=int.Parse(args[1]);
var catalogue=rules.Nations.Governments.OrderBy(p=>p.Value.CatalogueNumber).ToArray();
if(!catalogue.Select(p=>p.Value.CatalogueNumber).SequenceEqual(Enumerable.Range(1,765)))
    throw new InvalidOperationException("The catalogue is incomplete.");
var representatives=catalogue.GroupBy(p=>SeatPlatform.For(p.Value.CatalogueNumber).Name).Select(g=>g.First()).ToArray();
if(representatives.Length!=35)throw new InvalidOperationException("A platform is missing.");
var countries=args[2]=="765" ? catalogue : representatives;
var noteKey=typeof(MonetaryAccount).GetProperty("Notes");
// Keep this host usable with older assemblies. Compare term IDs and all
// counters before and after loading each seasonal checkpoint.
bool terms=args[5]=="1";
var account=typeof(SeatTerm).GetProperty("Outcomes");
if(terms && account==null)throw new InvalidDataException("Missing term outcomes.");
IEnumerable<SeatTerm> Terms(Nation n)
{
    foreach(var old in n.Ministry.History)yield return old;
    if(n.Ministry.Current is {} current)yield return current;
}
object[]? Records(Nation n)=>terms ? Terms(n).Select(t=>(object)new {t.Citizen,t.Term,t.Day,t.End,Report=account!.GetValue(t)}).ToArray():null;
long Amount(Nation n,string key)
{
    var fund=noteKey?.GetValue(n.Money);
    return fund==null?0:Convert.ToInt64(fund.GetType().GetProperty(key)!.GetValue(fund));
}
string Results(Simulation g)=>JsonSerializer.Serialize(g.State.Nations.Select(n=>new
{
    Terms=Records(n),n.Seat.Number,n.Seat.Programme,n.Seat.NextProgramme,n.Seat.Statutes,n.Seat.Office,n.Seat.Trust,n.Treasury,n.MissedPay,Notes=noteKey?.GetValue(n.Money)
}));
// Timeless starts in the six-start survey use national stores, these
// category boundaries and one checkpoint after each six-day season.
bool survey=args[4]=="1";
var follow=args.Skip(6).SelectMany(s=>s.Split(',',StringSplitOptions.RemoveEmptyEntries)).Select(int.Parse).ToHashSet();
var groups=new List<(int First,int Count,int Seed)>();
if(survey)
{
    groups.AddRange([(1,3,17060),(4,14,16700),(18,18,16800),(36,20,16820),(56,11,16900),
        (67,14,16920),(81,20,17000),(101,20,17020),(121,15,17100),(136,15,17120),
        (151,15,17140),(166,13,17160),(179,12,17180)]);
    for(int start=191;start<=765;start+=20)
        groups.Add((start,Math.Min(20,766-start),17200+start-191));
}
else
    for(int start=0;start<countries.Length;start+=20)
        groups.Add((start+1,Math.Min(20,countries.Length-start),77700+countries[start].Value.CatalogueNumber));
foreach(var (first,count,seed) in groups)
{
    // Retain all neighbours, their positions and the original seed even
    // when the report requests a single government from this world.
    if(follow.Count>0 && !follow.Any(id=>first<=id && id<first+count))continue;
    var chunk=countries.AsSpan(first-1,count);
    var profiles=rules.Nations.CampaignProfiles(count,seed,false);
    for(int i=0;i<count;i++)
    {
        var gov=chunk[i];
        var traits=new List<NationTrait>();
        foreach(var t in gov.Value.SignatureTraits)
            if(traits.Count<4 && traits.All(x=>rules.Nations.Compatible(t,x)))traits.Add(t);
        profiles[i]=profiles[i] with{Government=gov.Key,Traits=traits.ToArray()};
    }
    var g=Simulation.New(rules,seed,profiles,new WorldSettings(MapSize.Huge,count,Diplomacy:true,
        Ages:args[3]=="1"?null:new AgesSettings(Start:5),Food:new FoodSettings(),Seasons:true,LivingPopulation:true,
        LocalStores:!survey,CharterVictories:true,RoyalLegacy:true),true);
    int[] yearOne=new int[count],paidAgain=new int[count];
    bool[] shortAtDawn=new bool[count];
    int[] projectDays=new int[count],firstProject=new int[count],begun=new int[count],kept=new int[count],laws=new int[count],missed=new int[count],gaps=new int[count],
        last=new int[count],won=new int[count],settled=new int[count],active=new int[count];
    double[] shortfall=new double[count],upkeep=new double[count];
    int[] lastAction=new int[count],actions=new int[count],latestMiss=new int[count],longest=new int[count],run=new int[count];
    for(int day=1;day<=years*24;day++)
    {
        while(g.Day==day)g.Advance();
        if(g.Day!=day+1)throw new InvalidOperationException("Missed an observation.");
        foreach(var n in g.State.Nations.Take(count))
        {
            int i=n.Id;
            if(!double.IsFinite(n.Treasury) || n.Treasury<0)throw new InvalidOperationException($"Invalid funds at {seed}, day {day}, country {i}.");
            if(n.Seat.Project is {Active:true}){if(projectDays[i]++==0)firstProject[i]=day;}
            if(n.Seat.Acted>lastAction[i]){lastAction[i]=n.Seat.Acted;actions[i]++;}
            if(n.MissedPay is {Count:>0})
            {
                missed[i]++;
                latestMiss[i]=day;
                longest[i]=Math.Max(longest[i],++run[i]);
                foreach(var item in n.MissedPay)
                {
                    shortfall[i]+=item.Amount;
                    if(item.Upkeep)upkeep[i]+=item.Amount;
                }
            }
            else run[i]=0;
            if(day==24){yearOne[i]=missed[i];shortAtDawn[i]=run[i]>0;}
            if(day>24 && shortAtDawn[i] && run[i]==0 && paidAgain[i]==0)paidAgain[i]=day;
            if(n.MealCoverage<.98f)gaps[i]++;
            if(n.Seat.Programme is {} p)
            {
                if(last[i]!=p.Start)
                {
                    if(last[i]>0 && p.Start-last[i]<12)throw new InvalidOperationException("Overlapping sponsorship.");
                    begun[i]++;last[i]=p.Start;
                    if(p.Order.Bill>0)laws[i]++;
                }
                if(p.Earned && won[i]!=p.Start){kept[i]++;won[i]=p.Start;}
                if(p.Earned)active[i]++;
                if(p.Earned)settled[i]=p.Start;
            }
            else if(last[i]>0)settled[i]=last[i];
        }
        if(day%(survey?6:24)!=0)continue;
        string before=Results(g);
        g=Simulation.Load(rules,g.Save());
        if(before!=Results(g))throw new InvalidOperationException($"Diverged on {seed}, day {day}.");
    }
    foreach(var n in g.State.Nations.Take(count))
    {
        int i=n.Id,open=last[i]>settled[i]?1:0;
        if(n.Seat.Number!=chunk[i].Value.CatalogueNumber || kept[i]+open>begun[i] || !double.IsFinite(n.Treasury))
            throw new InvalidOperationException($"Unexpected charter or account for {seed}, country {i}.");
        if(follow.Count>0 && !follow.Contains(n.Seat.Number))continue;
        Console.WriteLine(JsonSerializer.Serialize(new {
            Terms=Records(n),FirstYearMisses=yearOne[i],ShortDay24=shortAtDawn[i],FirstPaidAfterShort=paidAgain[i],
            Seed=seed,Number=n.Seat.Number,Government=rules.Nations.Governments[chunk[i].Key].Name,
            Platform=SeatPlatform.For(n.Seat.Number).Name,Started=begun[i],SponsoredLaws=laws[i],
            Kept=kept[i],Unmet=begun[i]-kept[i]-open,Pending=open,BenefitDays=active[i],
            ShortPay=missed[i],MealGaps=gaps[i],Honours=n.Seat.Honours.Count,
            Unpaid=Math.Round(shortfall[i],2),Upkeep=Math.Round(upkeep[i],2),LongestShortRun=longest[i],
            LastShort=latestMiss[i],Ongoing=run[i]>0,ProjectDays=projectDays[i],FirstProject=firstProject[i],Actions=actions[i],Cash=Math.Round(n.Treasury,2),
            Residents=g.Population(i),Issued=Amount(n,"Issued"),Repaid=Amount(n,"Repaid"),Debt=Amount(n,"Principal")
        }));
    }
}
'@
Invoke-SeatPreviewCheck -Source $source -Versions $Build -Run {
    param($sdk,$hosts,$directory)
    $runner=$hosts[$Build]
    $expected=if($AllGovernments){765}else{35}
    $rows=@(& $sdk $runner $directory $Years $expected ([int]$Timeless.IsPresent) ([int]$Survey.IsPresent) ([int]$Terms.IsPresent) ($FollowUp -join ','))
    if($FollowUp.Count){$expected=$FollowUp.Count}
    if ($LASTEXITCODE -or $rows.Count -ne $expected){throw 'Incomplete category trial'}
    foreach ($row in $rows) {
        $entry=$row|ConvertFrom-Json
        if(!$Terms){$entry.PSObject.Properties.Remove('Terms')}
        $entry
    }
}
