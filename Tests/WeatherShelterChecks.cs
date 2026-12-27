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
        // A new warning can invalidate a booking before anyone gets to the door.
        var threatened = Load(rules, departure);
        threatened.State.Weather[677] = new(677, 0, WeatherHazard.Storm, 1, 3, 6,
            shelter.Position, .2f, shelter.Id);
        var replacement = threatened.AddBuilding(0, BuildingKind.House, hall.Position + new Point(-14, 24), 1);
        replacement.Settlement = hall.Settlement;
        replacement.HousingCapacity = 2;
        for (int i = 0; i < 4; i++) threatened.Advance();
        Check(!threatened.ReservedBedsByHome().ContainsKey(shelter.Id) &&
            threatened.ReservedBedsByHome().GetValueOrDefault(replacement.Id) == 2, "Walking toward a new hazard");
        CheckRoute(threatened, replacement.Id);

        // Let the original flood end, then displace the same family again.
        family.WorkOrder = WorkerOrder.Hold;
        while (sim.Day < incident.Ends || state.Weather.ContainsKey(incident.Id)) sim.Advance();
        Check(family.Home == shelter.Id && child.Home == shelter.Id && !sim.SetDailyEvacuation(0, incident.Id, true),
            "Original shelter or warning did not survive the first emergency");
        var fire = new WeatherIncident(676, 0, WeatherHazard.Wildfire, sim.Day, sim.Day + 2, sim.Day + 5,
            shelter.Position, .2f, shelter.Id);
        state.Weather.Add(fire.Id, fire);
        family.WorkOrder = WorkerOrder.Automatic;
        Check(!sim.SetDailyEvacuation(1, fire.Id, true) && sim.SetDailyEvacuation(0, fire.Id, true) &&
            sim.WeatherShelter(0, fire.Id) is { People: 0, NoBeds: >= 2 }, $"Unsafe or missing second warning {sim.WeatherShelter(0, fire.Id)}");
        var safe = sim.AddBuilding(0, BuildingKind.House, hall.Position + new Point(13, 7), 1);
        safe.Settlement = hall.Settlement;
        safe.HousingCapacity = 2;
        sim.RefreshAssignments();
        var waiting = sim.Save();
        foreach (bool pause in new[] { false, true })
        {
            var stop = Load(rules, waiting);
            if (pause) stop.State.Nations[0].Administration.Paused = true;
            else Check(stop.SetDailyEvacuation(0, fire.Id, false), "Could not cancel daily evacuation");
            while (stop.State.LastDay < fire.WarnedDay + 1) stop.Advance();
            Check(stop.State.Citizens[family.Id].Migration == null &&
                stop.State.Citizens[child.Id].Migration == null, "Paused or cancelled order still sent the family");
        }
        var repeat = Load(rules, waiting);
        foreach (var branch in new[] { sim, repeat })
        {
            while (branch.State.LastDay < fire.WarnedDay + 1) branch.Advance();
            var people = branch.State.Citizens;
            Check(people[family.Id].Migration?.Destination == safe.Id && people[child.Id].Migration?.Destination == safe.Id &&
                branch.ReservedBedsByHome().GetValueOrDefault(safe.Id) == 2, $"No second departure · {branch.WeatherShelter(0, fire.Id)}");
            var town = branch.State.Settlements[hall.Settlement];
            town.Tier = SettlementTier.Town;
            void ChangeGovernment(Government rule)
            {
                var successor = people.Values.First(c => c.Nation == 0 && c.Adult && c.Migration == null &&
                    c.Id != town.Governor?.Citizen && c.Id != branch.State.Nations[0].Leader?.Citizen);
                town.Challenge = new(successor.Id, successor.PersonalName, branch.Day, branch.Day, 4, 5, 0, 0);
                branch.InstallTransition(town, successor, rule, "Constitutional transition");
                branch.ReviewLocalGovernments();
            }
            ChangeGovernment(Government.Monarchy);
            var appointed = town.Governor;
            ChangeGovernment(Government.Commonwealth);
            Check(appointed is { NextDay: 0 } && town.Governor is { NextDay: > 0 } governor &&
                governor.Sequence == appointed.Sequence + 1 && governor.Citizen != family.Id &&
                branch.ReservedBedsByHome().GetValueOrDefault(safe.Id) == 2, "Transition took the escort or cleared the beds");
        }
        Check(sim.Save() == repeat.Save(), "Government handover diverged after reload");
        CheckRoute(sim, safe.Id);
        Check(family.BirthNation == child.BirthNation && sim.SetDailyEvacuation(0, fire.Id, false), "Household changed after the second move");
        Console.WriteLine("Two warnings, paused and cancelled checks, new beds, a local appointment and an election during the journey matched.");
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
