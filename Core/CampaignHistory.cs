using System.Collections.Immutable;

namespace Sovereign.Core;

public readonly record struct CampaignDate(int ElapsedDay)
{
    public const int DaysPerYear = 24;
    public int Year => 1 + (ElapsedDay - 1) / DaysPerYear;
    public int DayOfYear => 1 + (ElapsedDay - 1) % DaysPerYear;
    public override string ToString() => $"Year {Year}, Day {DayOfYear}";
}

public enum HistoricalEventKind
{
    Birth, Adulthood, Death, Departure, Office, Enlistment, StructureCompleted, StructureDestroyed, Raid,
    SettlementFounded, SettlementRenamed, SettlementTier, SettlementAbandoned, Governor, LocalPriority, Speciality, StructureImproved,
    Company, Command, Promotion, Demobilisation, Relocation, Diplomacy, CivicPolicy, Technology, Voyage,
    Battle, Inheritance, Unrest, Occupation, Strategy, Independence, Weather, Intelligence, Fiscal, Monument, Organisation, Community, PopulationFailure,
    IndustrialAir, Reintegration, Relief, SettlementDistrict, Salvage, FoodSupply, MarketPrices, LeftOffice, Employment, Retirement, MilitaryService, Honour, Rescue, Exile, HouseholdFounded,
    Immigration, MilitarySupply
}

public sealed record HistoricalEvent(long Tick, int Day, HistoricalEventKind Kind, int Nation, int Subject,
    string Name, Point Position, string Cause, int Related = 0, float Value = 0, ImmutableArray<int>? Witnesses = null);

public sealed partial class Simulation
{
    public CampaignDate Date => new(Day);

    // Limit context to the witnesses' records. A building ID, treaty ID and
    // town ID may share a number, so only compare subjects within their domain.
    public IReadOnlyList<HistoricalEvent> RelatedHistory(int viewer, HistoricalEvent selected)
    {
        if (viewer >= 0 && selected.Nation != viewer && selected.Witnesses?.Contains(viewer) != true) return [];
        static int Town(HistoricalEvent e) => e.Kind switch
        {
            HistoricalEventKind.Reintegration => e.Related,
            HistoricalEventKind.SettlementFounded or HistoricalEventKind.SettlementTier or HistoricalEventKind.SettlementRenamed or
            HistoricalEventKind.SettlementAbandoned or HistoricalEventKind.SettlementDistrict or HistoricalEventKind.LocalPriority or
            HistoricalEventKind.Occupation or HistoricalEventKind.Independence or HistoricalEventKind.Unrest or
            HistoricalEventKind.Relief or HistoricalEventKind.Speciality => e.Subject,
            _ => 0
        };
        static bool Food(HistoricalEvent e) => e.Kind is HistoricalEventKind.FoodSupply or HistoricalEventKind.Relief or
            HistoricalEventKind.Weather or HistoricalEventKind.MarketPrices or HistoricalEventKind.PopulationFailure ||
            e.Kind == HistoricalEventKind.Death && e.Cause == "Starvation";
        static bool Industry(HistoricalEvent e) => e.Kind is HistoricalEventKind.StructureCompleted or
            HistoricalEventKind.StructureDestroyed or HistoricalEventKind.StructureImproved or HistoricalEventKind.IndustrialAir;
        bool Linked(HistoricalEvent e)
        {
            if (ReferenceEquals(e, selected) || Math.Abs(selected.Day - e.Day) > 45) return false;
            if (selected.Kind == HistoricalEventKind.Diplomacy && e.Kind == HistoricalEventKind.Diplomacy)
                return SameParties(selected.Nation, selected.Related, e.Nation, e.Related);
            if (Town(selected) > 0 && Town(selected) == Town(e)) return true;
            if (selected.Kind == HistoricalEventKind.Organisation && selected.Kind == e.Kind) return selected.Subject == e.Subject;
            if (selected.Nation != e.Nation) return false;
            if (Food(selected) && Food(e)) return true;
            if (selected.Kind is HistoricalEventKind.MarketPrices or HistoricalEventKind.Fiscal &&
                e.Kind is HistoricalEventKind.MarketPrices or HistoricalEventKind.Fiscal) return true;
            if (Industry(selected) && Industry(e)) return selected.Subject == e.Subject;
            return selected.Kind == HistoricalEventKind.IndustrialAir && e.Kind == HistoricalEventKind.Death &&
                e.Cause == "Industrial pollution" && selected.Position.DistanceTo(e.Position) < 24;
        }
        var related = KnownHistory(viewer).Where(Linked).ToArray();
        return related.Where(e => e.Tick <= selected.Tick).TakeLast(4)
            .Concat(related.Where(e => e.Tick > selected.Tick).Take(4)).ToArray();
    }

    private void Record(HistoricalEventKind kind, int nation, int subject, string name, Point position, string cause,
        int related = 0, float value = 0, int[]? witnesses = null) =>
        State.History.Add(new HistoricalEvent(Tick, Day, kind, nation, subject, name, position, cause,
            related, value, witnesses is null ? [nation] : [.. witnesses]));
}
