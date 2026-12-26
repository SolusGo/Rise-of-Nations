namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Branch from a real, provisioned voyage. Put a staffed rail terminal
    // and the quay in a separate coastal settlement so it can change hands.
    private void VerifyJourneyTransfer(int vesselId, int owner)
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
        var ship = State.Vessels[vesselId];
        var booking = ship.Ferry!;
        var family = booking.Group.Select(id => State.Citizens[id]).ToArray();
        var quay = State.Buildings[owner == 0 ? booking.Origin : booking.Landing];
        var origin = State.Buildings[booking.Origin];
        var town = new Settlement { Id = State.NextSettlementId++, Nation = owner, Center = quay.Position,
            Name = "Pine Harbour", AnchorBuilding = quay.Id, FoundedDay = Day, Residents = 1 };
        State.Settlements.Add(town.Id, town);
        quay.Settlement = town.Id;
        Building Site(BuildingKind kind)
        {
            Point at = Enumerable.Range(0, 300).Select(i => quay.Position + Point.Polar(i * 2.399963f, 6 + MathF.Sqrt(i)))
                .First(p => Terrain.Walkable(p) && State.Buildings.Values.All(b => p.DistanceTo(b.Position) > 6));
            var site = AddBuilding(owner, kind, at, 1);
            site.Settlement = town.Id;
            return site;
        }
        var house = Site(BuildingKind.House);
        var from = Site(BuildingKind.FreightStation);
        var to = Site(BuildingKind.FreightStation);
        var clerk = AddCitizen(owner, BuildingEntrance(to), 25);
        clerk.Home = house.Id;
        if (owner == 1)
            foreach (var person in family) person.Migration!.Destination = house.Id;
        int reserved = family[0].Migration!.Destination;
        int count = State.Citizens.Count;
        float[] packs = family.Select(p => p.Rations).ToArray();
        var line = new RailLine { Id = State.NextId++, Nation = owner, From = from.Id, To = to.Id,
            Path = [from.Position, to.Position], Length = from.Position.DistanceTo(to.Position), Construction = 1 };
        var train = new FreightTrain { Id = State.NextId++, Line = line.Id, Material = Resource.Stone,
            Load = 7, Moving = true, Distance = line.Length / 3 };
        State.Railways.Add(line.Id, line);
        State.Trains.Add(train.Id, train);
        Check(CanCedeSettlement(town) && ToggleRail(owner, line.Id) && ReservedBedsByHome().GetValueOrDefault(reserved) == 2,
            "The coastal town must be eligible for transfer with passengers, beds and a live freight train.");
        bool aboard = ship.Passengers.Length != 0;
        CedeSettlement(town, 2);
        Check(ReservedBedsByHome().GetValueOrDefault(reserved) == 0, "The former host still holds beds.");
        if (!aboard)
        {
            Check(ship.Ferry == null && ship.Passengers.Length == 0 &&
                family.All(p => p.Nation == 0 && p.Embarked == 0 && p.Migration?.Transport is null or 0) &&
                family.Select(p => p.Rations).SequenceEqual(packs) && Load(Rules, Save()).Save() == Save(),
                "A predeparture cession moved travellers or left the ship reserved.");
            Console.WriteLine($"PASS handover before boarding at {(owner == 0 ? "departure" : "arrival")} town");
            return;
        }
        int carrier = owner == 0 ? 2 : 0;
        Check(ship.Nation == carrier && ship.Passengers.SequenceEqual(booking.Group) &&
            family.All(p => p.Nation == carrier && p.Embarked == ship.Id && p.Migration?.Transport == ship.Id) &&
            family.Select(p => p.Rations).SequenceEqual(packs) && ship.Crew.All(id => State.Citizens[id].Nation == carrier) &&
            line.Nation == 2 && line.Closed && train.Moving && train.Load == 7 && State.Citizens.Count == count,
            $"Transfer of port {owner} severed a live manifest or its supplies.");
        origin.Progress = .6f;
        quay.Progress = .6f;
        State.RoadRevision++;
        var copy = Load(Rules, Save());
        for (int i = 0; i < Rules.TickRate * 3; i++) { Advance(); copy.Advance(); }
        Check(Save() == copy.Save() && ship.Ferry is { Recalled: true } && !ship.Moving &&
            family.All(p => p.Position == ship.Position && p.Embarked == ship.Id && p.Rations > 0) &&
            ReservedBedsByHome().GetValueOrDefault(reserved) == 0 && !train.Moving &&
            train.Load + LocalStock(to, Resource.Stone) == 7, $"Stale hold, rider, load or reservation after transfer of port {owner}.");
        Check(!ToggleRail(owner, line.Id) && ToggleRail(2, line.Id), "Only the new operator can reopen the line.");
        origin.Progress = 1;
        CompleteTravelSite(origin);
        ClearCompletedFootprint(origin);
        Release(clerk);
        clerk.Workplace = to.Id;
        clerk.Position = clerk.Destination = Entrance(to, clerk.Id);
        clerk.Activity = Activity.Working;
        clerk.NextAction = Time + 5;
        RefreshPeople();
        RefreshAssignments();
        copy = Load(Rules, Save());
        for (int i = 0; i < Rules.TickRate * Rules.SecondsPerDay * 4 && (ship.Ferry != null || train.Load > 0); i++)
        {
            Advance();
            copy.Advance();
        }
        Check(Save() == copy.Save() && ship.Ferry == null && ship.Passengers.Length == 0 &&
            family.All(p => p.Nation == carrier && p.Embarked == 0 && p.Position.DistanceTo(origin.Position) < 8) &&
            train.Load == 0 && train.Delivered == 7 && LocalStock(to, Resource.Stone) == 7 && State.Citizens.Count == count,
            $"Reopening port {owner} failed. Same {Save() == copy.Save()}, aboard {ship.Passengers.Length}, " +
            $"freight {train.Load}, delivered {train.Delivered}, stored {LocalStock(to, Resource.Stone)}, people {State.Citizens.Count}/{count}, " +
            $"landing {string.Join(",", family.Select(p => $"{p.Nation}/{p.Embarked}/{p.Position.DistanceTo(origin.Position)}"))}.");
        Console.WriteLine($"PASS transfer of {(owner == 0 ? "departure" : "arrival")} town, closed quay, freight, provisions and replay");
    }
}
