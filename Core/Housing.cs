namespace Sovereign.Core;

public readonly record struct HousingZone(Point Min, Point Max)
{
    public Point Center => Point.Lerp(Min, Max, 0.5f);
    public bool Contains(Point p, float setback = 0) => p.X >= Min.X + setback && p.X <= Max.X - setback &&
        p.Y >= Min.Y + setback && p.Y <= Max.Y - setback;
}

public sealed class HousingDistrict
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public HousingZone Bounds { get; set; }
    public int Settlement { get; set; }
    public int Priority { get; set; }
    public int CapacityLimit { get; set; }
    public bool Compact { get; set; }
    public bool Paused { get; set; }
    public int SearchCursor { get; set; }
    public bool SearchedZone { get; set; }
    public string? LastBlocker { get; set; }
}

public sealed record HousingSurvey(List<Point> Plots, Dictionary<Point, string> Blocked, string Message, int Beds)
{
    public int Ready => Plots.Count - Blocked.Count;
}

public readonly record struct HousingDemand(int Beds, int Residents, int QueuedBeds, int Builders, int Target)
{
    public int Reserved { get; init; }
    public int Incoming { get; init; }
    public int Departing { get; init; }
    public int ProjectedSpare => Beds + QueuedBeds - Residents - Incoming + Departing;
}

public sealed partial class Simulation
{
    public bool ValidHousingBounds(HousingZone zone) => OnMap(zone.Min) && OnMap(zone.Max) &&
        zone.Max.X - zone.Min.X >= 8 && zone.Max.Y - zone.Min.Y >= 8;

    // Survey a bounded sample of the planner grid, including the edges. Each plot
    // is an alternative for the next house. Recheck it when the player commits.
    public HousingSurvey PreviewHousing(int nation, HousingZone zone, bool compact = false, HousingDistrict? district = null)
    {
        float width = zone.Max.X - zone.Min.X, depth = zone.Max.Y - zone.Min.Y;
        if (!ValidHousingBounds(zone))
            return new([], [], "Minimum 8 × 8 m inside the map", 0);
        var rule = Rules.Buildings[BuildingKind.House];
        float edge = rule.Radius + (compact ? 0 : .5f);
        width -= edge * 2;
        depth -= edge * 2;
        if (width < 0 || depth < 0) return new([], [], "Enlarge to fit a house footprint", 0);
        int columns = (int)MathF.Ceiling(width / 2), rows = (int)MathF.Ceiling(depth / 2);
        float spacing = rule.Radius * 2 + .55f;
        int nx = Math.Min(8, columns), ny = Math.Min(8, rows);
        string blocked = "No room for a house";
        var plots = new List<Point>();
        for (int y = 0; y <= ny; y++)
        for (int x = 0; x <= nx; x++)
        {
            int col = x * columns / Math.Max(1, nx), row = y * rows / Math.Max(1, ny);
            var point = zone.Min + new Point(edge + width * col / Math.Max(1, columns),
                edge + depth * row / Math.Max(1, rows));
            if (plots.Any(other => (other - point).LengthSquared < spacing * spacing ||
                !StreetFits(BuildingKind.House, point, BuildingKind.House, other))) continue;
            if (PlacementProblem(nation, BuildingKind.House, point, checkFunds: false) is string problem) blocked = problem;
            else plots.Add(point);
        }
        if (plots.Count == 0) return new(plots, [], $"No sampled plot · {blocked}", 0);
        int town = district?.Bounds == zone ? district.Settlement : HousingTown(nation, zone.Center)?.Id ?? 0;
        string? issue = HousingAccessProblem(nation, new HousingDistrict { Settlement = town });
        int capacity = plots.Count;
        if (district is { CapacityLimit: > 0 })
        {
            capacity = Math.Clamp(district.CapacityLimit - HousesInside(nation, zone), 0, plots.Count);
            if (capacity == 0) issue ??= "Zone has reached its house limit.";
        }
        int[] crew = issue == null ? AvailableHousingBuilders(nation, town).Select(person => person.Id).ToArray() : [];
        if (crew.Length == 0) issue ??= "No free builders in reach of the zone.";
        Dictionary<Point, string> problems = [];
        foreach (var point in plots)
            if ((issue ?? PlotAccessProblem(nation, point, crew)) is string reason) problems[point] = reason;
        int ready = plots.Count - problems.Count;
        string hint = problems.Values.FirstOrDefault() ?? "crew and materials in reach";
        return new(plots, problems, $"{ready}/{plots.Count} options ready · {hint}", capacity * rule.Housing);
    }

