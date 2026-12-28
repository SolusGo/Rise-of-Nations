using Sovereign.Core;

public static class HusbandryDistrictChecks
{
    public static void Run(Balance rules)
    {
        Simulation.VerifyPeripheralRelief(rules);
        Simulation.VerifyDistricts(rules);
    }
}

namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
        internal static void VerifyDistricts(Balance rules)
        {
            static void Check(bool passed,string message)
            {
                if(!passed)throw new InvalidOperationException(message);
            }
            // Two farming districts, a shared depot between them, and a small
            // household beyond meal reach that depends on the freight route.
            var game=New(rules,42,world:new WorldSettings(MapSize.Standard,1,LocalStores:true,
                Seasons:true,Ages:new AgesSettings(16,16),Food:new FoodSettings {Focus=FoodFocus.Crops}));
            var capital=game.State.Nations[0].Capital;
            var policy=game.FoodPlan(0);
            policy.Build=policy.Hunt=policy.Fish=policy.Forage=policy.Herd=policy.Distribute=false;
            var axis=Enumerable.Range(0,128).Select(i=>Point.Polar(i*MathF.PI/64,1))
                .Where(dir=>(capital+dir*140).Length<115 && Enumerable.Range(0,145).All(i=>game.Terrain.Walkable(capital+dir*i)))
                .MaxBy(direction=>
                Enumerable.Range(0,145).Count(i=>{
                    Point p=capital+direction*i;
                    return game.Terrain.Walkable(p) && game.Terrain.Slope(p)<.3f && game.Terrain.Fertility(p)>.33f;
                })+Enumerable.Range(0,160).Count(i=>{
                    var p=capital+direction*70+Point.Polar(i*2.399963f,2.1f*MathF.Sqrt(i));
                    return game.Terrain.Fertility(p)>.33f && game.GroundProblem(BuildingKind.Farm,p,4.05f)==null;
                }));
            Building Place(BuildingKind kind,Point near,float radius)
            {
                Dictionary<string,int> failures=[];
                for(int i=0;i<1600;i++)
                {
                    var p=near+Point.Polar(2.399963f*i,radius*MathF.Sqrt(i/1600f));
                    if(game.PlacementProblem(0,kind,p,false) is {} why){failures[why]=failures.GetValueOrDefault(why)+1;continue;}
                    return game.AddBuilding(0,kind,p,1);
                }
                throw new InvalidOperationException($"No site for {kind} near {near}: {string.Join(",",failures)}");
            }
            var middle=Place(BuildingKind.Farmhouse,capital+axis*30,8);
            Place(BuildingKind.House,capital+axis*51,7);
            var east=capital+axis*70;
            var west=capital;
            var stores=new List<Building>();
            var fields=new List<Building>();
            var workers=new List<int>();
            void Settle(Point centre)
            {
                for(int i=0;i<12;i++)
                {
                    if(i<6)stores.Add(Place(BuildingKind.Farmhouse,centre,27));
                    if(i<8)
                    {
                        var field=Place(BuildingKind.Farm,centre,29);
                        field.BlockAutomaticCrew=true;
                        fields.Add(field);
                    }
                    var house=Place(BuildingKind.House,centre,27);
                    for(int j=0;j<8;j++)
                    {
                        var person=game.AddCitizen(0,game.BuildingEntrance(house),22+j);
                        person.Home=house.Id;
                        workers.Add(person.Id);
                    }
                }
            }
            Settle(west);
            Settle(east);
            var edge=capital+axis*133;
            Place(BuildingKind.House,capital+axis*96,8);
            Place(BuildingKind.House,capital+axis*114,8);
            var outpost=Place(BuildingKind.Farmhouse,edge,10);
            var remote=Place(BuildingKind.House,edge+axis*8,8);
            for(int i=0;i<8;i++)
            {
                var person=game.AddCitizen(0,game.BuildingEntrance(remote),25+i);
                person.Home=remote.Id;
            }
            game.Borders.Update();
            game.RefreshHoldings();
            game.RefreshPeople();
            game.RefreshAssignments();
            foreach(var store in stores.Append(middle).Append(outpost))
            {
                float starter=store==outpost?23:100;
                Check(game.CreditFood(0,store.Id,FoodKind.Provisions,starter,1,0,false)==starter,"Short opening pantry.");
            }
            Check(game.StoresNear(0,Resource.Food,game.BuildingEntrance(remote),LocalReach).Single().Id==outpost.Id,
                "Peripheral household has access to more than one pantry.");
            var crew=new Dictionary<int,List<int>>();
            foreach(var field in fields)
            {
                var workersHere=crew[field.Id]=new();
                foreach(int id in workers.OrderBy(id=>game.State.Citizens[id].Position.DistanceTo(field.Position)).ToArray())
                {
                    if(game.OrderWorkers(0,[id],field.Position,game.GatherAt(field.Position,0))==0)continue;
                    workers.Remove(id);
                    workersHere.Add(id);
                    if(workersHere.Count==4)break;
                }
                Check(workersHere.Count==4,"Missing farm crew.");
            }
            int[] porters=workers.OrderBy(id=>game.State.Citizens[id].Position.DistanceTo(east)).Take(4).ToArray();
            FreightStop[] route=stores.Skip(6).Where(b=>game.TravelRoute(game.BuildingEntrance(b),game.BuildingEntrance(outpost),0).Count>0)
                .Select(b=>new FreightStop(b.Id,outpost.Id,Resource.Food,31,21)).ToArray();
            void Ship()
            {
                int assigned=game.AssignFreightRoute(0,porters,route,true);
                Check(assigned>0,$"Freight rejected on day {game.Day}, {route.Length} valid stops.");
            }
            Ship();
            Console.WriteLine($"Start {game.Population(0)} people, districts {west.DistanceTo(east):0}m apart, outpost {outpost.Position.DistanceTo(east):0}m beyond second district.");
            const int days=72,stop=19,resume=27;
            int dry=0,recovered=0,complete=0;
            bool replayed=false;
            float made=0,used=0,spoiled=0,lowest=1;
            float peakError=0;
            var standby=new List<(int Id,Building Site)>();
            while(game.Day<=days)
            {
                int today=game.Day;
                if(today==stop)
                {
                    foreach(int id in porters)game.EndFreightRoute(0,id);
                    foreach(var field in fields.Skip(8))
                    foreach(int id in crew[field.Id].Skip(1))
                    {
                        var person=game.State.Citizens[id];
                        if(person.Cargo>0)continue;
                        if(game.OrderWorkers(0,[id],field.Position)>0) standby.Add((id,field));
                    }
                    Console.WriteLine($"Freight suspended, {standby.Count} eastern field workers stood down.");
                }
                if(today==resume)
                {
                    foreach(var (id,site) in standby)
                        game.OrderWorkers(0,[id],site.Position,game.GatherAt(site.Position,0));
                    Ship();
                }
                while(game.Day==today)
                {
                    game.Advance();
                    if(!replayed && today<stop && porters.Any(id=>game.State.Citizens[id].Freight is {Loaded:true}))
                    {
                        var replay=Load(rules,game.Save());
                        for(int i=0;i<rules.TickRate*2 && game.Day==today;i++){game.Advance();replay.Advance();}
                        Check(game.Save()==replay.Save(),"Freight reload diverged.");
                        replayed=true;
                    }
                }
                var nation=game.State.Nations[0];
                var sample=game.FoodPlan(0).History.Last();
                made+=sample.Made; used+=sample.Eaten; spoiled+=sample.Waste;
                lowest=Math.Min(lowest,nation.MealCoverage);
                if(nation.MealCoverage>=.999f)complete++;
                int hungry=game.State.Citizens.Values.Count(c=>c.Home==remote.Id && c.LastBudget.ShortMeal);
                if(today>=stop && today<resume && hungry>0)dry++;
                if(today>resume+4 && hungry==0 && game.Residents(remote.Id)>0)recovered++;
                double physical=game.State.Buildings.Values.Sum(b=>(double)game.LocalStock(b,Resource.Food))+nation.LegacyReserve[0];
                peakError=Math.Max(peakError,(float)Math.Abs(physical-nation.Amount(Resource.Food)));
                Check(peakError<.05f && physical>=0 && game.Food.Stores.Values.All(p=>p.Lots.All(l=>l.Amount>0 && float.IsFinite(l.Amount))),
                    $"Invalid inventory on day {today}, peak drift {peakError}.");
                if(today%12==0 || today==stop || today==resume)
                    Console.WriteLine($"Day {today}, pop {game.Population(0)}, food {sample.Edible:0.0}, service {nation.MealCoverage:P1}, outpost {game.LocalStock(outpost,Resource.Food):0.0}, hungry {hungry}, residents {game.Residents(remote.Id)}, harvests {game.Food.Fields.Values.Sum(f=>f.Harvests)}.");
            }
            Console.WriteLine($"Produced {made:0.0}, consumed {used:0.0}, waste {spoiled:0.0}, minimum service {lowest:P1}, {complete} full service days, {dry} outpost short days, {recovered} recovered, inventory drift {peakError:0.00000}.");
            Check(replayed && standby.Count>=8 && game.Food.Fields.Values.All(f=>f.Harvests>=2),"No active freight replay or district harvest.");
            Check(dry>0 && recovered>=days-resume-5 && made>used && complete>=60 && game.Population(0)>=205,
                "Supply interruption and recovery not demonstrated.");
        }
    }
}
