namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed record BlockadePlan(Vessel Ship, KnownStructure Port, List<Point> Course, float Cost);

    private BlockadePlan? PlanBlockade(int nation, KnownStructure mine, float availableGold, float reserveDays)
    {
        var rules = Rules.Conflict;
        var ships = State.Vessels.Values.Where(ship => ship.Nation == nation && !ship.Moving && ship.Escort is null &&
                ship.DefendingPort == 0 && ship.Repair is null &&
                Rules.Vessels[ship.Kind].Damage > 0 && ship.Health >= .6f * Rules.Vessels[ship.Kind].Health &&
                HasCrew(ship) && ship.Passengers.Length == 0 && ship.Commerce is null && ship.Hold.All(load => load <= .001f) &&
                Docked(ship, ship.HomePort) is not null)
            .OrderByDescending(ship => ship.Health).ThenBy(ship => ship.Id).Take(2).ToArray();
        if (ships.Length == 0) return null;
        var ports = KnownForeignStructures(nation).Where(site => site.Nation == mine.Nation && IsPort(site.Kind) &&
                site.Complete && Day - site.SeenDay <= rules.IntelligenceDays &&
                site.Position.DistanceTo(mine.Position) <= rules.MineRange)
            .OrderBy(site => site.Position.DistanceTo(mine.Position)).ThenBy(site => site.Id).Take(3);
        BlockadePlan? best = null;
        foreach (var port in ports)
        {
            if (Berth(port.Position) is not Point berth) continue;
            float opposition = State.Vessels.Values.Where(other => other.Nation == port.Nation &&
                other.Position.DistanceTo(berth) < 42 && VisibilityAt(nation, other.Position) == Sight.Visible &&
                Rules.Vessels[other.Kind].Damage > 0).Sum(other => Math.Max(0, other.Health));
            foreach (var ship in ships)
            {
                if (ship.Health < opposition * rules.MarshalRatio) continue;
                var path = Water.Route(ship.Position, berth);
                if (path.Count == 0) continue;
                float distance = 0;
                Point here = ship.Position;
                foreach (var next in path) { distance += here.DistanceTo(next); here = next; }
                float days = distance / (Rules.Vessels[ship.Kind].Speed * Rules.SecondsPerDay);
                float cost = MathF.Ceiling((2 * days + DaysToHoldObjective) * rules.BlockadeDailyCost);
                if (days > rules.MaxSailingDays || reserveDays < 2 * days + DaysToHoldObjective ||
                    availableGold < cost || best is not null && best.Cost <= cost) continue;
                best = new BlockadePlan(ship, port, path, cost);
            }
        }
        return best;
    }

    private void LaunchBlockade(War war, BlockadePlan plan)
    {
        State.Nations[war.Declarer].Spend(Resource.Gold, plan.Cost);
        war.ObjectiveSite = plan.Port.Id;
        war.BlockadeShip = plan.Ship.Id;
        plan.Ship.Path = plan.Course;
        plan.Ship.Waypoint = 0;
        RecordDiplomacy(war.Declarer, war.Defender, war.Id,
            "A naval expedition sailed to blockade the supply port after iron negotiations failed.");
    }

    private void RecallBlockade(War war)
    {
        if (war.BlockadeShip == 0 || !State.Vessels.TryGetValue(war.BlockadeShip, out var ship) ||
            ship.Nation != war.Declarer || !State.Nations[ship.Nation].Computer) return;
        if (!HasCrew(ship)) return;
        var harbours = State.Buildings.Values.Where(port => port.Nation == ship.Nation && IsPort(port.Kind) &&
                port.Health > 0 && port.Complete).OrderByDescending(port => port.Id == ship.HomePort)
            .ThenBy(port => port.Position.DistanceTo(ship.Position)).ThenBy(port => port.Id);
        foreach (var port in harbours)
            if (Berth(port.Position) is Point berth &&
                (ship.Moving && ship.Path[^1] == berth || !ship.Moving && ship.Position == berth || SetCourse(ship, berth))) return;
        ship.Path.Clear();
        ship.Waypoint = 0;
    }

    private bool FleetUnfit(War war) => war.BlockadeShip != 0 &&
        (!State.Vessels.TryGetValue(war.BlockadeShip, out var ship) || ship.Nation != war.Declarer ||
            !HasCrew(ship) || ship.Health < .4f * Rules.Vessels[ship.Kind].Health ||
            State.Nations[war.Declarer].MealCoverage < .9f);
}
