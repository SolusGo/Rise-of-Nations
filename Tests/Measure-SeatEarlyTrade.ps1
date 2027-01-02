# Compare the same three early campaigns under ordinary delegation and two
# player packing strategies. Use only the isolated Windows preview assembly.
[CmdletBinding(DefaultParameterSetName='Summary')]
param(
    [ValidateSet('0.17.3','0.17.4','0.17.5','0.17.6','0.17.7','0.17.8','0.17.9','0.17.10','0.17.11','0.17.12','0.17.13','0.17.14','0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0','0.18.1','0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20')][string]$Build='0.17.3',
    [Parameter(ParameterSetName='Guild')][switch]$GuildLedger,
    [Parameter(ParameterSetName='Guild')][switch]$Daily,
    [Parameter(ParameterSetName='Guild')][switch]$CompareMarkets,
    [Parameter(ParameterSetName='Shop')][switch]$ShopLedger,
    [Parameter(ParameterSetName='Accounts')][switch]$Accounts,
    [Parameter(ParameterSetName='Accounts')][switch]$Nutrition,
    [Parameter(ParameterSetName='Accounts')][switch]$TrackMemory,
    [Parameter(ParameterSetName='Guild')][Parameter(ParameterSetName='Accounts')][switch]$Timeless,
    [ValidateRange(1,24)][int]$Years=4,
    [ValidateSet('Delegate','Early','Cautious')][string[]]$Strategy=@('Delegate','Early','Cautious'),
    [ValidateSet('17201','17232','17263')][int[]]$Seed=@(17201,17232,17263)
)
$ErrorActionPreference='Stop'
$maps=$Seed
if($CompareMarkets -and (!$GuildLedger -or !$Daily)){throw 'Use -GuildLedger -Daily for a market comparison.'}
if($Daily -and !$GuildLedger){throw 'Daily reports require -GuildLedger.'}
if($Nutrition -and !$Accounts){throw 'Use -Nutrition with -Accounts to verify day totals.'}
if($Timeless){
    if((!$Accounts -and !$GuildLedger) -or $PSBoundParameters.ContainsKey('Seed')){throw 'Use -Accounts or -GuildLedger with the six fixed Timeless payroll seeds.'}
    $maps=@(17200,17231,17262,17293,17324,17355)
}
. "$PSScriptRoot/SeatPreviewHost.ps1"
$source=@'
using System.Text.Json;
using Sovereign.Core;

var rules=Balance.Read(File.ReadAllText(Path.Combine(args[0],"balance.json")),File.ReadAllText(Path.Combine(args[0],"nations.json")));
static void Day(Simulation sim)
{
    int before=sim.Day;
    for(int step=0;step<sim.Rules.SecondsPerDay*sim.Rules.TickRate;step++)sim.Advance();
    if(sim.Day!=before+1)throw new InvalidOperationException("Failed to advance exactly one day.");
}

