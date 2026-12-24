namespace Sovereign.Core;

public sealed partial class Simulation
{
    public string? PlacementProblem(int nation, BuildingKind kind, Point p, bool checkFunds = true)
    {
        var replacing = kind == BuildingKind.Gate ? WallAt(nation, p) : null;
        if (replacing is not null) p = replacing.Position;
        var rule = Rules.Buildings[kind];
        if (checkFunds && !State.Nations[nation].CanAfford(rule.Cost))
            return "Insufficient materials";
        if (!Terrain.Walkable(p) || Terrain.Height(p) < 0.7f || Terrain.Slope(p) > (kind == BuildingKind.Road ? 0.74f : 0.47f))
            return "Choose stable ground above water";
        for (int i = 0; i < 6; i++)
        {
            var edge = p + Point.Polar(i * MathF.Tau / 6, rule.Radius);
            if (!Terrain.Walkable(edge) || MathF.Abs(Terrain.Height(edge) - Terrain.Height(p)) > rule.Radius * 0.65f)
                return "The footprint crosses water or steep ground";
        }

        int owner = Borders.OwnerAt(p);
        if (owner >= 0 && owner != nation)
            return "Claimed by a rival nation";
        var foothold = _sites.Around(p, 82).Where(b => b.Nation == nation && b.Complete &&
            b.Health > 0 && b.Kind != BuildingKind.Road &&
            b.Position.DistanceTo(p) < MathF.Max(26, Rules.Buildings[b.Kind].Influence + 15))
            .MinBy(b => b.Position.DistanceTo(p));
        if (foothold is null)
            return "Build closer to a completed settlement";
        if (kind == BuildingKind.Farm && Terrain.Fertility(p) < 0.31f)
            return "Farms require fertile ground";
        if (rule.Deposit is DepositKind deposit && !Terrain.NearDeposit(p, deposit))
            return $"Build near a {deposit.ToString().ToLowerInvariant()} deposit";
        foreach (var site in _sites.Around(p, 15))
        {
            if (site.Health <= 0 || site.Id == replacing?.Id)
                continue;
            float gap = kind == BuildingKind.Road && site.Kind == BuildingKind.Road ? 1.05f :
                IsRampart(kind) && IsRampart(site.Kind) ? 1.18f :
                (IsRampart(kind) && site.Kind == BuildingKind.Watchtower || kind == BuildingKind.Watchtower && IsRampart(site.Kind))
                    ? 2.48f : rule.Radius + Rules.Buildings[site.Kind].Radius + 0.55f;
            if (site.Position.DistanceTo(p) < gap)
                return "This footprint overlaps construction";
        }
        return null;
    }

    public bool Place(int nation, BuildingKind kind, Point p, out string reason, bool autonomous = false)
    {
        var replacing = kind == BuildingKind.Gate ? WallAt(nation, p) : null;
        if (replacing is not null) p = replacing.Position;
        reason = PlacementProblem(nation, kind, p) ?? "";
        if (reason.Length > 0)
            return false;
        var hall = Refuges(nation).MinBy(b => b.Position.DistanceTo(p));
        if (hall is null || Navigation.Route(hall.Position, p).Count == 0)
        {
            reason = "No worker route from your settlement";
            return false;
        }
        foreach (var (resource, amount) in Rules.Buildings[kind].Cost)
            State.Nations[nation].Spend(resource, amount);
        var site = replacing ?? AddBuilding(nation, kind, p, 0);
        if (replacing is not null)
        {
            if (site.Complete) State.RoadRevision++;
            site.Kind = kind;
            site.Progress = 0;
            site.Health = Rules.Buildings[kind].Health;
        }
        site.AutoStaffConstruction = autonomous || State.Nations[nation].Computer;
        if (autonomous)
            Tell(nation, "Residents started a new home.");
        return true;
    }

    public bool Cancel(int nation, int id)
    {
        if (!State.Buildings.TryGetValue(id, out var site) || site.Nation != nation || site.Complete)
            return false;
        foreach (var (resource, cost) in Rules.Buildings[site.Kind].Cost)
            State.Nations[nation].Refund(resource, cost * (1 - site.Progress), Storage(nation, resource));
        site.Health = 0;
        RemoveCasualties();
        return true;
    }

    public bool CanAutoStaff(Building building) =>
        building.AutoStaffConstruction && State.Nations[building.Nation].ConstructionAutomation;

