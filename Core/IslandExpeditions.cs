namespace Sovereign.Core;

// One active expedition per AI nation. All references are live campaign IDs.
public sealed class IslandExpedition
{
    public int Started { get; set; }
    public int Origin { get; set; }
    public Point Shore { get; set; }
    public int Ship { get; set; }
    public int[] Settlers { get; set; } = [];
    public bool Sailed { get; set; }
    public int Landing { get; set; }
    public int House { get; set; }
    public bool Returning { get; set; }
}

public sealed partial class Simulation
{
    private const float LandingFood = 15;

    private bool ExpeditionShip(Vessel ship) => State.Nations[ship.Nation].Expedition?.Ship == ship.Id;

    private bool SurveyIsland(Nation country, Vessel scout, Building[] ports, int population)
    {
        if (population < 25 || Day < country.NextExpeditionDay || !HasCrew(scout) || scout.Moving ||
            country.MealCoverage < .98f || FoodDays(country.Id, population) < 6 ||
            country.Amount(Resource.Wood) < 145 || country.Amount(Resource.Stone) < 25 ||
            country.Amount(Resource.Gold) < 40 || country.Strategy?.Goal is not
                (StrategicGoal.MaritimeExpansion or StrategicGoal.Trade or StrategicGoal.FrontierSettlement)) return false;
        var port = ports.FirstOrDefault(p => p.Id == scout.HomePort && p.Complete && p.Health > 0);
        if (port is null || Berth(port.Position) is not Point start || NavalBlockade(country.Id, start)) return false;
        // Scan only the scout's present field of view. No lookup of generated island centres.
        for (int step = 0; step < 220; step++)
        {
            Point shore = scout.Position + Point.Polar(step * 2.399963f, Rules.Vision.ScoutRadius * MathF.Sqrt((step + 1) / 220f));
            if (shore.Length < Terrain.Half * .75f || VisibilityAt(country.Id, shore) != Sight.Visible ||
                !Terrain.Walkable(shore) || Berth(shore) is not Point water ||
                State.Settlements.Values.Any(t => t.Nation == country.Id && t.AbandonedDay is null &&
                    t.Center.DistanceTo(shore) < Rules.Settlements.IndependenceDistance) ||
                PlacementProblem(country.Id, BuildingKind.Dock, shore, checkFunds: false, overseas: true) is not null ||
                Navigation.ConnectedByLand(port.Position, shore) || ConvoyRoute(country.Id, start, water).Count == 0) continue;
            country.Expedition = new IslandExpedition { Started = Day, Origin = port.Id, Shore = shore };
            Record(HistoricalEventKind.Voyage, country.Id, scout.Id, Rules.Vessels[scout.Kind].Name, shore,
                "Scouted an independent island landing", port.Id);
            return true;
        }
        return false;
    }

