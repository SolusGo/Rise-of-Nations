using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowSupplyDenial(Settlement town, string? error = null)
    {
        if (Spectating || town.Nation != 0 || !Sim.UnderSiege(town)) return;
        var frame = CampaignPanel("Scorched earth  ·  " + town.Name, 389, 245);
        NationText.Paragraph(frame, "Deny a besieging army a supply site before occupation. Review the civilian and diplomatic costs before giving the order.", 15);
        if (error is not null) NationText.Paragraph(frame, error, 14, Ui.Red);
        var rows = AdministrationRows(frame);
        int count = 0;
        foreach (var site in Sim.State.Buildings.Values.Where(b => b.Nation == 0 && b.Settlement == town.Id))
        {
            if (Sim.ReviewScorchedEarth(0, town.Id, site.Id) is not { } impact) continue;
            var row = Ui.Row(rows);
            Ui.Text(row, $"{Sim.Rules.Buildings[site.Kind].Name} #{site.Id}   ·   Stock {impact.Stores.Sum():0.#}   ·   Workers {impact.Workers.Length}",
                15).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            MenuButton(row, "Locate", () => Locate(site));
            MenuButton(row, "Review loss", () => ReviewSupplyDenial(town, impact));
            count++;
        }
        if (count == 0) NationText.Paragraph(rows, "No eligible production sites or depots. Houses, town centres and public institutions are protected.", 15, Ui.Muted);
        var buttons = Ui.Row(frame);
        MenuButton(buttons, "Town details", () => ShowTownDetails(town));
        if (Sim.State.World.LivingPopulation) MenuButton(buttons, "Civilian evacuation", () => ShowEvacuation(town));
    }

    private void ReviewSupplyDenial(Settlement town, ScorchPlan impact)
    {
        var frame = CampaignPanel("Confirm scorched earth", 375, 244);
        var body = AdministrationRows(frame);
        Ui.Text(body, $"{town.Name}    ·    {Sim.Rules.Buildings[impact.Kind].Name} #{impact.Site}", 19, Ui.Gold);
        NationText.Paragraph(body, "This order is irreversible. The site becomes a ruin and stops producing. Goods already in transit stay with their carriers.", 15, Ui.Red);
        var lost = impact.Stores.Select((quantity, i) => (quantity, item: (Resource)i))
            .Where(p => p.quantity > 0).Select(p => $"{p.quantity:0.##} {p.item}");
        NationText.Paragraph(body, !Sim.HasLocalInventories ? "National stock is unaffected in this campaign." :
            impact.Stores.Sum() <= 0 ? "This site holds no inventory." : "Stock destroyed    " + string.Join("   ·   ", lost), 15, Ui.Gold);
        string jobs = impact.Workers.Length == 0 ? "No jobs lost." :
            $"Jobs lost  ·  {impact.Workers.Length}. Displaced workers lose 15 happiness in total.";
        NationText.Paragraph(body, $"Civilians affected  ·  {impact.Civilians.Length}. Local civilians lose 8 happiness. {jobs}", 15);
        NationText.Paragraph(body, "The town's loyalty target drops by up to 12 points. The loss fades over 12 days and is capped at 24 across all sites. Finishing a rebuild cuts the remaining penalty for that site by three quarters.", 15);
        NationText.Paragraph(body, "The besieging nation and foreign witnesses lose 6 trust and gain 4 grievance.", 15, Ui.Muted);
        var buttons = Ui.Row(frame, 8);
        MenuButton(buttons, "Cancel", () => ShowSupplyDenial(town), true);
        MenuButton(buttons, "Destroy site and stock", () =>
        {
            string? issue = Sim.ConfirmScorchedEarth(0, impact);
            if (issue is not null)
            {
                if (town.Nation == 0 && Sim.UnderSiege(town)) ShowSupplyDenial(town, issue);
                else { CloseOverlay(); _hud?.Log(issue); }
                return;
            }
            ShowTownDetails(town);
        });
    }

    private void StageSupplyDenialCheck()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(Diplomacy: true, LocalStores: true, LivingPopulation: true));
        foreach (var nation in game.State.Nations) nation.Computer = false;
        var town = game.State.Settlements.Values.Single(t => t.Nation == 0);
        var at = town.Center + new Point(-16, 10);
        if (!game.Place(0, BuildingKind.Warehouse, at, out var reason)) throw new InvalidOperationException(reason);
        var store = game.At(at)!;
        store.Progress = 1;
        store.Settlement = town.Id;
        store.Inventory = new float[Nation.ResourceCount];
        var hall = game.State.Buildings[town.AnchorBuilding];
        foreach (var kind in new[] { Resource.Wood, Resource.Food })
        {
            store.Inventory[(int)kind] = 12;
            hall.Inventory![(int)kind] -= 12;
        }
        if (game.DeclareWar(0, 2, "Frontier") is not null) throw new InvalidOperationException("Siege fixture");
        town.OccupationDays = 1;
        town.OccupyingNation = 2;
        Mount(game, true);
        SetSpeed(0);
        string before = game.Save();
        ShowTownDetails(town);
        Press(_overlay!, "Scorched earth");
        Press(_overlay!, "Review loss");
        Press(_overlay!, "Cancel");
        if (game.Save() != before) throw new InvalidOperationException("Cancelled order changed the site.");
        Press(_overlay!, "Review loss");
        Press(_overlay!, "Destroy site and stock");
        if (!game.State.Ruins.TryGetValue(store.Id, out var ruin) || !ruin.Scorched)
            throw new InvalidOperationException("Order did not take effect.");
        Mount(Simulation.Load(_rules, before), true);
        SetSpeed(0);
        ShowSupplyDenial(Sim.State.Settlements[town.Id]);
        Press(_overlay!, "Review loss");
        GD.Print("Verified siege preview, cancellation, confirmation and ruin.");
    }
}
