using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    internal void ShowScoutPacks()
    {
        if (Spectating || !_playing) return;
        var scouts = People(Soldiers).Where(c => c.Nation == 0 && c.Unit == UnitKind.Scout).OrderBy(c => c.Id).ToArray();
        if (scouts.Length == 0) return;
        var ready = scouts.Where(Sim.CanPackScout).ToArray();
        var body = CampaignPanel("Scout packs", 343, 205);
        var status = Ui.Row(body, 8);
        Heraldry.Mark(status, "Food", 23);
        Ui.Text(status, $"Scouts in reach   ·   {ready.Length}/{scouts.Length}", 18, ready.Length > 0 ? Ui.Green : Ui.Gold);
        Ui.Space(status);
        Ui.Text(status, $"{Sim.State.Nations[0].Amount(Resource.Food):0.#} food in stores", 15, Ui.Muted);
        NationText.Paragraph(body, "Move scouts within 4.5 m of a friendly Town Hall or food store entrance. " +
            "Choose a total pack size. Riding, marching and fighting can shorten the trip.", 15);
        var stores = Sim.HasLocalInventories ? "nearby stores" : "national stores";
        Ui.Text(body, $"Lowest supply   ·   {scouts.Min(Sim.FieldDays):0.#} days   ·   Refill from {stores}", 15, Ui.Gold);
        foreach (int days in new[] { 15, 30, Simulation.ScoutPackDays })
        {
            var row = Ui.Row(body, 10);
            float need = ready.Sum(c => Math.Max(0, days * Sim.Rules.Meal - c.Rations));
            var pack = Ui.Button(row, $"Pack {days} days", () =>
            {
                var result = Sim.PackScouts(0, scouts.Select(c => c.Id), days);
                CloseOverlay();
                _hud?.Log(result.Filled == 0 ? "No food collected. Check supply, distance and reserves." :
                    $"Scout packs · {result.Food:0.##} food collected by {result.Filled} of {scouts.Length} scouts.");
                _hud?.Refresh(true);
            }, "Only fill missing rations. Scouts with more than this amount keep their supplies.");
            pack.CustomMinimumSize = new(156, 34);
            pack.Disabled = need <= .001f;
            Ui.Text(row, ready.Length == 0 ? "Move closer to a store" : need <= .001f ? "Already supplied" :
                $"Up to {need:0.##} food for selected scouts in reach", 15, Ui.Paper);
        }
        NationText.Paragraph(body, "A shortage gives a partial refill. Emergency reserves stay in storage. " +
            "Regular supply orders keep their usual limits.", 14, Ui.Muted);
        Ui.Button(body, "Return to campaign", CloseOverlay);
    }
}
