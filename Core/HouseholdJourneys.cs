namespace Sovereign.Core;

public sealed record HouseholdJourney(int Household, int[] Travellers, int Day, string Reason, string Destination,
    string Stage, int Beds, float? MinimumDays, int Ship, Point Position, string? Problem, string Advice);

public sealed partial class Simulation
{
    // Only show our own travellers. A host sees anonymous holds in Housing.
    // In particular do not resolve a foreign destination to a street or depot.
    public HouseholdJourney[] HouseholdJourneys(int nation)
    {
        if (!State.World.LivingPopulation || nation < 0 || nation >= State.Nations.Count) return [];
        List<HouseholdJourney> reports = [];
        var parties = State.Citizens.Values.Where(p => p.Nation == nation && p.Health > 0 && p.Migration != null)
            .GroupBy(p => (p.Household, Single: p.Household > 0 ? 0 : p.Id, p.Migration!.BeganDay,
                p.Migration.Destination, p.Migration.FleeingTown, p.Migration.Transport, p.Migration.Weather));
        foreach (var group in parties)
        {
            var family = group.OrderBy(p => p.Id).ToArray();
            var first = family[0];
            var move = first.Migration!;
            var ship = State.Vessels.GetValueOrDefault(move.Transport);
            var afloat = family.FirstOrDefault(p => p.Embarked != 0);
            var train = afloat is null ? null : State.Trains.GetValueOrDefault(afloat.Embarked);
            var rescue = afloat is null || train != null ? null : State.Vessels.GetValueOrDefault(afloat.Embarked);
            Point focus = rescue?.Position ?? (train != null ? TrainLocation(train) : first.Position);
            bool recalled = ship?.Ferry?.Recalled == true;
            bool booked = move.Destination > 0 && State.Buildings.TryGetValue(move.Destination, out var place) &&
                place.Health > 0 && place.Complete && place.Nation == (move.AdmittedNation ?? nation);
            string destination = !booked ? "Seeking shelter" :
                move.AdmittedNation is int host && host != nation ? $"Hosted by {State.Nations[host].Name}" :
                $"{SettlementOf(State.Buildings[move.Destination])?.Name ?? "Domestic shelter"} · Home #{move.Destination}";
            string stage = train != null ? $"Rail · train #{train.Id}" : ship?.Ferry is { } crossing ?
                afloat == null ? $"Boarding at port #{crossing.Origin}" : recalled ? "Returning to port" :
                $"Crossing to port #{crossing.Landing}" : rescue is not null ? $"Rescued by ship #{rescue.Id}" : "On foot";
            float? days = move.UsesProvisions ? family.Min(p => p.Rations) / Rules.Meal : null;
            string? issue = null;
            string advice = "The household will settle once everyone arrives.";
            if (rescue != null && !HasCrew(rescue))
            {
                issue = "Crew lost";
                advice = "Bring a fully crewed, empty troop transport within 6 m and stop alongside.";
            }
            else if (rescue != null && ship == null)
            {
                issue = "Survivors aboard";
                advice = "Bring the rescue ship to a friendly port to put the survivors ashore.";
            }
            else if (rescue != null && !rescue.Moving)
            {
                issue = "Waiting offshore";
                advice = "A safe berth is needed. Stop a cargo ship with food within 6 m to refill packs or keep this household supplied.";
            }
            else if (!booked && !recalled)
            {
                issue = "No beds reserved";
                advice = "Supply a safe town and provide enough beds together. A displaced family automatically checks again.";
                if (afloat == null) stage = "Waiting on land";
            }
            else if (family.Any(p => p.RouteFailures > 0))
            {
                issue = "Road blocked";
                advice = "Check the road, gates and civilian passage. The family will retry.";
            }
            else if (days is < 1)
            {
                issue = "Less than one meal";
                advice = rescue == null ? "Move food to a reachable depot. Travellers draw shortfalls at mealtime." :
                    "Bring a cargo ship with food within 6 m to replenish provisions.";
            }
            reports.Add(new(first.Household, [.. family.Select(p => p.Id)], move.BeganDay, move.Reason,
                destination, stage, booked ? family.Length : 0, days, ship?.Id ?? rescue?.Id ?? 0,
                focus, issue, advice));
        }
        return reports.OrderByDescending(r => r.Problem != null).ThenBy(r => r.MinimumDays ?? float.MaxValue)
            .ThenBy(r => r.Day).ThenBy(r => r.Travellers[0]).ToArray();
    }

    public readonly record struct ReliefTransfer(int Source, float Quantity);

