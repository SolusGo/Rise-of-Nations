# Found each character government with ordinary starting stores and take one
# publicly offered, highest-priority decision per day while the goal is open.
[CmdletBinding()]
param(
    [ValidateSet('0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0')][string]$Build='0.18.0',
    [ValidateRange(1,1000000)][int[]]$Seed=@(42,17232),
    [ValidateRange(1,4)][int]$Years=2,
    [ValidateRange(0,16)][int]$StartAge=1,
    [switch]$OpenMarket,
    [switch]$FollowUp,
    [switch]$FieldCampaigns,
    [switch]$Guided,
    [switch]$SurveyTravel
)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/SeatPreviewHost.ps1"
if($SurveyTravel -and $Build -eq '0.17.17'){throw 'Survey orders require 0.17.18'}
if($FieldCampaigns -and ([version]$Build -lt [version]'0.17.20' -or $FollowUp -or $SurveyTravel -or $Guided)){throw 'Use 0.17.20 or later and select one field campaign mode.'}
if($Guided -and [version]$Build -lt [version]'0.17.19'){throw 'Guided orders require 0.17.19 or later'}
if($FollowUp -and ([version]$Build -lt [version]'0.17.19' -or $SurveyTravel)){throw 'Follow-up campaigns use 0.17.19 or later and exclude the survey-only mode.'}
$source=@'
using System.Text.Json;
using Sovereign.Core;

var rules=Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),File.ReadAllText(Path.Combine(args[0],"nations.json")));
static string Ledger(Simulation sim)
{
    var n=sim.State.Nations[0];
    return JsonSerializer.Serialize(new {sim.Day,n.Treasury,n.Leader,n.Seat.Accounts,n.Seat.Honours,
        n.Seat.Trust,n.Seat.Acted,n.MealCoverage,n.MissedPay,n.Ministry.History});
}
int age=int.Parse(args[3]);
foreach(int seed in args[1].Split(',').Select(int.Parse))
#if FIELD_CAMPAIGNS
foreach(int id in new[]{657,658,660,674,684,689})
#elif FOLLOW_UP
foreach(int id in new[]{657,658,660,667,674,675,680,683,684,689})
#else
foreach(int id in args[5]=="1"?Enumerable.Range(672,1):Enumerable.Range(656,40))
#endif
{
    int count=id==691?5:3;
    var profiles=rules.Nations.CampaignProfiles(count,seed);
    var charter=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==id);
    profiles[0]=profiles[0] with {Government=charter.Key,Traits=[]};
#if FIELD_CAMPAIGNS
    if(id==684)
    {
        // Choose a long-serving opponent so three real contests can finish
        // under both leaders. The neighbouring country keeps its own AI.
        profiles[1]=profiles[1] with {Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==1).Key,Traits=[]};
        var list=new List<NationTrait>();
        foreach(var t in rules.Nations.AvailableTraits(charter.Key)
            .OrderByDescending(t=>new NationPolicy(rules.Nations,profiles[0] with {Traits=[t]}).Factor(NationEffect.Growth)))
        {
            if(list.All(x=>rules.Nations.Compatible(t,x)))list.Add(t);
            if(list.Count==4)break;
        }
        profiles[0]=profiles[0] with {Traits=list.ToArray()};
    }
#endif
    bool diplomacy=true,hostile=false,local=true;
#if FIELD_CAMPAIGNS
    hostile=id==674;
    local=id!=658;
#endif
#if FOLLOW_UP
    // The Pacifist has an explicit peaceful exchange scenario in worlds
    // without diplomacy. This exercises its transfers and three-day terms.
    diplomacy=id!=675;
