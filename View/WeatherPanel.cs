using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowWeather(string? message = null)
    {
        var body = CampaignPanel("Seasons and forecast", 395, 233);
        Ui.Text(body, $"{Sim.CurrentSeason} · {Sim.DaysToNextSeason} days until the next season", 18, Ui.Gold, true);
        NationText.Paragraph(body, "The year has four six-day seasons. Crop regrowth is strongest in spring. Winter is harsher on higher ground.");
        if (message is not null) NationText.Paragraph(body, message, 14, Ui.Gold);
        int viewer = Sim.ObservationNation;
        if (viewer >= 0)
        {
            float food = Sim.FoodDays(viewer, Sim.Population(viewer));
            Ui.Text(body, $"Food reserve {food:0.#} days", 15, food < 5 ? Ui.Red : Ui.Paper);
        }
        var warnings = Sim.State.Weather.Values.Where(hazard => viewer < 0 || hazard.Nation == viewer).ToArray();
        if (warnings.Length == 0)
            Ui.Text(body, Sim.State.World.CalmWeather ? "Calm weather scenario" : "No current local warnings", 14, Ui.Muted);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var list = Ui.Column(scroll, 6);
        list.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        foreach (var hazard in warnings)
        {
            var row = Ui.Row(list, 8);
            Ui.Text(row, $"{hazard.Kind} · {new CampaignDate(hazard.Starts)} to {new CampaignDate(hazard.Ends)}", 14)
                .SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            MenuButton(row, "Locate", () => { CloseOverlay(); Camera.Focus(hazard.Center); });
            if (hazard.Prepared)
                Ui.Text(list, "Prepared · 55% lower severity", 14, Ui.Gold);
            else if (!Spectating && hazard.Nation == 0 && Sim.Day < hazard.Starts)
            {
                var response = Simulation.WeatherResponse(hazard);
                MenuButton(list, $"{response.Name} · {Ui.Cost(response.Cost)}", () =>
                    ShowWeather(Sim.PrepareWeather(0, hazard.Id) ?? "Protection in place for this event."));
            }
            if (!Spectating && hazard.Nation == 0 && hazard.Kind != WeatherHazard.Drought)
                MenuButton(row, "Evacuate", () =>
                {
                    int moved = Sim.EvacuateWeather(0, hazard.Id);
                    ShowWeather(moved > 0 ? $"{moved} residents are travelling to safer homes." : "No other reachable homes have spare beds.");
                });
        }
        MenuButton(body, "Back", () => ShowPause(), true);
    }
}
