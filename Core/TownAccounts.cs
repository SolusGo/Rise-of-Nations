using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed class TownAccounts
{
    public float WagesDue { get; set; }
    public float WagesPaid { get; set; }
    public float Tax { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<Resource, float>? Incoming { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<Resource, float>? Outgoing { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<Resource, float>? LastImports { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<Resource, float>? LastExports { get; set; }

    public void CloseDay()
    {
        WagesDue = WagesPaid = Tax = 0;
        LastImports = Incoming;
        LastExports = Outgoing;
        Incoming = Outgoing = null;
    }
}

public sealed record TownReport(int Households, float FoodDays, int WorkingServices, int ServiceSites);

public sealed partial class Simulation
{
    // Credit completed shipments only. Goods in transit, returning freight and
    // movement within a single settlement never appear as inter-town trade.
    private void RecordTownDelivery(int origin, Building target, Resource material, float quantity, int owner)
    {
        if (quantity <= 0 || origin == target.Id) return;
        int sourceId = State.Buildings.TryGetValue(origin, out var site) && site.Nation == owner ? site.Settlement : 0;
        if (sourceId == target.Settlement) return;
        void Credit(SortedDictionary<Resource, float> amounts) => amounts[material] = amounts.GetValueOrDefault(material) + quantity;
        if (State.Settlements.TryGetValue(sourceId, out var source) && source.Nation == owner && source.AbandonedDay is null)
            Credit((source.Accounts ??= new()).Outgoing ??= new());
        if (State.Settlements.TryGetValue(target.Settlement, out var destination) &&
            destination.Nation == target.Nation && destination.AbandonedDay is null)
            Credit((destination.Accounts ??= new()).Incoming ??= new());
    }

    private void RecordTownWages(Citizen person, float due, float paid, float tax)
    {
        if (!State.Buildings.TryGetValue(person.Home, out var home) ||
            !State.Settlements.TryGetValue(home.Settlement, out var town) ||
            town.Nation != person.Nation || town.AbandonedDay is not null) return;
        var ledger = town.Accounts ??= new();
        ledger.WagesDue += due;
        ledger.WagesPaid += paid;
        ledger.Tax += tax;
    }

    // Requested by the inspector. No dependency on the UI for daily simulation.
    public TownReport InspectTown(Settlement town)
    {
        var families = new HashSet<int>();
        var reserved = new Dictionary<int, float>();
        foreach (var person in State.Citizens.Values)
        {
            if (person.Health <= 0 || person.Nation != town.Nation) continue;
            if (State.Buildings.TryGetValue(person.Home, out var home) && home.Settlement == town.Id)
                families.Add(person.Household == 0 ? person.Id : person.Household);
            if (person.Supply is { Collected: false, Material: Resource.Food } trip)
                reserved[trip.Source] = reserved.GetValueOrDefault(trip.Source) + trip.Quantity;
        }
        float food = 0;
        int working = 0, services = 0;
        foreach (var site in State.Buildings.Values)
        {
            if (site.Settlement != town.Id || site.Nation != town.Nation || !site.Complete || site.Health <= 0) continue;
            food += Math.Max(0, LocalStock(site, Resource.Food) - reserved.GetValueOrDefault(site.Id));
            if (site.Kind is BuildingKind.Marketplace or BuildingKind.MeetingHouse or BuildingKind.CivicOffice or
                BuildingKind.School or BuildingKind.University or BuildingKind.ResearchInstitute or BuildingKind.FreightStation)
            {
                services++;
                if (OnDuty(site)) working++;
            }
        }
        float days = HasLocalInventories ? town.Residents == 0 ? 0 : food / (town.Residents * Rules.Meal)
            : FoodDays(town.Nation, Population(town.Nation));
        return new(families.Count, days, working, services);
    }
}
