namespace Sovereign.Core;

// Only port IDs charted by the sending country are used in an offer.
// The household's private address remains in its residence reservation.
public sealed record FamilyCrossing(int Ship, int Origin, int Landing);
public sealed record FamilyBooking(int Origin, int Landing, int[] Group, bool Recalled = false)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int ReliefShip { get; init; }
}

public sealed partial class Simulation
{
    private bool EmptyTransport(Vessel ship, int nation, int seats) =>
        ship.Nation == nation && ship.Kind == VesselKind.TroopTransport &&
        Rules.Vessels[ship.Kind].Seats >= seats && ship.Health > 0 && ship.Ferry is null &&
        ship.Passage is null && !ship.Moving && ship.SeaOrders is null && !ship.Patrolling && ship.Escort is null &&
        ship.Commerce is null && !ExpeditionShip(ship) && State.Nations[nation].Raid?.Ship != ship.Id &&
        ship.Passengers.Length == 0 && ship.Hold.All(x => x <= .001f) &&
        LivingCrew(ship).Length >= Rules.Vessels[ship.Kind].Crew;

    private bool FamilyWalk(int nation, Citizen[] family, Building end, bool toQuay, Building? fromPort, Point[] threats,
        out List<Point>[] paths, out float longest)
    {
        paths = new List<Point>[family.Length];
        longest = 0;
        for (int i = 0; i < family.Length; i++)
        {
            var person = family[i];
            Point from = fromPort is null ? person.Position : Entrance(fromPort, person.Id);
            if (!SameShore(from, end.Position) || fromPort != null &&
                (!Terrain.Walkable(from) || BlocksMovement(nation, from))) return false;
            Point to = toQuay ? Entrance(end, person.Id) : HomePosition(end, person.Id);
            var path = TravelRoute(from, to, nation);
            if (path.Count == 0 || InDanger(from, path, threats)) return false;
            paths[i] = path;
            longest = Math.Max(longest, TravelCost(from, path));
        }
        return true;
    }

    private ShelterJourney? FamilyRoute(int nation, Citizen[] family, Building home, Point[] threats, bool sea,
        out float distance, out float meals)
    {
        distance = 0;
        meals = HasLocalInventories ? family.Length * RationCapacity : 0;
        if (FamilyWalk(nation, family, home, false, null, threats, out var foot, out distance))
            return new(family, home, foot);
        if (!sea || family.All(p => SameShore(p.Position, home.Position))) return null;
        var ships = State.Vessels.Values.Where(v => EmptyTransport(v, nation, family.Length)).OrderBy(v => v.Id).ToArray();
        if (ships.Length == 0) return null;
        var ports = State.Buildings.Values.Where(b => IsPort(b.Kind) && b.Complete && b.Health > 0).ToArray();
        ShelterJourney? best = null;
        foreach (var origin in ports.Where(p => p.Nation == nation))
        {
            if (!PassagePort(nation, nation, origin.Id, out _, out var berth) ||
                ships.FirstOrDefault(v => AtBerth(v, berth)) is not { } ship ||
                !FamilyWalk(nation, family, origin, true, null, threats, out var boarding, out float land)) continue;
            foreach (var port in ports.Where(p => p.Nation == home.Nation && p.Id != origin.Id))
            {
                if (!PassagePort(nation, home.Nation, port.Id, out _, out var end) ||
                    !FamilyWalk(nation, family, home, false, port, threats, out _, out float last)) continue;
                var voyage = ConvoyRoute(nation, ship.Position, end);
                if (voyage.Count == 0) continue;
                float metres = 0;
                Point prev = ship.Position;
                foreach (var point in voyage) { metres += prev.DistanceTo(point); prev = point; }
                float seconds = (land + last) / Rules.WalkingSpeed + metres / Rules.Vessels[ship.Kind].Speed;
                float total = seconds * Rules.WalkingSpeed;
                if (best != null && total >= distance) continue;
                float provisions = HasLocalInventories ?
                    family.Length * Rules.Meal * Math.Max(4, 1 + MathF.Ceiling(seconds / Rules.SecondsPerDay)) : 0;
                if (provisions > 0 && !CanPayNearby(nation, new() { [Resource.Food] = provisions }, family[0].Position)) continue;
                distance = total;
                meals = provisions;
                best = new(family, home, boarding, new(ship.Id, origin.Id, port.Id));
            }
        }
        return best;
    }