#endif
    var sim=Simulation.New(rules,seed,profiles,new WorldSettings(Nations:count,Diplomacy:diplomacy,HostileStart:hostile,
        Ages:age==0?null:new AgesSettings(Start:age),Food:new FoodSettings(),Seasons:true,LocalStores:local,
        LivingPopulation:local,CharterVictories:true));
    Nation Nation()=>sim.State.Nations[0];
    int Read(string key)=>Nation().Seat.Read(key);
    void Check(bool valid,string reason)
    {
        if(!valid)throw new InvalidDataException($"#{id} seed {seed} day {sim.Day} · {reason}");
    }
    void Reload()
    {
        var before=Ledger(sim);
        sim=Simulation.Load(rules,sim.Save());
        Check(before==Ledger(sim),"Career changed on reload.");
    }
    if(sim.BeginPersonalGoal(0) is {} problem)throw new InvalidOperationException($"#{id} · {problem}");
    int owner=Read("personalOwner"),term=Read("personalTerm"),start=sim.Day;
    Check(owner==Nation().Leader?.Citizen && Read("personalState")==1,"Incorrect founder.");
    // Optional paired opening. Pay real placement costs, request a small
    // trading crew and leave the build and all deliveries to the workers.
    bool market=args[4]=="1";
    int siteId=0,opened=0,served=0,journeys=0;
    bool ordered=false;
#if SITE_CREW
    if(market && sim.ProposeFirstMarket(0,out var quote)==null)
        Check(sim.ConfirmFirstMarket(quote,out siteId)==null && siteId>0,"Could not confirm the quoted site.");
#else
    if(market && sim.BuildLock(0,BuildingKind.Marketplace)==null)
    {
        for(int spot=0;spot<120;spot++)
        {
            var p=Nation().Capital+Point.Polar(spot*2.399963f,6+2*MathF.Sqrt(spot));
            if(!sim.Place(0,BuildingKind.Marketplace,p,out _))continue;
            siteId=sim.State.Buildings.Values.Single(b=>b.Nation==0 && b.Kind==BuildingKind.Marketplace &&
                b.Position.DistanceTo(p)<.01f).Id;
            sim.SetManualConstructionStaffing(0,true);
            int jobs=rules.Buildings[BuildingKind.Marketplace].Jobs;
            Check(sim.PlanOpeningCrew(0,siteId,Math.Min(2,jobs),jobs),"Opening crew unavailable.");
            break;
        }
    }
#endif
    int publicWorks=0,volunteers=0;
