namespace Sovereign.Core;

public sealed partial class Simulation
{
    public string? LandingProblem(int nation, int id, Point shore)
    {
        if (!MayFoundTown(nation)) return "The One City charter forbids founding overseas settlements";
        if (!State.Vessels.TryGetValue(id, out var ship) || ship.Nation != nation || ship.Health <= 0 || ship.Moving || !HasCrew(ship))
            return "Stop an expedition vessel at the landing coast";
        if (Berth(shore) is not Point berth || ship.Position.DistanceTo(berth) > 6 || !Water.Clear(ship.Position, berth))
            return "Sail close to a navigable berth beside this shore";
        if (NavalBlockade(nation, ship.Position)) return "Enemy ships are blockading the landing";
        if (ExpeditionWorkers(ship).Count() < 2) return "Bring at least two working-age civilian passengers";
        if (Rules.Buildings[BuildingKind.Dock].Cost.Any(material => material.Key == Resource.Gold || ship.Hold[(int)material.Key] < material.Value))
            return "Load the dock's construction materials in the ship's hold";
        if (State.Settlements.Values.Any(town => town.Nation == nation && town.AbandonedDay is null &&
            town.Center.DistanceTo(shore) < Rules.Settlements.IndependenceDistance)) return "Choose an independent shore away from existing settlements";
        return PlacementProblem(nation, BuildingKind.Dock, shore, checkFunds: false, overseas: true);
    }

    public (Building? Port, string? Problem) LandExpedition(int nation, int id, Point shore)
    {
        string? problem = LandingProblem(nation, id, shore);
        if (problem is not null) return (null, problem);
        var ship = State.Vessels[id];
        var settlers = ExpeditionWorkers(ship).ToArray();
        var port = AddBuilding(nation, BuildingKind.Dock, shore, 0);
        port.FoundingPort = true;
        if (HasLocalInventories) port.SiteMaterials = new float[Nation.ResourceCount];
        foreach (var (material, amount) in Rules.Buildings[BuildingKind.Dock].Cost)
        {
            if (material == Resource.Food) UnpackFood(null, ship.CargoLots, amount);
            ship.Hold[(int)material] -= amount;
            if (HasLocalInventories) port.SiteMaterials![(int)material] = amount;
        }
        foreach (var settler in settlers)
        {
            settler.Home = 0;
            settler.Embarked = 0;
            settler.Position = Entrance(port, settler.Id);
            Release(settler);
            settler.WorkOrder = WorkerOrder.Build;
            settler.Workplace = port.Id;
        }
        ship.Passengers = ship.Passengers.Except(settlers.Select(c => c.Id)).ToArray();
        RefreshAssignments();
        Record(HistoricalEventKind.Voyage, nation, ship.Id, Rules.Vessels[ship.Kind].Name, shore,
            "Settlers and construction supplies landed", port.Id, settlers.Length);
        return (port, null);
    }

    private IEnumerable<Citizen> ExpeditionWorkers(Vessel vessel) => vessel.Passengers.Where(State.Citizens.ContainsKey)
        .Select(id => State.Citizens[id]).Where(c => c.Nation == vessel.Nation && c.Embarked == vessel.Id && c.Health > 0 && c.RescuedFrom == 0 &&
            c.Unit is null && c.Adult && c.Age < Rules.RetirementAge && !c.Reserved && c.Cargo <= .001f).Take(Rules.Buildings[BuildingKind.Dock].Builders);

    private void EstablishCoastalTown(Building port)
    {
        if (!MayFoundTown(port.Nation)) { port.FoundingPort = false; return; }
        var colony = AddSettlement(port.Nation, port.Position, port.Id, SettlementName(port), foundingReason: "Overseas landing and working port");
        port.Settlement = colony.Id;
        port.FoundingPort = false;
        SettlementRevision++;
        Tell(port.Nation, $"{colony.Name} founded. Its port can accept passengers and supplies.");
    }

