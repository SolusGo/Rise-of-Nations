namespace Sovereign.Core;

public sealed record RallyOrder(Point Position, int Follow = 0, bool Disabled = false, bool Defend = false);

public sealed partial class Simulation
{
    public static bool CanRally(Building site) => site.Complete && site.Health > 0 &&
        (site.Kind == BuildingKind.Barracks || IsPort(site.Kind) || CanRallyWorkers(site));

    private static RallyOrder? StoredRally(Building site, UnitKind? kind) =>
        (kind.HasValue ? site.RallyOrders?.GetValueOrDefault((int)kind.Value) : null) ??
        site.RallyOrders?.GetValueOrDefault(-1) ??
        (site.Rally is Point point ? new RallyOrder(point) : null);

    public RallyOrder? RallyFor(Building site, UnitKind? kind = null)
    {
        var order = StoredRally(site, kind);
        if (order is not { Follow: > 0 }) return order;
        return FriendlyContact(site.Nation, order.Follow, out var person) ?
            order with { Position = person!.Position } : order with { Disabled = true };
    }

    private bool HostileCrossing(int nation, Point start, List<Point> route)
    {
        foreach (var end in route)
        {
            int steps = Math.Max(1, (int)MathF.Ceiling(start.DistanceTo(end) / 4));
            for (int i = 1; i <= steps; i++)
            {
                var p = Point.Lerp(start, end, (float)i / steps);
                if (VisibilityAt(nation, p) != Sight.Visible) continue;
                int owner = Borders.OwnerAt(p);
                if (owner >= 0 && MayFight(nation, owner)) return true;
            }
            start = end;
        }
        return false;
    }

    private string? RallyAccess(Building site, Point start, Point target)
    {
        int nation = site.Nation;
        if (IsPort(site.Kind))
        {
            if (!Water.Open(target)) return "Choose open water or a friendly port";
            var course = Water.Route(start, target);
            if (course.Count == 0) return "No sea route to this rally";
            if (State.Vessels.Values.Any(enemy => enemy.Nation != nation &&
                VisibilityAt(nation, enemy.Position) == Sight.Visible && course.Any(p => BlocksBerth(enemy,nation,p))))
                return "A visible blockade threatens this rally";
            return null;
        }
        if (!Terrain.Walkable(target) || BlocksMovement(nation, target)) return "Choose open land";
        if (HasDiplomacy && Demilitarised(nation, target)) return "Demilitarised rally position";
        if (!SameShore(start, target)) return CanRallyWorkers(site)
            ? "Workers need a rally point on this island" : "Recruits cannot cross to another island";
        var route = TravelRoute(start, target, nation);
        if (route.Count == 0) return "No route to the rally point";
        return HostileCrossing(nation, start, route) ? "Rally route crosses known hostile territory" : null;
    }

    public string? SetRallyPoint(int nation, int building, Point? point, int follow = 0, UnitKind? kind = null,
        bool disabled = false, bool defend = false)
    {
        if (!State.Buildings.TryGetValue(building, out var site) || site.Nation != nation || !CanRally(site))
            return "Choose a completed civic centre, barracks or port";
        if (CanRallyWorkers(site) && (kind != null || follow != 0 || defend))
            return "Free workers need a fixed point on land";
        if (IsPort(site.Kind) && (kind != null || follow != 0 || defend))
            return "Vessels rally to open water or a port";
        if (kind is UnitKind role && !Rules.Units.ContainsKey(role)) return "Unknown military role";
        int key = kind is null ? -1 : (int)kind.Value;
        if (point is null && follow == 0)
        {
            site.RallyOrders?.Remove(key);
            if (site.RallyOrders?.Count == 0) site.RallyOrders = null;
            if (kind is null) site.Rally = null;
            _workerRallies.Remove(site.Id);
            return null;
        }
        Point target = point ?? default;
        if (!float.IsFinite(target.Length)) return "Invalid rally position";
        if (follow > 0)
        {
            if (!FriendlyContact(nation, follow, out var contact)) return "Choose a friendly unit on land";
            target = contact!.Position;
        }
        else if (At(target) is { Complete: true, Health: > 0 } destination && destination.Nation == nation)
        {
            if (!IsPort(site.Kind)) target = BuildingEntrance(destination);
            else if (IsPort(destination.Kind) && Berth(destination.Position) is Point water) target = water;
        }
        var start = IsPort(site.Kind) ? Berth(site.Position) : BuildingEntrance(site);
        if (start == null) return "Port has no open berth";
        if (!disabled && RallyAccess(site, start.Value, target) is string error) return error;
        (site.RallyOrders ??= [])[key] = new(target, follow, disabled, defend);
        if (kind is null) site.Rally = target;
        if (CanRallyWorkers(site))
        {
            _workerRallies.Remove(site.Id);
            if (!disabled) _workerRallies.Add(site.Id);
        }
        return null;
    }