#if FOLLOW_UP
    sim.SetManualConstructionStaffing(0,true);
    bool PlaceWork(BuildingKind kind,Point focus)
    {
        if(sim.BuildLock(0,kind)!=null)return false;
        for(int spot=0;spot<80;spot++)
        {
            var p=focus+Point.Polar(spot*2.399963f,6+MathF.Sqrt(spot)*2);
            if(!sim.Place(0,kind,p,out _))continue;
            var site=sim.State.Buildings.Values.Single(b=>b.Nation==0 && b.Kind==kind && b.Position.DistanceTo(p)<.01f);
            int jobs=rules.Buildings[kind].Jobs;
            if(jobs>0)Check(sim.PlanOpeningCrew(0,site.Id,1,jobs),"Could not request a worker.");
            publicWorks++;
            return true;
        }
        return false;
    }
    void FieldOrders()
    {
        var sites=sim.State.Buildings.Values.Where(b=>b.Nation==0 && b.Health>0).ToArray();
#if FIELD_CAMPAIGNS
        if(id is 674 or 684 && !sites.Any(b=>b.Kind==BuildingKind.Farm))
            PlaceWork(BuildingKind.Farm,Nation().Capital);
        if(id is 674 or 660 or 689)
        {
            var hall=sites.FirstOrDefault(b=>b.Kind==BuildingKind.Barracks);
            if(hall==null)
            {
                if(id!=674 || sim.Day>=9)PlaceWork(BuildingKind.Barracks,Nation().Capital);
            }
            else if(hall.Complete && volunteers<(id==674?12:1) && sim.Population(0)>5 && (id!=674 || sim.FoodDays(0,sim.Population(0))>=5 && sim.Day%3==0) &&
                    sim.Recruit(0,hall.Id,UnitKind.Militia)==null)volunteers++;
            if(id==674)
            {
                int[] army=sim.State.Citizens.Values.Where(c=>c.Nation==0 && c.Unit!=null).Select(c=>c.Id).ToArray();
                if(army.Length>0 && sim.Day%2==0)
                    sim.Command(0,army,Order.AttackMove,sim.State.Nations[1+sim.Day/12%2].Capital,Formation.Line);
            }
        }
        if(id==684 && sim.Day>13 && !sites.Any(b=>b.Kind==BuildingKind.LumberCamp))
            PlaceWork(BuildingKind.LumberCamp,Nation().Capital);
        if(id==660 && Read("relief")==2 && !sites.Any(b=>b.Kind==BuildingKind.House && !b.Complete))
            PlaceWork(BuildingKind.House,Nation().Capital);
        if(id is 684 or 674 or 689 && sim.Population(0)+5>=sim.Beds(0) &&
           !sites.Any(b=>b.Kind==BuildingKind.House && !b.Complete))
            PlaceWork(BuildingKind.House,Nation().Capital);
        // Two founding rounds. House and employ actual civilians within range of the farm.
        if(id==658)
        {
            if(!sites.Any(b=>b.Kind==BuildingKind.Farm))PlaceWork(BuildingKind.Farm,Nation().Capital);
            if(Read("phase")==2)
            {
                float radius=rules.Settlements.IndependenceDistance+9;
                for(int ring=0;ring<10;ring++)
                {
                    var centre=Nation().Capital+Point.Polar((Read("gains")*5+ring)*.62832f,radius);
                    var near=sites.Where(b=>b.Position.DistanceTo(centre)<21).ToArray();
                    if(near.Any(b=>!b.Complete))break;
                    bool farm=near.Any(b=>b.Kind==BuildingKind.Farm);
                    if(farm && near.FirstOrDefault(b=>b.Kind==BuildingKind.House) is {} home)
                    {
                        var field=near.First(b=>b.Kind==BuildingKind.Farm);
                        var locals=sim.State.Citizens.Values.Where(c=>c.Nation==0 && c.Home!=home.Id && c.Id!=owner &&
                            sim.State.Buildings.GetValueOrDefault(c.Home)?.Position.DistanceTo(Nation().Capital)<30).Select(c=>c.Id).ToArray();
                        if(sim.Residents(home.Id)<5)sim.AssignWorkplace(0,locals.Take(5-sim.Residents(home.Id)),home.Id);
                        if(sim.Workers(field.Id)==0)sim.AssignWorkplace(0,sim.State.Citizens.Values.Where(c=>c.Home==home.Id).Select(c=>c.Id),field.Id);
                        break;
                    }
                    if(PlaceWork(farm?BuildingKind.House:BuildingKind.Farm,centre))break;
                }
            }
        }
#else
        if(id is 667 or 674)
        {
            var hall=sites.FirstOrDefault(b=>b.Kind==BuildingKind.Barracks);
            if(hall==null)PlaceWork(BuildingKind.Barracks,Nation().Capital);
            else if(hall.Complete && volunteers==0 && sim.Recruit(0,hall.Id,UnitKind.Militia)==null)volunteers++;
        }
        if(id==680 && Read("due")>sim.Day && Read("style")==1 &&
           sites.FirstOrDefault(b=>b.Id==Read("anchor")) is {} anchor &&
           sites.Count(b=>b.Kind==BuildingKind.House && b.Id>=Read("minimum") &&
               b.Position.DistanceTo(anchor.Position)<=28)<2)
            PlaceWork(BuildingKind.House,anchor.Position);
        if(id==660 && Read("relief")==2 && !sites.Any(b=>b.Kind==BuildingKind.House && !b.Complete))
            PlaceWork(BuildingKind.House,Nation().Capital);
        if(id is 683 or 684 && sim.Population(0)+3>=sim.Beds(0) &&
           !sites.Any(b=>b.Kind==BuildingKind.House && !b.Complete))
            PlaceWork(BuildingKind.House,Nation().Capital);
        if(id==658 && Read("phase")==2)
        {
            float radius=rules.Settlements.IndependenceDistance+18;
            for(int ring=0;ring<10;ring++)
            {
                var centre=Nation().Capital+Point.Polar((Read("gains")*5+ring)*.62832f,radius);
                var near=sites.Where(b=>b.Position.DistanceTo(centre)<24).ToArray();
                if(near.Any(b=>!b.Complete))break;
                bool farm=near.Any(b=>b.Kind==BuildingKind.Farm);
                if(farm && near.Count(b=>b.Kind==BuildingKind.House)>=2)break;
                if(PlaceWork(farm?BuildingKind.House:BuildingKind.Farm,centre))break;
            }
        }
#endif
    }