    private bool CoastalCharterReady(Nation n) =>
        n.Computer && n.Seat.Number is 517 or >=519 and <=535 && n.Seat.Read("book")>0 &&
        n.Leader!=null && n.SeatLostDay==0 && n.Exile==null && n.AbsorbedBy==null &&
        n.ConstructionAutomation && !n.Administration.Paused && n.Operation==null &&
        n.MealCoverage>=.99f && n.MissedPay is not {Count:>0} &&
        n.Strategy?.Goal is not (StrategicGoal.Survival or StrategicGoal.FoodSecurity or StrategicGoal.Rebuilding) &&
        n.Treasury>=OrderedReserve(n)+20;

    private void CharterFirstVessel(Nation n,Building[] ports)
    {
        if(ports.Any(p=>p.VesselWork!=null) ||
           State.Vessels.Values.Any(v=>v.Nation==n.Id && v.Health>0))return;
        var dock=ports.FirstOrDefault(p=>p.Complete && p.Health>0 && !p.BlockAutomaticCrew &&
            Workers(p.Id)>0 && SiteOperational(p));
        if(dock==null)return;
        // Freight charters need a hold. A scouting crew is sufficient
        // for observers and coastal officers. LayKeel verifies the berth,
        // availability, local materials and the crew's walking routes.
        var kind=n.Seat.Number is 517 or 520 or 521 or 525 or 526 or 527 or 528 or 532 or 535
            ?VesselKind.CargoShip:VesselKind.CoastalScout;
        var cost=Rules.Vessels[kind].Cost;
        if(n.Treasury-cost.GetValueOrDefault(Resource.Gold)<OrderedReserve(n)+20 ||
           n.Amount(Resource.Wood)-cost.GetValueOrDefault(Resource.Wood)<40 ||
           n.Amount(Resource.Stone)-cost.GetValueOrDefault(Resource.Stone)<20)return;
        LayKeel(n.Id,dock.Id,kind);
    }