    public void SetConstructionAutomation(int nation, bool enabled)
    {
        State.Nations[nation].ConstructionAutomation = enabled;
        if (enabled)
            return;
        foreach (var worker in State.Citizens.Values)
            if (worker.Nation == nation && worker.WorkOrder == WorkerOrder.Automatic &&
                State.Buildings.TryGetValue(worker.Workplace, out var site) && !site.Complete)
                Release(worker);
        RefreshAssignments();
    }

    public void TogglePriority(int nation, int site)
    {
        if (State.Buildings.TryGetValue(site, out var building) && building.Nation == nation && !building.Complete)
        {
            building.Priority = building.Priority == 0 ? 1 : 0;
            if (!CanAutoStaff(building))
                return;
            foreach (var citizen in State.Citizens.Values)
                if (citizen.Nation == nation && citizen.WorkOrder == WorkerOrder.Automatic &&
                    State.Buildings.TryGetValue(citizen.Workplace, out var assigned) &&
                    !assigned.Complete && assigned.Priority < building.Priority)
                    Release(citizen);
        }
    }

    public string Occupation(Citizen c)
    {
        if (c.Unit is UnitKind unit) return UnitName(unit);
        if (c.Reserved) return "Recruit";
        if (!c.Adult) return "Child";
        if (c.Age >= Rules.RetirementAge) return "Retired";
        if (c.GatherTarget is GatherSource source) return $"{source.Resource} gatherer";
        if (c.WorkOrder == WorkerOrder.Hold) return "Directed worker";
        if (!State.Buildings.TryGetValue(c.Workplace, out var site)) return "Unemployed";
        if (!site.Complete) return "Builder";
        return site.Kind switch
        {
            BuildingKind.Farm => "Farmer", BuildingKind.LumberCamp => "Forester",
            BuildingKind.Quarry => "Quarrier", BuildingKind.IronMine => "Miner",
            BuildingKind.Marketplace => "Merchant", BuildingKind.Barracks => "Trainer",
            BuildingKind.Watchtower => "Sentinel", _ => "Laborer"
        };
    }

    private Building AddBuilding(int nation, BuildingKind kind, Point p, float progress)
    {
        var building = new Building
        {
            Id = State.NextId++, Nation = nation, Kind = kind, Position = p, Progress = progress,
            Health = Rules.Buildings[kind].Health, CropStock = Rules.Buildings[kind].Crops * progress
        };
        State.Buildings.Add(building.Id, building);
        _sites.Add(p, building);
        if (building.Complete && AffectsPaving(building)) State.RoadRevision++;
        return building;
    }

    private IEnumerable<Building> Refuges(int nation) => State.Buildings.Values.Where(b => b.Nation == nation &&
        b.Complete && b.Health > 0 && Rules.Buildings[b.Kind].Storage > 0);

    private static void Release(Citizen c)
    {
        c.Workplace = 0;
        c.Worked = 0;
        c.Path.Clear();
        c.Waypoint = 0;
        c.NextAction = 0;
        c.Activity = Activity.Idle;
        if (c.WorkOrder == WorkerOrder.Build) c.WorkOrder = WorkerOrder.Hold;
    }

