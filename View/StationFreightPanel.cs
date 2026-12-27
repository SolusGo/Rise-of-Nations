using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowStationLinks(FreightTrain train, string? message = null)
    {
        if (Spectating || !Sim.State.Railways.TryGetValue(train.Line, out var line) ||
            line.Nation != 0 || !Sim.DomesticRail(line) || train.TreatyId != 0) return;
        var frame = CampaignPanel($"Local deliveries   ·   Train #{train.Id}", 379, 270);
        var origin = Sim.State.Buildings[line.From];
        var arrival = Sim.State.Buildings[line.To];
        string stock = train.Material.ToString().ToLowerInvariant();
        NationText.Paragraph(frame, $"#{line.From}    {Sim.LocalStock(origin, train.Material):0.#} {stock}     →     " +
            $"{train.Load:0.#} aboard     →     #{line.To}    {Sim.LocalStock(arrival, train.Material):0.#} {stock}", 16, Ui.Gold);
        NationText.Paragraph(frame, message ?? "Each route assigns one idle worker on automatic orders. Workers keep the route when trains stop and wait if supplies run low.",
            14, message == null ? Ui.Muted : Ui.Gold);
        var rows = AdministrationRows(frame);
        var links = Sim.StationLinks(0, train.Id).OrderBy(l => l.Distance).ThenBy(l => l.Site).ToArray();
        foreach (bool loading in new[] { true, false })
        {
            Ui.Text(rows, loading ? $"LOAD AT   #{line.From}" : $"DELIVER FROM   #{line.To}", 15, Ui.Gold);
            if (!links.Any(l => l.Loading == loading))
                NationText.Paragraph(rows, loading ? $"No local factory produces {stock}. Use Freight to load from another depot."
                    : $"No factory or shop here uses {stock}. Use Freight for other destinations.", 14, Ui.Muted);
            foreach (var link in links.Where(l => l.Loading == loading))
            {
                var site = Sim.State.Buildings[link.Site];
                var stop = link.Stop;
                string status = Sim.FactoryStatus(site);
                NationText.Paragraph(rows, $"{Sim.Rules.Buildings[site.Kind].Name} #{site.Id}    ·    {link.Distance:0} m    ·    " +
                    $"{Sim.LocalStock(site, train.Material):0.#} {stock}" + (status.Length > 0 ? $"    ·    {status}" : ""), 15, Ui.Paper);
                var worker = Sim.State.Citizens.GetValueOrDefault(link.Carrier);
                bool circuit = worker != null && !link.Dedicated;
                if (!circuit)
                    NationText.Paragraph(rows, $"Keep {stop.Reserve:0.#} at #{stop.Origin}    ·    Stock #{stop.Destination} to {stop.Target:0.#}    ·    " +
                        (link.Problem ?? (link.Available > .05f ? $"{link.Available:0.#} requested now" : "Waiting for stock or demand")), 14, Ui.Muted);
                if (worker?.Freight is { } trip)
                {
                    string action = circuit ? "Existing freight order" : $"{trip.Delivered:0.#} delivered";
                    if (trip.Loaded) action += $"    ·    Carrying {worker.Cargo:0.#} {trip.Material.ToString().ToLowerInvariant()}";
                    if (trip.FinishTrip) action += "    ·    Last trip";
                    NationText.Paragraph(rows, $"Worker #{worker.Id}    ·    {action}", 14, Ui.Gold);
                }
                var actions = new HFlowContainer();
                rows.AddChild(actions);
                if (worker == null)
                    MenuButton(actions, loading ? "Feed station" : "Supply site", () =>
                        ShowStationLinks(train, Sim.ConnectStation(0, train.Id, link.Site)), true).Disabled = link.Problem != null;
                else
                {
                    MenuButton(actions, "Follow worker", () => { _followCitizen = worker.Id; CloseOverlay(); });
                    if (link.Dedicated)
                        MenuButton(actions, worker.Freight!.Loaded ? "Finish trip" : "End route", () =>
                            ShowStationLinks(train, Sim.EndFreightRoute(0, worker.Id) ? null : "Check this worker's current route."))
                            .Disabled = worker.Freight.FinishTrip;
                }
                MenuButton(actions, "Locate site", () => { CloseOverlay(); FocusSite(site.Id); });
                rows.AddChild(new HSeparator());
            }
        }
        var commands = Ui.Row(frame, 6);
        MenuButton(commands, "Railways", () => ShowRailways());
        MenuButton(commands, "Timetable", () => ShowRailSchedule(train));
        MenuButton(commands, "Return to campaign", CloseOverlay);
    }

    private void StageStationLinks(FreightTrain train, Building arrival)
    {
        train.Material = Resource.Fuel;
        train.Distance = 0;
        arrival.Inventory ??= new float[Nation.ResourceCount];
        arrival.Inventory[(int)Resource.Fuel] += 23;
        Sim.State.Nations[0].Stock[(int)Resource.Fuel] += 23;
        string before = Sim.Save();
        ShowRailways();
        Press(_overlay!, "Local deliveries");
        if (Sim.Save() != before) throw new InvalidOperationException("Preview mutated state.");
        Press(_overlay!, "Supply site");
        var served = Sim.StationLinks(0, train.Id).Single(l => !l.Loading);
        if (served.Carrier == 0 || !served.Dedicated) throw new InvalidOperationException("No worker on the receiving route.");
        Press(_overlay!, "End route");
        if (Sim.State.Citizens[served.Carrier].Freight != null) throw new InvalidOperationException("Route did not end.");
        Press(_overlay!, "Feed station");
        if (!Sim.StationLinks(0, train.Id).Any(l => l.Loading && l.Dedicated))
            throw new InvalidOperationException("No worker on the loading route.");
        Press(_overlay!, "Railways");
        Press(_overlay!, "Local deliveries");
        GD.Print("Verified both station links, read-only preview, navigation and standing down.");
    }
}
