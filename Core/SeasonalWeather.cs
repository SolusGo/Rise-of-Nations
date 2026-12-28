namespace Sovereign.Core;

public enum Season { Spring, Summer, Autumn, Winter }
public enum WeatherHazard { Drought, Flood, Storm, Wildfire }
public sealed record WeatherIncident(int Id, int Nation, WeatherHazard Kind, int WarnedDay, int Starts, int Ends,
    Point Center, float Severity, int Site)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Prepared { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool DailyEvacuation { get; init; }
}

public sealed partial class Simulation
{
    public Season CurrentSeason => (Season)((Date.DayOfYear - 1) / 6);
    public int DaysToNextSeason => 6 - (Date.DayOfYear - 1) % 6;
    private int _floodDay;
    private WeatherIncident[] _floods = [];

    // The calendar forecasts seasonal conditions only. A player cannot
    // use it to reveal a future drought, storm or flood before a warning.
    public float SeasonalGrowth(Point position, Season season) =>
        !State.World.Seasons ? 1 : season switch
        {
            Season.Spring => 1.12f,
            Season.Summer => 1.06f,
            Season.Autumn => 1.02f,
            _ => Terrain.Height(position) > 12 ? .83f : .90f
        };
    public float CropWeather(Point position)
    {
        if (!State.World.Seasons) return 1;
        float season = SeasonalGrowth(position, CurrentSeason);
        float effect = State.Weather.Values.Where(hazard => Day >= hazard.Starts && Day < hazard.Ends &&
                hazard.Kind is WeatherHazard.Drought or WeatherHazard.Flood && hazard.Center.DistanceTo(position) < 20)
            .Select(EffectiveSeverity).DefaultIfEmpty().Max();
        return season * (1 - effect);
    }

    private bool FloodAt(Point position)
    {
        if (_floodDay != Day)
        {
            _floodDay = Day;
            _floods = State.Weather.Values.Where(hazard => hazard.Kind == WeatherHazard.Flood &&
                hazard.Starts <= Day && Day < hazard.Ends).ToArray();
        }
        foreach (var hazard in _floods)
            if ((hazard.Center - position).LengthSquared < (hazard.Prepared ? 7 : 23)) return true;
        return false;
    }

