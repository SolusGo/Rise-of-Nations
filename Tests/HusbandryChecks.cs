using Sovereign.Core;
public static class HusbandryChecks
{
    public static void Run(Balance rules)
    {
        foreach (bool local in new[]{false,true}) Simulation.VerifyHusbandry(rules,local);
        Simulation.VerifyStockDrives(rules);
        Simulation.VerifyStockIndustries(rules);
        Simulation.VerifyHarvestSpace(rules);
        foreach (bool local in new[]{false,true}) Simulation.VerifyColony(rules,local);
    }
}

namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
        internal static void VerifyColony(Balance rules,bool local,int scale=1)
        {
            // Scale the controlled settlement in groups of 96 people with
            // eight fields, twelve homes and six stores per group.
            var game=New(rules,42,world:new WorldSettings(MapSize.Small,1,LocalStores:local,
                Seasons:true,Ages:new AgesSettings(16,16),Food:new FoodSettings {Focus=FoodFocus.Crops}));
            var nation=game.State.Nations[0];
            var plan=game.FoodPlan(0);
            plan.Build=plan.Forage=plan.Hunt=plan.Fish=plan.Herd=false;
            Building Place(BuildingKind kind)
            {
                for(int i=0;i<1100*scale;i++)
                {
                    Point at=nation.Capital+Point.Polar(i*2.399963f,8+MathF.Sqrt(i)*1.3f);
                    if(game.PlacementProblem(0,kind,at,false)!=null)continue;
                    var site=game.AddBuilding(0,kind,at,1);
                    game.Borders.Update();
                    return site;
                }
                throw new InvalidOperationException("No colony site for "+kind);
            }
            List<Building> fields=[],stores=[];
            int start=96*scale;
            int[] hands=new int[start-5];
            int staff=0;
            for(int i=0;i<12*scale;i++)
            {
                if(i%12<8)fields.Add(Place(BuildingKind.Farm));
                if(i%12<6)stores.Add(Place(BuildingKind.Farmhouse));
                var house=Place(BuildingKind.House);
                for(int j=0;j<8 && staff<hands.Length;j++)
                {
                    var worker=game.AddCitizen(0,game.BuildingEntrance(house),20+j);
                    worker.Home=house.Id;
                    hands[staff++]=worker.Id;
                }
            }
            game.RefreshAssignments();
            game.RefreshPeople();
            game.RefreshHoldings();
            foreach(var store in stores)
                if(game.CreditFood(0,store.Id,FoodKind.Provisions,104-14/scale,1,0,false)!=104-14/scale)
                    throw new InvalidOperationException("Initial pantry could not be stocked.");
            HashSet<int> available=[..hands];
            for(int i=0;i<fields.Count;i++)
            {
                var f=fields[i];
                int count=0;
                var candidates=scale==1?hands[(i*4)..(i*4+4)]:
                    available.OrderBy(id=>game.State.Citizens[id].Position.DistanceTo(f.Position)).ToArray();
                foreach(int id in candidates)
                {
                    if(game.OrderWorkers(0,[id],f.Position,game.GatherAt(f.Position,0))==0)continue;
                    available.Remove(id);
                    if(++count==4)break;
                }
                if(count!=4)throw new InvalidOperationException($"Could not staff field {f.Id}");
            }
            float initial=nation.Amount(Resource.Food),minimum=initial,worst=1;
            int shorts=0;
            while(game.Day<=24)
            {
                int today=game.Day;
                while(game.Day==today) game.Advance();
                minimum=Math.Min(minimum,nation.Amount(Resource.Food));
                worst=Math.Min(worst,nation.MealCoverage);
                if(nation.MealCoverage<.99f)
                {
                    shorts++;
                    foreach(var group in game.State.Citizens.Values.Where(c=>c.Nation==0 && c.MealDeficit>.01f).GroupBy(MealLocation).Take(5))
                    {
                        Point here=game.State.Buildings.TryGetValue(group.Key,out var home)?game.BuildingEntrance(home):nation.Capital;
                        var eligible=stores.Where(b=>game.StoreReachable(0,here,game.BuildingEntrance(b),LocalReach)).ToArray();
                        Console.WriteLine($"Day {today} home {group.Key}: {group.Count()} missed, nearby edible {eligible.Sum(b=>game.LocalStock(b,Resource.Food)):N2}, stores {eligible.Length}/{stores.Count}, local room {eligible.Sum(b=>game.FoodSpace(0,b.Id)):N1}.");
                    }
                }
            }
            int harvests=game.Food.Fields.Values.Sum(f=>f.Harvests);
            Console.WriteLine($"Age 16, 24 days, local {local}, residents {start}->{game.Population(0)}, food {initial:0.0}->{nation.Amount(Resource.Food):0.0} min {minimum:0.0}, made {plan.History.Sum(d=>d.Made):0.0}, used {plan.History.Sum(d=>d.Eaten):0.0}, waste {plan.History.Sum(d=>d.Waste):0.0}, short days {shorts}, min service {worst:P1}, harvests {harvests}.");
            float free=local ? stores.Sum(b=>game.FoodSpace(0,b.Id)) : game.FoodSpace(0,0);
            Console.WriteLine($"Remaining {(local?"farmhouse":"national")} storage {free:0.0}, standing crops {fields.Sum(b=>b.CropStock):0.0}, fields awaiting pickup {game.Food.Fields.Values.Count(f=>f.Stage==CropStage.Harvest)}.");
            if(game.Studies(0).Age!=16 || game.Population(0)<start || !float.IsFinite(minimum) || minimum<=0 ||
                shorts!=0 || game.Food.Fields.Values.Any(f=>f.Harvests<1) || harvests<16*scale ||
                plan.History.Sum(d=>d.Made)<=plan.History.Sum(d=>d.Eaten))
                throw new InvalidOperationException("Late-Age farms failed to feed the resident population.");
        }

        internal static void VerifyHusbandry(Balance rules, bool local)
        {
            static void Check(bool success,string reason)
            {
                if (!success) throw new InvalidOperationException(reason);
            }
            var game = New(rules,42,world:new WorldSettings(LocalStores:local, Food:new FoodSettings {StartingLivestock=true}));
            var country = game.State.Nations[0];
            var farm = game.AddBuilding(0,BuildingKind.Farm,country.Capital+new Point(9,0),1);
            var pen = game.AddBuilding(0,BuildingKind.Pasture,country.Capital+new Point(0,10),1);
            var other = game.AddBuilding(0,BuildingKind.Pasture,country.Capital+new Point(-10,0),1);
            game.RefreshHoldings();
            var h = game.Food.Herds[pen.Id];
            var f = game.Food.Fields[farm.Id];
            Check(h.Adults==2 && game.Food.Herds[other.Id].Count==0 && farm.CropStock==0 && pen.CropStock==0,
                "Only one founding pair and no unearned harvest.");
            game.FoodPlan(0).Build=false;
            f.Selected=FoodKind.Potatoes;
            h.Species=StockKind.Cattle;
            h.Goal=HerdGoal.Breed;
            h.Trough=true;
            var workers = game.State.Citizens.Values.Where(c=>c.Nation==0).ToArray();
            foreach (var worker in workers)
            {
                var site = worker==workers[0] ? pen : farm;
                worker.Workplace=site.Id;
                worker.Position=site.Position;
                worker.Activity=Activity.Gathering;
            }
            game.RefreshAssignments();
            game.RefreshPeople();
            for (int i=0;i<rules.SecondsPerDay*8 && f.Stage!=CropStage.Harvest;i++) game.WorkField(farm,f);
            Check(f.Stage==CropStage.Harvest && farm.CropStock>0 && f.SavedSeeds>0,"No harvested potatoes or seed reserve.");
            game.LoadHarvest(workers[1],farm,1);
            Check(workers[1].FoodLoad==FoodKind.Potatoes,"The harvested crop lost its type.");
            for (int day=0;day<12;day++)
            {
                game.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
                game.State.LastDay=game.Day;
                game.TendHerd(pen,h);
            }
            Check(h.Adults>=3 && h.Count<=h.Housing && h.Products.GetValueOrDefault(FoodKind.Milk)>0,
                $"Missing herd growth or milk. Adults {h.Adults}, health {h.Health}, {h.Status}.");
            var stock = game.Food.Herds[other.Id];
            stock.Species=h.Species;
            int initial=h.Count;
            Check(!game.TradeStock(0,0,pen.Id,other.Id,h.Adults,0),"Transfer broke the breeding reserve.");
            Check(game.TradeStock(0,0,pen.Id,other.Id,1,0) && stock.Count==0 && h.Count+game.Food.Drives.Single().Count==initial &&
                !game.TradeStock(0,0,pen.Id,other.Id,1,0) && !game.SetHerdSpecies(0,other.Id,StockKind.Goats),
                "Transfer duplicated stock or overwrote reserved housing.");
            var drive=game.Food.Drives.Single();
            var start=drive.Position;
            game.MoveStockDrives();
            Check(drive.Position!=start && stock.Count==0,"No travel time was charged.");
            var copy = Load(rules, game.Save());
            Check(copy.Food.Herds[pen.Id].Adults==h.Adults && copy.Food.Fields[farm.Id].Crop==FoodKind.Potatoes,
                "Lost a crop or animal after reload.");
            for(int i=0;i<rules.TickRate*30 && game.Food.Drives.Count>0;i++)
            {
                game.MoveStockDrives();
                copy.MoveStockDrives();
            }
            Check(game.Food.Drives.Count==0 && copy.Food.Drives.Count==0 && h.Count+stock.Count==initial &&
                stock.Count==1 && copy.Food.Herds[other.Id].Count==1,"Livestock failed to arrive after reloading.");
            f.Soil=.2f;
            f.Stage=CropStage.Fallow;
            f.FallowUntil=game.Day+2;
            game.TendSoil(farm,f);
            Check(f.Soil>.2f,"Fallow did not restore depleted soil.");
            h.Adults=4;
            h.Young=0;
            h.Products.Clear();
            h.Pasture=h.Resting=0;
            h.Goal=HerdGoal.Emergency;
            game.FoodPlan(0).WinterFeed=false;
            game.TendHerd(pen,h);
            Check(h.Adults==3 && h.Products.GetValueOrDefault(FoodKind.RawMeat)>0,"Emergency slaughter failed on depleted pasture.");
            Console.WriteLine($"Field and breeding cycle, harvest, relocation, reserve and reload passed. Local {local}.");
            var live=New(rules,42,world:new WorldSettings(LocalStores:local,Food:new FoodSettings {Automatic=false}));
            var capital=live.State.Nations[0].Capital;
            var crop=live.AddBuilding(0,BuildingKind.Farm,capital+new Point(9,0),1);
            var barn=live.AddBuilding(0,BuildingKind.Pasture,capital+new Point(0,10),1);
            live.RefreshHoldings();
            var field=live.Food.Fields[crop.Id];
            var herd=live.Food.Herds[barn.Id];
            field.Selected=FoodKind.Potatoes;
            int[] hands=live.State.Citizens.Values.Where(c=>c.Nation==0).Select(c=>c.Id).ToArray();
            Check(live.OrderWorkers(0,hands[..2],crop.Position,live.GatherAt(crop.Position,0))==2 &&
                live.OrderWorkers(0,hands[2..],barn.Position,live.GatherAt(barn.Position,0))==3,"Manual agrarian orders rejected.");
            bool delivered=false;
            int depot=live.FoodStoreNear(0,capital);
            while(live.Day<10)
            {
                live.Advance();
                if(live.FoodStock(0,depot,FoodKind.Potatoes)>0)delivered=true;
                if(herd.Adults>0 && delivered)break;
            }
            Check(delivered,$"No potatoes delivered, {field.Status}, {field.Workers} at field, stage {field.Stage}.");
            Check(herd.Adults>0,$"No tame {herd.Species}, {herd.Status}, guide {herd.Guide}.");
            Console.WriteLine($"Directed harvest, depot delivery and wild {herd.Species} domestication passed. Local {local}.");
        }
    }
}