#endif
#if FIELD_CAMPAIGNS
    int relief=0;
#endif
    int guided=0,verdictDay=0;
    string reason="";
    var actions=new List<string>();
    int shortPay=0,mealGaps=0,blocked=0,honour=0,stopped=0,reloads=0;
    string achievement=sim.SeatOptions(0).Achievement??throw new InvalidDataException("Missing goal.");
    for(int day=1;day<=24*int.Parse(args[2]);day++)
    {
        if(Read("personalState")==1)
        {
#if SITE_CREW
            if(ordered && Read("lens")==0 && sim.State.Citizens.TryGetValue(owner,out var traveller) &&
                traveller.WorkOrder==WorkerOrder.Hold)
            {
                sim.ReleaseWorkers(0,[owner]);
                ordered=false;
            }
#endif
            var choice=sim.SeatOptions(0).Choices.Where(c=>c.Problem==null && c.Priority>0)
#if FIELD_CAMPAIGNS
                .OrderByDescending(c=>id==657 && c.Id=="fund" || id==684 && c.Id=="rival-"+sim.State.Nations[1].Leader?.Citizen?99:c.Priority).FirstOrDefault();
#else
                .OrderByDescending(c=>c.Priority).FirstOrDefault();
#endif
            if(choice==null)blocked++;
            else
            {
                if(sim.DecideSeat(0,choice.Id) is {} error)
                    throw new InvalidOperationException($"#{id} day {sim.Day} · {choice.Id} · {error}");
                actions.Add(choice.Id);
            }
#if SITE_CREW
#if FOLLOW_UP
            FieldOrders();
#endif
#if CAREER_ORDERS
            if(sim.PlanCareerOrder(0) is {} order)
            {
                var before=Ledger(sim);
                Check(sim.PlanCareerOrder(0)==order && Ledger(sim)==before,"Preview changed the game.");
                if(sim.ConfirmCareerOrder(order) is {} refusal)throw new InvalidOperationException($"#{id} {order.Action} · {refusal}");
                Check(sim.ConfirmCareerOrder(order)!=null,"Order counted twice.");
                guided++;
            }
#endif
            if((args[5]=="1" || id==672 && args[6]=="1") && !ordered && sim.TravelForSurvey(0)==null){ordered=true;journeys++;}
#endif
        }
        for(int tick=0;tick<sim.Rules.TickRate*sim.Rules.SecondsPerDay;tick++)
        {
#if FIELD_CAMPAIGNS
            // Honour foreign aid commitments before payroll. A balance of 16
            // leaves the forecast above its trigger until a real charge posts.
            if(id==657 && Read("escrow")>0 && tick+sim.Rules.TickRate==sim.Rules.TickRate*sim.Rules.SecondsPerDay)
            {
                int gift=Math.Min(100,(int)Nation().Treasury-16);
                if(gift>0 && sim.SendAid(0,1,gift))relief+=gift;
            }
#endif
            sim.Advance();
        }
        Check(sim.Day==start+day,"Unexpected day change.");
        if(siteId>0 && sim.State.Buildings.TryGetValue(siteId,out var stall) && stall.Complete)
        {
            if(opened==0)opened=day;
            if(sim.State.Citizens.Values.Any(c=>c.Health>0 && c.Workplace==siteId && c.Activity==Activity.Working))served++;
        }
        if(Nation().MissedPay is {Count:>0})shortPay++;
        if(Nation().MealCoverage<.98f)mealGaps++;
        if(honour==0 && Nation().Seat.Honours.Contains(achievement))honour=sim.Day;
        int state=Read("personalState");
        int end=Read("personalEnd");
#if SITE_CREW
        // A charter change archives the original attempt before resetting
        // its office counters. Require the exact founder, term and start.
        if(state==0 && Nation().Seat.Number!=id)
        {
            var record=Nation().Seat.Careers?.SingleOrDefault(r=>r.Charter==id && r.Owner==owner &&
                r.Term==term && r.Start==start);
            Check(record!=null && (stopped!=0 || !record.Won && record.Reason=="Charter changed"),
                "Charter change lost the original challenge.");
            state=record!.Won?2:3;
            end=record.End;
            reason=record.Reason;
        }
        else
#endif
            Check(state is >=1 and <=3 && owner==Read("personalOwner") && term==Read("personalTerm"),
                $"Challenge reassigned under #{Nation().Seat.Number} (state {state}, owner {Read("personalOwner")}, term {Read("personalTerm")}).");
        if(stopped!=0)Check(state==stopped && end==verdictDay,"A resolved goal reopened or moved.");
        bool resolved=stopped==0 && state!=1;
        if(resolved)
        {
            stopped=state;
            verdictDay=end;
            Check(end>=start && end<=sim.Day,"Bad closing date.");
            if(state==2)Check(end>=start+3 && honour>0,"Victory preceded the objective.");
        }
        // Continue the same game for a week after the verdict.
        if(day%12==0 || resolved){Reload();reloads++;}
        if(stopped!=0 && sim.Day>=verdictDay+7)break;
    }
    Reload();reloads++;