    private void ReviewExpedition(Nation country, Building[] sites, Citizen[] people)
    {
        if (country.Expedition is not { } plan) return;
        int nation = country.Id;
        foreach (var carrier in people)
        {
            if (carrier.Freight is not { IslandSupply: true, Loaded: false } job || carrier.Cargo > 0) continue;
            if (plan.Settlers.Length == 0 && Day - plan.Started <= 25 &&
                State.Buildings.TryGetValue(job.Destination, out var to) && LocalStock(to, job.Material) < job.Target - .05f &&
                State.Buildings.TryGetValue(job.Origin, out var from) && LocalStock(from, job.Material) > job.Reserve + .05f) continue;
            Release(carrier);
            carrier.WorkOrder = WorkerOrder.Automatic;
        }
        var ship = State.Vessels.GetValueOrDefault(plan.Ship);
        if (ship?.Nation != nation || ship.Health <= 0) ship = null;
        var port = State.Buildings.GetValueOrDefault(plan.Origin);

        // A surviving passenger may bring a disabled transport back to port.
        // Take the sailor from the existing manifest, never from a distant town.
        if (ship is not null && !HasCrew(ship) && ExpeditionWorkers(ship).FirstOrDefault() is { } relief)
        {
            ship.Passengers = ship.Passengers.Where(id => id != relief.Id).ToArray();
            ship.Crew = [relief.Id];
            Record(HistoricalEventKind.Voyage, nation, ship.Id, Rules.Vessels[ship.Kind].Name,
                ship.Position, "Settler took the helm after the crew was lost", relief.Id);
            if (!plan.Returning) { Recall("Crew lost at sea"); return; }
        }

        if (plan.Returning)
        {
            if (ship is null || !HasCrew(ship)) { Finish(); return; }
            if (ship.Moving) return;
            if (Docked(ship, ship.HomePort) is { } refuge && CanReceiveShip(ship, refuge, true))
            {
                Disembark(nation, ship.Id, refuge.Id);
                UnloadHold(ship, refuge.Id);
                if (ship.Passengers.Length == 0 && ship.Hold.All(x => x <= .001f))
                {
                    Record(HistoricalEventKind.Voyage, nation, ship.Id, Rules.Vessels[ship.Kind].Name, ship.Position,
                        "Expedition vessel returned to harbour", refuge.Id);
                    Finish();
                }
            }
            else RouteToHarbour(ship, ship.HomePort, true);
            return;
        }

        if (plan.Landing != 0)
        {
            if (!State.Buildings.TryGetValue(plan.Landing, out var camp) || camp.Nation != nation || camp.Health <= 0)
            {
                Recall("Landing lost");
                return;
            }
            if (camp.Complete) DevelopLanding(country, plan, camp);
            if (plan.House != 0 && State.Buildings.GetValueOrDefault(plan.House) is { Complete: true, Health: > 0 } home &&
                home.Nation == nation && plan.Settlers.Any(id => State.Citizens.GetValueOrDefault(id)?.Home == home.Id))
                Recall("Island homes established");
            else if (Day - plan.Started > 42) Recall("Island construction review expired");
            return;
        }

        if (plan.Sailed)
        {
            if (ship is null || !HasCrew(ship)) { Recall("Transport lost"); return; }
            if (ship.Moving) return;
            var result = LandExpedition(nation, ship.Id, plan.Shore);
            if (result.Port is not Building landing)
            {
                Recall($"Landing denied. {result.Problem}");
                return;
            }
            plan.Landing = landing.Id;
            landing.BlockAutomaticCrew = true;
            foreach (var id in plan.Settlers)
            {
                if (!State.Citizens.TryGetValue(id, out var person) || person.Workplace != landing.Id) continue;
                person.IslandCamp = landing.Id;
                float food = Math.Min(LandingFood / plan.Settlers.Length, ship.Hold[(int)Resource.Food]);
                person.Rations += food;
                UnpackFood(null, ship.CargoLots, food);
                ship.Hold[(int)Resource.Food] -= food;
            }
            return;
        }

        if (Day - plan.Started > 25 || port is null || port.Nation != nation || !port.Complete || port.Health <= 0 ||
            country.MealCoverage < .92f || FoodDays(nation, people.Length) < 3 || plan.Ship != 0 && ship is null)
        {
            Recall("Expedition postponed");
            return;
        }

        if (ship is null)
        {
            ship = State.Vessels.Values.FirstOrDefault(v => v.Nation == nation && v.Kind == VesselKind.CargoShip &&
                v.Commerce is null && v.Repair is null && v.Passengers.Length == 0 && v.Hold.All(x => x <= .001f) &&
                v.Health > 0 && HasCrew(v) && Docked(v, port.Id) is not null);
            if (ship is null)
            {
                if (State.Vessels.Values.Any(v => v.Nation == nation && v.Kind == VesselKind.CargoShip)) return;
                var stores = new Dictionary<Resource, float>(Rules.Buildings[BuildingKind.Dock].Cost) { [Resource.Food] = LandingFood };
                if (port.VesselWork is null)
                    foreach (var (kind, cost) in Rules.Vessels[VesselKind.CargoShip].Cost)
                        if (kind != Resource.Gold) stores[kind] = stores.GetValueOrDefault(kind) + cost;
                PrepareEmbarkation(country, port, sites, people, stores);
                if (port.VesselWork is null && country.Amount(Resource.Wood) >= 120 && country.Amount(Resource.Gold) >= 34)
                    LayKeel(nation, port.Id, VesselKind.CargoShip);
                return;
            }
            plan.Ship = ship.Id;
        }
        if (Docked(ship, port.Id) is null || !HasCrew(ship)) { Recall("Embarkation interrupted"); return; }
        var supplies = new Dictionary<Resource, float>(Rules.Buildings[BuildingKind.Dock].Cost) { [Resource.Food] = LandingFood };
        if (supplies.Values.Sum() > CargoLimit(ship) || supplies.ContainsKey(Resource.Gold))
        {
            Recall("Transport capacity insufficient");
            return;
        }
        if (!PrepareEmbarkation(country, port, sites, people, supplies)) return;
        if (plan.Settlers.Length == 0)
        {
            var party = people.Where(p => CanOrder(p, nation) && p.Id != country.Leader?.Citizen &&
                    p.WorkOrder == WorkerOrder.Automatic && p.Cargo <= .001f && p.Migration is null && p.Supply is null &&
                    p.Age < Rules.RetirementAge - 2 && p.StrikeUntilDay <= Day && p.PendingTasks is not { Count: > 0 } &&
                    (p.Workplace == 0 || State.Buildings.TryGetValue(p.Workplace, out var work) &&
                        work.Complete && !FoodWork(work) && Workers(work.Id) > work.MinimumWorkers))
                .OrderBy(p => p.Workplace != 0).ThenBy(p => p.Position.DistanceTo(port.Position)).ThenBy(p => p.Id)
                .Where(p => TravelRoute(p.Position, Entrance(port, p.Id), nation).Count > 0)
                .Take(Math.Min(Rules.Buildings[BuildingKind.Dock].Builders, Rules.Vessels[ship.Kind].Seats)).ToArray();
            if (party.Length < 2) return;
            plan.Settlers = party.Select(p => p.Id).ToArray();
            foreach (var person in party)
            {
                Release(person);
                person.WorkOrder = WorkerOrder.Hold;
                Travel(person, Entrance(port, person.Id));
            }
        }
        foreach (int id in plan.Settlers)
        {
            if (!State.Citizens.TryGetValue(id, out var person) || !CanOrder(person, nation) ||
                person.WorkOrder != WorkerOrder.Hold || person.Cargo > .001f || person.Migration is not null ||
                country.Leader?.Citizen == id)
            {
                Recall("Landing party unavailable");
                return;
            }
            if (person.Position.DistanceTo(BuildingEntrance(port)) <= 7) continue;
            if (!person.Moving) Travel(person, Entrance(port, id));
            return;
        }
        if (Berth(plan.Shore) is not Point destination) return;
        var route = ConvoyRoute(nation, ship.Position, destination);
        if (route.Count == 0 || Embark(nation, ship.Id, port.Id, plan.Settlers) != plan.Settlers.Length)
        {
            Recall("No safe passage");
            return;
        }
        foreach (var (material, quantity) in supplies)
            if (TransferShipCargo(nation, ship.Id, port.Id, material, quantity, true) != quantity)
            {
                Recall("Stores committed elsewhere");
                return;
            }
        plan.Sailed = true;
        ship.Path = route;
        ship.Waypoint = 0;
        ProtectShipment(ship);
        Record(HistoricalEventKind.Voyage, nation, ship.Id, Rules.Vessels[ship.Kind].Name, ship.Position,
            "Island expedition sailed with settlers and provisions", port.Id, plan.Settlers.Length);

        void Finish()
        {
            foreach (int id in plan.Settlers)
                if (State.Citizens.TryGetValue(id, out var member) && member.Nation == nation && member.Embarked == 0 &&
                    member.WorkOrder == WorkerOrder.Hold && member.IslandCamp == 0)
                    ReleaseWorkers(nation, [id]);
            country.Expedition = null;
            country.NextExpeditionDay = Day + (plan.Landing > 0 ? 60 : 8);
        }

        void Recall(string why)
        {
            if (plan.Landing != 0)
            {
                // Release a stalled or lost camp. Do not keep residents outside
                // ordinary housing assignments after their expedition ends.
                foreach (int id in plan.Settlers)
                    if (State.Citizens.TryGetValue(id, out var settler) && settler.IslandCamp == plan.Landing)
                    {
                        settler.IslandCamp = 0;
                        if (settler.Nation == nation && settler.Cargo <= .001f && settler.Supply is null)
                            ReleaseWorkers(nation, [id]);
                    }
                if (State.Buildings.GetValueOrDefault(plan.Landing) is { } landing && landing.Nation == nation)
                    landing.BlockAutomaticCrew = false;
                if (State.Buildings.GetValueOrDefault(plan.House) is { } house && house.Nation == nation)
                    house.BlockAutomaticCrew = false;
            }
            int subject = ship?.Id ?? plan.Ship;
            if (subject != 0)
                Record(HistoricalEventKind.Voyage, nation, subject, Rules.Vessels[VesselKind.CargoShip].Name,
                    ship?.Position ?? plan.Shore, why, plan.Origin);
            if (ship is null) Finish();
            else
            {
                plan.Returning = true;
                RouteToHarbour(ship, plan.Origin, true);
            }
        }
    }

