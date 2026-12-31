namespace Sovereign.Core;

public sealed record FieldTarget(int Id, int Nation, bool Structure = false)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool UntilDelivery { get; init; }
}

public sealed partial class Simulation
{
    private bool ResolveFieldTarget(int nation, Order order, FieldTarget? contact, out Citizen? person, out Building? site)
    {
        person = null;
        site = null;
        if (order is not (Order.Escort or Order.Focus)) return contact is null;
        if (contact is null || nation < 0 || nation >= State.Nations.Count) return false;
        if (contact.Structure)
        {
            if (order != Order.Focus || !State.Buildings.TryGetValue(contact.Id, out var candidate) ||
                candidate.Health <= 0 || candidate.Nation != contact.Nation || !CanSeeBuilding(nation, candidate) ||
                !MayFight(nation, candidate.Nation) || HasDiplomacy && Demilitarised(nation, candidate.Position)) return false;
            site = candidate;
            return true;
        }
        if (!State.Citizens.TryGetValue(contact.Id, out var citizen) || citizen.Health <= 0 ||
            contact.UntilDelivery && !GuardedCargo(citizen) ||
            citizen.Field is {Captor:>=0} || citizen.Embarked != 0 || citizen.Nation != contact.Nation || !CanSeeCitizen(nation, citizen) ||
            HasDiplomacy && Demilitarised(nation, citizen.Position)) return false;
        if (order == Order.Escort ? citizen.Nation != nation : !MayFight(nation, citizen.Nation))
            return false;
        person = citizen;
        return true;
    }

    private bool ResolveDestination(int nation, Order order, FieldTarget? contact, ref Point point)
    {
        if (!ResolveFieldTarget(nation, order, contact, out var person, out var site)) return false;
        if (person is not null) point = person.Position;
        if (site is not null) point = site.Position;
        return true;
    }

    private static void EndFieldOrder(Citizen unit)
    {
        unit.Tactics = null;
        unit.Objective = null;
        unit.Order = Order.Hold;
        unit.OrderPoint = unit.Position;
        unit.Path.Clear();
        unit.Waypoint = 0;
        unit.RouteDeferredAt = 0;
        unit.Activity = Activity.Guarding;
    }

    private void KeepEscortDistance(Citizen guard, Citizen worker)
    {
        float gap = guard.Position.DistanceTo(worker.Position);
        if (gap <= 3.2f)
        {
            if (guard.Moving)
            {
                guard.Path.Clear();
                guard.Waypoint = 0;
            }
            guard.OrderPoint = guard.Position;
            return;
        }
        if (guard.Moving && guard.OrderPoint.DistanceTo(worker.Position) < 4) return;
        // Stagger pursuit and aim beside the carrier so the escort never reserves its doorway.
        if (guard.Moving && (Tick + guard.Id / 2) % Rules.TickRate >= Math.Max(1, Rules.TickRate / 2)) return;
        var near = worker.Position + Point.Polar(guard.Id * 2.399963f, 1.9f);
        var goal = AccessiblePoint(guard.Nation, near, 3, guard.Position);
        guard.OrderPoint = goal;
        Travel(guard, goal);
    }
}
