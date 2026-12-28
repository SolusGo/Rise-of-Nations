using Sovereign.Core;

public static class WildChecks
{
    public static void Run(Balance rules)
    {
        if (Environment.GetEnvironmentVariable("SOVEREIGN_WILD_PROFILE")=="1") { Profile(rules); return; }
        if (Wildlife.Species.Count != 40) throw new InvalidOperationException("Missing wildlife profiles.");
        var herds = Enum.GetValues<StockKind>();
        Require(herds.All(h=>h==StockKind.Mules || Wildlife.Species[Wildlife.Model(h)].Domestic==h.ToString()),
            "Missing domestic animal model.");
        Require(herds.Select(h=>Wildlife.Voice(h)).Distinct().Count()==herds.Length-1 &&
            Wildlife.Voice(StockKind.Mules)==Wildlife.Voice(StockKind.Donkeys) &&
            Wildlife.Voice(WildSpecies.Fox)!=Wildlife.Voice(WildSpecies.Wolf) &&
            Wildlife.Voice(StockKind.Dogs)!=Wildlife.Voice(WildSpecies.Wolf),
            "Domestic sound routing mismatch.");
        var settings = new FoodSettings { Automatic = false };
        var game = Simulation.New(rules,42,world:new WorldSettings(Food: settings));
        if (game.Food.Wildlife.Any(g => g.Species == WildSpecies.Mammoth))
            throw new InvalidOperationException("Mammoths in an ordinary climate.");
        Console.WriteLine($"Wildlife profiles {Wildlife.Species.Count}, regional groups {game.Food.Wildlife.Count}.");
        Require(game.Food.Wildlife.Where(g => g.Plant == null).All(g =>
            g.Traits.Aquatic ? game.Water.Open(g.Position) : game.Terrain.Walkable(g.Position)), "Uninhabitable starting herd.");
        Require(game.Terrain.Capitals.All(p => game.NearbyWild(p,25).Any(g => g.Plant != null)), "Missing founder food.");
        var empty = Simulation.New(rules,53,world:new WorldSettings(Food: settings with { Density = 0 }));
        Require(empty.Food.Wildlife.All(g => g.Plant != null) && empty.Food.Wildlife.Count > 0,"Density option failed.");
        CheckPredation(rules);
        CheckConservation(rules);
        foreach (bool local in new[]{false,true})
            foreach (var species in new[]{WildSpecies.CoastalFish,WildSpecies.Shellfish})
                CheckAquaculture(rules,species,local);
        CheckFounders(rules,false);
        CheckFounders(rules,true);
        foreach (bool local in new[] { false,true })
        {
            var sim = Simulation.New(rules,42,world:new WorldSettings(MapSize.Small,1,LocalStores:local,Food:settings));
            var sounds = new HashSet<GameCue>();
            sim.Sound += (cue,_,_)=>sounds.Add(cue);
            var p = sim.State.Nations[0].Capital;
            var quarry = sim.NearbyWild(p,24).First(g => g.Plant == null && g.Traits.Crew == 1 && !g.Traits.Dangerous);
            int count = quarry.Count;
            var zone = sim.SetWildZone(0,WildRole.Hunt,p-new Point(32,32),p+new Point(32,32));
            zone.Only = quarry.Species;
            zone.Quota = 1;
            zone.Protected = true;
            int[] workers = sim.State.Citizens.Keys.ToArray();
            Require(sim.AssignWildZone(0,zone,workers)==0,"Protected hunt assigned.");
            zone.Protected = false;
            var safety = Simulation.Load(rules,sim.Save());
            var risky = safety.WildById(quarry.Id)!;
            risky.Species = WildSpecies.Bison;
            var policy = safety.FoodPlan(0);
            var grounds = policy.Grounds.Single();
            grounds.Only = risky.Species;
            grounds.Workers = 2;
            policy.Hunting = HuntMode.Emergency;
            safety.State.Nations[0].MealCoverage = .25f;
            Require(safety.AssignWildZone(0,grounds,workers)==0,"Emergency hunt ignored dangerous prey ban.");
            grounds.Dangerous = true;
            grounds.Minimum = 500;
            Require(safety.AssignWildZone(0,grounds,workers)==0,"Emergency hunt ignored player minimum.");
            grounds.Minimum = 1;
            Require(safety.AssignWildZone(0,grounds,workers)==2,"Large prey did not receive a two-person crew.");
            float wood = sim.State.Nations[0].Amount(Resource.Wood);
            string? equipment = sim.EquipGround(0,zone);
            Require(equipment == null && zone.BuildSeconds>0 && sim.State.Nations[0].Amount(Resource.Wood) == wood-8,
                $"Trapper kit failed to consume nearby materials. {equipment}");
            Require(sim.AssignWildZone(0,zone,workers)==1,"Manual hunt was not staffed.");
            var hunter = sim.State.Citizens.Values.Single(c => c.Wild!=null);
            quarry = sim.WildById(hunter.Wild!.Target)!;
            count = quarry.Count;
            Until(sim,() => sim.FoodPlan(0).Hunts > 0,6,"No hunting success");
            Require(zone.Rank==1 && zone.BuildSeconds==0,"Hunter skipped equipment work.");
            Require(quarry.Count < count && quarry.Carrion > 0 && sim.FoodPlan(0).WildDelivered == 0,
                "Kill dispensed goods before a return.");
            var rescue = Simulation.Load(rules,sim.Save());
            rescue.ReleaseWorkers(0,workers);
            var remains = rescue.WildById(quarry.Id)!;
            remains.Position = rescue.Food.Wildlife.Where(g=>g.Role==WildRole.Hunt)
                .MaxBy(g=>g.Position.DistanceTo(remains.KillSite))!.Position;
            var pickup = rescue.GatherAt(remains.KillSite,0);
            Require(pickup?.WildGroup==quarry.Id && pickup?.Position==quarry.KillSite &&
                rescue.OrderWorkers(0,[hunter.Id],quarry.KillSite,pickup)==1,"Unable to recover a visible kill after the herd fled.");
            var copy = Simulation.Load(rules,sim.Save());
            Until(sim,() => sim.FoodPlan(0).WildDelivered > 0,6,"No carcass recovered");
            while (copy.Tick < sim.Tick) copy.Advance();
            Require(copy.Save()==sim.Save(),"Carcass replay diverged.");
            Require(sim.Food.Stores.Values.SelectMany(s => s.Lots).Any(l => l.Kind is FoodKind.Bones or FoodKind.Feathers),
                "Hunt delivered no secondary products.");
            sim.ReleaseWorkers(0,workers);
            var forage = sim.NearbyWild(p,25).First(g => g.Plant!=null);
            forage.Plant=FoodKind.Berries;
            int cache=sim.FoodStoreNear(0,p);
            float seeds=sim.FoodStock(0,cache,FoodKind.Seeds);
            var patch = sim.SetWildZone(0,WildRole.Forage,forage.Position-new Point(2,2),forage.Position+new Point(2,2));
            var overlap = sim.SetWildZone(0,WildRole.Forage,patch.Low,patch.High);
            overlap.Quota=2;
            overlap.Suspended=true;
            Require(sim.OrderWorkers(0,[workers[1]],forage.Position,sim.GatherAt(forage.Position,0))==0,
                "Overlapping grounds bypassed suspension.");
            overlap.Suspended=false;
            Require(sim.OrderWorkers(0,[workers[1]],forage.Position,sim.GatherAt(forage.Position,0)) == 1,"Forage order rejected.");
            Until(sim,() => sim.FoodPlan(0).Foraged>0,5,"No forage harvest");
            Require(sim.FoodPlan(0).Foraged==2 && patch.Today==2 && overlap.Today==2 &&
                sim.OrderWorkers(0,[workers[2]],forage.Position,sim.GatherAt(forage.Position,0))==0,
                "Direct gather order bypassed the quota.");
            Until(sim,()=>sim.FoodStock(0,cache,FoodKind.Seeds)>seeds,4,"No seed collected from wild plants");
            sim.ReleaseWorkers(0,workers);
            var water = sim.Food.Wildlife.Where(g => g.Species == WildSpecies.CoastalFish && g.Beach != null)
                .OrderBy(g => g.Beach!.Value.DistanceTo(p)).First();
            var fisher = sim.State.Citizens[workers[2]];
            fisher.Position = water.Beach!.Value;
            var net = sim.SetWildZone(0,WildRole.Fish,fisher.Position-new Point(20,20),fisher.Position+new Point(20,20));
            net.Only = WildSpecies.CoastalFish;
            Require(sim.AssignWildZone(0,net,[fisher.Id])==1,"Fishing order rejected.");
            Until(sim,() => fisher.Wild?.Boat != null,2,"No launch");
            var shoal = sim.WildById(fisher.Wild!.Target)!;
            int initial = shoal.Count;
            Until(sim,() => fisher.Wild?.Catch > 0,4,"Boat found no fish");
            Require(shoal.Count < initial && fisher.Cargo == 0,"Shoal recovered before unloading at sea.");
            copy = Simulation.Load(rules,sim.Save());
            Until(sim,() => sim.FoodPlan(0).Landings > 0,3,"Boat did not return");
            while(copy.Tick<sim.Tick) copy.Advance();
            Require(sim.Save()==copy.Save(),"Catch replay diverged.");
            Require(sounds.Contains(GameCue.OarStroke) && sounds.Contains(GameCue.WildDress) && sounds.Contains(GameCue.WildForage) &&
                sounds.Contains(GameCue.WildNet) && sounds.Contains(GameCue.Splash) &&
                sounds.Any(c=>c is GameCue.WildTrap or GameCue.WildRifle),"Field sound dispatch incomplete.");
            sim.ReleaseWorkers(0,[fisher.Id]);
            shoal.Count = 12;
            int day = sim.Day;
            Until(sim,()=>sim.Day>=day+6,7,"Calendar stalled");
            Require(shoal.Count > 12, "No shoal recovery.");
            Console.WriteLine($"PASS local={local}, protected zone, physical hunt and forage, loaded boat replay, fish recovery to {shoal.Count}.");
        }
    }