    private void ReviewWeather()
    {
        if (!State.World.Seasons || State.World.CalmWeather) return;
        foreach (var hazard in State.Weather.Values.ToArray())
        {
            if (hazard.Ends == Day)
            {
                State.Weather.Remove(hazard.Id);
                RecordWeather(hazard, $"{hazard.Kind} ended. Inspect damaged buildings and supply routes.");
                if (hazard.Kind == WeatherHazard.Flood) ReviseLocalRoutes(hazard.Center, 5);
            }
            if (hazard.Starts == Day)
            {
                RecordWeather(hazard, hazard.Kind == WeatherHazard.Flood ? "Floodwater is blocking routes near the affected site." :
                    $"{hazard.Kind} reached the settlement.");
                if (hazard.Kind == WeatherHazard.Flood) ReviseLocalRoutes(hazard.Center, 5);
            }
            if (hazard.DailyEvacuation && State.World.LivingPopulation && Day > hazard.WarnedDay && Day < hazard.Ends &&
                !State.Nations[hazard.Nation].Administration.Paused)
                EvacuateWeather(hazard.Nation, hazard.Id);
            if (Day >= hazard.Starts && Day < hazard.Ends && hazard.Kind != WeatherHazard.Drought &&
                State.Buildings.TryGetValue(hazard.Site, out var exposed) && exposed.Health > 1)
                exposed.Health = Math.Max(1, exposed.Health - Rules.Buildings[exposed.Kind].Health * EffectiveSeverity(hazard) * .16f);
        }

        if (Day < 30) return;
        foreach (var nation in State.Nations)
        {
            int salt = unchecked(1_791_887_633 + Date.Year * 897119 + nation.Id * 15013);
            int forecastDay = 3 + RandomInt(salt, 17);
            if (Date.DayOfYear != forecastDay || RandomInt(salt + 32749, 4) == 0 ||
                State.Weather.Values.Any(hazard => hazard.Nation == nation.Id) || Population(nation.Id) < 10) continue;
            var candidates = State.Buildings.Values.Where(site => site.Nation == nation.Id && site.Complete && site.Health > 0 &&
                    site.Kind is not (BuildingKind.TownHall or BuildingKind.House or BuildingKind.CivicOffice or BuildingKind.Gate or BuildingKind.Wall))
                .Select(site => (Site: site, Kind: HazardFor(site)))
                .Where(candidate => candidate.Kind is not null).OrderBy(candidate => candidate.Site.Id).ToArray();
            if (candidates.Length == 0) continue;
            var (site, kind) = candidates[RandomInt(salt + 34987, candidates.Length)];
            var forecast = new WeatherIncident(Date.Year * 254 + nation.Id, nation.Id, kind!.Value, Day, Day + 2, Day + 5,
                kind == WeatherHazard.Flood ? BuildingEntrance(site) : site.Position, .18f + RandomInt(salt + 33013, 10) * .01f, site.Id);
            State.Weather.Add(forecast.Id, forecast);
            RecordWeather(forecast, $"{kind} forecast near the {Rules.Buildings[site.Kind].Name}. Check food reserves and routes.");
            if (nation.Computer)
            {
                var response = WeatherResponse(forecast);
                if (nation.Amount(Resource.Gold) >= 16 + response.Cost.GetValueOrDefault(Resource.Gold) &&
                    nation.Amount(Resource.Wood) >= 24 + response.Cost.GetValueOrDefault(Resource.Wood))
                    PrepareWeather(nation.Id, forecast.Id);
                if (forecast.Kind is WeatherHazard.Flood or WeatherHazard.Wildfire)
                {
                    int moved = EvacuateWeather(nation.Id, forecast.Id);
                    // Retry when a family could not find a safe home in the first wave.
                    if (moved == 0 && WeatherShelter(nation.Id, forecast.Id) is { NoBeds: > 0 } or { NoRoute: > 0 })
                        SetDailyEvacuation(nation.Id, forecast.Id, true);
                }
            }
        }
    }

    private float SailingWeather(Point position)
    {
        if (!State.World.Seasons || State.Weather.Count == 0) return 1;
        float storm = State.Weather.Values.Where(hazard => hazard.Kind == WeatherHazard.Storm && hazard.Starts <= Day &&
                Day < hazard.Ends && hazard.Center.DistanceTo(position) <= 28)
            .Select(EffectiveSeverity).DefaultIfEmpty().Max();
        return 1 - storm;
    }

    private static float EffectiveSeverity(WeatherIncident hazard) => hazard.Severity * (hazard.Prepared ? .45f : 1);

    public static (string Name, Dictionary<Resource, float> Cost) WeatherResponse(WeatherIncident hazard) => hazard.Kind switch
    {
        WeatherHazard.Flood => ("Raise embankments", new() { [Resource.Stone] = 12, [Resource.Wood] = 4 }),
        WeatherHazard.Wildfire => ("Clear firebreaks", new() { [Resource.Gold] = 6 }),
        WeatherHazard.Drought => ("Line irrigation channels", new() { [Resource.Stone] = 8, [Resource.Gold] = 3 }),
        _ => ("Brace the quay", new() { [Resource.Wood] = 10, [Resource.Gold] = 3 })
    };

    public string? PrepareWeather(int nation, int id)
    {
        if (!State.World.Seasons || State.World.CalmWeather || !State.Weather.TryGetValue(id, out var hazard) ||
            hazard.Nation != nation || Day < hazard.WarnedDay || Day >= hazard.Starts || hazard.Prepared ||
            !State.Buildings.TryGetValue(hazard.Site, out var site) || site.Health <= 0 || site.Nation != nation)
            return "Protection needs an outstanding forecast at one of your sites";
        var response = WeatherResponse(hazard);
        if (!CanPayNearby(nation, response.Cost, hazard.Center)) return "Bring materials to a nearby depot and check the treasury";
        foreach (var item in response.Cost) SpendNear(nation, item.Key, item.Value, hazard.Center);
        State.Weather[id] = hazard with { Prepared = true };
        RecordWeather(hazard, $"{response.Name} completed before the {hazard.Kind.ToString().ToLowerInvariant()}. Expected severity reduced by 55%.");
        return null;
    }