    private void PlanNavalActivity(Nation nation, Building[] structures, int population)
    {
        // A chartered coastal office can open its first working port even
        // on a connected landmass. The overseas fleet and raid planner
        // remains exclusive to worlds with separate shores.
        bool coastalOnly=!State.World.SeparateShores;
        if (Day < 14 || Day - nation.LastNavalPlanDay < 3 || population < 12) return;
        if (coastalOnly && !CoastalCharterReady(nation)) return;
        if (FoodDays(nation.Id,population)<(coastalOnly?5:2)) return;
        nation.LastNavalPlanDay = Day;
        var docks = structures.Where(b => IsPort(b.Kind)).ToArray();
        if(coastalOnly)
        {
            if(docks.Length!=0)
            {
                CharterFirstVessel(nation,docks);
                return;
            }
            var price=Rules.Buildings[BuildingKind.Dock].Cost;
            if(BuildLock(nation.Id,BuildingKind.Dock)!=null ||
                nation.Amount(Resource.Wood)-price.GetValueOrDefault(Resource.Wood)<40 ||
                nation.Amount(Resource.Stone)-price.GetValueOrDefault(Resource.Stone)<20 ||
                nation.Treasury-price.GetValueOrDefault(Resource.Gold)<OrderedReserve(nation)+20)return;
        }
        if (docks.Length > 1) ConsiderReliefWarship(nation, docks, population);
        var scout = State.Vessels.Values.FirstOrDefault(v => v.Nation == nation.Id && v.Kind == VesselKind.CoastalScout && v.Health > 0);
        bool patrol = scout is not null && population >= 24 && nation.MealCoverage >= .98f &&
            FoodDays(nation.Id, population) >= Rules.Conflict.FoodReserveDays && !FoodPressure(nation, population) &&
            nation.Strategy?.Goal is StrategicGoal.MaritimeExpansion or StrategicGoal.Deterrence or StrategicGoal.TerritorialRecovery &&
            !State.Vessels.Values.Any(ship => ship.Nation == nation.Id && ship.Health > 0 && Rules.Vessels[ship.Kind].Damage > 0) &&
            !docks.Any(site => site.VesselWork is not null) &&
            KnownForeignStructures(nation.Id).Any(site => IsPort(site.Kind) && site.Complete &&
                Day - site.SeenDay <= Rules.Conflict.IntelligenceDays && KnowsNation(nation.Id, site.Nation));
        var yard = docks.FirstOrDefault(site => site.Kind == BuildingKind.Shipyard);
        BuildingKind desired = patrol && docks.Length > 0 ? BuildingKind.Shipyard : BuildingKind.Dock;
        if (docks.Length == 0 || patrol && yard is null)
        {
            var cost = Rules.Buildings[desired].Cost;
            if (!nation.CanAfford(cost) || structures.Count(b => !b.Complete) >= 3 ||
                patrol && (nation.Amount(Resource.Gold) - cost.GetValueOrDefault(Resource.Gold) < Rules.Conflict.GoldReserve ||
                    nation.Amount(Resource.Wood) - cost.GetValueOrDefault(Resource.Wood) < 40)) return;
            for (int step = 0; step < 96; step++)
            {
                Point here = nation.Capital + Point.Polar(step * 2.399963f, 22 + MathF.Sqrt(step) * 4);
                if (!Terrain.Walkable(here) || Terrain.Slope(here) > .4f || Berth(here) is null) continue;
                if (Place(nation.Id, desired, here, out _))
                {
                    At(here)!.Priority = 1;
                    return;
                }
            }
            return;
        }
        if (patrol && yard is { Complete: true } && Workers(yard.Id) > 0)
        {
            var cost = Rules.Vessels[VesselKind.Escort].Cost;
            if (nation.Amount(Resource.Gold) - cost.GetValueOrDefault(Resource.Gold) >= Rules.Conflict.GoldReserve &&
                nation.Amount(Resource.Wood) - cost.GetValueOrDefault(Resource.Wood) >= 40)
                PrepareHull(nation, yard, VesselKind.Escort);
        }
        if (yard is { Complete: true } && nation.Raid is null && nation.Expedition is null && !patrol &&
            Day >= nation.NextRaidDay && population >= 25 && nation.Operation is null)
            PlanRaid(nation, yard, population);
        if (scout is null)
        {
            if (docks.Any(d => d.VesselWork is not null)) return;
            var dock = docks.FirstOrDefault(d => d.Complete);
            if (dock is null) return;
            if (Workers(dock.Id) > 0) PrepareHull(nation, dock, VesselKind.CoastalScout);
            else
            {
                var staff = State.Citizens.Values.Where(c => CanOrder(c, nation.Id) && c.WorkOrder == WorkerOrder.Automatic &&
                        c.Cargo <= .001f && c.Migration is null && c.Supply is null && c.PendingTasks is not { Count: > 0 } &&
                        (!State.Buildings.TryGetValue(c.Workplace, out var site) ||
                            site.Complete && site.Kind is BuildingKind.LumberCamp or BuildingKind.Quarry or BuildingKind.IronMine or BuildingKind.Marketplace))
                    .OrderBy(c => c.Workplace != 0).ThenBy(c => c.Position.DistanceTo(dock.Position)).ThenBy(c => c.Id).FirstOrDefault();
                if (staff is not null && Travel(staff, Entrance(dock, staff.Id)))
                {
                    LeaveWorkplace(staff);
                    staff.Workplace = dock.Id;
                    CountWorker(staff);
                }
            }
            return;
        }
        if (scout.Moving || scout.Repair is not null || nation.Expedition is not null || nation.Raid is not null ||
            State.World.Geography == Geography.Archipelago && SurveyIsland(nation, scout, docks, population)) return;
        if (HasReconnaissance && State.World.Geography == Geography.IslandRealms && SurveyCoast(nation, scout)) return;
        float heading = MathF.Atan2(scout.Position.Y, scout.Position.X);
        var options = Enumerable.Range(0, 16).Select(i => scout.Position + Point.Polar(heading + i * 2.399963f, 26 + i * 2.2f))
            .Where(Water.Open).OrderBy(p => VisibilityAt(nation.Id, p) == Sight.Unexplored ? 0 : 1)
            .ThenBy(p => Math.Abs(p.Length - Terrain.Half * .83f));
        foreach (Point point in options)
            if (SurveyingWaters(scout) ? SetCourse(scout, point, true) : Sail(nation.Id, scout.Id, point)) break;
    }