    private static void CheckConservation(Balance rules)
    {
        foreach (int mode in new[]{0,1,2})
        {
            var sim=Simulation.New(rules,42,world:new WorldSettings(MapSize.Small,1,Food:new FoodSettings {
                Automatic=false,Predators=0,Reproduction=0,Recolonise=mode==1,PermanentExtinction=mode==2 }));
            var site=sim.Food.Wildlife.First(g=>g.Species==WildSpecies.CoastalFish);
            var donor=sim.Food.Wildlife.Last(g=>g.Species==WildSpecies.CoastalFish);
            donor.Home=donor.Position=site.Position;
            donor.Count=20;
            site.LastLoss=sim.Day;
            site.Count=0;
            var copy=Simulation.Load(rules,sim.Save());
            Until(copy,()=>copy.Day>=site.LastLoss+5,6,"Extinction timeline stalled");
            Require(copy.WildById(site.Id)!.Count==(mode==0 ? 1 : 0),"Premature return after extinction.");
            Until(copy,()=>copy.Day>=site.LastLoss+6,2,"Recolonisation stalled");
            Require(copy.WildById(site.Id)!.Count==(mode==2 ? 0 : 1),"Extinction policy failed.");
        }
        Console.WriteLine("PASS disabled, local and permanent extinction with save/reload.");
    }