    private int HousesInside(int nation, HousingZone bounds) =>
        _sites.Around(bounds.Center, bounds.Min.DistanceTo(bounds.Max) / 2)
            .Count(site => site.Nation == nation && site.Kind == BuildingKind.House && site.Health > 0 && bounds.Contains(site.Position));

    public bool BuildDistrictPlot(int nation, int id, Point point, out string reason)
    {
        reason = "Zone changed. Review the remaining plots.";
        if (!State.Nations[nation].HousingDistricts.TryGetValue(id, out var district)) return false;
        var survey = PreviewHousing(nation, district.Bounds, district.Compact, district);
        if (!survey.Plots.Contains(point)) return false;
        if (survey.Blocked.TryGetValue(point, out var blocker))
        {
            reason = blocker;
            return false;
        }
        int[] crew = AvailableHousingBuilders(nation, district.Settlement).Select(person => person.Id).ToArray();
        return QueueDistrictHouse(nation, district, point, crew, true, out reason);
    }

    private string? PlotAccessProblem(int nation, Point point, int[] crew)
    {
        if (HousingShortage(nation, point) is string shortage) return shortage;
        var proposed = new Building { Nation = nation, Kind = BuildingKind.House, Position = point, Id = State.NextId };
        foreach (int id in crew)
        {
            var builder = State.Citizens[id];
            if (TravelRoute(builder.Position, WorkPosition(proposed, builder), nation).Count > 0) return null;
        }
        return "No free builder can reach this plot.";
    }

    private string? HousingShortage(int nation, Point point)
    {
        var owner = State.Nations[nation];
        foreach (var (resource, required) in Rules.Buildings[BuildingKind.House].Cost)
        {
            bool local = HasLocalInventories && resource != Resource.Gold;
            float available = local ? StoresNear(nation, resource, point, LocalReach)
                .Sum(store => Math.Max(0, LocalStock(store, resource) - ReservedAt(store.Id, resource))) +
                (owner.Capital.DistanceTo(point) <= LocalReach ? owner.LegacyReserve[(int)resource] : 0) : owner.Amount(resource);
            if (available + .001f < required)
                return $"Need {Math.Ceiling(required - available)} more {resource.ToString().ToLowerInvariant()}{(local ? " locally" : "")}.";
        }
        return null;
    }

