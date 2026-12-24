namespace Sovereign.Core;

public enum Season { Spring, Summer, Autumn, Winter }
public enum WeatherHazard { Drought, Flood, Storm, Wildfire }
public sealed record WeatherIncident(int Id, int Nation, WeatherHazard Kind, int WarnedDay, int Starts, int Ends,
    Point Center, float Severity, int Site);

public sealed partial class Simulation
{
    public Season CurrentSeason => (Season)((Date.DayOfYear - 1) / 6);
    public int DaysToNextSeason => 6 - (Date.DayOfYear - 1) % 6;
    private int _floodDay;
    private WeatherIncident[] _floods = [];

    public float CropWeather(Point position)
    {
        if (!State.World.Seasons) return 1;
        float season = CurrentSeason switch
        {
            Season.Spring => 1.12f,
            Season.Summer => 1.06f,
            Season.Autumn => 1.02f,
            _ => Terrain.Height(position) > 12 ? .83f : .90f
        };
        float effect = State.Weather.Values.Where(hazard => Day >= hazard.Starts && Day < hazard.Ends &&
                hazard.Kind is WeatherHazard.Drought or WeatherHazard.Flood && hazard.Center.DistanceTo(position) < 20)
            .Select(hazard => hazard.Severity).DefaultIfEmpty().Max();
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
            if ((hazard.Center - position).LengthSquared < 23) return true;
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
                if (hazard.Kind == WeatherHazard.Flood) State.RoadRevision++;
            }
            if (hazard.Starts == Day)
            {
                RecordWeather(hazard, hazard.Kind == WeatherHazard.Flood ? "Floodwater is blocking routes near the affected site." :
                    $"{hazard.Kind} reached the settlement.");
                if (hazard.Kind == WeatherHazard.Flood) State.RoadRevision++;
            }
            if (Day >= hazard.Starts && Day < hazard.Ends && hazard.Kind != WeatherHazard.Drought &&
                State.Buildings.TryGetValue(hazard.Site, out var exposed) && exposed.Health > 1)
                exposed.Health = Math.Max(1, exposed.Health - Rules.Buildings[exposed.Kind].Health * hazard.Severity * .16f);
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
        }
    }

    private float SailingWeather(Point position)
    {
        if (!State.World.Seasons || State.Weather.Count == 0) return 1;
        float storm = State.Weather.Values.Where(hazard => hazard.Kind == WeatherHazard.Storm && hazard.Starts <= Day &&
                Day < hazard.Ends && hazard.Center.DistanceTo(position) <= 28)
            .Select(hazard => hazard.Severity).DefaultIfEmpty().Max();
        return 1 - storm;
    }

    public int EvacuateWeather(int nation, int id)
    {
        if (!State.Weather.TryGetValue(id, out var hazard) || hazard.Nation != nation || hazard.Ends <= Day ||
            hazard.Kind == WeatherHazard.Drought) return 0;
        var people = State.Citizens.Values.Where(person => CanOrder(person, nation) && person.Cargo <= .001f &&
                person.Migration is null && State.Buildings.TryGetValue(person.Home, out var home) &&
                home.Position.DistanceTo(hazard.Center) < 17)
            .OrderBy(person => person.Position.DistanceTo(hazard.Center)).ThenBy(person => person.Id).Take(6).ToArray();
        int evacuated = 0;
        foreach (var resident in people)
        {
            var homes = State.Buildings.Values.Where(site => site.Nation == nation && site.Complete && site.Health > 0 &&
                    Capacity(site) > Residents(site.Id) + ReservedHousing(site.Id) && site.Position.DistanceTo(hazard.Center) > 20)
                .OrderBy(site => site.Position.DistanceTo(resident.Position)).ThenBy(site => site.Id);
            foreach (var home in homes)
            {
                if (!BeginRelocation(resident, $"Evacuation from {hazard.Kind.ToString().ToLowerInvariant()}", home)) continue;
                evacuated++;
                break;
            }
        }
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
