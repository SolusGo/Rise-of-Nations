namespace Sovereign.Core;

public sealed class ResidenceMove
{
    public int FormerHome { get; set; }
    public int Destination { get; set; }
    public int BeganDay { get; set; }
    public string Reason { get; set; } = "";
    public int? AdmittedNation { get; set; }
    public bool UsesProvisions { get; set; }
}

public sealed partial class Simulation
{
    // Reservations include travellers from other nations. Keep this snapshot
    // local to one decision so cancellation, rerouting and death need no cache
    // invalidation. A batch placing several people adds each successful move.
    private Dictionary<int, int> ReservedBedsByHome()
    {
        var beds = new Dictionary<int, int>();
        if (HasLocalInventories || State.World.Seasons)
            foreach (var migrant in State.Citizens.Values)
                if (migrant.Health > 0 && migrant.Migration is { } move)
                    beds[move.Destination] = beds.GetValueOrDefault(move.Destination) + 1;
        return beds;
    }

    private Building? FindResidence(Citizen resident, Point prefer, int skip)
    {
        var reserved = ReservedBedsByHome();
        foreach (var home in State.Buildings.Values.Where(b => b.Id != skip && b.Nation == resident.Nation && b.Complete &&
                b.Health > 0 && Capacity(b) > Residents(b.Id) + reserved.GetValueOrDefault(b.Id))
            .OrderBy(b => b.Position.DistanceTo(prefer) - (SettlementOf(b)?.Loyalty ?? 65) * .06f).ThenBy(b => b.Id))
            if (TravelRoute(resident.Position, HomePosition(home, resident.Id), resident.Nation).Count > 0)
                return home;
        return null;
    }

    private bool BeginRelocation(Citizen person, string reason, Building? destination = null)
    {
        if (person.Migration is not null || person.Unit is not null || person.Reserved || person.Embarked != 0 || !person.Adult ||
            person.Cargo > .001f || person.Id == State.Nations[person.Nation].Leader?.Citizen)
            return false;
        var home = destination ?? FindResidence(person, person.Position, person.Home);
        if (home is null) return false;
        Point entry = HomePosition(home, person.Id);
        var route = TravelRoute(person.Position, entry, person.Nation);
        if (route.Count == 0) return false;
        int former = person.Home;
        Release(person);
        person.WorkOrder = WorkerOrder.Automatic;
        person.GatherTarget = null;
        person.Home = 0;
        person.Migration = new ResidenceMove { FormerHome = former, Destination = home.Id, BeganDay = Day, Reason = reason };
        _residents[former] = Math.Max(0, Residents(former) - 1);
        FollowRoute(person, entry, route);
        person.Activity = Activity.Migrating;
        return true;
    }

    private void ContinueRelocation(Citizen person)
    {
        var moving = person.Migration!;
        int origin = person.Nation;
        if (moving.AdmittedNation is int receiving && (MayFight(origin, receiving) ||
            !LiveTreaties(origin, receiving, TreatyKind.MilitaryAccess).Any(treaty => treaty.Proposer == origin)))
        {
            moving.AdmittedNation = null;
            moving.Destination = moving.FormerHome;
        }
        if (!State.Buildings.TryGetValue(moving.Destination, out var home) || home.Nation != (moving.AdmittedNation ?? origin) ||
            home.Health <= 0 || Capacity(home) <= Residents(home.Id) || person.RouteFailures >= 3)
        {
            moving.AdmittedNation = null;
            var replacement = FindResidence(person, person.Position, moving.Destination);
            if (replacement is null)
            {
                moving.Destination = 0;
                person.NextAction = Time + Rules.SecondsPerDay * .5f;
                person.Activity = Activity.Idle;
                return;
            }
            moving.Destination = replacement.Id;
            person.RetryRouteAt = 0;
            person.RouteFailures = 0;
            home = replacement;
        }
        Point at = HomePosition(home, person.Id);
        if (person.Position.DistanceTo(at) > .8f)
        {
            if (!Travel(person, at)) person.NextAction = Time + 2;
            return;
        }
        if (moving.AdmittedNation.HasValue) person.Nation = home.Nation;
        person.Home = home.Id;
        person.Migration = null;
        person.Activity = Activity.Resting;
        person.RestedDay = Day;
        _residents[home.Id] = Residents(home.Id) + 1;
        if (moving.UsesProvisions && person.Rations > 0)
        {
            person.Cargo = person.Rations;
            person.CargoKind = Resource.Food;
            person.CargoAlreadyCounted = true;
            person.Rations = 0;
        }
        Record(HistoricalEventKind.Relocation, person.Nation, person.Id, person.PersonalName, person.Position,
            moving.Reason, home.Id, moving.FormerHome,
            witnesses: person.Nation != origin ? [origin, person.Nation] : null);
        if (moving.Reason == "Overcrowding")
            Tell(person.Nation, $"{person.PersonalName} found a new home after overcrowding.");
    }
}
