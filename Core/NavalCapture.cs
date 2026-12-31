namespace Sovereign.Core;

public sealed partial class Simulation
{
    public bool SetBoarding(int nation, int id, bool enabled)
    {
        if (!State.Vessels.TryGetValue(id, out var ship) || ship.Nation != nation ||
            ship.Kind != VesselKind.Warship || ship.Health <= 0) return false;
        ship.TakePrizes = enabled;
        return true;
    }

    public int StaffFromPassengers(int nation, int id)
    {
        if (!State.Vessels.TryGetValue(id, out var ship) || ship.Nation != nation || ship.Health <= 0 ||
            ship.ReservedForPassage || ExpeditionShip(ship)) return 0;
        int needed = Rules.Vessels[ship.Kind].Crew - LivingCrew(ship).Length;
        if (needed <= 0) return 0;
        int heir = PresumptiveHeir(nation)?.Id ?? 0;
        var volunteers = ship.Passengers.Distinct().Where(p => State.Citizens.TryGetValue(p, out var c) &&
            c.Nation == nation && c.Embarked == id && c.Health > 0 && c.Adult && c.Age < Rules.RetirementAge &&
            c.Unit is null && c.RescuedFrom == 0 && !c.Reserved && State.Nations[nation].Leader?.Citizen != p && p != heir)
            .Take(needed).ToArray();
        if (volunteers.Length == 0) return 0;
        ship.Passengers = ship.Passengers.Except(volunteers).ToArray();
        ship.Crew = [.. ship.Crew, .. volunteers];
        Record(HistoricalEventKind.Voyage, nation, id, Rules.Vessels[ship.Kind].Name, ship.Position,
            $"{volunteers.Length} civilian passengers joined the crew", value: volunteers.Length);
        return volunteers.Length;
    }

    // Called only after checking hostility, range, clear water and escort interception.
    private bool TryTakePrize(Vessel attacker, Vessel target)
    {
        if (attacker.Kind != VesselKind.Warship || target.Kind != VesselKind.CargoShip ||
            !(attacker.TakePrizes || State.Nations[attacker.Nation].Computer) ||
            target.Health > Rules.Vessels[target.Kind].Health * .5f || target.Passengers.Length != 0 ||
            attacker.Position.DistanceTo(target.Position) > 5 || VisibilityAt(attacker.Nation, target.Position) != Sight.Visible)
            return false;

        int required = Rules.Vessels[target.Kind].Crew;
        int minimumWatch = Math.Max(1, (Rules.Vessels[attacker.Kind].Crew + 1) / 2);
        var sailors = LivingCrew(attacker);
        if (sailors.Length < required + minimumWatch) return false;
        var displaced = LivingCrew(target);
        int owner = target.Nation;
        Building? dock = null;
        Vessel? boat = null;
        if (displaced.Length > 0)
        {
            // Even at a blockaded berth the crew may escape onto its own quay.
            // At sea a real friendly vessel must have space for everyone.
            dock = State.Buildings.Values.Where(b => b.Nation == owner && b.Complete && b.Health > 0 &&
                    IsPort(b.Kind) && b.Position.DistanceTo(target.Position) < 18)
                .OrderBy(b => b.Position.DistanceTo(target.Position)).ThenBy(b => b.Id)
                .FirstOrDefault(b => Berth(b.Position) is Point water && target.Position.DistanceTo(water) <= 3.8f &&
                    Water.Clear(target.Position, water) && displaced.All(c => Terrain.Walkable(Entrance(b, c.Id)) &&
                        !BlocksMovement(owner, Entrance(b, c.Id))));
            if (dock is null)
            {
                boat = RescueBoats(target).FirstOrDefault(v =>
                    Rules.Vessels[v.Kind].Seats - v.Passengers.Length >= displaced.Length);
                if (boat is null) return false;
            }
        }

        // Commit only after validating both crews. No free recruits, conversion or shore stock.
        foreach (var person in displaced)
        {
            if (boat is not null) RescueAboard(target, boat, person);
            else
            {
                person.Embarked = 0;
                person.Position = Entrance(dock!, person.Id);
                person.Activity = Activity.Idle;
            }
        }
        target.Crew = sailors.TakeLast(required).Select(c => c.Id).ToArray();
        attacker.Crew = attacker.Crew.Except(target.Crew).ToArray();
        foreach (int id in target.Crew)
        {
            State.Citizens[id].Embarked = target.Id;
            State.Citizens[id].Position = target.Position;
        }
        ReleaseEscorts(target);
        if(HasAges&&HasService(State.Nations[attacker.Nation],"prize-charts"))
            Inspire(attacker.Nation,"Prize chart from ship "+target.Id,.22f,"star-charts","bluewater-ships","dry-docks","steamships","maritime-search");
        ResetSeaQueue(target);
        target.Nation = attacker.Nation;
        target.HomePort = attacker.HomePort;
        target.AvoidPatrols = true;
        target.Patrolling = false;
        target.Escort = null;
        if (State.Nations[attacker.Nation].Seat.Number == 518)
            DividePrize(attacker, target, sailors, owner);
        else if (State.Nations[attacker.Nation].Seat.Number == 49)
            FleetBallotPrize(attacker, target, sailors);
        // A returning manifest with no treaty uses ordinary harbour recovery.
        // No sale is settled and no hold is emptied until a suitable berth is reached.
        ReturnCommercialVessel(target, new CommercialVoyage(0, target.HomePort, 0, Returning: true));
        string message = $"{State.Nations[attacker.Nation].Name} captured {State.Nations[owner].Name}'s cargo ship #{target.Id} " +
            $"with {target.Hold.Sum():0.##} cargo. " + (boat is not null ? $"Crew rescued by ship #{boat.Id}." :
                dock is not null ? $"Crew escaped to port #{dock.Id}." : "No surviving crew aboard.");
        Record(HistoricalEventKind.Voyage, target.Nation, target.Id, Rules.Vessels[target.Kind].Name,
            target.Position, message, attacker.Id, target.Hold.Sum(), [owner, attacker.Nation]);
        Tell(owner, message);
        Tell(target.Nation, message);
        return true;
    }

    private Citizen[] LivingCrew(Vessel ship) => ship.Crew.Distinct().Select(id => State.Citizens.GetValueOrDefault(id))
        .OfType<Citizen>().Where(c => c.Nation == ship.Nation && c.Embarked == ship.Id && c.Health > 0).ToArray();
}
