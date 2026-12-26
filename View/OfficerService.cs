using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    internal void ConfirmEarlyDeployment(int site, int trainee)
    {
        if (!_playing || Spectating || !Sim.State.Citizens.TryGetValue(trainee, out var citizen) ||
            citizen.Nation != 0) return;
        var body = CampaignPanel("Deploy before resupply?", 334, 124);
        Ui.Text(body, $"{citizen.PersonalName} will leave training at their current position and may miss the next meal. No extra food will be issued unless a stocked depot is within reach.", 16, Ui.Red)
            .AutowrapMode = TextServer.AutowrapMode.WordSmart;
        body.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        var row = Ui.Row(body);
        MenuButton(row, "Wait for rations", CloseOverlay, true);
        Ui.Space(row);
        MenuButton(row, "Deploy now", () =>
        {
            bool early = Sim.SkipProvisioning(0, site, trainee);
            CloseOverlay();
            _hud?.Log(early ? "The recruit will deploy at the next training review." : "The training order has changed.");
        });
    }

    private void ShowOfficerService(string? message = null)
    {
        if (!_playing || Spectating || Sim.State.Nations[0].Leader is not Office office) return;
        var body = CampaignPanel("Military service", 356, 219);
        var heir = Sim.PresumptiveHeir(0);
        void Line(string value, Color? color = null) =>
            Ui.Text(body, value, 15, color).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Line("Routine recruitment protects the national leader and the next heir. Volunteering keeps the office and succession rights while the citizen trains and serves.");
        var candidates = FreightPicker(body, "Volunteer");
        void AddCandidate(int id, string role)
        {
            if (Sim.State.Citizens.TryGetValue(id, out var person))
                candidates.AddItem($"{role}   ·   {person.PersonalName}   ·   {Sim.Occupation(person)}", id);
        }
        AddCandidate(office.Citizen, "Leader");
        if (heir is not null) AddCandidate(heir.Id, "Heir");
        var camps = FreightPicker(body, "Barracks");
        foreach (var site in Sim.State.Buildings.Values.Where(b => b.Nation == 0 && b.Kind == BuildingKind.Barracks &&
                     b.Complete && b.Health > 0))
            camps.AddItem($"{Sim.SettlementOf(site)?.Name ?? "Barracks"} #{site.Id}   ·   {Sim.Workers(site.Id)} staff   ·   {site.Queue.Count}/6 training", site.Id);
        var units = FreightPicker(body, "Role");
        foreach (var unit in Enum.GetValues<UnitKind>())
            units.AddItem($"{Simulation.UnitName(unit)}   ·   {Ui.Cost(Sim.Rules.Units[unit].Cost)}", (int)unit);
        if (message is not null) Line(message, Ui.Red);
        else if (camps.ItemCount == 0) Line("Complete and staff a barracks before volunteering.", Ui.Gold);
        else Line("Choose a healthy adult civilian with no orders or cargo. Training uses the normal queue, supplies and staff.", Ui.Muted);
        body.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        var actions = Ui.Row(body);
        MenuButton(actions, "Leadership", () => ShowLeadership());
        Ui.Space(actions);
        if (camps.ItemCount > 0 && candidates.ItemCount > 0)
            MenuButton(actions, "Review enlistment", () =>
            {
                int id = candidates.GetSelectedId(), site = camps.GetSelectedId();
                var unit = (UnitKind)units.GetSelectedId();
                var person = Sim.State.Citizens[id];
                var panel = CampaignPanel("Confirm military service", 337, 183);
                void Note(string caption, Color? color = null) =>
                    Ui.Text(panel, caption, 16, color).AutowrapMode = TextServer.AutowrapMode.WordSmart;
                Note($"{person.PersonalName}   ·   {Simulation.UnitName(unit)}   ·   Barracks #{site}", Ui.Gold);
                Note("This citizen will leave civilian work and can die in battle. The nation pays for training immediately.", Ui.Red);
                Note(heir is null ? $"Succession   ·   {Simulation.SuccessionSummary(Sim.Policy(0).Government)}" :
                    id == office.Citizen ? $"If the leader dies now, {heir.PersonalName} is next in line." :
                    $"If {office.Name} dies, {heir.PersonalName} can inherit while serving. Losing the heir changes the succession.");
                var rule = Sim.Rules.Units[unit];
                Note($"Training   ·   {Ui.Cost(rule.Cost)}\nDaily upkeep   ·   {rule.Upkeep * Sim.Policy(0).Factor(NationEffect.Upkeep):0.##} gold", Ui.Muted);
                panel.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
                var confirm = Ui.Row(panel);
                MenuButton(confirm, "Cancel enlistment", () => ShowOfficerService());
                Ui.Space(confirm);
                MenuButton(confirm, "Confirm enlistment", () =>
                {
                    string? error = Sim.ConfirmService(0, site, unit, id, office, heir?.Id ?? 0);
                    if (error is not null) ShowOfficerService(error);
                    else
                    {
                        CloseOverlay();
                        _hud?.Log($"{person.PersonalName} volunteered at Barracks #{site}.");
                        _hud?.Refresh();
                    }
                }, true);
            }, true);
    }
}