    // A depot may be close to both homes. Mirror SpendNear in pickup order,
    // reserving all provisions before judging the destination's food supply.
    private float ArrivalFood(int origin, Point start, Building home, float provisions)
    {
        if (!HasLocalInventories) return State.Nations[home.Nation].Amount(Resource.Food);
        Dictionary<int, float> packed = [];
        if (origin == home.Nation && provisions > 0)
        {
            foreach (var depot in StoresNear(origin, Resource.Food, start, LocalReach))
            {
                float draw = Math.Min(provisions, Math.Max(0, LocalStock(depot, Resource.Food) - ReservedAt(depot.Id, Resource.Food)));
                packed[depot.Id] = draw;
                if ((provisions -= draw) <= .001f) break;
            }
        }
        return StoresNear(home.Nation, Resource.Food, home.Position, LocalReach)
            .Sum(b => Math.Max(0, LocalStock(b, Resource.Food) - ReservedAt(b.Id, Resource.Food) - packed.GetValueOrDefault(b.Id)));
    }

    private void NoteCrossing(Vessel ship, string message)
    {
        Record(HistoricalEventKind.Voyage, ship.Nation, ship.Id, $"Transport #{ship.Id}", ship.Position, message,
            witnesses: [ship.Nation]);
        Tell(ship.Nation, $"Transport #{ship.Id} · {message}");
    }

    private Citizen[] BookedFamily(Vessel ship, FamilyBooking booking) => booking.Group
        .Select(id => State.Citizens.GetValueOrDefault(id)).OfType<Citizen>()
        .Where(c => c.Health > 0 && c.Nation == ship.Nation && c.Migration?.Transport == ship.Id).ToArray();

    private static void ReleaseBooking(Citizen[] family, bool cancel)
    {
        foreach (var person in family)
        {
            var move = person.Migration!;
            move.Transport = 0;
            if (cancel)
            {
                move.Destination = 0;
                move.AdmittedNation = null;
                move.Returning = false;
                move.Reason = "Displaced after an interrupted crossing";
            }
            person.Path.Clear();
            person.Waypoint = person.TrafficWait = person.RouteFailures = 0;
            person.NextAction = person.RetryRouteAt = 0;
            person.RouteDeferredAt = 0;
            person.Activity = Activity.Migrating;
        }
    }

    private void CancelBoarding(Vessel ship, string reason)
    {
        if (ship.Ferry is not { } booking) return;
        var family = BookedFamily(ship, booking);
        ship.Ferry = null;
        ReleaseBooking(family, true);
        NoteCrossing(ship, reason);
        if (family.FirstOrDefault() is { Migration: { } move } first &&
            State.Settlements.TryGetValue(move.FleeingTown, out var town))
            RedirectRefugees(first, move, town);
    }

    private bool FamilyAdmitted(Citizen[] family, out Building home)
    {
        home = null!;
        if (family.Length == 0 || family[0].Migration is not { } move ||
            !AvailableResidence(family[0], move, out var place) || Capacity(place) - Residents(place.Id) < family.Length) return false;
        home = place;
        return family.All(p => p.Migration!.Destination == place.Id && (p.Nation == place.Nation || ShelterOpen(p.Nation, place.Nation)));
    }