    public int EvacuateWeather(int nation, int id)
    {
        if (!State.World.Seasons || State.World.CalmWeather || !State.Weather.TryGetValue(id, out var hazard) || hazard.Nation != nation ||
            Day < hazard.WarnedDay || hazard.Ends <= Day || hazard.Kind == WeatherHazard.Drought) return 0;
        if (State.World.LivingPopulation)
        {
            var plan = PlanWeatherShelter(hazard);
            foreach (var trip in plan.Trips) StartJourney(nation, trip, 0, warning: hazard);
            if (plan.Report.People > 0)
                RecordWeather(hazard, $"Evacuation under way. {plan.Report.People} travelling to reserved beds " +
                    $"beyond the danger zone · Children travelling {plan.Report.Children}.");
            return plan.Report.People;
        }
        var people = State.Citizens.Values.Where(person => CanOrder(person, nation) && person.Cargo <= .001f &&
                person.Migration is null && person.Freight is null && person.Resupply is null && person.Supply is null &&
                person.PendingTasks is not { Count: > 0 } && (!State.Nations[nation].Computer || person.WorkOrder == WorkerOrder.Automatic &&
                    (!State.Buildings.TryGetValue(person.Workplace, out var job) || !FoodWork(job))) &&
                State.Buildings.TryGetValue(person.Home, out var home) &&
                home.Position.DistanceTo(hazard.Center) < 17)
            .OrderBy(person => person.Position.DistanceTo(hazard.Center)).ThenBy(person => person.Id).Take(6).ToArray();
        if (people.Length == 0) return 0;
        var reserved = ReservedBedsByHome();
        var shelters = State.Buildings.Values.Where(site => site.Nation == nation && site.Complete && site.Health > 0 &&
            Capacity(site) > 0 && site.Position.DistanceTo(hazard.Center) > 20).ToArray();
        int evacuated = 0;
        foreach (var resident in people)
        {
            var homes = shelters.Where(site => Capacity(site) > Residents(site.Id) + reserved.GetValueOrDefault(site.Id))
                .OrderBy(site => site.Position.DistanceTo(resident.Position)).ThenBy(site => site.Id);
            foreach (var home in homes)
            {
                if (!BeginRelocation(resident, $"Evacuation from {hazard.Kind.ToString().ToLowerInvariant()}", home)) continue;
                reserved[home.Id] = reserved.GetValueOrDefault(home.Id) + 1;
                evacuated++;
                break;
            }
        }
        if (evacuated > 0) RecordWeather(hazard, $"{evacuated} residents left for reserved beds beyond the hazard.");
        return evacuated;
    }

    private WeatherHazard? HazardFor(Building site)
    {
        if (IsPort(site.Kind)) return WeatherHazard.Storm;
        if (site.Kind is BuildingKind.Farm or BuildingKind.Pasture or BuildingKind.Road &&
            Terrain.Height(site.Position) < 3 && Enumerable.Range(0, 8)
                .Any(i => Terrain.Height(site.Position + Point.Polar(i * MathF.Tau / 8, 10)) < .7f))
            return WeatherHazard.Flood;
        if (site.Kind is BuildingKind.Farm or BuildingKind.Pasture) return WeatherHazard.Drought;
        return site.Kind == BuildingKind.LumberCamp ? WeatherHazard.Wildfire : null;
    }

    private void RecordWeather(WeatherIncident hazard, string reason)
    {
        Record(HistoricalEventKind.Weather, hazard.Nation, hazard.Site, State.Nations[hazard.Nation].Name,
            hazard.Center, reason, hazard.Id, hazard.Severity);
        Tell(hazard.Nation, reason);
    }
}
