using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum VesselKind { CoastalScout, CargoShip, TroopTransport, Warship, Escort }

public sealed record VesselRule(string Name, Dictionary<Resource, float> Cost, int Crew, int Seats, float Cargo,
    float Work, float Speed, float Health, float Range = 0, float Damage = 0);

public sealed class VesselProject
{
    public VesselKind Kind { get; set; }
    public int[] Crew { get; set; } = [];
    public float Progress { get; set; }
}

public sealed class Vessel
{
    public int Id { get; set; }
    public int Nation { get; set; }
    public VesselKind Kind { get; set; }
    public Point Position { get; set; }
    public float Health { get; set; }
    public int HomePort { get; set; }
    public int[] Crew { get; set; } = [];
    public int[] Passengers { get; set; } = [];
    public List<Point> Path { get; set; } = [];
    public int Waypoint { get; set; }
    // Navigation owns Path. Only player-ordered, unstarted destinations are editable.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<Point>? SeaOrders { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool PauseSeaOrders { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? SeaBlock { get; set; }
    public float[] Hold { get; set; } = new float[Sovereign.Core.Nation.ResourceCount];
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<FoodLot>? CargoLots { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int FoodPort { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public CommercialVoyage? Commerce { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public EscortDuty? Escort { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public CourtPassage? Passage { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public FamilyBooking? Ferry { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public HullRepair? Repair { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int DefendingPort { get; set; }
    [JsonIgnore] public bool ReservedForPassage => Passage is not null || Ferry is not null;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Patrolling { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool AvoidPatrols { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool TakePrizes { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public float Plating {get;set;}
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int MedicalStores {get;set;}
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int TreatmentDay {get;set;}
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool RescueDrone {get;set;}
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ObservedPort {get;set;}
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int TideUntil {get;set;}
    public bool Moving => Waypoint < Path.Count;
}

public sealed partial class Simulation
{
    private WaterNavigation? _water;
    public WaterNavigation Water => _water ??= new WaterNavigation(Terrain);
    public static bool IsPort(BuildingKind kind) => kind is BuildingKind.Dock or BuildingKind.Shipyard;

    public float CargoLimit(Vessel ship) => Rules.Vessels[ship.Kind].Cargo +
        (HasAges && ship.Kind==VesselKind.CargoShip && HasService(State.Nations[ship.Nation],"deep-keels") ? 12 : 0);

    public Point? Berth(Point shore)
    {
        for (int ring = 1; ring <= 5; ring++)
        for (int i = 0; i < 16; i++)
        {
            Point p = shore + Point.Polar(i * MathF.Tau / 16, 4 + ring * 2);
            if (Water.Open(p) && Water.Open(p + Point.Polar(i * MathF.Tau / 16, 3))) return p;
        }
        return null;
    }

    public string? LayKeel(int nation, int port, VesselKind kind)
    {
        if (!State.Buildings.TryGetValue(port, out var site) || site.Nation != nation || !site.Complete || site.Health <= 0 ||
            !IsPort(site.Kind) || Berth(site.Position) is null || !Rules.Vessels.TryGetValue(kind, out var hull))
            return "Select an operating coastal port";
        if (site.Kind == BuildingKind.Dock && kind is not (VesselKind.CoastalScout or VesselKind.CargoShip))
            return "This vessel needs a Shipyard";
        if (site.VesselWork is not null || State.Vessels.Values.Any(v => v.Repair?.Port == port))
            return "The slipway is occupied";
        if (Workers(site.Id) == 0) return "The port needs workers";
        if (!CanPayNearby(nation, hull.Cost, BuildingEntrance(site))) return "The port needs materials and funding";
        int heir = PresumptiveHeir(nation)?.Id ?? 0;
        var crew = State.Citizens.Values.Where(p => CanOrder(p, nation) && p.Id != State.Nations[nation].Leader?.Citizen && p.Id != heir &&
                p.Workplace != port && p.Cargo <= .001f && p.WorkOrder == WorkerOrder.Automatic && SameShore(p.Position, site.Position) &&
                p.PendingTasks is not { Count: > 0 } && p.Migration is null && p.Resupply is null && p.Supply is null &&
                p.Freight is null && p.StrikeUntilDay <= Day &&
                (!State.Nations[nation].Computer || !State.Buildings.TryGetValue(p.Workplace, out var job) ||
                    job.Complete && !FoodWork(job) && Workers(job.Id) > job.MinimumWorkers))
            .OrderBy(p => p.Workplace != 0).ThenBy(p => p.Position.DistanceTo(site.Position)).ThenBy(p => p.Id).Take(hull.Crew).ToArray();
        if (crew.Length != hull.Crew) return "Too few eligible citizens to crew the vessel";
        var routes = crew.Select(p => TravelRoute(p.Position, Entrance(site, p.Id), nation)).ToArray();
        if (routes.Any(path => path.Count == 0)) return "The crew cannot reach this berth";
        foreach (var (resource, amount) in hull.Cost) SpendNear(nation, resource, amount, BuildingEntrance(site));
        for (int i = 0; i < crew.Length; i++)
        {
            var person = crew[i];
            Release(person);
            person.Reserved = true;
            person.Activity = Activity.Training;
            FollowRoute(person, Entrance(site, person.Id), routes[i]);
        }
        site.VesselWork = new VesselProject { Kind = kind, Crew = crew.Select(p => p.Id).ToArray() };
        return null;
    }

    public bool CanLandAt(Vessel vessel,int port) => !vessel.ReservedForPassage &&
        vessel.Passengers.Length>0 && Docked(vessel,port)!=null;

    public bool Sail(int nation, int id, Point target)
    {
        if (!State.Vessels.TryGetValue(id, out var ship) || ship.Nation != nation || ship.Health <= 0 ||
            ship.ReservedForPassage || !HasCrew(ship)) return false;
        if (!SetCourse(ship, target, ship.AvoidPatrols)) return false;
        ResetSeaQueue(ship);
        ship.Repair = null;
        ship.DefendingPort = 0;
        ship.Commerce = null;
        ship.Escort = null;
        ship.Patrolling = false;
        return true;
    }

    public string? OrderSeaPatrol(int nation, int id, Point? destination)
    {
        if (!State.Vessels.TryGetValue(id, out var ship) || ship.Nation != nation || ship.Health <= 0 ||
            ship.Kind is not (VesselKind.CoastalScout or VesselKind.Warship or VesselKind.Escort))
            return "Choose a scout, escort or warship from your fleet";
        if (destination is not Point target)
        {
            if (!ship.Patrolling) return "This vessel is not on patrol";
            ship.Patrolling = false;
            ship.Path.Clear();
            ship.Waypoint = 0;
            Record(HistoricalEventKind.Voyage, nation, id, Rules.Vessels[ship.Kind].Name, ship.Position, "Patrol ended");
            return null;
        }
        if (ship.Commerce is not null || !HasCrew(ship) || State.Wars.Values.Any(w => w.Ended is null && w.BlockadeShip == id))
            return "The vessel needs a crew and must be free of other duties";
        if (ship.SeaOrders is not null) return "Clear queued sailing orders before starting a patrol";
        if (target.DistanceTo(ship.Position) < 4) return "Choose a point at least four metres from the ship";
        var route = Water.Route(ship.Position, target);
        if (route.Count == 0) return "Choose a reachable patrol point in open water";
        // Keep both endpoints. Coastlines are fixed, so each return trip can
        // retrace the original navigable segments without another search.
        route.Insert(0, ship.Position);
        ship.Repair = null;
        ship.DefendingPort = 0;
        ship.Path = route;
        ship.Waypoint = 1;
        ship.Patrolling = true;
        ship.Escort = null;
        Record(HistoricalEventKind.Voyage, nation, id, Rules.Vessels[ship.Kind].Name, ship.Position, "Coastal patrol began");
        return null;
    }

    private bool SetCourse(Vessel ship, Point target, bool avoidGuns = false)
    {
        var path = avoidGuns ? ConvoyRoute(ship.Nation, ship.Position, target) : Water.Route(ship.Position, target);
        if (path.Count == 0) return false;
        ship.Path = path;
        ship.Waypoint = 0;
        return true;
    }

    private Building? Docked(Vessel vessel, int port) =>
        State.Buildings.TryGetValue(port, out var landing) && landing.Nation == vessel.Nation && IsPort(landing.Kind) &&
        landing.Complete && landing.Health > 0 && !vessel.Moving && Berth(landing.Position) is Point water &&
        vessel.Position.DistanceTo(water) <= 3.8f && !NavalBlockade(vessel.Nation, water) ? landing : null;

    public bool NavalBlockade(int nation, Point at) => State.Vessels.Values.Any(enemy => BlocksBerth(enemy, nation, at));

    private bool BlocksBerth(Vessel enemy, int nation, Point at) => enemy.Health > 0 && HasCrew(enemy) &&
        MayFight(nation, enemy.Nation) && Rules.Vessels[enemy.Kind] is { Damage: > 0 } hull &&
        enemy.Position.DistanceTo(at) <= hull.Range && Water.Clear(enemy.Position, at);

    private bool HasCrew(Vessel ship) => ship.Crew.Any(id => State.Citizens.TryGetValue(id, out var sailor) &&
        sailor.Health > 0 && sailor.Nation == ship.Nation && sailor.Embarked == ship.Id);

    public int Embark(int nation, int id, int port, IEnumerable<int> passengers)
    {
        if (!State.Vessels.TryGetValue(id, out var ship) || ship.Nation != nation ||
            ship.ReservedForPassage || Docked(ship, port) is not Building landing)
            return 0;
        int remaining = Rules.Vessels[ship.Kind].Seats - ship.Passengers.Length;
        var boarded = new List<int>();
        foreach (int passenger in passengers.Distinct())
        {
            if (boarded.Count >= remaining) break;
            if (!State.Citizens.TryGetValue(passenger, out var person) || person.Nation != nation || person.Health <= 0 ||
                person.Reserved || person.Court is not null || person.Migration is { Transport: > 0 } ||
                person.Embarked != 0 || person.Cargo > .001f ||
                person.Position.DistanceTo(BuildingEntrance(landing)) > 7) continue;
            Release(person);
            person.Embarked = ship.Id;
            person.Activity = Activity.Resting;
            boarded.Add(person.Id);
        }
        ship.Passengers = [..ship.Passengers, ..boarded];
        return boarded.Count;
    }

    public int Disembark(int nation, int id, int port)
    {
        if (!State.Vessels.TryGetValue(id, out var ship) || ship.Nation != nation ||
            ship.ReservedForPassage || Docked(ship, port) is not Building landing)
            return 0;
        return LandPassengers(ship, landing, rescuedOnly: false);
    }

    private int LandPassengers(Vessel ship, Building landing, bool rescuedOnly)
    {
        int nation = ship.Nation;
        var stayed = new List<int>();
        int count = 0;
        foreach (int passenger in ship.Passengers)
        {
            if (!State.Citizens.TryGetValue(passenger, out var person) || person.Health <= 0 ||
                person.Embarked != ship.Id) continue;
            if (rescuedOnly && person.RescuedFrom == 0)
            {
                stayed.Add(passenger);
                continue;
            }
            Point ground = Entrance(landing, passenger);
            if (!Terrain.Walkable(ground) || BlocksMovement(nation, ground))
            {
                stayed.Add(passenger);
                continue;
            }
            if (person.RescuedFrom > 0)
            {
                Record(HistoricalEventKind.Rescue, person.Nation, person.Id, person.PersonalName, ground,
                    $"Brought ashore at {Rules.Buildings[landing.Kind].Name} #{landing.Id} after leaving ship #{person.RescuedFrom}", landing.Id);
                person.RescuedFrom = 0;
            }
            person.Embarked = 0;
            person.Position = ground;
            person.Activity = Activity.Idle;
            count++;
        }
        ship.Passengers = stayed.ToArray();
        return count;
    }

    public float TransferShipCargo(int nation, int id, int port, Resource material, float amount, bool load)
    {
        if (material == Resource.Gold || !Enum.IsDefined(material) || !float.IsFinite(amount) || amount <= 0 ||
            !State.Vessels.TryGetValue(id, out var ship) || ship.Nation != nation || ship.Commerce is not null ||
            ship.ReservedForPassage || Docked(ship, port) is not Building landing)
            return 0;
        var faction = State.Nations[nation];
        int index = (int)material;
        if (load)
        {
            float available = HasLocalInventories ? Math.Max(0, LocalStock(landing, material) - ReservedAt(landing.Id, material)) : faction.Amount(material);
            float moved = Math.Clamp(amount, 0, Math.Max(0, Math.Min(available, CargoLimit(ship) - ship.Hold.Sum())));
            if (HasFood && material == Resource.Food && moved > 0)
            {
                ship.FoodPort = ship.CargoLots is not { Count: > 0 } || ship.FoodPort == port ? port : 0;
                (ship.CargoLots ??= []).AddRange(PackFood(nation, port, moved));
            }
            if (HasLocalInventories && moved > 0) landing.Inventory![index] -= moved;
            TransferFromStores(nation, material, moved);
            ship.Hold[index] += moved;
            if(moved>0 && faction.Seat.Number==518)PrizeTransfer(faction,ship,landing,material,moved,true);
            return moved;
        }
        float room = CargoSpace(landing, material, ship.Id);
        float unloaded = Math.Clamp(amount, 0, Math.Max(0, Math.Min(room, ship.Hold[index])));
        if (material == Resource.Food && unloaded > 0)
        {
            UnpackFood(landing, ship.CargoLots, unloaded);
            if (unloaded == ship.Hold[index]) { ship.CargoLots = null; ship.FoodPort = 0; }
        }
        if (HasLocalInventories && unloaded > 0)
        {
            landing.Inventory ??= new float[Nation.ResourceCount];
            landing.Inventory[index] += unloaded;
        }
        faction.Stock[index] += unloaded;
        ship.Hold[index] -= unloaded;
        if(unloaded>0 && faction.Seat.Number==518)PrizeTransfer(faction,ship,landing,material,unloaded,false);
        return unloaded;
    }

    private void AdvanceShipyards()
    {
        AdvanceHullRepairs();
        ReviewHarbourDefence();
        foreach (var port in State.Buildings.Values.Where(b => b.VesselWork is not null && b.Health > 0))
        {
            var job = port.VesselWork!;
            var crew = job.Crew.Where(State.Citizens.ContainsKey).Select(id => State.Citizens[id]).Where(p => p.Health > 0).ToArray();
            if (crew.Length != job.Crew.Length)
            {
                ReleaseShipProject(port);
                continue;
            }
            if (!OnDuty(port)) continue;
            bool ready = true;
            foreach (var member in crew)
                if (member.Moving || member.Position.DistanceTo(Entrance(port, member.Id)) > .84f)
                {
                    if (!member.Moving) Travel(member, Entrance(port, member.Id));
                    ready = false;
                }
            if (!ready) continue;
            job.Progress += Policy(port.Nation).Factor(NationEffect.Shipbuilding);
            var hull = Rules.Vessels[job.Kind];
            if (job.Progress < hull.Work || Berth(port.Position) is not Point berth) continue;
            var ship = new Vessel { Id = State.NextId++, Nation = port.Nation, Position = berth, Kind = job.Kind,
                Health = hull.Health, Crew = job.Crew, HomePort = port.Id };
            State.Vessels.Add(ship.Id, ship);
            foreach (var member in crew)
            {
                member.Reserved = false;
                member.Embarked = ship.Id;
                member.Activity = Activity.Resting;
            }
            port.VesselWork = null;
            Record(HistoricalEventKind.Voyage, port.Nation, ship.Id, hull.Name, berth, "Vessel launched", port.Id);
            Tell(port.Nation, $"{hull.Name} ready to sail.");
            DeployVessel(port, ship);
        }
    }

    private void ReleaseShipProject(Building port)
    {
        if (port.VesselWork is not VesselProject project) return;
        foreach (int id in project.Crew)
            if (State.Citizens.TryGetValue(id, out var person))
            {
                person.Reserved = false;
                Release(person);
            }
        port.VesselWork = null;
    }

    public float SailingSpeed(Vessel vessel) => SailingDistance(vessel, 1f);

    private float SailingDistance(Vessel vessel, float seconds)
    {
        var rule = Rules.Vessels[vessel.Kind];
        float sailing = SailingWeather(vessel.Position);
        if (HasAges && vessel.Plating > 0) sailing = 1 - (1 - sailing) * .5f;
        float speed = seconds * rule.Speed * sailing *
            NearbyMonument(vessel.Nation, vessel.Position, BuildingKind.HarbourBeacon, 1.18f) *
            Policy(vessel.Nation).Factor(NationEffect.Sailing) * (HasAges ? ResearchFactor(vessel.Nation, NationEffect.Sailing) : 1);
        if (HasAges && vessel.Moving && vessel.Commerce is { Returning:true } &&
            HasService(State.Nations[vessel.Nation], "navigation-tables")) speed *= 1.15f;
        if (HasAges && vessel.Moving && vessel.TideUntil > Day && HasService(State.Nations[vessel.Nation], "tidal-almanac") &&
            State.Buildings.TryGetValue(vessel.ObservedPort, out var observed) && observed.Health > 0 && observed.Nation == vessel.Nation &&
            vessel.Position.DistanceTo(observed.Position) < 14 && !NavalBlockade(vessel.Nation, vessel.Position))
            speed *= 1.3f;
        return speed;
    }

    private void AdvanceVessels(bool combat)
    {
        foreach (var vessel in State.Vessels.Values)
        {
            if (vessel.Health <= 0) continue;
            var rule = Rules.Vessels[vessel.Kind];
            if (!HasCrew(vessel))
            {
                if (vessel.Passage is not null) EndPassage(vessel, "The transport lost its crew");
                ResetSeaQueue(vessel);
                vessel.Path.Clear();
                vessel.Waypoint = 0;
                vessel.Commerce = null;
                vessel.Patrolling = false;
                if (vessel.Escort is not null) StandDown(vessel, false);
                if (vessel.Ferry is { } stranded) AdvanceFamilyShip(vessel, stranded);
                continue;
            }
            if(HasAges&&vessel.MedicalStores>0&&Tick%Rules.TickRate==0)InfirmaryAtSea(vessel);
            if (combat && vessel.Moving && (vessel.Kind is VesselKind.CargoShip or VesselKind.TroopTransport ||
                SurveyingWaters(vessel))) CheckConvoyCourse(vessel);
            if (vessel.Escort is { } duty) FollowVessel(vessel, duty);
            bool underWay = vessel.Moving;
            float budget = SailingDistance(vessel, Step);
            while (budget > .0001f && vessel.Moving)
            {
                Point next = vessel.Path[vessel.Waypoint];
                float distance = vessel.Position.DistanceTo(next);
                if (distance <= budget)
                {
                    vessel.Position = next;
                    vessel.Waypoint++;
                    budget -= distance;
                }
                else
                {
                    vessel.Position = Point.Lerp(vessel.Position, next, budget / distance);
                    break;
                }
            }
            if (underWay && !vessel.Moving && vessel.Patrolling && vessel.Path.Count > 1)
            {
                vessel.Path.Reverse();
                vessel.Waypoint = 1;
            }
            if (underWay && !vessel.Moving && vessel.Escort is null)
                Record(HistoricalEventKind.Voyage, vessel.Nation, vessel.Id, rule.Name, vessel.Position, "Voyage completed");
            if(HasAges&&underWay&&!vessel.Moving&&HasService(State.Nations[vessel.Nation],"tidal-almanac")&&
                State.Buildings.Values.FirstOrDefault(b=>IsPort(b.Kind)&&Docked(vessel,b.Id)!=null) is {} chart)
            {
                vessel.ObservedPort=chart.Id;vessel.TideUntil=Day+8;
            }
            if (!vessel.Moving && vessel.SeaOrders is not null && !vessel.PauseSeaOrders)
                StartSeaOrder(vessel);
            if (vessel.Passage is { } passage) AdvancePassage(vessel, passage);
            if (vessel.Ferry is { } ferry) AdvanceFamilyShip(vessel, ferry);
            if (Tick % Rules.TickRate == 0)
            {
                if (vessel.Passengers.Length > 0) LandSurvivors(vessel);
                if (vessel.Commerce is not null) AdvanceCommercialVessel(vessel);
            }
            if (!combat || rule.Damage <= 0) continue;
            var enemy = State.Vessels.Values.FirstOrDefault(other => MayFight(vessel.Nation, other.Nation) && other.Health > 0 &&
                vessel.Position.DistanceTo(other.Position) <= rule.Range && Water.Clear(vessel.Position, other.Position));
            if (enemy is null) continue;
            var target = ScreenedTarget(vessel, enemy, rule.Range);
            if (!TryTakePrize(vessel, target)) target.Health -= HasAges?NavalImpact(target,rule.Damage):rule.Damage;
        }
        if (!combat) return;
        foreach (var vessel in State.Vessels.Values.Where(ship => ship.Health <= 0).ToArray())
        {
            if (vessel.Passage is not null) EndPassage(vessel, "The transport sank");
            if (vessel.Ferry is { } lost)
            {
                ReleaseBooking(BookedFamily(vessel, lost), true);
                vessel.Ferry = null;
            }
            RescueSurvivors(vessel);
            State.Vessels.Remove(vessel.Id);
            ReleaseEscorts(vessel);
        }
    }

    private void ReleaseEscorts(Vessel vessel)
    {
        foreach (var guard in State.Vessels.Values)
            if (guard.Health > 0 && guard.Escort is { } order && order.Ship == vessel.Id)
                StandDown(guard, order.Commercial);
    }
}