    private Citizen? PortCarrier(Nation country, Citizen[] people, Building source, Building port)
    {
        var carrier = IndustrialHauler(country, people, source, port) ?? people.Where(p =>
                CanOrder(p, country.Id) && p.WorkOrder == WorkerOrder.Automatic &&
                p.Cargo == 0 && p.Migration is null && p.Id != country.Leader?.Citizen && p.PendingTasks is not { Count: > 0 } &&
                State.Buildings.TryGetValue(p.Workplace, out var work) && work.Complete && !FoodWork(work) &&
                Workers(work.Id) > Math.Max(work.MinimumWorkers, 1))
            .OrderBy(p => p.Position.DistanceTo(source.Position)).ThenBy(p => p.Id).FirstOrDefault();
        return carrier is not null && TravelRoute(carrier.Position, Entrance(source, carrier.Id), country.Id).Count > 0
            ? carrier : null;
    }

    private bool PrepareEmbarkation(Nation country, Building port, Building[] sites,
        Citizen[] people, Dictionary<Resource, float> supplies)
    {
        bool ready = true;
        foreach (var (material, amount) in supplies)
        {
            float reserve = material == Resource.Food ? Rules.Meal * people.Length * 4 : material == Resource.Wood ? 30 : 6;
            if (country.Amount(material) < amount + reserve) return false;
            if (!HasLocalInventories || LocalStock(port, material) - ReservedAt(port.Id, material) >= amount) continue;
            ready = false;
            if (people.Any(p => p.Freight is { } job && job.Destination == port.Id && job.Material == material)) continue;
            var source = sites.Where(b => b.Complete && b.Id != port.Id &&
                    LocalStock(b, material) - ReservedAt(b.Id, material) > (material == Resource.Food ? 30 : 8))
                .OrderBy(b => b.Position.DistanceTo(port.Position)).ThenBy(b => b.Id)
                .FirstOrDefault(b => TravelRoute(BuildingEntrance(b), BuildingEntrance(port), country.Id).Count > 0);
            if (source is null) continue;
            var carrier = PortCarrier(country, people, source, port);
            if (carrier is null) continue;
            if (AssignFreight(country.Id, [carrier.Id], source.Id, port.Id, material,
                material == Resource.Food ? 18 : 3, amount + 3) == 1)
                carrier.Freight!.IslandSupply = true;
        }
        return ready;
    }