    private void PrepareDeployment(Building site, Citizen recruit)
    {
        if (site.Kind != BuildingKind.Barracks || RallyFor(site, recruit.Unit) is not { Disabled: false } rally) return;
        recruit.DeploymentRally = rally.Position;
        // A legacy rally only stored a fixed position. Keep the historical
        // deployment behaviour for those campaigns until the rally is edited.
        recruit.RallySource = site.RallyOrders is null ? 0 : site.Id;
    }

    private void CancelDeployment(Citizen soldier, string? reason = null)
    {
        soldier.RallySource = 0;
        soldier.DeploymentRally = null;
        soldier.AwaitingDeployment = UsesFieldRations(soldier) && !State.Nations[soldier.Nation].Computer &&
            soldier.JoiningCompany == 0 && soldier.Company == 0 && !soldier.ManualMilitaryOrder;
        if (reason is not null) Tell(soldier.Nation, $"Rally cancelled for {soldier.PersonalName}. {reason}");
    }

    private void DeployRecruit(Citizen soldier, Point legacy)
    {
        if (soldier.RallySource == 0)
        {
            if (UsesFieldRations(soldier) && soldier.Rations < Rules.Meal) SendRecruitToFood(soldier);
            else if (Command(soldier.Nation, [soldier.Id], Order.Move, legacy, Formation.Column) == 0)
                soldier.NextAction = Time + 4;
            return;
        }
        if (soldier.Company != 0 || soldier.JoiningCompany != 0 || soldier.ManualMilitaryOrder ||
            !State.Buildings.TryGetValue(soldier.RallySource, out var site) || site.Nation != soldier.Nation ||
            site.Kind != BuildingKind.Barracks || !CanRally(site) || RallyFor(site, soldier.Unit) is not { Disabled: false } rally)
        {
            CancelDeployment(soldier);
            return;
        }
        if (UsesFieldRations(soldier) && soldier.Rations < Rules.Meal)
        {
            SendRecruitToFood(soldier);
            return;
        }
        if (RallyAccess(site, soldier.Position, rally.Position) is string error)
        {
            CancelDeployment(soldier, error);
            return;
        }
        var tactic = rally.Follow != 0 ? Tactic.Follow : rally.Defend ? Tactic.Defend : Tactic.Move;
        var issued = TacticalOrder(soldier.Nation, [soldier.Id], tactic, rally.Position, new FormationPlan(),
            follow: rally.Follow, radius: tactic == Tactic.Follow ? 3 : 12);
        if (!issued[0].Accepted) CancelDeployment(soldier, issued[0].Error);
    }

    private void DeployVessel(Building port, Vessel ship)
    {
        if (RallyFor(port) is not { Disabled: false } rally) return;
        var reason = RallyAccess(port, ship.Position, rally.Position);
        if (reason != null || !Sail(port.Nation, ship.Id, rally.Position))
            Tell(port.Nation, $"Vessel #{ship.Id} cannot rally. {reason ?? "Check crew and berth"}");
    }

    private void RestoreTactics()
    {
        foreach (var site in State.Buildings.Values)
        {
            if (site.RallyOrders is not { } orders) continue;
            foreach (var (key, order) in orders.ToArray())
                if (!CanRally(site) || key != -1 && !Rules.Units.ContainsKey((UnitKind)key) ||
                    order == null || !float.IsFinite(order.Position.Length) ||
                    CanRallyWorkers(site) && (key != -1 || order.Follow != 0 || order.Defend) ||
                    order.Follow != 0 && !FriendlyContact(site.Nation, order.Follow, out _))
                {
                    orders.Remove(key);
                    if (key == -1) site.Rally = null;
                }
            if (orders.Count == 0) site.RallyOrders = null;
            if (CanRallyWorkers(site) && orders.GetValueOrDefault(-1) is { Disabled: false })
                _workerRallies.Add(site.Id);
        }
        foreach (var person in State.Citizens.Values)
        {
            if (person.WorkerRallySite != 0) CheckWorkerRally(person);
            if (person.RallySource != 0)
            {
                if (person.DeploymentRally is null) person.RallySource = 0;
                else if (!State.Buildings.TryGetValue(person.RallySource, out var barracks) ||
                    barracks.Nation != person.Nation || barracks.Kind != BuildingKind.Barracks || !CanRally(barracks)) CancelDeployment(person);
            }
            if (person.Tactics is not { } move) continue;
            if (person.Health <= 0 || person.Embarked != 0 || person.Unit == null && person.WorkOrder != WorkerOrder.Hold ||
                !Enum.IsDefined(move.Action) || move.Plan == null)
                person.Tactics = null;
            else if (move.Follow != 0 && (person.Id == move.Follow || !FriendlyContact(person.Nation, move.Follow, out _)))
                EndFieldOrder(person);
            else State.TacticalSequence = Math.Max(State.TacticalSequence, move.Group);
        }
    }
}