    private static void CheckAquaculture(Balance rules,WildSpecies species,bool local)
    {
        var sim=Simulation.New(rules,42,world:new WorldSettings(MapSize.Small,1,LocalStores:local,
            Ages:new AgesSettings(Start:11),Food:new FoodSettings { Automatic=false,Reproduction=0 }));
        var group=sim.Food.Wildlife.Where(g=>g.Species==species && g.Beach!=null && sim.FoodStoreNear(0,g.Beach.Value)>=0)
            .MinBy(g=>g.Position.DistanceTo(sim.State.Nations[0].Capital))!;
        var beach=group.Beach!.Value;
        int store=sim.FoodStoreNear(0,beach);
        var plan=sim.FoodPlan(0);
        int motors=0;
        sim.Sound+=(cue,position,nation)=>
        {
            if (cue!=GameCue.TrawlerMotor) return;
            Require(nation==0 && sim.Water.Open(position),"Trawler sounded away from the water.");
            motors++;
        };
        var person=sim.State.Citizens.Values.First(c=>sim.CanOrder(c,0));
        person.Position=beach;
        var area=sim.SetWildZone(0,WildRole.Fish,group.Position-new Point(3,3),group.Position+new Point(3,3));
        area.Only=species;
        area.Rank=5;
        area.Site=beach;
        area.Quota=6;
        plan.Fishing=FishMode.ProtectedWaters;
        Require(sim.AssignWildZone(0,area,[person.Id])==0,"Protected waters fished.");
        plan.Fishing=FishMode.Aquaculture;
        Require(sim.PutFood(0,store,FoodKind.AnimalFeed,1)>.99f &&
            sim.AssignWildZone(0,area,[person.Id])==1,"Unstaffed aquaculture.");
        group=sim.WildById(person.Wild!.Target)!;
        int start=group.Count;
        Until(sim,()=>plan.FishFeed>0,3,"No feed used.");
        Require(motors==(species==WildSpecies.Shellfish ? 0 : 1),"Unexpected trawler launch sound.");
        Require((species==WildSpecies.Shellfish ? plan.ShellfishStocked : plan.FishStocked)==6 &&
            group.Count==start-6 && sim.FoodStock(0,store,FoodKind.AnimalFeed)<.001f,"Farm restocking ledger failed.");
        area.Suspended=true;
        var copy=Simulation.Load(rules,sim.Save());
        Until(sim,()=>group.Count==start && plan.Landings>0,3,"Stock failed to recover without natural growth.");
        while (copy.Tick<sim.Tick) copy.Advance();
        Require(copy.Save()==sim.Save(),"Aquaculture replay diverged.");
        Console.WriteLine($"PASS local={local} {species} aquaculture, six replenished from one feed.");
    }

