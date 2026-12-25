namespace Sovereign.Core;

public sealed partial class Simulation
{
    public const int ReliefGrain = 12;

    public Settlement? ReliefDestination(int donor, int recipient)
    {
        if (!HasDiplomacy || !HasLocalInventories || !ValidParties(donor, recipient) || !KnowsNation(donor, recipient)) return null;
        var incidents = State.Weather.Values.Where(hazard => hazard.Nation == recipient && hazard.Starts <= Day && Day < hazard.Ends &&
            VisibilityAt(donor, hazard.Center) == Sight.Visible).ToArray();
        return State.Settlements.Values.Where(town => town.Nation == recipient && town.AbandonedDay is null && town.Residents > 0 &&
                (town.Capital || VisibilityAt(donor, town.Center) == Sight.Visible) && State.Buildings.Values.Any(site =>
                    site.Nation == recipient && site.Settlement == town.Id && DepotCapacity(site, Resource.Food) - LocalStock(site, Resource.Food) >= ReliefGrain))
            .OrderByDescending(town => incidents.Any(hazard => hazard.Center.DistanceTo(town.Center) <= 28))
            .ThenByDescending(town => town.Capital).ThenBy(town => town.Id).FirstOrDefault();
    }

    public string? SendGrainRelief(int donor, int recipient, int settlement)
    {
        if (!HasDiplomacy || !HasLocalInventories || !ValidParties(donor, recipient) || !KnowsNation(donor, recipient) ||
            !CommercialPassage(donor, recipient)) return "Emergency grain needs a local-inventory campaign and the recipient's freight access";
        if (!State.Settlements.TryGetValue(settlement, out var town) || town.Nation != recipient || town.AbandonedDay is not null ||
            town.Residents == 0 || !town.Capital && VisibilityAt(donor, town.Center) != Sight.Visible ||
            !State.Buildings.Values.Any(site => site.Nation == recipient && site.Settlement == settlement &&
                DepotCapacity(site, Resource.Food) - LocalStock(site, Resource.Food) >= ReliefGrain))
            return "Choose a known settlement with room for the grain at a depot";
        if (!CommercialSurplus(donor, Resource.Food, ReliefGrain)) return "The donor needs at least five reserve days and enough grain to spare";
        if (LiveTreaties(donor, recipient, TreatyKind.GrainRelief).Any(treaty => treaty.Receiver == donor && treaty.ReliefSettlement == settlement))
            return "A grain shipment is already pledged to this settlement";
        int id = State.NextDiplomaticId++;
        State.Treaties.Add(id, new Treaty { Id = id, Proposer = recipient, Receiver = donor, Kind = TreatyKind.GrainRelief,
            Since = Day, Expires = Day + 18, ReliefSettlement = settlement });
        RecordDiplomacy(donor, recipient, id, $"Pledged {ReliefGrain} food to {town.Name} in emergency relief");
        return null;
    }
}
