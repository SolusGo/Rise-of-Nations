namespace Sovereign.Core;

public sealed partial class Simulation
{
    public WildGroup? WildById(int id) => HasFood && id > 0 && id <= Food.Wildlife.Count ? Food.Wildlife[id-1] : null;

    public string? ReplantWild(int nation,WildZone zone)
    {
        if (!KnowsFood(nation,2)) return "Replanting needs agricultural knowledge.";
        var patch = Food.Wildlife.FirstOrDefault(g => g.Plant is not (null or FoodKind.WildEggs or FoodKind.Honey)
            && g.Count < g.Capacity && zone.Contains(g.Position) && CanTrack(nation,g));
        if (patch == null) return "No visible depleted plant patch in this area.";
        int store = FoodStoreNear(nation,patch.Position);
        if (store < 0 || FoodStock(nation,store,FoodKind.Seeds) < 1) return "Bring one seed to a local depot.";
        TakeFood(nation,store,FoodKind.Seeds,1);
        patch.Recruitment += 10;
        return null;
    }

    public WildZone SetWildZone(int nation, WildRole role, Point a, Point b, WildZone? existing = null)
    {
        var plan = FoodPlan(nation);
        WildZone zone = existing ?? new() { Id = plan.NextGround++, Role = role };
        zone.Low = new(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y));
        zone.High = new(Math.Max(a.X,b.X),Math.Max(a.Y,b.Y));
        if (existing == null) plan.Grounds.Add(zone);
        return zone;
    }

    private GatherSource? WildAt(Point p, int nation)
    {
        // A fleeing herd can move well beyond the remains. The kill belongs
        // to the hunters, and the kill site has its own line of sight.
        var remains = Food.Wildlife.FirstOrDefault(g => g.Carrion > 0 &&
            p.DistanceTo(g.KillSite) <= 1.5f && Recoverable(nation,g));
        if (remains != null) return WildSource(remains) with { Position = remains.KillSite };
        var g = NearbyWild(p, 3).Where(g => g.Count > 0 && CanTrack(nation,g)).MinBy(g => g.Position.DistanceTo(p));
        return g == null ? null : WildSource(g);
    }

    private static GatherSource WildSource(WildGroup group) =>
        new GatherSource(Resource.Food, group.Position, 1) { WildGroup = group.Id };

    // A direct click, a shore crew and an automatic shift consume the same
    // daily allowance in marked grounds, including orders already en route.
    private WildZone? DesignatedGround(int nation, WildGroup group) =>
        FoodPlan(nation).Grounds.Find(z => z.Role == group.Role && z.Contains(group.Position));

    private bool CanOrderWild(int nation, WildGroup group) =>
        Recoverable(nation,group) || OpenSeason(nation,group,DesignatedGround(nation,group),true);

    private static bool Enabled(FoodPolicy policy, WildRole role) => role switch
    {
        WildRole.Fish => policy.Fish, WildRole.Hunt => policy.Hunt, _ => policy.Forage
    };

    private int SafeCount(int nation, WildGroup g, WildZone? zone)
    {
        var plan = FoodPlan(nation);
        int floor = zone?.Minimum ?? 0;
        foreach (var other in plan.Grounds)
            if (other.Role == g.Role && other.Contains(g.Position)) floor = Math.Max(floor,other.Minimum);
        if (g.Role == WildRole.Hunt)
        {
            if (plan.Hunting == HuntMode.Sustainable) floor = Math.Max(floor,g.Capacity / 3);
            if (plan.Hunting == HuntMode.Balanced ||
                plan.Hunting == HuntMode.Emergency && State.Nations[nation].MealCoverage >= .95f)
                floor = Math.Max(floor,g.Capacity / 6);
        }
        if (g.Role == WildRole.Fish)
        {
            if (plan.Fishing == FishMode.Aquaculture || zone?.Rank>=4) floor = Math.Max(floor,2);
            if (plan.Fishing == FishMode.Sustainable) floor = Math.Max(floor,g.Capacity / 3);
            if (plan.Fishing == FishMode.Balanced) floor = Math.Max(floor,g.Capacity / 6);
        }
        return floor;
    }

    private static bool WildlifeProtected(SeatState seat,WildGroup g)=>g.Role==WildRole.Hunt &&
        (seat.Number==550 && seat.Read("ban")>0 ||
         seat.Number is 537 or 538 && seat.Read("due")>0 && seat.Read("animal")==g.Id);

    private int WildAllowance(int nation, WildGroup g)
    {
        int amount = g.Count;
        var seat=State.Nations[nation].Seat;
        if(WildlifeProtected(seat,g))return 0;
        if(seat.Number==109 && g.Role==WildRole.Hunt && seat.Read("herd")==g.Id)
        {
            if(seat.Read("rest")>0)return 0;
            if(seat.Read("patrol")>0 && seat.Read("quota")>0)
                amount=Math.Min(amount,seat.Read("quota")-(seat.Read("huntDay")==Day?seat.Read("taken"):0));
        }
        if(seat.Number==110 && g.Role==WildRole.Forage && seat.Read("permit")>0 &&
            (g.Position.X>=State.Nations[nation].Capital.X)!=(seat.Read("east")==1))return 0;
        if(seat.Number==163 && seat.Read("reserve")>0 &&
            g.Position.DistanceTo(State.Nations[nation].Capital)<=seat.Read("reserve"))return 0;
        if(seat.Number==118 && g.Role==WildRole.Fish && seat.Read("closure")>0)return 0;
        if(seat.Number==446 && g.Role==WildRole.Fish)amount=Math.Min(amount,FishingRight(seat,g));
        foreach (var area in FoodPlan(nation).Grounds)
        {
            if (area.Role != g.Role || !area.Contains(g.Position)) continue;
            if (area.Suspended || area.Protected || area.Only is { } type && g.Species != type ||
                g.Role == WildRole.Hunt && g.Traits.Dangerous && !area.Dangerous) return 0;
            if (area.Quota > 0) amount = Math.Min(amount,area.Quota-area.Today);
        }
        return Math.Max(0,amount);
    }

    private void HarvestWild(int nation, WildGroup g, int amount)
    {
        if (amount <= 0) return;
        var seat=State.Nations[nation].Seat;
        if(WildlifeProtected(seat,g))return;
        Lose(g,amount);
        if(seat.Number==109 && g.Role==WildRole.Hunt && seat.Read("herd")==g.Id)
        {
            if(seat.Read("huntDay")!=Day){seat.Set("huntDay",Day);seat.Set("taken",0);}
            seat.Add("taken",amount);
        }
        if(seat.Number==110 && g.Role==WildRole.Forage && seat.Read("permit")>0)seat.Add("harvested",amount);
        if(seat.Number==118 && g.Role==WildRole.Fish)seat.Add("catch",amount);
        if(seat.Number==446 && g.Role==WildRole.Fish)RegisterCatch(seat,g,amount);
        foreach (var area in FoodPlan(nation).Grounds)
            if (area.Role == g.Role && area.Contains(g.Position)) area.Today += amount;
    }

    private bool OpenSeason(int nation, WildGroup g, WildZone? zone, bool directed)
    {
        var plan = FoodPlan(nation);
        if (g.Carrion > 0 || zone is { } z && (!z.Contains(g.Position) || z.Role != g.Role) || WildAllowance(nation,g) == 0 ||
            Refuge(nation,g) || !CanTrack(nation,g) || g.Count <= SafeCount(nation,g,zone)) return false;
        if (g.Role == WildRole.Hunt)
        {
            if (plan.Hunting == HuntMode.Conservation || plan.Hunting == HuntMode.PredatorControl && !g.Traits.Predator) return false;
            if (g.Traits.Dangerous && !(zone?.Dangerous ?? (directed || plan.Hunting == HuntMode.PredatorControl))) return false;
        }
        if (g.Role == WildRole.Fish && (plan.Fishing == FishMode.ProtectedWaters ||
            plan.Fishing == FishMode.SeasonalClosure && State.World.Seasons && CurrentSeason == Season.Spring ||
            g.Region == WildRegion.Sea && !KnowsFood(nation,6))) return false;
        return true;
    }

    private bool Recoverable(int nation, WildGroup g) => g.Carrion > 0 && g.Claim == nation &&
        VisibilityAt(nation,g.KillSite) == Sight.Visible;

    private WildGroup? WildChoice(int nation, Point start, WildRole? role, WildZone? zone = null, bool directed = false,
        int available = int.MaxValue)
    {
        var policy = FoodPlan(nation);
        int range = zone?.Distance ?? WildSearchDistance(nation, policy);
        return NearbyWild(start,range).Where(g => (role == null || g.Role == role) &&
                (directed || Enabled(policy,g.Role)) &&
                (zone != null ? zone.Contains(g.Position) && !zone.Suspended && !zone.Protected :
                 directed || !policy.Grounds.Any(z=>z.Role == g.Role && !z.Protected)) &&
                (Recoverable(nation,g) ? (g.Crew?.Count ?? 0) < Math.Ceiling(g.Carrion / 8f) :
                OpenSeason(nation,g,zone,directed) && (g.Role != WildRole.Hunt || g.Traits.Crew <= available) &&
                (g.Crew?.Count ?? 0) < (g.Role == WildRole.Hunt ? g.Traits.Crew : 3)) &&
                SameShore(start,g.Beach ?? g.Position))
            .MinBy(g => g.Position.DistanceTo(start) + 8 * (g.Crew?.Count ?? 0) + g.Pressure * 3 -
                (Recoverable(nation,g) ? 45 : 0) - (zone?.Prefer == (g.Plant ?? g.Traits.Yield) ? 25 : 0) -
                (g.Role == WildRole.Fish && State.World.SeparateShores ? 17 : 0) -
                (g.Role == WildRole.Hunt && policy.Focus == FoodFocus.Hunting ||
                 g.Role == WildRole.Fish && policy.Focus == FoodFocus.Fishing ? 32 : 0));
    }

    private void RecruitWildWorkers()
    {
        foreach (var nation in State.Nations)
        {
            var plan = FoodPlan(nation.Id);
            if (!plan.Automation || nation.Administration.Paused) continue;
            int population = Population(nation.Id);
            int desired = Math.Clamp(population / 9 + 1,1,8);
            if (population >= 5 && (plan.Focus is FoodFocus.Fishing or FoodFocus.Hunting ||
                FoodDays(nation.Id,population) < 5)) desired = Math.Max(2,desired);
            int workers = 0;
            var available = new List<Citizen>();
            foreach (var worker in _people.Around(nation.Capital,68))
            {
                if (worker.Nation != nation.Id) continue;
                if (worker.Wild != null) { workers++; continue; }
                if (available.Count < 20 && worker.WorkOrder == WorkerOrder.Automatic && worker.Cargo <= 0 &&
                    worker.Workplace == 0 && worker.PendingTasks == null && worker.Migration == null &&
                    worker.IslandCamp == 0 && worker.Court == null && worker.StrikeUntilDay <= Day &&
                    worker.Id != nation.Leader?.Citizen && CanOrder(worker,nation.Id))
                    available.Add(worker);
            }
            int reserve=Math.Max(0,nation.Administration.FreeWorkers);
            if(available.Count<=reserve)continue;
            if(reserve>0)available.RemoveRange(available.Count-reserve,reserve);
            foreach (var zone in plan.Grounds)
            {
                if (zone.Protected || zone.Suspended || !Enabled(plan,zone.Role)) continue;
                int room = zone.Workers - ZoneWorkers(nation.Id,zone);
                if (room <= 0) continue;
                workers += StaffWild(nation.Id,zone.Role,available,zone,room,false);
            }
            if (workers >= desired || FoodDays(nation.Id,Math.Max(1,population)) > Math.Max(27,plan.ReserveDays * 2)) continue;
            StaffWild(nation.Id,null,available,null,desired-workers,false);
        }
    }

    public int ZoneWorkers(int nation, WildZone zone) => State.Citizens.Values.Count(c => c.Nation == nation && (c.ManualGround == zone.Id || c.Wild?.Zone == zone.Id));

    public int AssignWildZone(int nation, WildZone zone, IEnumerable<int> ids)
    {
        if (!HasFood || !FoodPlan(nation).Grounds.Contains(zone) || zone.Protected || zone.Suspended) return 0;
        var list = ids.Distinct().Select(id => State.Citizens.GetValueOrDefault(id)).OfType<Citizen>()
            .Where(c => CanOrder(c,nation) && c.Cargo <= 0 && c.Wild?.Zone != zone.Id).ToList();
        return StaffWild(nation,zone.Role,list,zone,zone.Workers-ZoneWorkers(nation,zone),true);
    }

    private int StaffWild(int nation, WildRole? role, List<Citizen> available, WildZone? zone, int room, bool directed)
    {
        int count = 0;
        while (room > 0 && available.Count > 0)
        {
            var lead = available[0];
            var group = WildChoice(nation,lead.Position,role,zone,directed,
                zone == null ? available.Count : Math.Min(room,available.Count));
            if (group == null) break;
            int party = group.Role == WildRole.Hunt && !Recoverable(nation,group) ? group.Traits.Crew : 1;
            if (party > available.Count || zone != null && party > room) break;
            for (int i = 0; i < party; i++)
            {
                var worker = available[0];
                available.RemoveAt(0);
                Release(worker);
                worker.WorkOrder = WorkerOrder.Gather;
                worker.PendingTasks = null;
                SetWildTask(worker,group,zone,directed);
                count++; room--;
            }
        }
        return count;
    }

    private void SetWildTask(Citizen worker,WildGroup target, WildZone? zone, bool directed)
    {
        worker.Wild = new() { Role = target.Role, Target = target.Id, Zone = zone?.Id ?? 0, Directed = directed, Started = Day };
        worker.GatherTarget = WildSource(target);
        worker.Worked = 0;
        var crew = target.Crew ??= [];
        if (!crew.Contains(worker.Id)) crew.Add(worker.Id);
        FoodPlan(worker.Nation).WildDistance += worker.Position.DistanceTo(target.Position);
    }

    private void DropWild(Citizen worker)
    {
        var task = worker.Wild;
        if (task != null) WildById(task.Target)?.Crew?.Remove(worker.Id);
        worker.Wild = null;
        worker.GatherTarget = null;
        worker.Worked = 0;
        if (worker.WorkOrder == WorkerOrder.Gather) worker.WorkOrder = WorkerOrder.Automatic;
        worker.Activity = Activity.Idle;
        worker.NextAction = Time + 1;
    }

    private void StartForager(Citizen c, GatherSource source)
    {
        var g = WildById(source.WildGroup) ?? NearbyWild(source.Position,2)
            .FirstOrDefault(a => a.Role == WildRole.Forage);
        if (g == null || !CanOrderWild(c.Nation,g)) { DropWild(c); return; }
        SetWildTask(c,g,DesignatedGround(c.Nation,g),true);
    }

    private void CampWild(Citizen c, Building site)
    {
        var role = site.Kind == BuildingKind.GatheringCamp ? WildRole.Forage : WildRole.Hunt;
        bool manual = c.WorkOrder == WorkerOrder.Workplace;
        var group = WildChoice(c.Nation,site.Position,role,directed:manual,available:manual ? Workers(site.Id) : int.MaxValue);
        if (group == null) { c.Activity = Activity.Idle; c.NextAction = Time + 3; return; }
        SetWildTask(c,group,null,c.WorkOrder == WorkerOrder.Workplace);
    }

    public string WildEquipment(int nation, WildRole role)
    {
        if (role == WildRole.Fish)
            return KnowsFood(nation,10) ? "Commercial trawlers" : KnowsFood(nation,3) ? "Nets and boats" :
                KnowsFood(nation,2,"reed-boats") ? "Reed boats and traps" : KnowsFood(nation,1,"spearcraft") ? "Shore spears" : "Hand fishing";
        return KnowsFood(nation,10) ? "Modern rifles" : KnowsFood(nation,7) ? "Firearms" :
            KnowsFood(nation,5) ? "Crossbows" : KnowsFood(nation,3) ? "Improved bows" : KnowsFood(nation,2) ? "Bows and traps" :
            FoodRules.HuntingGear || KnowsFood(nation,1,"spearcraft") ? "Throwing spears" : "Clubs and stone knives";
    }

    private bool ApproachWild(Citizen c, Point target, float range)
    {
        if (c.Position.DistanceTo(target) <= range && Navigation.Clear(c.Position,target,TravelBarrier(c.Nation)))
        {
            c.Activity = Activity.Gathering;
            return true;
        }
        var goal = AccessiblePoint(c.Nation,target,2.2f,c.Position);
        if (!Travel(c,goal)) c.NextAction = Time + 1.5f;
        c.Activity = Activity.GoingToWork;
        return false;
    }

    private bool WildWork(Citizen c,float dt)
    {
        if (c.Cargo > 0 || c.Wild is not { } task || task.Role == WildRole.Capture) return false;
        int n = c.Nation;
        var plan = FoodPlan(n);
        var group = WildById(task.Target);
        if (group == null || c.WorkOrder is not (WorkerOrder.Gather or WorkerOrder.Automatic or WorkerOrder.Workplace))
        { DropWild(c); return true; }
        var zone = task.Zone == 0 ? DesignatedGround(n,group) : plan.Grounds.Find(z => z.Id == task.Zone);
        if (zone != null) task.Zone = zone.Id;
        bool recovery = Recoverable(n,group);
        if (task.Boat == null && (Day > task.Started + 5 || task.Zone != 0 && zone == null ||
            !task.Directed && (!Enabled(plan,task.Role) || !plan.Automation && c.Workplace == 0) ||
            !recovery && !OpenSeason(n,group,zone,task.Directed)))
        {
            DropWild(c); return true;
        }
        if (zone != null && task.Boat == null && FitGround(c,zone,dt)) return true;
        if (task.Role == WildRole.Fish)
        {
            FishWork(c,task,group,zone,dt);
            return true;
        }
        c.GatherTarget = WildSource(group);
        var traits = group.Traits;
        bool ranged = KnowsFood(n,2) || FoodRules.HuntingGear || KnowsFood(n,1,"spearcraft");
        float reach = recovery || task.Role == WildRole.Forage ? 1.45f :
            KnowsFood(n,10) ? 17 : KnowsFood(n,7) ? 12 : KnowsFood(n,5) ? 10 :
            KnowsFood(n,2) ? 8 : ranged ? 5.5f : 2.7f;
        if (!ApproachWild(c,recovery ? group.KillSite : group.Position,reach)) return true;

        if (task.Role == WildRole.Forage)
        {
            if ((task.Progress += dt) < Rules.GatherSeconds) return true;
            int amount = Math.Min(6,Math.Min(WildAllowance(n,group),group.Count - SafeCount(n,group,zone)));
            if (amount <= 0) { DropWild(c); return true; }
            HarvestWild(n,group,amount);
            plan.Foraged += amount;
            WildLoad(c,group.Plant!.Value,amount);
            return true;
        }

        if (!recovery)
        {
            int party = group.Crew?.Count(id => State.Citizens.TryGetValue(id,out var hunter) &&
                hunter.Health > 0 && hunter.Nation == n && hunter.Wild?.Role == WildRole.Hunt && hunter.Wild.Target == group.Id &&
                hunter.Cargo == 0 && hunter.Position.DistanceTo(group.Position) <= reach + 1) ?? 0;
            if (party < traits.Crew) return true;
            float rate = (KnowsFood(n,7) ? 2.8f : KnowsFood(n,3) ? 2 : ranged ? 1.4f : 1) *
                (zone?.Rank >= 2 ? 1.35f : 1) * (DogAssistance(n,c.Position) ? 1.25f : 1) * (1 + .4f * (party-1));
            if ((task.Progress += dt * rate) < 1.8f + traits.Health) return true;
            if (traits.Dangerous && !ranged && (Day+c.Id+group.Id) % 3 == 0)
            {
                c.Health = Math.Max(1,c.Health - traits.Aggression * 14);
                plan.WildLosses++;
                DropWild(c);
                if (WorkSite(c.Home) is { } home) Travel(c,HomePosition(home,c.Id));
                return true;
            }
            HarvestWild(n,group,1);
            group.Claim = n;
            group.Carrion = traits.Meat;
            group.KillSite = group.Position;
            group.KillDay = Day;
            group.Action = WildAction.Fleeing;
            plan.Hunts++;
            task.Progress = 0;
            Sound?.Invoke(zone?.Rank>=1 && traits.Size<.6f ? GameCue.WildTrap :
                KnowsFood(n,7) ? GameCue.WildRifle : KnowsFood(n,2) ? GameCue.WildBow :
                ranged ? GameCue.WildSpear : GameCue.Wood,c.Position,n);
            return true;
        }
        if ((task.Progress += dt) < (KnowsFood(n,1,"hideworking") ? 1 : 2)) return true;
        float meat = Math.Min(group.Carrion,zone?.Rank >= 3 ? 20 : KnowsFood(n,3) ? 13 : 8);
        group.Carrion -= meat;
        WildLoad(c,traits.Yield,meat,Math.Max(.25f,1-(Day-group.KillDay)*.28f*FoodRules.Spoilage));
        return true;
    }

    private void WildLoad(Citizen c,FoodKind kind,float quantity,float freshness=1)
    {
        c.CargoKind = Resource.Food;
        c.Cargo = quantity;
        c.FoodLoad = kind;
        c.FoodFreshness = freshness;
        c.CargoAlreadyCounted = false;
        c.Worked = 0;
        WorkedAs(c, "Forager", 0);
        Sound?.Invoke(c.Wild?.Role switch
        {
            WildRole.Fish => GameCue.Splash, WildRole.Hunt => GameCue.WildDress, _ => GameCue.WildForage
        },c.Position,c.Nation);
        Deliver(c);
    }

    private void WildDelivery(Citizen c,Building store,float delivered)
    {
        if (delivered <= 0 || c.Wild is not { } task || WildById(task.Target) is not WildGroup group) return;
        var plan = FoodPlan(c.Nation);
        plan.WildDelivered += delivered;
        if(task.Role==WildRole.Forage && group.Plant is FoodKind.Wheat or FoodKind.WildVegetables or
            FoodKind.WildFruits or FoodKind.Roots or FoodKind.Berries or FoodKind.Nuts &&
            KnowsFood(c.Nation,1,"crop-selection"))
        {
            float room=12-FoodStock(c.Nation,store.Id,FoodKind.Seeds);
            if(room>0)PutFood(c.Nation,store.Id,FoodKind.Seeds,Math.Min(room,delivered*.08f));
        }
        if (task.Role == WildRole.Hunt)
        {
            var traits = group.Traits;
            float share = delivered / traits.Meat;
            void Extra(FoodKind food,float units)
            {
                // Leave excess by-products at the kill when stores already
                // hold a working supply. Keep manual collection unrestricted.
                if(!task.Directed && FoodCatalog.Get(food).Group==FoodGroup.Materials &&
                    FoodStock(c.Nation,store.Id,food)>=Math.Max(16,Population(c.Nation)))return;
                PutFood(c.Nation,store.Id,food,share*units);
            }
            if (traits.Form is WildForm.Duck or WildForm.Bird) Extra(FoodKind.Feathers,1);
            else if (traits.Form == WildForm.Bee) Extra(FoodKind.Beeswax,.5f);
            else
            {
                Extra(traits.Form is WildForm.Rabbit or WildForm.Dog or WildForm.Bear ? FoodKind.Fur : FoodKind.Hides,
                    traits.Size * (KnowsFood(c.Nation,1,"hideworking") ? 1.4f : 1));
                Extra(FoodKind.Bones,traits.Size*.6f);
                if (traits.Form == WildForm.Boar) Extra(FoodKind.AnimalFat,1);
                if (traits.Form == WildForm.Elephant) Extra(FoodKind.Ivory,2);
                if (traits.Form is WildForm.Bovine or WildForm.Goat) Extra(FoodKind.Horns,1);
            }
        }
        if (delivered + .001f < c.Cargo) return;
        task.Progress = 0;
        task.Started = Day;
        if (!task.Directed || c.WorkOrder == WorkerOrder.Workplace || c.PendingTasks is { Count: > 0 }) DropWild(c);
    }

    public bool WildStockAvailable(int nation,Point pen,string species) =>
        WildStockAvailable(nation,pen,species,65);

    // Fitted collection stalls let cooperative herders range farther.
    // The herd must still be visible, unprotected and on the same shore.
    private int StockSearchRange(Building pen, StockKind kind)
    {
        var seat=State.Nations[pen.Nation].Seat;
        return seat.Number==445 && seat.Read("milkPen")==pen.Id && Dairy(kind) &&
            pen.Complete && pen.Health>0 && SiteOpen(pen) ?
            (seat.Read("survey")>0 && seat.Read("surveyPen")==pen.Id ? 160 : 100) : 65;
    }

    private bool StockInReach(Building pen, StockKind kind) =>
        WildStockAvailable(pen.Nation,pen.Position,kind.ToString(),StockSearchRange(pen,kind));

    private bool WildStockAvailable(int nation,Point pen,string species,int reach) =>
        NearbyWild(pen,reach).Any(g => g.Plant == null && g.Count > 1 && g.Traits.Domestic == species &&
            !Refuge(nation,g) && CanTrack(nation,g) && SameShore(pen,g.Position));

    private bool TryCatchWild(Citizen person,Building pasture,StockKind kind)
    {
        string species=kind.ToString();
        var task = person.Wild;
        if (task?.Role != WildRole.Capture || WildById(task.Target) is not WildGroup g || g.Traits.Domestic != species)
        {
            var group = NearbyWild(pasture.Position,StockSearchRange(pasture,kind)).Where(a => a.Plant == null && a.Count > 1 &&
                a.Traits.Domestic == species && !Refuge(person.Nation,a) && CanTrack(person.Nation,a) &&
                SameShore(pasture.Position,a.Position)).MinBy(a => person.Position.DistanceTo(a.Position));
            if (group == null) return false;
            task = person.Wild = new WildTask { Role = WildRole.Capture, Target = group.Id, Started = Day };
            (group.Crew ??= []).Add(person.Id);
            g = group;
        }
        if (!task.Caught)
        {
            if (g.Count <= 1 || Refuge(person.Nation,g) || !CanTrack(person.Nation,g) || Day-task.Started > 6)
            { DropWild(person); return false; }
            person.GatherTarget = WildSource(g);
            if (!ApproachWild(person,g.Position,3.6f) || (task.Progress += .5f) < 3) return false;
            Lose(g,1);
            task.Caught = true;
            person.GatherTarget = null;
        }
        if (!ReachWork(person,pasture)) return false;
        person.Wild = null;
        return true;
    }
}
