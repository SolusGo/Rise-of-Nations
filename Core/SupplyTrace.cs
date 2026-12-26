namespace Sovereign.Core;

public enum SupplyStage { Production, Storage, Shipment, Demand }
public sealed record SupplyStop(SupplyStage Stage, string Name, string Details, Point Position,
    bool Problem, int Site = 0, int Citizen = 0);
public sealed record ResourceTrace(float Stock, float Made, float Used, float InTransit, SupplyStop[] Stops);

public sealed partial class Simulation
{
    public ResourceTrace? TraceResource(int viewer, int nation, Resource material)
    {
        if ((uint)nation >= State.Nations.Count || viewer != -1 && viewer != nation ||
            !Enum.IsDefined(material)) return null;
        var country = State.Nations[nation];
        var rows = new List<SupplyStop>();
        bool local = HasLocalInventories && material != Resource.Gold;
        float transit = 0;
        string Site(int id)
        {
            if (id <= 0) return "No depot";
            if (!State.Buildings.TryGetValue(id, out var b)) return "Lost site";
            return b.Nation == nation ? $"{Rules.Buildings[b.Kind].Name} #{id}" : "Foreign destination";
        }

        var reserved = new Dictionary<int, float>();
        foreach (var p in State.Citizens.Values)
        {
            if (p.Health <= 0 || p.Nation != nation) continue;
            if (p.Supply is { Collected: false } claim && claim.Material == material)
                reserved[claim.Source] = reserved.GetValueOrDefault(claim.Source) + claim.Quantity;
            float load = p.CargoKind == material ? p.Cargo : 0;
            string legs;
            if (p.Freight is { } order && order.Material == material)
                legs = $"{Site(order.Origin)} → {Site(order.Destination)}";
            else if (p.Supply is { } project && project.Material == material)
                legs = $"{Site(project.Source)} → {Site(project.Site)}";
            else if (p.Resupply is { } pack && material == Resource.Food)
                legs = $"{Site(pack.Depot)} → Company #{pack.Company}";
            else if (load > 0) legs = $"Delivery → {Site(p.Storehouse)}";
            else continue;
            transit += load;
            bool delayed = p.RouteFailures > 0 || p.TrafficWait >= 24 ||
                p.Freight is { Loaded: true, LoadedDay: > 0 } trip && Day - trip.LoadedDay >= 4;
            string reason = p.RouteFailures > 0 ? $" · {p.RouteFailures} route failures" :
                p.TrafficWait >= 24 ? $" · Blocked for {p.TrafficWait} steps" : delayed ? " · In transit 4+ days" : "";
            rows.Add(new(SupplyStage.Shipment, $"{p.PersonalName} #{p.Id}   ·   {load:0.##} carried",
                legs + reason, p.Position, delayed, Citizen: p.Id));
        }

        foreach (var site in State.Buildings.Values)
        {
            if (site.Nation != nation || site.Health <= 0) continue;
            var rule = Rules.Buildings[site.Kind];
            string title = $"{Site(site.Id)}   ·   {SettlementOf(site)?.Name ?? "Outlying site"}";
            void Entry(SupplyStage stage, string text, bool issue) =>
                rows.Add(new(stage, title, text, site.Position, issue, site.Id));
            if (!site.Complete)
            {
                if (local && rule.Cost.TryGetValue(material, out float need))
                {
                    float remaining = need - ConstructionMaterials(site, material);
                    if (remaining > .001f) Entry(SupplyStage.Demand, $"Construction needs {remaining:0.##} more", true);
                }
                continue;
            }
            float stock = LocalStock(site, material);
            float booked = reserved.GetValueOrDefault(site.Id);
            float free = Math.Max(0, stock - booked);
            if (rule.Product == material || rule.Recipe?.Product == material ||
                rule.Crops > 0 && material == Resource.Food || rule.Deposit is DepositKind deposit && DepositResource(deposit) == material)
            {
                string status = rule.Recipe is not null ? FactoryStatus(site) :
                    Workers(site.Id) == 0 ? "No assigned workers" : rule.Crops > 0 && site.CropStock < .25f ? "Waiting for regrowth" : "";
                Entry(SupplyStage.Production, $"{Workers(site.Id)} assigned" + (status == "" ? "" : $" · {status}"), status != "");
            }
            float capacity = local ? DepotCapacity(site, material) : 0;
            if (capacity > 0)
            {
                float waiting = site.WaitingHarvest?.GetValueOrDefault(material) ?? 0;
                string detail = $"{stock:0.##} / {capacity:0.#} stored · {free:0.##} available";
                if (booked > 0) detail += $" · {booked:0.##} reserved";
                if (waiting > 0) detail += $" · {waiting:0.##} waiting outside";
                Entry(SupplyStage.Storage, detail, waiting > 0);
            }
            if (rule.Recipe?.Inputs.TryGetValue(material, out float required) == true)
            {
                float supply = local ? free : country.Amount(material);
                Entry(SupplyStage.Demand, $"Needs {required:0.##} per batch · {supply:0.##} available", supply < required);
            }
            if (local && site.Kind == BuildingKind.Marketplace && site.Retail is { } shop &&
                (material == Resource.Textiles || material == Resource.Food && HasMonetaryEconomy))
            {
                bool grain = material == Resource.Food;
                float quote = grain ? GrainAsk(country, free, shop) : TextileAsk(country, shop);
                float unmet = UnfilledOrders(site, material);
                bool staffed = site.LastStaffedDay > 0 && site.LastStaffedDay >= Day - 1;
                Entry(SupplyStage.Demand, staffed
                    ? $"{quote:0.00} gold per unit · {free:0.##} available · {unmet:0.##} unfilled"
                    : "Waiting for market staff", !staffed || unmet > .001f);
            }
        }

        if (local)
        {
            foreach (var train in State.Trains.Values)
            {
                if (train.Material != material || !State.Railways.TryGetValue(train.Line, out var line) ||
                    line.Nation != nation) continue;
                transit += train.Load;
                rows.Add(new(SupplyStage.Shipment, $"Train #{train.Id}   ·   {train.Load:0.##} loaded",
                    $"{Site(line.From)} → {Site(line.To)} · {train.Status}", TrainLocation(train),
                    line.Closed || line.Health <= 0 || train.WaitingToUnload));
            }
            foreach (var ship in State.Vessels.Values)
            {
                if (ship.Nation != nation || ship.Health <= 0 || ship.Hold[(int)material] <= 0) continue;
                float hold = ship.Hold[(int)material];
                transit += hold;
                string trip = ship.Commerce is { } route ? $"{Site(route.Origin)} → {Site(route.Destination)}" :
                    $"Home port · {Site(ship.HomePort)}";
                rows.Add(new(SupplyStage.Shipment, $"{ship.Kind} #{ship.Id}   ·   {hold:0.##} aboard",
                    trip, ship.Position, !ship.Moving && ship.Commerce is not null));
            }
        }
        return new(country.Amount(material), country.Production[(int)material], country.Consumption[(int)material],
            transit, rows.OrderByDescending(r => r.Problem).ThenBy(r => r.Stage).ToArray());
    }
}
