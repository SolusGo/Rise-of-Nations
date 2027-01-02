namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static string TradeAt(BuildingKind kind) => kind switch
    {
        BuildingKind.Farm => "Farmer", BuildingKind.LumberCamp or BuildingKind.TreeFarm => "Forester",
        BuildingKind.Quarry => "Quarrier", BuildingKind.IronMine => "Miner",
        BuildingKind.Marketplace => "Merchant", BuildingKind.Barracks => "Trainer",
        BuildingKind.Watchtower => "Sentinel", BuildingKind.MeetingHouse => "Attendant",
        BuildingKind.CivicOffice => "Clerk", BuildingKind.Pasture => "Herder", BuildingKind.Windmill => "Miller",
        BuildingKind.School or BuildingKind.University => "Scholar", BuildingKind.Farmhouse => "Farmhand",
        BuildingKind.Dock => "Dockhand", BuildingKind.Shipyard => "Shipwright", BuildingKind.CharcoalKiln => "Charcoal burner",
        BuildingKind.Foundry => "Steelworker", BuildingKind.Toolworks => "Toolmaker", BuildingKind.TextileMill => "Weaver",
        BuildingKind.ResearchInstitute => "Researcher", BuildingKind.FreightStation => "Railway worker",
        BuildingKind.PowerStation => "Plant operator", BuildingKind.Warehouse => "Storekeeper",
        BuildingKind.HuntingCamp => "Hunter", BuildingKind.GatheringCamp => "Forager",
        BuildingKind.Clinic or BuildingKind.Hospital => "Medic", BuildingKind.Forge => "Smith",
        BuildingKind.EldersCircle or BuildingKind.ComputingCentre or BuildingKind.Observatory => "Researcher",
        BuildingKind.VehiclePlant or BuildingKind.RoboticsWorks => "Machinist",
        BuildingKind.Granary => "Storekeeper", BuildingKind.Bank => "Banker", BuildingKind.PrintingHouse => "Printer",
        BuildingKind.Substation => "Technician", BuildingKind.Airfield or BuildingKind.Spaceport => "Ground crew",
        _ => "Laborer"
    };

    private static string GatheringTrade(GatherSource source, Building? field) =>
        source.Ruin != 0 ? "Salvager" : field is not null ? TradeAt(field.Kind) : source.Resource switch
        {
            Resource.Food => "Forager", Resource.Wood => "Forester", Resource.Stone => "Quarrier",
            Resource.Iron => "Miner", _ => "Gatherer"
        };

    // Called only after work at the site or successful loading. An order that is
    // cancelled en route must not become part of the person's career.
    private void WorkedAs(Citizen person, string trade, int site = 0)
    {
        if (trade == person.LastTrade || person.Age >= Rules.RetirementAge) return;
        string reason = person.LastTrade is null ? $"First recorded work · {trade}" : $"{person.LastTrade} to {trade}";
        Record(HistoricalEventKind.Employment, person.Nation, person.Id, person.PersonalName, person.Position, reason, site);
        person.LastTrade = trade;
    }

    private void Retire(Citizen person)
    {
        Record(HistoricalEventKind.Retirement, person.Nation, person.Id, person.PersonalName, person.Position,
            person.LastTrade is null ? "Reached retirement" : $"Retired from work as {person.LastTrade}");
    }
}
