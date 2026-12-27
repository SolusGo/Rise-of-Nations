using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowCapitalRecovery(string? notice = null)
    {
        if (Spectating) return;
        if (Sim.ReviewCapitalProject(0) is not { } plan) { ShowOverview(); return; }
        var nation = Sim.State.Nations[0];
        var frame = CampaignPanel("Restore the government", 382, 238);
        var heading = Ui.Row(frame, 10);
        NationFlags.Add(heading, new Vector2(51, 34), _view.Nations.Flag(0));
        var title = Ui.Text(heading, $"{nation.Name}   ·   {Sim.Standing(0).Status}", 18, Ui.Gold, true);
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var rows = AdministrationRows(frame);
        if (notice != null) NationText.Paragraph(rows, notice, 15, Ui.Red);
        if (nation.Exile is { } exile)
            NationText.Paragraph(rows, $"{Sim.State.Nations[exile.Host].Name} recognises our government in exile. " +
                "An evacuated leader will attempt the return once a domestic seat opens.", 15);
        var actions = Ui.Row(frame, 6);
        MenuButton(actions, "Overview", ShowOverview);
        MenuButton(actions, "Housing", ShowHousing);
        if (Sim.HasLocalInventories) MenuButton(actions, "Freight", ShowFreight);
        if (plan.Problem != null)
        {
            NationText.Paragraph(rows, plan.Problem, 16, Ui.Red);
            foreach (var kind in new[] { BuildingKind.CivicOffice, BuildingKind.TownHall })
            {
                var rule = Sim.Rules.Buildings[kind];
                NationText.Paragraph(rows, $"{rule.Name}   ·   {Ui.Cost(rule.Cost)}", 15, Ui.Gold);
            }
            NationText.Paragraph(rows, "An office needs an inhabited town. A hall can also house residents. Keep materials within reach and open a route for builders.", 15);
            MenuButton(actions, "Towns", ShowSettlements);
            return;
        }
        var town = Sim.State.Settlements[plan.Town];
        var building = Sim.Rules.Buildings[plan.Kind];
        NationText.Paragraph(rows, $"{town.Name}   ·   {town.Residents} residents   ·   {building.Name}", 17, Ui.Gold);
        if (plan.Existing != 0)
        {
            var site = Sim.State.Buildings[plan.Existing];
            NationText.Paragraph(rows, site.Complete ? "Ready for the next daily review." :
                $"Construction {site.Progress:P0}   ·   {ProjectProgress(site)}", 15);
            MenuButton(actions, "Locate", () => Locate(site));
            if (!site.Complete) MenuButton(actions, "Staffing", () => ShowStaffing(site), true);
        }
        else
        {
            NationText.Paragraph(rows, $"Cost   ·   {Ui.Cost(building.Cost)}", 16);
            NationText.Paragraph(rows, Sim.HasLocalInventories ?
                "Builders must collect the materials from nearby stores. Any gold cost is paid when placing the site." :
                "The treasury and national stores pay when you place the site.", 15, Ui.Muted);
            NationText.Paragraph(rows, nation.StaffManualConstruction ?
                "Your automatic staffing rules apply to this site." :
                "Assign workers to the site after placing it, or open Staffing to review your settings.", 15);
            MenuButton(actions, "Locate", () => { CloseOverlay(); Camera.Focus(plan.Site); });
            MenuButton(actions, "Place site", () =>
            {
                string? issue = Sim.StartCapitalProject(0, plan);
                ShowCapitalRecovery(issue);
            }, true);
        }
        NationText.Paragraph(rows, "An inhabited, unoccupied town with a completed Civic Office or Town Hall can become the capital at the daily review.", 14, Ui.Muted);
    }

    private void StageCapitalRecoveryCheck()
    {
        var sim = Simulation.New(_rules, 42, world: new WorldSettings(Diplomacy: true, LivingPopulation: true));
        foreach (var n in sim.State.Nations) { n.Computer = false; n.ConstructionAutomation = false; }
        var hall = sim.State.Buildings.Values.Single(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var town = sim.State.Settlements.Values.First(t => t.Nation == 0);
        Point point = hall.Position + new Point(-16, 10);
        if (!sim.Place(0, BuildingKind.House, point, out string error)) throw new InvalidOperationException(error);
        var house = sim.At(point)!;
        house.Progress = 1;
        house.Settlement = town.Id;
        foreach (var c in sim.State.Citizens.Values.Where(p => p.Nation == 0).Take(3)) c.Home = house.Id;
        hall.Health = 0;
        while (sim.Day < 2) sim.Advance();
        Mount(sim, true);
        SetSpeed(0);
        string before = sim.Save();
        ShowOverview();
        if (!_overlay!.FindChildren("*", "Label", true, false).OfType<Label>()
                .Any(l => l.Text.StartsWith("Urgent · Government displaced") && l.GetThemeColor("font_color") == Ui.Red))
            throw new InvalidOperationException("Displacement warning lost its urgency text or colour.");
        Press(_overlay!, "Restore seat");
        Press(_overlay!, "Overview");
        if (sim.Save() != before) throw new InvalidOperationException("Restoration preview changed the game.");
        Press(_overlay!, "Restore seat");
        Press(_overlay!, "Place site");
        if (sim.ReviewCapitalProject(0) is not { Existing: > 0 }) throw new InvalidOperationException("Missing recovery site.");
        Press(_overlay!, "Staffing");
        Mount(Simulation.Load(_rules, before), true);
        SetSpeed(0);
        ShowOverview();
        Press(_overlay!, "Restore seat");
        GD.Print("Verified displaced government, site review, payment and access to staffing.");
    }
}
