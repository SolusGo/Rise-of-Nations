namespace Sovereign.Core;

public sealed partial class Simulation
{
    private int UnreservedWild(int nation,WildGroup group)
    {
        var zone = DesignatedGround(nation,group);
        if (!OpenSeason(nation,group,zone,true)) return 0;
        int total = group.Count - SafeCount(nation,group,zone);
        return Math.Min(total,WildAllowance(nation,group));
    }

    private WildGroup? ReedShoal(int nation, Point port) => NearbyWild(port,ShoalSearchDistance)
        .Where(g => g.Role == WildRole.Fish && g.Species != WildSpecies.DeepWaterFish &&
            g.Traits.Yield == FoodKind.Fish && UnreservedWild(nation,g) >= 5 &&
            Water.Clear(port,g.Position) && !NavalBlockade(nation,g.Position))
        .MinBy(g => g.Position.DistanceTo(port));

    private bool HarvestReeds(int nation, Point reached)
    {
        var shoal = ReedShoal(nation,reached);
        if (shoal == null || shoal.Position.DistanceTo(reached) > 3) return false;
        HarvestWild(nation,shoal,5);
        return true;
    }

    private float EmergencyHarvest(Nation n, Building hall, Building? reliefCamp=null)
    {
        // A staffed relief party may make a longer trip to known ground.
        // Do not spend a full trip on a nearly depleted patch if a complete
        // load is available. The normal hall search keeps its short radius.
        var options = NearbyWild(hall.Position,reliefCamp==null?30:52).Where(g => g.Plant is { } kind &&
            FoodCatalog.Get(kind).Edible && UnreservedWild(n.Id,g)>0 && SameShore(hall.Position,g.Position));
        var patch = reliefCamp==null ? options.MinBy(g=>g.Position.DistanceTo(hall.Position)) :
            options.OrderByDescending(g=>Math.Min(5,UnreservedWild(n.Id,g)))
                .ThenBy(g=>g.Position.DistanceTo(hall.Position)).ThenBy(g=>g.Id)
                .FirstOrDefault(g=>g.Position.DistanceTo(hall.Position)<=30 ||
                    VisibilityAt(n.Id,g.Position)!=Sight.Unexplored && FindEnemy(n.Id,g.Position,9,true)==null &&
                    TravelRoute(BuildingEntrance(reliefCamp),g.Position,n.Id).Count>0);
        if (patch == null) return 0;
        int load = Math.Min(5, Math.Min(UnreservedWild(n.Id,patch), (int)FoodSpace(n.Id,hall.Id)));
        if (load <= 0) return 0;
        float stored = PutFood(n.Id,hall.Id,patch.Plant!.Value,load);
        int harvested = (int)MathF.Ceiling(stored);
        HarvestWild(n.Id,patch,harvested);
        return stored;
    }

    private int CatchSize(Citizen c, WildGroup g, WildZone? zone, bool boat)
    {
        int n = c.Nation;
        int available = Math.Min(WildAllowance(n,g),g.Count - SafeCount(n,g,zone));
        if (available <= 0 || !OpenSeason(n,g,zone,c.Wild!.Directed)) return 0;
        int gear = boat ? KnowsFood(n,10) ? 22 : KnowsFood(n,3) ? 15 : 11 :
            KnowsFood(n,2) ? 9 : KnowsFood(n,1,"spearcraft") ? 7 : 5;
        if (zone?.Rank>=1) gear+=2;
        if (zone?.Rank>=3) gear+=4;
        if (State.World.Seasons && CurrentSeason == Season.Winter) gear = gear * 2 / 3;
        return Math.Min(available,Math.Max(1,(int)(gear * (.5f + .5f*g.Count/g.Capacity))));
    }

    private void FishWork(Citizen c,WildTask task,WildGroup g,WildZone? zone,float dt)
    {
        int n = c.Nation;
        var plan = FoodPlan(n);
        var beach = g.Beach ?? g.Position;
        bool boating = (KnowsFood(n,2,"reed-boats") || zone?.Rank>=2) && g.Traits.Form == WildForm.Fish;
        if (task.Boat == null)
        {
            if (!ApproachWild(c,beach,1.7f)) return;
            if (boating)
            {
                Point launch = g.Region == WildRegion.Sea ? Berth(beach) ?? beach : g.Home;
                if (NavalBlockade(n,launch) || !Water.Clear(launch,g.Position))
                { DropWild(c); return; }
                task.Launch = launch;
                task.Boat = launch;
                Sound?.Invoke(KnowsFood(n,10) ? GameCue.TrawlerMotor : GameCue.OarStroke,launch,n);
            }
        }
        c.Activity = Activity.Gathering;
        c.GatherTarget = WildSource(g);
        bool storm = State.Weather.Values.Any(w => w.Kind == WeatherHazard.Storm && Day >= w.Starts && Day < w.Ends &&
            w.Center.DistanceTo(beach) < 32);
        if (task.Boat is Point boat)
        {
            if (task.Catch > 0 && (Day-task.Started)*FoodRules.Spoilage >= 3)
            {
                plan.Waste += task.Catch;
                task.Catch = 0;
            }
            if (storm || !task.Directed && (!plan.Automation || !plan.Fish) ||
                !OpenSeason(n,g,zone,task.Directed) || NavalBlockade(n,g.Position) ||
                task.Zone != 0 && zone == null || Day > task.Started+4)
                task.Caught = true;
            var target = task.Caught ? task.Launch : g.Position;
            float distance = boat.DistanceTo(target);
            if (distance > .2f)
            {
                if (!Water.Clear(boat,target)) { task.Caught = true; return; }
                var next = Point.Lerp(boat,target,Math.Min(1,dt*(KnowsFood(n,10) ? 8 : 4)/distance));
                if (!task.Caught && !Water.Clear(next,task.Launch)) { task.Caught = true; return; }
                task.Boat = next;
                return;
            }
            if (task.Caught)
            {
                if (NavalBlockade(n,task.Launch)) return;
                task.Boat = null;
                if (task.Catch > 0)
                {
                    float load = task.Catch;
                    task.Catch = 0;
                    task.Caught = false;
                    plan.Landings++;
                    WildLoad(c,g.Traits.Yield,load,Math.Max(.2f,1-.25f*(Day-task.Started)*FoodRules.Spoilage));
                }
                else DropWild(c);
                return;
            }
        }
        if (storm || (task.Progress += dt) < 3.5f) return;
        int amount = CatchSize(c,g,zone,boating);
        if (amount <= 0) { DropWild(c); return; }
        HarvestWild(n,g,amount);
        if (zone?.Rank >= 4 || plan.Fishing == FishMode.Aquaculture && KnowsFood(n,3))
        {
            // Restock existing fish or shellfish beds only after a worker
            // has tended them and paid for feed from a local depot.
            int store = FoodStoreNear(n,beach);
            if (store >= 0 && FoodStock(n,store,FoodKind.AnimalFeed) >= 1 && TakeFood(n,store,FoodKind.AnimalFeed,1) > .99f)
            {
                int young = Math.Min(amount,zone?.Rank >= 5 ? 22 : zone?.Rank >= 4 ? 14 : 6);
                g.Recruitment += young;
                plan.FishFeed++;
                if (g.Traits.Form == WildForm.Shell) plan.ShellfishStocked+=young;
                else plan.FishStocked+=young;
            }
        }
        if (task.Boat != null)
        {
            task.Catch = amount;
            task.Caught = true;
            task.Started = Day;
            Sound?.Invoke(GameCue.WildNet,g.Position,n);
        }
        else { plan.Landings++; WildLoad(c,g.Traits.Yield,amount); }
    }
}