    private void ReachFamilyShip(Citizen person, ResidenceMove move)
    {
        if (!State.Vessels.TryGetValue(move.Transport, out var ship) || ship.Ferry is not { } booking ||
            !booking.Group.Contains(person.Id))
        {
            ReleaseBooking([person], true);
            return;
        }
        if (person.RouteFailures >= 3 || !State.Buildings.TryGetValue(booking.Origin, out var port))
        {
            CancelBoarding(ship, "The family cannot reach the harbour.");
            return;
        }
        Point door = Entrance(port, person.Id);
        if (person.Position.DistanceTo(door) > .84f)
        {
            if (!Travel(person, door)) person.NextAction = Time + 1;
        }
        else person.NextAction = Time + .5f;
    }

    private void ReviewPassageTransfers(int previous, HashSet<int> local, bool entireNation)
    {
        foreach (var ship in State.Vessels.Values)
        {
            if (ship.Ferry is not { } booking) continue;
            var family = BookedFamily(ship, booking);
            bool transferred = ship.Nation == previous && (entireNation || local.Contains(ship.HomePort));
            if (!transferred && !family.Any(p => local.Contains(p.Migration!.Destination))) continue;
            if (family.Any(p => p.Embarked == ship.Id))
                BeginFamilyRecall(ship, booking, family);
            else
                CancelBoarding(ship, "The crossing was cancelled after a change of government.");
        }
    }

    private void BeginFamilyRecall(Vessel ship, FamilyBooking booking, Citizen[] family)
    {
        ship.Path.Clear();
        ship.Waypoint = 0;
        ship.Ferry = booking with { Landing = 0, Recalled = true };
        foreach (var person in family)
        {
            var move = person.Migration!;
            move.Destination = 0;
            move.AdmittedNation = null;
            move.Returning = false;
            move.Reason = "Returning to a friendly port";
        }
        NoteCrossing(ship, "Passage cancelled. Seeking a safe home port for the family.");
    }

    public bool RecallFamily(int nation, int vessel)
    {
        if (!State.Vessels.TryGetValue(vessel, out var ship) || ship.Nation != nation ||
            ship.Ferry is not { Recalled: false } booking) return false;
        var family = BookedFamily(ship, booking);
        if (!family.Any(p => p.Embarked == ship.Id)) CancelBoarding(ship, "Boarding cancelled.");
        else BeginFamilyRecall(ship, booking, family);
        return true;
    }

    private void AdvanceFamilyShip(Vessel ship, FamilyBooking booking)
    {
        var family = BookedFamily(ship, booking);
        foreach (var person in family)
            if (person.Embarked == ship.Id) person.Position = ship.Position;
        if (Tick % Rules.TickRate != 0) return;
        if (family.Length == 0) { ship.Ferry = null; return; }
        int nation = ship.Nation;
        if (booking.ReliefShip != 0 || State.Nations[nation].Computer && !ship.Moving && ship.Passengers.Length > 0)
        {
            ReviewFamilyRelief(ship, booking, family);
            booking = ship.Ferry!;
        }
        bool admitted = FamilyAdmitted(family, out var home) && !booking.Recalled;
        if (family.All(p => p.Embarked == 0))
        {
            if (!admitted || family.Length != booking.Group.Length ||
                ship.Passengers.Length != 0 || LivingCrew(ship).Length < Rules.Vessels[ship.Kind].Crew ||
                !PassagePort(nation, nation, booking.Origin, out var port, out var quay) || !AtBerth(ship, quay) ||
                !PassagePort(nation, home.Nation, booking.Landing, out var landing, out var berth))
            {
                CancelBoarding(ship, "The crossing closed before boarding.");
                return;
            }
            if (family.Any(p => p.Position.DistanceTo(Entrance(port, p.Id)) > .84f)) return;
            if (!FamilyWalk(nation, family, home, false, landing, VisibleFronts(nation), out _, out _) ||
                !SetCourse(ship, berth, true))
            {
                CancelBoarding(ship, "The receiving road or sea lane is unsafe.");
                return;
            }
            ship.Passengers = family.Select(p => p.Id).ToArray();
            foreach (var person in family)
            {
                person.Path.Clear();
                person.Waypoint = 0;
                person.Embarked = ship.Id;
                person.Position = ship.Position;
                person.Activity = Activity.Resting;
            }
            NoteCrossing(ship, $"Household #{family[0].Household} boarded together.");
            return;
        }

        if (!HasCrew(ship))
        {
            var relief = RescueBoats(ship).FirstOrDefault(v => EmptyTransport(v, nation, family.Length));
            if (relief != null)
            {
                ship.Passengers = ship.Passengers.Except(booking.Group).ToArray();
                ship.Ferry = null;
                relief.Ferry = booking;
                relief.Passengers = [.. family.Select(p => p.Id)];
                foreach (var person in family)
                {
                    person.Migration!.Transport = person.Embarked = relief.Id;
                    person.Position = relief.Position;
                }
                NoteCrossing(relief, $"Took over for crewless transport #{ship.Id}. The household is together.");
                return;
            }
        }
        if (!admitted && !booking.Recalled)
        {
            BeginFamilyRecall(ship, booking, family);
            booking = ship.Ferry!;
        }
        if (TryFamilyLanding(ship, booking, family) || !HasCrew(ship)) return;
        if (!booking.Recalled)
        {
            // A temporary blockade at both ends is not a revocation of
            // passage. Keep the beds until a safe berth reopens. Captured
            // ports, lost housing and expired access still force a recall.
            if (PassagePort(nation, home.Nation, booking.Landing, out _, out var landingWater, allowBlockade: true) &&
                NavalBlockade(nation, landingWater) && !State.Buildings.Values.Any(port => port.Nation == nation &&
                    IsPort(port.Kind) && PassagePort(nation, nation, port.Id, out _, out _))) return;
            BeginFamilyRecall(ship, booking, family);
            TryFamilyLanding(ship, ship.Ferry!, family);
        }
    }