const int count=20;
int years=int.Parse(args[3]);
bool timeless=args[5]=="1",daily=args[6]=="1";
var programme=typeof(SeatState).GetProperty("Programme");
var courts=rules.Nations.Governments.Where(p=>p.Value.CatalogueNumber>=191&&p.Value.CatalogueNumber<=210).OrderBy(p=>p.Value.CatalogueNumber).ToArray();
foreach(var seed in args[1].Split(',').Select(int.Parse))
foreach(var strategy in args[2].Split(','))
{
    var profiles=rules.Nations.CampaignProfiles(count,seed,false);
    for(int i=0;i<count;i++)
    {
        var traits=new List<NationTrait>();
        foreach(var t in courts[i].Value.SignatureTraits)
            if(traits.Count<4&&traits.All(x=>rules.Nations.Compatible(t,x)))traits.Add(t);
        profiles[i]=profiles[i] with{Government=courts[i].Key,Traits=traits.ToArray()};
    }
    var sim=Simulation.New(rules,seed,profiles,new WorldSettings(MapSize.Huge,count,Diplomacy:true,
        Ages:timeless?null:new AgesSettings(Start:1),Food:new FoodSettings(),Seasons:true,
        LocalStores:!timeless,LivingPopulation:true,CharterVictories:true,RoyalLegacy:true),true);
    int[] miss=new int[4], locked=new int[4],meals=new int[4];
    int[] unpaid=new int[count], hungry=new int[count], beforeMarket=new int[count], saleCap=new int[count],
        dry=new int[count], unlock=new int[count], traded=new int[count], first=new int[count], hunger=new int[count],
        last=new int[count], firstAge=new int[count], shortOnWages=new int[count];
    double[] debt=new double[count], lost=new double[count], peak=new double[count];
    int[] firstIssue=new int[count], lastIssue=new int[count], lastRedemption=new int[count],
        outstandingDays=new int[count], day288Miss=new int[count], day288Gaps=new int[count];
    int[] preStudy=new int[count], lowTrust=new int[count], finalPayment=new int[count];
    long[] debt16=new long[count];
    long[] totalIssues=new long[count], totalPaid=new long[count], peakNotes=new long[count], day288Debt=new long[count];
    // The 98% national threshold can hide a single hungry patrol. Count
    // people at each dawn as well, including days above that threshold.
    int[] guardDays=new int[count], civilianDays=new int[count], peakGuards=new int[count],
        limitedDays=new int[count], lastLimited=new int[count], lateLimited=new int[count];
    var ordinaryRate=typeof(MonetaryAccount).GetProperty("TradeTaxBase");
    var accountKey=typeof(MonetaryAccount).GetProperty("Notes");
    var collection=typeof(MonetaryAccount).GetProperty("Collection");
    var gifts=new double[count];var collections=new int[count];
    long Flow(Nation country,string key)
    {
        // Keep comparisons with older packaged versions that predate notes.
        var ledger=accountKey?.GetValue(country.Money);
        return ledger==null?0:Convert.ToInt64(ledger.GetType().GetProperty(key)!.GetValue(ledger));
    }
    var orders=new List<int>();
    int noPattern=0,noBuyer=0,empty=0,allMiss=0,firstAward=0,firstMiss=0,shopMarket=0,allMeals=0;
    var snapshots=new List<object>();
    var memory=new List<object>();
    bool sample=args.Length>9 && args[9]=="1";
    var shortages=Enumerable.Range(0,count).Select(_=>new List<object>()).ToArray();
    double shortGold=0;
    int lastPaid=0, paydays=0;
    int marketAvailable=0,firstFair=0,firstComplete=0,firstBacking=0;
    // Compare two ordinary construction orders from the same stalled site.
    // Only run on explicit request. Neither branch touches the control game.
    Simulation? cancelled=null,relocated=null;
    int stallId=0,stalled=0,branchDay=0,newSite=0;
    int cancelMiss=0,moveMiss=0,controlMiss=0;
    int Sites(Simulation g)=>g.State.Buildings.Values.Count(b=>b.Nation==0 && b.Kind==BuildingKind.Marketplace && b.Complete);
    Simulation AdvanceCopy(Simulation g,int day)
    {
        Day(g);
        return day%6==0?Simulation.Load(rules,g.Save()):g;
    }
    for(int day=1;day<=24*years;day++)
    {
        for(int id=0;id<4;id++)if(sim.BuildLock(id,BuildingKind.Marketplace)!=null)locked[id]++;
        if(marketAvailable==0 && sim.BuildLock(3,BuildingKind.Marketplace)==null)marketAvailable=day;
        var store=sim.State.Nations[2];
        var shop=store.Seat;
        var stock=sim.InspectCollection(2)!;
        if(stock.Cloth<2 && stock.Rack==0 && shop.Read("unveil")==0)empty++;
        if(stock.Customer=="No eligible buyer")noBuyer++;
        if(shop.Read("pattern")!=1+(int)sim.CurrentSeason)noPattern++;

        // Enter only legal decisions. No stock, staff, votes or payroll are edited.
        var target=1<<(((int)sim.CurrentSeason+1)%4);
        bool intervene=strategy switch
        {
            "Delegate"=>false,
            "Early"=>true,
            "Cautious"=>day>24 && store.Treasury>=9 && store.MissedPay is not {Count:>0}
                && store.MealCoverage>=.99f,
            _=>throw new ArgumentException("Unknown strategy.")
        };
        if(intervene && (shop.Read("seasons")&target)==0 && stock.Rack==0)
        {
            var offer=sim.SeatOptions(2).Choices.Single(x=>x.Id=="preview");
            if(offer.Problem==null)
            {
                double gold=store.Treasury;
                if(sim.DecideSeat(2,"preview")!=null || shop.Read("unveil")<=sim.Day ||
                    Math.Abs(gold-store.Treasury-offer.Gold)>.001)
                    throw new InvalidOperationException("Packing order or payment diverged.");
                orders.Add(sim.Day);
            }
        }
        Day(sim);
        var republic=sim.State.Nations[3].Seat;
        if(firstFair==0 && republic.Read("fairs")>0)firstFair=day;
        if(firstComplete==0 && republic.Read("completedFairs")>0)firstComplete=day;
        if(firstBacking==0 && republic.Read("backed1")>0 && republic.Read("backed2")>0)firstBacking=day;
        if(firstMiss==0 && store.MissedPay is {Count:>0})firstMiss=day;
        if(shopMarket==0 && sim.BuildLock(2,BuildingKind.Marketplace)==null)shopMarket=day;
        allMeals+=sim.State.Nations.Take(count).Count(n=>n.MealCoverage<.98f);
        allMiss+=sim.State.Nations.Take(count).Count(n=>n.MissedPay is {Count:>0});
        for(int id=0;id<4;id++)
        {
            var n=sim.State.Nations[id];
            if(n.MissedPay is {Count:>0})miss[id]++;
            if(n.MealCoverage<.98f)meals[id]++;
        }
        int V(string key)=>shop.Read(key);
        if(V("cut")!=V("sold")+V("relief")+V("rack")+V("unsold")+V("discarded")+(V("preview")>0?2:0))
            throw new InvalidDataException($"Unaccounted stock on {seed} day {day}.");
        if(firstAward==0 && V("seasons")==15)firstAward=day;
        if(args[4]=="3")
        {
            if(args[7]=="1")
            {
                var today=new int[count];
                foreach(var person in sim.State.Citizens.Values)
                {
                    if((uint)person.Nation>=count || person.Health<=0 || person.MealDeficit<=.01f)continue;
                    if(person.Unit==null)civilianDays[person.Nation]++;
                    else today[person.Nation]++;
                }
                for(int i=0;i<count;i++)
                {
                    guardDays[i]+=today[i];
                    peakGuards[i]=Math.Max(peakGuards[i],today[i]);
                }
            }
            for(int i=0;i<count;i++)
            {
                var n=sim.State.Nations[i];
                var book=n.Money;
                if(ordinaryRate?.GetValue(book) is float normal)
                {
                    if(n.Tax<=normal || n.Tax>.30f)throw new InvalidDataException($"Unexpected temporary rate on day {day}.");
                    limitedDays[i]++;
                    lastLimited[i]=day;
                    if(!timeless && sim.CurrentAge(i)>6)lateLimited[i]++;
                }
                if(unlock[i]==0 && sim.BuildLock(i,BuildingKind.Marketplace)==null)unlock[i]=day;
                double sold=book.LastPaySale?.Gold??0;
                if(book.LastMarketIncome-sold>.01 && traded[i]==0)traded[i]=day;
                if(n.MealCoverage<.98f)
                {
                    hungry[i]++;
                    if(hunger[i]==0)hunger[i]=day;
                    if(args[7]=="1")
                    {
                        // Observe the committed world. Counts describe survivors at dawn.
                        // A full treasury or depot alone does not prove access to a meal.
                        var people=sim.State.Citizens.Values.Where(c=>c.Nation==i && c.Health>0 && c.MealDeficit>.01f).ToArray();
                        shortages[i].Add(new {Day=day,Age=sim.CurrentAge(i),Coverage=Math.Round(n.MealCoverage*100,3),
                            Food=Math.Round(n.Amount(Resource.Food),2),Residents=sim.Population(i),Affected=people.Length,
                            Soldiers=people.Count(c=>c.Unit!=null),HousedCivilians=people.Count(c=>c.Unit==null && c.Home!=0),
                            OtherCivilians=people.Count(c=>c.Unit==null && c.Home==0),
                            Houses=people.Where(c=>c.Unit==null && c.Home!=0).Select(c=>c.Home).Distinct().Count(),
                            Unpaid=n.MissedPay is {Count:>0}});
                    }
                }
                if(collection?.GetValue(n.Money) is object receipt)
                {
                    double total=Convert.ToDouble(receipt.GetType().GetProperty("Total")!.GetValue(receipt));
                    if(total>gifts[i])
                    {
                        if(Convert.ToInt32(receipt.GetType().GetProperty("Day")!.GetValue(receipt))!=sim.Day ||
                            Math.Abs(total-gifts[i]-Convert.ToDouble(receipt.GetType().GetProperty("Gold")!.GetValue(receipt)))>.001)
                            throw new InvalidDataException($"Gift ledger mismatch on {seed} day {day}.");
                        collections[i]++;
                    }
                    else if(total<gifts[i])throw new InvalidDataException("Lost collection.");
                    gifts[i]=total;
                }
                long issued=Flow(n,"Issued"), redeemed=Flow(n,"Repaid"), held=Flow(n,"Principal");
                if(issued<totalIssues[i] || redeemed<totalPaid[i] || held!=issued-redeemed ||
                    held<0 || (issued>totalIssues[i] && redeemed>totalPaid[i]))
                    throw new InvalidDataException($"Note history changed for {i} on {seed} day {day}.");
                if(day==384)debt16[i]=held;
                if(issued>totalIssues[i])
                {
                    if(firstIssue[i]==0)firstIssue[i]=day;
                    lastIssue[i]=day;
                    finalPayment[i]=0;
                    totalIssues[i]=issued;
                }
                if(redeemed>totalPaid[i]){lastRedemption[i]=day;totalPaid[i]=redeemed;}
                if(held>0)outstandingDays[i]++;
                else if(issued>0 && finalPayment[i]==0)finalPayment[i]=day;
                peakNotes[i]=Math.Max(peakNotes[i],held);
                if(day==288)
                {
                    day288Debt[i]=held;
                    day288Gaps[i]=hungry[i];
                    day288Miss[i]=unpaid[i]+(n.MissedPay is {Count:>0}?1:0);
                }
                if(n.MissedPay is not {Count:>0})continue;
                if(first[i]==0){first[i]=day;firstAge[i]=sim.CurrentAge(i);}
                last[i]=day;
                unpaid[i]++;
                if(traded[i]==0)beforeMarket[i]++;
                if(!timeless && !n.Research.Completed.Contains("market-days"))preStudy[i]++;
                else if(n.Seat.Trust<40)lowTrust[i]++;
                if(sold>=47.99)saleCap[i]++;
                if(sold<.01)dry[i]++;
                if(n.MissedPay.Any(x=>!x.Upkeep))shortOnWages[i]++;
                double missed=n.MissedPay.Sum(x=>x.Amount);
                debt[i]+=missed;
                peak[i]=Math.Max(peak[i],missed);
                lost[i]+=n.MissedPay.Where(x=>x.Upkeep).Sum(x=>x.Amount);
            }
        }
        else if(args[4]=="2")
        {
            var sites=sim.State.Buildings.Values.Where(b=>b.Nation==2 && b.Complete).ToArray();
            int Staff(BuildingKind type)=>sites.Where(b=>b.Kind==type).Sum(b=>sim.Workers(b.Id));
            snapshots.Add(new {
                Seed=seed,Strategy=strategy,Day=day,Age=sim.CurrentAge(2),Residents=sim.Population(2),
                Cash=Math.Round(store.Treasury,2),Rate=sim.EffectiveWageTax(2),Tax=Math.Round(store.Money.LastTax,2),
                Upkeep=Math.Round(store.Money.LastUpkeep,2),Queue=string.Join("/",store.Research.Queue),Payroll=Math.Round(store.Money.LastPayroll,2),
                Missing=Math.Round(store.MissedPay?.Sum(p=>p.Amount)??0,2),ShortDays=miss[2],
                Traders=Staff(BuildingKind.Marketplace),Income=Math.Round(store.Money.LastMarketIncome,2),
                MarketLocked=sim.BuildLock(2,BuildingKind.Marketplace)!=null,
                Wood=(int)store.Amount(Resource.Wood),Stone=(int)store.Amount(Resource.Stone),
                TimberCrew=Staff(BuildingKind.LumberCamp),StoneCrew=Staff(BuildingKind.Quarry),
                Cloth=(int)store.Amount(Resource.Textiles),Cut=V("cut"),Sold=V("sold"),Rack=V("rack"),
                Food=(int)store.Amount(Resource.Food),MealGaps=meals[2]
            });
        }
        else if(args[4]=="1")
        {
            var guild=sim.State.Nations[0];
            var ledger=guild.Money;
            double missing=guild.MissedPay?.Sum(p=>p.Amount)??0;
            if(missing>0){shortGold+=missing;paydays++;}
            else lastPaid=day;
            if(daily || day%24==0)
            {
                var active=programme?.GetValue(guild.Seat);
                var sites=sim.State.Buildings.Values.Where(b=>b.Nation==0).ToArray();
                if(args[8]=="1")
                {
                    if(cancelled!=null)
                    {
                        cancelled=AdvanceCopy(cancelled,day);
                        if(relocated!=null)relocated=AdvanceCopy(relocated,day);
                        if(cancelled.Day!=sim.Day || relocated!=null && relocated.Day!=sim.Day)
                            throw new InvalidDataException("Market comparison fell out of step.");
                        if(missing>0)controlMiss++;
                        if(cancelled.State.Nations[0].MissedPay is {Count:>0})cancelMiss++;
                        if(relocated?.State.Nations[0].MissedPay is {Count:>0})moveMiss++;
                    }
                    else
                    {
                        var work=sites.FirstOrDefault(b=>b.Kind==BuildingKind.Marketplace && !b.Complete &&
                            b.Progress==0 && sim.Workers(b.Id)>0);
                        if(work==null)stalled=stallId=0;
                        else
                        {
                            stalled=stallId==work.Id?stalled+1:1;
                            stallId=work.Id;
                            if(stalled>=10 && day%6==0 && missing>0)
                            {
                                var state=sim.Save();
                                cancelled=Simulation.Load(rules,state);
                                if(!cancelled.Cancel(0,stallId))throw new InvalidDataException("Could not cancel the stalled market.");
                                var alternate=Simulation.Load(rules,state);
                                if(!alternate.Cancel(0,stallId))throw new InvalidDataException("Cancellation did not repeat.");
                                for(int spot=0;spot<200;spot++)
                                {
                                    var pos=guild.Capital+Point.Polar(spot*2.399963f,5+3*MathF.Sqrt(spot));
                                    if(pos.DistanceTo(work.Position)<10 ||
                                        !alternate.Place(0,BuildingKind.Marketplace,pos,out _))continue;
                                    relocated=alternate;
                                    newSite=alternate.State.Buildings.Values.Single(b=>b.Nation==0 &&
                                        b.Kind==BuildingKind.Marketplace && b.Position.DistanceTo(pos)<.01f).Id;
                                    break;
                                }
                                branchDay=day;
                                if(!sim.State.Buildings.ContainsKey(stallId) || sim.Save()!=state)
                                    throw new InvalidDataException("A market comparison changed the original.");
                            }
                        }
                    }
                }
                var markets=sites.Where(b=>b.Kind==BuildingKind.Marketplace).ToArray();
                snapshots.Add(new {
                    Seed=seed, Strategy=strategy, Day=day, Age=sim.CurrentAge(0), Residents=sim.Population(0),
                    Comparison=cancelled==null?null:new {branchDay,stallId,newSite,controlMiss,cancelMiss,
                        moveMiss=relocated==null?(int?)null:moveMiss,cancelMarkets=Sites(cancelled),
                        moveMarkets=relocated==null?(int?)null:Sites(relocated),
                        movedComplete=relocated?.State.Buildings.GetValueOrDefault(newSite)?.Complete},
                    ShortDays=paydays, YearUnpaid=Math.Round(shortGold,2), LastPaidDay=lastPaid,
                    Cash=Math.Round(guild.Treasury,2), Payroll=Math.Round(ledger.LastPayroll,2),
                    Missing=Math.Round(missing,2), WorkersShort=guild.MissedPay?.Count(p=>!p.Upkeep)??0,
                    Markets=markets.Count(b=>b.Complete), Traders=markets.Where(b=>b.Complete).Sum(b=>sim.Workers(b.Id)),
                    Income=Math.Round(ledger.LastMarketIncome,2), MarketLock=sim.BuildLock(0,BuildingKind.Marketplace),
                    MarketSites=markets.Count(b=>!b.Complete),Unfinished=sites.Count(b=>!b.Complete),
                    OtherSites=sites.Count(b=>!b.Complete && b.Kind!=BuildingKind.House),
                    Food=(int)guild.Amount(Resource.Food),Rate=Math.Round(sim.EffectiveWageTax(0),3),
                    WageTax=Math.Round(ledger.LastTax,2),Upkeep=Math.Round(ledger.LastUpkeep,2),
                    Programme=active?.GetType().GetProperty("Start")?.GetValue(active),
                    Actions=guild.Seat.Acted, Commissions=guild.Seat.Read("commissions"),
                    Wood=(int)guild.Amount(Resource.Wood), Stone=(int)guild.Amount(Resource.Stone)
                });
                if(day%24==0){paydays=0;shortGold=0;}
            }
        }
        // Measure before the scheduled round trip. This sample belongs
        // to the isolated probe, never to a live or displayed campaign.
        if(sample && day%24==0)
        {
            var live=GC.GetTotalMemory(true);
            memory.Add(new {Seed=seed,Strategy=strategy,Year=day/24,
                ManagedBytes=live,AllocatedBytes=GC.GetTotalAllocatedBytes(),
                Residents=sim.State.Citizens.Count,Buildings=sim.State.Buildings.Count,
                Events=sim.State.History.Count,Terms=sim.State.Nations.Sum(n=>n.Ministry.History.Count)});
        }
        if(day%6==0)
        {
            string Balances(Simulation g)=>JsonSerializer.Serialize(g.State.Nations.Take(count).Select(country=>
                new {country.Treasury,Notes=accountKey?.GetValue(country.Money),Collection=collection?.GetValue(country.Money)}));
            var prior=args[4]=="3"?Balances(sim):null;
            var copy=Simulation.Load(rules,sim.Save());
            if(prior!=null && Balances(copy)!=prior)
                throw new InvalidDataException($"Account or note changed on {seed} day {day}.");
            if(sim.InspectCollection(2)!=copy.InspectCollection(2))
                throw new InvalidDataException($"Collection changed on {seed} day {day}.");
            sim=copy;
        }
    }
    if(args[4]=="3")
    {
        if(unpaid.Sum()!=allMiss || hungry.Sum()!=allMeals)throw new InvalidDataException("Incomplete daily totals.");
        for(int i=0;i<count;i++)
            snapshots.Add(new { Seed=seed,Strategy=strategy,Number=courts[i].Value.CatalogueNumber,
                Government=courts[i].Value.Name,Collections=collections[i],Gifts=Math.Round(gifts[i],3),ShortPay=unpaid[i],WageDays=shortOnWages[i],FirstShort=first[i],
                FirstAge=firstAge[i],LastShort=last[i],BeforeTrade=beforeMarket[i],AtSaleCap=saleCap[i],NoSale=dry[i],
                Unpaid=Math.Round(debt[i],2),Upkeep=Math.Round(lost[i],2),Peak=Math.Round(peak[i],2),
                MarketAvailable=unlock[i],FirstTrade=traded[i],MealGaps=hungry[i],FirstGap=hunger[i],Nutrition=shortages[i],Memory=i==0 && sample?memory:null,
                SoldierDeficitDays=args[7]=="1"?(int?)guardDays[i]:null,
                CivilianDeficitDays=args[7]=="1"?(int?)civilianDays[i]:null,
                PeakSoldiers=args[7]=="1"?(int?)peakGuards[i]:null,
                TemporaryTaxDays=ordinaryRate!=null?(int?)limitedDays[i]:null,
                LastTemporaryDay=ordinaryRate!=null?(int?)lastLimited[i]:null,
                LateTemporaryDays=ordinaryRate!=null?(int?)lateLimited[i]:null,
                FinalTax=sim.State.Nations[i].Tax,
                Sales=i==2?sim.State.Nations[i].Seat.Read("sold"):0,FirstFullSet=i==2?firstAward:0,
                BothBacked=i==3?firstBacking:0,CompletedFairs=i==3?sim.State.Nations[i].Seat.Read("completedFairs"):0,
                Issued=Flow(sim.State.Nations[i],"Issued"),Repaid=Flow(sim.State.Nations[i],"Repaid"),
                FirstIssue=firstIssue[i],LastIssue=lastIssue[i],LastRedemption=lastRedemption[i],
                PeakPrincipal=peakNotes[i],OutstandingDays=outstandingDays[i],
                ShortBeforeStudy=preStudy[i],ShortWithLowTrust=lowTrust[i],Cleared=finalPayment[i],
                Year16Debt=years>=16?(long?)debt16[i]:null,
                Year12Debt=years>=12?(long?)day288Debt[i]:null,Year12Miss=years>=12?(int?)day288Miss[i]:null,
                Year12Gaps=years>=12?(int?)day288Gaps[i]:null,Cash=Math.Round(sim.State.Nations[i].Treasury,2),
                Debt=Flow(sim.State.Nations[i],"Principal"),Residents=sim.Population(i),Age=sim.CurrentAge(i),Honours=sim.State.Nations[i].Seat.Honours.Count });
    }
    if(args[4]!="0")
    {
        foreach(var year in snapshots)Console.WriteLine(JsonSerializer.Serialize(year));
        continue;
    }
    var final=sim.State.Nations[2];
    var merchant=sim.State.Nations[3];
    Console.WriteLine(JsonSerializer.Serialize(new {
        Seed=seed, Strategy=strategy, Sales=final.Seat.Read("sold"), Seasons=final.Seat.Read("seasons"),
        FirstFullSet=firstAward, ShortPay=miss[2], MealGaps=meals[2], Residents=sim.Population(2),
        Orders=string.Join("/",orders), Mismatched=noPattern, WithoutBuyer=noBuyer, Empty=empty,
        ShopAccess=shopMarket,FirstShortDay=firstMiss,AllMealGaps=allMeals,
        Mended=final.Seat.Read("mended"),RepairFees=final.Seat.Read("repairFees"),Permits=merchant.Seat.Read("permits"),
        HouseOne=merchant.Seat.Read("standDone1"),HouseTwo=merchant.Seat.Read("standDone2"),
        GuildShortPay=miss[0], GuildMeals=meals[0], GuildResidents=sim.Population(0), AllShortPay=allMiss, MarketLocked=locked[3],
        RepairShifts=sim.State.Nations[4].Seat.Read("repairs"), SoftwareRisk=sim.State.Nations[4].Seat.Read("risk"),
        DividendA=sim.State.Nations[5].Seat.Read("paid0"), DividendB=sim.State.Nations[5].Seat.Read("paid1"),
        Years=years, MarketAvailable=marketAvailable, FirstFair=firstFair, FirstComplete=firstComplete,
        BothBacked=firstBacking, CompletedFairs=merchant.Seat.Read("completedFairs"),
        RepublicAge=sim.CurrentAge(3), Fairs=merchant.Seat.Read("fairs"), Journeys=merchant.Seat.Read("journeys")
    }));
}
'@
Invoke-SeatPreviewCheck -Source $source -Versions $Build -Run {
    param($sdk,$hosts,$directory)
    $runner=$hosts[$Build]
    $mode=if($GuildLedger){1}elseif($ShopLedger){2}elseif($Accounts){3}else{0}
    $multiplier=if($Daily){24*$Years}elseif($GuildLedger){$Years}elseif($ShopLedger){24*$Years}elseif($Accounts){20}else{1}
    $rows=@(& $sdk $runner $directory ($maps -join ',') ($Strategy -join ',') $Years $mode ([int]$Timeless.IsPresent) ([int]$Daily.IsPresent) ([int]$Nutrition.IsPresent) ([int]$CompareMarkets.IsPresent) ([int]$TrackMemory.IsPresent))
    if ($LASTEXITCODE -or $rows.Count -ne $maps.Count*$Strategy.Count*$multiplier){throw 'Incomplete trade trial'}
    foreach ($row in $rows) {
        $result=$row | ConvertFrom-Json
        if($GuildLedger -and !$CompareMarkets){$result.PSObject.Properties.Remove('Comparison')}
        if($Nutrition -and $result.Nutrition.Count -ne $result.MealGaps){throw 'Daily meal log diverged from the account.'}
        if($Accounts -and !$TrackMemory){$result.PSObject.Properties.Remove('Memory')}
        if($Accounts -and !$Nutrition){$result.PSObject.Properties.Remove('Nutrition')}
        $result
    }
}