    private void PrepareHull(Nation nation, Building yard, VesselKind hull)
    {
        if (yard.VesselWork is not null || Workers(yard.Id) == 0) return;
        var cost = Rules.Vessels[hull].Cost;
        // Mainland scouts can wait for the normal timber supply. Preserve
        // their early haulers for colony stores and treaty shipments.
        if (!HasLocalInventories || hull == VesselKind.CoastalScout && State.World.Geography != Geography.IslandRealms ||
            CanPayNearby(nation.Id, cost, BuildingEntrance(yard)))
        {
            LayKeel(nation.Id, yard.Id, hull);
            return;
        }
        if (nation.MealCoverage < .98f || !nation.CanAfford(cost)) return;
        // Send real carriers only for ingredients missing from the yard's
        // catchment. Costs are still paid by LayKeel when work can begin.
        var people = State.Citizens.Values.Where(p => p.Nation == nation.Id && p.Health > 0).ToArray();
        foreach (var (material, quantity) in cost)
        {
            if (material == Resource.Gold || people.Any(p => p.Freight is { } f && f.Destination == yard.Id &&
                f.Material == material) || CanPayNearby(nation.Id, new() { [material] = quantity }, BuildingEntrance(yard))) continue;
            float reserve = material == Resource.Wood ? 30 : 6;
            var source = State.Buildings.Values.Where(b => b.Nation == nation.Id && b.Id != yard.Id && b.Complete &&
                    b.Health > 0 && LocalStock(b, material) - ReservedAt(b.Id, material) > reserve + 1)
                .OrderBy(b => b.Position.DistanceTo(yard.Position)).ThenBy(b => b.Id)
                .FirstOrDefault(b => TravelRoute(BuildingEntrance(b), BuildingEntrance(yard), nation.Id).Count > 0);
            if (source is null) continue;
            var carrier = PortCarrier(nation, people, source, yard);
            if (carrier is not null && AssignFreight(nation.Id, [carrier.Id], source.Id, yard.Id, material,
                reserve, quantity + ReservedAt(yard.Id, material)) > 0)
                carrier.Freight!.YardDeliveryUntil = Day + 12;
        }
    }

    private bool SurveyCoast(Nation nation, Vessel scout)
    {
        if (!HasCrew(scout)) return false;
        int id = nation.Id;
        // Return to charted anchorages periodically. The remembered position
        // authorises a survey only. Hostilities still need a fresh sighting.
        if ((Day / 3 + id) % 2 == 0)
            foreach (var port in KnownForeignStructures(id).Where(b => IsPort(b.Kind) &&
                         Day - b.SeenDay >= 4 && MayFight(id, b.Nation))
                     .OrderBy(b => b.SeenDay).ThenBy(b => b.Id))
                if (Berth(port.Position) is Point berth && SetCourse(scout, berth, true)) return true;

        // Score chart frontiers using only the exploration mask and known
        // stretches of coast. Check navigability separately from interest.
        float heading = (Day / 3 + id) * 2.399963f;
        var waypoints = Enumerable.Range(0, 64).Select(i => scout.Position +
                Point.Polar(heading + i * 2.399963f, 28 + i * 1.6f))
            .Where(point => Math.Abs(point.X) < Terrain.Half - 8 && Math.Abs(point.Y) < Terrain.Half - 8 &&
                VisibilityAt(id, point) != Sight.Visible)
            .Select(point => (point, score: Enumerable.Range(0, 8).Sum(i =>
            {
                Point shore = point + Point.Polar(i * MathF.Tau / 8, 19);
                return VisibilityAt(id, shore) == Sight.Unexplored ? 2 : Terrain.Walkable(shore) ? 1 : 0;
            }))).Where(option => option.score > 0)
            .OrderByDescending(option => option.score).ThenBy(option => scout.Position.DistanceTo(option.point));
        foreach (var (point, _) in waypoints.Where(w => Water.Open(w.point)).Take(4))
            if (SetCourse(scout, point, true)) return true;
        return false;
    }
}
