namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void ObserveRecovery(Balance rules)
    {
        // Compare uninterrupted hostile starts with a branch losing just
        // its original hall. No emergency stores, staffing or orders supplied.
        foreach (bool local in new[] { false, true })
        foreach (int seed in new[] { 42, 2412, 7193 })
        {
            var sim = New(rules, seed, world: new WorldSettings(Nations: 5, Reconnaissance: true,
                Diplomacy: true, HostileStart: true, LocalStores: local, LivingPopulation: true), allComputer: true);
            while (sim.Day < 31) sim.Advance();
            var incident = Load(rules, sim.Save());
            var hall = incident.CourtSeat(incident.State.Nations[0]);
            if (hall == null) throw new InvalidOperationException($"No seat on day 31 of {seed}.");
            hall.Health = 0;
            incident.RemoveCasualties();
            var country = incident.State.Nations[0];
            int recovered = 0;
            string decision = "None";
            while (incident.Day <= 55)
            {
                int day = incident.Day;
                while (incident.Day == day) incident.Advance();
                if (incident.Standing(0).Status == NationStatus.Sovereign)
                {
                    recovered = incident.Day;
                    decision = incident.CourtSeat(country)!.Kind.ToString();
                    break;
                }
                if (day is 35 or 55)
                {
                    var materials = incident.State.Buildings.Values.Where(b => b.Nation == 0 &&
                        b.Kind is BuildingKind.Quarry or BuildingKind.LumberCamp or BuildingKind.Farm or BuildingKind.House)
                        .Select(b => $"{b.Kind} {incident.Workers(b.Id)} staff ({b.Progress:P0})");
                    Console.WriteLine($"Day {day} · {country.Amount(Resource.Wood):0} wood, {country.Amount(Resource.Stone):0} stone, " +
                        $"{country.MealCoverage:P0} meals, idle {incident.IdleWorkers(0).Count()} · {string.Join(", ", materials)}");
                }
                decision = incident.ReviewCapitalProject(0)?.Problem ??
                    $"Sites {incident.State.Buildings.Values.Count(b => b.Nation == 0 && !b.Complete)}";
            }
            int losses = 0, restored = 0;
            HashSet<int> displaced = [];
            while (sim.Day <= 100)
            {
                foreach (var n in sim.State.Nations)
                {
                    if (n.SeatLostDay != 0 && displaced.Add(n.Id)) losses++;
                    if (n.SeatLostDay == 0 && displaced.Remove(n.Id) && sim.Standing(n.Id).Status == NationStatus.Sovereign)
                        restored++;
                }
                int day = sim.Day;
                while (sim.Day == day) sim.Advance();
            }
            Console.WriteLine($"Seed {seed} local={local} · independent losses {losses}, restorations {restored} · " +
                $"day-31 branch restored {recovered}, population {incident.Population(0)}, {decision}");
        }
    }

    internal static void VerifyCapitalRecovery(Balance rules)
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
        foreach (bool local in new[] { false, true })
        {
            var sim = New(rules, 42, world: new WorldSettings(Diplomacy: true, Reconnaissance: true, LocalStores: local,
                Victory: VictoryMode.Endurance, LivingPopulation: true));
            var state = sim.State;
            var country = state.Nations[0];
            var town = state.Settlements.Values.Single(t => t.Nation == 0);
            var capital = country.Capital;
            foreach (var n in state.Nations) { n.Computer = false; n.ConstructionAutomation = false; }
            var hall = sim.CourtSeat(country)!;
            Check(sim.ReviewCapitalProject(0) == null, "Do not move a functioning government.");
            Building Site(BuildingKind kind, float x, float y)
            {
                var result = sim.AddBuilding(0, kind, capital + new Point(x, y), 1);
                result.Settlement = town.Id;
                return result;
            }
            var house = Site(BuildingKind.House, -13, 8);
            var second = Site(BuildingKind.House, -12, -6);
            var food = Site(BuildingKind.Farmhouse, 14, 9);
            var logs = Site(BuildingKind.LumberCamp, 12, -6);
            var stone = Site(BuildingKind.Quarry, 1, -15);
            var workers = state.Citizens.Values.Where(p => p.Nation == 0).ToArray();
            for (int i = 0; i < workers.Length; i++) workers[i].Home = i < 3 ? house.Id : second.Id;
            hall.Health = 0;
            sim.RemoveCasualties();
            void Stock(Building depot, Resource resource, float amount)
            {
                country.Stock[(int)resource] = amount;
                if (!local) return;
                depot.Inventory ??= new float[Nation.ResourceCount];
                depot.Inventory[(int)resource] = amount;
            }
            Stock(food, Resource.Food, 95);
            Stock(logs, Resource.Wood, 48);
            Stock(stone, Resource.Stone, 28);
            sim.UpdateSettlementTotals(advance: false);
            sim.ReviewDisplacedSeats();
            string before = sim.Save();
            var plan = sim.ReviewCapitalProject(0);
            Check(plan is { Kind: BuildingKind.CivicOffice, Problem: null, Existing: 0 } && plan.Town == town.Id &&
                !sim.Refuges(0).Any() && before == sim.Save(), $"Displaced survivors need a legal plan. {plan}");
            Check(sim.StartCapitalProject(1, plan!) != null && sim.StartCapitalProject(0, plan! with { Site = capital + new Point(99, 9) }) != null &&
                sim.Save() == before, "Foreign or stale project placed a site.");
            var poor = Load(rules, before);
            poor.State.Nations[0].Stock[(int)Resource.Wood] = 47;
            Check(poor.StartCapitalProject(0, plan!) != null && poor.ReviewCapitalProject(0)?.Problem != null,
                "A shortfall must block approval.");
            var unsafeTown = Load(rules, before);
            unsafeTown.State.Nations[0].Intel.Nations.Add(2);
            Check(unsafeTown.DeclareWar(0, 2, "Invasion") == null, "No siege");
            var held = unsafeTown.State.Settlements[town.Id];
            held.OccupationDays = 4;
            held.OccupyingNation = 2;
            Check(unsafeTown.ReviewCapitalProject(0)?.Problem != null && unsafeTown.StartCapitalProject(0, plan!) != null,
                "Occupied town accepted a commission.");
            var directed = Load(rules, before);
            Check(directed.StartCapitalProject(0, plan!) == null && directed.StartCapitalProject(0, plan!) != null &&
                directed.ReviewCapitalProject(0) is { Existing: > 0 } && directed.State.Citizens.Values.All(c => c.WorkOrder != WorkerOrder.Build) &&
                directed.State.Nations[0].Amount(Resource.Wood) == (local ? 48 : 0),
                "Manual placement issued worker orders, billed twice or withdrew undelivered materials.");
            country.Computer = true;
            country.ConstructionAutomation = true;
            country.Administration.Paused = true;
            sim.ReviewDisplacedSeats();
            Check(state.Buildings.Values.All(s => s.Kind != BuildingKind.CivicOffice), "Pause ignored.");
            country.Administration.Paused = false;
            sim.ReviewDisplacedSeats();
            var site = state.Buildings.Values.Single(s => s.Nation == 0 && s.Kind == BuildingKind.CivicOffice);
            Check(site is { Complete: false, AutoStaffConstruction: true }, "An AI office should require construction.");
            var resume = Load(rules, sim.Save());
            int day = (int)(rules.SecondsPerDay * rules.TickRate);
            for (int i = 0; i < 12 * day && country.SeatBuilding != site.Id; i++) { sim.Advance(); resume.Advance(); }
            Check(site.Complete && country.SeatBuilding == site.Id && country.SeatLostDay == 0 && town.Capital &&
                sim.Standing(0).Status == NationStatus.Sovereign && sim.CampaignProgress(0).Qualifies && sim.Save() == resume.Save(),
                $"Failed recovery local={local} · {site.Progress}, seat {country.SeatBuilding}, day {sim.Day}, " +
                $"living {sim.Population(0)}, workers {sim.Workers(site.Id)}, food {country.Amount(Resource.Food)}, materials " +
                $"{sim.ConstructionMaterials(site, Resource.Wood)}/{sim.ConstructionMaterials(site, Resource.Stone)}.");
            Console.WriteLine($"PASS restored civic seat from specialised stores · local={local} · day {sim.Day}");
        }
    }
}