    private static void Profile(Balance rules)
    {
        // Full simulation including spatial queries and weather, with new
        // production and other automation off so the ecological load dominates.
        for (int sample=0;sample<4;sample++)
        {
            var sim=Simulation.New(rules,43,world:new WorldSettings(MapSize.Huge,1,Seasons:true,
                Food:new FoodSettings { Automatic=false, Density=4, StartingFood=10 }));
            Until(sim,()=>sim.Day>=3,4,"Profile warmup stalled.");
            long before=GC.GetAllocatedBytesForCurrentThread();
            var watch=System.Diagnostics.Stopwatch.StartNew();
            Until(sim,()=>sim.Day>=15,13,"Profile stalled.");
            watch.Stop();
            long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
            Console.WriteLine($"Wildlife profile {sample}: {sim.Food.Wildlife.Count} groups, day 3 to 15, {watch.Elapsed.TotalMilliseconds:0.0} ms, {allocated/1048576.0:0.00} MiB.");
        }
    }

    private static void CheckPredation(Balance rules)
    {
        var sim = Simulation.New(rules,17,world:new WorldSettings(MapSize.Small,1,
            Food:new FoodSettings { Automatic=false, Predators=2, Protection=false }));
        var den = sim.State.Nations[0].Capital + new Point(31,0);
        // Pin two existing populations to the same clearing. Keep the ordinary
        // movement scheduler and terrain barriers active for both groups.
        var wolf = sim.Food.Wildlife.First(g=>g.Role==WildRole.Hunt);
        var rabbit = sim.Food.Wildlife.Last(g=>g.Role==WildRole.Hunt);
        wolf.Species = WildSpecies.Wolf;
        wolf.LastMeal = 0;
        wolf.Home = wolf.Position = den;
        rabbit.Species = WildSpecies.Rabbit;
        rabbit.Home = rabbit.Position = den+new Point(.3f,0);
        int count = rabbit.Count;
        var copy = Simulation.Load(rules,sim.Save());
        Until(copy,()=>copy.WildById(wolf.Id)!.LastMeal>0,2,"No predator feeding");
        Require(copy.WildById(rabbit.Id)!.Count<count,"Predator fed without prey.");
        var locations = copy.Food.Wildlife.Select(g=>g.Position).ToArray();
        int day=copy.Day;
        Until(copy,()=>copy.Day>=day+3,4,"Calendar stalled");
        Require(copy.Food.Wildlife.Any(g=>g.Position!=locations[g.Id-1]),"No herd moved.");
        Require(copy.Food.Wildlife.All(g=>g.Traits.Aquatic ? copy.Water.Open(g.Position) : copy.Terrain.Walkable(g.Position)),
            "Migration reached impassable terrain.");
        Console.WriteLine("PASS predator feeding, moving herds and terrain.");
    }

    private static void CheckFounders(Balance rules,bool fish)
    {
        var sim = Simulation.New(rules,fish? 17 : 43,world:new WorldSettings(MapSize.Small,1,
            LocalStores:true,Geography:fish ? Geography.IslandRealms : Geography.ClassicIsland,
            Ages: new AgesSettings(Ceiling:1), Food:new FoodSettings { StartingFood=.3f, HuntingGear=true,
                StartingSeeds=false, Focus=fish ? FoodFocus.Fishing : FoodFocus.Hunting }));
        var plan=sim.FoodPlan(0);
        plan.Farm=plan.Herd=plan.Build=false;
        plan.Hunt=plan.Forage=!fish;
        plan.Fish=fish;
        float start = sim.State.Nations[0].Amount(Resource.Food);
        int survivors=sim.Population(0);
        Until(sim,()=>sim.Day>=21,21,"Founder campaign stalled");
        var nation = sim.State.Nations[0];
        Console.WriteLine($"Founder test fish={fish}, {survivors} → {sim.Population(0)} residents. Starting food {start}, today {nation.Amount(Resource.Food):0.##}. Coverage {nation.MealCoverage}. Hunts {plan.Hunts}, forage {plan.Foraged}, landings {plan.Landings}, delivered {plan.WildDelivered}.");
        Require((fish ? plan.Landings > 0 : plan.Hunts > 0) && plan.WildDelivered > start &&
            sim.Population(0)>=survivors && nation.MealCoverage > .95f,"Founder food supply failed.");
    }

    private static void Require(bool ok,string why)
    {
        if (!ok) throw new InvalidOperationException(why);
    }

    private static void Until(Simulation game, Func<bool> condition,int days,string why)
    {
        int deadline = game.Day+days;
        while (!condition() && game.Day<deadline) game.Advance();
        if (!condition())
            throw new InvalidOperationException($"{why}, day {game.Day}, tasks {string.Join(", ", game.State.Citizens.Values.Select(c=>$"{c.Id} {c.Activity} {c.Wild?.Role} {c.Wild?.Target} {c.Cargo}"))}");
    }
}
