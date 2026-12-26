using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowHomecomings(int index = 0, string? warning = null)
    {
        if (Spectating || !Sim.State.World.LivingPopulation) return;
        var list = Sim.ShelteredHouseholds(0);
        if (list.Length == 0) { ShowOverview(); return; }
        index = Math.Clamp(index, 0, list.Length - 1);
        if (Sim.ReviewHomecoming(0, list[index]) is not { } plan) { ShowOverview(); return; }
        var frame = CampaignPanel("Return home", 384, 248);
        var header = Ui.Row(frame, 7);
        Ui.Text(header, $"Household {index + 1} of {list.Length}   ·   From {plan.Name}", 17, Ui.Gold)
            .SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        MenuButton(header, "Previous", () => ShowHomecomings(index - 1)).Disabled = index == 0;
        MenuButton(header, "Next", () => ShowHomecomings(index + 1)).Disabled = index + 1 >= list.Length;
        var rows = AdministrationRows(frame);
        if (warning != null) NationText.Paragraph(rows, warning, 15, Ui.Red);
        Ui.Text(rows, $"Sheltered since {new CampaignDate(plan.Since)}   ·   Household #{plan.Household}", 15, Ui.Muted);
        foreach (int id in plan.People)
        {
            var citizen = Sim.State.Citizens[id];
            string role = !citizen.Adult ? "Dependent" : Sim.Occupation(citizen);
            NationText.Paragraph(rows, $"{citizen.PersonalName}    ·    {role}    ·    {citizen.Wealth:0.#} gold saved", 15);
        }
        if (plan.Problem != null)
        {
            NationText.Paragraph(rows, plan.Problem, 15, Ui.Red);
            if (Sim.State.World.Geography == Geography.IslandRealms) NationText.Paragraph(rows, IslandAdvice, 14, Ui.Muted);
        }
        else
        {
            string destination = plan.DomesticHome > 0 ? $"Home #{plan.DomesticHome} in {plan.Name}" :
                "A home accepted by the receiving country";
            NationText.Paragraph(rows, $"{destination} has room for the whole family. The route is clear of currently visible threats.", 15, Ui.Green);
            if (plan.Crossing is { } crossing) DescribeCrossing(rows, crossing);
            if (plan.Food > 0)
                NationText.Paragraph(rows, $"The family will pack {TravelMeals(plan.Food, plan.People.Length)} from nearby stores.", 15);
        }
        NationText.Paragraph(rows, "The household moves together. Everyone must arrive before they change residence. A renewed siege or lost passage sends the family back to shelter.", 14, Ui.Muted);
        var actions = Ui.Row(frame, 6);
        MenuButton(actions, "Overview", ShowOverview);
        MenuButton(actions, "Accounts", () => ShowHouseholds(0, () => ShowHomecomings(index), $"#{plan.People[0]}"));
        if (plan.Nation != 0 && Sim.KnowsNation(0, plan.Nation))
            MenuButton(actions, "Diplomacy", () => ShowEmbassy(plan.Nation));
        MenuButton(actions, "Begin return", () =>
        {
            string? error = Sim.ReturnHousehold(0, plan);
            if (error != null) { ShowHomecomings(index, error); return; }
            CloseOverlay();
            Camera.Focus(Sim.State.Citizens[plan.People[0]].Position);
            _hud?.Refresh();
        }, true).Disabled = plan.Problem != null;
    }

    private void StageHomecomingCheck()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(Diplomacy: true, LocalStores: true, LivingPopulation: true));
        foreach (var country in game.State.Nations) country.Computer = false;
        var town = game.State.Settlements.Values.Single(t => t.Nation == 0);
        var site = town.Center + new Point(-16, 10);
        if (!game.Place(0, BuildingKind.House, site, out var issue)) throw new InvalidOperationException(issue);
        var refuge = game.At(site)!;
        refuge.Progress = 1;
        var guest = game.State.Citizens.Values.First(c => c.Nation == 0 && c.Id != game.State.Nations[0].Leader?.Citizen);
        guest.Refuge = new(0, town.Id, town.Name, guest.Home, game.Day);
        guest.Home = refuge.Id;
        guest.Position = site + new Point(0, 2.1f);
        var snapshot = game.Save();
        Mount(Simulation.Load(_rules, snapshot), true);
        SetSpeed(0);
        ShowOverview();
        Press(_overlay!, "Return home");
        Press(_overlay!, "Accounts");
        Press(_overlay!, "Back");
        Press(_overlay!, "Begin return");
        if (Sim.State.Citizens[guest.Id].Migration is not { Returning: true })
            throw new InvalidOperationException("No return journey.");
        Mount(Simulation.Load(_rules, snapshot), true);
        SetSpeed(0);
        ShowOverview();
        Press(_overlay!, "Return home");
        GD.Print("Verified homecoming, accounts and confirmed departure.");
    }
}