    private void AssignJobsAndHomes()
    {
        foreach (var nation in State.Nations)
        {
            var sites = State.Buildings.Values.Where(b => b.Nation == nation.Id && b.Health > 0).ToArray();
            var homes = sites.Where(b => b.Complete && Capacity(b) > 0).ToArray();
            var jobs = sites.Where(b => b.Complete
                ? Workers(b.Id) < Rules.Buildings[b.Kind].Jobs &&
                    (nation.Computer || b.Kind is not (BuildingKind.Farm or BuildingKind.LumberCamp or BuildingKind.Quarry or BuildingKind.IronMine))
                : CanAutoStaff(b) && Workers(b.Id) < Rules.Buildings[b.Kind].Builders)
                .OrderByDescending(b => b.Priority).ThenBy(b => b.Complete).ThenBy(b => b.Id).ToList();

            foreach (var c in State.Citizens.Values.Where(c => c.Nation == nation.Id && c.Health > 0))
            {
                if (c.Home == 0 || !State.Buildings.ContainsKey(c.Home))
                {
                    var home = homes.Where(h => Residents(h.Id) < Capacity(h))
                        .MinBy(h => h.Position.DistanceTo(c.Position));
                    c.Home = home?.Id ?? 0;
                    if (home is not null)
                        _residents[home.Id] = Residents(home.Id) + 1;
                }

                if (!CanOrder(c, nation.Id) || c.WorkOrder != WorkerOrder.Automatic)
                    continue;
                if ((c.Workplace != 0 && State.Buildings.ContainsKey(c.Workplace)) || c.Cargo > 0 || jobs.Count == 0)
                    continue;
                var job = jobs[0];
                Assign(c, job);
                if (Workers(job.Id) >= (job.Complete ? Rules.Buildings[job.Kind].Jobs : Rules.Buildings[job.Kind].Builders))
                    jobs.RemoveAt(0);
            }

            var urgent = jobs.FirstOrDefault(b => !b.Complete && (b.Priority > 0 || b.Kind == BuildingKind.House));
            if (urgent is null)
                continue;
            var available = State.Citizens.Values.Where(c => c.Nation == nation.Id && c.Health > 0 && c.Cargo == 0 &&
                !c.Moving && c.Activity == Activity.Working && State.Buildings.TryGetValue(c.Workplace, out var site) &&
                site.Complete && Workers(site.Id) > 1 && (site.Kind != BuildingKind.Farm || nation.Amount(Resource.Food) > 160))
                .MinBy(c => c.Position.DistanceTo(urgent.Position));
            if (available is not null)
            {
                _assigned[available.Workplace]--;
                Release(available);
                Assign(available, urgent);
            }
        }
    }

    private void Assign(Citizen worker, Building job)
    {
        worker.Workplace = job.Id;
        worker.NextAction = 0;
        _assigned[job.Id] = Workers(job.Id) + 1;
    }

    private Point Entrance(Building b, int id)
    {
        Point door = BuildingEntrance(b);
        float spread = b.Kind == BuildingKind.Road ? 0.52f : 0.68f;
        var approach = door + Point.Polar(id * 2.399963f, spread);
        return Terrain.Walkable(approach) ? approach : door;
    }

    private void Move(Citizen c, float dt)
    {
        if (!c.Moving)
            return;
        var roads = Paving;
        bool fortified = TravelBarrier(c.Nation) is not null;
        if (c.RouteRoadRevision != State.RoadRevision && c.Id % Rules.TickRate == Tick % Rules.TickRate)
        {
            var preferred = TravelRoute(c.Position, c.Destination, c.Nation);
            if (preferred.Count > 0)
                FollowRoute(c, c.Destination, preferred);
            else
                c.RouteRoadRevision = State.RoadRevision;
        }
        float baseSpeed = c.Unit is UnitKind unit ? Rules.Units[unit].Speed : Rules.WalkingSpeed;
        float remaining = dt;
        while (remaining > 0.00001f && c.Moving)
        {
            Point direction = c.Path[c.Waypoint] - c.Position;
            float distance = direction.Length;
            if (distance <= 0.0001f)
            {
                c.Position = c.Path[c.Waypoint++];
                continue;
            }
            float sampleDistance = Math.Min(distance, roads.Count == 0 && !fortified ? remaining * baseSpeed : 0.55f);
            float speed = baseSpeed * roads.SpeedAt(c.Position + direction * (sampleDistance * 0.5f / distance));
            float traveled = Math.Min(sampleDistance, remaining * speed);
            remaining -= traveled / speed;
            Point next = c.Position + direction * (traveled / distance);
            if (fortified && BlocksMovement(c.Nation, next) && !BlocksMovement(c.Nation, c.Position))
            {
                var detour = TravelRoute(c.Position, c.Destination, c.Nation);
                FollowRoute(c, c.Destination, detour);
                return;
            }
            if (traveled >= distance)
                c.Position = c.Path[c.Waypoint++];
            else
                c.Position += direction * (traveled / distance);
        }
    }

    private bool Travel(Citizen c, Point p)
    {
        if (c.Moving && c.Destination.DistanceTo(p) < 0.75f)
            return true;
        FollowRoute(c, p, TravelRoute(c.Position, p, c.Nation));
        return c.Moving;
    }

    private void FollowRoute(Citizen c, Point p, List<Point> route)
    {
        c.Path = route;
        c.Waypoint = 0;
        c.Destination = p;
        c.RouteRoadRevision = State.RoadRevision;
    }
}
