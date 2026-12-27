using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowJourneys(int index = 0, bool problems = false, int transport = 0, string? notice = null)
    {
        if (!_playing || Spectating) return;
        var list = Sim.HouseholdJourneys(0);
        if (list.Length == 0) { ShowOverview(); return; }
        int urgent = list.Count(r => r.Problem != null);
        if (urgent == 0) problems = false;
        if (problems) list = list.Where(r => r.Problem != null).ToArray();
        if (transport != 0) index = Array.FindIndex(list, r => r.Ship == transport);
        index = Math.Clamp(index, 0, list.Length - 1);
        var trip = list[index];
        var body = CampaignPanel("Household journeys", 426, 264);
        var select = Ui.Row(body, 8);
        MenuButton(select, "Previous", () => ShowJourneys(index - 1, problems)).Disabled = index == 0;
        Ui.Text(select, $"{index + 1} of {list.Length}", 15, Ui.Muted);
        MenuButton(select, "Next", () => ShowJourneys(index + 1, problems)).Disabled = index + 1 >= list.Length;
        MenuButton(select, problems ? "Show all" : $"Needs help ({urgent})", () => ShowJourneys(0, !problems)).Disabled = urgent == 0;
        var rows = AdministrationRows(body);
        if (notice != null) NationText.Paragraph(rows, notice, 14, Ui.Gold);
        var heading = Ui.Row(rows, 8);
        NationFlags.Add(heading, new Vector2(44, 29), _view.Nations.Flag(0));
        Ui.Text(heading, $"Household #{trip.Household}   ·   {trip.Travellers.Length} travelling   ·   Left on day {trip.Day}", 17, Ui.Gold, true);
        NationText.Paragraph(rows, trip.Reason, 16);
        NationText.Paragraph(rows, $"{trip.Stage}   →   {trip.Destination}   ·   {trip.Beds} beds reserved", 15, Ui.Gold);
        string cover = trip.MinimumDays is float days ? $"Shortest supply · {days:0.##} {(Math.Abs(days - 1) < .005f ? "day" : "days")} at standard meals" :
            Sim.HasLocalInventories ? "Meals from local stores" : "Meals from national stores";
        NationText.Paragraph(rows, cover, 15, trip.MinimumDays is < 1 ? Ui.Red : Ui.Muted);
        if (trip.Problem is string reason) NationText.Paragraph(rows, $"!   {reason}", 16, Ui.Red);
        NationText.Paragraph(rows, trip.Advice, 15, Ui.Paper);
        if (trip.Ship != 0 && Sim.FamilyRelief(0, trip.Ship) is { Source: > 0 } offer)
            MenuButton(rows, $"Take {offer.Quantity:0.##} food from ship #{offer.Source}", () =>
            {
                bool moved = Sim.RefillFamily(0, trip.Ship, offer);
                ShowJourneys(transport: trip.Ship, notice: moved ? "Food transferred to the passengers." :
                    "The ships or provisions changed. Check the new supply offer.");
            }, true);
        if (Sim.State.Vessels.GetValueOrDefault(trip.Ship) is { Ferry: { } booking } ferry)
        {
            int tender = booking.ReliefShip != 0 ? booking.ReliefShip : Sim.FamilySupplyShip(0, ferry.Id);
            if (tender != 0)
            {
                bool active = booking.ReliefShip != 0;
                MenuButton(rows, active ? $"Stop supplies from ship #{tender}" : $"Keep supplied from ship #{tender}", () =>
                {
                    bool ok = Sim.SetFamilyRelief(0, ferry.Id, active ? 0 : tender);
                    ShowJourneys(transport: ferry.Id, notice: ok ? null : "Ship unavailable. Check its orders, cargo and distance.");
                });
                NationText.Paragraph(rows, Sim.State.Nations[0].Administration.Paused ?
                    "Automation paused. Use a one-time transfer or resume automation." :
                    "Refill when anyone has less than two days of food. Both ships must stay stopped within 6 m.", 14, Ui.Muted);
            }
        }
        foreach (int id in trip.Travellers)
        {
            var person = Sim.State.Citizens[id];
            string pack = trip.MinimumDays != null ? $"   ·   {person.Rations:0.##} food" : "";
            NationText.Paragraph(rows, $"{person.PersonalName}   ·   Age {person.Age:0.#}   ·   Hunger {person.Hunger:0}%{pack}", 14, Ui.Muted);
        }
        var actions = Ui.Row(body, 6);
        MenuButton(actions, "Overview", ShowOverview);
        MenuButton(actions, "Accounts", () => ShowHouseholds(0, () => ShowJourneys(index, problems), $"#{trip.Travellers[0]}"));
        MenuButton(actions, "Housing", ShowHousing);
        if (trip.Ship != 0 && Sim.State.Vessels.TryGetValue(trip.Ship, out var ship))
            MenuButton(actions, "Fleet", () => ShowFleet(ship.HomePort));
        else if (Sim.HasLocalInventories) MenuButton(actions, "Freight", ShowFreight);
        MenuButton(actions, "Locate", () => { Camera.Focus(trip.Position); CloseOverlay(); }, true);
    }
}
