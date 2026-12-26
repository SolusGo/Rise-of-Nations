using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private VBoxContainer TownShelterControls(Node rows, Settlement town, out Action refresh)
    {
        var panel = Ui.Column(rows, 4);
        var admin = Sim.State.Nations[0].Administration;
        var policy = admin.ShelterOrders?.GetValueOrDefault(town.Id) ??
            new TownShelterOrders(ShelterSetting.National, ShelterSetting.National);
        var label = Ui.Text(panel, $"{town.Name}   ·   Civilian shelter", 15, Ui.Gold);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var actions = Ui.Row(panel, 6);
        var evacuation = new OptionButton { Name = $"Evacuation{town.Id}", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var home = new OptionButton { Name = $"Homecoming{town.Id}", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        actions.AddChild(evacuation);
        actions.AddChild(home);
        foreach (string setting in new[] { "National", "Allow", "Block" })
        {
            evacuation.AddItem($"Evacuate  ·  {setting}");
            home.AddItem($"Return  ·  {setting}");
        }
        evacuation.Select((int)policy.Evacuation);
        home.Select((int)policy.Return);
        var actual = Ui.Text(panel, "", 14, Ui.Muted);
        actual.Name = $"ShelterStatus{town.Id}";
        void Refresh()
        {
            string Code(bool returning) => Sim.PermitHouseholdTravel(0, town.Id, returning) ? "on" : "off";
            actual.Text = admin.Paused ? "Automation paused. Current journeys continue." :
                $"Evacuation {Code(false)}   ·   Return {Code(true)}";
        }
        void Apply(long _)
        {
            Sim.SetShelterOrders(0, town.Id, new((ShelterSetting)evacuation.Selected, (ShelterSetting)home.Selected));
            Refresh();
        }
        evacuation.ItemSelected += Apply;
        home.ItemSelected += Apply;
        if (town.ShelterReview is { Nation: 0 } review)
            NationText.Paragraph(panel, $"{new CampaignDate(review.Day)}   ·   {review.Reason}", 14, Ui.Muted);
        if (Sim.UnderSiege(town)) MenuButton(actions, "Review", () => ShowEvacuation(town));
        refresh = Refresh;
        Refresh();
        return panel;
    }

    private void StageShelterControlsCheck()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(Diplomacy: true, LocalStores: true, LivingPopulation: true));
        var town = game.State.Settlements.Values.Single(t => t.Nation == 0);
        var admin = game.State.Nations[0].Administration;
        Mount(game, true);
        SetSpeed(0);
        ShowOverview();
        Press(_overlay!, "Automation");
        var check = _overlay!.FindChildren("*", "CheckButton", true, false).OfType<CheckButton>()
            .Single(b => b.Text.StartsWith("Evacuate besieged"));
        check.ButtonPressed = true;
        var picker = (OptionButton)_overlay!.FindChild($"Homecoming{town.Id}", true, false);
        picker.Select(1);
        picker.EmitSignal(OptionButton.SignalName.ItemSelected, 1L);
        if (!admin.EvacuateFamilies || !game.PermitHouseholdTravel(0, town.Id, true))
            throw new InvalidOperationException("Domestic shelter controls did not apply.");
        Press(_overlay!, "Pause automation");
        if (game.PermitHouseholdTravel(0, town.Id, true)) throw new InvalidOperationException("Pause failed.");
        Press(_overlay!, "Resume automation");
        var search = _overlay!.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>()
            .Single(edit => edit.PlaceholderText.StartsWith("Find a task"));
        search.Text = "shelter";
        search.EmitSignal(LineEdit.SignalName.TextChanged, search.Text);
        if (!game.PermitHouseholdTravel(0, town.Id, false) ||
            !((Label)_overlay!.FindChild($"ShelterStatus{town.Id}", true, false)).IsVisibleInTree())
            throw new InvalidOperationException("Search and resume failed.");
        GD.Print("Verified domestic evacuation, town return, search and pause.");
    }
}
