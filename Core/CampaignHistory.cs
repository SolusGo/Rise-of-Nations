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
    IndustrialAir, Reintegration, Relief, SettlementDistrict, Salvage
}

public sealed record HistoricalEvent(long Tick, int Day, HistoricalEventKind Kind, int Nation, int Subject,
    string Name, Point Position, string Cause, int Related = 0, float Value = 0, int[]? Witnesses = null);

public sealed partial class Simulation
{
    public CampaignDate Date => new(Day);

    private void Record(HistoricalEventKind kind, int nation, int subject, string name, Point position, string cause,
        int related = 0, float value = 0, int[]? witnesses = null) =>
        State.History.Add(new HistoricalEvent(Tick, Day, kind, nation, subject, name, position, cause,
            related, value, witnesses ?? [nation]));
}