#if FIELD_CAMPAIGNS
    if(stopped==2)
    {
        Check(Nation().Seat.Careers?.Any(x=>x.Won && x.Charter==id && x.Term==term &&
            x.Owner==owner && x.Start==start && x.End==verdictDay)==true,"Missing victory record.");
        Check(id switch{
            657=>Read("prevented")>=2 && relief>0,
            658=>Read("gains")>=2 && Read("reconciled")>0 && Read("frontier")>=2,
            660=>Read("rescues")>=3,
            674=>actions.Where(x=>x.StartsWith("study")).Distinct().Count()>=3 && Read("doctrines")>=3,
            684=>Read("duels")>=3 && actions.Any(x=>x.StartsWith("rival-")),
            689=>Read("skills")==7 && Read("crises")>=3,
            _=>false},"Missing career evidence.");
    }
#endif
    Console.WriteLine(JsonSerializer.Serialize(new {Seed=seed,StartAge=age,Number=id,Government=charter.Value.Name,Goal=achievement,
        Status=stopped switch {2=>"Won",3=>"Lost",_=>"Open"},VerdictDay=verdictDay,ArchiveReason=reason,HonourDay=honour,
        Observed=sim.Day-start,Actions=actions.Count,Distinct=actions.Distinct().Count(),NoPriority=blocked,
        First=actions.FirstOrDefault(),Last=actions.LastOrDefault(),Trust=Nation().Seat.Trust,ShortPay=shortPay,
        MealGaps=mealGaps,Term=Nation().Leader?.Sequence,Reloads=reloads,
#if FIELD_CAMPAIGNS
        Local=local,Hostile=hostile,Aid=relief,Traits=string.Join(" ",profiles[0].Traits),
        Decisions=string.Join(" ",actions),
#endif
        PublicWorks=publicWorks,Volunteers=volunteers,Diplomacy=diplomacy,CareerOrders=guided,Journeys=journeys,Surveys=Read("discoveries"),MarketRequested=market,Placed=siteId>0,OpenDay=opened,TradingDays=served}));
}
'@
if($FieldCampaigns){$source="#define FIELD_CAMPAIGNS`n"+$source}
if($FollowUp -or $FieldCampaigns){$source="#define FOLLOW_UP`n"+$source}
if($Guided){$source="#define CAREER_ORDERS`n"+$source}
if($Build -ne '0.17.17'){$source="#define SITE_CREW`n"+$source}
Invoke-SeatPreviewCheck -Source $source -Versions $Build -Run {
    param($sdk,$hosts,$directory)
    $rows=@(& $sdk $hosts[$Build] $directory ($Seed -join ',') $Years $StartAge ([int]$OpenMarket.IsPresent) ([int]$SurveyTravel.IsPresent) ([int]$Guided.IsPresent))
    $count=if($SurveyTravel){1}elseif($FieldCampaigns){6}elseif($FollowUp){10}else{40}
    if($LASTEXITCODE -or $rows.Count -ne $count*$Seed.Count){throw 'Incomplete character goal survey'}
    foreach($row in $rows){$row|ConvertFrom-Json}
}
