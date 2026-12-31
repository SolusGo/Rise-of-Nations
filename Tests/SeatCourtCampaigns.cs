using System.Globalization;
using System.Text.Json;

namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Six unmodified starts with the new courts as neighbours. Contested
    // hearings and military honours must be earned in the running world.
    internal static void CheckHighlandCampaigns(Balance rules)
    {
        CheckCourtCampaigns(rules,1,3,17060);
        CheckCourtCampaigns(rules,121,15,17100);
        CheckCourtCampaigns(rules,136,15,17120);
        CheckCourtCampaigns(rules,151,15,17140);
        CheckCourtCampaigns(rules,166,13,17160);
        CheckCourtCampaigns(rules,179,12,17180);
    }
    internal static void CheckFrontierCampaigns(Balance rules)
    {
        // The rest of the catalogue plays with its neighbours at ordinary
        // funding. Keep each seed disjoint, including the final short batch.
        for(int first=191;first<=765;first+=20)
            CheckCourtCampaigns(rules,first,Math.Min(20,766-first),17200+first-191);
    }
    internal static void CheckCommonsCampaigns(Balance rules)
    {
        CheckCourtCampaigns(rules,81,20,17000);
        CheckCourtCampaigns(rules,101,20,17020);
    }
    internal static void CheckMinistryCampaigns(Balance rules)
    {
        CheckCourtCampaigns(rules,56,11,16900);
        CheckCourtCampaigns(rules,67,14,16920);
    }
    internal static void CheckBallotCampaigns(Balance rules)=>CheckCourtCampaigns(rules,36,20,16820);
    internal static void CheckDistrictCampaigns(Balance rules)=>CheckCourtCampaigns(rules,18,18,16800);
    internal static void CheckGuildPayroll(Balance rules)
    {
        var tim=RuralStart(rules,191,food:true);
        var n=tim.State.Nations[0];
        if(tim.Plan(n,BuildingKind.Granary,n.Capital,true))
            throw new InvalidOperationException("An Ages-only building was planned in Timeless.");
        if(tim.GuildWork(n,tim.NationalSites(0).ToList(),false)!=default)
            throw new InvalidOperationException("A player's staff priorities were overridden.");
        CheckCourtCampaigns(rules,191,20,17200,4,true);
    }

    internal static void CheckCourtCampaigns(Balance rules,int first=4,int count=14,int baseSeed=16700,int years=1,bool payroll=false)
    {
        var courts=rules.Nations.Governments.Where(p=>p.Value.CatalogueNumber>=first&&p.Value.CatalogueNumber<first+count)
            .OrderBy(p=>p.Value.CatalogueNumber).ToArray();
        if(courts.Length!=count)throw new InvalidOperationException("Court roster mismatch.");
        static string Snapshot(Nation n)=>JsonSerializer.Serialize(new{n.Seat,n.Leader,n.Ministry,n.Stock,n.TreasuryRemainder});
        int starts=0,acted=0;
        int wages=0,meals=0,approved=0;
        foreach(int offset in payroll?new[]{0,31,62,93,124,155}:new[]{1,5,8,11,14,0})
        {
            int age=payroll?0:offset;
            int seed=baseSeed+offset;
            bool local=age is 1 or 8 or 14;
            var profiles=rules.Nations.CampaignProfiles(count,seed,false);
            for(int i=0;i<count;i++)
            {
                var traits=new List<NationTrait>();
                foreach(var t in courts[i].Value.SignatureTraits)
                    if(traits.Count<4&&traits.All(x=>rules.Nations.Compatible(t,x)))traits.Add(t);
                profiles[i]=profiles[i] with{Government=courts[i].Key,Traits=traits.ToArray()};
            }
            var sim=New(rules,seed,profiles,new WorldSettings(MapSize.Huge,count,Diplomacy:true,
                Ages:age==0?null:new AgesSettings(Start:age),Food:new FoodSettings(),Seasons:true,
                LocalStores:local,LivingPopulation:true,CharterVictories:true,RoyalLegacy:true),true);
            var data=Enumerable.Range(0,count).Select(_=>new CampaignSample()).ToArray();
            int waiting=0,ready=0,delayed=0;
            for(int day=1;day<=CampaignDate.DaysPerYear*years;day++)
            {
                sim._auditDecision=(n,o)=>{
                    if(n.Id>=count)return;
                    var row=data[n.Id];
                    if(row.Last>=sim.Day)throw new InvalidOperationException("Two decisions in one day.");
                    row.Last=sim.Day;row.Actions++;row.Fees+=o.Gold;row.Choices.Add(o.Id);
                };
                for(int step=0;step<(int)(rules.TickRate*rules.SecondsPerDay);step++)sim.Advance();
                if(sim.Day!=day+1)throw new InvalidOperationException("Court calendar diverged.");
                foreach(var n in sim.State.Nations.Take(count))
                {
                    var row=data[n.Id];
                    n.Seat.Validate(sim.Day,first+n.Id);
                    if(n.Treasury<0||!double.IsFinite(n.Treasury))throw new InvalidOperationException("Invalid treasury.");
                    if(n.MissedPay is {Count:>0})row.Shortfalls++;
                    if(n.MealCoverage<.98f)row.ShortMeals++;
                    if(sim.SeatOptions(n.Id).Crisis!=null){row.CrisisDays++;row.Crisis=true;}
                    else if(row.Crisis){row.Recoveries++;row.Crisis=false;}
                }
                if(years>1)
                {
                    var account=sim.State.Nations[0].Seat;
                    var plan=sim.InspectGuild(0)!;
                    var shop=sim.State.Nations[2].Seat;
                    int V(string key)=>shop.Read(key);
                    if(V("cut")!=V("sold")+V("relief")+V("rack")+V("unsold")+V("discarded")+(V("preview")>0?2:0))
                        throw new InvalidOperationException($"Missing garment on {seed}, day {day}.");
                    if(seed==17200 && day==31 && account.Read("commissions")<3)
                        throw new InvalidOperationException("Timeless Guild failed to staff a third contract.");
                    if(plan.Required==0 && account.Read("town")!=0)
                    {
                        if(account.Read("jury")<account.Read("threshold"))delayed++;
                        else if(plan.Houses==0 && plan.Roads<2 && plan.Civic==0)waiting++;
                        else ready++;
                    }
                    if(plan.Delivered>plan.Required || plan.Legacy)
                        throw new InvalidOperationException("Unexpected commission record in a new campaign.");
                }
                if(years>1 && day%CampaignDate.DaysPerYear==0)
                {
                    var guild=sim.State.Nations[0];var account=guild.Seat;
                    var fleet=sim.State.Nations[1].Seat;
                    var family=sim.State.Nations[3].Seat;
                    Console.WriteLine(string.Join("|","Merchant",seed,day,family.Read("fairs"),family.Read("completedFairs"),
                        family.Read("fairSales"),family.Read("lostBundles"),family.Read("journeys"),
                        family.Read("backed1"),family.Read("backed2"),family.Read("charters"),family.Honours.Count));
                    Console.WriteLine(string.Join("|","Fleet",seed,day,fleet.Read("generation"),fleet.Read("proven"),
                        fleet.Read("civilian"),fleet.Read("military"),fleet.Read("circuits"),fleet.Read("inspections"),
                        fleet.Read("lapsed"),data[1].Shortfalls,fleet.Honours.Count));
                    if(fleet.Read("deliveries")!=fleet.Read("military")+fleet.Read("civilian") ||
                        fleet.Read("serviced")>fleet.Read("deliveries"))
                        throw new InvalidOperationException("Vehicle ledger mismatch.");
                    var fashion=sim.State.Nations[2].Seat;
                    int F(string key)=>fashion.Read(key);
                    Console.WriteLine(string.Join("|","Fashion",seed,day,F("woven"),F("cut"),F("sold"),F("relief"),
                        F("unsold"),F("discarded"),F("rack"),F("packed"),F("launches"),F("seasons"),F("receipts"),
                        data[2].Shortfalls,data[2].ShortMeals,fashion.Honours.Count));
                    var works=sim.InspectGuild(0)!;
                    Console.WriteLine(string.Join("|","Guild",seed,day,account.Read("commissions"),account.Read("rejected"),
                        account.Read("models"),account.Read("amendments"),data[0].Actions,data[0].Shortfalls,data[0].CrisisDays,
                        guild.Treasury.ToString("0.##",CultureInfo.InvariantCulture),guild.Ministry.Current?.Term,
                        works.Contract,works.Delivered,works.Required,guild.Seat.Honours.Count,
                        waiting,ready,delayed,account.Read("town"),account.Read("jury"),account.Read("threshold")));
                }
                if(years>1 && seed==17208 && day==31 && (sim.Beds(0)<30 || sim.State.Nations[0].Seat.Read("commissions")<2))
                    throw new InvalidOperationException("A local home stalled while its lumber camp lay idle.");
                if(day%6!=0)continue;
                var copy=Load(rules,sim.Save());
                foreach(var n in sim.State.Nations.Take(count))
                {
                    var next=copy.State.Nations[n.Id];
                    if(Snapshot(n)!=Snapshot(next)||sim.Population(n.Id)!=copy.Population(n.Id)||
                       sim.CurrentAge(n.Id)!=copy.CurrentAge(n.Id))
                        throw new InvalidOperationException($"Court {n.Seat.Number} changed on reload in {seed} on day {day}.");
                }
                sim=copy;
            }
            if(payroll)
            {
                var guild=sim.State.Nations[0];
                wages+=data[0].Shortfalls;meals+=data[0].ShortMeals;
                if(guild.Seat.Read("commissions")>=3)approved++;
                Console.WriteLine(string.Join("|","Payroll",seed,data[0].Shortfalls,data[0].ShortMeals,
                    data.Sum(x=>x.Shortfalls),data.Sum(x=>x.ShortMeals),guild.Seat.Read("commissions"),
                    guild.Seat.Read("rejected"),sim.Population(0),sim.Beds(0)));
                if(seed==17200 && data[0].Shortfalls>13)
                    throw new InvalidOperationException("Guild payroll exceeded the pre-regression count.");
            }
            foreach(var n in sim.State.Nations.Take(count))
            {
                var row=data[n.Id];
                starts++;if(row.Actions>0)acted++;
                if(n.Seat.Number==4&&(!row.Choices.Contains("auction")||n.Seat.Read("bidWins")==0||
                    n.Seat.Read("awardsPaid")<n.Seat.Read("bidWins")))
                    throw new InvalidOperationException($"No settled patrician tender on seed {seed}.");
                Console.WriteLine(string.Join(",",n.Seat.Number,age,seed,local,row.Actions,row.Fees,
                    n.Treasury.ToString("0.##",CultureInfo.InvariantCulture),row.Shortfalls,row.ShortMeals,row.CrisisDays,row.Recoveries,
                    n.Seat.Honours.Count,sim.Population(n.Id),string.Join(" ",row.Choices.Order(StringComparer.Ordinal))));
            }
        }
        if(starts!=count*6||acted<count*3)throw new InvalidOperationException("Fewer than half of the courts took decisions.");
        if(payroll && (wages>=105 || meals>0 || approved<6))
            throw new InvalidOperationException($"Guild regression · {wages} short paydays, {meals} meal gaps, {approved}/6 portfolios.");
        string reloads=years==1?"four":(4*years).ToString(CultureInfo.InvariantCulture);
        Console.WriteLine($"Court campaigns · {starts} starts, {acted} acted, {reloads} reloads per country.");
    }
}
