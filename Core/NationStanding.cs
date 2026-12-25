namespace Sovereign.Core;

public enum NationStatus { Sovereign, Occupied, Displaced, Absorbed, Eliminated, Extinct, Exiled }

public sealed record NationStanding(NationStatus Status, int Population, int? Occupier, int? LastLossDay, string? LastLoss);

public sealed partial class Simulation
{
    public NationStanding Standing(int nation)
    {
        int population = Population(nation);
        if (State.Nations[nation] is { AbsorbedBy: int parent, AbsorbedDay: int since })
            return new(NationStatus.Absorbed, population, null, since, $"Reintegrated into {State.Nations[parent].Name}");
        if (population == 0)
        {
            var loss = State.History.FindLast(entry => entry.Nation == nation &&
                entry.Kind is HistoricalEventKind.Death or HistoricalEventKind.Departure);
            // With no terminal death record, a departed or unobserved population cannot be declared dead.
            return new(loss?.Kind == HistoricalEventKind.Death ? NationStatus.Extinct : NationStatus.Eliminated,
                0, null, loss?.Day, loss?.Cause);
        }

        var capital = State.Settlements.Values.FirstOrDefault(town => town.Nation == nation && town.Capital);
        if (capital is not null && Occupant(capital) is int occupier)
            return new(NationStatus.Occupied, population, occupier, null, null);
        bool hasCapitalHall = State.Buildings.Values.Any(site => site.Nation == nation &&
            (site.Id == State.Nations[nation].SeatBuilding || site.Kind == BuildingKind.TownHall) &&
            site.Complete && site.Health > 0 && site.Position.DistanceTo(State.Nations[nation].Capital) < 10);
        if (!hasCapitalHall && State.Nations[nation].Exile is not null)
            return new(NationStatus.Exiled, population, null, null, null);
        return new(hasCapitalHall ? NationStatus.Sovereign : NationStatus.Displaced, population, null, null, null);
    }
}