    public bool DesignateHousing(int nation, Point a, Point b, int districtId = 0)
    {
        var zone = new HousingZone(new Point(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y)),
            new Point(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y)));
        if (!ValidHousingBounds(zone))
            return false;
        var profile = State.Nations[nation];
        if (districtId == 0)
            AddHousingDistrict(profile, zone);
        else
        {
            if (!profile.HousingDistricts.TryGetValue(districtId, out var district)) return false;
            district.Bounds = zone;
            district.Settlement = HousingTown(nation, zone.Center)?.Id ?? 0;
            district.SearchCursor = 0;
            district.SearchedZone = false;
            district.LastBlocker = null;
        }
        UpdateLegacyHousingBounds(profile);
        return true;
    }

    private bool OnMap(Point p) => MathF.Abs(p.X) <= Terrain.Half && MathF.Abs(p.Y) <= Terrain.Half;

    private Settlement? HousingTown(int nation, Point p)
    {
        Settlement? nearest = null;
        float best = Rules.Settlements.CatchmentRadius;
        foreach (var town in State.Settlements.Values)
        {
            if (town.Nation != nation || town.AbandonedDay is not null) continue;
            float distance = town.Center.DistanceTo(p);
            if (!(distance <= best) || nearest != null && distance == best) continue;
            nearest = town;
            best = distance;
        }
        return nearest;
    }

    private void AddHousingDistrict(Nation nation, HousingZone bounds)
    {
        int id = State.NextHousingDistrictId++;
        nation.HousingDistricts.Add(id, new HousingDistrict
        {
            Id = id, Name = $"Housing zone {id}", Bounds = bounds,
            Settlement = HousingTown(nation.Id, bounds.Center)?.Id ?? 0
        });
    }

    private void MigrateHousingDistricts()
    {
        foreach (var nation in State.Nations)
            if (nation.HousingArea is HousingZone bounds && nation.HousingDistricts.Count == 0)
                AddHousingDistrict(nation, bounds);
    }

    public void ClearHousing(int nation, int districtId = 0)
    {
        var owner = State.Nations[nation];
        if (districtId == 0) owner.HousingDistricts.Clear();
        else owner.HousingDistricts.Remove(districtId);
        UpdateLegacyHousingBounds(owner);
    }

    private static void UpdateLegacyHousingBounds(Nation nation) =>
        nation.HousingArea = nation.HousingDistricts.Values.LastOrDefault()?.Bounds;

    private IEnumerable<Citizen> AvailableHousingBuilders(int nation, int town) =>
        IdleWorkers(nation).Where(person => person.WorkOrder == WorkerOrder.Automatic &&
            person.Freight is null && person.Resupply is null && person.PendingTasks is not { Count: > 0 } &&
            (town == 0 || HousingTown(nation, person.Position)?.Id == town));

    public HousingDemand HousingNeeds(int nation, int settlement)
    {
        var town = State.Settlements.GetValueOrDefault(settlement);
        var buildings = State.Buildings.Values.Where(b => b.Nation == nation && b.Health > 0 &&
            (settlement == 0 || b.Settlement == settlement ||
                b.Settlement == 0 && HousingTown(nation, b.Position)?.Id == settlement)).ToArray();
        int residents = 0, incoming = 0, departing = 0, reserved = 0;
        foreach (var person in State.Citizens.Values)
        {
            if (person.Health <= 0) continue;
            bool here = person.Nation == nation && (settlement == 0 ||
                (person.Home != 0 && State.Buildings.TryGetValue(person.Home, out var home) && home.Settlement != 0
                    ? home.Settlement : HousingTown(nation, person.Position)?.Id) == settlement);
            if (here) residents++;
            if (person.Migration is not { Destination: > 0 } trip ||
                !State.Buildings.TryGetValue(trip.Destination, out var next) || !next.Complete || next.Health <= 0 ||
                next.Nation != (trip.AdmittedNation ?? person.Nation)) continue;
            bool arriving = next.Nation == nation && (settlement == 0 || next.Settlement == settlement ||
                next.Settlement == 0 && HousingTown(nation, next.Position)?.Id == settlement);
            if (arriving) reserved++;
            if (arriving && !here) incoming++;
            if (!arriving && here) departing++;
        }
        return new HousingDemand(buildings.Where(b => b.Complete).Sum(Capacity), residents,
            buildings.Where(b => !b.Complete && b.Kind == BuildingKind.House && (Workers(b.Id) > 0 || CanAutoStaff(b) && StaffingLimit(b) > 0))
                .Sum(Capacity), AvailableHousingBuilders(nation, settlement).Count(), town?.SpareBedTarget ?? 2)
            { Reserved = reserved, Incoming = incoming, Departing = departing };
    }

    public string? HousingAccessProblem(int nation, HousingDistrict district)
    {
        if (district.Settlement == 0) return "Outside a town. Redraw near a settlement or wait for a new town.";
        if (!State.Settlements.TryGetValue(district.Settlement, out var town) || town.Nation != nation)
            return "Town no longer controlled. Redraw in a town you control.";
        if (town.AbandonedDay is not null) return "Town abandoned. Redraw in an inhabited town.";
        if (Occupant(town) is not null) return "Town occupied. Construction will wait for liberation.";
        if (!town.CapitalAccess) return "Restore the town's connection to the capital.";
        return null;
    }

    internal void RefreshHousingCatchments(Nation nation)
    {
        foreach (var district in nation.HousingDistricts.Values)
        {
            // Never transfer a player's zoning instructions to a successor state.
            if (district.Settlement != 0 &&
                (!State.Settlements.TryGetValue(district.Settlement, out var town) || town.Nation != nation.Id ||
                    Occupant(town) is not null || !town.CapitalAccess)) continue;
            int next = HousingTown(nation.Id, district.Bounds.Center)?.Id ?? 0;
            if (district.Settlement == next) continue;
            district.Settlement = next;
            district.SearchCursor = 0;
            district.SearchedZone = false;
            district.LastBlocker = null;
        }
    }

    private void PlanDistrictHousing(Nation nation)
    {
        RefreshHousingCatchments(nation);
        var districts = nation.HousingDistricts.Values.ToLookup(district => district.Settlement);
        var towns = State.Settlements.Values.Where(t => t.Nation == nation.Id && t.AbandonedDay is null).ToArray();
        // Limit planning to four towns and 4 × 48 candidate plots per town per planning turn.
        int first = (int)(Tick / (Rules.TickRate * 4L) * 4 % Math.Max(1, towns.Length));
        for (int index = 0; index < Math.Min(towns.Length, 4); index++)
        {
            var town = towns[(first + index) % towns.Length];
            if (Occupant(town) is not null || !town.CapitalAccess || town.PauseHousing) continue;
            var demand = HousingNeeds(nation.Id, town.Id);
            if (demand.ProjectedSpare >= demand.Target || demand.Builders <= nation.Administration.FreeWorkers) continue;
            var zones = districts[town.Id].Concat(town.Capital ? districts[0] : [])
                .OrderByDescending(district => district.Priority).ThenBy(district => district.Id).ToArray();
            bool placed = false;
            int start = Math.Max(0, town.NextHousingZone) % Math.Max(1, zones.Length);
            int processed = 0;
            for (int i = start; i < zones.Length && processed < 4; i++)
            {
                var district = zones[i];
                town.NextHousingZone = (i + 1) % zones.Length;
                if (district.Paused) continue;
                processed++;
                placed = TryDistrictHouse(nation.Id, district, manual: false, out string message);
                district.LastBlocker = placed ? null : message;
                if (district.SearchCursor == 0) district.SearchedZone = true;
                if (placed)
                {
                    foreach (var zone in zones) zone.SearchedZone = false;
                    town.NextHousingZone = 0;
                    break;
                }
            }
            if (placed || zones.Length > 0 && (!town.AllowOutsideHousing || town.NextHousingZone > 0 ||
                zones.Any(zone => !zone.Paused && !zone.SearchedZone))) continue;
            if (Plan(nation, BuildingKind.House, town.Center, autonomous: true))
                foreach (var zone in zones) zone.SearchedZone = false;
        }
    }

    public bool BuildDistrictHouse(int nation, int id, out string reason)
    {
        reason = "Select a housing zone";
        return State.Nations[nation].HousingDistricts.TryGetValue(id, out var district) &&
            TryDistrictHouse(nation, district, manual: true, out reason);
    }

    private bool TryDistrictHouse(int nation, HousingDistrict district, bool manual, out string reason)
    {
        if (HousingAccessProblem(nation, district) is string problem)
        {
            reason = problem;
            return false;
        }
        var rule = Rules.Buildings[BuildingKind.House];
        float edge = rule.Radius + (district.Compact ? 0 : .5f);
        var bounds = district.Bounds;
        float width = bounds.Max.X - bounds.Min.X - edge * 2, depth = bounds.Max.Y - bounds.Min.Y - edge * 2;
        if (width < 0 || depth < 0)
        {
            reason = "Enlarge the zone to fit a house footprint.";
            return false;
        }
        if (district.CapacityLimit > 0 && HousesInside(nation, bounds) >= district.CapacityLimit)
        {
            reason = "Zone has reached its house limit.";
            district.SearchCursor = 0;
            return false;
        }
        var crew = AvailableHousingBuilders(nation, district.Settlement).Select(person => person.Id).ToArray();
        if (crew.Length == 0)
        {
            reason = "No free builders in reach of the zone.";
            return false;
        }
        int columns = (int)MathF.Ceiling(width / 2) + 1, rows = (int)MathF.Ceiling(depth / 2) + 1;
        int cells = columns * rows;
        reason = "No buildable footprint found in this search pass.";
        district.SearchCursor = Math.Max(0, district.SearchCursor) % cells;
        int attempts = Math.Min(cells - district.SearchCursor, 48);
        for (int i = 0; i < attempts; i++)
        {
            int cell = district.SearchCursor % cells;
            district.SearchCursor = (cell + 1) % cells;
            var point = bounds.Min + new Point(edge + width * (cell % columns) / Math.Max(1, columns - 1),
                edge + depth * (cell / columns) / Math.Max(1, rows - 1));
            if (PlacementProblem(nation, BuildingKind.House, point, checkFunds: false) is string blocker)
            {
                reason = blocker;
                continue;
            }
            if (PlotAccessProblem(nation, point, crew) is string shortage)
            {
                reason = shortage;
                continue;
            }
            if (QueueDistrictHouse(nation, district, point, crew, manual, out reason)) return true;
        }
        return false;
    }

    private bool QueueDistrictHouse(int nation, HousingDistrict district, Point point, int[] crew, bool manual, out string reason)
    {
        int siteId = State.NextId;
        if (!Place(nation, BuildingKind.House, point, out reason, autonomous: !manual)) return false;
        var site = State.Buildings[siteId];
        site.HousingDistrict = district.Id;
        district.SearchedZone = false;
        district.LastBlocker = null;
        site.Settlement = district.Settlement;
        if (manual && OrderConstruction(nation, crew, siteId) == 0)
            reason = "House queued. Assign a crew with access to the entrance.";
        else reason = "House queued for construction.";
        return true;
    }

    private void UpdatePopulation(Nation nation, Citizen[] people, float foodCoverage, IEnumerable<Building>? sites = null)
    {
        var living = people.Where(c => c.Health > 0).ToArray();
        int count = living.Length, limit = Beds(nation.Id);
        nation.MealCoverage = foodCoverage;
        if (count == 0)
            return;
        if (foodCoverage < 0.99f)
            Tell(nation.Id, $"Food shortage. {foodCoverage:P0} of meals were served.");
        nation.CrowdedDays = count > limit ? nation.CrowdedDays + 1 : 0;
        float happiness = living.Average(c => c.Happiness);
        bool severe = nation.CrowdedDays >= 3 && happiness < 41 && count > limit;
        ReviewHousingRequests(nation, living, severe, count > limit || happiness < 58);
        if (severe)
        {
            nation.BirthProgress = Math.Max(0, nation.BirthProgress - .5f);
            return;
        }

        var parents = living.Where(c => c.Adult && c.Age < 60 && c.Hunger < 26).ToArray();
        float reserve = FoodDays(nation.Id, count);
        if (foodCoverage < 0.99f || reserve < 0.8f || happiness < 52 || parents.Length < 2)
        {
            nation.BirthProgress = Math.Max(0, nation.BirthProgress - 0.4f);
            return;
        }
        float space = count < limit ? 1 : count == limit ? 0.14f : Math.Max(0.015f, 0.075f / (count - limit));
        float prosperity = Math.Clamp(reserve / 4, 0.65f, 1.40f);
        nation.BirthProgress += space * prosperity * Policy(nation.Id).Factor(NationEffect.Growth) *
            ResearchFactor(nation.Id, NationEffect.Growth) / Rules.BirthIntervalDays;
        if (nation.BirthProgress < 1)
            return;
        var reserved = ReservedBedsByHome();
        var home = (sites ?? State.Buildings.Values).FirstOrDefault(b => b.Nation == nation.Id && b.Complete &&
            b.Health > 0 && Capacity(b) > Residents(b.Id) + reserved.GetValueOrDefault(b.Id) && (!State.World.SeparateShores ||
                parents.Any(c => c.Embarked == 0 && SameShore(c.Position, b.Position))));
        if (home is not null && State.World.SeparateShores)
            parents = parents.Where(c => c.Embarked == 0 && SameShore(c.Position, home.Position)).ToArray();
        var parent = parents.OrderByDescending(c => home is not null && c.Home == home.Id)
            .ThenBy(c => RandomInt(c.Id + Day * 1049, 32768)).First();
        Point location = home is null ? parent.Position : Entrance(home, State.NextId);
        var child = AddCitizen(nation.Id, location, 0, parent);
        child.Home = home?.Id ?? 0;
        if (home is not null) _residents[home.Id] = Residents(home.Id) + 1;
        Record(HistoricalEventKind.Birth, nation.Id, child.Id, child.PersonalName, location, "Birth into the household", parent.Id);
        nation.LastBirthDay = Day;
        nation.BirthProgress -= 1;
        Tell(nation.Id, $"{child.PersonalName} was born.");
    }
}
