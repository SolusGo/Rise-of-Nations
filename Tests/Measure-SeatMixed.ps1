# One delegated world per seed. Capture ordinary play and check the government
# registers before and after an in-memory reload each year. No live profiles.
[CmdletBinding()]
param(
    [ValidateSet('0.17.4','0.17.5','0.17.6','0.17.7','0.17.8','0.17.9','0.17.10','0.17.11','0.17.12','0.17.13','0.17.14','0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0')][string]$Build='0.18.0',
    [ValidateRange(1,32)][int]$Years=8,
    [ValidateRange(1,16)][int]$StartAge=1,
    [switch]$StaffKitchens,
    [ValidateRange(1,1000000)][int[]]$Seed=@(17263,17201,17232)
)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/SeatPreviewHost.ps1"
$source=@'
using System.Text.Json;
using Sovereign.Core;

var rules=Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),File.ReadAllText(Path.Combine(args[0],"nations.json")));
bool staffKitchens=args[4]=="1";
int[] offices=[381,363,441,659,34,1,195,196];
int count=offices.Length,years=int.Parse(args[1]),age=int.Parse(args[3]);
string Registers(Simulation sim)=>JsonSerializer.Serialize(sim.State.Nations.Take(count).Select(n=>new{
    n.Seat.Number,n.Seat.Honours,n.Seat.Accounts,n.Seat.Acted,n.Seat.Statutes,n.Seat.Coalition,
    n.Seat.Office,n.Leader,n.Treasury,Population=sim.Population(n.Id),Age=sim.CurrentAge(n.Id)
}));
foreach(int seed in args[2].Split(',').Select(int.Parse))
{
    var profiles=rules.Nations.CampaignProfiles(count,seed,false);
    for(int i=0;i<count;i++)
    {
        var court=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==offices[i]);
        var traits=new List<NationTrait>();
        foreach(var trait in court.Value.SignatureTraits)
            if(traits.Count<4 && traits.All(t=>rules.Nations.Compatible(t,trait)))traits.Add(trait);
        profiles[i]=profiles[i] with{Government=court.Key,Traits=traits.ToArray()};
    }
    var sim=Simulation.New(rules,seed,profiles,new WorldSettings(MapSize.Huge,count,Diplomacy:true,
        Ages:new AgesSettings(Start:age),Food:new FoodSettings(),Seasons:true,LocalStores:true,
        LivingPopulation:true,CharterVictories:true,RoyalLegacy:true),true);
    int[] acts=new int[count],last=new int[count],miss=new int[count],meals=new int[count],turns=new int[count];
    int[] term=sim.State.Nations.Take(count).Select(n=>n.Leader?.Sequence??0).ToArray();
    int[] lastInjury=new int[3];
    long awardTick=0;
    int awardDay=0,awardKitchens=0,awardStars=0,awardReviews=0,firstSuccession=0;
    string change="";
    int threeActive=0,fiveWithThree=0,qualified=0,firstQualified=0,firstKitchenHonour=0;
    var inactive=new SortedDictionary<string,int>();
    var interventions=new List<string>();
    int wallDays=0,branchDays=0,firstWall=0,firstBranch=0,firstCup=0;
    int injuries=0,recoveries=0,kitchens=0,visits=0,coalitionDays=0,sponsorDays=0,firstGeneration=0;
    for(int year=1;year<=years;year++)
    {
        for(int d=0;d<CampaignDate.DaysPerYear;d++)
        {
            int before=sim.Day;
            // Optional player comparison. Spend a normal decision selecting an
            // idle branch or paying for its chef. Stop as soon as the award is earned.
            var business=sim.State.Nations[2];
            if(staffKitchens && business.Seat.Honours.Count==0 && business.Seat.Read("stars")==5 &&
                business.Seat.Read("reviews")>=2 && business.Seat.Read("venue2")>0 &&
                business.MealCoverage>=.99f && business.MissedPay is not {Count:>0})
            {
                int room=business.Seat.Read("room");
                var idle=sim.RestaurantBranches(business).Where(x=>x.Problem!=null && x.Store>=0 && x.Chef=="Unavailable")
                    .OrderByDescending(x=>x.Slot==room).ThenBy(x=>x.Slot).FirstOrDefault();
                if(idle!=null)
                {
                    string action=idle.Slot==room?"chef":"room-"+idle.Slot;
                    var option=sim.SeatOptions(2).Choices.SingleOrDefault(x=>x.Id==action);
                    if(option is {Problem:null} && business.Treasury>=option.Gold+10)
                    {
                        double cash=business.Treasury;
                        if(sim.DecideSeat(2,action)!=null || Math.Abs(cash-business.Treasury-option.Gold)>.001 ||
                            business.Seat.Read("room")!=idle.Slot ||
                            action=="chef" && sim.RestaurantBranches(business).Single(x=>x.Slot==room).Chef=="Unavailable")
                            throw new InvalidDataException($"Kitchen intervention diverged on {seed}, day {before}.");
                        interventions.Add(before+"-"+action);
                    }
                }
            }
            // Observe eligibility at the same point in each calendar day.
            // A legal player action can still fail the delegate's wage reserve.
            if(sim.State.Nations[1].Seat.Read("wall")==1 && sim.SeatOptions(1).Choices.Any(x=>x.Id=="wall"&&x.Problem==null))
                wallDays++;
            if(sim.SeatOptions(2).Choices.Any(x=>x.Id.StartsWith("expand")&&x.Problem==null))
                branchDays++;
            for(int step=0;step<sim.Rules.SecondsPerDay*sim.Rules.TickRate;step++)
            {
                sim.Advance();
                if(awardTick==0 && business.Seat.Honours.Count!=0)
                {
                    awardTick=sim.State.Tick;
                    awardDay=sim.Day;
                    awardKitchens=sim.RestaurantActiveKitchens(business);
                    awardStars=business.Seat.Read("stars");
                    awardReviews=business.Seat.Read("reviews");
                }
            }
            if(sim.Day!=before+1)throw new InvalidOperationException("Day length changed.");
            var ns=sim.State.Nations;
            for(int id=0;id<count;id++)
            {
                var n=ns[id];
                if(n.Seat.Acted>last[id]){acts[id]++;last[id]=n.Seat.Acted;}
                if(n.MissedPay is {Count:>0})miss[id]++;
                if(n.MealCoverage<.98f)meals[id]++;
                if(n.Leader is {} leader && leader.Sequence!=term[id])
                {
                    if(id==3 && firstSuccession==0)
                    {
                        firstSuccession=sim.Day;
                        change=n.Ministry.History.LastOrDefault()?.Departure??"Former term not recorded";
                    }
                    turns[id]++;term[id]=leader.Sequence;
                }
                if(n.Seat.Office?.Outgoing is {} v && v.Sent==before)visits++;
            }
            for(int slot=0;slot<3;slot++)
            {
                var gym=ns[1].Seat;
                int end=gym.Read("injury"+slot);
                if(end>before && end!=lastInjury[slot])injuries++;
                if(lastInjury[slot]==before)recoveries++;
                lastInjury[slot]=end;
            }
            if(firstWall==0 && ns[1].Seat.Read("wall")>1)firstWall=before;
            if(firstCup==0 && ns[1].Seat.Read("cups")>0)firstCup=before;
            if(firstBranch==0 && ns[2].Seat.Read("venue1")>0)firstBranch=before;
            if(ns[0].Seat.Read("sponsor")>0)sponsorDays++;
            // Peak active kitchens and year-end stars may describe different days.
            // Count simultaneous eligibility at each dawn without issuing orders.
            var restaurant=ns[2].Seat;
            int active=sim.RestaurantActiveKitchens(ns[2]);
            kitchens=Math.Max(kitchens,active);
            if(active==3)
            {
                threeActive++;
                if(restaurant.Read("stars")==5)
                {
                    fiveWithThree++;
                    if(restaurant.Read("reviews")>=2)
                    {
                        qualified++;
                        if(firstQualified==0)firstQualified=before;
                    }
                }
            }
            else if(restaurant.Read("venue1")>0 && restaurant.Read("venue2")>0 && restaurant.Read("stars")==5)
            {
                foreach(var branch in sim.RestaurantBranches(ns[2]))
                    if(branch.Problem is string issue)inactive[issue]=inactive.GetValueOrDefault(issue)+1;
            }
            if(firstKitchenHonour==0 && restaurant.Honours.Count>0)firstKitchenHonour=before;
            if(firstGeneration==0 && ns[3].Seat.Read("generations")>0)firstGeneration=before;
            if(ns[4].Seat.Coalition>=0)coalitionDays++;
        }
        var expected=Registers(sim);
        sim=Simulation.Load(rules,sim.Save());
        if(expected!=Registers(sim))throw new InvalidOperationException($"Diverged in year {year} on {seed}");
        var nations=sim.State.Nations;
        var team=nations[0].Seat;var club=nations[1].Seat;var kitchen=nations[2];
        Console.WriteLine(JsonSerializer.Serialize(new {
            Seed=seed,Year=year,StartAge=age,FirstWallExtension=firstWall,FirstCup=firstCup,FirstBranch=firstBranch,
            WallDays=wallDays,BranchDays=branchDays,GymGold=Math.Round(nations[1].Treasury,2),KitchenGold=Math.Round(kitchen.Treasury,2),
            Residents=string.Join("/",Enumerable.Range(0,count).Select(sim.Population)),
            Ages=string.Join("/",Enumerable.Range(0,count).Select(sim.CurrentAge)),Orders=string.Join("/",acts),
            ShortPay=string.Join("/",miss),MealGaps=string.Join("/",meals),Successions=string.Join("/",turns),
            Honours=string.Join("/",nations.Take(count).Select(n=>n.Seat.Honours.Count)),
            Wins=team.Read("wins"),Losses=team.Read("losses"),Finals=team.Read("finals"),SponsorDays=sponsorDays,
            Grade=club.Read("bestGrade",-1),Tops=club.Read("tops"),Flashes=club.Read("flashes"),Cups=club.Read("cups"),
            Injuries=injuries,ElapsedInjuries=recoveries,PeakKitchens=kitchens,Stars=kitchen.Seat.Read("stars"),
            StaffingOrders=string.Join("/",interventions),ThreeActiveDays=threeActive,FiveStarActiveDays=fiveWithThree,QualifiedDays=qualified,
            AwardTick=awardTick,AwardDay=awardDay,AwardKitchens=awardKitchens,AwardStars=awardStars,AwardReviews=awardReviews,
            CharacterSuccession=firstSuccession,Departure=change,
            FirstQualified=firstQualified,FirstKitchenHonour=firstKitchenHonour,Reviews=kitchen.Seat.Read("reviews"),
            InactiveBranchDays=string.Join(" / ",inactive.Select(p=>p.Key+" "+p.Value)),
            Served=sim.RestaurantBranches(kitchen).Sum(k=>k.Served),FirstGeneration=firstGeneration,
            Generations=nations[3].Seat.Read("generations"),CoalitionDays=coalitionDays,Statutes=nations[4].Seat.Statutes.Count,
            Visits=visits,Treaties=sim.State.Treaties.Count,Wars=sim.State.Wars.Count,
            Repairs=nations[6].Seat.Read("repairs"),DividendA=nations[7].Seat.Read("paid0"),DividendB=nations[7].Seat.Read("paid1")
        }));
    }
}
'@
Invoke-SeatPreviewCheck -Source $source -Versions $Build -Run {
    param($sdk,$hosts,$directory)
    $runner=$hosts[$Build]
    $rows=@(& $sdk $runner $directory $Years ($Seed -join ',') $StartAge ([int]$StaffKitchens.IsPresent))
    if($LASTEXITCODE -or $rows.Count -ne $Years*$Seed.Count){throw 'Incomplete mixed campaign'}
    foreach($row in $rows){$row | ConvertFrom-Json}
}
