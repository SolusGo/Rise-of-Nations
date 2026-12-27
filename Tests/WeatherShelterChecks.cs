namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyWeatherShelter(Balance rules)
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }
        var sim = New(rules, 42, world: new WorldSettings(Nations: 2, LivingPopulation: true,
            LocalStores: true, Seasons: true, Diplomacy: true));
        var state = sim.State;
        var family = state.Citizens.Values.First(c => c.Nation == 0 && sim.FreeToRelocate(c));
        family.Household = family.Id;
        var hall = sim.CourtSeat(state.Nations[0])!;
        family.Home = hall.Id;
        var child = sim.AddCitizen(0, family.Position, 6, family);
        child.Home = hall.Id;
        child.MaturesOn = 40;
        foreach (var c in state.Citizens.Values.Where(c => c.Nation == 0 && c != family && c != child))
            c.WorkOrder = WorkerOrder.Hold;
        var shelter = sim.AddBuilding(0, BuildingKind.House, hall.Position + new Point(-14, 0), 1);
        shelter.Settlement = hall.Settlement;
        shelter.HousingCapacity = 2;
        sim.RefreshPeople();
        sim.RefreshAssignments();
        var incident = new WeatherIncident(675, 0, WeatherHazard.Flood, 1, 3, 6, hall.Position + new Point(13, 2), .2f, hall.Id);
        state.Weather.Add(incident.Id, incident);
        Check(sim.WeatherShelter(1, incident.Id) == null && sim.EvacuateWeather(1, incident.Id) == 0, "Private warning exposed");
        var incoming = state.Citizens.Values.First(c => c.Nation == 1);
        incoming.Migration = new ResidenceMove { Destination = shelter.Id, AdmittedNation = 0 };
        Check(sim.WeatherShelter(0, incident.Id) is { NoBeds: 2 } && sim.EvacuateWeather(0, incident.Id) == 0 &&
            family.Home == hall.Id && child.Home == hall.Id, "A single bed split a family");
        incoming.Migration = null;
        family.WorkOrder = WorkerOrder.Hold;
        Check(sim.EvacuateWeather(0, incident.Id) == 0, "Held adult left a child alone");
        family.WorkOrder = WorkerOrder.Automatic;
        var baseline = sim.Save();
        var preview = sim.WeatherShelter(0, incident.Id);
        Check(preview is { People: 2, Children: 1, Homes: 1 } && baseline == sim.Save(),
            $"Incorrect preview {preview} · adult {family.Household} child {child.Household}");
        Check(sim.EvacuateWeather(0, incident.Id) == 2 && sim.EvacuateWeather(0, incident.Id) == 0 &&
            family.Migration?.Weather != null && child.Migration?.Weather == family.Migration.Weather &&
            sim.ReservedBedsByHome()[shelter.Id] == 2 && !sim.CanOrder(family, 0) &&
            sim.HouseholdJourneys(0).Single().Travellers.Length == 2, "Wrong reservations or duplicate departure");
        var departure = sim.Save();
        CheckRoute(sim, shelter.Id);
        var closed = Load(rules, departure);
        closed.State.Buildings[shelter.Id].Health = 0;
        closed.Advance();
        Check(!closed.ReservedBedsByHome().ContainsKey(shelter.Id) &&
            closed.HouseholdJourneys(0).Single() is { Beds: 0, Travellers.Length: 2 }, "Lost shelter split the family");
        var another = closed.AddBuilding(0, BuildingKind.House, hall.Position + new Point(-16, 9), 1);
        another.Settlement = hall.Settlement;
        another.HousingCapacity = 2;
        CheckRoute(closed, another.Id);
        Console.WriteLine("A parent and child arrived together. Bed conflict, held worker, lost shelter, rebooking and both replays passed.");

        void CheckRoute(Simulation start, int home)
        {
            var twin = Load(rules, start.Save());
            var adult = start.State.Citizens[family.Id];
            var young = start.State.Citizens[child.Id];
            for (int i = 0; i < 4 * rules.TickRate * rules.SecondsPerDay; i++)
            {
                start.Advance();
                twin.Advance();
                Check((adult.Migration == null) == (young.Migration == null), "Split arrival");
                if (adult.Migration == null) break;
            }
            Check(adult.Home == home && young.Home == home && young.Parent == adult.Id && adult.Household == young.Household &&
                start.Residents(home) == 2 && !start.ReservedBedsByHome().ContainsKey(home) && start.Save() == twin.Save(),
                $"Could not settle household. Parent {adult.Home} child {young.Home} expected {home} · {adult.Activity} {young.Activity}");
        }
    }
}
