using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void StageWeatherShelter()
    {
        Mount(Simulation.New(_rules, 42, world: new WorldSettings(Nations: 2, LivingPopulation: true,
            LocalStores: true, Seasons: true, Diplomacy: true)), true);
        SetSpeed(0);
        var town = Sim.State.Settlements.Values.Single(t => t.Nation == 0 && t.Capital);
        var residents = Sim.State.Citizens.Values.Where(c => c.Nation == 0 && c.Id != town.Governor?.Citizen &&
            c.Id != Sim.State.Nations[0].Leader?.Citizen).Take(2).ToArray();
        var adult = residents[0];
        var child = residents[1];
        child.Age = 6;
        child.MaturesOn = 40;
        child.Parent = adult.Id;
        adult.Household = child.Household = adult.Id;
        var hall = Sim.State.Buildings.Values.Single(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var center = hall.Position + new Point(13, 2);
        Sim.State.Weather[1] = new(1, 0, WeatherHazard.Flood, Sim.Day, Sim.Day + 2, Sim.Day + 5, center, .2f, hall.Id);
        for (int i = 0; i < 100; i++)
        {
            var at = hall.Position + new Point(-14, 0) + Point.Polar(i * 2.399963f, MathF.Sqrt(i) * .7f);
            if (at.DistanceTo(center) <= 20 || !Sim.Place(0, BuildingKind.House, at, out _)) continue;
            var house = Sim.At(at)!;
            house.Progress = 1;
            house.HousingCapacity = 2;
            Sim.State.RoadRevision++;
            break;
        }
        string before = Sim.Save();
        ShowWeather();
        if (Sim.WeatherShelter(0, 1) is not { Children: 1, People: 2 } || before != Sim.Save())
            throw new InvalidOperationException($"Unexpected family preview {Sim.WeatherShelter(0, 1)}");
        Press(_overlay!, "Check daily");
        if (!Sim.State.Weather[1].DailyEvacuation || child.Migration != null)
            throw new InvalidOperationException("Daily evacuation should start at the next review.");
        Press(_overlay!, "Stop daily checks");
        if (Sim.State.Weather[1].DailyEvacuation) throw new InvalidOperationException("Daily order did not cancel.");
        Press(_overlay!, "Evacuate");
        if (child.Migration?.Weather == null || adult.Migration?.Weather != child.Migration.Weather)
            throw new InvalidOperationException("Evacuation did not keep the family together.");
        Press(_overlay!, "Household journeys");
        if (!_overlay!.FindChildren("*", "Label", true, false).OfType<Label>().Any(label => label.Text.Contains("2 travelling")))
            throw new InvalidOperationException("Could not follow the family from the weather panel.");
        ShowWeather("Two residents are on their way to safety.");
        GD.Print("Verified the evacuation preview, family journey and return to forecast.");
    }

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
            {
                var readiness = Sim.WeatherShelter(0, hazard.Id);
                if (readiness != null)
                {
                    NationText.Paragraph(list, readiness.Summary, 14, Ui.Muted);
                    var automatic = new HFlowContainer();
                    list.AddChild(automatic);
                    MenuButton(automatic, hazard.DailyEvacuation ? "Stop daily checks" : "Check daily", () =>
                    {
                        bool enabled = !hazard.DailyEvacuation;
                        bool changed = Sim.SetDailyEvacuation(0, hazard.Id, enabled);
                        ShowWeather(!changed ? "This warning has ended." : enabled ?
                            "Starting tomorrow, households will leave when safe beds are available." :
                            "Daily checks stopped. Travelling households will finish their journey.");
                    });
                    Ui.Text(automatic, hazard.DailyEvacuation && Sim.State.Nations[0].Administration.Paused ?
                        "Paused in Administration" : "Send eligible families until this warning ends", 14, Ui.Muted)
                        .SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                }
                MenuButton(row, "Evacuate", () =>
                {
                    int moved = Sim.EvacuateWeather(0, hazard.Id);
                    ShowWeather(moved > 0 ? $"{moved} {(moved == 1 ? "resident is" : "residents are")} travelling to safer homes." :
                        Sim.WeatherShelter(0, hazard.Id)?.Summary ?? "No other reachable homes have spare beds.");
                }).Disabled = readiness is { People: 0 };
            }
        }
        if (!Spectating && Sim.State.Citizens.Values.Any(c => c.Nation == 0 && c.Migration?.Weather != null))
            MenuButton(body, "Household journeys", () =>
                ShowJourneys(Array.FindIndex(Sim.HouseholdJourneys(0), item =>
                    Sim.State.Citizens[item.Travellers[0]].Migration?.Weather != null)));
        MenuButton(body, "Back", () => ShowPause(), true);
    }
}
