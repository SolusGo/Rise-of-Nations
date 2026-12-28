namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Observe unassisted investment independently of the controlled recipe test.
    // A factory cannot be expected when an economy lacks fuel, metals or a grid.
    internal static void ObserveFoodIndustry(Balance rules)
    {
        foreach(int seed in new[]{43,47})
        foreach(bool local in new[]{false,true})
        {
            var sim=New(rules,seed,world:new WorldSettings(Nations:3,LocalStores:local,Seasons:true,
                Diplomacy:true,Food:new(),Ages:new(16,16,true,.25f)),allComputer:true);
            int rich=0,foundry=0,starters=0,kiln=0,mines=0,quarry=0;
            int plantDays=0,gridDays=0,crewDays=0,affordable=0,annexDays=0,shortDays=0;
            int activeDays=0,poweredBatches=0,meals=0;
            var pickups=new HashSet<(int Id,long Tick)>();
            var counts=new Dictionary<int,int>();
            var recipes=new HashSet<string>();
            var installations=new HashSet<FoodFacility>();
            for(int day=1;day<=240;day++)
            {
                while(sim.Day==day)
                {
                    sim.Advance();
                    if(local && sim.Tick%rules.TickRate==0)
                        foreach(var person in sim.State.Citizens.Values)
                            if(person.Freight is {Loaded:true,Workshop.Ingredient:not null} shipment)
                                pickups.Add((person.Id,shipment.LoadedTick));
                    if(sim.Tick%rules.TickRate==0)
                        foreach(var (id,workshop) in sim.Food.Workshops)
                        {
                            if(workshop.Batches<=counts.GetValueOrDefault(id))continue;
                            counts[id]=workshop.Batches;
                            recipes.Add(workshop.LastRecipe);
                            var recipe=FoodWorks.Recipes.Single(r=>r.Id==workshop.LastRecipe);
                            if(FoodWorks.Facilities[recipe.Facility].Power)poweredBatches++;
                            if(recipe.Output==FoodKind.FabricatedMeals)meals+=(int)recipe.Yield;
                        }
                }
                foreach(var n in sim.State.Nations.Where(n=>!n.AbsorbedBy.HasValue))
                {
                    if(n.MealCoverage<.99f)shortDays++;
                    var sites=sim.State.Buildings.Values.Where(b=>b.Nation==n.Id && b.Complete && b.Health>0).ToArray();
                    if(sites.Any(b=>b.Kind==BuildingKind.Foundry))foundry++;
                    if(sites.Any(b=>b.Kind==BuildingKind.CharcoalKiln))kiln++;
                    if(sites.Any(b=>b.Kind==BuildingKind.IronMine))mines++;
                    if(sites.Any(b=>b.Kind==BuildingKind.Quarry))quarry++;
                    if(n.CanAfford(sim.Rules.Buildings[BuildingKind.PowerStation].Cost))rich++;
                    if(n.CanAfford(sim.Rules.Buildings[BuildingKind.Foundry].Cost))starters++;
                    var grid=sites.Where(b=>b.Kind is BuildingKind.PowerStation or BuildingKind.Substation).ToArray();
                    if(grid.Any(b=>b.Kind==BuildingKind.PowerStation))plantDays++;
                    var kitchens=sites.Where(b=>KitchenSite(b) && sim.Food.Workshops.ContainsKey(b.Id)).ToArray();
                    foreach(var b in kitchens)installations.UnionWith(sim.Food.Workshops[b.Id].Installed);
                    var nearby=kitchens.Where(b=>grid.Any(s=>s.Position.DistanceTo(b.Position)<=sim.GridReach(s))).ToArray();
                    if(nearby.Length==0)continue;
                    gridDays++;
                    if(sim.KitchenCandidates(n).Any())crewDays++;
                    if(nearby.Any(b=>sim.AdditionProblem(n.Id,b,FoodFacility.FertiliserPlant)==null))affordable++;
                    if(nearby.Any(b=>sim.Food.Workshops[b.Id].Installed.Any(f=>FoodWorks.Facilities[f].Power)))annexDays++;
                    if(nearby.Any(b=>sim.FoodGridLoad(b)&&sim.Connected(b)&&sim.OnDuty(b)))activeDays++;
                    if(local && day%30==0)
                    {
                        foreach(var b in nearby)
                        {
                            var w=sim.Food.Workshops[b.Id];
                            string goods=string.Join("/",new[]{FoodKind.Compost,FoodKind.Fertiliser,FoodKind.Seeds,FoodKind.Algae,FoodKind.HydroponicProduce}.Select(k=>sim.FoodStock(n.Id,b.Id,k).ToString("0.#")));
                            Console.WriteLine($"D{day} N{n.Id} {b.Kind}#{b.Id} {string.Join(',',w.Installed)} crew {sim.Workers(b.Id)} power {sim.Connected(b)} nearby tools {sim.AvailableNearby(n.Id,Resource.Tools,sim.BuildingEntrance(b)):0.#} compost/fertiliser/seeds/algae/greens {goods} free {sim.FoodSpace(n.Id,b.Id):0} {w.LastRecipe} {w.Reason}");
                        }
                        foreach(var station in grid)
                            Console.WriteLine($"D{day} N{n.Id} station {station.Id} workers {sim.Workers(station.Id)} duty {sim.OnDuty(station)} operations {station.Design?.Operations} {station.Design?.Block}");
                    }
                }
            }
            Console.WriteLine($"Seed {seed} local {local} · staffed grid nation-days {activeDays}, ingredient loads observed {pickups.Count}, powered batches {poweredBatches}, fabricated meals {meals}.");
            Console.WriteLine($"Costs {seed} {local} · quarry {quarry}, iron {mines}, kiln {kiln}, foundry {foundry}, can afford foundry {starters}, can afford grid {rich}. End wood/stone/iron/fuel/steel/tools/gold "+string.Join("  ",sim.State.Nations.Select(n=>string.Join('/',new[]{Resource.Wood,Resource.Stone,Resource.Iron,Resource.Fuel,Resource.Steel,Resource.Tools,Resource.Gold}.Select(k=>(int)n.Amount(k))))));
            Console.WriteLine($"Seed {seed}, local {local}, nation-days with plant {plantDays}, nearby grid {gridDays}, available builder {crewDays}, fertiliser order possible {affordable}, electric annex {annexDays}, short meals {shortDays}. Annexes {string.Join(',',installations.Order())}. Recipes {string.Join(',',recipes.Order())}.");
            if(sim.State.Nations.Any(n=>sim.Population(n.Id)==0&&!n.AbsorbedBy.HasValue)||recipes.Count==0)
                throw new InvalidOperationException("Final Age population or processing collapsed.");
        }
    }

    // Start one paid sale and agree local freight access. Remove ready supplies
    // on day 16 and declare war on day 96. All other decisions are autonomous.
    internal static void VerifyFoodEndgame(Balance rules)
    {
        foreach(bool local in new[]{false,true})
        {
            var game=New(rules,42,world:new WorldSettings(Nations:3,LocalStores:local,Seasons:true,Diplomacy:true,
                Food:new FoodSettings{StartingLivestock=true},Ages:new(14,16,true,.25f)),allComputer:true);
            var entered=new int[3];
            var prepared=new HashSet<string>();
            var goals=new HashSet<HerdGoal>();
            int below=0,soldiers=0,shortSoldiers=0,companyDays=0,recovered=0,daysLow=0,peakHerd=0,warDays=0,paid=0;
            float service=0,imports=0,removed=0;
            if(local)
            {
                var pact=game.ProposeTreaty(1,0,TreatyKind.FreightAccess,24);
                if(pact.Offer==null||game.AnswerTreaty(0,pact.Offer.Id,true)!=null)throw new Exception("Could not open freight passage");
            }
            string dispatch=game.SendFood(0,1,FoodKind.Provisions,4);
            var contract=game.State.Citizens.Values.FirstOrDefault(c=>c.Freight?.Contract!=null)?.Freight?.Contract;
            game.Notified+=notice=>{if(notice.Text.StartsWith("Import · "))paid++;};
            Console.WriteLine($"Endgame local {local} · {dispatch} quoted {contract?.Price*4:0.00} gold");
            const int lossDay=16;
            for(int day=1;day<=192;day++)
            {
                if(day==96)Console.WriteLine("War 0 v 2 · "+(game.DeclareWar(0,2,"Border dispute",true)??"declared"));
                while(game.Day==day)
                {
                    // Remove ready, unreserved food immediately before a daily meal.
                    if(day==lossDay && game.Tick+1==(long)(lossDay*rules.TickRate*rules.SecondsPerDay))
                        foreach(var store in game.Food.Stores.Values.Where(s=>s.Nation==1).ToArray())
                            foreach(var kind in store.Lots.Select(l=>l.Kind).Distinct().Where(k=>FoodCatalog.Get(k).Edible).ToArray())
                                removed+=game.TakeFood(1,store.Site,kind,game.FoodStock(1,store.Site,kind));
                    game.Advance();
                    if(game.Tick%rules.TickRate!=0)continue;
                    foreach(var w in game.Food.Workshops.Values)
                        if(w.LastRecipe.Length>0)prepared.Add(w.LastRecipe);
                }
                if(game.MayFight(0,2))warDays++;
                foreach(var n in game.State.Nations.Where(n=>n.AbsorbedBy==null && game.Population(n.Id)>0))
                {
                    if(n.Id<entered.Length&&entered[n.Id]==0 && game.CurrentAge(n.Id)==16)entered[n.Id]=day;
                    if(n.MealCoverage<.99f)below++;
                    if(n.Id==1 && day>=lossDay)
                    {
                        if(n.MealCoverage<.95f)daysLow++;
                        else if(daysLow>0 && recovered==0 && n.MealCoverage>=.99f)recovered=day;
                    }
                    var p=game.FoodPlan(n.Id);
                    service+=p.Service;
                    imports+=p.History.LastOrDefault()?.Imports??0;
                }
                foreach(var h in game.Food.Herds.Values.Where(h=>h.Count>0))goals.Add(h.Goal);
                peakHerd=Math.Max(peakHerd,game.Food.Herds.Values.Sum(h=>h.Count));
                foreach(var soldier in game.State.Citizens.Values.Where(c=>c.Unit!=null && c.Health>0))
                {
                    soldiers++;
                    if(soldier.MealDeficit>.01f)shortSoldiers++;
                }
                companyDays+=game.State.Companies.Values.Count(c=>!c.Archived);
                if(day%24==0)
                {
                    Console.WriteLine($"Day {day} · "+string.Join(" / ",game.State.Nations.Select(n=>
                        $"N{n.Id} age {game.CurrentAge(n.Id)} pop {game.Population(n.Id)} food {n.Amount(Resource.Food):0} herd {game.Food.Herds.Values.Where(h=>h.Nation==n.Id).Sum(h=>h.Count)} research {n.Research.Completed.Count}")));
                    foreach(var n in game.State.Nations.Where(n=>local && day>=72 && game.CurrentAge(n.Id)<16))
                    {
                        var queue=n.Research.Queue.FirstOrDefault();
                        if(queue==null)continue;
                        var point=game.ResearchLocation(n.Id,game.Rules.Technologies[queue].Facility);
                        var stores=game.State.Buildings.Values.Where(b=>b.Nation==n.Id&&game.DepotCapacity(b,Resource.Stone)>0).ToArray();
                        int nearest=stores.Length==0?-1:(int)stores.Min(b=>game.BuildingEntrance(b).DistanceTo(point));
                        Console.WriteLine($"N{n.Id} {game.StudySummary(n.Id)}, stone {n.Amount(Resource.Stone):0.0}, depot {nearest}m, pending {game.State.Citizens.Values.Count(c=>c.Nation==n.Id&&c.Freight?.ResearchProject!=null)}, next load {game.NextResearchLoad(n.Id)}");
                    }
                }
            }
            var annexes=game.Food.Workshops.Values.SelectMany(w=>w.Installed).Distinct().Order();
            Console.WriteLine($"Local {local} · Age 16 entered {string.Join(',',entered)}, removed {removed:0.#} food day {lossDay}, reduced service {daysLow} days, first recovery {recovered}. {below} nation-days below 99%, {imports:0.#} imports, {paid} paid shipments, {warDays} war days, {companyDays} company-days, {service:0.#} military food, {shortSoldiers}/{soldiers} short soldier-days, peak herd {peakHerd}, goals {string.Join(',',goals.Order())}, annexes {string.Join(',',annexes)}, recipes {string.Join(',',prepared.Order())}.");
            foreach(var n in game.State.Nations.Where(n=>game.CurrentAge(n.Id)<16))
                Console.WriteLine(game.StudySummary(n.Id));
            if(!local && !prepared.Contains("fabricate"))throw new InvalidOperationException("Paid AI food chain did not reach fabrication.");
            if(entered.Any(d=>d==0) || contract is not {Price:>0} || paid<2 || imports<=0 ||
                removed<=0 || daysLow==0 || recovered==0 || recovered>lossDay+12 || below>58 ||
                warDays==0 || soldiers==0 || service<=0 || shortSoldiers>soldiers*.1f ||
                peakHerd<3 || goals.Count<2 || !annexes.Any() ||
                !FoodWorks.Recipes.Any(r=>r.Facility!=FoodFacility.Hearth && prepared.Contains(r.Id)))
                throw new InvalidOperationException("Endgame did not sustain research, recovery, trade, agriculture and military supply.");
        }
    }
}
