namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool RaidMandate(int nation, int enemy, int site) => MayFight(nation, enemy) &&
        (!HasDiplomacy || State.Wars.Values.Any(war => war.Ended is null && OnOppositeSides(war, nation, enemy) &&
            (war.ObjectiveSite == 0 || war.ObjectiveSite == site)));

    private void PlanRaid(Nation nation, Building yard, int population)
    {
        int id = nation.Id;
        if (nation.MealCoverage < .99f || FoodDays(id, population) < Rules.Conflict.FoodReserveDays ||
            FoodPressure(nation, population) || nation.Amount(Resource.Gold) < Rules.Conflict.GoldReserve ||
            nation.Strategy?.Goal is StrategicGoal.Survival or StrategicGoal.FoodSecurity or StrategicGoal.Rebuilding ||
            FindEnemy(id, nation.Capital, 49, true) is not null || Berth(yard.Position) is not Point origin) return;
        var escort = State.Vessels.Values.FirstOrDefault(v => v.Nation == id && v.Kind is VesselKind.Escort or VesselKind.Warship &&
            v.Escort is null && !v.Moving && !v.Patrolling && v.DefendingPort == 0 && v.Repair is null &&
            v.Health >= .7f * Rules.Vessels[v.Kind].Health &&
            v.Passengers.Length == 0 && HasCrew(v) && v.Position.DistanceTo(origin) < 20 &&
            !State.Wars.Values.Any(w => w.Ended is null && w.BlockadeShip == v.Id));
        if (escort is null) return;
        var troops = State.Citizens.Values.Where(p => p.Nation == id && p.Unit is UnitKind.Infantry or UnitKind.Archer &&
                p.Health >= Rules.Units[p.Unit.Value].Health * .75f && p.Embarked == 0 && !p.Reserved && !p.ReturningToSafety &&
                p.Company == 0 && p.JoiningCompany == 0 && !p.ManualMilitaryOrder && p.Orders.Count == 0 &&
                p.Objective is null && p.DeploymentRally is null && p.GuardDestination == 0 && p.Resupply is null &&
                p.Cargo <= .001f && p.Fatigue < 68 && p.Stance != SoldierStance.Passive && Morale(p) >= 42 &&
                (!HasLocalInventories || FieldDays(p) >= 2.5f) && SameShore(yard.Position, p.Position))
            .OrderBy(p => p.Position.DistanceTo(yard.Position)).ThenBy(p => p.Id).ToArray();
        // At least half the fit archers and infantry remain on the home island.
        int size = Math.Min(6, troops.Length / 2);
        if (size < 3) return;
        var target = KnownForeignStructures(id).Where(b => IsPort(b.Kind) && b.Complete &&
                Day - b.SeenDay <= Rules.Conflict.IntelligenceDays && KnowsNation(id, b.Nation) &&
                (nation.FailedRaidSite != b.Id || Day >= nation.NextRaidDay + 36) &&
                RaidMandate(id, b.Nation, b.Id) && !SameShore(yard.Position, b.Position) &&
                (!HasDiplomacy || !Demilitarised(id, b.Position)))
            .OrderBy(b => b.Position.DistanceTo(origin)).ThenBy(b => b.Id).FirstOrDefault(b =>
                _people.Around(b.Position, 22).Count(p => p.Nation == b.Nation && p.Unit is not null &&
                    p.Health > 0 && p.Embarked == 0 && CanSeeCitizen(id, p) && p.Position.DistanceTo(b.Position) <= 22) < size &&
                RaidRoute(id, origin, b) is not null);
        if (target is null) return;
        var ship = State.Vessels.Values.FirstOrDefault(v => v.Nation == id && v.Kind == VesselKind.TroopTransport &&
            v.Health > 0 && !v.ReservedForPassage && v.Repair is null);
        if (ship is null)
        {
            var cost = Rules.Vessels[VesselKind.TroopTransport].Cost;
            if (yard.VesselWork is null && nation.Amount(Resource.Gold) - cost.GetValueOrDefault(Resource.Gold) >= Rules.Conflict.GoldReserve &&
                nation.Amount(Resource.Wood) - cost.GetValueOrDefault(Resource.Wood) >= 40)
                PrepareHull(nation, yard, VesselKind.TroopTransport);
            return;
        }
        if (ship.Health < .65f * Rules.Vessels[ship.Kind].Health || !HasCrew(ship) || ship.Moving ||
            ship.Commerce is not null || ship.Passengers.Length > 0 || ship.Hold.Any(x => x > 0)) return;
        if (Docked(ship, yard.Id) is null) { RouteToHarbour(ship, yard.Id, true); return; }
        var party = troops.Take(size).Select(p => p.Id).ToArray();
        if (Command(id, party, Order.Move, BuildingEntrance(yard), Formation.Line) != size) return;
        nation.Raid = new CoastalRaid { Ship = ship.Id, Escort = escort.Id, Origin = yard.Id, Troops = party,
            Enemy = target.Nation, Target = target.Id, Since = Day };
        nation.PlanningNote = $"Muster {size} soldiers for a coastal raid on port #{target.Id}";
        Record(HistoricalEventKind.Voyage, id, ship.Id, Rules.Vessels[ship.Kind].Name, yard.Position,
            nation.PlanningNote, target.Id, size);
    }

    // A trading berth behind a headland may hide the shore. Only use the
    // remembered target position and charted alternative anchorages. The
    // assault still requires a current sighting on arrival.
    private List<Point>? RaidRoute(int nation, Point start, KnownStructure target, bool diverted = false)
    {
        if (Berth(target.Position) is not Point berth) return null;
        bool InSight(Point water) => _recon is null || _recon.HarbourSightline(water, target.Position);
        if (!diverted && InSight(berth) && ConvoyRoute(nation, start, berth) is { Count: > 0 } direct) return direct;
        Point offset = berth - target.Position;
        float bearing = MathF.Atan2(offset.Y, offset.X);
        var passage = SafePassage(nation);
        int attempts = 0;
        for (int turn = 0; turn <= 12; turn++)
        {
            float angle = bearing + (turn % 2 == 0 ? 1 : -1) * ((turn + 1) / 2) * .28f;
            for (int radius = 12; radius <= 16; radius += 2)
            {
                Point option = target.Position + Point.Polar(angle, radius);
                if (start.DistanceTo(option) < 1 || !Water.Open(option) ||
                    VisibilityAt(nation, option) == Sight.Unexplored || !InSight(option) ||
                    passage is not null && !passage(option, option)) continue;
                if (++attempts > 4) return null;
                var route = Water.Route(start, option, passage);
                if (route.Count > 0) return route;
            }
        }
        return null;
    }

    private bool ApproachRaidPort(Vessel ship, KnownStructure target, bool diverted)
    {
        if (RaidRoute(ship.Nation, ship.Position, target, diverted) is not { } route) return false;
        ship.Path = route;
        ship.Waypoint = 0;
        return true;
    }

    // A strategic review can be four seconds away. Check for casualties
    // each second during an assault so a squad can still get out together.
    private void ReviewBeachCasualties()
    {
        if (State.Vessels.Count == 0) return;
        foreach (var nation in State.Nations)
        {
            if (!nation.Computer || nation.Raid is not { Stage: RaidStage.Assault } raid) continue;
            foreach (int id in raid.Troops)
            {
                if (State.Citizens.TryGetValue(id, out var soldier) && soldier.Nation == nation.Id &&
                    soldier.Unit is UnitKind unit && soldier.Health > Rules.Units[unit].Health * .5f) continue;
                ReviewRaid(nation, raid, Population(nation.Id));
                break;
            }
        }
    }

    private void ReviewRaid(Nation nation, CoastalRaid raid, int population)
    {
        int id = nation.Id;
        var ship = State.Vessels.GetValueOrDefault(raid.Ship);
        var guard = State.Vessels.GetValueOrDefault(raid.Escort);
        var troops = raid.Troops.Select(i => State.Citizens.GetValueOrDefault(i)).OfType<Citizen>()
            .Where(p => p.Health > 0 && p.Nation == id && p.Unit is not null && (p.Embarked == 0 || p.Embarked == raid.Ship)).ToArray();
        if (ship is null || ship.Health <= 0 || ship.Nation != id)
        {
            Finish("Transport lost during the coastal raid");
            return;
        }
        if (!HasCrew(ship))
        {
            var relief = troops.FirstOrDefault(p => p.Embarked == ship.Id);
            if (relief is null) { Finish("Transport disabled at sea"); return; }
            ship.Passengers = ship.Passengers.Where(i => i != relief.Id).ToArray();
            ship.Crew = [relief.Id];
            Return("A soldier took the helm after the crew was lost");
            return;
        }
        int elapsed = Day - raid.Since;
        if (raid.Stage == RaidStage.Returning)
        {
            if (ship.Moving) return;
            if (Docked(ship, ship.HomePort) is null) { RouteToHarbour(ship, raid.Origin, true); return; }
            raid.Returned += Disembark(id, ship.Id, ship.HomePort);
            if (ship.Passengers.Length > 0) return;
            foreach (var p in troops.Where(p => p.Embarked == 0 && SameShore(p.Position, nation.Capital))) EndFieldOrder(p);
            Finish($"Coastal raid ended. Soldiers returned to port · {raid.Returned}");
            return;
        }
        if (raid.Stage == RaidStage.Evacuation)
        {
            RecoverTroops(id, ship.Id, raid.Troops);
            var ashore = troops.Where(p => p.Embarked == 0).ToArray();
            if (ashore.Length == 0) { Return("Evacuation complete"); return; }
            if (elapsed >= 3) { Return($"Withdrawal under fire, {ashore.Length} cut off ashore"); return; }
            RecallSurvivors();
            return;
        }

        var target = KnownForeignStructure(id, raid.Target);
        bool danger = target is null || target.Nation != raid.Enemy || Day - target.SeenDay > Rules.Conflict.IntelligenceDays ||
            !RaidMandate(id, raid.Enemy, raid.Target) || guard is null || guard.Nation != id || !HasCrew(guard) ||
            guard.Health <= 0 || ship.Health < .45f * Rules.Vessels[ship.Kind].Health || nation.MealCoverage < .98f ||
            FoodDays(id, population) < 3 || FindEnemy(id, nation.Capital, 40, true) is not null ||
            troops.Length <= raid.Troops.Length / 2 || troops.Any(p => HasLocalInventories && FieldDays(p) < 1.5f);
        if (raid.Stage == RaidStage.Assault)
        {
            bool casualties = troops.Length < raid.Troops.Length ||
                troops.Any(p => p.Health <= Rules.Units[p.Unit!.Value].Health * .5f);
            if (!danger && !casualties && elapsed < 2 && troops.Any(p => p.Order == Order.Focus)) return;
            Change(RaidStage.Evacuation, casualties ? "Evacuating the wounded from the beach" : "Withdrawing to the transport");
            RecoverTroops(id, ship.Id, raid.Troops);
            RecallSurvivors();
            return;
        }
        if (danger || elapsed > Rules.Conflict.MaxSailingDays)
        {
            Return("Raid recalled after a change in conditions");
            return;
        }
        if (raid.Stage == RaidStage.Assembly)
        {
            if (Docked(ship, raid.Origin) is not { } yard || target is null)
            { Return("Departure port or landing unavailable"); return; }
            if (troops.Any(p => p.Position.DistanceTo(BuildingEntrance(yard)) > 7)) return;
            if (Embark(id, ship.Id, raid.Origin, raid.Troops) != troops.Length ||
                OrderEscort(id, raid.Escort, ship.Id) is not null || !ApproachRaidPort(ship, target, false))
            { Return("Could not safely launch the convoy"); return; }
            ship.AvoidPatrols = true;
            Change(RaidStage.Crossing, "Escorted raiding party sailed");
            return;
        }
        if (ship.Moving) return;
        if (target is not null && (ship.Position.DistanceTo(target.Position) > 17 ||
            VisibilityAt(id, target.Position) != Sight.Visible))
        {
            if (!raid.TriedAlternate && ReadyTransport(id, ship.Id, out _) && ApproachRaidPort(ship, target, true))
            {
                raid.TriedAlternate = true;
                nation.PlanningNote = "Approaching the harbour from charted water";
                Record(HistoricalEventKind.Voyage, id, ship.Id, "Coastal raid", ship.Position, nation.PlanningNote, raid.Target);
                return;
            }
            nation.FailedRaidSite = raid.Target;
            Return(ship.Position.DistanceTo(target.Position) > 17 ? "No safe route past the patrol" :
                "Lost sight of the enemy harbour");
            return;
        }
        if (TryLanding(id, ship.Id, raid.Target, raid) is string problem)
        {
            nation.FailedRaidSite = raid.Target;
            Return(problem);
            return;
        }
        if (ship.Moving) return; // The party is still aboard on the alternate approach.
        Change(RaidStage.Assault, "Attacking the enemy harbour");

        void RecallSurvivors()
        {
            foreach (var p in troops)
                if (p.Embarked == 0 && (p.Order != Order.Move || !p.Moving || p.OrderPoint != raid.Beach))
                    Command(id, [p.Id], Order.Move, raid.Beach, Formation.Column);
        }
        void Change(RaidStage stage, string reason)
        {
            raid.Stage = stage;
            raid.Since = Day;
            nation.PlanningNote = reason;
            Record(HistoricalEventKind.Voyage, id, raid.Ship, "Coastal raid", ship.Position, reason, raid.Target);
        }
        void Return(string reason)
        {
            Change(RaidStage.Returning, reason);
            if (Docked(ship, raid.Origin) is null) RouteToHarbour(ship, raid.Origin, true);
        }
        void Finish(string reason)
        {
            if (guard?.Nation == id && guard.Escort?.Ship == raid.Ship) StandDown(guard, true);
            nation.Raid = null;
            if (troops.Length <= raid.Troops.Length / 2) nation.FailedRaidSite = raid.Target;
            nation.NextRaidDay = Day + 18;
            nation.PlanningNote = reason;
            Record(HistoricalEventKind.Voyage, id, raid.Ship, "Coastal raid", ship?.Position ?? nation.Capital, reason, raid.Target);
        }
    }
}
