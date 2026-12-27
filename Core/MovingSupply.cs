namespace Sovereign.Core;

public sealed record IncomingRations(int Carrier, float Food, float Seconds, bool BeforeNextMeal);

public sealed partial class Simulation
{
    private void ResumeCompanyDeliveries(int nation)
    {
        foreach (var worker in State.Citizens.Values)
        {
            if (worker.Nation != nation || worker.PausedDelivery is not { } run) continue;
            worker.PausedDelivery = null;
            if (State.Nations[nation].Administration is { Supply: false } or { Paused: true } ||
                !CanOrder(worker, nation) || worker.WorkOrder != WorkerOrder.Automatic || worker.Workplace != 0 ||
                worker.Resupply != null || worker.Migration != null || worker.Freight != null || worker.Supply != null ||
                worker.PendingTasks is { Count: > 0 } || worker.AgentMission != 0 || worker.StrikeUntilDay > Day ||
                worker.CargoKind != Resource.Food || worker.Cargo <= 0 || !worker.CargoAlreadyCounted ||
                ActiveCompany(nation, run.Company) is not { AutoResupply: true } company ||
                !FieldMembers(company).Any() || State.Citizens.Values.Count(p => p.Nation == nation && p.Health > 0 &&
                    p.Resupply is { Automatic: true } task && task.Company == company.Id) >= company.CarrierLimit) continue;
            bool cart = worker.CartInUse;
            Release(worker);
            worker.CartInUse = cart;
            worker.Storehouse = 0;
            worker.WorkOrder = WorkerOrder.Resupply;
            worker.Resupply = run;
            worker.Activity = Activity.Hauling;
            CarryRations(worker, run);
        }
    }

    private bool RedirectMovingSupply(Citizen worker, Company company, FiringZone[] threats)
    {
        var recipients = FieldMembers(company).Where(p => p.Nation == worker.Nation && p.Rations < RationCapacity - .1f)
            .OrderBy(FieldDays).ThenBy(p => p.Position.DistanceTo(worker.Position)).ThenBy(p => p.Id).ToArray();
        if (recipients.Length == 0) return false;
        // Don't interrupt the last steps to a hungrier soldier just
        // because a better supplied neighbour could use a top-up.
        var first = recipients[0];
        if (first.Position.DistanceTo(worker.Position) <= 3 &&
            Navigation.Clear(worker.Position, first.Position, TravelBarrier(worker.Nation)))
        {
            // A column may march right past its own delivery.
            FollowRoute(worker, worker.Position, []);
            worker.NextAction = 0;
            return true;
        }
        if (recipients.Any(p => p.Position.DistanceTo(worker.Destination) <= 6)) return false;
        foreach (var soldier in recipients)
        {
            var goal = AccessiblePoint(worker.Nation, soldier.Position, 2.5f, worker.Position);
            var route = CarrierPath(worker.Nation, worker.Position, goal, threats, out bool exposed, out bool detour);
            if (route.Count == 0) continue;
            FollowRoute(worker, goal, route);
            if (exposed || detour) NoteCarrierRisk(worker, company, exposed);
            return true;
        }
        return false;
    }

    public IncomingRations? NextRations(int viewer, int companyId)
    {
        if (!HasLocalInventories || ActiveCompany(viewer, companyId) is not Company company) return null;
        float untilMeal = Rules.SecondsPerDay - Time % Rules.SecondsPerDay;
        IncomingRations? next = null;
        foreach (var worker in State.Citizens.Values)
        {
            if (worker.Nation != viewer || worker.Resupply?.Company != companyId || !CarriesConvoyFood(worker)) continue;
            var end = worker.Moving ? worker.Destination : worker.Position;
            if (!FieldMembers(company).Any(p => p.Position.DistanceTo(end) <= 3 &&
                Navigation.Clear(end, p.Position, TravelBarrier(viewer)))) continue;
            float seconds = 0;
            Point from = worker.Position;
            for (int i = worker.Waypoint; i < worker.Path.Count; i++)
            {
                Point to = worker.Path[i];
                float length = from.DistanceTo(to);
                int steps = Math.Max(1, (int)MathF.Ceiling(length / .44f));
                for (int j = 0; j < steps; j++)
                {
                    float road = Paving.SpeedAt(Point.Lerp(from, to, (j + .5f) / steps));
                    seconds += length / steps / Rules.WalkingSpeed / (worker.CartInUse ? TeamSpeed(road) : road);
                }
                from = to;
            }
            seconds = Math.Max(seconds, worker.NextAction - Time);
            if (next == null || seconds < next.Seconds)
                next = new(worker.Id, worker.Cargo, seconds, seconds < untilMeal);
        }
        return next;
    }
}
