namespace Sovereign.Core;

public sealed class RailLine
{
    public int Id { get; set; }
    public int Nation { get; set; }
    public int From { get; set; }
    public int To { get; set; }
    public Point[] Path { get; set; } = [];
    public float Length { get; set; }
    public float Construction { get; set; }
    public float Health { get; set; } = 100;
    public bool Closed { get; set; }
    // Composite paths are transient and never enter the campaign's line list.
    internal int Via { get; init; }
    internal RailLine? FirstLeg { get; init; }
    internal RailLine? LastLeg { get; init; }
}

public sealed record ExportSlot(int Treaty, long Until);

public sealed class FreightTrain
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ExportSlot? AwaitingSignal { get; set; }
    public int Id { get; set; }
    public int Line { get; set; }
    public Resource Material { get; set; }
    public float Reserve { get; set; }
    public float Load { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<FoodLot>? CargoLots { get; set; }
    public float Delivered { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public RailSchedule? Schedule { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public long? LastPickup { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public RailReceipt[]? Receipts { get; set; }
    public float Distance { get; set; }
    public bool Returning { get; set; }
    public bool Moving { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Via { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int TreatyId { get; set; }
    public long ReadySince { get; set; }
    public string Status { get; set; } = "Awaiting dispatch";
    // Null means this locomotive has no passenger coach.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int[]? Passengers { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int PassengerTrips { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool WaitingToUnload { get; set; }
}

public sealed record RailwayPlan(Point[] Path, float Length, Dictionary<Resource, float> Cost, string? Problem);

public sealed partial class Simulation
{
    private readonly Dictionary<int, HashSet<(int, int)>> _railBlocks = [];
    private static readonly Dictionary<Resource, float> LocomotiveCost = new()
        { [Resource.Steel] = 14, [Resource.Tools] = 6, [Resource.Wood] = 8, [Resource.Gold] = 16 };

    private bool RailStation(int nation, int id) => State.Buildings.TryGetValue(id, out var station) &&
        station.Nation == nation && station.Kind == BuildingKind.FreightStation && station.Complete && station.Health > 0;

    public RailwayPlan SurveyRail(int nation, int from, int to)
    {
        if (!HasLocalInventories || !State.Nations[nation].Research.Completed.Contains("rail-engineering"))
            return new([], 0, [], "Railways need local inventories and rail engineering");
        if (from == to || !RailStation(nation, from) || !RailDestination(nation, to))
            return new([], 0, [], "Select two distinct completed freight stations");
        if (State.Railways.Values.Any(r => r.From == from && r.To == to || r.From == to && r.To == from))
            return new([], 0, [], "The stations are already connected");
        Point start = BuildingEntrance(State.Buildings[from]), end = BuildingEntrance(State.Buildings[to]);
        Point[] path = [start, ..TravelRoute(start, end, nation)];
        if (path.Length < 2 || path[^1].DistanceTo(end) > 1 || RailSamples(path).Any(p => Terrain.Slope(p) > .39f ||
            !Terrain.Walkable(p) || (HasReconnaissance && VisibilityAt(nation, p) == Sight.Unexplored)))
        {
            if (State.Buildings[to].Nation == nation || (path = SurveyPass(nation, start, end)).Length < 2)
                return new([], 0, [], "No surveyed track route on gentle dry ground");
        }
        float length = 0;
        for (int i = 1; i < path.Length; i++) length += path[i - 1].DistanceTo(path[i]);
        if (length is < 12 or > 240) return new([], 0, [], "Track must be 12 to 240 metres long");
        return new(path, length, new() { [Resource.Steel] = MathF.Ceiling(length * .31f), [Resource.Stone] = MathF.Ceiling(length * .45f),
            [Resource.Wood] = MathF.Ceiling(length * .26f), [Resource.Tools] = MathF.Ceiling(length * .08f) }, null);
    }

    public string? BuildRail(int nation, int from, int to)
    {
        var survey = SurveyRail(nation, from, to);
        if (survey.Problem is not null) return survey.Problem;
        Point depot = survey.Path[0];
        if (!CanPayNearby(nation, survey.Cost, depot)) return "Track materials must be near the origin station";
        foreach (var (resource, quantity) in survey.Cost) SpendNear(nation, resource, quantity, depot);
        var line = new RailLine { Id = State.NextId++, Nation = nation, From = from, To = to, Path = survey.Path, Length = survey.Length };
        State.Railways.Add(line.Id, line);
        ClearTrack(line.Path);
        return null;
    }

    public string? CommissionTrain(int nation, int id, Resource goods, float reserve)
    {
        if (!State.Railways.TryGetValue(id, out var line) || line.Nation != nation || line.Construction < 1 ||
            !RailStation(nation, line.From) || !RailDestination(nation, line.To, goods) || goods == Resource.Gold || !Enum.IsDefined(goods) ||
            !float.IsFinite(reserve) || reserve < 0)
            return "Select a completed route and a freight material";
        if (State.Trains.Values.Count(t => t.Line == id) >= 3) return "The station sidings are full";
        var cost = LocomotiveCost;
        if (!CanPayNearby(nation, cost, line.Path[0])) return "A locomotive needs 14 steel, 6 tools, 8 wood and 16 gold";
        foreach (var (material, amount) in cost) SpendNear(nation, material, amount, line.Path[0]);
        var train = new FreightTrain { Id = State.NextId++, Line = id, Material = goods, Reserve = reserve, ReadySince = Tick };
        State.Trains.Add(train.Id, train);
        return null;
    }

    public bool ToggleRail(int nation, int id)
    {
        if (!State.Railways.TryGetValue(id, out var line) || line.Nation != nation) return false;
        if (line.Closed && (!RailStation(nation, line.From) || !RailDestination(nation, line.To))) return false;
        line.Closed = !line.Closed;
        return true;
    }

    public static Dictionary<Resource, float> RailRepairCost(RailLine line)
    {
        float cost = MathF.Ceiling((100 - line.Health) * line.Length / 850);
        return new() { [Resource.Steel] = cost, [Resource.Tools] = MathF.Ceiling(cost / 2) };
    }

    public static float RailFuel(float metres) => MathF.Ceiling(metres / 35);

    public string? RepairRail(int nation, int id)
    {
        if (!State.Railways.TryGetValue(id, out var line) || line.Nation != nation || line.Construction < 1 || line.Health >= 100 ||
            !RailStation(nation, line.From) || !OnDuty(State.Buildings[line.From]))
            return "Repair needs finished track, damage and an on-duty origin crew";
        var required = RailRepairCost(line);
        if (!CanPayNearby(nation, required, line.Path[0])) return "Bring steel and tools to the origin station";
        foreach (var (material, amount) in required) SpendNear(nation, material, amount, line.Path[0]);
        line.Health = 100;
        return null;
    }

    public Point TrainLocation(FreightTrain train)
    {
        var line = TrainTrack(train);
        return RailPoint(line, train.Returning ? line.Length - train.Distance : train.Distance);
    }

    public static Point RailPoint(RailLine line, float offset)
    {
        for (int i = 1; i < line.Path.Length; i++)
        {
            float length = line.Path[i - 1].DistanceTo(line.Path[i]);
            if (length > 0 && offset <= length) return Point.Lerp(line.Path[i - 1], line.Path[i], Math.Clamp(offset / length, 0, 1));
            offset -= length;
        }
        return line.Path[^1];
    }

    public static IEnumerable<Point> RailSamples(Point[] path)
    {
        for (int i = 1; i < path.Length; i++)
        {
            int count = Math.Max(1, (int)MathF.Ceiling(path[i - 1].DistanceTo(path[i]) / .8f));
            for (int step = 0; step <= count; step++) yield return Point.Lerp(path[i - 1], path[i], step / (float)count);
        }
    }

    private HashSet<(int, int)> RailBlocks(RailLine line)
    {
        if (_railBlocks.TryGetValue(line.Id, out var existing)) return existing;
        var blocks = RailSamples(line.Path).Select(p => ((int)MathF.Floor(p.X / 2), (int)MathF.Floor(p.Y / 2))).ToHashSet();
        _railBlocks.Add(line.Id, blocks);
        return blocks;
    }

    private readonly Dictionary<(int Line, int Via), RailLine> _diversions = [];

    // A flood temporarily blocks the affected span. It never changes the
    // track's condition or the player's open/closed order.
    public bool RailFlooded(RailLine line) => State.World.Seasons &&
        State.Weather.Values.Any(h => h.Kind == WeatherHazard.Flood && h.Starts <= Day && Day < h.Ends) &&
        RailSamples(line.Path).Any(FloodAt);

    // Reserve the entire alternate journey before leaving the platform.
    // A deliberate closure stops departures on the service, including detours.
    public RailLine? DispatchTrack(RailLine line)
    {
        if (line.Closed || line.Construction < 1) return null;
        if (line.Health >= 20 && !RailFlooded(line)) return line;
        if (!DomesticRail(line)) return null;
        RailLine? best = null;
        foreach (var span in State.Railways.Values)
        {
            if (span == line || span.Nation != line.Nation || span.Closed || span.Health < 20 || span.Construction < 1) continue;
            int via = span.From == line.From ? span.To : span.To == line.From ? span.From : 0;
            if (via == 0 || !RailStation(line.Nation, via) || Detour(line, via) is not { } route ||
                route.LastLeg is not { Closed: false, Health: >= 20, Construction: >= 1 } last || last.Nation != line.Nation ||
                RailFlooded(route)) continue;
            if (best is null || route.Length < best.Length || route.Length == best.Length && via < best.Via)
                best = route;
        }
        return best;
    }

    public RailLine TrainTrack(FreightTrain train)
    {
        var service = State.Railways[train.Line];
        // Repairs during a journey can't change the route under the wheels.
        return train.Via == 0 ? service : Detour(service, train.Via) ?? service;
    }

    private RailLine? Detour(RailLine line, int via)
    {
        if (_diversions.TryGetValue((line.Id, via), out var saved))
        {
            saved.Nation = line.Nation;
            return saved;
        }
        RailLine? Span(int a, int b) => State.Railways.Values.FirstOrDefault(r =>
            r.From == a && r.To == b || r.From == b && r.To == a);
        var first = Span(line.From, via);
        var last = Span(via, line.To);
        if (first is null || last is null || first == last) return null;
        IEnumerable<Point> Directed(RailLine track, int from) => track.From == from ? track.Path : track.Path.Reverse();
        // Negative IDs are private to this simulation's signal cache.
        return _diversions[(line.Id, via)] = new RailLine
        {
            Id = -1 - _diversions.Count, Nation = line.Nation, From = line.From, To = line.To,
            Length = first.Length + last.Length, Construction = 1, Via = via, FirstLeg = first, LastLeg = last,
            Path = [.. Directed(first, line.From), .. Directed(last, via).Skip(1)]
        };
    }

    private void DispatchTrains()
    {
        foreach (var line in State.Railways.Values)
            if (line.Construction < 1 && !line.Closed && RailStation(line.Nation, line.From) &&
                RailDestination(line.Nation, line.To) && OnDuty(State.Buildings[line.From]) && !RailFlooded(line))
                line.Construction = Math.Min(1, line.Construction + 3f / line.Length);

        ReviewExportSignals();
        var occupied = State.Trains.Values.Where(t => t.Moving).Select(TrainTrack).ToList();
        foreach (var train in State.Trains.Values.Where(t => !t.Moving).OrderBy(TrainTurn).ThenBy(t => t.Id))
        {
            var line = State.Railways[train.Line];
            if (train.AwaitingSignal != null) continue;
            if (State.World.Seasons && FloodAt(TrainLocation(train)))
            {
                train.Status = "Flooded platform · awaiting dry ground";
                continue;
            }
            if (train.Passengers is { Length: > 0 } && (train.WaitingToUnload || line.Closed || !DomesticRail(line)))
            {
                UnloadCoach(train, line);
                if (train.Passengers.Length > 0) { train.Status = "Waiting for a safe platform"; continue; }
            }
            if (train.TreatyId != 0)
            {
                ServiceTreatyTrain(train, line, occupied);
                continue;
            }
            if (!RailStation(line.Nation, line.From) || !RailStation(line.Nation, line.To))
            {
                if (line.Closed && train.Load > 0 && State.Buildings.TryGetValue(train.Returning ? line.To : line.From, out var platform) &&
                    RailStation(platform.Nation, platform.Id) && OnDuty(platform))
                    DischargeTrain(train, platform, returned: !train.Returning);
                train.Status = train.Load > 0 ? "Route suspended · cargo held at platform" : line.Closed ? "Track closed" :
                    RailDestination(line.Nation, line.To, train.Material) ? "Waiting for treaty shipment" : "Station or freight agreement unavailable";
                continue;
            }
            var station = State.Buildings[train.Returning ? line.To : line.From];
            if (!OnDuty(station)) { train.Status = "Waiting for station staff"; continue; }
            if (train.Load > 0)
            {
                DischargeTrain(train, station, returned: !train.Returning);
                if (!train.Returning)
                {
                    train.Status = train.Load > 0 ? "Waiting for space to return cargo" : "Undelivered cargo returned";
                    continue;
                }
                if (train.Load > 0)
                {
                    var home = State.Buildings[line.From];
                    if (Tick - train.ReadySince < Rules.TickRate * Rules.SecondsPerDay ||
                        CargoSpace(home, train.Material) < train.Load)
                    {
                        train.Status = "Destination full · waiting for space or a return trip";
                        continue;
                    }
                }
            }
            var route = DispatchTrack(line);
            if (route is null)
            {
                train.Status = line.Closed ? "Track closed" : RailFlooded(line) ? "Flooded track · awaiting dry ground" : "Track needs repair";
                continue;
            }
            float entryFuel = RailFuel(route.Length);
            if (FactoryStock(station, Resource.Fuel) < entryFuel) { train.Status = "Waiting for locomotive fuel"; continue; }
            var blocks = RailBlocks(route);
            if (occupied.Any(other => RailBlocks(other).Overlaps(blocks))) { train.Status = "Signal red · shared block occupied"; continue; }
            if (train.Passengers is not null) BoardMigrants(train, route, station);
            if (!train.Returning && !LoadScheduledFreight(train, line, station, entryFuel)) continue;
            station.Inventory![(int)Resource.Fuel] -= entryFuel;
            State.Nations[line.Nation].Spend(Resource.Fuel, entryFuel);
            train.Distance = 0;
            train.Moving = true;
            train.Via = route.Via;
            train.Status = train.Returning && train.Load > 0 ? "Returning surplus" : route.Via == 0 ? "Under way" : $"Diverted via #{route.Via}";
            occupied.Add(route);
        }
    }

    private void DischargeTrain(FreightTrain train, Building station, bool returned = false)
    {
        float delivered = Math.Min(train.Load, Math.Max(0, CargoSpace(station, train.Material)));
        if (delivered <= 0) return;
        UnpackFood(station, train.CargoLots, delivered);
        if (delivered == train.Load) train.CargoLots = null;
        station.Inventory ??= new float[Nation.ResourceCount];
        station.Inventory[(int)train.Material] += delivered;
        State.Nations[station.Nation].Stock[(int)train.Material] += delivered;
        train.Load -= delivered;
        if (!returned)
        {
            var line = State.Railways[train.Line];
            RecordTownDelivery(line.From, station, train.Material, delivered, line.Nation);
            RecordRailReceipt(train, delivered);
            SendRailDispatch(station,train.Material,delivered);
        }
    }

    private void SendRailDispatch(Building station,Resource material,float delivered)
    {
        if(!HasAges||station.Design!.SignalUntil<=Day||station.Design.Paused||!OnDuty(station))return;
        var office=District(station,46).FirstOrDefault(s=>s.Kind==BuildingKind.CivicOffice&&
            !s.Design!.Paused&&s.Design.SignalUntil>Day&&OnDuty(s));
        if(office==null)return;
        var log=office.Design!;
        bool first=log.DispatchDay!=Day||log.DispatchOwner!=office.Nation+1;
        log.DispatchOwner=office.Nation+1;
        log.DispatchDay=Day;
        log.DispatchText=FormattableString.Invariant($"Station #{station.Id} received {delivered:0.##} {material}.");
        if(first)Tell(office.Nation,$"Telegraph · Office #{office.Id} · {log.DispatchText}");
    }

    private void RecordRailReceipt(FreightTrain train, float delivered)
    {
        train.Delivered += delivered;
        if (train.LastPickup is long at)
            train.Receipts = [new(Day, delivered, (Tick - at) / (float)Rules.TickRate), .. (train.Receipts ?? []).Take(4)];
    }

    private void AdvanceTrains()
    {
        const string waiting = "Flood ahead · holding train and cargo";
        foreach (var train in State.Trains.Values)
        {
            if (!train.Moving) continue;
            var line = State.Railways[train.Line];
            var route = TrainTrack(train);
            bool damaged = route.Health < 20 || route.FirstLeg?.Health < 20 || route.LastLeg?.Health < 20;
            float priority=HasAges&&!damaged?Studies(line.Nation).Directions[2] switch
            { 1 when train.Load>0=>1.1f,2 when train.Passengers is {Length:>0}=>1.25f,_=>1 }:1;
            float next = train.Distance + Step * (damaged ? 5 : 13)*priority;
            if (State.World.Seasons && State.Weather.Count > 0 &&
                FloodAt(RailPoint(route, train.Returning ? route.Length - next : next)))
            {
                // Keep the occupied block, paid fuel, cargo and riders on
                // this train. Only new departures can take a different line.
                train.Status = waiting;
                continue;
            }
            if (train.Status == waiting) train.Status = train.Returning ? "Returning" : "Under way";
            train.Distance = next;
            if (train.Passengers is { Length: > 0 })
            {
                Point at = TrainLocation(train);
                foreach (int id in train.Passengers)
                    if (State.Citizens.TryGetValue(id, out var rider) && rider.Embarked == train.Id)
                        rider.Position = at;
            }
            if (train.Distance < route.Length) continue;
            static void Wear(RailLine span) => span.Health = Math.Max(0, span.Health - span.Length * .013f);
            Wear(route.FirstLeg ?? line);
            if (route.LastLeg is { } last) Wear(last);
            train.Via = 0;
            train.Returning = !train.Returning;
            train.Distance = 0;
            train.Moving = false;
            train.ReadySince = Tick;
            train.Status = "Waiting at station";
            if (train.Passengers is { Length: > 0 })
            {
                train.WaitingToUnload = true;
                UnloadCoach(train, line);
                if (train.Passengers.Length > 0) train.Status = "Waiting for a safe platform";
            }
        }
    }
}