    private void DevelopLanding(Nation country, IslandExpedition plan, Building camp)
    {
        var crew = plan.Settlers.Select(id => State.Citizens.GetValueOrDefault(id)).OfType<Citizen>()
            .Where(p => CanOrder(p, country.Id) && p.IslandCamp == camp.Id).ToArray();
        if (crew.Length == 0) return;
        var house = State.Buildings.GetValueOrDefault(plan.House);
        if (house is not null && (house.Health <= 0 || house.Nation != country.Id)) house = null;
        var cost = Rules.Buildings[BuildingKind.House].Cost;
        if (house is null && CanPayNearby(country.Id, cost, camp.Position))
        {
            for (int i = 0; i < 70; i++)
            {
                Point plot = camp.Position + Point.Polar(i * 2.399963f, 6 + .9f * MathF.Sqrt(i));
                if (!Place(country.Id, BuildingKind.House, plot, out _)) continue;
                house = At(plot)!;
                plan.House = house.Id;
                house.BlockAutomaticCrew = true;
                break;
            }
        }
        if (house is { Complete: true })
        {
            int reserved = ReservedBedsByHome().GetValueOrDefault(house.Id);
            foreach (var settler in crew)
            {
                if (Residents(house.Id) + reserved >= Capacity(house)) break;
                settler.Home = house.Id;
                settler.IslandCamp = 0;
                _residents[house.Id] = Residents(house.Id) + 1;
                if (settler.Rations > 0)
                {
                    RestoreMaterials(country.Id, Resource.Food, settler.Rations, camp.Position);
                    settler.Rations = 0;
                }
                Record(HistoricalEventKind.Relocation, country.Id, settler.Id, settler.PersonalName, house.Position,
                    "Moved into the island settlement", house.Id);
            }
        }
        int builders = 0;
        foreach (var worker in crew)
        {
            if (worker.Cargo > .001f || worker.Supply is { Collected: true }) continue;
            if (house is { Complete: true } && worker != crew[0])
            {
                ReleaseWorkers(country.Id, [worker.Id]);
                continue;
            }
            if (house is { Complete: false } && builders++ < Rules.Buildings[house.Kind].Builders)
            {
                OrderConstruction(country.Id, [worker.Id], house.Id);
                continue;
            }
            // Local harvest pays for the first home. One hand keeps the camp fed.
            Resource wanted = Resource.Food;
            if (house is null && worker != crew[0])
            {
                if (worker == crew[^1] && LocalStock(camp, Resource.Stone) < cost.GetValueOrDefault(Resource.Stone))
                    wanted = Resource.Stone;
                else if (LocalStock(camp, Resource.Wood) < cost.GetValueOrDefault(Resource.Wood)) wanted = Resource.Wood;
            }
            if (worker.GatherTarget?.Resource == wanted && worker.WorkOrder == WorkerOrder.Gather) continue;
            foreach (var deposit in Terrain.Deposits.Where(d => DepositResource(d.Kind) == wanted &&
                         d.Position.DistanceTo(camp.Position) < 34 && VisibilityAt(country.Id, d.Position) == Sight.Visible)
                     .OrderBy(d => d.Position.DistanceTo(camp.Position)))
                if (OrderWorkers(country.Id, [worker.Id], deposit.Position,
                    new GatherSource(wanted, deposit.Position, deposit.Radius)) > 0) break;
        }
    }
}