    // Seaborne provisions have already left the national ledger when the
    // cargo ship was loaded. Never divert contracted goods, scouts or escorts.
    private bool CanSupplyFamily(Vessel ship, Vessel v) =>
        v.Nation == ship.Nation && v.Kind == VesselKind.CargoShip && v.Health > 0 && HasCrew(v) &&
        !v.Moving && !v.Patrolling && v.Escort == null && v.Commerce == null && !ExpeditionShip(v) &&
        !v.ReservedForPassage && v.Passengers.Length == 0 && v.Hold[(int)Resource.Food] > .001f &&
        v.Position.DistanceTo(ship.Position) <= 6 && Water.Clear(v.Position, ship.Position);

    // A standing order is limited to one stationary pair. It never reserves
    // cargo or diverts a ship which has been ordered to do something else.
    public bool SetFamilyRelief(int nation, int transport, int source)
    {
        if (!HasLocalInventories || !State.Vessels.TryGetValue(transport, out var ship) ||
            ship.Nation != nation || ship.Health <= 0 || ship.Ferry is not { } booking) return false;
        if (source != 0 && (ship.Moving || ship.Passengers.Length == 0 ||
            !State.Vessels.TryGetValue(source, out var donor) || !CanSupplyFamily(ship, donor))) return false;
        ship.Ferry = booking with { ReliefShip = source };
        return true;
    }

    private void ReviewFamilyRelief(Vessel ship, FamilyBooking booking, Citizen[] family)
    {
        if (!HasLocalInventories) return;
        var nation = State.Nations[ship.Nation];
        if (booking.ReliefShip != 0 && (ship.Moving || !State.Vessels.TryGetValue(booking.ReliefShip, out var donor) ||
            !CanSupplyFamily(ship, donor)))
        {
            ship.Ferry = booking with { ReliefShip = 0 };
            return;
        }
        if (nation.Administration.Paused || !family.Any(p => p.Embarked == ship.Id && p.Rations < 2 * Rules.Meal)) return;
        var offer = FamilyRelief(ship.Nation, ship.Id);
        if (offer.Source != 0) RefillFamily(ship.Nation, ship.Id, offer);
    }

    public int FamilySupplyShip(int nation, int transport)
    {
        if (!HasLocalInventories || !State.Vessels.TryGetValue(transport, out var ship) || ship.Moving ||
            ship.Nation != nation || ship.Health <= 0 || ship.Ferry is null || ship.Passengers.Length == 0) return 0;
        return State.Vessels.Values.Where(v => CanSupplyFamily(ship, v))
            .OrderByDescending(v => v.Hold[(int)Resource.Food]).ThenBy(v => v.Id).Select(v => v.Id).FirstOrDefault();
    }

    public ReliefTransfer FamilyRelief(int nation, int transport)
    {
        if (!HasLocalInventories || !State.Vessels.TryGetValue(transport, out var ship) ||
            ship.Nation != nation || ship.Health <= 0 || ship.Ferry is not { } crossing) return default;
        float need = BookedFamily(ship, crossing).Where(c => c.Embarked == ship.Id && c.Migration!.UsesProvisions)
            .Sum(c => Math.Max(0, RationCapacity - c.Rations));
        if (need <= .001f) return default;
        var donor = State.Vessels.Values.Where(v => (crossing.ReliefShip == 0 || v.Id == crossing.ReliefShip) &&
            CanSupplyFamily(ship, v))
            .OrderByDescending(v => Math.Min(need, v.Hold[(int)Resource.Food]))
            .ThenBy(v => v.Position.DistanceTo(ship.Position)).ThenBy(v => v.Id).FirstOrDefault();
        return donor == null ? default : new(donor.Id, Math.Min(need, donor.Hold[(int)Resource.Food]));
    }

    public bool RefillFamily(int nation, int transport, ReliefTransfer approval)
    {
        if (approval.Source == 0 || approval != FamilyRelief(nation, transport)) return false;
        var ship = State.Vessels[transport];
        var donor = State.Vessels[approval.Source];
        float left = approval.Quantity;
        // Top up the smallest packs first, sharing every partial round.
        var people = BookedFamily(ship, ship.Ferry!).Where(c => c.Embarked == ship.Id &&
            c.Migration!.UsesProvisions && c.Rations < RationCapacity).OrderBy(c => c.Rations).ThenBy(c => c.Id).ToArray();
        for (int i = 0; i < people.Length && left > 0; i++)
        {
            float target = i + 1 < people.Length ? people[i + 1].Rations : RationCapacity;
            float batch = Math.Min(left, (i + 1) * (target - people[i].Rations));
            if (batch <= 0) continue;
            for (int j = 0; j <= i; j++) people[j].Rations += batch / (i + 1);
            left -= batch;
        }
        float moved = approval.Quantity - left;
        if (moved <= 0) return false;
        UnpackFood(null, donor.CargoLots, moved);
        donor.Hold[(int)Resource.Food] -= moved;
        NoteCrossing(ship, $"Received {moved:0.##} food from cargo ship #{donor.Id} for the household.");
        return true;
    }
}