    private bool TryFamilyLanding(Vessel ship, FamilyBooking booking, Citizen[] family)
    {
        int nation = ship.Nation;
        Building? home = booking.Recalled ? null : State.Buildings[family[0].Migration!.Destination];
        int owner = home?.Nation ?? nation;
        int preferred = booking.Landing != 0 ? booking.Landing : booking.Origin;
        var ports = State.Buildings.Values.Where(b => b.Nation == owner && IsPort(b.Kind))
            .OrderByDescending(b => b.Id == preferred).ThenBy(b => b.Position.DistanceTo(ship.Position)).ThenBy(b => b.Id);
        foreach (var port in ports)
        {
            if (!PassagePort(nation, owner, port.Id, out _, out var berth)) continue;
            if (port.Id == booking.Landing && ship.Moving) return true;
            if (home is not null && !FamilyWalk(nation, family, home, false, port, VisibleFronts(nation), out _, out _)) continue;
            if (family.Any(p => !Terrain.Walkable(Entrance(port, p.Id)) || BlocksMovement(nation, Entrance(port, p.Id)))) continue;
            if (ship.Position.DistanceTo(berth) > 3.8f || !Water.Clear(ship.Position, berth))
            {
                if (!HasCrew(ship) || !SetCourse(ship, berth, true)) continue;
                ship.Ferry = booking with { Landing = port.Id };
                if (port.Id != preferred) NoteCrossing(ship, $"Diverted to port #{port.Id}.");
                return true;
            }
            ship.Path.Clear();
            ship.Waypoint = 0;
            ship.Ferry = null;
            ship.Passengers = ship.Passengers.Except(booking.Group).ToArray();
            ReleaseBooking(family, booking.Recalled);
            foreach (var person in family)
            {
                person.Embarked = 0;
                person.Position = person.Destination = Entrance(port, person.Id);
            }
            NoteCrossing(ship, $"Household #{family[0].Household} came ashore together at port #{port.Id}.");
            if (booking.Recalled && State.Settlements.TryGetValue(family[0].Migration!.FleeingTown, out var town))
                RedirectRefugees(family[0], family[0].Migration!, town);
            else
                foreach (var person in family)
                    if (person.Migration is not null) ContinueRelocation(person);
            return true;
        }
        ship.Path.Clear();
        ship.Waypoint = 0;
        return false;
    }
}
